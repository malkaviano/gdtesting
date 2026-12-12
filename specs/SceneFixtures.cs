using System;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Props;
using GdTesting.Scenes.World;

namespace GdTesting.Specs;

internal static class SpecScenes
{
    public const string Hub = "res://scenes/demo_world.tscn";
    public const string Player = "res://scenes/player/player.tscn";

    public const string BrownBear = "res://scenes/enemies/brown_bear.tscn";
    public const string Mage = "res://scenes/enemies/mage.tscn";
    public const string Skeleton = "res://scenes/enemies/skeleton.tscn";
    public const string Spider = "res://scenes/enemies/spider.tscn";
    public const string Werewolf = "res://scenes/enemies/werewolf.tscn";
    public const string Wolf = "res://scenes/enemies/wolf.tscn";
    public const string Zombie = "res://scenes/enemies/zombie.tscn";

    public const string Barrel = "res://scenes/props/barrel.tscn";
    public const string Barrel24 = "res://scenes/props/barrel_24px.tscn";
    public const string Crate = "res://scenes/props/crate.tscn";
    public const string TeleportPad = "res://scenes/world/teleport_pad.tscn";

    public const string BrownBearArena = "res://scenes/arenas/brown_bear_arena.tscn";
    public const string MageArena = "res://scenes/arenas/mage_arena.tscn";
    public const string SkeletonArena = "res://scenes/arenas/skeleton_arena.tscn";
    public const string SpiderArena = "res://scenes/arenas/spider_arena.tscn";
    public const string WerewolfArena = "res://scenes/arenas/werewolf_arena.tscn";
    public const string WolfArena = "res://scenes/arenas/wolf_arena.tscn";
    public const string ZombieArena = "res://scenes/arenas/zombie_arena.tscn";
    public const string VillageYard = "res://scenes/arenas/village_yard.tscn";
}

internal static class SceneNodeNames
{
    public const string Player = "Player";
    public const string BrownBear = "BrownBear";
    public const string Wolf = "Wolf";
    public const string BearPad = "BearPad";
    public const string ReturnPad = "ReturnPad";
}

/// <summary>
/// Builds isolated synthetic <see cref="Node2D"/> worlds for behavioral and combat specs so tests do not depend on authored map layouts.
/// </summary>
internal static class SpecWorld
{
    /// <summary>
    /// Default enemy separation greater than the longest enemy engagement range (<c>MageStaff = 96 px</c>) so AI does not attack during setup.
    /// </summary>
    public static readonly Vector2 DefaultEnemyOffset = new(200, 0);

    /// <summary>
    /// Instantiates a <see cref="Pawn"/> scene positioned at <paramref name="position"/>.
    /// </summary>
    public static Pawn InstantiatePawn(string scenePath, Vector2 position = default)
    {
        var pawn = GD.Load<PackedScene>(scenePath).Instantiate<Pawn>();
        pawn.Position = position;
        return pawn;
    }

    /// <summary>
    /// Instantiates a <see cref="DestructibleProp"/> scene positioned at <paramref name="position"/>.
    /// </summary>
    public static DestructibleProp InstantiateProp(string scenePath, Vector2 position = default)
    {
        var prop = GD.Load<PackedScene>(scenePath).Instantiate<DestructibleProp>();
        prop.Position = position;
        return prop;
    }

    /// <summary>
    /// Instantiates a <see cref="TeleportPad"/> scene positioned at <paramref name="position"/>.
    /// </summary>
    public static TeleportPad InstantiateTeleportPad(Vector2 position = default)
    {
        var pad = GD.Load<PackedScene>(SpecScenes.TeleportPad).Instantiate<TeleportPad>();
        pad.Position = position;
        return pad;
    }

    /// <summary>
    /// Loads a synthetic Y-sorted <see cref="Node2D"/> world containing <paramref name="children"/>, runs <paramref name="beforeIdleFrame"/> synchronously before the first frame, and waits one idle frame.
    /// </summary>
    public static async Task<(ISceneRunner Runner, Node2D World)> CreateWorldAsync(
        Action? beforeIdleFrame,
        params Node2D[] children)
    {
        var world = new Node2D
        {
            Name = "TestWorld",
            YSortEnabled = true,
        };

        foreach (Node2D child in children)
        {
            world.AddChild(child);
        }

        ISceneRunner runner = ISceneRunner.Load(world, autoFree: true);
        beforeIdleFrame?.Invoke();
        await runner.AwaitIdleFrame();
        return (runner, world);
    }

    /// <summary>
    /// Loads a synthetic Y-sorted <see cref="Node2D"/> world containing <paramref name="children"/> and waits one idle frame.
    /// </summary>
    public static Task<(ISceneRunner Runner, Node2D World)> CreateWorldAsync(params Node2D[] children) =>
        CreateWorldAsync(beforeIdleFrame: null, children);

