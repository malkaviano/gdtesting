using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.World;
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
    private Pawn _attacker = null!;

    /// <summary>
    /// Launches the projectile along an arbitrary <paramref name="direction"/> using <paramref name="spriteFacing"/>
    /// for animation selection against <paramref name="targetMask"/>.
    /// </summary>
    public void Launch(
        System.Numerics.Vector2 direction,
        FacingDirection spriteFacing,
        ProjectileSpec spec,
        uint targetMask,
        Pawn attacker)
    {
        ArgumentNullException.ThrowIfNull(attacker);
        _flight = new ProjectileFlight(direction, spec);
        _targetMask = targetMask;
        _attacker = attacker;
        Play(AnimationNames.ForDirection(AnimationPrefix, spriteFacing));
        var frameDirection = spriteFacing.ToUnitVector();
        var spriteForward = new Vector2(frameDirection.X, frameDirection.Y);
        GlobalRotation = spriteForward.AngleTo(new Vector2(_flight.Direction.X, _flight.Direction.Y));
    }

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
        ray.CollideWithAreas = true;
        ray.CollideWithBodies = false;

        var hit = GetWorld2D().DirectSpaceState.IntersectRay(ray);
        if (CombatQueries.FindDamageReceiver(hit) is { } target
            && !(IsInstanceValid(_attacker) && ReferenceEquals(target, _attacker)))
        {
            System.Numerics.Vector2 dir = _flight.Direction;
            Vector2 knockback = new Vector2(dir.X, dir.Y) * _flight.Spec.Knockback;
            Vector2 impactPosition = hit["position"].AsVector2();
            GameMaster.Instance.ApplyHit(new HitInfo(
                _attacker,
                target,
                _flight.Spec.Damage,
                knockback,
                ImpactPosition: impactPosition,
                CausesBloodSplash: CausesBloodSplash,
                ImpactScene: ImpactScene));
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
