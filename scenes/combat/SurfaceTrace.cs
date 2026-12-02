using System.Collections.Generic;
using Godot;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Combat;

/// <summary>
/// Collider-surface queries supporting outermost support projections and physics raycast fallback.
/// </summary>
public static class SurfaceTrace
{
    private const int MaxRaySteps = 8;
    private const float DefaultProbeDistance = 256.0f;

    /// <summary>
    /// Measures the real collider surface-to-surface gap between <paramref name="attacker"/> and
    /// <paramref name="target"/> using outermost collider support projections (or raycast traceback fallback).
    /// </summary>
    public static float MeasureSurfaceGap(
        PhysicsDirectSpaceState2D space,
        CollisionObject2D attacker,
        Vector2 attackerCenter,
        CollisionObject2D target,
        Vector2 targetCenter)
    {
        if (attackerCenter.IsEqualApprox(targetCenter))
        {
            return 0.0f;
        }

        Vector2 worldDir = (targetCenter - attackerCenter).Normalized();
        if (TryMeasureSupportExtent(attacker, attackerCenter, worldDir, useGlobalTransform: true, out float attackerExtent)
            && TryMeasureSupportExtent(target, targetCenter, -worldDir, useGlobalTransform: true, out float targetExtent))
        {
            return Mathf.Max(0.0f, attackerCenter.DistanceTo(targetCenter) - attackerExtent - targetExtent);
        }

        Vector2 targetSurface = TraceSpecificCollider(
            space,
            attackerCenter,
            targetCenter,
            target,
            attacker.GetRid()) ?? targetCenter;

        if (targetSurface.IsEqualApprox(attackerCenter))
        {
            return 0.0f;
        }

        Vector2 attackerSurface = TraceSpecificCollider(
            space,
            targetSurface,
            attackerCenter,
            attacker,
            target.GetRid()) ?? attackerCenter;

        if (attackerSurface.IsEqualApprox(targetSurface))
        {
            return 0.0f;
        }

        return targetSurface.DistanceTo(attackerSurface);
    }

    /// <summary>
    /// Finds the point on <paramref name="body"/>'s collider surface facing <paramref name="facing"/>,
    /// tracking protruding polygon features identically to Editor gizmos with physics raycast fallback.
    /// </summary>
    public static Vector2 FindFrontSurface(
        PhysicsDirectSpaceState2D space,
        CollisionObject2D body,
        Vector2 bodyCenter,
        FacingDirection facing,
        float probeDistance = DefaultProbeDistance)
    {
        Vector2 localCenter = body.ToLocal(bodyCenter);
        System.Numerics.Vector2 dir = facing.ToUnitVector();
        var localDir = new Vector2(dir.X, dir.Y);

        if (TryMeasureLocalSupportExtent(body, localCenter, localDir, out float extent))
        {
            return body.ToGlobal(localCenter + localDir * extent);
        }

        Vector2 probeStart = bodyCenter + localDir * probeDistance;
        return TraceSpecificCollider(space, probeStart, bodyCenter, body) ?? bodyCenter;
    }

    /// <summary>
    /// Computes the local-space point on <paramref name="body"/>'s collider surface facing <paramref name="facing"/>
    /// analytically so gizmos match runtime melee origins without requiring physics queries.
    /// </summary>
    public static Vector2 EstimateLocalFrontSurface(Node2D body, Vector2 localCenter, FacingDirection facing)
    {
        System.Numerics.Vector2 facingUnit = facing.ToUnitVector();
        var dir = new Vector2(facingUnit.X, facingUnit.Y);
        return TryMeasureLocalSupportExtent(body, localCenter, dir, out float extent)
            ? localCenter + dir * extent
            : localCenter;
    }

    private static bool TryMeasureLocalSupportExtent(Node2D body, Vector2 localCenter, Vector2 unitDir, out float extent) =>
        TryMeasureSupportExtent(body, localCenter, unitDir, useGlobalTransform: false, out extent);

    private static bool TryMeasureSupportExtent(
        Node2D body,
        Vector2 referenceOrigin,
        Vector2 unitDir,
        bool useGlobalTransform,
        out float extent)
    {
        if (body.GetNodeOrNull<CollisionShape2D>(nameof(CollisionShape2D)) is { Shape: { } shape } shapeNode && !shapeNode.Disabled)
        {
            Transform2D xform = useGlobalTransform ? shapeNode.GlobalTransform : shapeNode.Transform;
            float centerProjection = (xform.Origin - referenceOrigin).Dot(unitDir);
            float? support = ComputeShapeSupport(xform, shape, unitDir);
            if (support is { } halfExtent)
            {
                extent = Mathf.Max(0.0f, centerProjection + halfExtent);
                return true;
            }
        }

        if (body.GetNodeOrNull<CollisionPolygon2D>(nameof(CollisionPolygon2D)) is { Polygon.Length: >= 3 } polygon && !polygon.Disabled)
        {
            Transform2D xform = useGlobalTransform ? polygon.GlobalTransform : polygon.Transform;
            float best = float.NegativeInfinity;
            foreach (Vector2 vertex in polygon.Polygon)
            {
                best = Mathf.Max(best, ((xform * vertex) - referenceOrigin).Dot(unitDir));
            }

            extent = Mathf.Max(0.0f, best);
            return true;
        }

        extent = 0.0f;
        return false;
    }

    private static float? ComputeShapeSupport(Transform2D xform, Shape2D shape, Vector2 unitDir)
    {
        switch (shape)
        {
            case CircleShape2D circle:
            {
                Vector2 ex = xform.BasisXform(Vector2.Right * circle.Radius);
                Vector2 ey = xform.BasisXform(Vector2.Down * circle.Radius);
                float dx = ex.Dot(unitDir);
                float dy = ey.Dot(unitDir);
                return Mathf.Sqrt(dx * dx + dy * dy);
            }
            case RectangleShape2D rect:
            {
                Vector2 ex = xform.BasisXform(Vector2.Right * (rect.Size.X * 0.5f));
                Vector2 ey = xform.BasisXform(Vector2.Down * (rect.Size.Y * 0.5f));
                return Mathf.Abs(ex.Dot(unitDir)) + Mathf.Abs(ey.Dot(unitDir));
            }
            case CapsuleShape2D capsule:
            {
                float halfStraight = Mathf.Max(0.0f, capsule.Height * 0.5f - capsule.Radius);
                Vector2 axis = xform.BasisXform(Vector2.Down * halfStraight);
                Vector2 rx = xform.BasisXform(Vector2.Right * capsule.Radius);
                Vector2 ry = xform.BasisXform(Vector2.Down * capsule.Radius);
                float rdx = rx.Dot(unitDir);
                float rdy = ry.Dot(unitDir);
                return Mathf.Abs(axis.Dot(unitDir)) + Mathf.Sqrt(rdx * rdx + rdy * rdy);
            }
            default:
                return null;
        }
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
