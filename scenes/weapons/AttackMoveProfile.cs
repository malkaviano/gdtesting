using Godot;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Lean editor-authorable attack move composed from optional root motion and a typed effect resource.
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
    public AttackEffectProfile? Effect { get; set; }

    /// <summary>
    /// Converts this authored move into an immutable simulation <see cref="AttackMove"/>.
    /// </summary>
    public AttackMove ToAttackMove() => new(
        AnimationPrefix,
        DurationSeconds,
        Motion?.ToAttackMotion() ?? AttackMotion.None,
        Effect?.ToAttackEffect());
}
