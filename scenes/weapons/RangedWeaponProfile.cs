using System.Collections.Generic;
using System.Linq;
using Godot;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Specialized <see cref="WeaponProfile"/> for ranged weapons requiring a configured <see cref="ProjectileEmitter"/>.
/// </summary>
[Tool]
[GlobalClass]
public partial class RangedWeaponProfile : ArmedWeaponProfile, IProjectileWeaponProfile
{
    [Export]
    public ProjectileEmitterProfile? ProjectileEmitter { get; set; }

    public PackedScene? ProjectileScene => ProjectileEmitter?.ProjectileScene;

    protected override void ValidateProfile(
        IReadOnlyList<AttackMoveProfile> primaryMoves,
        IReadOnlyList<AttackMoveProfile> secondaryMoves)
    {
        if (ProjectileEmitter is null)
        {
            throw new InvalidOperationException(
                $"{nameof(RangedWeaponProfile)} ({Kind}) requires a configured {nameof(ProjectileEmitter)}.");
        }

        ProjectileEmitter.Validate();
        ValidateMoves(primaryMoves);
        ValidateMoves(secondaryMoves);
    }

    private void ValidateMoves(IReadOnlyList<AttackMoveProfile> moves)
    {
        foreach (AttackMoveProfile move in moves)
        {
            AttackEffectProfile[] authored = move.Effects.Where(effect => effect is not null).ToArray();
            if (authored.Length == 0 || authored.Any(effect => effect is not ProjectileShotProfile))
            {
                throw new InvalidOperationException(
                    $"{nameof(RangedWeaponProfile)} ({Kind}) move '{move.AnimationPrefix}' requires one or more {nameof(ProjectileShotProfile)} effects.");
            }
        }
    }
}
