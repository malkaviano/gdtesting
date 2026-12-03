using Godot;
using GdTesting.Scenes.Pawns;

namespace GdTesting.Scenes.Combat;

/// <summary>
/// Ranged line-of-sight queries checking whether walls or third-party obstacles block the shot line.
/// </summary>
internal static class RangedCombat
{
    public static bool HasClearLineOfSight(Pawn shooter, Pawn target)
    {
        if (shooter.BodyCenter.IsEqualApprox(target.BodyCenter))
        {
            return true;
        }

        using var query = PhysicsRayQueryParameters2D.Create(
            shooter.BodyCenter,
            target.BodyCenter,
            collisionMask: PhysicsLayers.Static | target.CollisionLayer,
            exclude: [shooter.GetRid()]);
        var hit = shooter.GetWorld2D().DirectSpaceState.IntersectRay(query);
        return hit.Count == 0 || hit[PhysicsHitKeys.Collider].AsGodotObject() == target;
    }
}
