using System;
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
public sealed partial class PlayerStartSpec
{
    private static readonly string[] MapScenes =
    [
        SpecScenes.Hub,
        SpecScenes.BrownBearArena,
        SpecScenes.SkeletonArena,
        SpecScenes.SpiderArena,
        SpecScenes.WerewolfArena,
        SpecScenes.WolfArena,
        SpecScenes.ZombieArena,
        SpecScenes.MageArena,
        SpecScenes.VillageYard,
    ];

    [AfterTest]
    public void ClearWorldState()
    {
        OwnershipSpawner.DefaultStore.Clear();
        GameMaster.Instance?.Transitions.Clear();
    }

    [TestCase]
    public async Task AllMapScenesAuthorPlayerStartWithoutDirectPlayerInstanceAndPlaceAtRuntime()
    {
        AssertObject(typeof(PlayerStart).GetProperty("PlayerScene")).IsNull();

        foreach (string scenePath in MapScenes)
        {
            PackedScene packed = ResourceLoader.Load<PackedScene>(scenePath);
            AssertObject(packed).IsNotNull();

            SceneState state = packed.GetState();
            int nodeCount = state.GetNodeCount();
            bool hasPlayerStart = false;
            bool hasDirectPlayer = false;
            for (int i = 0; i < nodeCount; i++)
            {
                string nodeName = state.GetNodeName(i);
                if (nodeName == SceneNodeNames.Player)
                {
                    hasDirectPlayer = true;
                }

                if (nodeName == nameof(PlayerStart))
                {
                    hasPlayerStart = true;
                }
            }

            AssertBool(hasDirectPlayer).IsFalse();
            AssertBool(hasPlayerStart).IsTrue();

            ISceneRunner runner = ISceneRunner.Load(scenePath, autoFree: true);
            await runner.AwaitIdleFrame();

            Node root = runner.Scene();
            Pawn[] players = root.GetChildren().OfType<Pawn>().Where(p => p.Faction == Faction.Ally).ToArray();
            AssertInt(players.Length).IsEqual(1);
            var start = root.GetNode<PlayerStart>(nameof(PlayerStart));
            AssertThat(players[0].GlobalPosition).IsEqual(start.GlobalPosition);
            AssertObject(GameMaster.Instance.Player).IsSame(players[0]);

            root.QueueFree();
            await runner.AwaitIdleFrame();
            AssertObject(GameMaster.Instance.Player).IsNull();
        }
    }

