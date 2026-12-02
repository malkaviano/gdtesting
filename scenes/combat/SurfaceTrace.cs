using System.Collections.Generic;
using Godot;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Combat;

/// <summary>
/// Hurtbox-surface queries supporting outermost support projections and physics raycast fallback.
/// </summary>
public static class SurfaceTrace
{
    private const int MaxRaySteps = 8;
    private const float DefaultProbeDistance = 256.0f;

    /// <summary>
    /// Measures the surface-to-surface gap between <paramref name="attacker"/> and
    /// <paramref name="target"/> through their <see cref="IHurtbox"/> abstractions.
    /// </summary>
    public static float MeasureSurfaceGap(
        PhysicsDirectSpaceState2D space,
        IHurtbox attacker,
        IHurtbox target)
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

        CollisionObject2D? attackerBody = attacker.PhysicsBody;
        CollisionObject2D? targetBody = target.PhysicsBody;
        if (attackerBody is null || targetBody is null)
        {
            return attackerCenter.DistanceTo(targetCenter);
        }

        Vector2 targetSurface = TraceSpecificCollider(
            space,
            attackerCenter,
            targetCenter,
            targetBody,
            attackerBody.GetRid()) ?? targetCenter;

        if (targetSurface.IsEqualApprox(attackerCenter))
        {
            return 0.0f;
        }

        Vector2 attackerSurface = TraceSpecificCollider(
            space,
            targetSurface,
            attackerCenter,
            attackerBody,
            targetBody.GetRid()) ?? attackerCenter;

        if (attackerSurface.IsEqualApprox(targetSurface))
        {
            return 0.0f;
        }

        return targetSurface.DistanceTo(attackerSurface);
    }

    /// <summary>
    /// Finds the world-space point on <paramref name="hurtbox"/>'s collider surface facing <paramref name="facing"/>,
    /// tracking directional colliders and protruding polygon features with physics raycast fallback.
    /// </summary>
    public static Vector2 FindFrontSurface(
        PhysicsDirectSpaceState2D space,
        IHurtbox hurtbox,
        FacingDirection facing,
        float probeDistance = DefaultProbeDistance)
    {
        Vector2 localCenter = hurtbox.GetLocalCenter(facing);
        System.Numerics.Vector2 dir = facing.ToUnitVector();
        var localDir = new Vector2(dir.X, dir.Y);

        if (hurtbox.TryMeasureLocalSupportExtent(facing, localCenter, localDir, out float extent))
        {
            return hurtbox.ToGlobal(localCenter + localDir * extent);
        }

        Vector2 worldCenter = hurtbox.ToGlobal(localCenter);
        if (hurtbox.PhysicsBody is not { } body)
        {
            return worldCenter;
        }

        Vector2 probeStart = worldCenter + localDir * probeDistance;
        return TraceSpecificCollider(space, probeStart, worldCenter, body) ?? worldCenter;
    }

    /// <summary>
    /// Computes the local-space point on <paramref name="hurtbox"/>'s collider surface facing <paramref name="facing"/>
    /// analytically so gizmos match runtime melee origins without requiring physics queries.
    /// </summary>
    public static Vector2 EstimateLocalFrontSurface(IHurtbox hurtbox, FacingDirection facing)
    {
        Vector2 localCenter = hurtbox.GetLocalCenter(facing);
        System.Numerics.Vector2 facingUnit = facing.ToUnitVector();
        var dir = new Vector2(facingUnit.X, facingUnit.Y);
        return hurtbox.TryMeasureLocalSupportExtent(facing, localCenter, dir, out float extent)
            ? localCenter + dir * extent
            : localCenter;
    }

    private static Vector2? TraceSpecificCollider(
        PhysicsDirectSpaceState2D space,
        Vector2 from,
        Vector2 to,
        CollisionObject2D wanted,
        params Rid[] initialExcludes)
    {
        if (wanted.CollisionLayer == 0 || from.IsEqualApprox(to))
        {
            return null;
        }

        var exclude = new List<Rid>(initialExcludes);
        for (int i = 0; i < MaxRaySteps; i++)
        {
            using var query = PhysicsRayQueryParameters2D.Create(from, to, wanted.CollisionLayer, [.. exclude]);
            query.HitFromInside = true;

            var hit = space.IntersectRay(query);
            if (!hit.TryGetValue(PhysicsHitKeys.Collider, out Variant colliderVar))
            {
                return null;
            }

            if (colliderVar.AsGodotObject() == wanted)
            {
                return hit[PhysicsHitKeys.Position].AsVector2();
            }

            if (!hit.TryGetValue(PhysicsHitKeys.Rid, out Variant ridVar))
            {
                return null;
            }

            exclude.Add(ridVar.AsRid());
        }

        return null;
    }
}
