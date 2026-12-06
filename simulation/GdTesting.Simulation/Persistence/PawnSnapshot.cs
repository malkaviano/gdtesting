using System.Text.Json.Serialization;
using GdTesting.Simulation.Equipment;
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

/// <summary>Equipped main-hand, off-hand, and armor catalog IDs. <c>None</c> denotes an empty slot.</summary>
public sealed record EquipmentSnapshot(
    WeaponId MainWeapon = WeaponId.None,
    WeaponId OffHandWeapon = WeaponId.None,
    ArmorId Helmet = ArmorId.None,
    ArmorId Cuirass = ArmorId.None,
    ArmorId Greaves = ArmorId.None,
    ArmorId Boots = ArmorId.None)
{
    /// <summary>
    /// Validates equipment snapshot invariants before serialization or hydration.
    /// </summary>
    public void Validate()
    {
        if (!Enum.IsDefined(MainWeapon))
        {
            throw new InvalidOperationException(
                $"Invalid {nameof(MainWeapon)} value {MainWeapon} in {nameof(EquipmentSnapshot)}.");
        }

        if (!Enum.IsDefined(OffHandWeapon))
        {
            throw new InvalidOperationException(
                $"Invalid {nameof(OffHandWeapon)} value {OffHandWeapon} in {nameof(EquipmentSnapshot)}.");
        }

        if (!Enum.IsDefined(Helmet))
        {
            throw new InvalidOperationException(
                $"Invalid {nameof(Helmet)} value {Helmet} in {nameof(EquipmentSnapshot)}.");
        }

        if (!Enum.IsDefined(Cuirass))
        {
            throw new InvalidOperationException(
                $"Invalid {nameof(Cuirass)} value {Cuirass} in {nameof(EquipmentSnapshot)}.");
        }

        if (!Enum.IsDefined(Greaves))
        {
            throw new InvalidOperationException(
                $"Invalid {nameof(Greaves)} value {Greaves} in {nameof(EquipmentSnapshot)}.");
        }

        if (!Enum.IsDefined(Boots))
        {
            throw new InvalidOperationException(
                $"Invalid {nameof(Boots)} value {Boots} in {nameof(EquipmentSnapshot)}.");
        }

        if (MainWeapon != WeaponId.None)
        {
            WeaponDefinition main = WeaponCatalog.Get(MainWeapon);
            if (main.Position == WeaponPosition.OFF)
            {
                throw new InvalidOperationException(
                    $"Off-hand item '{MainWeapon}' cannot occupy {nameof(MainWeapon)} in {nameof(EquipmentSnapshot)}.");
            }

            if (main.Position == WeaponPosition.BOTH && OffHandWeapon != WeaponId.None)
            {
                throw new InvalidOperationException(
                    $"Two-handed weapon '{MainWeapon}' cannot combine with {nameof(OffHandWeapon)} '{OffHandWeapon}'.");
            }
        }

        if (OffHandWeapon != WeaponId.None && WeaponCatalog.Get(OffHandWeapon).Position != WeaponPosition.OFF)
        {
            throw new InvalidOperationException(
                $"Item '{OffHandWeapon}' cannot occupy {nameof(OffHandWeapon)} in {nameof(EquipmentSnapshot)}.");
        }

        if (Helmet != ArmorId.None && ArmorCatalog.Get(Helmet).Position != ArmorPosition.HELMET)
        {
            throw new InvalidOperationException(
                $"Item '{Helmet}' cannot occupy {nameof(Helmet)} in {nameof(EquipmentSnapshot)}.");
        }

        if (Cuirass != ArmorId.None && ArmorCatalog.Get(Cuirass).Position != ArmorPosition.CUIRASS)
        {
            throw new InvalidOperationException(
                $"Item '{Cuirass}' cannot occupy {nameof(Cuirass)} in {nameof(EquipmentSnapshot)}.");
        }

        if (Greaves != ArmorId.None && ArmorCatalog.Get(Greaves).Position != ArmorPosition.GREAVES)
        {
            throw new InvalidOperationException(
                $"Item '{Greaves}' cannot occupy {nameof(Greaves)} in {nameof(EquipmentSnapshot)}.");
        }

        if (Boots != ArmorId.None && ArmorCatalog.Get(Boots).Position != ArmorPosition.BOOTS)
        {
            throw new InvalidOperationException(
                $"Item '{Boots}' cannot occupy {nameof(Boots)} in {nameof(EquipmentSnapshot)}.");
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
