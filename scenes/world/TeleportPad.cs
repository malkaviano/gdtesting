using System;
using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;
using GdTesting.Simulation.Persistence;

namespace GdTesting.Scenes.World;

/// <summary>
/// Floor teleport trigger and <see cref="ISceneEntry"/> mechanism that delegates scene swaps to <see cref="PlayerStore.TransitionTo"/> and places arriving players around its center.
/// </summary>
public partial class TeleportPad : Area2D, ISceneEntry
{
    [Export(PropertyHint.File, "*.tscn")]
    public string TargetScenePath { get; set; } = string.Empty;

    [Export]
    public float EntryRadius { get; set; } = 24.0f;

    [Export]
    public string DestinationLabel { get; set; } = string.Empty;

    [Export]
    public Color PadTint { get; set; } = Colors.White;

    private bool _triggered;

    public override void _Ready()
    {
        if (GetNodeOrNull<Sprite2D>(nameof(Sprite2D)) is { } sprite)
        {
            sprite.Modulate = PadTint;
        }

        if (GetNodeOrNull<Label>(nameof(Label)) is { } label)
        {
            label.Text = DestinationLabel;
        }

        BodyEntered += OnBodyEntered;
        GameMaster.Instance?.PlayerStore.RegisterEntry(this);
    }

    /// <inheritdoc />
    public EntryMatch Match(SceneTransitionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        string? targetPath = PlayerStore.NormalizeScenePath(TargetScenePath);
        string? sourcePath = PlayerStore.NormalizeScenePath(context.SourceScenePath);
        return targetPath is not null
            && sourcePath is not null
            && string.Equals(targetPath, sourcePath, StringComparison.OrdinalIgnoreCase)
                ? EntryMatch.LinkedScene
                : EntryMatch.None;
    }

    /// <inheritdoc />
    public EntryPose ResolveEntryPose()
    {
        Vector2 offset = SampleRingOffset(MathF.Max(0.0f, EntryRadius));
        return new EntryPose(GlobalPosition + offset, Facing: null);
    }

    /// <summary>
    /// Samples a random offset on the circle of radius <paramref name="radius"/> using <see cref="ValueGenerator"/>.
    /// </summary>
    internal static Vector2 SampleRingOffset(float radius, int? seed = null)
    {
        if (!float.IsFinite(radius) || radius < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(radius), radius, "Entry radius must be finite and non-negative.");
        }

        if (radius == 0.0f)
        {
            return Vector2.Zero;
        }

        float angle = ValueGenerator.NextFloat(seed) * MathF.Tau;
        return new Vector2(MathF.Cos(angle) * radius, MathF.Sin(angle) * radius);
    }

    private void OnBodyEntered(Node2D body)
    {
        if (_triggered
            || string.IsNullOrWhiteSpace(TargetScenePath)
            || body is not Pawn pawn
            || pawn.Faction != Faction.Player
            || !pawn.IsAlive)
        {
            return;
        }

        if (GameMaster.Instance?.PlayerStore.TransitionTo(this, pawn, TargetScenePath) == true)
        {
            _triggered = true;
        }
    }
}
