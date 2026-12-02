using GdTesting.Simulation.Combat;

namespace GdTesting.Simulation.Weapons;

/// <summary>
/// Unarmed stance without attack capabilities.
/// </summary>
public sealed class UnarmedWeapon : Weapon
{
    public override WeaponKind Kind => WeaponKind.Unarmed;
    public override AttackMove? PrimaryAttack => null;
    public override double CooldownSeconds => 0.0;
    public override float EngagementRange => 0.0f;
}
