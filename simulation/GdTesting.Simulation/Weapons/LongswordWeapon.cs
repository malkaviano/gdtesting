using GdTesting.Simulation.Combat;

namespace GdTesting.Simulation.Weapons;

/// <summary>
/// One-handed longsword with a quick slash and a lunging thrust.
/// </summary>
public sealed class LongswordWeapon : Weapon
{
    private static readonly AttackMove SlashMove = new(
        "attack",
        4.4 / 12.0,
        AttackMotion.None,
        new MeleeStrikeEffect(1.1 / 12.0, ForwardOffset: 13.0f, Radius: 15.0f, Damage: 1));

    private static readonly AttackMove ThrustMove = new(
        "thrust",
        6.0 / 20.0,
        new AttackMotion(WindupSeconds: 0.05, DriveSeconds: 0.10, Distance: 8.0f),
        new MeleeStrikeEffect(2.0 / 20.0, ForwardOffset: 23.0f, Radius: 8.0f, Damage: 1));

    public override WeaponKind Kind => WeaponKind.Longsword1H;
    public override AttackMove? PrimaryAttack => SlashMove;
    public override AttackMove? SecondaryAttack => ThrustMove;
}
