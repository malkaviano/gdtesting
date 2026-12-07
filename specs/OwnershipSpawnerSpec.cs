using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Equipment;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.World;
using GdTesting.Simulation;
using GdTesting.Simulation.Equipment;
using GdTesting.Simulation.Persistence;
using GdTesting.Simulation.Weapons;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed partial class OwnershipSpawnerSpec
{
    private static readonly (string ArenaScene, string DirectEnemyNodeName, string ExpectedSpawnId)[] ArenaSpecs =
    [
        (SpecScenes.BrownBearArena, SceneNodeNames.BrownBear, "brown_bear"),
        (SpecScenes.MageArena, "Mage", "mage"),
        (SpecScenes.SkeletonArena, "Skeleton", "skeleton"),
        (SpecScenes.SpiderArena, "Spider", "spider"),
        (SpecScenes.WerewolfArena, "Werewolf", "werewolf"),
        (SpecScenes.WolfArena, SceneNodeNames.Wolf, "wolf"),
    ];

    [AfterTest]
    public void ClearWorldState()
    {
        OwnershipSpawner.DefaultStore.Clear();
        GameMaster.Instance?.Transitions.Clear();
    }

    [TestCase]
    public async Task FreshOwnershipSpawnerSpawnsConfiguredPawnAtMarkerWithInitialFacing()
    {
        var wolfScene = GD.Load<PackedScene>(SpecScenes.Wolf);
        var spawner = new OwnershipSpawner
        {
            Name = "BossSpawner",
            SpawnId = "boss",
            PawnScene = wolfScene,
            InitialFacing = FacingDirection.Left,
            Position = new Vector2(140, 80),
        };

        var room = new Node2D { Name = "FreshBossRoom" };
        room.AddChild(spawner);
        ISceneRunner runner = ISceneRunner.Load(room, autoFree: true);
        await runner.AwaitIdleFrame();

        Pawn[] enemies = room.GetChildren().OfType<Pawn>().Where(p => p.Faction == Faction.Enemy).ToArray();
        AssertInt(enemies.Length).IsEqual(1);
        Pawn wolf = enemies[0];
        AssertThat(wolf.GlobalPosition).IsEqual(new Vector2(140, 80));
        AssertThat(wolf.Facing).IsEqual(FacingDirection.Left);
        AssertThat(wolf.Hurtbox.ActiveFacing).IsEqual(FacingDirection.Left);
        AssertObject(spawner.OwnedPawn).IsSame(wolf);
        AssertInt(spawner.ActivePawns.Count).IsEqual(1);
        AssertObject(spawner.ActivePawns[0]).IsSame(wolf);
        AssertBool(spawner.IsDefeated).IsFalse();
    }

    [TestCase]
    public async Task AliveOwnedPawnSerializesOnSceneExitAndRestoresFullStateAndLastPositionOnReload()
    {
        var mageScene = GD.Load<PackedScene>(SpecScenes.Mage);
        Pawn playerVisit1 = SpecWorld.InstantiatePawn(SpecScenes.Player, new Vector2(20, 80));
        var spawnerVisit1 = new OwnershipSpawner
        {
            Name = "MageSpawner",
            SpawnId = "archmage",
            PawnScene = mageScene,
            InitialFacing = FacingDirection.Right,
            Position = new Vector2(180, 80),
        };

        var roomVisit1 = new Node2D { Name = "MageSanctum" };
        roomVisit1.AddChild(playerVisit1);
        roomVisit1.AddChild(spawnerVisit1);
        ISceneRunner runner1 = ISceneRunner.Load(roomVisit1, autoFree: true);
        await runner1.AwaitIdleFrame();

        Pawn? mage1 = spawnerVisit1.OwnedPawn;
        AssertObject(mage1).IsNotNull();
        mage1!.SetPhysicsProcess(false);
        Guid originalId = mage1.Id;
        ulong originalInstanceId = mage1.GetInstanceId();

        GameMaster.Instance.ApplyHit(new HitInfo(playerVisit1, mage1, 1, Vector2.Zero));
        int expectedHealth = mage1.Health;
        var equipment1 = (HumanEquipment)mage1.Equipment;
        AssertBool(equipment1.Equip(WeaponId.OakShield)).IsTrue();
        AssertBool(equipment1.EquipArmor(ArmorId.Cap)).IsTrue();
        AssertBool(equipment1.EquipArmor(ArmorId.PlateArmor)).IsTrue();
        mage1.SetFacing(FacingDirection.Up);
        var movedPosition = new Vector2(145, 112);
        mage1.GlobalPosition = movedPosition;

        roomVisit1.QueueFree();
        await runner1.AwaitIdleFrame();

        string key = OwnershipSpawnerStateStore.BuildKey("MageSanctum", "archmage");
        AssertBool(OwnershipSpawner.DefaultStore.TryLoad(key, out OwnershipSpawnerState? savedState)).IsTrue();
        AssertObject(savedState).IsNotNull();
        AssertBool(savedState!.IsAlive).IsTrue();
        AssertThat(savedState.PawnId).IsEqual(originalId);
        AssertThat(savedState.LastPosition).IsEqual(new PositionSnapshot(movedPosition.X, movedPosition.Y));
        AssertObject(savedState.Pawn).IsNotNull();

        // Reload the same logical scene with marker still at (180, 80): restored Mage resumes at its persisted LastPosition (145, 112).
        var spawnerVisit2 = new OwnershipSpawner
        {
            Name = "MageSpawner",
            SpawnId = "archmage",
            PawnScene = mageScene,
            InitialFacing = FacingDirection.Right,
            Position = new Vector2(180, 80),
        };
        var roomVisit2 = new Node2D { Name = "MageSanctum" };
        roomVisit2.AddChild(spawnerVisit2);
        ISceneRunner runner2 = ISceneRunner.Load(roomVisit2, autoFree: true);
        await runner2.AwaitIdleFrame();

        Pawn? mage2 = spawnerVisit2.OwnedPawn;
        AssertObject(mage2).IsNotNull();
        AssertBool(mage2!.GetInstanceId() != originalInstanceId).IsTrue();
        AssertThat(mage2.GlobalPosition).IsEqual(movedPosition);
        AssertThat(mage2.Id).IsEqual(originalId);
        AssertInt(mage2.Health).IsEqual(expectedHealth);
        AssertThat(mage2.Facing).IsEqual(FacingDirection.Up);
        AssertThat(mage2.Hurtbox.ActiveFacing).IsEqual(FacingDirection.Up);

        var equipment2 = (HumanEquipment)mage2.Equipment;
        AssertThat(equipment2.OffHandWeaponId).IsEqual(WeaponId.OakShield);
        AssertThat(equipment2.HelmetId).IsEqual(ArmorId.Cap);
        AssertThat(equipment2.CuirassId).IsEqual(ArmorId.PlateArmor);
    }

    [TestCase]
    public async Task DefeatedOwnedPawnStaysDeadAcrossSceneReloads()
    {
        var wolfScene = GD.Load<PackedScene>(SpecScenes.Wolf);

        // 1. Kill pawn and allow queued deletion frame before leaving room.
        Pawn player1 = SpecWorld.InstantiatePawn(SpecScenes.Player, Vector2.Zero);
        var spawner1 = new OwnershipSpawner
        {
            SpawnId = "guardian",
            PawnScene = wolfScene,
            Position = new Vector2(150, 0),
        };
        var crypt1 = new Node2D { Name = "BossCrypt" };
        crypt1.AddChild(player1);
        crypt1.AddChild(spawner1);
        ISceneRunner runner1 = ISceneRunner.Load(crypt1, autoFree: true);
        await runner1.AwaitIdleFrame();

        Pawn? wolf1 = spawner1.OwnedPawn;
        AssertObject(wolf1).IsNotNull();
        wolf1!.SetPhysicsProcess(false);
        wolf1.SetFacing(FacingDirection.Left);
        Guid wolfId = wolf1.Id;
        var defeatedPos = new Vector2(128, 12);
        wolf1.GlobalPosition = defeatedPos;
        GameMaster.Instance.ApplyHit(new HitInfo(player1, wolf1, wolf1.Health, Vector2.Zero));
        await runner1.AwaitIdleFrame();

        AssertInt(crypt1.GetChildren().OfType<Corpse>().Count()).IsEqual(1);
        AssertBool(spawner1.IsDefeated).IsTrue();
        string cryptKey = OwnershipSpawnerStateStore.BuildKey("BossCrypt", "guardian");
        AssertBool(OwnershipSpawner.DefaultStore.TryLoad(cryptKey, out OwnershipSpawnerState? cryptState)).IsTrue();
        AssertBool(cryptState!.IsAlive).IsFalse();
        AssertThat(cryptState.PawnId).IsEqual(wolfId);
        AssertObject(cryptState.Pawn).IsNull();
        AssertThat(cryptState.LastPosition).IsEqual(new PositionSnapshot(defeatedPos.X, defeatedPos.Y));
        AssertObject(cryptState.Corpse).IsNotNull();
        AssertString(cryptState.Corpse!.SpriteFramesPath).IsEqual("res://assets/sprites/wolf_frames.tres");
        AssertThat(cryptState.Corpse.Facing).IsEqual(FacingDirection.Left);
        AssertThat(cryptState.Corpse.Offset).IsEqual(new PositionSnapshot(0.0f, -13.0f));

        crypt1.QueueFree();
        await runner1.AwaitIdleFrame();

        var spawnerReload = new OwnershipSpawner
        {
            SpawnId = "guardian",
            PawnScene = wolfScene,
            Position = new Vector2(150, 0),
        };
        var cryptReload = new Node2D { Name = "BossCrypt" };
        cryptReload.AddChild(spawnerReload);
        ISceneRunner runnerReload = ISceneRunner.Load(cryptReload, autoFree: true);
        await runnerReload.AwaitIdleFrame();

        AssertInt(cryptReload.GetChildren().OfType<Pawn>().Count(p => p.Faction == Faction.Enemy)).IsEqual(0);
        AssertBool(spawnerReload.IsDefeated).IsTrue();
        AssertObject(spawnerReload.OwnedPawn).IsNull();
        Corpse settledCorpse = cryptReload.GetChildren().OfType<Corpse>().Single();
        AssertObject(spawnerReload.RestoredCorpse).IsSame(settledCorpse);
        AssertThat(settledCorpse.GlobalPosition).IsEqual(defeatedPos);
        AssertString(settledCorpse.Animation.ToString()).IsEqual("death_left");
        AssertBool(settledCorpse.IsPlaying()).IsFalse();
        AssertInt(settledCorpse.Frame).IsEqual(4);
        AssertThat(settledCorpse.Offset).IsEqual(new Vector2(0, -13));
        AssertInt(settledCorpse.ZIndex).IsEqual(Corpse.GroundZIndex);

        // Reloading a third time still leaves the settled corpse on the floor without double-saving over it.
        cryptReload.QueueFree();
        await runnerReload.AwaitIdleFrame();

        var spawnerVisit3 = new OwnershipSpawner
        {
            SpawnId = "guardian",
            PawnScene = wolfScene,
            Position = new Vector2(150, 0),
        };
        var cryptVisit3 = new Node2D { Name = "BossCrypt" };
        cryptVisit3.AddChild(spawnerVisit3);
        ISceneRunner runnerVisit3 = ISceneRunner.Load(cryptVisit3, autoFree: true);
        await runnerVisit3.AwaitIdleFrame();

        AssertInt(cryptVisit3.GetChildren().OfType<Pawn>().Count(p => p.Faction == Faction.Enemy)).IsEqual(0);
        Corpse settledCorpse3 = cryptVisit3.GetChildren().OfType<Corpse>().Single();
        AssertThat(settledCorpse3.GlobalPosition).IsEqual(defeatedPos);
        AssertString(settledCorpse3.Animation.ToString()).IsEqual("death_left");
        AssertBool(settledCorpse3.IsPlaying()).IsFalse();
        AssertInt(settledCorpse3.Frame).IsEqual(4);

        // 2. Kill pawn and tear down the room in the same frame before deferred QueueFree finishes.
        Pawn player2 = SpecWorld.InstantiatePawn(SpecScenes.Player, Vector2.Zero);
        var sameFrameSpawner = new OwnershipSpawner
        {
            SpawnId = "guardian",
            PawnScene = wolfScene,
            Position = new Vector2(150, 0),
        };
        var sameFrameCrypt = new Node2D { Name = "SameFrameCrypt" };
        sameFrameCrypt.AddChild(player2);
        sameFrameCrypt.AddChild(sameFrameSpawner);
        ISceneRunner sameFrameRunner = ISceneRunner.Load(sameFrameCrypt, autoFree: true);
        await sameFrameRunner.AwaitIdleFrame();

        Pawn sameFrameWolf = sameFrameSpawner.OwnedPawn!;
        sameFrameWolf.SetPhysicsProcess(false);
        GameMaster.Instance.ApplyHit(new HitInfo(player2, sameFrameWolf, sameFrameWolf.Health, Vector2.Zero));
        sameFrameCrypt.QueueFree();
        await sameFrameRunner.AwaitIdleFrame();

        string sameFrameKey = OwnershipSpawnerStateStore.BuildKey("SameFrameCrypt", "guardian");
        AssertBool(OwnershipSpawner.DefaultStore.TryLoad(sameFrameKey, out OwnershipSpawnerState? sameFrameState)).IsTrue();
        AssertBool(sameFrameState!.IsAlive).IsFalse();
        AssertObject(sameFrameState.Corpse).IsNotNull();

        // 3. Defeated pawn without a death clip persists Corpse = null and spawns no corpse on reload.
        Pawn player3 = SpecWorld.InstantiatePawn(SpecScenes.Player, Vector2.Zero);
        var noDeathSpawner1 = new OwnershipSpawner
        {
            SpawnId = "specter",
            PawnScene = wolfScene,
            Position = new Vector2(150, 0),
        };
        var noDeathRoom1 = new Node2D { Name = "NoDeathCrypt" };
        noDeathRoom1.AddChild(player3);
        noDeathRoom1.AddChild(noDeathSpawner1);
        ISceneRunner noDeathRunner1 = ISceneRunner.Load(noDeathRoom1, autoFree: true);
        await noDeathRunner1.AwaitIdleFrame();

        Pawn noDeathWolf = noDeathSpawner1.OwnedPawn!;
        noDeathWolf.SetPhysicsProcess(false);
        noDeathWolf.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D)).SpriteFrames = new SpriteFrames();
        GameMaster.Instance.ApplyHit(new HitInfo(player3, noDeathWolf, noDeathWolf.Health, Vector2.Zero));
        noDeathRoom1.QueueFree();
        await noDeathRunner1.AwaitIdleFrame();

        string noDeathKey = OwnershipSpawnerStateStore.BuildKey("NoDeathCrypt", "specter");
        AssertBool(OwnershipSpawner.DefaultStore.TryLoad(noDeathKey, out OwnershipSpawnerState? noDeathState)).IsTrue();
        AssertBool(noDeathState!.IsAlive).IsFalse();
        AssertObject(noDeathState.Corpse).IsNull();

        var noDeathSpawner2 = new OwnershipSpawner
        {
            SpawnId = "specter",
            PawnScene = wolfScene,
            Position = new Vector2(150, 0),
        };
        var noDeathRoom2 = new Node2D { Name = "NoDeathCrypt" };
        noDeathRoom2.AddChild(noDeathSpawner2);
        ISceneRunner noDeathRunner2 = ISceneRunner.Load(noDeathRoom2, autoFree: true);
        await noDeathRunner2.AwaitIdleFrame();

        AssertInt(noDeathRoom2.GetChildren().OfType<Corpse>().Count()).IsEqual(0);
        AssertObject(noDeathSpawner2.RestoredCorpse).IsNull();
    }

    [TestCase]
    public async Task MultipleOwnershipSpawnersAndInjectedStoresTrackIndependentStates()
    {
        var wolfScene = GD.Load<PackedScene>(SpecScenes.Wolf);

        Pawn player = SpecWorld.InstantiatePawn(SpecScenes.Player, Vector2.Zero);
        var leftSpawner1 = new OwnershipSpawner
        {
            Name = "LeftSpawner",
            SpawnId = "left_guard",
            PawnScene = wolfScene,
            Position = new Vector2(160, 0),
        };
        var rightSpawner1 = new OwnershipSpawner
        {
            Name = "RightSpawner",
            SpawnId = "right_guard",
            PawnScene = wolfScene,
            Position = new Vector2(220, 0),
        };
        var isolatedStore = new OwnershipSpawnerStateStore();
        var isolatedSpawner = new OwnershipSpawner
        {
            Name = "IsolatedSpawner",
            SpawnId = "left_guard",
            PawnScene = wolfScene,
            StateStore = isolatedStore,
            Position = new Vector2(280, 0),
        };
        var twinRoom1 = new Node2D { Name = "TwinRoom" };
        twinRoom1.AddChild(player);
        twinRoom1.AddChild(leftSpawner1);
        twinRoom1.AddChild(rightSpawner1);
        twinRoom1.AddChild(isolatedSpawner);
        ISceneRunner runner1 = ISceneRunner.Load(twinRoom1, autoFree: true);
        await runner1.AwaitIdleFrame();

        Pawn leftWolf = leftSpawner1.OwnedPawn!;
        Pawn rightWolf = rightSpawner1.OwnedPawn!;
        Pawn isolatedWolf = isolatedSpawner.OwnedPawn!;
        leftWolf.SetPhysicsProcess(false);
        rightWolf.SetPhysicsProcess(false);
        isolatedWolf.SetPhysicsProcess(false);
        Guid rightId = rightWolf.Id;
        Guid isolatedId = isolatedWolf.Id;

        GameMaster.Instance.ApplyHit(new HitInfo(player, leftWolf, leftWolf.Health, Vector2.Zero));
        GameMaster.Instance.ApplyHit(new HitInfo(player, rightWolf, 1, Vector2.Zero));
        twinRoom1.QueueFree();
        await runner1.AwaitIdleFrame();

        AssertInt(isolatedStore.Count).IsEqual(1);
        AssertInt(OwnershipSpawner.DefaultStore.Count).IsEqual(2);

        var leftSpawner2 = new OwnershipSpawner
        {
            Name = "LeftSpawner",
            SpawnId = "left_guard",
            PawnScene = wolfScene,
            Position = new Vector2(160, 0),
        };
        var rightSpawner2 = new OwnershipSpawner
        {
            Name = "RightSpawner",
            SpawnId = "right_guard",
            PawnScene = wolfScene,
            Position = new Vector2(220, 0),
        };
        var isolatedReload = new OwnershipSpawner
        {
            Name = "IsolatedSpawner",
            SpawnId = "left_guard",
            PawnScene = wolfScene,
            StateStore = isolatedStore,
            Position = new Vector2(280, 0),
        };
        var twinRoom2 = new Node2D { Name = "TwinRoom" };
        twinRoom2.AddChild(leftSpawner2);
        twinRoom2.AddChild(rightSpawner2);
        twinRoom2.AddChild(isolatedReload);
        ISceneRunner runner2 = ISceneRunner.Load(twinRoom2, autoFree: true);
        await runner2.AwaitIdleFrame();

        AssertBool(leftSpawner2.IsDefeated).IsTrue();
        AssertObject(leftSpawner2.OwnedPawn).IsNull();
        AssertBool(rightSpawner2.IsDefeated).IsFalse();
        AssertObject(rightSpawner2.OwnedPawn).IsNotNull();
        AssertThat(rightSpawner2.OwnedPawn!.Id).IsEqual(rightId);
        AssertInt(rightSpawner2.OwnedPawn.Health).IsEqual(rightSpawner2.OwnedPawn.MaxHealth - 1);
        AssertObject(isolatedReload.OwnedPawn).IsNotNull();
        AssertThat(isolatedReload.OwnedPawn!.Id).IsEqual(isolatedId);

        // Same SpawnId inside a different scene scope spawns fresh and alive.
        var otherSpawner = new OwnershipSpawner
        {
            Name = "LeftSpawner",
            SpawnId = "left_guard",
            PawnScene = wolfScene,
            Position = new Vector2(160, 0),
        };
        var otherRoom = new Node2D { Name = "OtherRoom" };
        otherRoom.AddChild(otherSpawner);
        ISceneRunner otherRunner = ISceneRunner.Load(otherRoom, autoFree: true);
        await otherRunner.AwaitIdleFrame();

        AssertBool(otherSpawner.IsDefeated).IsFalse();
        AssertObject(otherSpawner.OwnedPawn).IsNotNull();
        AssertInt(otherSpawner.OwnedPawn!.Health).IsEqual(otherSpawner.OwnedPawn.MaxHealth);
    }

    [TestCase]
    public async Task CustomPawnSpawnerSubclassSchedulesStandaloneOnSceneReady()
    {
        var pairSpawner = new PairTestSpawner
        {
            PawnScene = GD.Load<PackedScene>(SpecScenes.Wolf),
            InitialFacing = FacingDirection.Down,
            Position = new Vector2(100, 50),
        };
        var room = new Node2D { Name = "CustomSpawnerRoom" };
        room.AddChild(pairSpawner);
        ISceneRunner runner = ISceneRunner.Load(room, autoFree: true);
        await runner.AwaitIdleFrame();

        AssertInt(pairSpawner.ActivePawns.Count).IsEqual(2);
        AssertThat(pairSpawner.ActivePawns[0].GlobalPosition).IsEqual(new Vector2(84, 50));
        AssertThat(pairSpawner.ActivePawns[1].GlobalPosition).IsEqual(new Vector2(116, 50));
        AssertThat(pairSpawner.ActivePawns[0].Facing).IsEqual(FacingDirection.Down);
        AssertThat(pairSpawner.ActivePawns[1].Facing).IsEqual(FacingDirection.Down);
    }

    [TestCase]
    public void OwnershipSpawnerReportsEmptyDuplicateSpawnIdAndMissingSceneWarnings()
    {
        var wolfScene = GD.Load<PackedScene>(SpecScenes.Wolf);
        var root = new Node2D { Name = "WarnRoom" };
        var spawnerA = new OwnershipSpawner { SpawnId = "", PawnScene = null };
        root.AddChild(spawnerA);

        string[] warningsMissingBoth = spawnerA._GetConfigurationWarnings();
        AssertInt(warningsMissingBoth.Length).IsEqual(2);

        spawnerA.SpawnId = "north_boss";
        spawnerA.PawnScene = wolfScene;
        AssertInt(spawnerA._GetConfigurationWarnings().Length).IsEqual(0);

        var spawnerB = new OwnershipSpawner { SpawnId = "NORTH_BOSS", PawnScene = wolfScene };
        root.AddChild(spawnerB);

        string[] duplicateWarnings = spawnerA._GetConfigurationWarnings();
        AssertInt(duplicateWarnings.Length).IsEqual(1);
        AssertString(duplicateWarnings[0]).Contains("Duplicate OwnershipSpawner SpawnId");

        root.Free();
    }

    [TestCase]
    public async Task AllArenaScenesAuthorOwnershipSpawnerWithoutDirectEnemyAndPersistAcrossReload()
    {
        foreach ((string arenaScene, string directEnemyNodeName, string expectedSpawnId) in ArenaSpecs)
        {
            PackedScene packed = ResourceLoader.Load<PackedScene>(arenaScene);
            AssertObject(packed).IsNotNull();

            SceneState state = packed.GetState();
            int nodeCount = state.GetNodeCount();
            bool hasDirectEnemy = false;
            bool hasEnemySpawner = false;
            for (int i = 0; i < nodeCount; i++)
            {
                string nodeName = state.GetNodeName(i);
                if (nodeName == directEnemyNodeName)
                {
                    hasDirectEnemy = true;
                }

                if (nodeName == "EnemySpawner")
                {
                    hasEnemySpawner = true;
                }
            }

            AssertBool(hasDirectEnemy).IsFalse();
            AssertBool(hasEnemySpawner).IsTrue();

            ISceneRunner runner = ISceneRunner.Load(arenaScene, autoFree: true);
            await runner.AwaitIdleFrame();

            Node root = runner.Scene();
            var spawner = root.GetNode<OwnershipSpawner>("EnemySpawner");
            AssertString(spawner.SpawnId).IsEqual(expectedSpawnId);

            Pawn[] enemies = root.GetChildren().OfType<Pawn>().Where(p => p.Faction == Faction.Enemy).ToArray();
            AssertInt(enemies.Length).IsEqual(1);
            // Allow ~1-2 initial physics chase ticks between SceneRoot.Ready and AwaitIdleFrame returning.
            AssertFloat(enemies[0].GlobalPosition.DistanceTo(spawner.GlobalPosition)).IsLessEqual(4.0f);
            AssertObject(spawner.OwnedPawn).IsSame(enemies[0]);

            root.QueueFree();
            await runner.AwaitIdleFrame();
            OwnershipSpawner.DefaultStore.Clear();
        }

        // Verify persistence (health, UUID, LastPosition) across full scene reload on a real authored arena scene.
        ISceneRunner visit1 = ISceneRunner.Load(SpecScenes.WolfArena, autoFree: true);
        await visit1.AwaitIdleFrame();
        Node arena1 = visit1.Scene();
        var player1 = arena1.GetNode<Pawn>(SceneNodeNames.Player);
        var wolf1 = arena1.GetNode<Pawn>(SceneNodeNames.Wolf);
        wolf1.SetPhysicsProcess(false);
        Guid wolfUuid = wolf1.Id;
        GameMaster.Instance.ApplyHit(new HitInfo(player1, wolf1, 1, Vector2.Zero));
        int expectedHealth = wolf1.Health;
        var persistedPosition = new Vector2(180, 110);
        wolf1.GlobalPosition = persistedPosition;

        arena1.QueueFree();
        await visit1.AwaitIdleFrame();

        ISceneRunner visit2 = ISceneRunner.Load(SpecScenes.WolfArena, autoFree: true);
        await visit2.AwaitIdleFrame();
        Node arena2 = visit2.Scene();
        var wolf2 = arena2.GetNode<Pawn>(SceneNodeNames.Wolf);
        AssertThat(wolf2.Id).IsEqual(wolfUuid);
        AssertInt(wolf2.Health).IsEqual(expectedHealth);
        AssertFloat(wolf2.GlobalPosition.DistanceTo(persistedPosition)).IsLessEqual(4.0f);
    }

    private sealed partial class PairTestSpawner : PawnSpawner
    {
        private readonly List<Pawn> _spawned = [];

        public PackedScene? PawnScene { get; set; }
        public FacingDirection InitialFacing { get; set; } = FacingDirection.Down;

        public override IReadOnlyList<Pawn> ActivePawns => _spawned;

        public override IReadOnlyList<Pawn> SpawnInto(Node sceneRoot)
        {
            if (PawnScene is null || _spawned.Count > 0)
            {
                return _spawned;
            }

            _spawned.Add(InstantiateAndAddPawn(sceneRoot, PawnScene, GlobalPosition + Vector2.Left * 16, InitialFacing));
            _spawned.Add(InstantiateAndAddPawn(sceneRoot, PawnScene, GlobalPosition + Vector2.Right * 16, InitialFacing));
            return _spawned;
        }
    }
}
