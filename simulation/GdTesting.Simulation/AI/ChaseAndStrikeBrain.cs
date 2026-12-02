using System.Numerics;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Pawns;

namespace GdTesting.Simulation.AI;

/// <summary>
/// Pure AI decision policy that chases a target until within <see cref="EngagementRange"/> and then strikes.
/// </summary>
public sealed class ChaseAndStrikeBrain
{
    public const float DefaultEngagementRange = 34.0f;

    public float EngagementRange { get; }

    /// <summary>
    /// Initializes a chase-and-strike brain with a positive engagement distance in pixels.
    /// </summary>
    public ChaseAndStrikeBrain(float engagementRange = DefaultEngagementRange)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(engagementRange);
        EngagementRange = engagementRange;
    }

    /// <summary>
    /// Computes the next movement/attack <see cref="PawnIntent"/> from the vector pointing to the target.
    /// </summary>
    public PawnIntent Decide(Vector2 toTarget)
    {
        if (toTarget == Vector2.Zero)
        {
            return new PawnIntent(Vector2.Zero, AttackInput.Primary);
        }

        FacingDirection facing = FacingDirectionExtensions.FromVector(toTarget);
        if (toTarget.LengthSquared() > EngagementRange * EngagementRange)
        {
            return new PawnIntent(Vector2.Normalize(toTarget), null, facing);
        }

        return new PawnIntent(Vector2.Zero, AttackInput.Primary, facing);
    }
}
