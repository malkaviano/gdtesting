using System.Numerics;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Pawns;

namespace GdTesting.Simulation.AI;

/// <summary>
/// Pure AI decision policy that chases a target until surface gap is within <see cref="EngagementRange"/> and then strikes.
/// </summary>
public sealed class ChaseAndStrikeBrain
{
    public const float DefaultEngagementRange = 10.0f;

    public float EngagementRange { get; }

    /// <summary>
    /// Initializes a chase-and-strike brain with a positive engagement clearance in pixels.
    /// </summary>
    public ChaseAndStrikeBrain(float engagementRange = DefaultEngagementRange)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(engagementRange);
        EngagementRange = engagementRange;
    }

    /// <summary>
    /// Computes the next movement/attack <see cref="PawnIntent"/> using an optional surface-to-surface distance.
    /// </summary>
    public PawnIntent Decide(Vector2 toTarget, float? surfaceDistance = null)
    {
        if (toTarget == Vector2.Zero)
        {
            return new PawnIntent(Vector2.Zero, AttackInput.Primary);
        }

        float distance = surfaceDistance ?? toTarget.Length();
        ArgumentOutOfRangeException.ThrowIfNegative(distance);

        FacingDirection facing = FacingDirectionExtensions.FromVector(toTarget);
        Vector2 aim = Vector2.Normalize(toTarget);
        if (distance > EngagementRange)
        {
            return new PawnIntent(aim, null, facing);
        }

        return new PawnIntent(Vector2.Zero, AttackInput.Primary, facing, aim);
    }
}
