using System.Linq;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;
using GdTesting.Simulation.AI;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Pawns;

namespace GdTesting.Scenes.Enemies;

/// <summary>
/// Specialized AI controller verifying melee reachability and aligning laterally when cardinal swings would miss.
/// </summary>
public partial class MeleeChaseController : EnemyController
{
    protected override PawnIntent ResolveAttackIntent(
        Pawn pawn,
        Pawn target,
        System.Numerics.Vector2 toTarget,
        PawnIntent intent,
        double delta)
    {
        AttackMove? move = pawn.Simulation.PreviewPrimaryAttack();
        if (move?.Effects.OfType<MeleeAttackEffect>().FirstOrDefault() is not { } melee)
        {
            return intent with { Attack = null };
        }

        FacingDirection facing = intent.DesiredFacing ?? pawn.Facing;
        return MeleeCombat.CanReach(pawn, target, facing, melee, move.Motion, delta)
            ? intent
            : ChaseAndStrikeBrain.AlignForStrike(toTarget, facing, pawn.MoveSpeed * delta);
    }
}
