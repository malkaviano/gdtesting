using System.Numerics;

namespace GdTesting.Simulation;

/// <summary>
/// Cardinal facing directions matching the 4-row sprite sheet layout.
/// </summary>
public enum FacingDirection
{
    Down = 0,
    Left = 1,
    Right = 2,
    Up = 3,
}

/// <summary>
/// Helpers for <see cref="FacingDirection"/>.
/// </summary>
public static class FacingDirectionExtensions
{
    /// <summary>
    /// Resolves the dominant cardinal facing direction from a 2D vector.
    /// </summary>
    public static FacingDirection FromVector(Vector2 direction)
    {
        if (MathF.Abs(direction.X) > MathF.Abs(direction.Y))
        {
            return direction.X > 0.0f ? FacingDirection.Right : FacingDirection.Left;
        }

        return direction.Y < 0.0f ? FacingDirection.Up : FacingDirection.Down;
    }

    /// <summary>
    /// Returns the unit vector pointing in the facing direction.
    /// </summary>
    public static Vector2 ToUnitVector(this FacingDirection facing) => facing switch
    {
        FacingDirection.Left => -Vector2.UnitX,
        FacingDirection.Right => Vector2.UnitX,
        FacingDirection.Up => -Vector2.UnitY,
        FacingDirection.Down => Vector2.UnitY,
        _ => throw new ArgumentOutOfRangeException(nameof(facing)),
    };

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