    [TestCase]
    public async Task MultiStartMapSelectsDefaultStartAppliesFacingHydratesSnapshotAndClearsPlayerPointerOnExit()
    {
        var tree = (SceneTree)Engine.GetMainLoop();

        static Node2D CreateTwoStartMap()
        {
            var root = new Node2D { Name = "MultiStartMap" };
            root.AddChild(new PlayerStart
            {
                Name = "DefaultStart",
                StartId = SceneTransitionStore.DefaultStartId,
                InitialFacing = FacingDirection.Left,
                Position = new Vector2(40, 60),
            });
            root.AddChild(new PlayerStart
            {
                Name = "EastStart",
                StartId = "east_gate",
                InitialFacing = FacingDirection.Down,
                Position = new Vector2(220, 80),
            });
            return root;
        }

        // 1. Fresh entry without snapshot picks "default", applies InitialFacing, and updates GameMaster.Player.
        Node2D freshMap = CreateTwoStartMap();
        try
        {
            tree.Root.AddChild(freshMap);
            await freshMap.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            var player = freshMap.GetNode<Pawn>(SceneNodeNames.Player);
            AssertObject(GameMaster.Instance.Player).IsSame(player);
            AssertThat(player.GlobalPosition).IsEqual(new Vector2(40, 60));
            AssertThat(player.Facing).IsEqual(FacingDirection.Left);
            AssertThat(player.Hurtbox.ActiveFacing).IsEqual(FacingDirection.Left);
        }
        finally
        {
            freshMap.QueueFree();
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        AssertObject(GameMaster.Instance.Player).IsNull();

        // 2. Entry with staged snapshot and no matching ISceneEntry falls back cleanly to "default" start and hydrates state.
        Guid playerId = ValueGenerator.NewUuid(seed: 909);
        var snapshot = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            playerId,
            new HealthSnapshot(33, 50),
            FacingDirection.Up,
            0.0,
            new EquipmentSnapshot(WeaponId.Longsword, WeaponId.OakShield, ArmorId.Cap, ArmorId.PlateArmor, ArmorId.None, ArmorId.None),
            new PlayerControllerSnapshot(ActiveSlot: 1));
        GameMaster.Instance.Transitions.StagePawnSnapshot(snapshot, new SceneTransitionContext(SpecScenes.Hub));

        Node2D targetMap = CreateTwoStartMap();
        try
        {
            tree.Root.AddChild(targetMap);
            await targetMap.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            var player = targetMap.GetNode<Pawn>(SceneNodeNames.Player);
            var equipment = (HumanEquipment)player.Equipment;
            AssertObject(GameMaster.Instance.Player).IsSame(player);
            AssertThat(player.GlobalPosition).IsEqual(new Vector2(40, 60));
            AssertThat(player.Id).IsEqual(playerId);
            AssertInt(player.Health).IsEqual(33);
            AssertThat(player.Facing).IsEqual(FacingDirection.Up);
            AssertThat(equipment.MainWeaponId).IsEqual(WeaponId.Longsword);
            AssertThat(equipment.HelmetId).IsEqual(ArmorId.Cap);
            AssertThat(equipment.CuirassId).IsEqual(ArmorId.PlateArmor);
            AssertBool(GameMaster.Instance.Transitions.HasPendingPawnSnapshot).IsFalse();
            AssertObject(GameMaster.Instance.Transitions.PendingTransition).IsNull();
        }
        finally
        {
            targetMap.QueueFree();
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        AssertObject(GameMaster.Instance.Player).IsNull();
    }

    [TestCase]
    public async Task TeleportPadTransitionsBySceneLinkAndPreservesSnapshot()
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        try
        {
            Node hub = await SpecSceneTree.LoadCurrentSceneAsync(SpecScenes.Hub);
            var player = hub.GetNode<Pawn>(SceneNodeNames.Player);
            var bearPad = hub.GetNode<TeleportPad>(SceneNodeNames.BearPad);

            Guid playerId = player.Id;
            GameMaster.Instance.ApplyHit(new HitInfo(player, player, 7, Vector2.Zero));
            int departedHealth = player.Health;

            player.Position = bearPad.Position;
            Node arena = await SpecSceneTree.AwaitCurrentSceneAsync(SpecScenes.BrownBearArena, departingScene: hub);

            var enteredPlayer = arena.GetNode<Pawn>(SceneNodeNames.Player);
            var returnPad = arena.GetNode<TeleportPad>(SceneNodeNames.ReturnPad);
            var playerStart = arena.GetNode<PlayerStart>(nameof(PlayerStart));
            AssertThat(enteredPlayer.Id).IsEqual(playerId);
            AssertInt(enteredPlayer.Health).IsEqual(departedHealth);
            AssertFloat(enteredPlayer.GlobalPosition.DistanceTo(returnPad.GlobalPosition)).IsEqualApprox(returnPad.EntryRadius, 0.5f);
            AssertBool(enteredPlayer.GlobalPosition.IsEqualApprox(playerStart.GlobalPosition)).IsFalse();
            AssertBool(GameMaster.Instance.Transitions.HasPendingPawnSnapshot).IsFalse();
            AssertObject(GameMaster.Instance.Transitions.PendingTransition).IsNull();
        }
        finally
        {
            await SpecSceneTree.ClearCurrentSceneAsync();
        }
    }

