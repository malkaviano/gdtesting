using System.Linq;
using Godot;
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
    [Export]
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

        Vector2 offset = target.GlobalPosition - pawn.GlobalPosition;
        return _brain.Decide(new System.Numerics.Vector2(offset.X, offset.Y));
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
            if (candidate == self || !candidate.IsAlive || !self.Faction.IsHostileTo(candidate.Faction))
            {
                continue;
            }

            float distSq = self.GlobalPosition.DistanceSquaredTo(candidate.GlobalPosition);
            if (distSq < nearestDistSq)
            {
                nearestDistSq = distSq;
                nearest = candidate;
            }
        }

        return nearest;
    }
}
