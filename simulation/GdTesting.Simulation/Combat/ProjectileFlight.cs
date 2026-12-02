using System.Numerics;

namespace GdTesting.Simulation.Combat;

/// <summary>
/// Deterministic linear flight integrator for launched projectiles.
/// </summary>
public sealed class ProjectileFlight
{
    private readonly Vector2 _velocity;
    private double _age;

    public Vector2 Direction { get; }
    public FacingDirection Facing { get; }
    public ProjectileSpec Spec { get; }
    public bool HasExpired => _age >= Spec.LifetimeSeconds;

    /// <summary>
    /// Initializes a projectile flight along an arbitrary non-zero <paramref name="direction"/>.
    /// </summary>
    public ProjectileFlight(Vector2 direction, ProjectileSpec spec)
    {
        if (direction == Vector2.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(direction), direction, "Projectile direction cannot be zero.");
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(spec.Speed);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(spec.LifetimeSeconds);

        Direction = Vector2.Normalize(direction);
        Facing = FacingDirectionExtensions.FromVector(Direction);
        Spec = spec;
        _velocity = Direction * spec.Speed;
    }

    /// <summary>
    /// Initializes a projectile flight along cardinal <paramref name="facing"/> using <paramref name="spec"/>.
    /// </summary>
    public ProjectileFlight(FacingDirection facing, ProjectileSpec spec)
        : this(facing.ToUnitVector(), spec)
    {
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
