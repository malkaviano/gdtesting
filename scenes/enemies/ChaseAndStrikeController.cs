using System.Linq;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;
using GdTesting.Simulation.AI;
using GdTesting.Simulation.Pawns;

namespace GdTesting.Scenes.Enemies;

/// <summary>
/// AI controller that locates the nearest hostile <see cref="Pawn"/> and drives <see cref="ChaseAndStrikeBrain"/>.
/// </summary>
public partial class ChaseAndStrikeController : PawnController
{
    [Export(PropertyHint.Range, "0,300,0.5,or_greater,suffix:px")]
    public float EngagementRange { get; set; } = ChaseAndStrikeBrain.DefaultEngagementRange;

    public Pawn? TargetOverride { get; set; }

    private ChaseAndStrikeBrain _brain = new();

    public override void Attach(Pawn pawn)
    {
        base.Attach(pawn);
        _brain = new ChaseAndStrikeBrain(EngagementRange);
    }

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
        return _brain.Decide(new System.Numerics.Vector2(offset.X, offset.Y), surfaceGap);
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
