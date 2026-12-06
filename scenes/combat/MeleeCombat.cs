using System.Collections.Generic;
using System.Linq;
using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.World;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Combat;

/// <summary>
/// Uses a single shared volume calculation for melee reach prediction, strike delivery, and preview geometry.
/// </summary>
internal static class MeleeCombat
{
    public static bool CanReach(
        Pawn attacker, Pawn target, FacingDirection facing, MeleeAttackEffect melee, AttackMotion motion, double delta)
    {
        Vector2 baseCenter = StrikeCenter(attacker, melee, facing);
        (float startAdvance, float endAdvance) = SampleSweepAdvances(melee, motion, singleShotTickDelta: delta);
        if (melee is not IContinuousMeleeEffect)
        {
            Vector2 center = baseCenter + CombatQueries.SampleBlockedTravel(attacker, facing, endAdvance);
            return CombatQueries.QueryAttackTargets(attacker, center, center, melee.Radius)
                .Any(hit => ReferenceEquals(CombatQueries.FindDamageReceiver(hit), target));
        }

        Vector2 startCenter = baseCenter + CombatQueries.SampleBlockedTravel(attacker, facing, startAdvance);
        Vector2 endCenter = baseCenter + CombatQueries.SampleBlockedTravel(attacker, facing, endAdvance);
        return CombatQueries.QueryAttackTargets(attacker, startCenter, endCenter, melee.Radius)
            .Any(hit => ReferenceEquals(CombatQueries.FindDamageReceiver(hit), target));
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
        if (melee is not IContinuousMeleeEffect || stepTravel.LengthSquared() <= CombatQueries.SweepEpsilon * CombatQueries.SweepEpsilon)
        {
            return (currentCenter, currentCenter);
        }

        Vector2 previousCenter = currentCenter - stepTravel;
        return (previousCenter + stepTravel * startFraction, previousCenter + stepTravel * endFraction);
    }

    public static Vector2 StrikeCenter(Pawn attacker, MeleeAttackEffect melee, FacingDirection facing) =>
        CombatQueries.ProjectWorldCenter(attacker, melee.Origin, melee.ForwardOffset, facing);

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

    public static LocalEffectVolume ComputeLocalSweep(
        IHurtbox hurtbox, FacingDirection facing, MeleeAttackEffect melee, AttackMotion motion)
    {
        var direction = facing.ToUnitVector();
        var facingVec = new Vector2(direction.X, direction.Y);
        Vector2 baseOrigin = CombatQueries.ResolveLocalOrigin(hurtbox, melee.Origin, facing);
        (float startShift, float endShift) = SampleSweepAdvances(melee, motion);
        return new LocalEffectVolume(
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
        foreach (var hit in CombatQueries.QueryAttackTargets(attacker, startCenter, endCenter, melee.Radius))
        {
            if (CombatQueries.FindDamageReceiver(hit) is { } target
                && (alreadyHit is null || alreadyHit.Add(target)))
            {
                Vector2? impactPosition = target is Pawn pawn
                    ? FindImpactPosition(pawn.BodyCenter, startCenter, endCenter, melee.Radius)
                    : null;
                GameMaster.Instance.ApplyHit(new HitInfo(
                    attacker,
                    target,
                    melee.Damage,
                    knockback,
                    holdDurationSeconds,
                    ImpactPosition: impactPosition,
                    CausesBloodSplash: true));
                hitAny = true;
            }
        }

        return hitAny;
    }

    private static Vector2 FindImpactPosition(Vector2 targetCenter, Vector2 start, Vector2 end, float radius)
    {
        Vector2 nearestCenter = start.DistanceSquaredTo(end) <= CombatQueries.SweepEpsilon * CombatQueries.SweepEpsilon
            ? end
            : Geometry2D.GetClosestPointToSegment(targetCenter, start, end);
        return nearestCenter + (targetCenter - nearestCenter).LimitLength(radius);
    }
}
