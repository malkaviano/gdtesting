using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Pawns;
using GdTesting.Simulation.Persistence;
using GdTesting.Simulation.Tests.Weapons;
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
            Equipment: new EquipmentSnapshot("res://resources/weapons/longsword_1h_oak_shield.json"),
            Controller: new PlayerControllerSnapshot(ActiveSlot: 1));

        string json = PawnSnapshotSerializer.Serialize(original);
        Assert.Contains("\"kind\": \"player\"", json);
        Assert.Contains(expectedId.ToString(), json);

        PawnSnapshot restored = PawnSnapshotSerializer.Deserialize(json);
        Assert.Equal(original, restored);
        Assert.Equal(expectedId, restored.Id);
        var playerController = Assert.IsType<PlayerControllerSnapshot>(restored.Controller);
        Assert.Equal(1, playerController.ActiveSlot);

        PawnState hydrated = PawnState.FromSnapshot(restored, new LongswordWeapon());
        Assert.Equal(17, hydrated.Health.Current);
        Assert.Equal(50, hydrated.Health.MaxHealth);
        Assert.Equal(FacingDirection.Left, hydrated.Facing);
        Assert.IsType<LongswordWeapon>(hydrated.EquippedWeapon);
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
        Assert.Null(restored.Equipment?.ProfilePath);

        PawnState hydrated = PawnState.FromSnapshot(restored, new WolfBiteWeapon(), moveSpeed: 52.0f);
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
            WeaponKind.Greatsword2H,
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
            new EquipmentSnapshot("res://resources/weapons/greatsword_2h.json"),
            new PlayerControllerSnapshot(ActiveSlot: 3));
        Assert.Equal(expectedId, snapshot.Id);
        Assert.Throws<ArgumentException>(() => departing.ToSnapshot(Guid.Empty));
        Assert.Equal(14, snapshot.Health.Current);
        Assert.Equal(20, snapshot.Health.Max);
        Assert.Equal(FacingDirection.Up, snapshot.Facing);
        Assert.Equal(2.0, snapshot.AttackCooldownRemainingSeconds, precision: 3);
        Assert.Equal("res://resources/weapons/greatsword_2h.json", snapshot.Equipment?.ProfilePath);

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

        var whitespaceEquipment = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            validId,
            new HealthSnapshot(Current: 5, Max: 10),
            FacingDirection.Right,
            0.0,
            new EquipmentSnapshot("   "));
        Assert.Throws<InvalidOperationException>(() => PawnSnapshotSerializer.Serialize(whitespaceEquipment));

        string whitespaceEquipmentJson = PawnSnapshotSerializer.Serialize(new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            validId,
            new HealthSnapshot(5, 10),
            FacingDirection.Right,
            0.0,
            new EquipmentSnapshot("res://resources/weapons/longsword_1h.json")))
            .Replace("res://resources/weapons/longsword_1h.json", "   ");
        Assert.Throws<InvalidOperationException>(() => PawnSnapshotSerializer.Deserialize(whitespaceEquipmentJson));

        var invalidController = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            validId,
            new HealthSnapshot(Current: 5, Max: 10),
            FacingDirection.Right,
            0.0,
            Controller: new PlayerControllerSnapshot(ActiveSlot: -2));
        Assert.Throws<InvalidOperationException>(() => PawnSnapshotSerializer.Serialize(invalidController));
    }
}