    [TestCase]
    public async Task SceneEntryTakesPriorityOverPlayerStartSupportsUidPathsAndCustomEntries()
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        Guid playerId = ValueGenerator.NewUuid(seed: 5150);
        var snapshot = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            playerId,
            new HealthSnapshot(44, 50),
            FacingDirection.Left,
            0.0,
            new EquipmentSnapshot(WeaponId.Longsword, WeaponId.OakShield),
            new PlayerControllerSnapshot(ActiveSlot: 1));

        // 1. TeleportPad matches incoming SourceScenePath even when authored as a UID path, overrides PlayerStart, preserves facing, and does not retrigger.
        string bearArenaUid = ResourceUid.PathToUid(SpecScenes.BrownBearArena);
        AssertString(bearArenaUid).StartsWith("uid://");

        GameMaster.Instance.Transitions.StagePawnSnapshot(
            snapshot,
            new SceneTransitionContext(SpecScenes.BrownBearArena));
        var multiPadMap = new Node2D { Name = "MultiPadEntryMap" };
        multiPadMap.AddChild(new PlayerStart
        {
            StartId = SceneTransitionStore.DefaultStartId,
            InitialFacing = FacingDirection.Right,
            Position = new Vector2(20, 20),
        });
        TeleportPad wolfPad = SpecWorld.InstantiateTeleportPad(new Vector2(120, 60));
        wolfPad.TargetScenePath = SpecScenes.WolfArena;
        wolfPad.EntryRadius = 24.0f;
        multiPadMap.AddChild(wolfPad);

        TeleportPad bearPad = SpecWorld.InstantiateTeleportPad(new Vector2(220, 140));
        bearPad.TargetScenePath = bearArenaUid;
        bearPad.EntryRadius = 24.0f;
        multiPadMap.AddChild(bearPad);

        try
        {
            tree.Root.AddChild(multiPadMap);
            await multiPadMap.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            var player = multiPadMap.GetNode<Pawn>(SceneNodeNames.Player);
            AssertObject(GameMaster.Instance.Player).IsSame(player);
            AssertFloat(player.GlobalPosition.DistanceTo(bearPad.GlobalPosition)).IsEqualApprox(24.0f, 0.5f);
            AssertBool(player.GlobalPosition.DistanceTo(wolfPad.GlobalPosition) > 40.0f).IsTrue();
            AssertThat(player.Facing).IsEqual(FacingDirection.Left);

            await multiPadMap.ToSignal(tree, SceneTree.SignalName.PhysicsFrame);
            await multiPadMap.ToSignal(tree, SceneTree.SignalName.PhysicsFrame);
            AssertBool(GameMaster.Instance.Transitions.HasPendingPawnSnapshot).IsFalse();
            AssertObject(tree.CurrentScene).IsNull();
        }
        finally
        {
            if (GodotObject.IsInstanceValid(multiPadMap))
            {
                multiPadMap.QueueFree();
            }

            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            await SpecSceneTree.ClearCurrentSceneAsync();
        }

        // 2. Custom ISceneEntry (e.g., Door/Staircase) resolves its own pose and optional facing override without touching PlayerStore.
        GameMaster.Instance.Transitions.StagePawnSnapshot(
            snapshot,
            new SceneTransitionContext(SpecScenes.Hub));
        var doorMap = new Node2D { Name = "DoorEntryMap" };
        doorMap.AddChild(new PlayerStart
        {
            StartId = SceneTransitionStore.DefaultStartId,
            InitialFacing = FacingDirection.Right,
            Position = new Vector2(20, 20),
        });
        var door = new DoorTestEntry
        {
            ForcedFacing = FacingDirection.Down,
            Position = new Vector2(140, 48),
        };
        doorMap.AddChild(door);

        try
        {
            tree.Root.AddChild(doorMap);
            await doorMap.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            var player = doorMap.GetNode<Pawn>(SceneNodeNames.Player);
            AssertThat(player.GlobalPosition).IsEqual(new Vector2(140, 68));
            AssertThat(player.Facing).IsEqual(FacingDirection.Down);
        }
        finally
        {
            doorMap.QueueFree();
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
    }

    [TestCase]
    public void PlayerStartReportsEmptyAndDuplicateStartIdWarnings()
    {
        var root = new Node2D { Name = "WarnMap" };
        var startA = new PlayerStart { StartId = "" };
        root.AddChild(startA);
        AssertInt(startA._GetConfigurationWarnings().Length).IsEqual(1);

        startA.StartId = "north";
        var startB = new PlayerStart { StartId = "NORTH" };
        root.AddChild(startB);

        string[] warnings = startA._GetConfigurationWarnings();
        AssertInt(warnings.Length).IsEqual(1);
        AssertString(warnings[0]).Contains("Duplicate PlayerStart StartId");

        root.Free();
    }

    private sealed partial class DoorTestEntry : Marker2D, ISceneEntry
    {
        public FacingDirection? ForcedFacing { get; set; }

        public override void _Ready()
        {
            GameMaster.Instance?.PlayerStore.RegisterEntry(this);
        }

        public EntryMatch Match(SceneTransitionContext context) => EntryMatch.Default;

        public EntryPose ResolveEntryPose() =>
            new(GlobalPosition + new Vector2(0, 20), ForcedFacing, OverrideSnapshotFacing: ForcedFacing is not null);
    }
}
