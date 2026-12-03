namespace GdTesting.Simulation.Combat;

/// <summary>
/// Complete definition of a single weapon attack, supporting one or multiple timed effects driven by simulation time in seconds.
/// </summary>
public sealed record AttackMove
{
    public string AnimationPrefix { get; }
    public double DurationSeconds { get; }
    public AttackMotion Motion { get; }
    public IReadOnlyList<AttackEffect> Effects { get; }
    public AttackEffect? Effect => Effects.Count > 0 ? Effects[0] : null;

    public AttackMove(
        string AnimationPrefix,
        double DurationSeconds,
        AttackMotion Motion,
        AttackEffect? Effect)
        : this(AnimationPrefix, DurationSeconds, Motion, Effect is null ? [] : [Effect])
    {
    }

    public AttackMove(
        string AnimationPrefix,
        double DurationSeconds,
        AttackMotion Motion,
        IReadOnlyList<AttackEffect> Effects)
    {
        ArgumentNullException.ThrowIfNull(Effects);
        this.AnimationPrefix = AnimationPrefix;
        this.DurationSeconds = DurationSeconds;
        this.Motion = Motion;
        this.Effects = Effects.ToArray();
    }

    /// <summary>
    /// Returns the direction-suffixed animation name for <paramref name="facing"/>.
    /// </summary>
    public string GetAnimationName(FacingDirection facing) =>
        AnimationNames.ForDirection(AnimationPrefix, facing);

    public bool Equals(AttackMove? other)
    {
        if (other is null)
        {
            return false;
        }

        return AnimationPrefix == other.AnimationPrefix
            && DurationSeconds.Equals(other.DurationSeconds)
            && Motion.Equals(other.Motion)
            && Effects.SequenceEqual(other.Effects);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(AnimationPrefix);
        hash.Add(DurationSeconds);
        hash.Add(Motion);
        foreach (AttackEffect effect in Effects)
        {
            hash.Add(effect);
        }

        return hash.ToHashCode();
    }
}
