using GdTesting.Simulation.Combat;

namespace GdTesting.Simulation.Weapons;

/// <summary>
/// Slow grabbing zombie bite that roots the target in place for two seconds on contact.
/// </summary>
public sealed class ZombieBiteWeapon : Weapon
{
    private static readonly AttackMove BiteMove = new(
        "attack",
        2.30,
        AttackMotion.None,
        new MeleeStrikeEffect(
            TriggerTimeSeconds: 0.30,
            ForwardOffset: 4.0f,
            Radius: 12.0f,
            Damage: 1,
            Knockback: 0.0f,
            Origin: MeleeOrigin.FrontSurface,
            HoldDurationSeconds: 2.0));

    public override WeaponKind Kind => WeaponKind.ZombieBite;
    public override AttackMove? PrimaryAttack => BiteMove;
    public override double CooldownSeconds => 1.50;
}
