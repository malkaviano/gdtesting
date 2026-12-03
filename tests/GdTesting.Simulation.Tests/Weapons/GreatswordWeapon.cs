using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Simulation.Tests.Weapons;

/// <summary>
/// Two-handed greatsword with a wide sweep and a 360-degree whirlwind spin.
/// </summary>
public sealed class GreatswordWeapon : Weapon
{
    private static readonly AttackMove SweepMove = new(
        AnimationNames.Attack,
        6.4 / 12.0,
        AttackMotion.None,
        new MeleeStrikeEffect(
            2.5 / 12.0,
            ForwardOffset: 6.0f,
            Radius: 20.0f,
            Damage: 1,
            Origin: EffectOrigin.FrontSurface));

    private static readonly AttackMove WhirlwindMove = new(
        AnimationNames.Whirlwind,
        11.0 / 24.0,
        AttackMotion.None,
        new MeleeStrikeEffect(
            4.6 / 24.0,
            ForwardOffset: 0.0f,
            Radius: 29.0f,
            Damage: 1,
            Origin: EffectOrigin.BodyCenter));

    public override WeaponKind Kind => WeaponKind.Greatsword2H;
    public override AttackMove? PrimaryAttack => SweepMove;
    public override AttackMove? SecondaryAttack => WhirlwindMove;
    public override double CooldownSeconds => 0.20;
    public override float EngagementRange => 20.0f;
}
