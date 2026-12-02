using Godot;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Enemies;

public partial class BrownBear : CharacterBody2D
{
    public const uint CollisionLayerMask = 2;

    [Export] public Player.Player? Target { get; set; }

    private readonly BrownBearState _state = new();
    private Sprite2D _sprite = null!;
    private double _flashTime;
    public int Health => _state.Health;

    public override void _Ready() => _sprite = GetNode<Sprite2D>("Sprite2D");

    public override void _PhysicsProcess(double delta)
    {
        if (!IsInstanceValid(Target) || Health == 0)
        {
            return;
        }

        Vector2 offset = Target!.GlobalPosition - GlobalPosition;
        BearStep step = _state.Step(new System.Numerics.Vector2(offset.X, offset.Y), delta);
        Velocity = new Vector2(step.Velocity.X, step.Velocity.Y);
        MoveAndSlide();
        _sprite.FrameCoords = new Vector2I(step.Pose, (int)_state.Facing);
        _flashTime -= delta;
        _sprite.SelfModulate = _flashTime > 0 ? new Color(1f, 0.5f, 0.5f) : Colors.White;
        if (step.PawConnected)
        {
            var push = _state.Facing.ToUnitVector();
            Target.MoveAndCollide(new Vector2(push.X, push.Y) * 12);
        }
    }

    public void TakeHit()
    {
        _state.TakeHit();
        _flashTime = 0.16;
        if (Health == 0)
        {
            QueueFree();
        }
    }
}
