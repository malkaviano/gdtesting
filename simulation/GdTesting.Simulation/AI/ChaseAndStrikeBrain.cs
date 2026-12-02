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
    /// Computes the next movement/attack <see cref="PawnIntent"/> using optional surface-to-surface distance and engagement range.
    /// </summary>
    public PawnIntent Decide(Vector2 toTarget, float? surfaceDistance = null, float? engagementRange = null)
    {
        if (toTarget == Vector2.Zero)
        {
            return new PawnIntent(Vector2.Zero, AttackInput.Primary);
        }

        float distance = surfaceDistance ?? toTarget.Length();
        ArgumentOutOfRangeException.ThrowIfNegative(distance);
        float activeRange = engagementRange ?? EngagementRange;
        ArgumentOutOfRangeException.ThrowIfNegative(activeRange);

        FacingDirection facing = FacingDirectionExtensions.FromVector(toTarget);
        Vector2 aim = Vector2.Normalize(toTarget);
        if (distance > activeRange)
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
