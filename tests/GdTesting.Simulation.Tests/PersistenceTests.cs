using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Equipment;
using GdTesting.Simulation.Pawns;
using GdTesting.Simulation.Persistence;
using GdTesting.Simulation.Weapons;
using Xunit;

namespace GdTesting.Simulation.Tests;

public sealed class PersistenceTests
{
    [Fact]
    public void PawnSnapshotWithPlayerControllerRoundTripsThroughJsonAndRestoresAtomically()
    {
        Guid expectedId = ValueGenerator.NewUuid(seed: 101);
        var original = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            expectedId,
            new HealthSnapshot(Current: 17, Max: 50),
            FacingDirection.Left,
            AttackCooldownRemainingSeconds: 1.25,
            Equipment: new EquipmentSnapshot(WeaponId.Longsword, WeaponId.OakShield),
            Controller: new PlayerControllerSnapshot(ActiveSlot: 1));

        string json = PawnSnapshotSerializer.Serialize(original);
        Assert.Contains("\"kind\": \"player\"", json);
        Assert.Contains("\"MainWeapon\": \"Longsword\"", json);
        Assert.Contains("\"OffHandWeapon\": \"OakShield\"", json);
        Assert.Contains(expectedId.ToString(), json);

        PawnSnapshot restored = PawnSnapshotSerializer.Deserialize(json);
        Assert.Equal(original, restored);
        Assert.Equal(expectedId, restored.Id);
        var playerController = Assert.IsType<PlayerControllerSnapshot>(restored.Controller);
        Assert.Equal(1, playerController.ActiveSlot);

