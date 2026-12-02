using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation.AI;
using GdTesting.Simulation.Pawns;

namespace GdTesting.Scenes.Enemies;

/// <summary>
/// Base AI controller resolving the nearest hostile pawn and delegating attack-specific engagement checks.
/// </summary>
public abstract partial class EnemyController : PawnController
{
    public Pawn? TargetOverride { get; set; }

    public override PawnIntent ReadIntent(Pawn pawn, double delta)
    {
        Pawn? target = HostileTargetSensor.FindNearest(pawn, TargetOverride);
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
}
