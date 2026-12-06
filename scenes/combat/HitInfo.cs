using Godot;

namespace GdTesting.Scenes.Combat;

/// <summary>
/// Combat impact payload delivered to an <see cref="IDamageable"/> receiver.
/// </summary>
public readonly record struct HitInfo(
    int Damage,
    Vector2 Knockback,
    Node? Source = null,
    double HoldDurationSeconds = 0.0,
    Vector2? ImpactPosition = null,
    bool CausesBloodSplash = false);
