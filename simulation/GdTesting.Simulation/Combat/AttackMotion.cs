using System.Numerics;

namespace GdTesting.Simulation.Combat;

/// <summary>
/// Root-motion displacement curve executed during an attack move.
/// </summary>
public readonly record struct AttackMotion(double WindupSeconds, double DriveSeconds, float Distance)
{
    public static AttackMotion None => default;

    /// <summary>
    /// Returns the cumulative root-motion displacement along facing at <paramref name="elapsedSeconds"/>.
    /// </summary>
    public float SampleDisplacement(double elapsedSeconds)
    {
        if (DriveSeconds <= 0.0 || Distance == 0.0f)
        {
            return 0.0f;
        }

        double driven = Math.Clamp(elapsedSeconds - WindupSeconds, 0.0, DriveSeconds);
        return (float)(driven / DriveSeconds) * Distance;
    }

    /// <summary>
    /// Samples the velocity required during the current simulation step to integrate <see cref="Distance"/>.
    /// </summary>
    public Vector2 SampleVelocity(FacingDirection facing, double previousElapsed, double deltaSeconds)
    {
        if (DriveSeconds <= 0.0 || Distance == 0.0f || deltaSeconds <= 0.0)
        {
            return Vector2.Zero;
        }

        double previous = Math.Clamp(previousElapsed - WindupSeconds, 0.0, DriveSeconds);
        double current = Math.Clamp(previousElapsed + deltaSeconds - WindupSeconds, 0.0, DriveSeconds);
        float speed = (float)((current - previous) * Distance / DriveSeconds / deltaSeconds);
        return facing.ToUnitVector() * speed;
    }
}
