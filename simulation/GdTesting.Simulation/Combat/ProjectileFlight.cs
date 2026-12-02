using System.Numerics;

namespace GdTesting.Simulation.Combat;

/// <summary>
/// Deterministic linear flight integrator for launched projectiles.
/// </summary>
public sealed class ProjectileFlight
{
    private readonly Vector2 _velocity;
    private double _age;

    public FacingDirection Facing { get; }
    public ProjectileSpec Spec { get; }
    public bool HasExpired => _age >= Spec.LifetimeSeconds;

    /// <summary>
    /// Initializes a projectile flight along <paramref name="facing"/> using <paramref name="spec"/>.
    /// </summary>
    public ProjectileFlight(FacingDirection facing, ProjectileSpec spec)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(spec.Speed);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(spec.LifetimeSeconds);

        Facing = facing;
        Spec = spec;
        _velocity = facing.ToUnitVector() * spec.Speed;
    }

    /// <summary>
    /// Advances the flight by <paramref name="deltaSeconds"/> and returns the displacement vector.
    /// </summary>
    public Vector2 Advance(double deltaSeconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(deltaSeconds);
        double previousAge = _age;
        _age = Math.Min(_age + deltaSeconds, Spec.LifetimeSeconds);
        return _velocity * (float)(_age - previousAge);
    }
}
