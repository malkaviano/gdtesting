using System.Linq;
using Godot;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Lean editor-authorable attack move composed from optional root motion and one or more typed effect resources.
/// </summary>
[Tool]
[GlobalClass]
public partial class AttackMoveProfile : Resource
{
    [Export]
    public string AnimationPrefix { get; set; } = AnimationNames.Attack;

    [Export(PropertyHint.Range, "0.01,10,0.01,or_greater,suffix:s")]
    public double DurationSeconds { get; set; } = 0.50;

    [Export]
    public AttackMotionProfile? Motion { get; set; }

    [Export]
    public AttackEffectProfile[] Effects { get; set; } = [];

    /// <summary>
    /// Converts this authored move into an immutable simulation <see cref="AttackMove"/>.
    /// </summary>
    public AttackMove ToAttackMove() => new(
        AnimationPrefix,
        DurationSeconds,
        Motion?.ToAttackMotion() ?? AttackMotion.None,
        Effects.Where(effect => effect is not null).Select(effect => effect.ToAttackEffect()).ToArray());
}
