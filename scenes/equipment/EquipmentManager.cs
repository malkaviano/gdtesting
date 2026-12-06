using Godot;
using GdTesting.Scenes.Weapons;
using GdTesting.Simulation.Persistence;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Equipment;

/// <summary>Manages a pawn's combat stance, equipped weapon instance, and slot occupancy.</summary>
[Tool]
[GlobalClass]
public partial class EquipmentManager : Node
{
    public WeaponProfile? EquippedProfile { get; private set; }
    public EquippedWeapon? Item { get; private set; }
    public Weapon ActiveWeapon { get; private set; } = new UnarmedWeapon();
    public IEnumerable<EquipmentSlot> Slots => GetChildren().OfType<EquipmentSlot>();
    public Func<bool>? CanChangeWeapon { get; set; }
    public event Action<WeaponProfile?, Weapon>? WeaponChanged;

    public override string[] _GetConfigurationWarnings()
    {
        try
        {
            ResolveInitialWeaponProfile();
            return [];
        }
        catch (InvalidOperationException ex)
        {
            return [ex.Message];
        }
    }

    public WeaponProfile? ResolveInitialWeaponProfile()
    {
        WeaponSlot? sourceSlot = null;
        int childCount = GetChildCount();
        for (int i = 0; i < childCount; i++)
        {
            if (GetChild(i) is WeaponSlot slot && slot.InitialWeapon is not null)
            {
                if (sourceSlot is not null)
                {
                    throw new InvalidOperationException("Only one WeaponSlot can configure an InitialWeapon.");
                }

                sourceSlot = slot;
            }
        }

        if (sourceSlot?.ResolveInitialWeapon() is not var (definition, profile)
            || profile is UnarmedWeaponProfile)
        {
            return null;
        }

        if (!SupportsSlot(definition.Position, sourceSlot))
        {
            throw new InvalidOperationException(
                $"Initial weapon '{definition.Name}' ({definition.Position}) is not compatible with slot '{sourceSlot.SlotName}' ({sourceSlot.Position}).");
        }

        return profile;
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

    public WeaponProfile? TryResolveInitialWeaponProfile()
    {
        try
        {
            return ResolveInitialWeaponProfile();
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    public bool EquipInitialWeapon()
    {
        WeaponProfile? initial = ResolveInitialWeaponProfile();
        return initial is not null && Equip(initial);
    }

    public bool Equip(WeaponProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (CanChangeWeapon is { } canChange && !canChange())
        {
            return false;
        }

        if (!TryApplyProfile(profile, out Weapon weapon))
        {
            return false;
        }

        WeaponChanged?.Invoke(EquippedProfile, weapon);
        return true;
    }

    public bool Equip(Json definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (CanChangeWeapon is { } canChange && !canChange())
        {
            return false;
        }

        return Equip(WeaponDefinition.LoadProfile(definition));
    }

    public bool Unequip()
    {
        if (CanChangeWeapon is { } canChange && !canChange())
        {
            return false;
        }

        if (!TryApplyProfile(null, out Weapon weapon))
        {
            return false;
        }

        WeaponChanged?.Invoke(EquippedProfile, weapon);
        return true;
    }

    public EquipmentSnapshot CaptureSnapshot()
    {
        if (Item is null)
        {
            return new EquipmentSnapshot(ProfilePath: null);
        }

        string? definitionPath = EquippedProfile?.EquipmentDefinition?.ResourcePath;
        if (!string.IsNullOrEmpty(definitionPath))
        {
            return new EquipmentSnapshot(definitionPath);
        }

        string? profilePath = EquippedProfile?.ResourcePath;
        return new EquipmentSnapshot(string.IsNullOrEmpty(profilePath) ? null : profilePath);
    }

    public Weapon RestoreSnapshot(EquipmentSnapshot? snapshot)
    {
        WeaponProfile? profile = snapshot?.ProfilePath is { } path
            ? LoadProfile(path)
            : null;
        if (!TryApplyProfile(profile, out Weapon weapon))
        {
            throw new InvalidOperationException("The saved weapon cannot be equipped in this pawn's slots.");
        }

        return weapon;
    }

    private static WeaponProfile LoadProfile(string path) =>
        GD.Load<Resource>(path) switch
        {
            Json json => WeaponDefinition.LoadProfile(json),
            WeaponProfile profile => profile,
            _ => throw new InvalidOperationException($"Invalid saved weapon profile '{path}'."),
        };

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

    private bool TryApplyProfile(WeaponProfile? profile, out Weapon weapon)
    {
        WeaponSlot[] slots = Slots.OfType<WeaponSlot>().ToArray();
        WeaponSlot[] occupied = [];
        EquippedWeapon? next = null;
        WeaponProfile? appliedProfile = profile is UnarmedWeaponProfile ? null : profile;
        if (appliedProfile is not null)
        {
            var definition = WeaponDefinition.For(appliedProfile);
            occupied = FindSlots(slots, definition.Position);
            if (occupied.Length == 0)
            {
                weapon = ActiveWeapon;
                return false;
            }

            next = EquippedWeapon.Spawn(definition, appliedProfile);
        }

        try
        {
            weapon = next?.Weapon ?? profile?.CreateWeapon() ?? new UnarmedWeapon();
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
            EquippedProfile = appliedProfile;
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
