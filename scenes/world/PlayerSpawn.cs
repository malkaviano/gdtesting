using System;
using System.Collections.Generic;
using Godot;
using GdTesting.Simulation;
using GdTesting.Simulation.Pawns;
using GdTesting.Simulation.Persistence;

namespace GdTesting.Scenes.World;

/// <summary>
/// Editor-visible spawn marker designating where the player <see cref="Pawns.Pawn"/> enters a map scene.
/// </summary>
[Tool, GlobalClass]
public partial class PlayerSpawn : Marker2D
{
    private static readonly Color MarkerFill = new(0.20f, 0.85f, 0.72f, 0.28f);
    private static readonly Color MarkerOutline = new(0.25f, 0.95f, 0.80f, 0.90f);
    private static readonly Rect2 BodySilhouette = new(-7.0f, -26.0f, 14.0f, 26.0f);

    private string _spawnId = SceneTransitionStore.DefaultSpawnId;
    private FacingDirection _initialFacing = PawnState.DefaultFacing;

    [Export]
    public string SpawnId
    {
        get => _spawnId;
        set
        {
            _spawnId = value ?? string.Empty;
            NotifyEditorChanged();
        }
    }

    [Export]
    public FacingDirection InitialFacing
    {
        get => _initialFacing;
        set
        {
            _initialFacing = value;
            NotifyEditorChanged();
        }
    }

    [Export]
    public PackedScene? PlayerScene { get; set; }

    public override void _Ready()
    {
        if (Engine.IsEditorHint())
        {
            QueueRedraw();
            return;
        }

        GameMaster.Instance?.RegisterPlayerSpawn(this);
    }

    public override string[] _GetConfigurationWarnings()
    {
        var warnings = new List<string>();
        if (string.IsNullOrWhiteSpace(_spawnId))
        {
            warnings.Add("SpawnId cannot be empty.");
        }
        else if ((Owner ?? GetParent()) is { } root)
        {
            string normalized = _spawnId.Trim();
            int matches = CountMatchingSpawns(root, normalized);
            if (matches > 1)
            {
                warnings.Add($"Duplicate PlayerSpawn SpawnId '{normalized}' in scene '{root.Name}'.");
            }
        }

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

        var center = new Vector2(0.0f, -13.0f);
        Vector2 dir = _initialFacing switch
        {
            FacingDirection.Down => Vector2.Down,
            FacingDirection.Left => Vector2.Left,
            FacingDirection.Right => Vector2.Right,
            FacingDirection.Up => Vector2.Up,
            _ => Vector2.Right,
        };
        Vector2 tip = center + dir * 9.0f;
        Vector2 side = new(-dir.Y, dir.X);
        DrawLine(center, tip, MarkerOutline, 1.5f);
        DrawLine(tip, tip - dir * 3.0f + side * 2.5f, MarkerOutline, 1.5f);
        DrawLine(tip, tip - dir * 3.0f - side * 2.5f, MarkerOutline, 1.5f);
    }

    private void NotifyEditorChanged()
    {
        if (Engine.IsEditorHint() && IsInsideTree())
        {
            QueueRedraw();
            UpdateConfigurationWarnings();
        }
    }

    private static int CountMatchingSpawns(Node node, string normalizedSpawnId)
    {
        int count = node is PlayerSpawn spawn
            && string.Equals(spawn.SpawnId.Trim(), normalizedSpawnId, StringComparison.OrdinalIgnoreCase)
                ? 1
                : 0;
        int childCount = node.GetChildCount();
        for (int i = 0; i < childCount; i++)
        {
            count += CountMatchingSpawns(node.GetChild(i), normalizedSpawnId);
        }

        return count;
    }
}
