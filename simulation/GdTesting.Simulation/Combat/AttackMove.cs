namespace GdTesting.Simulation.Combat;

/// <summary>
/// Complete definition of a single weapon attack, driven by simulation time in seconds.
/// </summary>
public sealed record AttackMove(
    string AnimationPrefix,
    double DurationSeconds,
    AttackMotion Motion,
    AttackEffect? Effect)
{
    /// <summary>
    /// Returns the direction-suffixed animation name for <paramref name="facing"/>.
    /// </summary>
    public string GetAnimationName(FacingDirection facing) =>
        AnimationNames.ForDirection(AnimationPrefix, facing);
}
