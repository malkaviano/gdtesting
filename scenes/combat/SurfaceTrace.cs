using System.Collections.Generic;
using Godot;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Combat;

/// <summary>
/// Raycast-based surface queries (forward trace + traceback) against actual Godot colliders.
/// </summary>
public static class SurfaceTrace
{
    private const int MaxRaySteps = 8;
    private const float DefaultProbeDistance = 256.0f;

    /// <summary>
    /// Measures the real collider surface-to-surface gap between <paramref name="attacker"/> and
    /// <paramref name="target"/> using a forward trace to the target followed by a traceback to the attacker.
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
    /// Finds the point on <paramref name="body"/>'s collider surface facing <paramref name="facing"/>
    /// by tracing inward from <paramref name="probeDistance"/> pixels ahead toward <paramref name="bodyCenter"/>.
    /// </summary>
    public static Vector2 FindFrontSurface(
        PhysicsDirectSpaceState2D space,
        CollisionObject2D body,
        Vector2 bodyCenter,
        FacingDirection facing,
        float probeDistance = DefaultProbeDistance)
    {
        System.Numerics.Vector2 dir = facing.ToUnitVector();
        Vector2 probeStart = bodyCenter + new Vector2(dir.X, dir.Y) * probeDistance;
        return TraceSpecificCollider(space, probeStart, bodyCenter, body) ?? bodyCenter;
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
            if (!hit.TryGetValue("collider", out Variant colliderVar))
            {
                return null;
            }

            if (colliderVar.AsGodotObject() == wanted)
            {
                return hit["position"].AsVector2();
            }

            if (!hit.TryGetValue("rid", out Variant ridVar))
            {
                return null;
            }

            exclude.Add(ridVar.AsRid());
        }

        return null;
    }
}
