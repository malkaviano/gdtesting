using Godot;
using GdTesting.Simulation.Equipment;
using GdTesting.Simulation.Persistence;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Equipment;

/// <summary>Base equipment controller managing active combat loadout resolution, weapon swapping guards, and slot validation.</summary>
[Tool]
public abstract partial class EquipmentManager : Node
{
    public WeaponLoadout ActiveLoadout { get; private set; } = WeaponLoadout.Empty;
    public ArmorLoadout ActiveArmor { get; private set; } = ArmorLoadout.Empty;
    public Weapon ActiveWeapon => ActiveLoadout.Weapon;
    public abstract IReadOnlyList<EquipmentSlot> Slots { get; }
    public Func<bool>? CanChangeWeapon { get; set; }
    public event Action<WeaponLoadout>? EquipmentChanged;
    public event Action<ArmorLoadout>? ArmorChanged;

    protected bool AllowEquipmentChange => CanChangeWeapon is null || CanChangeWeapon();

    public override string[] _GetConfigurationWarnings()
    {
        try
        {
            ValidateSlots();
            ResolveInitialLoadout();
            ResolveInitialArmor();
            return [];
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentOutOfRangeException)
        {
            return [ex.Message];
        }
    }

    public abstract WeaponLoadout ResolveInitialLoadout();

    public virtual ArmorLoadout ResolveInitialArmor() => ArmorLoadout.Empty;

    public WeaponLoadout TryResolveInitialLoadout()
    {
        try
        {
            ValidateSlots();
            return ResolveInitialLoadout();
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentOutOfRangeException)
        {
            return WeaponLoadout.Empty;
        }
    }

    public ArmorLoadout TryResolveInitialArmor()
    {
        try
        {
            ValidateSlots();
            return ResolveInitialArmor();
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentOutOfRangeException)
        {
            return ArmorLoadout.Empty;
        }
    }

    public abstract bool EquipInitialWeapon();

    public virtual bool EquipInitialArmor() => false;

    public bool Equip(WeaponId weaponId) => Equip(WeaponCatalog.Get(weaponId));

    public abstract bool Equip(WeaponDefinition definition);

    public abstract EquipmentSnapshot CaptureSnapshot();

    public abstract Weapon RestoreSnapshot(EquipmentSnapshot? snapshot);

    protected abstract void ValidateSlots();

    protected void SetActiveLoadout(WeaponLoadout loadout, bool notify)
    {
        ActiveLoadout = loadout;
        if (notify)
        {
            EquipmentChanged?.Invoke(loadout);
        }
    }

    protected void SetActiveArmor(ArmorLoadout armor, bool notify)
    {
        ActiveArmor = armor;
        if (notify)
        {
            ArmorChanged?.Invoke(armor);
        }
    }

    protected static T RequireSlot<T>(T? slot, string slotPropertyName) where T : EquipmentSlot
    {
        if (slot is null || !IsInstanceValid(slot))
        {
            throw new InvalidOperationException($"Equipment slot '{slotPropertyName}' must be assigned.");
        }

        return slot;
    }

    protected static WeaponSlot RequireWeaponSlot(WeaponSlot? slot, string slotPropertyName, WeaponPosition expectedPosition)
    {
        WeaponSlot resolved = RequireSlot(slot, slotPropertyName);
        if (resolved.Position != expectedPosition)
        {
            throw new InvalidOperationException(
                $"WeaponSlot '{resolved.SlotName}' ({resolved.Position}) must have position {expectedPosition} for '{slotPropertyName}'.");
        }

        return resolved;
    }
}
