using System.Collections.Generic;
using System.Linq;
using Godot;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Specialized <see cref="WeaponProfile"/> for melee weapons without projectile emitter configuration.
/// </summary>
[Tool]
[GlobalClass]
public partial class MeleeWeaponProfile : ArmedWeaponProfile
{
    protected override void ValidateProfile(
        IReadOnlyList<AttackMoveProfile> primaryMoves,
        IReadOnlyList<AttackMoveProfile> secondaryMoves)
    {
        ValidateMoves(primaryMoves);
        ValidateMoves(secondaryMoves);
    }

    private void ValidateMoves(IReadOnlyList<AttackMoveProfile> moves)
    {
        foreach (AttackMoveProfile move in moves)
        {
            AttackEffectProfile[] authored = move.Effects.Where(effect => effect is not null).ToArray();
            if (authored.Length == 0 || authored.Any(effect => effect is not MeleeAttackEffectProfile))
            {
                throw new InvalidOperationException(
                    $"{nameof(MeleeWeaponProfile)} ({Kind}) move '{move.AnimationPrefix}' requires one or more melee effect profiles.");
            }
        }
    }
}
