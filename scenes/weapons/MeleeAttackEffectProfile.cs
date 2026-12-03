using Godot;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Base editor resource for melee overlap effects with shared origin, forward offset, and radius.
/// </summary>
[Tool]
[GlobalClass]
public abstract partial class MeleeAttackEffectProfile : AttackEffectProfile
{
    [Export]
    public EffectOrigin Origin { get; set; } = EffectOrigin.FrontSurface;

    [Export(PropertyHint.Range, "0,128,0.5,or_greater,suffix:px")]
    public float ForwardOffset { get; set; } = 4.0f;

    [Export(PropertyHint.Range, "1,128,0.5,or_greater,suffix:px")]
    public float Radius { get; set; } = 12.0f;

    internal override AttackEffectCategory Category => AttackEffectCategory.DirectMelee;

    public override void ValidateFor(ArmedWeaponProfile owner, AttackMoveProfile move)
    {
        base.ValidateFor(owner, move);
        if (Radius <= 0.0f)
        {
            throw new InvalidOperationException(
                $"{owner.GetType().Name} ({owner.Kind}) move '{move.AnimationPrefix}' {GetType().Name} requires positive {nameof(Radius)}.");
        }
    }
}
