using Godot;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Editor resource configuring a ranged projectile launch without melee hitbox properties.
/// </summary>
[Tool]
[GlobalClass]
public partial class ProjectileShotProfile : AttackEffectProfile
{
    [Export(PropertyHint.Range, "1,1000,1,or_greater,suffix:px/s")]
    public float Speed { get; set; } = 180.0f;

    [Export(PropertyHint.Range, "0.05,20,0.1,or_greater,suffix:s")]
    public double LifetimeSeconds { get; set; } = 3.0;

    /// <summary>
    /// Converts this projectile shot definition into a simulation <see cref="ProjectileShotEffect"/>.
    /// </summary>
    public override AttackEffect ToAttackEffect() => new ProjectileShotEffect(
        TriggerTimeSeconds,
        new ProjectileSpec(Speed, LifetimeSeconds, Damage, Knockback));
}
