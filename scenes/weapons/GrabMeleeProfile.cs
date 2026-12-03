using Godot;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Editor resource configuring a grab/hold melee strike with explicit hold duration and miss-abort policy.
/// </summary>
[Tool]
[GlobalClass]
public partial class GrabMeleeProfile : MeleeAttackEffectProfile
{
    [Export(PropertyHint.Range, "0.1,10,0.1,or_greater,suffix:s")]
    public double HoldDurationSeconds { get; set; } = 2.0;

    [Export]
    public bool AbortOnMiss { get; set; } = true;

    public override void ValidateFor(ArmedWeaponProfile owner, AttackMoveProfile move)
    {
        base.ValidateFor(owner, move);
        if (HoldDurationSeconds <= 0.0)
        {
            throw new InvalidOperationException(
                $"{owner.GetType().Name} ({owner.Kind}) move '{move.AnimationPrefix}' {nameof(GrabMeleeProfile)} requires positive {nameof(HoldDurationSeconds)}.");
        }
    }

    /// <summary>
    /// Converts this grab definition into a simulation <see cref="GrabMeleeEffect"/>.
    /// </summary>
    public override AttackEffect ToAttackEffect() => new GrabMeleeEffect(
        TriggerTimeSeconds,
        ForwardOffset,
        Radius,
        HoldDurationSeconds,
        AbortOnMiss,
        Damage,
        Knockback,
        Origin);
}
