using System.Collections.Generic;
using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.World;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Combat;

/// <summary>
/// Resolves derived circular shockwave pulses and their preview volume independently of melee weapon strikes.
/// </summary>
internal static class ShockwaveCombat
{
    public static Vector2 PulseCenter(Pawn source, ShockwaveEffect shockwave, FacingDirection facing) =>
        CombatQueries.ProjectWorldCenter(source, shockwave.Origin, shockwave.ForwardOffset, facing);

    public static LocalEffectVolume ComputeLocalPulse(
        IHurtbox hurtbox, FacingDirection facing, ShockwaveEffect shockwave, AttackMotion motion)
    {
        var direction = facing.ToUnitVector();
        var facingVec = new Vector2(direction.X, direction.Y);
        Vector2 baseOrigin = CombatQueries.ResolveLocalOrigin(hurtbox, shockwave.Origin, facing);
        float advance = motion.SampleDisplacement(shockwave.TriggerTimeSeconds);
        Vector2 center = baseOrigin + facingVec * (advance + shockwave.ForwardOffset);
        return new LocalEffectVolume(
            baseOrigin,
            baseOrigin + facingVec * advance,
            center,
            center,
            shockwave.Radius);
    }

    public static bool Pulse(
        Pawn attacker,
        FacingDirection facing,
        ShockwaveEffect shockwave,
        Vector2 center,
        ISet<IDamageable>? alreadyHit = null)
    {
        bool hitAny = false;
        var direction = facing.ToUnitVector();
        Vector2 fallbackDir = new(direction.X, direction.Y);
        foreach (var hit in CombatQueries.QueryAttackTargets(attacker, center, center, shockwave.Radius))
        {
            if (CombatQueries.FindDamageReceiver(hit) is { } target
                && (alreadyHit is null || alreadyHit.Add(target)))
            {
                Vector2 targetPos = target switch
                {
                    Pawn targetPawn => targetPawn.BodyCenter,
                    Node2D targetNode => targetNode.GlobalPosition,
                    _ => center + fallbackDir,
                };
                Vector2 toTarget = targetPos - center;
                Vector2 knockbackDir = toTarget.LengthSquared() > 0.0001f ? toTarget.Normalized() : fallbackDir;
                GameMaster.Instance.ApplyHit(new HitInfo(attacker, target, shockwave.Damage, knockbackDir * shockwave.Knockback));
                hitAny = true;
            }
        }

        return hitAny;
    }
}
