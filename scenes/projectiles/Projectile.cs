using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Projectiles;

/// <summary>
/// Faction-agnostic projectile adapter driven by <see cref="ProjectileFlight"/> and <see cref="IDamageable"/>.
/// </summary>
public partial class Projectile : AnimatedSprite2D
{
    [Export]
    public string AnimationPrefix { get; set; } = AnimationNames.Bolt;

    private ProjectileFlight? _flight;
    private uint _targetMask;
    private Node? _source;

    /// <summary>
    /// Launches the projectile along an arbitrary <paramref name="direction"/> using <paramref name="spriteFacing"/>
    /// for animation selection against <paramref name="targetMask"/>.
    /// </summary>
    public void Launch(
        System.Numerics.Vector2 direction,
        FacingDirection spriteFacing,
        ProjectileSpec spec,
        uint targetMask,
        Node? source = null)
    {
        _flight = new ProjectileFlight(direction, spec);
        _targetMask = targetMask;
        _source = source;
        Play(AnimationNames.ForDirection(AnimationPrefix, spriteFacing));
    }

    /// <summary>
    /// Launches the projectile along cardinal <paramref name="facing"/> against <paramref name="targetMask"/>.
    /// </summary>
    public void Launch(FacingDirection facing, ProjectileSpec spec, uint targetMask, Node? source = null) =>
        Launch(facing.ToUnitVector(), facing, spec, targetMask, source);

    public override void _PhysicsProcess(double delta)
    {
        if (_flight is null)
        {
            return;
        }

        System.Numerics.Vector2 travel = _flight.Advance(delta);
        Vector2 end = GlobalPosition + new Vector2(travel.X, travel.Y);

        using var ray = PhysicsRayQueryParameters2D.Create(GlobalPosition, end, _targetMask);
        ray.HitFromInside = true;
        Node? source = IsInstanceValid(_source) ? _source : null;
        if (source is CollisionObject2D sourceBody)
        {
            ray.Exclude = [sourceBody.GetRid()];
        }

        var hit = GetWorld2D().DirectSpaceState.IntersectRay(ray);
        if (hit.TryGetValue(PhysicsHitKeys.Collider, out Variant collider)
            && collider.AsGodotObject() is IDamageable target)
        {
            System.Numerics.Vector2 dir = _flight.Direction;
            Vector2 knockback = new Vector2(dir.X, dir.Y) * _flight.Spec.Knockback;
            target.ReceiveHit(new HitInfo(_flight.Spec.Damage, knockback, source));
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
