using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;

namespace GdTesting.Scenes.World;

/// <summary>
/// Two-way portal pad that transitions a walking player <see cref="Pawn"/> to <see cref="TargetScenePath"/>.
/// </summary>
public partial class TeleportPad : Area2D
{
    [Signal]
    public delegate void TeleportRequestedEventHandler(string targetScenePath);

    [Export(PropertyHint.File, "*.tscn")]
    public string TargetScenePath { get; set; } = string.Empty;

    [Export]
    public string DestinationLabel { get; set; } = string.Empty;

    [Export]
    public Color PadTint { get; set; } = Colors.White;

    [Export]
    public bool AutoChangeScene { get; set; } = true;

    private bool _triggered;

    public override void _Ready()
    {
        CollisionLayer = 0;
        CollisionMask = PhysicsLayers.Player;

        if (GetNodeOrNull<Sprite2D>(nameof(Sprite2D)) is { } sprite)
        {
            sprite.Modulate = PadTint;
        }

        if (GetNodeOrNull<Label>(nameof(Label)) is { } label)
        {
            label.Text = DestinationLabel;
        }

        BodyEntered += OnBodyEntered;
    }

    /// <summary>
    /// Allows the pad to trigger again when reused inside tests or persistent scenes.
    /// </summary>
    public void ResetTrigger() => _triggered = false;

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

        _triggered = true;
        EmitSignal(SignalName.TeleportRequested, TargetScenePath);
        if (AutoChangeScene)
        {
            CallDeferred(MethodName.ChangeScene);
        }
    }

    private void ChangeScene()
    {
        if (ResourceLoader.Exists(TargetScenePath))
        {
            GetTree().ChangeSceneToFile(TargetScenePath);
        }
    }
}
