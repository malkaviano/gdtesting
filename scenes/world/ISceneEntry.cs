using Godot;
using GdTesting.Simulation;
using GdTesting.Simulation.Persistence;

namespace GdTesting.Scenes.World;

/// <summary>
/// Resolved world position and optional facing direction where the player enters a scene.
/// </summary>
public readonly record struct EntryPose(
    Vector2 GlobalPosition,
    FacingDirection? Facing = null,
    bool OverrideSnapshotFacing = false);

/// <summary>
/// Contract for scene entry points (teleport pads, doors, stairs, entrances) decoupled from core player transition plumbing.
/// </summary>
public interface ISceneEntry
{
    /// <summary>
    /// Evaluates how well this entry matches an incoming <see cref="SceneTransitionContext"/>.
    /// </summary>
    EntryMatch Match(SceneTransitionContext context);

    /// <summary>
    /// Computes the world pose where an entering player should be placed.
    /// </summary>
    EntryPose ResolveEntryPose();
}
