using System.Linq;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Pawns;

namespace GdTesting.Scenes.Enemies;

/// <summary>
/// Starts ranged attacks with an unobstructed line of sight to the target.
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
        if (move is null || !move.Effects.Any(effect => effect is ProjectileShotEffect or CastReleaseEffect))
        {
            return intent with { Attack = null };
        }

        if (RangedCombat.HasClearLineOfSight(pawn, target))
        {
            if (pawn.Equipment.ActiveLoadout.CastTipOffsets is { } tipOffsets)
            {
                System.Numerics.Vector2 localTip = tipOffsets.For(intent.DesiredFacing ?? pawn.Facing);
                Godot.Vector2 worldTip = pawn.ToGlobal(new Godot.Vector2(localTip.X, localTip.Y));
                Godot.Vector2 fromTip = target.BodyCenter - worldTip;
                return intent with { AimDirection = new System.Numerics.Vector2(fromTip.X, fromTip.Y) };
            }
            return intent;
        }

        System.Numerics.Vector2 advance = toTarget == System.Numerics.Vector2.Zero
            ? System.Numerics.Vector2.Zero
            : System.Numerics.Vector2.Normalize(toTarget);
        return new PawnIntent(advance, Attack: null, DesiredFacing: intent.DesiredFacing);
    }
}
