namespace GdTesting.Simulation;

/// <summary>
/// Built-in animation prefixes and the directional naming convention shared with SpriteFrames.
/// </summary>
public static class AnimationNames
{
    public const string Idle = "idle";
    public const string Walk = "walk";
    public const string Death = "death";
    public const string Attack = "attack";
    public const string Thrust = "thrust";
    public const string OffhandThrust = "offhand_thrust";
    public const string PairedCut = "paired_cut";
    public const string SwipeThrow = "swipe_throw";
    public const string OverheadSlam = "overhead_slam";
    public const string GroundSlam = "ground_slam";
    public const string Whirlwind = "whirlwind";
    public const string BackstepShot = "backstep_shot";
    public const string Rend = "rend";
    public const string Pounce = "pounce";
    public const string Bolt = "bolt";
    public const string Dagger = "dagger";
    public const string Cast = "cast";

    public static string ForDirection(string prefix, FacingDirection facing) =>
        $"{prefix}_{facing.ToAnimationSuffix()}";
}
