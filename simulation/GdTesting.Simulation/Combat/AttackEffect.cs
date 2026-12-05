namespace GdTesting.Simulation.Combat;

/// <summary>
/// Reference point on the actor used to project an area combat effect.
/// </summary>
public enum EffectOrigin
{
    BodyCenter,
    FrontSurface,
}

/// <summary>
/// Gameplay effect emitted at <see cref="TriggerTimeSeconds"/>.
/// </summary>
public abstract record AttackEffect(double TriggerTimeSeconds);

/// <summary>The release instant of a cast, independent of the spell equipped.</summary>
public sealed record CastReleaseEffect(double TriggerTimeSeconds) : AttackEffect(TriggerTimeSeconds);

/// <summary>
/// Shared geometry and damage parameters for circular/swept melee attacks projected along the attacker's facing.
/// </summary>
public abstract record MeleeAttackEffect(
    double TriggerTimeSeconds,
    float ForwardOffset,
    float Radius,
    int Damage = 1,
    float Knockback = 0.0f,
    EffectOrigin Origin = EffectOrigin.FrontSurface) : AttackEffect(TriggerTimeSeconds);

/// <summary>
/// Marks a melee effect active across a positive duration window rather than a single instant tick.
/// </summary>
public interface IContinuousMeleeEffect
{
    double TriggerTimeSeconds { get; }
    double ActiveDurationSeconds { get; }
    double ActiveEndSeconds { get; }
}

/// <summary>
/// Marks a melee effect that applies a movement hold/root to struck targets and declares miss-abort policy.
/// </summary>
public interface IGrabMeleeEffect
{
    double HoldDurationSeconds { get; }
    bool AbortOnMiss { get; }
}

/// <summary>
/// Single-tick circular melee overlap strike emitted at <see cref="AttackEffect.TriggerTimeSeconds"/>.
/// </summary>
public sealed record MeleeStrikeEffect(
    double TriggerTimeSeconds,
    float ForwardOffset,
    float Radius,
    int Damage = 1,
    float Knockback = 0.0f,
    EffectOrigin Origin = EffectOrigin.FrontSurface)
    : MeleeAttackEffect(TriggerTimeSeconds, ForwardOffset, Radius, Damage, Knockback, Origin);

/// <summary>
/// Continuous swept-capsule melee attack active across a positive <see cref="ActiveDurationSeconds"/> window.
/// </summary>
public sealed record SweptMeleeEffect : MeleeAttackEffect, IContinuousMeleeEffect
{
    public double ActiveDurationSeconds { get; }
    public double ActiveEndSeconds => TriggerTimeSeconds + ActiveDurationSeconds;

    public SweptMeleeEffect(
        double TriggerTimeSeconds,
        float ForwardOffset,
        float Radius,
        double ActiveDurationSeconds,
        int Damage = 1,
        float Knockback = 0.0f,
        EffectOrigin Origin = EffectOrigin.FrontSurface)
        : base(TriggerTimeSeconds, ForwardOffset, Radius, Damage, Knockback, Origin)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ActiveDurationSeconds);
        this.ActiveDurationSeconds = ActiveDurationSeconds;
    }
}

/// <summary>
/// Instant melee grab/hold attack with explicit hold duration and explicit miss-abort policy.
/// </summary>
public sealed record GrabMeleeEffect : MeleeAttackEffect, IGrabMeleeEffect
{
    public double HoldDurationSeconds { get; }
    public bool AbortOnMiss { get; }

    public GrabMeleeEffect(
        double TriggerTimeSeconds,
        float ForwardOffset,
        float Radius,
        double HoldDurationSeconds,
        bool AbortOnMiss = true,
        int Damage = 1,
        float Knockback = 0.0f,
        EffectOrigin Origin = EffectOrigin.FrontSurface)
        : base(TriggerTimeSeconds, ForwardOffset, Radius, Damage, Knockback, Origin)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(HoldDurationSeconds);
        this.HoldDurationSeconds = HoldDurationSeconds;
        this.AbortOnMiss = AbortOnMiss;
    }
}

/// <summary>
/// Continuous swept melee grab/hold attack combining a positive active window and hold duration.
/// </summary>
public sealed record SweptGrabMeleeEffect : MeleeAttackEffect, IContinuousMeleeEffect, IGrabMeleeEffect
{
    public double ActiveDurationSeconds { get; }
    public double ActiveEndSeconds => TriggerTimeSeconds + ActiveDurationSeconds;
    public double HoldDurationSeconds { get; }
    public bool AbortOnMiss { get; }

    public SweptGrabMeleeEffect(
        double TriggerTimeSeconds,
        float ForwardOffset,
        float Radius,
        double ActiveDurationSeconds,
        double HoldDurationSeconds,
        bool AbortOnMiss = true,
        int Damage = 1,
        float Knockback = 0.0f,
        EffectOrigin Origin = EffectOrigin.FrontSurface)
        : base(TriggerTimeSeconds, ForwardOffset, Radius, Damage, Knockback, Origin)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ActiveDurationSeconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(HoldDurationSeconds);
        this.ActiveDurationSeconds = ActiveDurationSeconds;
        this.HoldDurationSeconds = HoldDurationSeconds;
        this.AbortOnMiss = AbortOnMiss;
    }
}

/// <summary>
/// Derived circular shockwave pulse emitted at <see cref="AttackEffect.TriggerTimeSeconds"/>.
/// </summary>
public sealed record ShockwaveEffect : AttackEffect
{
    public float ForwardOffset { get; }
    public float Radius { get; }
    public int Damage { get; }
    public float Knockback { get; }
    public EffectOrigin Origin { get; }

    public ShockwaveEffect(
        double triggerTimeSeconds,
        float forwardOffset,
        float radius,
        int damage = 1,
        float knockback = 0.0f,
        EffectOrigin origin = EffectOrigin.FrontSurface)
        : base(triggerTimeSeconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(radius);
        ArgumentOutOfRangeException.ThrowIfNegative(damage);
        ArgumentOutOfRangeException.ThrowIfNegative(knockback);
        ForwardOffset = forwardOffset;
        Radius = radius;
        Damage = damage;
        Knockback = knockback;
        Origin = origin;
    }
}

/// <summary>
/// Projectile spawn event emitted when a ranged attack fires.
/// </summary>
public sealed record ProjectileShotEffect(
    double TriggerTimeSeconds,
    ProjectileSpec Projectile) : AttackEffect(TriggerTimeSeconds);
