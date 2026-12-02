using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Simulation.Tests.Weapons;

/// <summary>
/// Ranged venom spit attack used by spider-type pawns.
/// </summary>
public sealed class SpiderVenomWeapon : Weapon
{
    public static readonly ProjectileSpec VenomSpec = new(
        Speed: 135.0f,
        LifetimeSeconds: 2.0,
        Damage: 1,
        Knockback: 0.0f);

    private static readonly AttackMove SpitMove = new(
        AnimationNames.Attack,
        1.20,
        AttackMotion.None,
        new ProjectileShotEffect(0.35, VenomSpec));

    public override WeaponKind Kind => WeaponKind.SpiderVenom;
    public override AttackMove? PrimaryAttack => SpitMove;
    public override double CooldownSeconds => 0.80;
    public override float EngagementRange => 90.0f;
}