    /// <summary>
    /// Loads an empty synthetic <see cref="Node2D"/> world named <paramref name="name"/> and waits one idle frame.
    /// </summary>
    public static async Task<(ISceneRunner Runner, Node2D World)> CreateEmptyAsync(string name = "TestWorld")
    {
        var world = new Node2D
        {
            Name = name,
            YSortEnabled = true,
        };
        ISceneRunner runner = ISceneRunner.Load(world, autoFree: true);
        await runner.AwaitIdleFrame();
        return (runner, world);
    }

    /// <summary>
    /// Creates a synthetic world with a single instantiated <see cref="Pawn"/>, optionally pausing its physics processing before the first frame.
    /// </summary>
    public static async Task<(ISceneRunner Runner, Node2D World, Pawn Pawn)> CreatePawnWorldAsync(
        string pawnScenePath,
        Vector2 position = default,
        bool pausePawn = false)
    {
        Pawn pawn = InstantiatePawn(pawnScenePath, position);
        (ISceneRunner runner, Node2D world) = await CreateWorldAsync(
            pausePawn ? () => pawn.SetPhysicsProcess(false) : null,
            pawn);
        return (runner, world, pawn);
    }

    /// <summary>
    /// Creates a synthetic world containing a single player <see cref="Pawn"/>.
    /// </summary>
    public static Task<(ISceneRunner Runner, Node2D World, Pawn Player)> CreatePlayerWorldAsync(
        Vector2 position = default) =>
        CreatePawnWorldAsync(SpecScenes.Player, position);

    /// <summary>
    /// Creates a synthetic duel world with a player at <see cref="Vector2.Zero"/> and an enemy at <paramref name="enemyOffset"/>.
    /// </summary>
    public static async Task<(ISceneRunner Runner, Node2D World, Pawn Player, Pawn Enemy)> CreateDuelAsync(
        string enemyScenePath,
        Vector2? enemyOffset = null,
        bool pauseEnemy = false,
        bool pausePlayer = false)
    {
        Pawn player = InstantiatePawn(SpecScenes.Player, Vector2.Zero);
        Pawn enemy = InstantiatePawn(enemyScenePath, enemyOffset ?? DefaultEnemyOffset);
        (ISceneRunner runner, Node2D world) = await CreateWorldAsync(
            () =>
            {
                if (pausePlayer)
                {
                    player.SetPhysicsProcess(false);
                }

                if (pauseEnemy)
                {
                    enemy.SetPhysicsProcess(false);
                }
            },
            player,
            enemy);
        return (runner, world, player, enemy);
    }
}

/// <summary>
/// Test-only helper driving and cleaning up real <see cref="SceneTree.ChangeSceneToFile"/> flows inside GdUnit4 specs.
/// </summary>
internal static class SpecSceneTree
{
    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    public static async Task<Node> LoadCurrentSceneAsync(string scenePath, int maxFrames = 60)
    {
        Node? previous = Tree.CurrentScene;
        Error error = Tree.ChangeSceneToFile(scenePath);
        if (error != Error.Ok)
        {
            throw new InvalidOperationException($"ChangeSceneToFile('{scenePath}') failed with {error}.");
        }

        return await AwaitCurrentSceneAsync(scenePath, departingScene: previous, maxFrames);
    }

    public static async Task<Node> AwaitCurrentSceneAsync(
        string expectedScenePath,
        Node? departingScene = null,
        int maxFrames = 60)
    {
        SceneTree tree = Tree;
        for (int frame = 0; frame < maxFrames; frame++)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.PhysicsFrame);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

            if (tree.CurrentScene is { } scene
                && GodotObject.IsInstanceValid(scene)
                && !ReferenceEquals(scene, departingScene)
                && scene.SceneFilePath == expectedScenePath
                && scene.IsNodeReady())
            {
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                return scene;
            }
        }

        string actual = tree.CurrentScene is { } current && GodotObject.IsInstanceValid(current)
            ? $"{current.Name} ({current.SceneFilePath})"
            : "<null>";
        throw new TimeoutException($"Timed out waiting for CurrentScene '{expectedScenePath}'; actual: {actual}.");
    }

    public static async Task AwaitPhysicsFramesAsync(int count = 6)
    {
        SceneTree tree = Tree;
        for (int i = 0; i < count; i++)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.PhysicsFrame);
        }

        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
    }

    public static async Task PressKeyAsync(Key key)
    {
        SceneTree tree = Tree;
        Input.ParseInputEvent(new InputEventKey
        {
            Keycode = key,
            PhysicalKeycode = key,
            Pressed = true,
        });
        Input.FlushBufferedEvents();
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

        Input.ParseInputEvent(new InputEventKey
        {
            Keycode = key,
            PhysicalKeycode = key,
            Pressed = false,
        });
        Input.FlushBufferedEvents();
        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
    }

    public static async Task ClearCurrentSceneAsync()
    {
        SceneTree tree = Tree;
        for (int i = 0; i < 2; i++)
        {
            if (tree.CurrentScene is { } current && GodotObject.IsInstanceValid(current))
            {
                tree.CurrentScene = null;
                current.QueueFree();
            }

            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
    }
}
