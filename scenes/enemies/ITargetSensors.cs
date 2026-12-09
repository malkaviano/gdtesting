using GdTesting.Scenes.Pawns;

namespace GdTesting.Scenes.Enemies;

/// <summary>
/// Godot-side detect and pursue queries used by <see cref="EnemyController"/>.
/// Real <see cref="Godot.Area2D"/> nodes sit behind this interface so a later cone, exit timer, or damage aggro can replace the sensor implementation.
/// </summary>
public interface ITargetSensors
{
    /// <summary>
    /// Points both sensor areas at the body layer hostile to <paramref name="pawn"/>.
    /// </summary>
    void ConfigureFor(Pawn pawn);

    /// <summary>
    /// Returns whether <paramref name="target"/> currently overlaps the pursue sensor.
    /// </summary>
    bool IsInPursueRange(Pawn target);

    /// <summary>
    /// Returns the nearest living hostile pawn overlapping the detect sensor.
    /// </summary>
    Pawn? FindNearestDetected(Pawn self);
}
