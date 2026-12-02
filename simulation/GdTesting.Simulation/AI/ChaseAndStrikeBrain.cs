using System.Numerics;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Pawns;

namespace GdTesting.Simulation.AI;

/// <summary>
/// Pure AI decision policy that chases a target until surface gap is within engagement range and then strikes.
/// </summary>
public static class ChaseAndStrikeBrain
{
    /// <summary>
    /// Computes the next movement/attack <see cref="PawnIntent"/> using explicit surface-to-surface gap and weapon engagement range.
    /// </summary>
    public static PawnIntent Decide(Vector2 toTarget, float surfaceDistance, float engagementRange)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(surfaceDistance);
        ArgumentOutOfRangeException.ThrowIfNegative(engagementRange);

        if (toTarget == Vector2.Zero)
        {
            return new PawnIntent(Vector2.Zero, AttackInput.Primary);
        }

        FacingDirection facing = FacingDirectionExtensions.FromVector(toTarget);
        Vector2 aim = Vector2.Normalize(toTarget);
        if (surfaceDistance > engagementRange)
        {
            return new PawnIntent(aim, null, facing);
        }

        return new PawnIntent(Vector2.Zero, AttackInput.Primary, facing, aim);
    }

    /// <summary>
    /// Closes the lateral gap before advancing so body contact cannot block alignment with a cardinal strike.
    /// </summary>
    public static PawnIntent AlignForStrike(Vector2 toTarget, FacingDirection facing, double stepDistance)
    {
        var forward = facing.ToUnitVector();
        var lateral = toTarget - forward * Vector2.Dot(toTarget, forward);
        var movement = lateral.Length() > stepDistance ? Vector2.Normalize(lateral) : forward;
        return new PawnIntent(movement, DesiredFacing: facing);
    }
}
