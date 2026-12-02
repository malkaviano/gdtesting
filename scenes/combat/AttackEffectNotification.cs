using Godot;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Combat;

/// <summary>
/// Scene-level payload describing an active effect emission across the current physics step.
/// </summary>
internal readonly record struct AttackEffectNotification(
    int AttackId,
    AttackEffect Effect,
    FacingDirection Facing,
    System.Numerics.Vector2? AimDirection,
    Vector2 StepTravel,
    float StartFraction,
    float EndFraction);
