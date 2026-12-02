namespace GdTesting.Simulation.Combat;

/// <summary>
/// Reference point on the attacker used to project a melee hit volume.
/// </summary>
public enum MeleeOrigin
{
    BodyCenter,
    FrontSurface,
}

/// <summary>
/// Gameplay effect triggered once when an attack reaches <see cref="TriggerTimeSeconds"/>.
/// </summary>
public abstract record AttackEffect(double TriggerTimeSeconds);

/// <summary>
/// Circular melee overlap check projected along the attacker's facing direction.
/// </summary>
public sealed record MeleeStrikeEffect(
    double TriggerTimeSeconds,
    float ForwardOffset,
    float Radius,
    int Damage = 1,
    float Knockback = 0.0f,
    MeleeOrigin Origin = MeleeOrigin.FrontSurface,
    double HoldDurationSeconds = 0.0) : AttackEffect(TriggerTimeSeconds);

/// <summary>
/// Projectile spawn event emitted when a ranged attack fires.
/// </summary>
public sealed record ProjectileShotEffect(
    double TriggerTimeSeconds,
    ProjectileSpec Projectile) : AttackEffect(TriggerTimeSeconds);
