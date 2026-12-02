using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Combat;

/// <summary>
/// Uses the same strike volume for reach prediction and for delivering melee hits after movement.
/// </summary>
internal sealed class MeleeCombat(Pawn attacker)
{
    public event Action<Vector2, float>? StrikeResolved;

    public bool CanReachWithPrimaryAttack(Pawn target, FacingDirection facing, double delta)
    {
        var move = attacker.Simulation.PreviewPrimaryAttack();
        if (move?.Effect is not MeleeStrikeEffect melee)
        {
            return true;
        }

        Vector2 center = MeleeStrikeCenter(melee, facing);
        double impactTick = Math.Max(1, Math.Ceiling(melee.TriggerTimeSeconds / delta));
        float advance = move.Motion.SampleDisplacement(impactTick * delta);
        if (advance != 0.0f && !attacker.IsHeld)
        {
            var direction = facing.ToUnitVector();
            var motion = new Vector2(direction.X, direction.Y) * advance;
            center += attacker.MoveAndCollide(motion, testOnly: true)?.GetTravel() ?? motion;
        }

        return QueryMeleeHits(center, melee.Radius).Any(hit => hit["collider"].AsGodotObject() == target);
    }

    private Vector2 MeleeStrikeCenter(MeleeStrikeEffect melee, FacingDirection facing)
    {
        var direction = facing.ToUnitVector();
        Vector2 origin = melee.Origin == MeleeOrigin.FrontSurface
            ? SurfaceTrace.FindFrontSurface(attacker.GetWorld2D().DirectSpaceState, attacker, attacker.BodyCenter, facing)
            : attacker.BodyCenter;
        return origin + new Vector2(direction.X, direction.Y) * melee.ForwardOffset;
    }

    private Godot.Collections.Array<Godot.Collections.Dictionary> QueryMeleeHits(Vector2 center, float radius)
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

    public bool Strike(MeleeStrikeEffect melee)
    {
        Vector2 center = MeleeStrikeCenter(melee, attacker.Facing);
        StrikeResolved?.Invoke(center, melee.Radius);

        bool hitAny = false;
        var direction = attacker.Facing.ToUnitVector();
        Vector2 knockback = new Vector2(direction.X, direction.Y) * melee.Knockback;
        foreach (var hit in QueryMeleeHits(center, melee.Radius))
        {
            if (hit["collider"].AsGodotObject() is IDamageable target)
            {
                target.ReceiveHit(new HitInfo(melee.Damage, knockback, attacker, melee.HoldDurationSeconds));
                hitAny = true;
            }
        }

        return hitAny;
    }
}
