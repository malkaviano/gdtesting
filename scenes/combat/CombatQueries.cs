using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Combat;

internal readonly record struct LocalEffectVolume(
    Vector2 BaseOrigin,
    Vector2 MotionEndOrigin,
    Vector2 StartCenter,
    Vector2 EndCenter,
    float Radius);

/// <summary>
/// Shared 2D origin projection, blocked-motion sampling, and hostile physics shape queries for area combat effects.
/// </summary>
internal static class CombatQueries
{
    internal const float SweepEpsilon = 0.001f;

    public static Vector2 ResolveLocalOrigin(IHurtbox hurtbox, EffectOrigin origin, FacingDirection facing) =>
        origin == EffectOrigin.FrontSurface
            ? SurfaceTrace.FindLocalFrontSurface(hurtbox, facing)
            : hurtbox.GetLocalCenter(facing);

    public static Vector2 ProjectWorldCenter(Pawn actor, EffectOrigin origin, float forwardOffset, FacingDirection facing)
    {
        var direction = facing.ToUnitVector();
        Vector2 localCenter = ResolveLocalOrigin(actor.Hurtbox, origin, facing)
            + new Vector2(direction.X, direction.Y) * forwardOffset;
        return actor.Hurtbox.ToGlobal(localCenter);
    }

    public static Vector2 SampleBlockedTravel(Pawn actor, FacingDirection facing, float advance)
    {
        if (advance == 0.0f || actor.IsHeld)
        {
            return Vector2.Zero;
        }

        var direction = facing.ToUnitVector();
        var displacement = new Vector2(direction.X, direction.Y) * advance;
        return actor.MoveAndCollide(displacement, testOnly: true)?.GetTravel() ?? displacement;
    }

    public static Godot.Collections.Array<Godot.Collections.Dictionary> QueryHostiles(
        Pawn actor, Vector2 startCenter, Vector2 endCenter, float radius)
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
            CollisionMask = PhysicsLayers.HostileMaskFor(actor.Faction),
            Exclude = [actor.GetRid()],
        })
        {
            return actor.GetWorld2D().DirectSpaceState.IntersectShape(query);
        }
    }
}
