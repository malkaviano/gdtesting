using Godot;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Npcs;

public partial class Mage : StaticBody2D
{
    [Export]
    public FacingDirection Facing { get; set; } = FacingDirection.Right;

    private AnimatedSprite2D _sprite = null!;

    public override void _Ready()
    {
        _sprite = GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        _sprite.AnimationFinished += Idle;
        Idle();
    }

    public void Cast() => _sprite.Play(AnimationNames.ForDirection("cast", Facing));

    private void Idle() => _sprite.Play(AnimationNames.ForDirection(AnimationNames.Idle, Facing));
}
