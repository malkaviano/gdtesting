using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;
using GdTesting.Simulation.AI;
using GdTesting.Simulation.Pawns;

namespace GdTesting.Scenes.Enemies;

/// <summary>
/// Base AI controller that keeps one hostile through detect/pursue hysteresis and delegates engagement checks.
/// </summary>
public abstract partial class EnemyController : PawnController
{
    private readonly TargetTracker<Pawn> _targets = new();
    private ITargetSensors? _sensors;

    public override void Attach(Pawn pawn)
    {
        base.Attach(pawn);
        _sensors = FindSensors(pawn)
            ?? throw new InvalidOperationException(
                $"Pawn '{pawn.Name}' requires a child node implementing {nameof(ITargetSensors)}.");
        _sensors.ConfigureFor(pawn);
        _targets.Clear();
    }

    public override PawnIntent ReadIntent(Pawn pawn, double delta)
    {
        ITargetSensors sensors = _sensors
            ?? throw new InvalidOperationException(
                $"EnemyController on '{pawn.Name}' was used before {nameof(Attach)}.");

        Pawn? target = _targets.Update(
            isStillValid: candidate => IsTrackable(pawn, candidate),
            isInPursueSensor: sensors.IsInPursueRange,
            findNearestInDetectSensor: () => sensors.FindNearestDetected(pawn));
        if (target is null || !pawn.CanAttack)
        {
            return default;
        }

        Vector2 offset = target.BodyCenter - pawn.BodyCenter;
        float surfaceGap = SurfaceTrace.MeasureSurfaceGap(pawn.Hurtbox, target.Hurtbox);
        var toTarget = new System.Numerics.Vector2(offset.X, offset.Y);
        PawnIntent intent = ChaseAndStrikeBrain.Decide(toTarget, surfaceGap, pawn.EquippedWeapon.EngagementRange);
        if (intent.Attack is null || pawn.IsAttacking)
        {
            return intent;
        }

        return ResolveAttackIntent(pawn, target, toTarget, intent, delta);
    }

    protected abstract PawnIntent ResolveAttackIntent(
        Pawn pawn,
        Pawn target,
        System.Numerics.Vector2 toTarget,
        PawnIntent intent,
        double delta);

    private static ITargetSensors? FindSensors(Pawn pawn)
    {
        int childCount = pawn.GetChildCount();
        for (int i = 0; i < childCount; i++)
        {
            if (pawn.GetChild(i) is ITargetSensors sensors)
            {
                return sensors;
            }
        }

        return null;
    }

    private static bool IsTrackable(Pawn self, Pawn candidate) =>
        GodotObject.IsInstanceValid(candidate)
        && !candidate.IsQueuedForDeletion()
        && candidate.IsAlive
        && self.Faction.IsHostileTo(candidate.Faction);
}
