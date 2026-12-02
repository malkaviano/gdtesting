using System.Collections.Generic;
using System.Linq;
using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Combat;

internal readonly record struct LocalMeleeSweep(
    Vector2 BaseOrigin,
    Vector2 MotionEndOrigin,
    Vector2 StartCenter,
    Vector2 EndCenter,
    float Radius);

/// <summary>
/// Uses a single shared volume calculation for reach prediction, hit delivery, and debug gizmo drawing.
/// </summary>
internal static class MeleeCombat
{
    private const float SweepEpsilon = 0.001f;

    public static bool CanReach(
        Pawn attacker, Pawn target, FacingDirection facing, MeleeAttackEffect melee, AttackMotion motion, double delta)
    {
        Vector2 baseCenter = StrikeCenter(attacker, melee, facing);
        (float startAdvance, float endAdvance) = SampleSweepAdvances(melee, motion, singleShotTickDelta: delta);
        if (melee is not IContinuousMeleeEffect)
        {
            Vector2 center = baseCenter + SampleBlockedTravel(attacker, facing, endAdvance);
            return QueryMeleeHits(attacker, center, center, melee.Radius)
                .Any(hit => hit[PhysicsHitKeys.Collider].AsGodotObject() == target);
        }

        Vector2 startCenter = baseCenter + SampleBlockedTravel(attacker, facing, startAdvance);
        Vector2 endCenter = baseCenter + SampleBlockedTravel(attacker, facing, endAdvance);
        return QueryMeleeHits(attacker, startCenter, endCenter, melee.Radius)
            .Any(hit => hit[PhysicsHitKeys.Collider].AsGodotObject() == target);
    }

    public static (Vector2 StartCenter, Vector2 EndCenter) ResolveSweepSegment(
        Pawn attacker,
        MeleeAttackEffect melee,
        FacingDirection facing,
        Vector2 stepTravel,
        float startFraction,
        float endFraction)
    {
        Vector2 currentCenter = StrikeCenter(attacker, melee, facing);
        if (melee is not IContinuousMeleeEffect || stepTravel.LengthSquared() <= SweepEpsilon * SweepEpsilon)
        {
            return (currentCenter, currentCenter);
        }

        Vector2 previousCenter = currentCenter - stepTravel;
        return (previousCenter + stepTravel * startFraction, previousCenter + stepTravel * endFraction);
    }

    public static Vector2 LocalOrigin(IHurtbox hurtbox, MeleeOrigin origin, FacingDirection facing) =>
        origin == MeleeOrigin.FrontSurface
            ? SurfaceTrace.FindLocalFrontSurface(hurtbox, facing)
            : hurtbox.GetLocalCenter(facing);

    public static Vector2 StrikeCenter(Pawn attacker, MeleeAttackEffect melee, FacingDirection facing)
    {
        var direction = facing.ToUnitVector();
        Vector2 localCenter = LocalOrigin(attacker.Hurtbox, melee.Origin, facing)
            + new Vector2(direction.X, direction.Y) * melee.ForwardOffset;
        return attacker.Hurtbox.ToGlobal(localCenter);
    }

    public static (float StartAdvance, float EndAdvance) SampleSweepAdvances(
        MeleeAttackEffect melee, AttackMotion motion, double? singleShotTickDelta = null)
    {
        if (melee is IContinuousMeleeEffect continuous)
        {
            return (
                motion.SampleDisplacement(continuous.TriggerTimeSeconds),
                motion.SampleDisplacement(continuous.ActiveEndSeconds));
        }

        double sampleTime = singleShotTickDelta is { } dt
            ? Math.Max(1, Math.Ceiling(melee.TriggerTimeSeconds / dt)) * dt
            : melee.TriggerTimeSeconds;
        float advance = motion.SampleDisplacement(sampleTime);
        return (advance, advance);
    }

    public static LocalMeleeSweep ComputeLocalSweep(
        IHurtbox hurtbox, FacingDirection facing, MeleeAttackEffect melee, AttackMotion motion)
    {
        var direction = facing.ToUnitVector();
        var facingVec = new Vector2(direction.X, direction.Y);
        Vector2 baseOrigin = LocalOrigin(hurtbox, melee.Origin, facing);
        (float startShift, float endShift) = SampleSweepAdvances(melee, motion);
        return new LocalMeleeSweep(
            baseOrigin,
            baseOrigin + facingVec * endShift,
            baseOrigin + facingVec * (startShift + melee.ForwardOffset),
            baseOrigin + facingVec * (endShift + melee.ForwardOffset),
            melee.Radius);
    }

    public static bool Strike(
        Pawn attacker,
        FacingDirection facing,
        MeleeAttackEffect melee,
        Vector2 startCenter,
        Vector2 endCenter,
        ISet<IDamageable>? alreadyHit = null)
    {
        bool hitAny = false;
        var direction = facing.ToUnitVector();
        Vector2 knockback = new Vector2(direction.X, direction.Y) * melee.Knockback;
        double holdDurationSeconds = melee is IGrabMeleeEffect grab ? grab.HoldDurationSeconds : 0.0;
        foreach (var hit in QueryMeleeHits(attacker, startCenter, endCenter, melee.Radius))
        {
            if (hit[PhysicsHitKeys.Collider].AsGodotObject() is IDamageable target
                && (alreadyHit is null || alreadyHit.Add(target)))
            {
                target.ReceiveHit(new HitInfo(melee.Damage, knockback, attacker, holdDurationSeconds));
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
