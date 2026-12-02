namespace GdTesting.Simulation;

/// <summary>
/// Cardinal facing directions matching the 4-row sprite sheet layout.
/// </summary>
public enum FacingDirection
{
    Down,
    Left,
    Right,
    Up,
}

/// <summary>
/// Helpers for <see cref="FacingDirection"/>.
/// </summary>
public static class FacingDirectionExtensions
{
    /// <summary>
    /// Returns the lowercase animation suffix corresponding to the facing direction.
    /// </summary>
    public static string ToAnimationSuffix(this FacingDirection facing) => facing switch
    {
        FacingDirection.Down => "down",
        FacingDirection.Left => "left",
        FacingDirection.Right => "right",
        FacingDirection.Up => "up",
        _ => throw new ArgumentOutOfRangeException(nameof(facing), facing, "Unsupported facing direction."),
    };
}
