using Godot;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Editor resource configuring a continuous swept melee lunge active across a positive duration window.
/// </summary>
[Tool]
[GlobalClass]
public partial class SweptMeleeProfile : MeleeAttackEffectProfile
{
    [Export(PropertyHint.Range, "0.005,10,0.005,or_greater,suffix:s")]
    public double ActiveDurationSeconds { get; set; } = 0.10;

    /// <summary>
    /// Converts this lunge definition into a simulation <see cref="SweptMeleeEffect"/>.
    /// </summary>
    public override AttackEffect ToAttackEffect() => new SweptMeleeEffect(
        TriggerTimeSeconds,
        ForwardOffset,
        Radius,
        ActiveDurationSeconds,
        Damage,
        Knockback,
        Origin);
}
