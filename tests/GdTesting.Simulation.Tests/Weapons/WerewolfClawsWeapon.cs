using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Simulation.Tests.Weapons;

/// <summary>
/// Ferocious multi-attack claw moveset that randomly selects between lateral slash, heavy rend, and forward pounce.
/// </summary>
public sealed class WerewolfClawsWeapon : Weapon
{
    private static readonly AttackMove SlashMove = new(
        AnimationNames.Attack,
        0.65,
        new AttackMotion(WindupSeconds: 0.16, DriveSeconds: 0.10, Distance: 6.0f),
        new SweptMeleeEffect(
            TriggerTimeSeconds: 0.16,
            ForwardOffset: 6.0f,
            Radius: 18.0f,
            ActiveDurationSeconds: 0.10,
            Damage: 1,
            Knockback: 10.0f,
            Origin: EffectOrigin.FrontSurface));

    private static readonly AttackMove RendMove = new(
        AnimationNames.Rend,
        0.85,
        new AttackMotion(WindupSeconds: 0.24, DriveSeconds: 0.12, Distance: 10.0f),
        new SweptMeleeEffect(
            TriggerTimeSeconds: 0.24,
            ForwardOffset: 8.0f,
            Radius: 17.0f,
            ActiveDurationSeconds: 0.12,
            Damage: 2,
            Knockback: 14.0f,
            Origin: EffectOrigin.FrontSurface));

    private static readonly AttackMove PounceMove = new(
        AnimationNames.Pounce,
        0.75,
        new AttackMotion(WindupSeconds: 0.18, DriveSeconds: 0.14, Distance: 20.0f),
        new SweptMeleeEffect(
            TriggerTimeSeconds: 0.18,
            ForwardOffset: 6.0f,
            Radius: 15.0f,
            ActiveDurationSeconds: 0.14,
            Damage: 1,
            Knockback: 8.0f,
            Origin: EffectOrigin.FrontSurface));

    public static IReadOnlyList<AttackMove> PrimaryMoves { get; } = [SlashMove, RendMove, PounceMove];

    public override WeaponKind Kind => WeaponKind.WerewolfClaws;
    public override AttackMove? PrimaryAttack => SlashMove;
    public override double CooldownSeconds => 0.40;
    public override float EngagementRange => 18.0f;

    public override IReadOnlyList<AttackMove> GetPrimaryMoves() => PrimaryMoves;

    /// <summary>
    /// Selects a randomized primary claw attack using <paramref name="randomIndex"/>.
    /// </summary>
    public override AttackMove? ResolveAttack(AttackInput input, Func<int, int>? randomIndex)
    {
        if (input != AttackInput.Primary)
        {
            return null;
        }

        if (randomIndex is null)
        {
            return PrimaryMoves[0];
        }

        int raw = randomIndex(PrimaryMoves.Count);
        int index = ((raw % PrimaryMoves.Count) + PrimaryMoves.Count) % PrimaryMoves.Count;
        return PrimaryMoves[index];
    }
}
