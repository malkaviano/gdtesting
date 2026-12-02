using GdTesting.Simulation.Combat;

namespace GdTesting.Simulation.Weapons;

/// <summary>
/// Heavy natural paw swipe used by bear-type pawns.
/// </summary>
public sealed class BearClawsWeapon : Weapon
{
    private static readonly AttackMove SwipeMove = new(
        "attack",
        1.10,
        AttackMotion.None,
        new MeleeStrikeEffect(0.40, ForwardOffset: 18.0f, Radius: 18.0f, Damage: 1, Knockback: 12.0f));

    public override WeaponKind Kind => WeaponKind.BearClaws;
    public override AttackMove? PrimaryAttack => SwipeMove;
}
