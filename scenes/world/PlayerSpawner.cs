using System.Collections.Generic;
using System.Linq;
using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;
using GdTesting.Simulation.Persistence;

namespace GdTesting.Scenes.World;

/// <summary>
/// Resolves <see cref="PlayerSpawn"/> registrations and instantiates or hydrates the player pawn per scene.
/// </summary>
public sealed class PlayerSpawner
{
    public const string DefaultPlayerScenePath = "res://scenes/player/player.tscn";

    private readonly SceneTransitionStore _transitions;
    private readonly Dictionary<Node, Action> _readyHandlers = [];
    private readonly List<Node> _pendingSpawnRoots = [];
    private bool _spawnFlushScheduled;

    public PlayerSpawner(SceneTransitionStore transitions)
    {
        _transitions = transitions ?? throw new ArgumentNullException(nameof(transitions));
    }

    /// <summary>
    /// Registers a scene <see cref="PlayerSpawn"/> so player spawning runs once all spawns in the scene are ready.
    /// </summary>
    public void RegisterPlayerSpawn(PlayerSpawn spawn)
    {
        ArgumentNullException.ThrowIfNull(spawn);
        Node? sceneRoot = spawn.Owner ?? spawn.GetParent();
        if (sceneRoot is null || !GodotObject.IsInstanceValid(sceneRoot))
        {
            return;
        }

        if (!sceneRoot.IsNodeReady())
        {
            if (!_readyHandlers.ContainsKey(sceneRoot))
            {
                void OnSceneRootReady()
                {
                    if (_readyHandlers.Remove(sceneRoot) && GodotObject.IsInstanceValid(sceneRoot))
                    {
                        sceneRoot.Ready -= OnSceneRootReady;
                        SpawnPlayerForScene(sceneRoot);
                    }
                }

                _readyHandlers[sceneRoot] = OnSceneRootReady;
                sceneRoot.Ready += OnSceneRootReady;
            }

            return;
        }

        if (!_pendingSpawnRoots.Contains(sceneRoot))
        {
            _pendingSpawnRoots.Add(sceneRoot);
        }

        if (!_spawnFlushScheduled)
        {
            _spawnFlushScheduled = true;
            Callable.From(FlushPendingSpawns).CallDeferred();
        }
    }

    /// <summary>
    /// Spawns and initializes the player <see cref="Pawn"/> at the selected <see cref="PlayerSpawn"/> under <paramref name="sceneRoot"/>.
    /// </summary>
    public Pawn? SpawnPlayerForScene(Node sceneRoot)
    {
        ArgumentNullException.ThrowIfNull(sceneRoot);
        if (!GodotObject.IsInstanceValid(sceneRoot) || !sceneRoot.IsInsideTree() || sceneRoot.IsQueuedForDeletion())
        {
            return null;
        }

        if (HasActivePlayerPawn(sceneRoot))
        {
            return null;
        }

        var spawns = new List<PlayerSpawn>();
        CollectPlayerSpawns(sceneRoot, spawns);
        if (spawns.Count == 0)
        {
            return null;
        }

        string? requestedSpawnId = _transitions.PendingSpawnId;
        PlayerSpawn selected = SceneTransitionStore.SelectSpawn(spawns, spawn => spawn.SpawnId, requestedSpawnId);
        PawnSnapshot? pendingSnapshot = _transitions.ConsumePendingPawnSnapshot();

        PackedScene playerScene = selected.PlayerScene
            ?? GD.Load<PackedScene>(DefaultPlayerScenePath)
            ?? throw new InvalidOperationException($"Missing player scene '{DefaultPlayerScenePath}'.");

        Pawn player = playerScene.Instantiate<Pawn>();
        player.Name = "Player";
        player.Position = sceneRoot is Node2D root2D
            ? root2D.ToLocal(selected.GlobalPosition)
            : selected.Position;
        sceneRoot.AddChild(player);
        player.GlobalPosition = selected.GlobalPosition;

        if (pendingSnapshot is not null)
        {
            player.ApplySnapshot(pendingSnapshot);
        }
        else if (selected.InitialFacing != player.Facing)
        {
            player.SetFacing(selected.InitialFacing);
        }

        return player;
    }

    /// <summary>
    /// Clears pending spawn callbacks when shutting down.
    /// </summary>
    public void Clear()
    {
        foreach ((Node root, Action handler) in _readyHandlers)
        {
            if (GodotObject.IsInstanceValid(root))
            {
                root.Ready -= handler;
            }
        }

        _readyHandlers.Clear();
        _pendingSpawnRoots.Clear();
        _spawnFlushScheduled = false;
    }

    private void FlushPendingSpawns()
    {
        _spawnFlushScheduled = false;
        Node[] roots = [.. _pendingSpawnRoots];
        _pendingSpawnRoots.Clear();

        foreach (Node root in roots)
        {
            SpawnPlayerForScene(root);
        }
    }

    private static bool HasActivePlayerPawn(Node sceneRoot)
    {
        foreach (Pawn pawn in sceneRoot.GetChildren().OfType<Pawn>())
        {
            if (pawn.Faction == Faction.Player && GodotObject.IsInstanceValid(pawn) && !pawn.IsQueuedForDeletion())
            {
                return true;
            }
        }

        return false;
    }

    private static void CollectPlayerSpawns(Node node, List<PlayerSpawn> spawns)
    {
        if (node is PlayerSpawn spawn && GodotObject.IsInstanceValid(spawn) && !spawn.IsQueuedForDeletion())
        {
            spawns.Add(spawn);
        }

        int childCount = node.GetChildCount();
        for (int i = 0; i < childCount; i++)
        {
            CollectPlayerSpawns(node.GetChild(i), spawns);
        }
    }
}
