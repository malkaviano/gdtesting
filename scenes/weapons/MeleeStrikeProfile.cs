using Godot;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Editor resource configuring a melee overlap strike without projectile properties.
/// </summary>
[Tool]
[GlobalClass]
public partial class MeleeStrikeProfile : AttackEffectProfile
{
    [Export]
    public MeleeOrigin Origin { get; set; } = MeleeOrigin.FrontSurface;

    [Export(PropertyHint.Range, "0,128,0.5,or_greater,suffix:px")]
    public float ForwardOffset { get; set; } = 4.0f;

    [Export(PropertyHint.Range, "1,128,0.5,or_greater,suffix:px")]
    public float Radius { get; set; } = 12.0f;

    [Export(PropertyHint.Range, "0,10,0.1,or_greater,suffix:s")]
    public double HoldDurationSeconds { get; set; }

    [Export(PropertyHint.Range, "0,10,0.005,or_greater,suffix:s")]
    public double ActiveDurationSeconds { get; set; }

    /// <summary>
    /// Converts this melee definition into a simulation <see cref="MeleeStrikeEffect"/>.
    /// </summary>
    public override AttackEffect ToAttackEffect() => new MeleeStrikeEffect(
        TriggerTimeSeconds,
        ForwardOffset,
        Radius,
        Damage,
        Knockback,
        Origin,
        HoldDurationSeconds,
        ActiveDurationSeconds);
}
