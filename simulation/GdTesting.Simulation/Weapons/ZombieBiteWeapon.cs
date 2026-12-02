using GdTesting.Simulation.Combat;

namespace GdTesting.Simulation.Weapons;

/// <summary>
/// Slow grabbing zombie bite that roots the target in place for two seconds on contact.
/// </summary>
public sealed class ZombieBiteWeapon : Weapon
{
    private static readonly AttackMove BiteMove = new(
        AnimationNames.Attack,
        2.00,
        AttackMotion.None,
        new MeleeStrikeEffect(
            TriggerTimeSeconds: 0.0,
            ForwardOffset: 2.0f,
            Radius: 5.0f,
            Damage: 1,
            Knockback: 0.0f,
            Origin: MeleeOrigin.FrontSurface,
            HoldDurationSeconds: 2.0));

    public override WeaponKind Kind => WeaponKind.ZombieBite;
    public override AttackMove? PrimaryAttack => BiteMove;
    public override double CooldownSeconds => 1.50;
    public override float EngagementRange => 3.0f;
}
