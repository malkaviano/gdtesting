using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Enemies;
using GdTesting.Scenes.Equipment;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Player;
using GdTesting.Scenes.Projectiles;
using GdTesting.Scenes.World;
using GdTesting.Simulation;
using GdTesting.Simulation.Persistence;
using GdTesting.Simulation.Weapons;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class SceneTransitionSpec
{
    [AfterTest]
    public void ClearTransitionStore()
    {
        OwnershipSpawner.DefaultStore.Clear();
        GameMaster.Instance?.Transitions.Clear();
    }

    [TestCase]
    public async Task SerializedPlayerPawnSnapshotInflatesFreshPlayerInstanceWithVariantAndCooldown()
    {
        ISceneRunner sourceRunner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await sourceRunner.AwaitIdleFrame();

        var sourcePlayer = (Pawn)sourceRunner.Scene();
        var sourceEquipment = (HumanEquipment)sourcePlayer.Equipment;

        AssertBool(((PlayerController)sourcePlayer.Controller!).SelectSlot(0)).IsTrue();
        await sourceRunner.SimulateKeyPressed(Key.Key2).AwaitInputProcessed();
        await sourceRunner.SimulateKeyPressed(Key.Key2).AwaitInputProcessed();
        AssertThat(sourceEquipment.MainWeaponId).IsEqual(WeaponId.Longsword);
        AssertThat(sourceEquipment.OffHandWeaponId).IsEqual(WeaponId.OakShield);

        sourceRunner.SimulateKeyPress(Key.Left);
        await sourceRunner.AwaitMillis(50);
        sourceRunner.SimulateKeyRelease(Key.Left);
        await sourceRunner.AwaitIdleFrame();
        AssertThat(sourcePlayer.Facing).IsEqual(FacingDirection.Left);

        GameMaster.Instance.ApplyHit(new HitInfo(sourcePlayer, sourcePlayer, 7, Vector2.Zero));
        int expectedHealth = sourcePlayer.Health;

        await sourceRunner.SimulateMouseButtonPressed(MouseButton.Left).AwaitInputProcessed();
        for (int i = 0; i < 30 && sourcePlayer.IsAttacking; i++)
        {
            await sourceRunner.AwaitMillis(16);
        }

        AssertBool(sourcePlayer.IsOnCooldown).IsTrue();
        string json = PawnSnapshotSerializer.Serialize(sourcePlayer.CaptureSnapshot());
        PawnSnapshot restored = PawnSnapshotSerializer.Deserialize(json);

        ISceneRunner destRunner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await destRunner.AwaitIdleFrame();

        var destPlayer = (Pawn)destRunner.Scene();
        var destEquipment = (HumanEquipment)destPlayer.Equipment;
        var destController = (PlayerController)destPlayer.Controller!;
        var destSprite = destPlayer.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));

        destPlayer.ApplySnapshot(restored);

        AssertBool(sourcePlayer.Id != Guid.Empty).IsTrue();
        AssertThat(destPlayer.Id).IsEqual(sourcePlayer.Id);
        AssertString(destPlayer.EntityId).IsEqual(sourcePlayer.EntityId);
        AssertInt(destPlayer.Health).IsEqual(expectedHealth);
        AssertInt(destPlayer.MaxHealth).IsEqual(sourcePlayer.MaxHealth);
        AssertThat(destPlayer.Facing).IsEqual(FacingDirection.Left);
        AssertInt(destController.ActiveSlot).IsEqual(1);
        AssertThat(destEquipment.MainWeaponId).IsEqual(WeaponId.Longsword);
        AssertThat(destEquipment.OffHandWeaponId).IsEqual(WeaponId.OakShield);
        AssertString(destSprite.SpriteFrames.ResourcePath).IsEqual("res://assets/sprites/character_1h_longsword_oak_shield_frames.tres");
        AssertBool(destPlayer.IsOnCooldown).IsTrue();
        AssertBool(destPlayer.CanChangeWeapon).IsFalse();

        // Once cooldown expires, ShieldCycle lookup still advances cleanly by OffHandWeaponId.
        await destRunner.AwaitMillis(200);
        AssertBool(destPlayer.CanChangeWeapon).IsTrue();
        await destRunner.SimulateKeyPressed(Key.Key2).AwaitInputProcessed();
        AssertThat(destEquipment.MainWeaponId).IsEqual(WeaponId.Longsword);
        AssertThat(destEquipment.OffHandWeaponId).IsEqual(WeaponId.KiteShield);
    }

    [TestCase]
    public async Task SerializedEnemyPawnSnapshotInflatesFreshOrientedHurtboxEnemy()
    {
        ISceneRunner sourceRunner = ISceneRunner.Load(SpecScenes.Wolf, autoFree: true);
        await sourceRunner.AwaitIdleFrame();

        var sourceWolf = (Pawn)sourceRunner.Scene();
        sourceWolf.SetPhysicsProcess(false);
        sourceWolf.Simulation.SetFacing(FacingDirection.Up);
        sourceWolf.Hurtbox.SetFacing(FacingDirection.Up);
        GameMaster.Instance.ApplyHit(new HitInfo(sourceWolf, sourceWolf, 1, Vector2.Zero));

        string json = PawnSnapshotSerializer.Serialize(sourceWolf.CaptureSnapshot());
        PawnSnapshot restored = PawnSnapshotSerializer.Deserialize(json);
        AssertObject(restored.Controller).IsNull();

        ISceneRunner destRunner = ISceneRunner.Load(SpecScenes.Wolf, autoFree: true);
        await destRunner.AwaitIdleFrame();

        var destWolf = (Pawn)destRunner.Scene();
        destWolf.SetPhysicsProcess(false);
        destWolf.ApplySnapshot(restored);

        AssertBool(sourceWolf.Id != Guid.Empty).IsTrue();
        AssertThat(destWolf.Id).IsEqual(sourceWolf.Id);
        AssertInt(destWolf.Health).IsEqual(sourceWolf.Health);
        AssertThat(destWolf.Facing).IsEqual(FacingDirection.Up);
        AssertThat(destWolf.Hurtbox.ActiveFacing).IsEqual(FacingDirection.Up);
        AssertThat(((MainWeaponEquipment)destWolf.Equipment).MainWeaponId).IsEqual(WeaponId.WolfBite);
        AssertObject(destWolf.Controller).IsInstanceOf<MeleeChaseController>();
    }

    [TestCase]
    public async Task HubToWolfArenaAndBackPreservesPlayerStateThroughNaturalSceneSwap()
    {
        ISceneRunner hubRunner = ISceneRunner.Load(SpecScenes.Hub, autoFree: true);
        await hubRunner.AwaitIdleFrame();

        var hub = hubRunner.Scene();
        SceneTransitionStore store = GameMaster.Instance.Transitions;
        AssertObject(store).IsNotNull();
        store.Clear();

        var hubPlayer = hub.GetNode<Pawn>(SceneNodeNames.Player);
        AssertObject(GameMaster.Instance.Player).IsSame(hubPlayer);
        var hubEquipment = (HumanEquipment)hubPlayer.Equipment;
        ulong hubPlayerId = hubPlayer.GetInstanceId();
        Guid hubPlayerUuid = hubPlayer.Id;
        AssertBool(hubPlayerUuid != Guid.Empty).IsTrue();
        var wolfPad = hub.GetNode<TeleportPad>("WolfPad");

        AssertBool(((PlayerController)hubPlayer.Controller!).SelectSlot(0)).IsTrue();
        await hubRunner.SimulateKeyPressed(Key.Key2).AwaitInputProcessed();
        await hubRunner.SimulateKeyPressed(Key.Key2).AwaitInputProcessed();
        AssertThat(hubEquipment.MainWeaponId).IsEqual(WeaponId.Longsword);
        AssertThat(hubEquipment.OffHandWeaponId).IsEqual(WeaponId.OakShield);

        string? requestedArena = null;
        wolfPad.SceneChanger = path =>
        {
            requestedArena = path;
            return Error.Ok;
        };

        hubPlayer.Position = wolfPad.Position;
        await hubRunner.AwaitMillis(120);

        AssertString(requestedArena ?? string.Empty).IsEqual(SpecScenes.WolfArena);
        AssertBool(store.HasPendingPawnSnapshot).IsTrue();

        // Dispose departing hub cleanly before loading the destination arena fresh.
        hub.QueueFree();
        ISceneRunner arenaRunner = ISceneRunner.Load(SpecScenes.WolfArena, autoFree: true);
        await arenaRunner.AwaitIdleFrame();

        var arena = arenaRunner.Scene();
        AssertBool(store.HasPendingPawnSnapshot).IsFalse();

        Pawn[] arenaPlayers = arena.GetChildren().OfType<Pawn>().Where(p => p.Faction == Faction.Player).ToArray();
        AssertInt(arenaPlayers.Length).IsEqual(1);
        Pawn arenaPlayer = arenaPlayers[0];
        AssertObject(GameMaster.Instance.Player).IsSame(arenaPlayer);
        ulong arenaPlayerId = arenaPlayer.GetInstanceId();
        AssertBool(arenaPlayerId != hubPlayerId).IsTrue();
        AssertThat(arenaPlayer.Id).IsEqual(hubPlayerUuid);

        Pawn arenaWolf = arena.GetNode<Pawn>(SceneNodeNames.Wolf);
        AssertBool(arenaWolf.Id != Guid.Empty).IsTrue();
        AssertBool(arenaWolf.Id != hubPlayerUuid).IsTrue();

        var arenaController = (PlayerController)arenaPlayer.Controller!;
        var arenaEquipment = (HumanEquipment)arenaPlayer.Equipment;
        AssertInt(arenaController.ActiveSlot).IsEqual(1);
        AssertThat(arenaEquipment.MainWeaponId).IsEqual(WeaponId.Longsword);
        AssertThat(arenaEquipment.OffHandWeaponId).IsEqual(WeaponId.OakShield);

        // Take damage, equip crossbow, leave an active bolt in flight + active cooldown, and step onto ReturnPad.
        arena.GetNode<Pawn>(SceneNodeNames.Wolf).SetPhysicsProcess(false);
        GameMaster.Instance.ApplyHit(new HitInfo(arenaPlayer, arenaPlayer, 9, Vector2.Zero));
        int departedHealth = arenaPlayer.Health;

        await arenaRunner.SimulateKeyPressed(Key.Key3).AwaitInputProcessed();
        AssertInt(arenaController.ActiveSlot).IsEqual(2);
        AssertBool(arenaPlayer.TryTriggerAttack()).IsTrue();
        await arenaRunner.AwaitMillis(150);
        AssertInt(arena.GetChildren().OfType<Projectile>().Count()).IsEqual(1);

        var returnPad = arena.GetNode<TeleportPad>(SceneNodeNames.ReturnPad);
        string? requestedHub = null;
        returnPad.SceneChanger = path =>
        {
            requestedHub = path;
            return Error.Ok;
        };

        arenaPlayer.Position = returnPad.Position;
        await arenaRunner.AwaitMillis(120);

        AssertString(requestedHub ?? string.Empty).IsEqual(SpecScenes.Hub);
        AssertBool(store.HasPendingPawnSnapshot).IsTrue();

        // Free arena (including departing player and in-flight projectile) and load a fresh hub.
        arena.QueueFree();
        ISceneRunner returnedHubRunner = ISceneRunner.Load(SpecScenes.Hub, autoFree: true);
        await returnedHubRunner.AwaitIdleFrame();

        var returnedHub = returnedHubRunner.Scene();
        AssertBool(store.HasPendingPawnSnapshot).IsFalse();

        Pawn[] returnedPlayers = returnedHub.GetChildren().OfType<Pawn>().Where(p => p.Faction == Faction.Player).ToArray();
        AssertInt(returnedPlayers.Length).IsEqual(1);
        Pawn returnedPlayer = returnedPlayers[0];
        AssertObject(GameMaster.Instance.Player).IsSame(returnedPlayer);
        AssertBool(returnedPlayer.GetInstanceId() != arenaPlayerId).IsTrue();
        AssertThat(returnedPlayer.Id).IsEqual(hubPlayerUuid);

        var returnedController = (PlayerController)returnedPlayer.Controller!;
        var returnedEquipment = (HumanEquipment)returnedPlayer.Equipment;
        var returnedSprite = returnedPlayer.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));

        AssertInt(returnedPlayer.Health).IsEqual(departedHealth);
        AssertInt(returnedController.ActiveSlot).IsEqual(2);
        AssertThat(returnedEquipment.MainWeaponId).IsEqual(WeaponId.Crossbow);
        AssertThat(returnedEquipment.OffHandWeaponId).IsEqual(WeaponId.None);
        AssertString(returnedSprite.SpriteFrames.ResourcePath).IsEqual("res://assets/sprites/character_xbow_frames.tres");
        AssertBool(returnedPlayer.IsOnCooldown).IsTrue();
        AssertBool(returnedPlayer.CanChangeWeapon).IsFalse();
        AssertInt(returnedHub.GetChildren().OfType<Projectile>().Count()).IsEqual(0);

        // Standing and stepping from the arrival point does not trigger a pad.
        returnedPlayer.Position += Vector2.Right * 4;
        await returnedHubRunner.AwaitMillis(120);
        AssertBool(store.HasPendingPawnSnapshot).IsFalse();
    }

    [TestCase]
    public async Task NewPawnGeneratesUuidOnConstructionAndExposesReadOnlyEditorId()
    {
        var freshWolf = GD.Load<PackedScene>(SpecScenes.Wolf).Instantiate<Pawn>();
        try
        {
            AssertBool(freshWolf.Id != Guid.Empty).IsTrue();
            AssertString(freshWolf.EntityId).IsEqual(freshWolf.Id.ToString());

            ISceneRunner wolfRunnerA = ISceneRunner.Load(SpecScenes.Wolf, autoFree: true);
            ISceneRunner wolfRunnerB = ISceneRunner.Load(SpecScenes.Wolf, autoFree: true);
            await wolfRunnerA.AwaitIdleFrame();

            var wolfA = (Pawn)wolfRunnerA.Scene();
            var wolfB = (Pawn)wolfRunnerB.Scene();
            AssertBool(wolfA.Id != Guid.Empty).IsTrue();
            AssertBool(wolfB.Id != Guid.Empty).IsTrue();
            AssertBool(wolfA.Id != wolfB.Id).IsTrue();
            AssertBool(freshWolf.Id != wolfA.Id).IsTrue();

            Guid restoredId = ValueGenerator.NewUuid(seed: 4242);
            var snapshot = new PawnSnapshot(
                PawnSnapshot.CurrentSchemaVersion,
                restoredId,
                new HealthSnapshot(wolfA.MaxHealth, wolfA.MaxHealth),
                FacingDirection.Left,
                0.0,
                Equipment: null);
            wolfA.ApplySnapshot(snapshot);
            AssertThat(wolfA.Id).IsEqual(restoredId);
            AssertString(wolfA.EntityId).IsEqual(restoredId.ToString());

            var invalidSnapshot = snapshot with { Id = Guid.Empty };
            AssertThrown(() => wolfA.ApplySnapshot(invalidSnapshot)).IsInstanceOf<ArgumentException>();

            Godot.Collections.Dictionary? entityIdProp = wolfA.GetPropertyList()
                .FirstOrDefault(prop => prop["name"].AsStringName() == Pawn.PropertyName.EntityId);
            AssertObject(entityIdProp).IsNotNull();
            var usage = (PropertyUsageFlags)entityIdProp!["usage"].AsInt64();
            AssertBool((usage & PropertyUsageFlags.Editor) != 0).IsTrue();
            AssertBool((usage & PropertyUsageFlags.ReadOnly) != 0).IsTrue();
            AssertBool((usage & PropertyUsageFlags.Storage) == 0).IsTrue();
        }
        finally
        {
            if (GodotObject.IsInstanceValid(freshWolf))
            {
                freshWolf.Free();
            }
        }
    }
}
