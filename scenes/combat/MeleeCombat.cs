using System.Collections.Generic;
using System.Linq;
using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Combat;

/// <summary>
/// Uses the same disk or swept-capsule volume for reach prediction and delivering melee hits across travel paths.
/// </summary>
internal static class MeleeCombat
{
    private const float SweepEpsilon = 0.001f;

    public static bool CanReach(
        Pawn attacker, Pawn target, FacingDirection facing, MeleeStrikeEffect melee, AttackMotion motion, double delta)
    {
        Vector2 baseCenter = StrikeCenter(attacker, melee, facing);
        if (!melee.IsContinuous)
        {
            double impactTick = Math.Max(1, Math.Ceiling(melee.TriggerTimeSeconds / delta));
            float advance = motion.SampleDisplacement(impactTick * delta);
            Vector2 center = baseCenter + SampleBlockedTravel(attacker, facing, advance);
            return QueryMeleeHits(attacker, center, center, melee.Radius)
                .Any(hit => hit[PhysicsHitKeys.Collider].AsGodotObject() == target);
        }

        Vector2 startCenter = baseCenter + SampleBlockedTravel(attacker, facing, motion.SampleDisplacement(melee.TriggerTimeSeconds));
        Vector2 endCenter = baseCenter + SampleBlockedTravel(attacker, facing, motion.SampleDisplacement(melee.ActiveEndSeconds));
        return QueryMeleeHits(attacker, startCenter, endCenter, melee.Radius)
            .Any(hit => hit[PhysicsHitKeys.Collider].AsGodotObject() == target);
    }

    public static (Vector2 StartCenter, Vector2 EndCenter) ResolveSweepSegment(
        Pawn attacker,
        MeleeStrikeEffect melee,
        FacingDirection facing,
        Vector2 stepTravel,
        float startFraction,
        float endFraction)
    {
        Vector2 currentCenter = StrikeCenter(attacker, melee, facing);
        if (!melee.IsContinuous || stepTravel.LengthSquared() <= SweepEpsilon * SweepEpsilon)
        {
            return (currentCenter, currentCenter);
        }

        Vector2 previousCenter = currentCenter - stepTravel;
        return (previousCenter + stepTravel * startFraction, previousCenter + stepTravel * endFraction);
    }

    public static Vector2 StrikeCenter(Pawn attacker, MeleeStrikeEffect melee, FacingDirection facing)
    {
        var direction = facing.ToUnitVector();
        Vector2 origin = melee.Origin == MeleeOrigin.FrontSurface
            ? SurfaceTrace.FindFrontSurface(attacker.GetWorld2D().DirectSpaceState, attacker, attacker.BodyCenter, facing)
            : attacker.BodyCenter;
        return origin + new Vector2(direction.X, direction.Y) * melee.ForwardOffset;
    }

    public static bool Strike(
        Pawn attacker,
        FacingDirection facing,
        MeleeStrikeEffect melee,
        Vector2 startCenter,
        Vector2 endCenter,
        ISet<IDamageable>? alreadyHit = null)
    {
        bool hitAny = false;
        var direction = facing.ToUnitVector();
        Vector2 knockback = new Vector2(direction.X, direction.Y) * melee.Knockback;
        foreach (var hit in QueryMeleeHits(attacker, startCenter, endCenter, melee.Radius))
        {
            if (hit[PhysicsHitKeys.Collider].AsGodotObject() is IDamageable target
                && (alreadyHit is null || alreadyHit.Add(target)))
            {
                target.ReceiveHit(new HitInfo(melee.Damage, knockback, attacker, melee.HoldDurationSeconds));
                hitAny = true;
            }
        }

        return hitAny;
    }

    private static Vector2 SampleBlockedTravel(Pawn attacker, FacingDirection facing, float advance)
    {
        if (advance == 0.0f || attacker.IsHeld)
        {
            return Vector2.Zero;
        }

        var direction = facing.ToUnitVector();
        var displacement = new Vector2(direction.X, direction.Y) * advance;
        return attacker.MoveAndCollide(displacement, testOnly: true)?.GetTravel() ?? displacement;
    }

    private static Godot.Collections.Array<Godot.Collections.Dictionary> QueryMeleeHits(
        Pawn attacker, Vector2 startCenter, Vector2 endCenter, float radius)
    {
        Vector2 delta = endCenter - startCenter;
        float distance = delta.Length();

        Shape2D shape;
        Transform2D transform;
        if (distance <= SweepEpsilon)
        {
            shape = new CircleShape2D { Radius = radius };
            transform = new Transform2D(0.0f, endCenter);
        }
        else
        {
            shape = new CapsuleShape2D
            {
                Radius = radius,
                Height = distance + radius * 2.0f,
            };
            transform = new Transform2D(delta.Angle() - Mathf.Pi * 0.5f, (startCenter + endCenter) * 0.5f);
        }

        using (shape)
        using (var query = new PhysicsShapeQueryParameters2D
        {
            Shape = shape,
            Transform = transform,
            CollisionMask = PhysicsLayers.HostileMaskFor(attacker.Faction),
            Exclude = [attacker.GetRid()],
        })
        {
            return attacker.GetWorld2D().DirectSpaceState.IntersectShape(query);
        }
    }
}
