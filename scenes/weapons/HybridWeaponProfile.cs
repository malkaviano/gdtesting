using System.Collections.Generic;
using System.Linq;
using Godot;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Specialized <see cref="WeaponProfile"/> for weapons combining melee strikes and projectile launches across moves or within a combo move.
/// </summary>
[Tool]
[GlobalClass]
public partial class HybridWeaponProfile : ArmedWeaponProfile, IProjectileWeaponProfile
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
                $"{nameof(HybridWeaponProfile)} ({Kind}) requires a configured {nameof(ProjectileEmitter)}.");
        }

        ProjectileEmitter.Validate();

        bool hasMelee = false;
        bool hasProjectile = false;
        foreach (AttackMoveProfile move in primaryMoves.Concat(secondaryMoves))
        {
            AttackEffectProfile[] authored = move.Effects.Where(effect => effect is not null).ToArray();
            if (authored.Length == 0)
            {
                throw new InvalidOperationException(
                    $"{nameof(HybridWeaponProfile)} ({Kind}) move '{move.AnimationPrefix}' requires at least one effect profile.");
            }

            foreach (AttackEffectProfile effect in authored)
            {
                if (effect is MeleeAttackEffectProfile)
                {
                    hasMelee = true;
                }
                else if (effect is ProjectileShotProfile)
                {
                    hasProjectile = true;
                }
            }
        }

        if (!hasMelee || !hasProjectile)
        {
            throw new InvalidOperationException(
                $"{nameof(HybridWeaponProfile)} ({Kind}) requires both melee and projectile effects.");
        }
    }
}
