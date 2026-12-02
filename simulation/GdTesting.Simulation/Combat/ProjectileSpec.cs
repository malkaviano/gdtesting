namespace GdTesting.Simulation.Combat;

/// <summary>
/// Ballistic and impact parameters for a launched projectile.
/// </summary>
public readonly record struct ProjectileSpec(
    float Speed,
    double LifetimeSeconds,
    int Damage = 1,
    float Knockback = 0.0f);
