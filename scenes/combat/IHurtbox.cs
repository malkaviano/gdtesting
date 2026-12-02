using Godot;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Combat;

/// <summary>
/// Abstraction over an actor's hurtbox colliders, hiding single-collider vs directional-collider setups.
/// </summary>
public interface IHurtbox
{
    FacingDirection ActiveFacing { get; }
    CollisionObject2D? PhysicsBody { get; }
    Vector2 LocalCenter => GetLocalCenter(ActiveFacing);
    Vector2 WorldCenter => ToGlobal(LocalCenter);

    bool HasGeometry(FacingDirection facing);
    void SetFacing(FacingDirection facing);
    Vector2 GetLocalCenter(FacingDirection facing);
    Rect2 GetLocalBounds(FacingDirection facing);
    Vector2 ToGlobal(Vector2 localPoint);
    bool TryMeasureLocalSupportExtent(FacingDirection facing, Vector2 localOrigin, Vector2 unitDir, out float extent);
    bool TryMeasureWorldSupportExtent(Vector2 worldOrigin, Vector2 unitDir, out float extent);
}
