using System.Linq;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Pawns;

namespace GdTesting.Scenes.Enemies;

/// <summary>
/// Specialized AI controller firing projectile attacks only when line of sight to the target is unobstructed.
/// </summary>
public partial class RangedChaseController : EnemyController
{
    protected override PawnIntent ResolveAttackIntent(
        Pawn pawn,
        Pawn target,
        System.Numerics.Vector2 toTarget,
        PawnIntent intent,
        double delta)
    {
        AttackMove? move = pawn.Simulation.PreviewPrimaryAttack();
        if (move is null || !move.Effects.OfType<ProjectileShotEffect>().Any())
        {
            return intent with { Attack = null };
        }

        if (RangedCombat.HasClearLineOfSight(pawn, target))
        {
            return intent;
        }

        System.Numerics.Vector2 advance = toTarget == System.Numerics.Vector2.Zero
            ? System.Numerics.Vector2.Zero
            : System.Numerics.Vector2.Normalize(toTarget);
        return new PawnIntent(advance, Attack: null, DesiredFacing: intent.DesiredFacing);
    }
}
