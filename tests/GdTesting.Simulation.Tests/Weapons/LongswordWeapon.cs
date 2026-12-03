using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Simulation.Tests.Weapons;

/// <summary>
/// One-handed longsword with a quick slash and a lunging thrust.
/// </summary>
public sealed class LongswordWeapon : Weapon
{
    private static readonly AttackMove SlashMove = new(
        AnimationNames.Attack,
        4.4 / 12.0,
        AttackMotion.None,
        new MeleeStrikeEffect(
            1.1 / 12.0,
            ForwardOffset: 5.0f,
            Radius: 15.0f,
            Damage: 1,
            Origin: EffectOrigin.FrontSurface));

    private static readonly AttackMove ThrustMove = new(
        AnimationNames.Thrust,
        6.0 / 20.0,
        new AttackMotion(WindupSeconds: 0.05, DriveSeconds: 0.10, Distance: 8.0f),
        new SweptMeleeEffect(
            0.05,
            ForwardOffset: 12.0f,
            Radius: 10.0f,
            ActiveDurationSeconds: 0.10,
            Damage: 1,
            Origin: EffectOrigin.FrontSurface));

    public override WeaponKind Kind => WeaponKind.Longsword1H;
    public override AttackMove? PrimaryAttack => SlashMove;
    public override AttackMove? SecondaryAttack => ThrustMove;
    public override double CooldownSeconds => 0.15;
    public override float EngagementRange => 14.0f;
}
