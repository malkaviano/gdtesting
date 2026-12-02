using System.Linq;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;
using GdTesting.Simulation.AI;
using GdTesting.Simulation.Pawns;

namespace GdTesting.Scenes.Enemies;

/// <summary>
/// AI controller that locates the nearest hostile <see cref="Pawn"/> and drives <see cref="ChaseAndStrikeBrain"/>
/// using the currently equipped weapon's <see cref="Simulation.Weapons.Weapon.EngagementRange"/>.
/// </summary>
public partial class ChaseAndStrikeController : PawnController
{
    public Pawn? TargetOverride { get; set; }

    private readonly ChaseAndStrikeBrain _brain = new();

    public override PawnIntent ReadIntent(Pawn pawn, double delta)
    {
        Pawn? target = ResolveTarget(pawn);
        if (target is null)
        {
            return default;
        }

        Vector2 offset = target.BodyCenter - pawn.BodyCenter;
        float surfaceGap = SurfaceTrace.MeasureSurfaceGap(
            pawn.GetWorld2D().DirectSpaceState,
            pawn,
            pawn.BodyCenter,
            target,
            target.BodyCenter);
        var toTarget = new System.Numerics.Vector2(offset.X, offset.Y);
        PawnIntent intent = _brain.Decide(toTarget, surfaceGap, pawn.EquippedWeapon.EngagementRange);
        FacingDirection facing = intent.DesiredFacing ?? pawn.Facing;
        if (intent.Attack is null || pawn.IsAttacking || pawn.CanReachWithPrimaryAttack(target, facing, delta))
        {
            return intent;
        }

        // Close the lateral gap first so contact with the target cannot block alignment.
        var forward = facing.ToUnitVector();
        var lateral = toTarget - forward * System.Numerics.Vector2.Dot(toTarget, forward);
        var movement = lateral.Length() > pawn.MoveSpeed * delta ? System.Numerics.Vector2.Normalize(lateral) : forward;
        return new PawnIntent(movement, DesiredFacing: facing);
    }

    private Pawn? ResolveTarget(Pawn self)
    {
        if (TargetOverride is not null && IsInstanceValid(TargetOverride) && TargetOverride.IsAlive)
        {
            return TargetOverride;
        }

        Pawn? nearest = null;
        float nearestDistSq = float.MaxValue;
        foreach (Pawn candidate in GetTree().GetNodesInGroup(Pawn.GroupName).OfType<Pawn>())
        {
            if (candidate == self
                || !IsInstanceValid(candidate)
                || candidate.IsQueuedForDeletion()
                || !candidate.IsAlive
                || !self.Faction.IsHostileTo(candidate.Faction))
            {
                continue;
            }

            float distSq = self.BodyCenter.DistanceSquaredTo(candidate.BodyCenter);
            if (distSq < nearestDistSq)
            {
                nearestDistSq = distSq;
                nearest = candidate;
            }
        }

        return nearest;
    }
}
