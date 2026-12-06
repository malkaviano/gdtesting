using System.Text.Json.Serialization;
using GdTesting.Simulation.Weapons;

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

/// <summary>The equipped catalog weapon determines hand occupancy. <see cref="WeaponId.None"/> represents empty equipment.</summary>
public sealed record EquipmentSnapshot(WeaponId WeaponId = WeaponId.None)
{
    /// <summary>
    /// Validates equipment snapshot invariants before serialization or hydration.
    /// </summary>
    public void Validate()
    {
        if (!Enum.IsDefined(WeaponId))
        {
            throw new InvalidOperationException(
                $"Invalid {nameof(WeaponId)} value {WeaponId} in {nameof(EquipmentSnapshot)}.");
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
