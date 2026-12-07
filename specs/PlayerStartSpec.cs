using System;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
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
public sealed class PlayerStartSpec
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
            Pawn[] players = root.GetChildren().OfType<Pawn>().Where(p => p.Faction == Faction.Player).ToArray();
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
    public async Task MultiStartMapSelectsDefaultOrTargetStartAppliesFacingHydratesSnapshotAndClearsPlayerPointerOnExit()
    {
        var tree = (SceneTree)Engine.GetMainLoop();

        static Node2D CreateTwoStartMap()
        {
            var root = new Node2D { Name = "MultiStartMap" };
            root.AddChild(new PlayerStart
            {
                Name = "DefaultStart",
                StartId = SceneTransitionStore.DefaultSpawnId,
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

        // 2. Entry with staged snapshot targeting "east_gate" places player at east_gate and preserves snapshot state.
        Guid playerId = ValueGenerator.NewUuid(seed: 909);
        var snapshot = new PawnSnapshot(
            PawnSnapshot.CurrentSchemaVersion,
            playerId,
            new HealthSnapshot(33, 50),
            FacingDirection.Up,
            0.0,
            new EquipmentSnapshot(WeaponId.Longsword, WeaponId.OakShield, ArmorId.Cap, ArmorId.PlateArmor, ArmorId.None, ArmorId.None),
            new PlayerControllerSnapshot(ActiveSlot: 1));
        GameMaster.Instance.Transitions.StagePawnSnapshot(snapshot, "east_gate");

        Node2D targetMap = CreateTwoStartMap();
        try
        {
            tree.Root.AddChild(targetMap);
            await targetMap.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            var player = targetMap.GetNode<Pawn>(SceneNodeNames.Player);
            var equipment = (HumanEquipment)player.Equipment;
            AssertObject(GameMaster.Instance.Player).IsSame(player);
            AssertThat(player.GlobalPosition).IsEqual(new Vector2(220, 80));
            AssertThat(player.Id).IsEqual(playerId);
            AssertInt(player.Health).IsEqual(33);
            AssertThat(player.Facing).IsEqual(FacingDirection.Up);
            AssertThat(equipment.MainWeaponId).IsEqual(WeaponId.Longsword);
            AssertThat(equipment.HelmetId).IsEqual(ArmorId.Cap);
            AssertThat(equipment.CuirassId).IsEqual(ArmorId.PlateArmor);
            AssertBool(GameMaster.Instance.Transitions.HasPendingPawnSnapshot).IsFalse();
            AssertObject(GameMaster.Instance.Transitions.PendingSpawnId).IsNull();
        }
        finally
        {
            targetMap.QueueFree();
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        AssertObject(GameMaster.Instance.Player).IsNull();

        // 3. Unknown targetStartId falls back cleanly to "default".
        GameMaster.Instance.Transitions.StagePawnSnapshot(snapshot, "nonexistent");
        Node2D fallbackMap = CreateTwoStartMap();
        try
        {
            tree.Root.AddChild(fallbackMap);
            await fallbackMap.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            var player = fallbackMap.GetNode<Pawn>(SceneNodeNames.Player);
            AssertObject(GameMaster.Instance.Player).IsSame(player);
            AssertThat(player.GlobalPosition).IsEqual(new Vector2(40, 60));
            AssertInt(player.Health).IsEqual(33);
        }
        finally
        {
            fallbackMap.QueueFree();
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        AssertObject(GameMaster.Instance.Player).IsNull();
    }

    [TestCase]
    public async Task TeleportPadStagesConfiguredTargetStartIdAlongsideSnapshot()
    {
        Pawn player = SpecWorld.InstantiatePawn(SpecScenes.Player);
        TeleportPad bearPad = SpecWorld.InstantiateTeleportPad(Vector2.Right * 120);
        bearPad.TargetScenePath = SpecScenes.BrownBearArena;
        bearPad.TargetStartId = "east_gate";
        bearPad.SceneChanger = _ => Error.Ok;
        (ISceneRunner runner, _) = await SpecWorld.CreateWorldAsync(player, bearPad);

        player.Position = bearPad.Position;
        await runner.AwaitMillis(120);

        AssertBool(GameMaster.Instance.Transitions.HasPendingPawnSnapshot).IsTrue();
        AssertString(GameMaster.Instance.Transitions.PendingSpawnId ?? string.Empty).IsEqual("east_gate");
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
}
