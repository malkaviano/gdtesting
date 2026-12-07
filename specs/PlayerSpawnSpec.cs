using System;
using System.Collections.Generic;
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
public sealed class PlayerSpawnSpec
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
    public void ClearTransitions()
    {
        OwnershipSpawner.DefaultStore.Clear();
        GameMaster.Instance?.Transitions.Clear();
    }

    [TestCase]
    public async Task AllMapScenesAuthorPlayerSpawnWithoutDirectPlayerInstanceAndSpawnAtRuntime()
    {
        foreach (string scenePath in MapScenes)
        {
            PackedScene packed = ResourceLoader.Load<PackedScene>(scenePath);
            AssertObject(packed).IsNotNull();

            SceneState state = packed.GetState();
            int nodeCount = state.GetNodeCount();
            bool hasPlayerSpawn = false;
            bool hasDirectPlayer = false;
            for (int i = 0; i < nodeCount; i++)
            {
                string nodeName = state.GetNodeName(i);
                if (nodeName == SceneNodeNames.Player)
                {
                    hasDirectPlayer = true;
                }

                if (nodeName == nameof(PlayerSpawn))
                {
                    hasPlayerSpawn = true;
                }
            }

            AssertBool(hasDirectPlayer).IsFalse();
            AssertBool(hasPlayerSpawn).IsTrue();

            ISceneRunner runner = ISceneRunner.Load(scenePath, autoFree: true);
            await runner.AwaitIdleFrame();

            Node root = runner.Scene();
            Pawn[] players = root.GetChildren().OfType<Pawn>().Where(p => p.Faction == Faction.Player).ToArray();
            AssertInt(players.Length).IsEqual(1);
            var spawn = root.GetNode<PlayerSpawn>(nameof(PlayerSpawn));
            AssertThat(players[0].GlobalPosition).IsEqual(spawn.GlobalPosition);
        }
    }

    [TestCase]
    public async Task MultiSpawnMapSelectsDefaultOrTargetSpawnAppliesFacingAndHydratesSnapshot()
    {
        var tree = (SceneTree)Engine.GetMainLoop();

        static Node2D CreateTwoSpawnMap()
        {
            var root = new Node2D { Name = "MultiSpawnMap" };
            root.AddChild(new PlayerSpawn
            {
                Name = "DefaultSpawn",
                SpawnId = SceneTransitionStore.DefaultSpawnId,
                InitialFacing = FacingDirection.Left,
                Position = new Vector2(40, 60),
            });
            root.AddChild(new PlayerSpawn
            {
                Name = "EastSpawn",
                SpawnId = "east_gate",
                InitialFacing = FacingDirection.Down,
                Position = new Vector2(220, 80),
            });
            return root;
        }

        // 1. Fresh entry without snapshot picks "default" and applies InitialFacing.
        Node2D freshMap = CreateTwoSpawnMap();
        try
        {
            tree.Root.AddChild(freshMap);
            await freshMap.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            var player = freshMap.GetNode<Pawn>(SceneNodeNames.Player);
            AssertThat(player.GlobalPosition).IsEqual(new Vector2(40, 60));
            AssertThat(player.Facing).IsEqual(FacingDirection.Left);
            AssertThat(player.Hurtbox.ActiveFacing).IsEqual(FacingDirection.Left);
        }
        finally
        {
            freshMap.QueueFree();
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        // 2. Entry with staged snapshot targeting "east_gate" spawns at east_gate and preserves snapshot state.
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

        Node2D targetMap = CreateTwoSpawnMap();
        try
        {
            tree.Root.AddChild(targetMap);
            await targetMap.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            var player = targetMap.GetNode<Pawn>(SceneNodeNames.Player);
            var equipment = (HumanEquipment)player.Equipment;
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

        // 3. Unknown targetSpawnId falls back cleanly to "default".
        GameMaster.Instance.Transitions.StagePawnSnapshot(snapshot, "nonexistent");
        Node2D fallbackMap = CreateTwoSpawnMap();
        try
        {
            tree.Root.AddChild(fallbackMap);
            await fallbackMap.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            var player = fallbackMap.GetNode<Pawn>(SceneNodeNames.Player);
            AssertThat(player.GlobalPosition).IsEqual(new Vector2(40, 60));
            AssertInt(player.Health).IsEqual(33);
        }
        finally
        {
            fallbackMap.QueueFree();
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
    }

    [TestCase]
    public async Task TeleportPadStagesConfiguredTargetSpawnIdAlongsideSnapshot()
    {
        Pawn player = SpecWorld.InstantiatePawn(SpecScenes.Player);
        TeleportPad bearPad = SpecWorld.InstantiateTeleportPad(Vector2.Right * 120);
        bearPad.TargetScenePath = SpecScenes.BrownBearArena;
        bearPad.TargetSpawnId = "east_gate";
        bearPad.SceneChanger = _ => Error.Ok;
        (ISceneRunner runner, _) = await SpecWorld.CreateWorldAsync(player, bearPad);

        player.Position = bearPad.Position;
        await runner.AwaitMillis(120);

        AssertBool(GameMaster.Instance.Transitions.HasPendingPawnSnapshot).IsTrue();
        AssertString(GameMaster.Instance.Transitions.PendingSpawnId ?? string.Empty).IsEqual("east_gate");
    }

    [TestCase]
    public void PlayerSpawnReportsEmptyAndDuplicateSpawnIdWarnings()
    {
        var root = new Node2D { Name = "WarnMap" };
        var spawnA = new PlayerSpawn { SpawnId = "" };
        root.AddChild(spawnA);
        AssertInt(spawnA._GetConfigurationWarnings().Length).IsEqual(1);

        spawnA.SpawnId = "north";
        var spawnB = new PlayerSpawn { SpawnId = "NORTH" };
        root.AddChild(spawnB);

        string[] warnings = spawnA._GetConfigurationWarnings();
        AssertInt(warnings.Length).IsEqual(1);
        AssertString(warnings[0]).Contains("Duplicate PlayerSpawn SpawnId");

        root.Free();
    }
}