        WeaponLoadout loadout = WeaponCatalog.ResolveLoadout(restored.Equipment!.MainWeapon, restored.Equipment.OffHandWeapon);
        PawnState hydrated = PawnState.FromSnapshot(restored, loadout.Weapon);
        Assert.Equal(17, hydrated.Health.Current);
        Assert.Equal(50, hydrated.Health.MaxHealth);
        Assert.Equal(FacingDirection.Left, hydrated.Facing);
        Assert.Equal(WeaponKind.Longsword, hydrated.EquippedWeapon.Kind);
        Assert.False(hydrated.IsAttacking);
        Assert.False(hydrated.IsHeld);
        Assert.True(hydrated.IsOnCooldown);
        Assert.False(hydrated.CanChangeWeapon);
        Assert.Equal(1.25, hydrated.AttackCooldownRemainingSeconds, precision: 3);
        Assert.False(hydrated.TryStartAttack());
    }

    [Fact]
    public void StatelessPawnSnapshotOmitsControllerAndRoundTripsCleanly()
    {
        Guid expectedId = ValueGenerator.NewUuid(seed: 202);
        var original = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            expectedId,
            new HealthSnapshot(Current: 2, Max: 4),
            FacingDirection.Up,
            AttackCooldownRemainingSeconds: 0.4,
            Equipment: new EquipmentSnapshot());

        string json = PawnSnapshotSerializer.Serialize(original);
        Assert.DoesNotContain("Controller", json);

        PawnSnapshot restored = PawnSnapshotSerializer.Deserialize(json);
        Assert.Equal(original, restored);
        Assert.Null(restored.Controller);
        Assert.Equal(WeaponId.None, restored.Equipment?.MainWeapon);
        Assert.Equal(WeaponId.None, restored.Equipment?.OffHandWeapon);

        PawnState hydrated = PawnState.FromSnapshot(restored, WeaponCatalog.CreateWeapon(WeaponId.WolfBite), moveSpeed: 52.0f);
        Assert.Equal(2, hydrated.Health.Current);
        Assert.Equal(4, hydrated.Health.MaxHealth);
        Assert.Equal(FacingDirection.Up, hydrated.Facing);
        Assert.Equal(52.0f, hydrated.MoveSpeed);
        Assert.True(hydrated.IsOnCooldown);
    }

    [Fact]
    public void CapturingDuringActiveAttackPreservesWeaponRecoveryCooldownAndDropsTransientState()
    {
        var slowWeapon = new ConfiguredWeapon(
            WeaponKind.Greatsword,
            cooldownSeconds: 2.0,
            primaryMoves:
            [
                new AttackMove(
                    AnimationNames.Attack,
                    DurationSeconds: 0.40,
                    AttackMotion.None,
                    new MeleeStrikeEffect(0.15, 4.0f, 8.0f)),
            ]);
        var departing = new PawnState(slowWeapon, FacingDirection.Up, maxHealth: 20);
        departing.TakeDamage(6);
        departing.ApplyHold(3.0);
        Assert.True(departing.TryStartAttack());
        departing.Step(default, 0.05);
        Assert.True(departing.IsAttacking);
        Assert.True(departing.IsHeld);

        Guid expectedId = ValueGenerator.NewUuid(seed: 404);
        PawnSnapshot snapshot = departing.ToSnapshot(
            expectedId,
            new EquipmentSnapshot(WeaponId.Greatsword),
            new PlayerControllerSnapshot(ActiveSlot: 3));
        Assert.Equal(expectedId, snapshot.Id);
        Assert.Throws<ArgumentException>(() => departing.ToSnapshot(Guid.Empty));
        Assert.Equal(14, snapshot.Health.Current);
        Assert.Equal(20, snapshot.Health.Max);
        Assert.Equal(FacingDirection.Up, snapshot.Facing);
        Assert.Equal(2.0, snapshot.AttackCooldownRemainingSeconds, precision: 3);
        Assert.Equal(WeaponId.Greatsword, snapshot.Equipment?.MainWeapon);
        Assert.Equal(WeaponId.None, snapshot.Equipment?.OffHandWeapon);

        // Capturing stays read-only on the departing simulation instance.
        Assert.True(departing.IsAttacking);
        Assert.True(departing.IsHeld);

        PawnState arriving = PawnState.FromSnapshot(snapshot, slowWeapon);
        Assert.False(arriving.IsAttacking);
        Assert.False(arriving.IsHeld);
        Assert.True(arriving.IsOnCooldown);
        Assert.False(arriving.CanChangeWeapon);
        Assert.Equal(2.0, arriving.AttackCooldownRemainingSeconds, precision: 3);
    }

    [Fact]
    public void DeserializerRejectsUnsupportedSchemaVersionAndInvalidBounds()
    {
        Assert.Throws<ArgumentException>(() => PawnSnapshotSerializer.Deserialize("   "));

        Guid validId = ValueGenerator.NewUuid(seed: 303);
        string wrongVersion = PawnSnapshotSerializer.Serialize(new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            validId,
            new HealthSnapshot(5, 5),
            FacingDirection.Right,
            0.0)).Replace("\"SchemaVersion\": 1", "\"SchemaVersion\": 99");
        Assert.Throws<InvalidOperationException>(() => PawnSnapshotSerializer.Deserialize(wrongVersion));

        var emptyId = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            Guid.Empty,
            new HealthSnapshot(Current: 5, Max: 10),
            FacingDirection.Right,
            0.0);
        Assert.Throws<InvalidOperationException>(() => PawnSnapshotSerializer.Serialize(emptyId));

        string emptyIdJson = PawnSnapshotSerializer.Serialize(new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            validId,
            new HealthSnapshot(5, 10),
            FacingDirection.Right,
            0.0)).Replace(validId.ToString(), Guid.Empty.ToString());
        Assert.Throws<InvalidOperationException>(() => PawnSnapshotSerializer.Deserialize(emptyIdJson));

        var invalidHealth = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            validId,
            new HealthSnapshot(Current: 12, Max: 10),
            FacingDirection.Right,
            0.0);
        Assert.Throws<InvalidOperationException>(() => PawnSnapshotSerializer.Serialize(invalidHealth));

        var negativeCooldown = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            validId,
            new HealthSnapshot(Current: 5, Max: 10),
            FacingDirection.Right,
            -0.5);
        Assert.Throws<InvalidOperationException>(() => PawnSnapshotSerializer.Serialize(negativeCooldown));

        var undefinedWeapon = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            validId,
            new HealthSnapshot(Current: 5, Max: 10),
            FacingDirection.Right,
            0.0,
            new EquipmentSnapshot((WeaponId)999));
        Assert.Throws<InvalidOperationException>(() => PawnSnapshotSerializer.Serialize(undefinedWeapon));

        var twoHandedWithOffHand = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            validId,
            new HealthSnapshot(Current: 5, Max: 10),
            FacingDirection.Right,
            0.0,
            new EquipmentSnapshot(WeaponId.Greatsword, WeaponId.OakShield));
        Assert.Throws<InvalidOperationException>(() => PawnSnapshotSerializer.Serialize(twoHandedWithOffHand));

        var offHandInMain = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            validId,
            new HealthSnapshot(Current: 5, Max: 10),
            FacingDirection.Right,
            0.0,
            new EquipmentSnapshot(WeaponId.OakShield, WeaponId.None));
        Assert.Throws<InvalidOperationException>(() => PawnSnapshotSerializer.Serialize(offHandInMain));

        var mainInOffHand = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            validId,
            new HealthSnapshot(Current: 5, Max: 10),
            FacingDirection.Right,
            0.0,
            new EquipmentSnapshot(WeaponId.Longsword, WeaponId.Axe));
        Assert.Throws<InvalidOperationException>(() => PawnSnapshotSerializer.Serialize(mainInOffHand));

        string undefinedWeaponJson = PawnSnapshotSerializer.Serialize(new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            validId,
            new HealthSnapshot(5, 10),
            FacingDirection.Right,
            0.0,
            new EquipmentSnapshot(WeaponId.Longsword)))
            .Replace("Longsword", "UnknownWeapon");
        Assert.Throws<System.Text.Json.JsonException>(() => PawnSnapshotSerializer.Deserialize(undefinedWeaponJson));

        var invalidController = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            validId,
            new HealthSnapshot(Current: 5, Max: 10),
            FacingDirection.Right,
            0.0,
            Controller: new PlayerControllerSnapshot(ActiveSlot: -2));
        Assert.Throws<InvalidOperationException>(() => PawnSnapshotSerializer.Serialize(invalidController));

        var invalidHelmet = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            validId,
            new HealthSnapshot(Current: 5, Max: 10),
            FacingDirection.Right,
            0.0,
            new EquipmentSnapshot(WeaponId.Longsword, WeaponId.None, (ArmorId)999));
        Assert.Throws<InvalidOperationException>(() => PawnSnapshotSerializer.Serialize(invalidHelmet));
    }

    [Fact]
    public void EquipmentSnapshotRoundTripsHelmetAndDefaultsOmittedHelmetToNone()
    {
        Guid expectedId = ValueGenerator.NewUuid(seed: 515);
        var original = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            expectedId,
            new HealthSnapshot(50, 50),
            FacingDirection.Down,
            0.0,
            new EquipmentSnapshot(WeaponId.Longsword, WeaponId.OakShield, ArmorId.FullHelm),
            new PlayerControllerSnapshot(ActiveSlot: 1));

        string json = PawnSnapshotSerializer.Serialize(original);
        Assert.Contains("\"Helmet\": \"FullHelm\"", json);
        PawnSnapshot restored = PawnSnapshotSerializer.Deserialize(json);
        Assert.Equal(ArmorId.FullHelm, restored.Equipment?.Helmet);

        // Legacy snapshot payload without armor fields defaults cleanly to ArmorId.None.
        string legacyJson = json.Replace(",\n    \"Helmet\": \"FullHelm\"", "");
        PawnSnapshot legacy = PawnSnapshotSerializer.Deserialize(legacyJson);
        Assert.Equal(ArmorId.None, legacy.Equipment?.Helmet);
        Assert.Equal(ArmorId.None, legacy.Equipment?.Cuirass);
        Assert.Equal(ArmorId.None, legacy.Equipment?.Greaves);
        Assert.Equal(ArmorId.None, legacy.Equipment?.Boots);
    }

    [Fact]
    public void EquipmentSnapshotRoundTripsFullArmorPermutationAndRejectsCrossSlotAssignments()
    {
        Guid expectedId = ValueGenerator.NewUuid(seed: 616);
        var original = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            expectedId,
            new HealthSnapshot(50, 50),
            FacingDirection.Left,
            0.0,
            new EquipmentSnapshot(
                WeaponId.Longsword,
                WeaponId.KiteShield,
                ArmorId.FullHelm,
                ArmorId.PlateArmor,
                ArmorId.PlatePants,
                ArmorId.IronBoots),
            new PlayerControllerSnapshot(ActiveSlot: 1));

        string json = PawnSnapshotSerializer.Serialize(original);
        Assert.Contains("\"Cuirass\": \"PlateArmor\"", json);
        Assert.Contains("\"Greaves\": \"PlatePants\"", json);
        Assert.Contains("\"Boots\": \"IronBoots\"", json);

        PawnSnapshot restored = PawnSnapshotSerializer.Deserialize(json);
        Assert.Equal(ArmorId.FullHelm, restored.Equipment?.Helmet);
        Assert.Equal(ArmorId.PlateArmor, restored.Equipment?.Cuirass);
        Assert.Equal(ArmorId.PlatePants, restored.Equipment?.Greaves);
        Assert.Equal(ArmorId.IronBoots, restored.Equipment?.Boots);

        var wrongCuirass = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            expectedId,
            new HealthSnapshot(50, 50),
            FacingDirection.Down,
            0.0,
            new EquipmentSnapshot(WeaponId.Longsword, WeaponId.None, ArmorId.None, ArmorId.LeatherPants, ArmorId.None));
        Assert.Throws<InvalidOperationException>(() => PawnSnapshotSerializer.Serialize(wrongCuirass));

        var wrongGreaves = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            expectedId,
            new HealthSnapshot(50, 50),
            FacingDirection.Down,
            0.0,
            new EquipmentSnapshot(WeaponId.Longsword, WeaponId.None, ArmorId.None, ArmorId.None, ArmorId.PlateArmor));
        Assert.Throws<InvalidOperationException>(() => PawnSnapshotSerializer.Serialize(wrongGreaves));

        var wrongBoots = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            expectedId,
            new HealthSnapshot(50, 50),
            FacingDirection.Down,
            0.0,
            new EquipmentSnapshot(WeaponId.Longsword, WeaponId.None, ArmorId.None, ArmorId.None, ArmorId.None, ArmorId.Cap));
        Assert.Throws<InvalidOperationException>(() => PawnSnapshotSerializer.Serialize(wrongBoots));
    }

    [Fact]
    public void SceneTransitionStoreStagesConsumesAtomicallyClearsAndValidates()
    {
        var store = new SceneTransitionStore();
        Assert.False(store.HasPendingPawnSnapshot);
        Assert.Null(store.PendingPawnJson);
        Assert.Null(store.ConsumePendingPawnSnapshot());

        Guid id = ValueGenerator.NewUuid(seed: 717);
        var snapshot = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            id,
            new HealthSnapshot(42, 50),
            FacingDirection.Right,
            0.0,
            new EquipmentSnapshot(WeaponId.Longsword, WeaponId.OakShield, ArmorId.Cap, ArmorId.LeatherArmor, ArmorId.PlatePants, ArmorId.IronBoots),
            new PlayerControllerSnapshot(ActiveSlot: 1));

        store.StagePawnSnapshot(snapshot, new SceneTransitionContext("  res://scenes/hub.tscn  "));
        Assert.True(store.HasPendingPawnSnapshot);
        Assert.NotNull(store.PendingPawnJson);
        Assert.Equal(new SceneTransitionContext("res://scenes/hub.tscn"), store.PendingTransition);

        PawnSnapshot? consumed = store.ConsumePendingPawnSnapshot();
        Assert.Equal(snapshot, consumed);
        Assert.False(store.HasPendingPawnSnapshot);
        Assert.Null(store.PendingPawnJson);
        Assert.Null(store.PendingTransition);
        Assert.Null(store.ConsumePendingPawnSnapshot());

        // Staging without explicit context still creates a non-null SceneTransitionContext so scene entry distinguishes transitions from startup.
        store.StagePawnSnapshot(snapshot);
        Assert.Equal(new SceneTransitionContext(null), store.PendingTransition);

        store.StagePawnSnapshot(snapshot, new SceneTransitionContext("res://scenes/arena.tscn"));
        Assert.True(store.HasPendingPawnSnapshot);
        Assert.Equal(new SceneTransitionContext("res://scenes/arena.tscn"), store.PendingTransition);
        store.Clear();
        Assert.False(store.HasPendingPawnSnapshot);
        Assert.Null(store.PendingTransition);
        Assert.Null(store.ConsumePendingPawnSnapshot());

        Assert.Throws<ArgumentNullException>(() => store.StagePawnSnapshot(null!));
        Assert.Throws<InvalidOperationException>(() => store.StagePawnSnapshot(snapshot with { Id = Guid.Empty }));
    }

    [Fact]
    public void SceneTransitionStoreSelectEntryRanksMatchesAndPreservesOrderOnTies()
    {
        var entries = new[]
        {
            ("none", EntryMatch.None),
            ("default_a", EntryMatch.Default),
            ("linked_a", EntryMatch.LinkedScene),
            ("linked_b", EntryMatch.LinkedScene),
        };

        Assert.Equal(("linked_a", EntryMatch.LinkedScene), SceneTransitionStore.SelectEntry(entries, e => e.Item2));

        var onlyDefault = entries[..2];
        Assert.Equal(("default_a", EntryMatch.Default), SceneTransitionStore.SelectEntry(onlyDefault, e => e.Item2));

        Assert.Equal(default, SceneTransitionStore.SelectEntry(entries[..1], e => e.Item2));
        Assert.Equal(default, SceneTransitionStore.SelectEntry(Array.Empty<(string, EntryMatch)>(), e => e.Item2));
    }

    [Fact]
    public void SceneTransitionStoreSelectStartMatchesExactCaseInsensitiveAndFallsBack()
    {
        var starts = new[]
        {
            ("west_gate", 1),
            ("default", 2),
            ("east_gate", 3),
        };

        Assert.Equal(3, SceneTransitionStore.SelectStart(starts, e => e.Item1, "EAST_GATE").Item2);
        Assert.Equal(1, SceneTransitionStore.SelectStart(starts, e => e.Item1, " west_gate ").Item2);
        Assert.Equal(2, SceneTransitionStore.SelectStart(starts, e => e.Item1, "missing_gate").Item2);
        Assert.Equal(2, SceneTransitionStore.SelectStart(starts, e => e.Item1, null).Item2);

        var withoutDefault = new[] { ("north", 10), ("south", 20) };
        Assert.Equal(10, SceneTransitionStore.SelectStart(withoutDefault, e => e.Item1, "unknown").Item2);

        Assert.Throws<InvalidOperationException>(() =>
            SceneTransitionStore.SelectStart(Array.Empty<(string, int)>(), e => e.Item1, null));
    }
}
