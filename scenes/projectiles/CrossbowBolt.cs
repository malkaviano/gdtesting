using Godot;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Projectiles;

public partial class CrossbowBolt : AnimatedSprite2D
{
    private CrossbowBoltFlight? _flight;

    public void Launch(FacingDirection facing)
    {
        _flight = new CrossbowBoltFlight(facing);
        Play($"bolt_{facing.ToAnimationSuffix()}");
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_flight is null)
        {
            return;
        }

        var travel = _flight.Advance(delta);
        Position += new Vector2(travel.X, travel.Y);
        if (_flight.HasExpired)
        {
            QueueFree();
        }
    }
}
