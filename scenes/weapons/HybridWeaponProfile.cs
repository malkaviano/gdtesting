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

        bool hasNonProjectile = false;
        bool hasProjectile = false;
        foreach (AttackMoveProfile move in primaryMoves.Concat(secondaryMoves))
        {
            foreach (AttackEffectProfile effect in move.Effects.Where(effect => effect is not null))
            {
                if (effect.Category == AttackEffectCategory.Projectile)
                {
                    hasProjectile = true;
                }
                else
                {
                    hasNonProjectile = true;
                }
            }
        }

        if (!hasNonProjectile || !hasProjectile)
        {
            throw new InvalidOperationException(
                $"{nameof(HybridWeaponProfile)} ({Kind}) requires both close/area and projectile effects.");
        }
    }
}
