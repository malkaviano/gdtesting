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

        bool hasProjectile = false;
        foreach (AttackMoveProfile move in primaryMoves.Concat(secondaryMoves))
        {
            foreach (AttackEffectProfile effect in move.Effects.Where(effect => effect is not null))
            {
                if (effect.Category == AttackEffectCategory.DirectMelee)
                {
                    throw new InvalidOperationException(
                        $"{nameof(RangedWeaponProfile)} ({Kind}) move '{move.AnimationPrefix}' cannot include direct melee strikes; use {nameof(HybridWeaponProfile)}.");
                }

                if (effect.Category == AttackEffectCategory.Projectile)
                {
                    hasProjectile = true;
                }
            }
        }

        if (!hasProjectile)
        {
            throw new InvalidOperationException(
                $"{nameof(RangedWeaponProfile)} ({Kind}) requires at least one projectile effect.");
        }
    }
}
