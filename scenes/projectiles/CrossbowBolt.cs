using Godot;
using GdTesting.Scenes.Enemies;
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
        Vector2 end = GlobalPosition + new Vector2(travel.X, travel.Y);
        using var ray = PhysicsRayQueryParameters2D.Create(GlobalPosition, end, BrownBear.CollisionLayerMask);
        ray.HitFromInside = true;
        var hit = GetWorld2D().DirectSpaceState.IntersectRay(ray);
        if (hit.TryGetValue("collider", out var collider) && collider.AsGodotObject() is BrownBear bear)
        {
            bear.TakeHit();
            QueueFree();
            return;
        }
        GlobalPosition = end;
        if (_flight.HasExpired)
        {
            QueueFree();
        }
    }
}
