using Godot;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Editor resource configuring an instant single-tick melee strike.
/// </summary>
[Tool]
[GlobalClass]
public partial class MeleeStrikeProfile : MeleeAttackEffectProfile
{
    /// <summary>
    /// Converts this strike definition into a simulation <see cref="MeleeStrikeEffect"/>.
    /// </summary>
    public override AttackEffect ToAttackEffect() => new MeleeStrikeEffect(
        TriggerTimeSeconds,
        ForwardOffset,
        Radius,
        Damage,
        Knockback,
        Origin);
}
