using GdTesting.Simulation.Equipment;
using GdTesting.Simulation.Persistence;
using GdTesting.Simulation.Weapons;
using Xunit;

namespace GdTesting.Simulation.Tests;

public sealed class OwnershipSpawnerStateTests
{
    [Fact]
    public void BuildKeyTrimsNormalizesCaseLookupAndRejectsEmptyArguments()
    {
        string key = OwnershipSpawnerStateStore.BuildKey("  res://scenes/arenas/wolf_arena.tscn  ", "  Boss_Wolf  ");
        Assert.Equal("res://scenes/arenas/wolf_arena.tscn::Boss_Wolf", key);

        var store = new OwnershipSpawnerStateStore();
        Guid id = ValueGenerator.NewUuid(seed: 11);
        store.Save(key, new OwnershipSpawnerState(
            OwnershipSpawnerState.CurrentSchemaVersion,
            id,
            IsAlive: false,
            LastPosition: new PositionSnapshot(12.5f, 34.0f)));

        Assert.True(store.TryLoad("RES://SCENES/ARENAS/WOLF_ARENA.TSCN::boss_wolf", out OwnershipSpawnerState? loaded));
        Assert.NotNull(loaded);
        Assert.False(loaded!.IsAlive);
        Assert.Equal(id, loaded.PawnId);

        Assert.Throws<ArgumentException>(() => OwnershipSpawnerStateStore.BuildKey("   ", "boss"));
        Assert.Throws<ArgumentException>(() => OwnershipSpawnerStateStore.BuildKey("scene", ""));
    }

    [Fact]
    public void AliveStateRoundTripsJsonAndStoreWithLastPositionAndPawnSnapshot()
    {
        var store = new OwnershipSpawnerStateStore();
        Guid mageId = ValueGenerator.NewUuid(seed: 22);
        var pawnSnapshot = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            mageId,
            new HealthSnapshot(Current: 2, Max: 4),
            FacingDirection.Up,
            AttackCooldownRemainingSeconds: 1.75,
            new EquipmentSnapshot(
                WeaponId.MageStaff,
                WeaponId.OakShield,
                ArmorId.Cap,
                ArmorId.PlateArmor,
                ArmorId.LeatherPants,
                ArmorId.RangerBoots),
            new PlayerControllerSnapshot(ActiveSlot: 2));
        var state = new OwnershipSpawnerState(
            OwnershipSpawnerState.CurrentSchemaVersion,
            mageId,
            IsAlive: true,
            new PositionSnapshot(145.5f, 112.25f),
            pawnSnapshot);

        string json = OwnershipSpawnerStateSerializer.Serialize(state);
        Assert.Equal(state, OwnershipSpawnerStateSerializer.Deserialize(json));

        string key = OwnershipSpawnerStateStore.BuildKey("res://scenes/arenas/mage_arena.tscn", "mage");
        store.Save(key, state);

        Assert.Equal(1, store.Count);
        Assert.True(store.TryGetJson(key, out string? rawJson));
        Assert.Contains("\"IsAlive\": true", rawJson);
        Assert.Contains("\"LastPosition\"", rawJson);

