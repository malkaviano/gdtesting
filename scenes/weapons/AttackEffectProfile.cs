using Godot;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Base editor resource for single-shot combat effects emitted at <see cref="TriggerTimeSeconds"/>.
/// </summary>
[Tool]
[GlobalClass]
public abstract partial class AttackEffectProfile : Resource
{
    [Export(PropertyHint.Range, "0,10,0.005,or_greater,suffix:s")]
    public double TriggerTimeSeconds { get; set; } = 0.20;

    [Export(PropertyHint.Range, "0,100,1,or_greater")]
    public int Damage { get; set; } = 1;

    [Export(PropertyHint.Range, "0,200,0.5,or_greater,suffix:px")]
    public float Knockback { get; set; }

    /// <summary>
    /// Converts this authored resource into its immutable simulation <see cref="AttackEffect"/>.
    /// </summary>
    public abstract AttackEffect ToAttackEffect();
}
