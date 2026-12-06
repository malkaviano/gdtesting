using Godot;
using GdTesting.Simulation.Equipment;
using GdTesting.Simulation.Persistence;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Equipment;

/// <summary>Manages a pawn's combat stance, equipped weapon instance, and slot occupancy.</summary>
[Tool]
[GlobalClass]
public partial class EquipmentManager : Node
{
    public WeaponDefinition? EquippedDefinition { get; private set; }
    public WeaponId EquippedWeaponId => EquippedDefinition?.Id ?? WeaponId.None;
    public EquippedWeapon? Item { get; private set; }
    public Weapon ActiveWeapon { get; private set; } = new UnarmedWeapon();
    public IEnumerable<EquipmentSlot> Slots => GetChildren().OfType<EquipmentSlot>();
    public Func<bool>? CanChangeWeapon { get; set; }
    public event Action<WeaponDefinition?, Weapon>? WeaponChanged;

    public override string[] _GetConfigurationWarnings()
    {
        try
        {
            ResolveInitialWeapon();
            return [];
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentOutOfRangeException)
        {
            return [ex.Message];
        }
    }

    public WeaponDefinition? ResolveInitialWeapon()
    {
        WeaponSlot? sourceSlot = null;
        int childCount = GetChildCount();
        for (int i = 0; i < childCount; i++)
        {
            if (GetChild(i) is WeaponSlot slot && slot.InitialWeapon != WeaponId.None)
            {
                if (sourceSlot is not null)
                {
                    throw new InvalidOperationException("Only one WeaponSlot can configure an InitialWeapon.");
                }

                sourceSlot = slot;
            }
        }

        if (sourceSlot is null)
        {
            return null;
        }

        WeaponDefinition definition = WeaponCatalog.Get(sourceSlot.InitialWeapon);
        if (!SupportsSlot(definition.Position, sourceSlot))
        {
            throw new InvalidOperationException(
                $"Initial weapon '{definition.Name}' ({definition.Position}) is not compatible with slot '{sourceSlot.SlotName}' ({sourceSlot.Position}).");
        }

        return definition;
    }

    public WeaponDefinition? TryResolveInitialWeapon()
    {
        try
        {
            return ResolveInitialWeapon();
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    public bool EquipInitialWeapon()
    {
        WeaponDefinition? initial = ResolveInitialWeapon();
        return initial is not null && Equip(initial);
    }

    public bool Equip(WeaponId weaponId)
    {
        if (weaponId == WeaponId.None)
        {
            return Unequip();
        }

        return Equip(WeaponCatalog.Get(weaponId));
    }

    public bool Equip(WeaponDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (CanChangeWeapon is { } canChange && !canChange())
        {
            return false;
        }

        if (!TryApplyDefinition(definition, out Weapon weapon))
        {
            return false;
        }

        WeaponChanged?.Invoke(EquippedDefinition, weapon);
        return true;
    }

    public bool Unequip()
    {
        if (CanChangeWeapon is { } canChange && !canChange())
        {
            return false;
        }

        if (!TryApplyDefinition(null, out Weapon weapon))
        {
            return false;
        }

        WeaponChanged?.Invoke(EquippedDefinition, weapon);
        return true;
    }

    public EquipmentSnapshot CaptureSnapshot() => new(EquippedWeaponId);

    public Weapon RestoreSnapshot(EquipmentSnapshot? snapshot)
    {
        WeaponId weaponId = snapshot?.WeaponId ?? WeaponId.None;
        WeaponDefinition? definition = weaponId == WeaponId.None ? null : WeaponCatalog.Get(weaponId);
        if (!TryApplyDefinition(definition, out Weapon weapon))
        {
            throw new InvalidOperationException("The saved weapon cannot be equipped in this pawn's slots.");
        }

        return weapon;
    }

    private bool SupportsSlot(WeaponPosition position, WeaponSlot sourceSlot)
    {
        if (position == WeaponPosition.BOTH)
        {
            WeaponSlot? main = FindFirstWeaponSlot(WeaponPosition.MAIN);
            WeaponSlot? off = FindFirstWeaponSlot(WeaponPosition.OFF);
            return main is not null && off is not null
                && (ReferenceEquals(sourceSlot, main) || ReferenceEquals(sourceSlot, off));
        }

        return ReferenceEquals(sourceSlot, FindFirstWeaponSlot(position));
    }

    private WeaponSlot? FindFirstWeaponSlot(WeaponPosition position)
    {
        int childCount = GetChildCount();
        for (int i = 0; i < childCount; i++)
        {
            if (GetChild(i) is WeaponSlot slot && slot.Position == position)
            {
                return slot;
            }
        }

        return null;
    }

    private static WeaponSlot[] FindSlots(WeaponSlot[] slots, WeaponPosition position)
    {
        if (position == WeaponPosition.BOTH)
        {
            WeaponSlot? main = slots.FirstOrDefault(slot => slot.Position == WeaponPosition.MAIN);
            WeaponSlot? off = slots.FirstOrDefault(slot => slot.Position == WeaponPosition.OFF);
            return main is not null && off is not null ? [main, off] : [];
        }

        return slots.FirstOrDefault(slot => slot.Position == position) is { } exact ? [exact] : [];
    }

    private bool TryApplyDefinition(WeaponDefinition? definition, out Weapon weapon)
    {
        WeaponSlot[] slots = Slots.OfType<WeaponSlot>().ToArray();
        WeaponSlot[] occupied = [];
        EquippedWeapon? next = null;
        if (definition is not null)
        {
            occupied = FindSlots(slots, definition.Position);
            if (occupied.Length == 0)
            {
                weapon = ActiveWeapon;
                return false;
            }

            next = EquippedWeapon.Spawn(definition);
        }

        try
        {
            weapon = next?.Weapon ?? new UnarmedWeapon();
            var previous = Item;
            foreach (WeaponSlot slot in slots)
            {
                slot.Clear();
            }

            if (next is not null)
            {
                occupied[0].AddChild(next);
                foreach (WeaponSlot slot in occupied)
                {
                    slot.SetItem(next);
                }
            }

            Item = next;
            EquippedDefinition = definition;
            ActiveWeapon = weapon;

            previous?.QueueFree();
            return true;
        }
        finally
        {
            if (next is not null && next.GetParent() is null)
            {
                next.Free();
            }
        }
    }
}
