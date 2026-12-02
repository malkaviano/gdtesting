using System.Linq;
using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Enemies;

/// <summary>
/// Shared target-acquisition helper selecting an override or nearest live hostile pawn.
/// </summary>
internal static class HostileTargetSensor
{
    public static Pawn? FindNearest(Pawn self, Pawn? targetOverride = null)
    {
        if (targetOverride is not null
            && GodotObject.IsInstanceValid(targetOverride)
            && !targetOverride.IsQueuedForDeletion()
            && targetOverride.IsAlive)
        {
            return targetOverride;
        }

        SceneTree? tree = self.GetTree();
        if (tree is null)
        {
            return null;
        }

        Pawn? nearest = null;
        float nearestDistSq = float.MaxValue;
        foreach (Pawn candidate in tree.GetNodesInGroup(Pawn.GroupName).OfType<Pawn>())
        {
            if (candidate == self
                || !GodotObject.IsInstanceValid(candidate)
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
