using Godot;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Gameplay effect category emitted by an <see cref="AttackMoveProfile"/>.
/// </summary>
public enum AttackEffectKind
{
    None = 0,
    Melee = 1,
    Projectile = 2,
}

/// <summary>
/// Editor-authorable attack definition mapped into a simulation <see cref="AttackMove"/>.
/// </summary>
[GlobalClass]
public partial class AttackMoveProfile : Resource
{
    [Export]
    public string AnimationPrefix { get; set; } = "attack";

    [Export(PropertyHint.Range, "0.01,10,0.01,or_greater,suffix:s")]
    public double DurationSeconds { get; set; } = 0.50;

    [ExportGroup("Root Motion")]
    [Export(PropertyHint.Range, "0,5,0.005,or_greater,suffix:s")]
    public double MotionWindupSeconds { get; set; }

    [Export(PropertyHint.Range, "0,5,0.005,or_greater,suffix:s")]
    public double MotionDriveSeconds { get; set; }

    [Export(PropertyHint.Range, "-128,128,0.5,or_greater,or_less,suffix:px")]
    public float MotionDistance { get; set; }

    [ExportGroup("Effect")]
    [Export]
    public AttackEffectKind EffectKind { get; set; } = AttackEffectKind.Melee;

    [Export(PropertyHint.Range, "0,10,0.005,or_greater,suffix:s")]
    public double TriggerTimeSeconds { get; set; } = 0.20;

    [Export(PropertyHint.Range, "0,100,1,or_greater")]
    public int Damage { get; set; } = 1;

    [Export(PropertyHint.Range, "0,200,0.5,or_greater,suffix:px")]
    public float Knockback { get; set; }

    [ExportGroup("Melee")]
    [Export]
    public MeleeOrigin MeleeOrigin { get; set; } = MeleeOrigin.FrontSurface;

    [Export(PropertyHint.Range, "0,128,0.5,or_greater,suffix:px")]
    public float ForwardOffset { get; set; } = 4.0f;

    [Export(PropertyHint.Range, "1,128,0.5,or_greater,suffix:px")]
    public float Radius { get; set; } = 12.0f;

    [Export(PropertyHint.Range, "0,10,0.1,or_greater,suffix:s")]
    public double HoldDurationSeconds { get; set; }

    [ExportGroup("Projectile")]
    [Export(PropertyHint.Range, "1,1000,1,or_greater,suffix:px/s")]
    public float ProjectileSpeed { get; set; } = 180.0f;

    [Export(PropertyHint.Range, "0.05,20,0.1,or_greater,suffix:s")]
    public double ProjectileLifetimeSeconds { get; set; } = 3.0;

    /// <summary>
    /// Converts the Inspector-authored parameters into an immutable simulation <see cref="AttackMove"/>.
    /// </summary>
    public AttackMove ToAttackMove()
    {
        AttackMotion motion = MotionDriveSeconds > 0.0 && MotionDistance != 0.0f
            ? new AttackMotion(MotionWindupSeconds, MotionDriveSeconds, MotionDistance)
            : AttackMotion.None;

        AttackEffect? effect = EffectKind switch
        {
            AttackEffectKind.Melee => new MeleeStrikeEffect(
                TriggerTimeSeconds,
                ForwardOffset,
                Radius,
                Damage,
                Knockback,
                MeleeOrigin,
                HoldDurationSeconds),
            AttackEffectKind.Projectile => new ProjectileShotEffect(
                TriggerTimeSeconds,
                new ProjectileSpec(
                    ProjectileSpeed,
                    ProjectileLifetimeSeconds,
                    Damage,
                    Knockback)),
            _ => null,
        };

        return new AttackMove(AnimationPrefix, DurationSeconds, motion, effect);
    }
}
