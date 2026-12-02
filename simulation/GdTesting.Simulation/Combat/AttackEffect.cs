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
/// Gameplay effect emitted at <see cref="TriggerTimeSeconds"/> (single-shot by default, or continuous when active duration is positive).
/// </summary>
public abstract record AttackEffect(double TriggerTimeSeconds);

/// <summary>
/// Circular melee overlap check (or swept capsule corridor across steps) projected along the attacker's facing direction.
/// </summary>
public sealed record MeleeStrikeEffect(
    double TriggerTimeSeconds,
    float ForwardOffset,
    float Radius,
    int Damage = 1,
    float Knockback = 0.0f,
    MeleeOrigin Origin = MeleeOrigin.FrontSurface,
    double HoldDurationSeconds = 0.0,
    double ActiveDurationSeconds = 0.0) : AttackEffect(TriggerTimeSeconds)
{
    public bool IsContinuous => ActiveDurationSeconds > 0.0;
    public double ActiveEndSeconds => TriggerTimeSeconds + Math.Max(0.0, ActiveDurationSeconds);
}

/// <summary>
/// Projectile spawn event emitted when a ranged attack fires.
/// </summary>
public sealed record ProjectileShotEffect(
    double TriggerTimeSeconds,
    ProjectileSpec Projectile) : AttackEffect(TriggerTimeSeconds);
