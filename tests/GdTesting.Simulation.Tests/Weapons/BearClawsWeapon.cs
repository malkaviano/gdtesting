using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Simulation.Tests.Weapons;

/// <summary>
/// Heavy natural paw swipe used by bear-type pawns.
/// </summary>
public sealed class BearClawsWeapon : Weapon
{
    private static readonly AttackMove SwipeMove = new(
        AnimationNames.Attack,
        1.10,
        AttackMotion.None,
        new MeleeStrikeEffect(
            0.40,
            ForwardOffset: 4.0f,
            Radius: 14.0f,
            Damage: 1,
            Knockback: 12.0f,
            Origin: EffectOrigin.FrontSurface));

    public override WeaponKind Kind => WeaponKind.BearClaws;
    public override AttackMove? PrimaryAttack => SwipeMove;
    public override double CooldownSeconds => 0.60;
    public override float EngagementRange => 10.0f;
}
