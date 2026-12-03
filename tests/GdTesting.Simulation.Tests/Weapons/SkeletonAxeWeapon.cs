using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Simulation.Tests.Weapons;

/// <summary>
/// Compact hand-axe chop used by skeleton warriors.
/// </summary>
public sealed class SkeletonAxeWeapon : Weapon
{
    private static readonly AttackMove ChopMove = new(
        AnimationNames.Attack,
        0.70,
        AttackMotion.None,
        new MeleeStrikeEffect(
            TriggerTimeSeconds: 0.25,
            ForwardOffset: 5.0f,
            Radius: 13.0f,
            Damage: 1,
            Knockback: 6.0f,
            Origin: EffectOrigin.FrontSurface));

    public override WeaponKind Kind => WeaponKind.SkeletonAxe;
    public override AttackMove? PrimaryAttack => ChopMove;
    public override double CooldownSeconds => 0.45;
    public override float EngagementRange => 12.0f;
}
