using Godot;
using GdTesting.Scenes.Pawns;

namespace GdTesting.Scenes.Combat;

/// <summary>
/// Combat impact payload dispatched through <see cref="World.GameMaster"/> from <see cref="Attacker"/> to <see cref="Target"/>.
/// </summary>
public readonly record struct HitInfo(
    Pawn Attacker,
    IDamageable Target,
    int Damage,
    Vector2 Knockback,
    double HoldDurationSeconds = 0.0,
    Vector2? ImpactPosition = null,
    bool CausesBloodSplash = false,
    PackedScene? ImpactScene = null);
