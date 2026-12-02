using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Simulation.Tests.Weapons;

/// <summary>
/// Ranged crossbow supporting standing shots and an evasive backstep shot.
/// </summary>
public sealed class CrossbowWeapon : Weapon
{
    public static readonly ProjectileSpec BoltSpec = new(
        Speed: 180.0f,
        LifetimeSeconds: 3.0,
        Damage: 1);

    private static readonly AttackMove ShotMove = new(
        AnimationNames.Attack,
        4.6 / 12.0,
        AttackMotion.None,
        new ProjectileShotEffect(1.1 / 12.0, BoltSpec));

    private static readonly AttackMove BackstepShotMove = new(
        AnimationNames.BackstepShot,
        9.5 / 20.0,
        new AttackMotion(WindupSeconds: 0.075, DriveSeconds: 0.10, Distance: -24.0f),
        new ProjectileShotEffect(5.0 / 20.0, BoltSpec));

    public override WeaponKind Kind => WeaponKind.Crossbow;
    public override AttackMove? PrimaryAttack => ShotMove;
    public override AttackMove? SecondaryAttack => BackstepShotMove;
    public override double CooldownSeconds => 0.35;
    public override float EngagementRange => 110.0f;
}
