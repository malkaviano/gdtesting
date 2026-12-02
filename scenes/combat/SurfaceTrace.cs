using Godot;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Combat;

/// <summary>
/// Analytical hurtbox-surface queries using outermost collider support projections.
/// </summary>
public static class SurfaceTrace
{
    /// <summary>
    /// Measures the surface-to-surface gap between <paramref name="attacker"/> and
    /// <paramref name="target"/> through their <see cref="IHurtbox"/> abstractions.
    /// </summary>
    public static float MeasureSurfaceGap(IHurtbox attacker, IHurtbox target)
    {
        Vector2 attackerCenter = attacker.WorldCenter;
        Vector2 targetCenter = target.WorldCenter;
        if (attackerCenter.IsEqualApprox(targetCenter))
        {
            return 0.0f;
        }

        Vector2 worldDir = (targetCenter - attackerCenter).Normalized();
        if (attacker.TryMeasureWorldSupportExtent(attackerCenter, worldDir, out float attackerExtent)
            && target.TryMeasureWorldSupportExtent(targetCenter, -worldDir, out float targetExtent))
        {
            return Mathf.Max(0.0f, attackerCenter.DistanceTo(targetCenter) - attackerExtent - targetExtent);
        }

        return attackerCenter.DistanceTo(targetCenter);
    }

    /// <summary>
    /// Finds the world-space point on <paramref name="hurtbox"/>'s collider surface facing <paramref name="facing"/>.
    /// </summary>
    public static Vector2 FindFrontSurface(IHurtbox hurtbox, FacingDirection facing) =>
        hurtbox.ToGlobal(FindLocalFrontSurface(hurtbox, facing));

    /// <summary>
    /// Computes the local-space point on <paramref name="hurtbox"/>'s collider surface facing <paramref name="facing"/>
    /// analytically so gizmos match runtime melee origins without requiring physics queries.
    /// </summary>
    public static Vector2 FindLocalFrontSurface(IHurtbox hurtbox, FacingDirection facing)
    {
        Vector2 localCenter = hurtbox.GetLocalCenter(facing);
        System.Numerics.Vector2 facingUnit = facing.ToUnitVector();
        var dir = new Vector2(facingUnit.X, facingUnit.Y);
        return hurtbox.TryMeasureLocalSupportExtent(facing, localCenter, dir, out float extent)
            ? localCenter + dir * extent
            : localCenter;
    }
}
