namespace GdTesting.Simulation;

/// <summary>
/// Built-in animation prefixes and the directional naming convention shared with SpriteFrames.
/// </summary>
public static class AnimationNames
{
    public const string Idle = "idle";
    public const string Walk = "walk";
    public const string Attack = "attack";
    public const string Thrust = "thrust";
    public const string Whirlwind = "whirlwind";
    public const string BackstepShot = "backstep_shot";
    public const string Rend = "rend";
    public const string Pounce = "pounce";
    public const string Bolt = "bolt";

    public static string ForDirection(string prefix, FacingDirection facing) =>
        $"{prefix}_{facing.ToAnimationSuffix()}";
}
