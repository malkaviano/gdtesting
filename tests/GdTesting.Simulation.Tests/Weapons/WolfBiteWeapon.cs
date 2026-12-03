using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Simulation.Tests.Weapons;

/// <summary>
/// Agile lunging bite used by wolf-type pawns.
/// </summary>
public sealed class WolfBiteWeapon : Weapon
{
    private static readonly AttackMove BiteMove = new(
        AnimationNames.Attack,
        0.80,
        new AttackMotion(WindupSeconds: 0.24, DriveSeconds: 0.14, Distance: 16.0f),
        new SweptMeleeEffect(
            TriggerTimeSeconds: 0.24,
            ForwardOffset: 4.0f,
            Radius: 11.0f,
            ActiveDurationSeconds: 0.14,
            Damage: 1,
            Knockback: 6.0f,
            Origin: EffectOrigin.FrontSurface));

    public override WeaponKind Kind => WeaponKind.WolfBite;
    public override AttackMove? PrimaryAttack => BiteMove;
    public override double CooldownSeconds => 0.50;
    public override float EngagementRange => 18.0f;
}
