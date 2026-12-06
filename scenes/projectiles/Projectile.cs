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

    [Export]
    public GpuParticles2D? Trail { get; set; }

    [Export]
    public PackedScene? ImpactScene { get; set; }

    [Export]
    public bool CausesBloodSplash { get; set; } = true;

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
        var frameDirection = spriteFacing.ToUnitVector();
        var spriteForward = new Vector2(frameDirection.X, frameDirection.Y);
        GlobalRotation = spriteForward.AngleTo(new Vector2(_flight.Direction.X, _flight.Direction.Y));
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
        ray.CollideWithAreas = true;
        ray.CollideWithBodies = false;

        var hit = GetWorld2D().DirectSpaceState.IntersectRay(ray);
        if (CombatQueries.FindDamageReceiver(hit) is { } target && !ReferenceEquals(target, source))
        {
            System.Numerics.Vector2 dir = _flight.Direction;
            Vector2 knockback = new Vector2(dir.X, dir.Y) * _flight.Spec.Knockback;
            Vector2 impactPosition = hit["position"].AsVector2();
            target.ReceiveHit(new HitInfo(
                _flight.Spec.Damage,
                knockback,
                source,
                ImpactPosition: impactPosition,
                CausesBloodSplash: CausesBloodSplash));
            if (ImpactScene is not null)
            {
                var impact = ImpactScene.Instantiate<Node2D>();
                AddSibling(impact);
                impact.GlobalPosition = impactPosition;
            }
            FinishFlight();
            return;
        }

        GlobalPosition = end;
        if (_flight.HasExpired)
        {
            FinishFlight();
        }
    }

    private void FinishFlight()
    {
        if (Trail is { SpeedScale: > 0 } trail)
        {
            trail.Emitting = false;
            trail.Reparent(GetParent());
            var timer = GetTree().CreateTimer(trail.Lifetime / trail.SpeedScale, processAlways: false);
            timer.Connect(SceneTreeTimer.SignalName.Timeout, new Callable(trail, Node.MethodName.QueueFree));
        }
        QueueFree();
    }
}
