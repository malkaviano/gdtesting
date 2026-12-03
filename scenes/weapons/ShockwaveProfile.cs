using Godot;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Editor resource configuring a derived radial shockwave pulse emitted independently of weapon contact.
/// </summary>
[Tool]
[GlobalClass]
public partial class ShockwaveProfile : AttackEffectProfile
{
    [Export]
    public EffectOrigin Origin { get; set; } = EffectOrigin.FrontSurface;

    [Export(PropertyHint.Range, "0,128,0.5,or_greater,suffix:px")]
    public float ForwardOffset { get; set; } = 8.0f;

    [Export(PropertyHint.Range, "1,128,0.5,or_greater,suffix:px")]
    public float Radius { get; set; } = 24.0f;

    internal override AttackEffectCategory Category => AttackEffectCategory.DerivedArea;

    public override void ValidateFor(ArmedWeaponProfile owner, AttackMoveProfile move)
    {
        base.ValidateFor(owner, move);
        if (Radius <= 0.0f)
        {
            throw new InvalidOperationException(
                $"{owner.GetType().Name} ({owner.Kind}) move '{move.AnimationPrefix}' {nameof(ShockwaveProfile)} requires positive {nameof(Radius)}.");
        }
    }

    /// <summary>
    /// Converts this shockwave resource into a simulation <see cref="ShockwaveEffect"/>.
    /// </summary>
    public override AttackEffect ToAttackEffect() => new ShockwaveEffect(
        TriggerTimeSeconds,
        ForwardOffset,
        Radius,
        Damage,
        Knockback,
        Origin);
}