        Assert.True(store.TryLoad(key, out OwnershipSpawnerState? restored));
        Assert.Equal(state, restored);
    }

    [Fact]
    public void DefeatedStateOverwritesEarlierAliveStateAndPreservesLastPosition()
    {
        var store = new OwnershipSpawnerStateStore();
        Guid wolfId = ValueGenerator.NewUuid(seed: 33);
        string key = OwnershipSpawnerStateStore.BuildKey("res://scenes/arenas/wolf_arena.tscn", "wolf");

        store.Save(key, new OwnershipSpawnerState(
            OwnershipSpawnerState.CurrentSchemaVersion,
            wolfId,
            IsAlive: true,
            new PositionSnapshot(210.0f, 96.0f),
            new PawnSnapshot(
                PawnSnapshot.CurrentSchemaVersion,
                wolfId,
                new HealthSnapshot(1, 2),
                FacingDirection.Left,
                0.25,
                new EquipmentSnapshot(WeaponId.WolfBite))));

        var corpse = new CorpseSnapshot(
            "res://assets/sprites/wolf_frames.tres",
            FacingDirection.Left,
            new PositionSnapshot(0.0f, -13.0f),
            new PositionSnapshot(1.0f, 1.0f));
        var defeated = new OwnershipSpawnerState(
            OwnershipSpawnerState.CurrentSchemaVersion,
            wolfId,
            IsAlive: false,
            new PositionSnapshot(198.0f, 88.0f),
            Pawn: null,
            Corpse: corpse);
        store.Save(key, defeated);

        Assert.True(store.TryLoad(key, out OwnershipSpawnerState? loaded));
        Assert.Equal(defeated, loaded);
        Assert.False(loaded!.IsAlive);
        Assert.Null(loaded.Pawn);
        Assert.Equal(corpse, loaded.Corpse);
        Assert.Equal(new PositionSnapshot(198.0f, 88.0f), loaded.LastPosition);
    }

    [Fact]
    public void SerializerRejectsInvalidVersionUuidPositionAndLifeInvariants()
    {
        Guid validId = ValueGenerator.NewUuid(seed: 44);
        var validPawn = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            validId,
            new HealthSnapshot(2, 2),
            FacingDirection.Right,
            0.0);

        Assert.Throws<InvalidOperationException>(() => OwnershipSpawnerStateSerializer.Serialize(
            new OwnershipSpawnerState(99, validId, IsAlive: false)));

        Assert.Throws<InvalidOperationException>(() => OwnershipSpawnerStateSerializer.Serialize(
            new OwnershipSpawnerState(OwnershipSpawnerState.CurrentSchemaVersion, Guid.Empty, IsAlive: false)));

        Assert.Throws<InvalidOperationException>(() => OwnershipSpawnerStateSerializer.Serialize(
            new OwnershipSpawnerState(
                OwnershipSpawnerState.CurrentSchemaVersion,
                validId,
                IsAlive: false,
                new PositionSnapshot(float.NaN, 0.0f))));

        Assert.Throws<InvalidOperationException>(() => OwnershipSpawnerStateSerializer.Serialize(
            new OwnershipSpawnerState(
                OwnershipSpawnerState.CurrentSchemaVersion,
                validId,
                IsAlive: false,
                new PositionSnapshot(1.0f, float.PositiveInfinity))));

        Assert.Throws<InvalidOperationException>(() => OwnershipSpawnerStateSerializer.Serialize(
            new OwnershipSpawnerState(
                OwnershipSpawnerState.CurrentSchemaVersion,
                validId,
                IsAlive: true,
                new PositionSnapshot(10.0f, 20.0f),
                Pawn: null)));

        Assert.Throws<InvalidOperationException>(() => OwnershipSpawnerStateSerializer.Serialize(
            new OwnershipSpawnerState(
                OwnershipSpawnerState.CurrentSchemaVersion,
                ValueGenerator.NewUuid(seed: 45),
                IsAlive: true,
                new PositionSnapshot(10.0f, 20.0f),
                validPawn)));

        Assert.Throws<InvalidOperationException>(() => OwnershipSpawnerStateSerializer.Serialize(
            new OwnershipSpawnerState(
                OwnershipSpawnerState.CurrentSchemaVersion,
                validId,
                IsAlive: false,
                new PositionSnapshot(10.0f, 20.0f),
                validPawn)));

        var validCorpse = new CorpseSnapshot(
            "res://assets/sprites/wolf_frames.tres",
            FacingDirection.Right,
            new PositionSnapshot(0.0f, -13.0f),
            new PositionSnapshot(1.0f, 1.0f));

        Assert.Throws<InvalidOperationException>(() => OwnershipSpawnerStateSerializer.Serialize(
            new OwnershipSpawnerState(
                OwnershipSpawnerState.CurrentSchemaVersion,
                validId,
                IsAlive: true,
                new PositionSnapshot(10.0f, 20.0f),
                validPawn,
                validCorpse)));

        Assert.Throws<InvalidOperationException>(() => OwnershipSpawnerStateSerializer.Serialize(
            new OwnershipSpawnerState(
                OwnershipSpawnerState.CurrentSchemaVersion,
                validId,
                IsAlive: false,
                Corpse: validCorpse with { SpriteFramesPath = "   " })));

        Assert.Throws<InvalidOperationException>(() => OwnershipSpawnerStateSerializer.Serialize(
            new OwnershipSpawnerState(
                OwnershipSpawnerState.CurrentSchemaVersion,
                validId,
                IsAlive: false,
                Corpse: validCorpse with { Facing = (FacingDirection)99 })));

        Assert.Throws<InvalidOperationException>(() => OwnershipSpawnerStateSerializer.Serialize(
            new OwnershipSpawnerState(
                OwnershipSpawnerState.CurrentSchemaVersion,
                validId,
                IsAlive: false,
                Corpse: validCorpse with { Offset = null! })));

        Assert.Throws<InvalidOperationException>(() => OwnershipSpawnerStateSerializer.Serialize(
            new OwnershipSpawnerState(
                OwnershipSpawnerState.CurrentSchemaVersion,
                validId,
                IsAlive: false,
                Corpse: validCorpse with { Scale = new PositionSnapshot(float.NaN, 1.0f) })));
    }

    [Fact]
    public void StoreSerializeAndLoadSerializedRoundTripsAndRollsBackAtomicallyOnInvalidEntry()
    {
        var source = new OwnershipSpawnerStateStore();
        Guid aliveId = ValueGenerator.NewUuid(seed: 55);
        Guid deadId = ValueGenerator.NewUuid(seed: 66);
        string aliveKey = OwnershipSpawnerStateStore.BuildKey("Sanctum", "warden");
        string deadKey = OwnershipSpawnerStateStore.BuildKey("Crypt", "guardian");

        var aliveState = new OwnershipSpawnerState(
            OwnershipSpawnerState.CurrentSchemaVersion,
            aliveId,
            IsAlive: true,
            new PositionSnapshot(64.0f, 48.0f),
            new PawnSnapshot(
                PawnSnapshot.CurrentSchemaVersion,
                aliveId,
                new HealthSnapshot(3, 5),
                FacingDirection.Down,
                0.5,
                new EquipmentSnapshot(WeaponId.SkeletonAxe)));
        var deadState = new OwnershipSpawnerState(
            OwnershipSpawnerState.CurrentSchemaVersion,
            deadId,
            IsAlive: false,
            new PositionSnapshot(120.0f, 96.0f),
            Corpse: new CorpseSnapshot(
                "res://assets/sprites/skeleton_frames.tres",
                FacingDirection.Down,
                new PositionSnapshot(0.0f, -14.0f),
                new PositionSnapshot(1.0f, 1.0f)));

        source.Save(aliveKey, aliveState);
        source.Save(deadKey, deadState);

        string storeJson = source.Serialize();

        var target = new OwnershipSpawnerStateStore();
        target.LoadSerialized(storeJson);

        Assert.Equal(2, target.Count);
        Assert.True(target.TryLoad(aliveKey, out OwnershipSpawnerState? restoredAlive));
        Assert.Equal(aliveState, restoredAlive);
        Assert.True(target.TryLoad(deadKey, out OwnershipSpawnerState? restoredDead));
        Assert.Equal(deadState, restoredDead);

        string corruptedPayload = storeJson.Replace(deadId.ToString(), Guid.Empty.ToString());
        Assert.Throws<InvalidOperationException>(() => target.LoadSerialized(corruptedPayload));
        Assert.Equal(2, target.Count);
        Assert.True(target.TryLoad(aliveKey, out OwnershipSpawnerState? stillAlive));
        Assert.Equal(aliveState, stillAlive);
    }
}
