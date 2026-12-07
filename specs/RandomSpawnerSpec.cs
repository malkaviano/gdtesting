using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.World;
using GdTesting.Simulation;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class RandomSpawnerSpec
{
    [AfterTest]
    public void ClearWorldState()
    {
        OwnershipSpawner.DefaultStore.Clear();
        GameMaster.Instance?.Transitions.Clear();
    }

    [TestCase]
    public async Task RandomSpawnerSpawnsConfiguredCountWithinRadiusSpacingAndRepopulatesOnReload()
    {
        var wolfScene = GD.Load<PackedScene>(SpecScenes.Wolf);
        var skeletonScene = GD.Load<PackedScene>(SpecScenes.Skeleton);

        var spawner1 = new RandomSpawner
        {
            Name = "AmbushSpawner",
            PawnScenes = [wolfScene, skeletonScene],
            SpawnCount = 6,
            SpawnRadius = 64.0f,
            Position = new Vector2(180, 120),
        };
        var room1 = new Node2D { Name = "RandomArena" };
        room1.AddChild(spawner1);
        ISceneRunner runner1 = ISceneRunner.Load(room1, autoFree: true);
        await runner1.AwaitIdleFrame();

        Pawn[] wave1 = room1.GetChildren().OfType<Pawn>().Where(p => p.Faction == Faction.Enemy).ToArray();
        AssertInt(wave1.Length).IsEqual(6);
        AssertInt(spawner1.ActivePawns.Count).IsEqual(6);

        var firstWaveIds = new HashSet<Guid>();
        for (int i = 0; i < wave1.Length; i++)
        {
            Pawn enemy = wave1[i];
            AssertBool(enemy.IsAlive).IsTrue();
            AssertBool(enemy.SceneFilePath == SpecScenes.Wolf || enemy.SceneFilePath == SpecScenes.Skeleton).IsTrue();
            AssertFloat(enemy.GlobalPosition.DistanceTo(spawner1.GlobalPosition)).IsLessEqual(64.01f);
            AssertBool(firstWaveIds.Add(enemy.Id)).IsTrue();

            for (int j = i + 1; j < wave1.Length; j++)
            {
                AssertFloat(enemy.GlobalPosition.DistanceTo(wave1[j].GlobalPosition))
                    .IsGreaterEqual(RandomSpawner.DefaultSpawnSpacing - 0.01f);
            }
        }

        foreach (Pawn enemy in wave1)
        {
            GameMaster.Instance.ApplyHit(new HitInfo(enemy, enemy, enemy.Health, Vector2.Zero));
        }

        await runner1.AwaitIdleFrame();
        AssertInt(spawner1.ActivePawns.Count).IsEqual(0);

        room1.QueueFree();
        await runner1.AwaitIdleFrame();

        // Reloading the same logical scene repopulates fresh enemies without persistence.
        var spawner2 = new RandomSpawner
        {
            Name = "AmbushSpawner",
            PawnScenes = [wolfScene, skeletonScene],
            SpawnCount = 6,
            SpawnRadius = 64.0f,
            Position = new Vector2(180, 120),
        };
        var room2 = new Node2D { Name = "RandomArena" };
        room2.AddChild(spawner2);
        ISceneRunner runner2 = ISceneRunner.Load(room2, autoFree: true);
        await runner2.AwaitIdleFrame();

        Pawn[] wave2 = room2.GetChildren().OfType<Pawn>().Where(p => p.Faction == Faction.Enemy).ToArray();
        AssertInt(wave2.Length).IsEqual(6);
        AssertInt(spawner2.ActivePawns.Count).IsEqual(6);
        foreach (Pawn enemy in wave2)
        {
            AssertBool(enemy.IsAlive).IsTrue();
            AssertBool(firstWaveIds.Contains(enemy.Id)).IsFalse();
        }
    }

    [TestCase]
    public async Task RandomSpawnerIgnoresNullEntriesAndHandlesZeroCountOrZeroRadius()
    {
        var wolfScene = GD.Load<PackedScene>(SpecScenes.Wolf);

        var singleZeroRadiusSpawner = new RandomSpawner
        {
            PawnScenes = [null!, wolfScene, null!],
            SpawnCount = 1,
            SpawnRadius = 0.0f,
            Position = new Vector2(90, 70),
        };
        var singleZeroRadiusRoom = new Node2D { Name = "SingleZeroRadiusRoom" };
        singleZeroRadiusRoom.AddChild(singleZeroRadiusSpawner);
        ISceneRunner singleZeroRunner = ISceneRunner.Load(singleZeroRadiusRoom, autoFree: true);
        await singleZeroRunner.AwaitIdleFrame();

        Pawn singleSpawned = singleZeroRadiusRoom.GetChildren().OfType<Pawn>().Single();
        AssertThat(singleSpawned.GlobalPosition).IsEqual(new Vector2(90, 70));
        AssertString(singleSpawned.SceneFilePath).IsEqual(SpecScenes.Wolf);

        var multiNullFilteredSpawner = new RandomSpawner
        {
            PawnScenes = [null!, wolfScene, null!],
            SpawnCount = 3,
            SpawnRadius = 0.0f,
            Position = new Vector2(90, 70),
        };
        var multiRoom = new Node2D { Name = "MultiNullFilteredRoom" };
        multiRoom.AddChild(multiNullFilteredSpawner);
        ISceneRunner multiRunner = ISceneRunner.Load(multiRoom, autoFree: true);
        await multiRunner.AwaitIdleFrame();

        Pawn[] stacked = multiRoom.GetChildren().OfType<Pawn>().ToArray();
        AssertInt(stacked.Length).IsEqual(3);
        for (int i = 0; i < stacked.Length; i++)
        {
            AssertString(stacked[i].SceneFilePath).IsEqual(SpecScenes.Wolf);
            for (int j = i + 1; j < stacked.Length; j++)
            {
                AssertFloat(stacked[i].GlobalPosition.DistanceTo(stacked[j].GlobalPosition))
                    .IsGreaterEqual(RandomSpawner.DefaultSpawnSpacing - 0.01f);
            }
        }

        var zeroCountSpawner = new RandomSpawner
        {
            PawnScenes = [wolfScene],
            SpawnCount = 0,
            SpawnRadius = 24.0f,
        };
        var zeroCountRoom = new Node2D { Name = "ZeroCountRoom" };
        zeroCountRoom.AddChild(zeroCountSpawner);
        ISceneRunner zeroCountRunner = ISceneRunner.Load(zeroCountRoom, autoFree: true);
        await zeroCountRunner.AwaitIdleFrame();
        AssertInt(zeroCountRoom.GetChildren().OfType<Pawn>().Count()).IsEqual(0);
        AssertInt(zeroCountSpawner.ActivePawns.Count).IsEqual(0);

        var emptyScenesSpawner = new RandomSpawner
        {
            PawnScenes = [],
            SpawnCount = 3,
            SpawnRadius = 24.0f,
        };
        var emptyScenesRoom = new Node2D { Name = "EmptyScenesRoom" };
        emptyScenesRoom.AddChild(emptyScenesSpawner);
        ISceneRunner emptyScenesRunner = ISceneRunner.Load(emptyScenesRoom, autoFree: true);
        await emptyScenesRunner.AwaitIdleFrame();
        AssertInt(emptyScenesRoom.GetChildren().OfType<Pawn>().Count()).IsEqual(0);
        AssertInt(emptyScenesSpawner.ActivePawns.Count).IsEqual(0);
    }

    [TestCase]
    public void RandomSpawnerSamplingHelpersAreDeterministicAvoidUsedCirclesAndPickUnweighted()
    {
        AssertThat(RandomSpawner.SampleDiskOffset(0.0f, seed: 7)).IsEqual(Vector2.Zero);

        Vector2 diskA = RandomSpawner.SampleDiskOffset(36.0f, seed: 42);
        Vector2 diskB = RandomSpawner.SampleDiskOffset(36.0f, seed: 42);
        AssertThat(diskB).IsEqual(diskA);
        AssertFloat(diskA.Length()).IsLessEqual(36.001f);

        AssertThrown(() => RandomSpawner.SampleDiskOffset(-1.0f)).IsInstanceOf<ArgumentOutOfRangeException>();
        AssertThrown(() => RandomSpawner.SampleDiskOffset(float.NaN)).IsInstanceOf<ArgumentOutOfRangeException>();
        AssertThrown(() => RandomSpawner.SampleDiskOffset(float.PositiveInfinity)).IsInstanceOf<ArgumentOutOfRangeException>();

        // First placement has no prior circles to avoid (does not reserve origin).
        AssertBool(RandomSpawner.TrySampleSpawnOffset(48.0f, [], out Vector2 firstOffset, seed: 11)).IsTrue();
        AssertThat(firstOffset).IsEqual(RandomSpawner.SampleDiskOffset(48.0f, seed: 11));

        var used = new List<Vector2>();
        for (int i = 0; i < 5; i++)
        {
            AssertBool(RandomSpawner.TrySampleSpawnOffset(48.0f, used, out Vector2 candidate, minSpacing: 16.0f, seed: 100 + i))
                .IsTrue();
            AssertFloat(candidate.Length()).IsLessEqual(48.001f);
            foreach (Vector2 prior in used)
            {
                AssertFloat(candidate.DistanceTo(prior)).IsGreaterEqual(15.99f);
            }

            used.Add(candidate);
        }

        // Overcrowded spawn expands radius up to 3 doublings (12 -> 24 -> 48 -> 96) until clearance is satisfied.
        var crowded = new List<Vector2>();
        for (int i = 0; i < 10; i++)
        {
            AssertBool(RandomSpawner.TrySampleSpawnOffset(12.0f, crowded, out Vector2 candidate, minSpacing: 16.0f, seed: 300 + i))
                .IsTrue();
            AssertFloat(candidate.Length()).IsLessEqual(96.001f);
            foreach (Vector2 prior in crowded)
            {
                AssertFloat(candidate.DistanceTo(prior)).IsGreaterEqual(15.99f);
            }

            crowded.Add(candidate);
        }

        AssertBool(crowded.Any(offset => offset.Length() > 12.0f)).IsTrue();

        // Exhausting all 3 doublings (1 -> 2 -> 4 -> 8 < 16) returns false and aborts cleanly.
        AssertBool(RandomSpawner.TrySampleSpawnOffset(1.0f, [Vector2.Zero], out Vector2 exhaustedOffset, minSpacing: 16.0f, seed: 77))
            .IsFalse();
        AssertThat(exhaustedOffset).IsEqual(Vector2.Zero);

        // Zero-radius multi-spawn places first at origin and expands smoothly for subsequent spawns.
        AssertBool(RandomSpawner.TrySampleSpawnOffset(0.0f, [], out Vector2 z0, seed: 5)).IsTrue();
        AssertThat(z0).IsEqual(Vector2.Zero);
        AssertBool(RandomSpawner.TrySampleSpawnOffset(0.0f, [Vector2.Zero], out Vector2 z1, minSpacing: 16.0f, seed: 6)).IsTrue();
        AssertFloat(z1.Length()).IsGreaterEqual(15.99f);

        var wolfScene = GD.Load<PackedScene>(SpecScenes.Wolf);
        var skeletonScene = GD.Load<PackedScene>(SpecScenes.Skeleton);
        AssertThrown(() => RandomSpawner.PickScene([])).IsInstanceOf<ArgumentException>();
        AssertObject(RandomSpawner.PickScene([wolfScene], seed: 9)).IsSame(wolfScene);

        var scenes = new[] { wolfScene, skeletonScene };
        AssertObject(RandomSpawner.PickScene(scenes, seed: 15)).IsSame(RandomSpawner.PickScene(scenes, seed: 15));
        var pickedScenes = new HashSet<PackedScene>();
        for (int seed = 0; seed < 32; seed++)
        {
            pickedScenes.Add(RandomSpawner.PickScene(scenes, seed));
        }

        AssertInt(pickedScenes.Count).IsEqual(2);

        AssertThat(RandomSpawner.PickFacing(seed: 19)).IsEqual(RandomSpawner.PickFacing(seed: 19));
        var pickedFacings = new HashSet<FacingDirection>();
        for (int seed = 0; seed < 32; seed++)
        {
            pickedFacings.Add(RandomSpawner.PickFacing(seed));
        }

        AssertInt(pickedFacings.Count).IsEqual(4);
    }

    [TestCase]
    public async Task RandomSpawnerAbortsRemainingSpawnsWhenRadiusExpansionsAreExhausted()
    {
        var wolfScene = GD.Load<PackedScene>(SpecScenes.Wolf);
        var spawner = new RandomSpawner
        {
            PawnScenes = [wolfScene],
            SpawnCount = 10,
            SpawnRadius = 1.0f,
            Position = new Vector2(120, 90),
        };

        var room = new Node2D { Name = "TinySpawnerRoom" };
        room.AddChild(spawner);
        ISceneRunner runner = ISceneRunner.Load(room, autoFree: true);
        await runner.AwaitIdleFrame();

        // Only the first enemy fits inside 1 -> 2 -> 4 -> 8 px (never clears 16 px); remaining 9 abort.
        AssertInt(room.GetChildren().OfType<Pawn>().Count()).IsEqual(1);
        AssertInt(spawner.ActivePawns.Count).IsEqual(1);
    }

    [TestCase]
    public void RandomSpawnerReportsConfigurationWarningsForInvalidSetup()
    {
        var wolfScene = GD.Load<PackedScene>(SpecScenes.Wolf);
        var spawner = new RandomSpawner
        {
            PawnScenes = [],
            SpawnCount = 0,
            SpawnRadius = -5.0f,
        };

        AssertInt(spawner._GetConfigurationWarnings().Length).IsEqual(3);

        spawner.PawnScenes = [wolfScene, null!];
        spawner.SpawnCount = 2;
        spawner.SpawnRadius = 24.0f;
        AssertInt(spawner._GetConfigurationWarnings().Length).IsEqual(1);

        spawner.PawnScenes = [wolfScene];
        AssertInt(spawner._GetConfigurationWarnings().Length).IsEqual(0);

        spawner.Free();
    }

    [TestCase]
    public async Task ZombieArenaAuthorsRandomSpawnerWithoutDirectEnemyAndRepopulatesOnReload()
    {
        PackedScene packed = ResourceLoader.Load<PackedScene>(SpecScenes.ZombieArena);
        AssertObject(packed).IsNotNull();

        SceneState state = packed.GetState();
        int nodeCount = state.GetNodeCount();
        bool hasDirectZombie = false;
        bool hasRandomSpawner = false;
        for (int i = 0; i < nodeCount; i++)
        {
            string nodeName = state.GetNodeName(i);
            if (nodeName == "Zombie")
            {
                hasDirectZombie = true;
            }

            if (nodeName == "RandomSpawner")
            {
                hasRandomSpawner = true;
            }
        }

        AssertBool(hasDirectZombie).IsFalse();
        AssertBool(hasRandomSpawner).IsTrue();

        ISceneRunner visit1 = ISceneRunner.Load(SpecScenes.ZombieArena, autoFree: true);
        await visit1.AwaitIdleFrame();

        Node arena1 = visit1.Scene();
        var spawner1 = arena1.GetNode<RandomSpawner>("RandomSpawner");
        AssertInt(spawner1.SpawnCount).IsEqual(3);

        Pawn[] zombies1 = arena1.GetChildren().OfType<Pawn>().Where(p => p.Faction == Faction.Enemy).ToArray();
        AssertInt(zombies1.Length).IsEqual(3);
        AssertInt(spawner1.ActivePawns.Count).IsEqual(3);

        var firstVisitIds = new HashSet<Guid>();
        foreach (Pawn zombie in zombies1)
        {
            AssertString(zombie.SceneFilePath).IsEqual(SpecScenes.Zombie);
            AssertBool(zombie.IsAlive).IsTrue();
            AssertBool(firstVisitIds.Add(zombie.Id)).IsTrue();
            GameMaster.Instance.ApplyHit(new HitInfo(zombie, zombie, zombie.Health, Vector2.Zero));
        }

        await visit1.AwaitIdleFrame();
        AssertInt(spawner1.ActivePawns.Count).IsEqual(0);

        arena1.QueueFree();
        await visit1.AwaitIdleFrame();

        ISceneRunner visit2 = ISceneRunner.Load(SpecScenes.ZombieArena, autoFree: true);
        await visit2.AwaitIdleFrame();

        Node arena2 = visit2.Scene();
        var spawner2 = arena2.GetNode<RandomSpawner>("RandomSpawner");
        Pawn[] zombies2 = arena2.GetChildren().OfType<Pawn>().Where(p => p.Faction == Faction.Enemy).ToArray();
        AssertInt(zombies2.Length).IsEqual(3);
        AssertInt(spawner2.ActivePawns.Count).IsEqual(3);
        foreach (Pawn zombie in zombies2)
        {
            AssertString(zombie.SceneFilePath).IsEqual(SpecScenes.Zombie);
            AssertBool(zombie.IsAlive).IsTrue();
            AssertBool(firstVisitIds.Contains(zombie.Id)).IsFalse();
        }
    }
}
