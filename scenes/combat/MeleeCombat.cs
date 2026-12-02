using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Combat;

/// <summary>
/// Uses the same strike volume for reach prediction and for delivering melee hits after movement.
/// </summary>
internal static class MeleeCombat
{
    public static bool CanReach(
        Pawn attacker, Pawn target, FacingDirection facing, MeleeStrikeEffect melee, AttackMotion motion, double delta)
    {
        Vector2 center = StrikeCenter(attacker, melee, facing);
        double impactTick = Math.Max(1, Math.Ceiling(melee.TriggerTimeSeconds / delta));
        float advance = motion.SampleDisplacement(impactTick * delta);
        if (advance != 0.0f && !attacker.IsHeld)
        {
            var direction = facing.ToUnitVector();
            var displacement = new Vector2(direction.X, direction.Y) * advance;
            center += attacker.MoveAndCollide(displacement, testOnly: true)?.GetTravel() ?? displacement;
        }

        return QueryMeleeHits(attacker, center, melee.Radius).Any(hit => hit[PhysicsHitKeys.Collider].AsGodotObject() == target);
    }

    public static Vector2 StrikeCenter(Pawn attacker, MeleeStrikeEffect melee, FacingDirection facing)
    {
        var direction = facing.ToUnitVector();
        Vector2 origin = melee.Origin == MeleeOrigin.FrontSurface
            ? SurfaceTrace.FindFrontSurface(attacker.GetWorld2D().DirectSpaceState, attacker, attacker.BodyCenter, facing)
            : attacker.BodyCenter;
        return origin + new Vector2(direction.X, direction.Y) * melee.ForwardOffset;
    }

    private static Godot.Collections.Array<Godot.Collections.Dictionary> QueryMeleeHits(Pawn attacker, Vector2 center, float radius)
    {
        using var disk = new CircleShape2D { Radius = radius };
        using var query = new PhysicsShapeQueryParameters2D
        {
            Shape = disk,
            Transform = new Transform2D(0.0f, center),
            CollisionMask = PhysicsLayers.HostileMaskFor(attacker.Faction),
            Exclude = [attacker.GetRid()],
        };

        return attacker.GetWorld2D().DirectSpaceState.IntersectShape(query);
    }

    public static bool Strike(Pawn attacker, FacingDirection facing, MeleeStrikeEffect melee)
    {
        Vector2 center = StrikeCenter(attacker, melee, facing);
        bool hitAny = false;
        var direction = facing.ToUnitVector();
        Vector2 knockback = new Vector2(direction.X, direction.Y) * melee.Knockback;
        foreach (var hit in QueryMeleeHits(attacker, center, melee.Radius))
        {
            if (hit[PhysicsHitKeys.Collider].AsGodotObject() is IDamageable target)
            {
                target.ReceiveHit(new HitInfo(melee.Damage, knockback, attacker, melee.HoldDurationSeconds));
                hitAny = true;
            }
        }

        return hitAny;
    }
}
