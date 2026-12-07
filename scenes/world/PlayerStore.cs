using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;
using GdTesting.Simulation.Persistence;

namespace GdTesting.Scenes.World;

/// <summary>
/// Resolves <see cref="PlayerStart"/> entries, instantiates/hydrates the canonical player pawn per scene, and tracks a safe non-owning <see cref="CurrentPlayer"/> reference.
/// </summary>
public sealed class PlayerStore
{
    public const string DefaultPlayerScenePath = "res://scenes/player/player.tscn";

    private readonly SceneTransitionStore _transitions;
    private readonly Dictionary<Node, Action> _readyHandlers = [];
    private readonly List<Node> _pendingStartRoots = [];
    private Pawn? _activePlayer;
    private Action? _playerExitingHandler;
    private bool _flushScheduled;

    public PlayerStore(SceneTransitionStore transitions)
    {
        _transitions = transitions ?? throw new ArgumentNullException(nameof(transitions));
    }

    /// <summary>
    /// Live player <see cref="Pawn"/> in the current scene, or <see langword="null"/> when none is active.
    /// </summary>
    public Pawn? CurrentPlayer =>
        _activePlayer is not null
        && GodotObject.IsInstanceValid(_activePlayer)
        && !_activePlayer.IsQueuedForDeletion()
            ? _activePlayer
            : null;

    /// <summary>
    /// Registers a scene <see cref="PlayerStart"/> so player placement runs once all start markers in the scene are ready.
    /// </summary>
    public void RegisterPlayerStart(PlayerStart start)
    {
        ArgumentNullException.ThrowIfNull(start);
        Node? sceneRoot = start.Owner ?? start.GetParent();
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
                        PlacePlayerForScene(sceneRoot);
                    }
                }

                _readyHandlers[sceneRoot] = OnSceneRootReady;
                sceneRoot.Ready += OnSceneRootReady;
            }

            return;
        }

        if (!_pendingStartRoots.Contains(sceneRoot))
        {
            _pendingStartRoots.Add(sceneRoot);
        }

        if (!_flushScheduled)
        {
            _flushScheduled = true;
            Callable.From(FlushPendingStarts).CallDeferred();
        }
    }

    /// <summary>
    /// Places and initializes the canonical player <see cref="Pawn"/> at the selected <see cref="PlayerStart"/> under <paramref name="sceneRoot"/>.
    /// </summary>
    public Pawn? PlacePlayerForScene(Node sceneRoot)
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

        var starts = new List<PlayerStart>();
        CollectPlayerStarts(sceneRoot, starts);
        if (starts.Count == 0)
        {
            return null;
        }

        string? requestedStartId = _transitions.PendingSpawnId;
        PlayerStart selected = SceneTransitionStore.SelectSpawn(starts, start => start.StartId, requestedStartId);
        PawnSnapshot? pendingSnapshot = _transitions.ConsumePendingPawnSnapshot();

        PackedScene playerScene = GD.Load<PackedScene>(DefaultPlayerScenePath)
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

        TrackActivePlayer(player);
        return player;
    }

    /// <summary>
    /// Clears pending scene handlers and releases the tracked player pointer when shutting down.
    /// </summary>
    public void Clear()
    {
        DetachActivePlayer();

        foreach ((Node root, Action handler) in _readyHandlers)
        {
            if (GodotObject.IsInstanceValid(root))
            {
                root.Ready -= handler;
            }
        }

        _readyHandlers.Clear();
        _pendingStartRoots.Clear();
        _flushScheduled = false;
    }

    private void TrackActivePlayer(Pawn player)
    {
        DetachActivePlayer();
        _activePlayer = player;
        _playerExitingHandler = () => ClearActivePlayer(player);
        player.TreeExiting += _playerExitingHandler;
    }

    private void ClearActivePlayer(Pawn expected)
    {
        if (ReferenceEquals(_activePlayer, expected))
        {
            DetachActivePlayer();
        }
    }

    private void DetachActivePlayer()
    {
        if (_activePlayer is not null && _playerExitingHandler is not null && GodotObject.IsInstanceValid(_activePlayer))
        {
            _activePlayer.TreeExiting -= _playerExitingHandler;
        }

        _activePlayer = null;
        _playerExitingHandler = null;
    }

    private void FlushPendingStarts()
    {
        _flushScheduled = false;
        Node[] roots = [.. _pendingStartRoots];
        _pendingStartRoots.Clear();

        foreach (Node root in roots)
        {
            PlacePlayerForScene(root);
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

    private static void CollectPlayerStarts(Node node, List<PlayerStart> starts)
    {
        if (node is PlayerStart start && GodotObject.IsInstanceValid(start) && !start.IsQueuedForDeletion())
        {
            starts.Add(start);
        }

        int childCount = node.GetChildCount();
        for (int i = 0; i < childCount; i++)
        {
            CollectPlayerStarts(node.GetChild(i), starts);
        }
    }
}
