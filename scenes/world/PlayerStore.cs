using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;
using GdTesting.Simulation.Persistence;

namespace GdTesting.Scenes.World;

/// <summary>
/// Core player lifecycle manager handling scene transitions, <see cref="ISceneEntry"/> / <see cref="PlayerStart"/> placement, and a safe non-owning <see cref="CurrentPlayer"/> reference.
/// </summary>
public sealed class PlayerStore
{
    public const string DefaultPlayerScenePath = "res://scenes/player/player.tscn";

    private readonly SceneTransitionStore _transitions;
    private readonly Dictionary<Node, Action> _readyHandlers = [];
    private readonly List<Node> _pendingPlacementRoots = [];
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
    /// Registers a scene <see cref="PlayerStart"/> so player placement runs once the scene root is ready.
    /// </summary>
    public void RegisterPlayerStart(PlayerStart start)
    {
        ArgumentNullException.ThrowIfNull(start);
        ScheduleScenePlacement(start);
    }

    /// <summary>
    /// Registers an <see cref="ISceneEntry"/> node so entry-only scenes also run player placement on ready.
    /// </summary>
    public void RegisterEntry(Node entryNode)
    {
        ArgumentNullException.ThrowIfNull(entryNode);
        ScheduleScenePlacement(entryNode);
    }

    /// <summary>
    /// Stages <paramref name="player"/>'s serialized snapshot and transition context targeting <paramref name="targetScenePath"/> and schedules a deferred scene swap.
    /// </summary>
    public bool TransitionTo(
        Node caller,
        Pawn player,
        string targetScenePath)
    {
        ArgumentNullException.ThrowIfNull(caller);
        ArgumentNullException.ThrowIfNull(player);

        string? normalizedTarget = NormalizeScenePath(targetScenePath);
        if (player.Faction != Faction.Player
            || !player.IsAlive
            || normalizedTarget is null
            || !ResourceLoader.Exists(normalizedTarget))
        {
            return false;
        }

        string? sourceScenePath = ResolveSourceScenePath(caller);
        _transitions.StagePawnSnapshot(player.CaptureSnapshot(), new SceneTransitionContext(sourceScenePath));
        Callable.From(() => ExecuteSceneChange(caller, normalizedTarget)).CallDeferred();
        return true;
    }

    /// <summary>
    /// Places and initializes the canonical player <see cref="Pawn"/> via a matching <see cref="ISceneEntry"/> or fallback <see cref="PlayerStart"/> under <paramref name="sceneRoot"/>.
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

        if (ResolveEntryPose(sceneRoot) is not { } entryPose)
        {
            return null;
        }

        PawnSnapshot? pendingSnapshot = _transitions.ConsumePendingPawnSnapshot();

        PackedScene playerScene = GD.Load<PackedScene>(DefaultPlayerScenePath)
            ?? throw new InvalidOperationException($"Missing player scene '{DefaultPlayerScenePath}'.");

        Pawn player = playerScene.Instantiate<Pawn>();
        player.Name = "Player";
        player.Position = sceneRoot is Node2D root2D
            ? root2D.ToLocal(entryPose.GlobalPosition)
            : entryPose.GlobalPosition;
        sceneRoot.AddChild(player);
        player.GlobalPosition = entryPose.GlobalPosition;
        player.GetNodeOrNull<Camera2D>(nameof(Camera2D))?.ResetSmoothing();

        if (pendingSnapshot is not null)
        {
            player.ApplySnapshot(pendingSnapshot);
            if (entryPose.OverrideSnapshotFacing
                && entryPose.Facing is { } entryFacing
                && entryFacing != player.Facing)
            {
                player.SetFacing(entryFacing);
            }
        }
        else if (entryPose.Facing is { } initialFacing && initialFacing != player.Facing)
        {
            player.SetFacing(initialFacing);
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
        _pendingPlacementRoots.Clear();
        _flushScheduled = false;
    }

    private EntryPose? ResolveEntryPose(Node sceneRoot)
    {
        SceneTransitionContext? transition = _transitions.PendingTransition;
        if (transition is not null)
        {
            var entries = new List<ISceneEntry>();
            CollectNodesOfType(sceneRoot, entries);
            if (SceneTransitionStore.SelectEntry(entries, entry => entry.Match(transition)) is { } matched)
            {
                return matched.ResolveEntryPose();
            }
        }

        var starts = new List<PlayerStart>();
        CollectNodesOfType(sceneRoot, starts);
        if (starts.Count == 0)
        {
            return null;
        }

        PlayerStart selected = SceneTransitionStore.SelectStart(starts, start => start.StartId);
        return new EntryPose(selected.GlobalPosition, selected.InitialFacing);
    }

    internal static string? NormalizeScenePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        string trimmed = path.Trim();
        if (trimmed.StartsWith("uid://", StringComparison.OrdinalIgnoreCase))
        {
            string resolved = ResourceUid.EnsurePath(trimmed);
            return string.IsNullOrWhiteSpace(resolved) ? trimmed : resolved;
        }

        return trimmed;
    }

    private static string? ResolveSourceScenePath(Node caller)
    {
        SceneTree? tree = caller.IsInsideTree() ? caller.GetTree() : null;
        if (tree is not null)
        {
            if (tree.CurrentScene is { } currentScene
                && GodotObject.IsInstanceValid(currentScene)
                && (ReferenceEquals(currentScene, caller) || currentScene.IsAncestorOf(caller))
                && !string.IsNullOrWhiteSpace(currentScene.SceneFilePath))
            {
                return NormalizeScenePath(currentScene.SceneFilePath);
            }

            if (tree.Root is { } root)
            {
                Node? branch = caller;
                while (branch is not null && branch.GetParent() is { } parent && !ReferenceEquals(parent, root))
                {
                    branch = parent;
                }

                if (branch is not null && !string.IsNullOrWhiteSpace(branch.SceneFilePath))
                {
                    return NormalizeScenePath(branch.SceneFilePath);
                }
            }
        }

        return NormalizeScenePath(caller.Owner?.SceneFilePath);
    }

    private void ScheduleScenePlacement(Node marker)
    {
        Node? sceneRoot = marker.Owner ?? marker.GetParent();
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

        if (!_pendingPlacementRoots.Contains(sceneRoot))
        {
            _pendingPlacementRoots.Add(sceneRoot);
        }

        if (!_flushScheduled)
        {
            _flushScheduled = true;
            Callable.From(FlushPendingPlacements).CallDeferred();
        }
    }

    private void ExecuteSceneChange(Node caller, string targetScenePath)
    {
        if (!GodotObject.IsInstanceValid(caller) || !caller.IsInsideTree() || !ResourceLoader.Exists(targetScenePath))
        {
            return;
        }

        if (caller.GetTree().ChangeSceneToFile(targetScenePath) != Error.Ok)
        {
            _transitions.Clear();
        }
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

    private void FlushPendingPlacements()
    {
        _flushScheduled = false;
        Node[] roots = [.. _pendingPlacementRoots];
        _pendingPlacementRoots.Clear();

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

    private static void CollectNodesOfType<T>(Node node, List<T> results) where T : class
    {
        if (node is T match && GodotObject.IsInstanceValid(node) && !node.IsQueuedForDeletion())
        {
            results.Add(match);
        }

        int childCount = node.GetChildCount();
        for (int i = 0; i < childCount; i++)
        {
            CollectNodesOfType(node.GetChild(i), results);
        }
    }
}
