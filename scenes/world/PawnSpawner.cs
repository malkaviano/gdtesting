using System;
using System.Collections.Generic;
using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;

namespace GdTesting.Scenes.World;

/// <summary>
/// Editor-visible base marker for standalone scene pawn spawners.
/// </summary>
[Tool]
public abstract partial class PawnSpawner : Marker2D
{
    private static readonly Color DefaultFill = new(0.92f, 0.32f, 0.28f, 0.28f);
    private static readonly Color DefaultOutline = new(0.98f, 0.42f, 0.36f, 0.90f);
    private static readonly Rect2 BodySilhouette = new(-7.0f, -26.0f, 14.0f, 26.0f);

    private Node? _boundSceneRoot;
    private Action? _sceneRootReadyHandler;

    /// <summary>
    /// Live pawns currently managed by this spawner.
    /// </summary>
    public abstract IReadOnlyList<Pawn> ActivePawns { get; }

    protected virtual Color MarkerFill => DefaultFill;
    protected virtual Color MarkerOutline => DefaultOutline;

    public override void _Ready()
    {
        if (Engine.IsEditorHint())
        {
            QueueRedraw();
            return;
        }

        ScheduleSpawnOnSceneReady();
    }

    public override void _ExitTree()
    {
        DetachSceneRootReady();
        base._ExitTree();
    }

    public override string[] _GetConfigurationWarnings()
    {
        var warnings = new List<string>();
        ValidateConfiguration(warnings);
        return [.. warnings];
    }

    public override void _Draw()
    {
        if (!Engine.IsEditorHint())
        {
            return;
        }

        DrawCircle(Vector2.Zero, 2.5f, MarkerOutline);
        DrawRect(BodySilhouette, MarkerFill, filled: true);
        DrawRect(BodySilhouette, MarkerOutline, filled: false, width: 1.0f);
        DrawEditorOverlay();
    }

    /// <summary>
    /// Materializes this spawner's pawn(s) into <paramref name="sceneRoot"/> and returns the spawned instances.
    /// </summary>
    public abstract IReadOnlyList<Pawn> SpawnInto(Node sceneRoot);

    protected virtual void DrawEditorOverlay()
    {
    }

    protected virtual void ValidateConfiguration(List<string> warnings)
    {
    }

    protected Node? ResolveSceneRoot() => Owner ?? GetParent();

    protected Pawn InstantiateAndAddPawn(
        Node sceneRoot,
        PackedScene pawnScene,
        Vector2 globalPosition,
        FacingDirection? facing = null)
    {
        ArgumentNullException.ThrowIfNull(sceneRoot);
        ArgumentNullException.ThrowIfNull(pawnScene);

        Pawn pawn = pawnScene.Instantiate<Pawn>();

        pawn.Position = sceneRoot is Node2D root2D
            ? root2D.ToLocal(globalPosition)
            : Position;
        sceneRoot.AddChild(pawn);
        pawn.GlobalPosition = globalPosition;

        if (facing is { } desiredFacing && desiredFacing != pawn.Facing)
        {
            pawn.SetFacing(desiredFacing);
        }

        return pawn;
    }

    protected void NotifyEditorChanged()
    {
        if (Engine.IsEditorHint() && IsInsideTree())
        {
            QueueRedraw();
            UpdateConfigurationWarnings();
        }
    }

    private void ScheduleSpawnOnSceneReady()
    {
        Node? sceneRoot = ResolveSceneRoot();
        if (sceneRoot is null || !GodotObject.IsInstanceValid(sceneRoot))
        {
            return;
        }

        if (!sceneRoot.IsNodeReady())
        {
            DetachSceneRootReady();
            _boundSceneRoot = sceneRoot;
            _sceneRootReadyHandler = OnSceneRootReady;
            sceneRoot.Ready += _sceneRootReadyHandler;
            return;
        }

        Callable.From(SpawnDeferred).CallDeferred();
    }

    private void OnSceneRootReady()
    {
        Node? sceneRoot = _boundSceneRoot;
        DetachSceneRootReady();
        if (IsSpawnerActive(sceneRoot))
        {
            SpawnInto(sceneRoot!);
        }
    }

    private void SpawnDeferred()
    {
        Node? sceneRoot = ResolveSceneRoot();
        if (IsSpawnerActive(sceneRoot))
        {
            SpawnInto(sceneRoot!);
        }
    }

    private void DetachSceneRootReady()
    {
        if (_boundSceneRoot is not null && _sceneRootReadyHandler is not null && GodotObject.IsInstanceValid(_boundSceneRoot))
        {
            _boundSceneRoot.Ready -= _sceneRootReadyHandler;
        }

        _boundSceneRoot = null;
        _sceneRootReadyHandler = null;
    }

    private bool IsSpawnerActive(Node? sceneRoot) =>
        GodotObject.IsInstanceValid(this)
        && IsInsideTree()
        && !IsQueuedForDeletion()
        && sceneRoot is not null
        && GodotObject.IsInstanceValid(sceneRoot)
        && sceneRoot.IsInsideTree()
        && !sceneRoot.IsQueuedForDeletion();
}
