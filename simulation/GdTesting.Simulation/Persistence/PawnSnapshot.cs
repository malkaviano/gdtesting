using System.Text.Json.Serialization;

namespace GdTesting.Simulation.Persistence;

/// <summary>
/// Serializable snapshot of a <see cref="Combat.HealthState"/>.
/// </summary>
public sealed record HealthSnapshot(int Current, int Max);

/// <summary>
/// Polymorphic base for controller-owned durable state delegated downward by <see cref="PawnSnapshot"/>.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(PlayerControllerSnapshot), "player")]
public abstract record ControllerSnapshot
{
    /// <summary>
    /// Validates controller-specific state invariants before serialization or hydration.
    /// </summary>
    public virtual void Validate()
    {
    }
}

/// <summary>
/// Durable selection state owned by player input/loadout controllers.
/// </summary>
public sealed record PlayerControllerSnapshot(int ActiveSlot) : ControllerSnapshot
{
    public override void Validate()
    {
        if (ActiveSlot < -1)
        {
            throw new InvalidOperationException(
                $"Invalid {nameof(ActiveSlot)} value {ActiveSlot} in {nameof(PlayerControllerSnapshot)}.");
        }
    }
}

/// <summary>The equipped stance determines hand occupancy. A null path represents empty equipment.</summary>
public sealed record EquipmentSnapshot(string? ProfilePath = null)
{
    /// <summary>
    /// Validates equipment snapshot invariants before serialization or hydration.
    /// </summary>
    public void Validate()
    {
        if (ProfilePath is not null && string.IsNullOrWhiteSpace(ProfilePath))
        {
            throw new InvalidOperationException("An occupied equipment snapshot requires a weapon profile path.");
        }
    }
}

/// <summary>
/// Versioned root entity snapshot for any combat pawn (player or AI) and optional controller payload.
/// </summary>
public sealed record PawnSnapshot(
    int SchemaVersion,
    Guid Id,
    HealthSnapshot Health,
    FacingDirection Facing,
    double AttackCooldownRemainingSeconds,
    EquipmentSnapshot? Equipment = null,
    ControllerSnapshot? Controller = null)
{
    public const int CurrentSchemaVersion = 1;
}
