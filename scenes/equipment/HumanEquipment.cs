using Godot;
using GdTesting.Simulation.Equipment;
using GdTesting.Simulation.Persistence;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Equipment;

/// <summary>Humanoid equipment manager exposing explicit main/off weapon, armor, and accessory slots.</summary>
[Tool]
[GlobalClass]
public partial class HumanEquipment : EquipmentManager
{
    [ExportGroup("Weapons")]
    [Export] public WeaponSlot? Main { get; set; }
    [Export] public WeaponSlot? Off { get; set; }

    [ExportGroup("Armor")]
    [Export] public ArmorSlot? Helmet { get; set; }
    [Export] public ArmorSlot? Cuirass { get; set; }
    [Export] public ArmorSlot? Greaves { get; set; }
    [Export] public ArmorSlot? Boots { get; set; }

    [ExportGroup("Accessories")]
    [Export] public AccessorySlot? Necklace { get; set; }
    [Export] public AccessorySlot? Bracelet { get; set; }
    [Export] public AccessorySlot? Ring1 { get; set; }
    [Export] public AccessorySlot? Ring2 { get; set; }

    public WeaponDefinition? MainDefinition => ActiveLoadout.Main;
    public WeaponDefinition? OffHandDefinition => ActiveLoadout.Off;
    public WeaponId MainWeaponId => ActiveLoadout.MainId;
    public WeaponId OffHandWeaponId => ActiveLoadout.OffId;
    public EquippedWeapon? MainItem => Main?.Item;
    public EquippedWeapon? OffHandItem => Off?.Item;

    public override IReadOnlyList<EquipmentSlot> Slots
    {
        get
        {
            var slots = new List<EquipmentSlot>(10);
            AddIfAssigned(slots, Main);
            AddIfAssigned(slots, Off);
            AddIfAssigned(slots, Helmet);
            AddIfAssigned(slots, Cuirass);
            AddIfAssigned(slots, Greaves);
            AddIfAssigned(slots, Boots);
            AddIfAssigned(slots, Necklace);
            AddIfAssigned(slots, Bracelet);
            AddIfAssigned(slots, Ring1);
            AddIfAssigned(slots, Ring2);
            return slots;
        }
    }

    public override WeaponLoadout ResolveInitialLoadout()
    {
        WeaponSlot mainSlot = RequireWeaponSlot(Main, nameof(Main), WeaponPosition.MAIN);
        WeaponSlot offSlot = RequireWeaponSlot(Off, nameof(Off), WeaponPosition.OFF);

        WeaponDefinition? mainDef = null;
        if (mainSlot.InitialWeapon != WeaponId.None)
        {
            mainDef = WeaponCatalog.Get(mainSlot.InitialWeapon);
            if (mainDef.Position == WeaponPosition.OFF)
            {
                throw new InvalidOperationException(
                    $"Initial weapon '{mainDef.Name}' ({mainDef.Position}) is not compatible with slot '{mainSlot.SlotName}' ({mainSlot.Position}).");
            }
        }

        WeaponDefinition? offDef = null;
        if (offSlot.InitialWeapon != WeaponId.None)
        {
            offDef = WeaponCatalog.Get(offSlot.InitialWeapon);
            if (offDef.Position != WeaponPosition.OFF)
            {
                throw new InvalidOperationException(
                    $"Initial weapon '{offDef.Name}' ({offDef.Position}) is not compatible with slot '{offSlot.SlotName}' ({offSlot.Position}).");
            }
        }

        if (mainDef is { Position: WeaponPosition.BOTH } && offDef is not null)
        {
            throw new InvalidOperationException(
                $"Two-handed weapon '{mainDef.Name}' cannot be combined with initial off-hand '{offDef.Name}'.");
        }

        return WeaponCatalog.ResolveLoadout(mainDef, offDef);
    }

    public override bool EquipInitialWeapon()
    {
        WeaponLoadout initial = ResolveInitialLoadout();
        return !initial.IsEmpty && TryChangeLoadout(initial.Main, initial.Off);
    }

    public override bool Equip(WeaponDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return definition.Position switch
        {
            WeaponPosition.MAIN => TryChangeLoadout(definition, ActiveLoadout.IsTwoHanded ? null : OffHandDefinition),
            WeaponPosition.OFF => TryChangeLoadout(ActiveLoadout.IsTwoHanded ? null : MainDefinition, definition),
            WeaponPosition.BOTH => TryChangeLoadout(definition, null),
            _ => throw new ArgumentOutOfRangeException(nameof(definition)),
        };
    }

    public bool EquipLoadout(WeaponId mainId, WeaponId offId = WeaponId.None)
    {
        WeaponDefinition? main = mainId == WeaponId.None ? null : WeaponCatalog.Get(mainId);
        WeaponDefinition? off = offId == WeaponId.None ? null : WeaponCatalog.Get(offId);
        return TryChangeLoadout(main, off);
    }

    public bool Unequip(WeaponPosition position) => position switch
    {
        WeaponPosition.MAIN => ActiveLoadout.IsTwoHanded
            ? TryChangeLoadout(null, null)
            : TryChangeLoadout(null, OffHandDefinition),
        WeaponPosition.OFF => ActiveLoadout.IsTwoHanded
            ? TryChangeLoadout(null, null)
            : TryChangeLoadout(MainDefinition, null),
        WeaponPosition.BOTH => TryChangeLoadout(null, null),
        _ => throw new ArgumentOutOfRangeException(nameof(position), position, "Unsupported weapon slot position."),
    };

    private bool TryChangeLoadout(WeaponDefinition? main, WeaponDefinition? off)
    {
        if (!AllowEquipmentChange)
        {
            return false;
        }

        ApplyLoadout(main, off, forceRespawn: false, notify: true);
        return true;
    }

    public override EquipmentSnapshot CaptureSnapshot() => new(MainWeaponId, OffHandWeaponId);

    public override Weapon RestoreSnapshot(EquipmentSnapshot? snapshot)
    {
        snapshot?.Validate();
        WeaponId mainId = snapshot?.MainWeapon ?? WeaponId.None;
        WeaponId offId = snapshot?.OffHandWeapon ?? WeaponId.None;
        WeaponDefinition? main = mainId == WeaponId.None ? null : WeaponCatalog.Get(mainId);
        WeaponDefinition? off = offId == WeaponId.None ? null : WeaponCatalog.Get(offId);

        ApplyLoadout(main, off, forceRespawn: true, notify: false);
        return ActiveWeapon;
    }

    protected override void ValidateSlots()
    {
        RequireWeaponSlot(Main, nameof(Main), WeaponPosition.MAIN);
        RequireWeaponSlot(Off, nameof(Off), WeaponPosition.OFF);
        RequireArmorSlot(Helmet, nameof(Helmet), ArmorPosition.HELMET);
        RequireArmorSlot(Cuirass, nameof(Cuirass), ArmorPosition.CUIRASS);
        RequireArmorSlot(Greaves, nameof(Greaves), ArmorPosition.GREAVES);
        RequireArmorSlot(Boots, nameof(Boots), ArmorPosition.BOOTS);
        RequireAccessorySlot(Necklace, nameof(Necklace), AccessoryPosition.NECKLACE);
        RequireAccessorySlot(Bracelet, nameof(Bracelet), AccessoryPosition.BRACELET);
        AccessorySlot ring1 = RequireAccessorySlot(Ring1, nameof(Ring1), AccessoryPosition.RING);
        AccessorySlot ring2 = RequireAccessorySlot(Ring2, nameof(Ring2), AccessoryPosition.RING);

        if (ReferenceEquals(ring1, ring2))
        {
            throw new InvalidOperationException("Ring1 and Ring2 cannot reference the same AccessorySlot.");
        }
    }

    private void ApplyLoadout(WeaponDefinition? main, WeaponDefinition? off, bool forceRespawn, bool notify)
    {
        WeaponSlot mainSlot = RequireWeaponSlot(Main, nameof(Main), WeaponPosition.MAIN);
        WeaponSlot offSlot = RequireWeaponSlot(Off, nameof(Off), WeaponPosition.OFF);
        WeaponLoadout nextLoadout = WeaponCatalog.ResolveLoadout(main, off);

        EquippedWeapon? finalMain = null;
        EquippedWeapon? finalOff = null;
        EquippedWeapon? spawnedMain = null;
        EquippedWeapon? spawnedOff = null;

        try
        {
            if (main is { Position: WeaponPosition.BOTH })
            {
                spawnedMain = EquippedWeapon.Spawn(main);
                finalMain = spawnedMain;
                finalOff = spawnedMain;
            }
            else
            {
                if (main is not null)
                {
                    if (!forceRespawn
                        && !ActiveLoadout.IsTwoHanded
                        && mainSlot.Item is { } existingMain
                        && ReferenceEquals(existingMain.Definition, main))
                    {
                        finalMain = existingMain;
                    }
                    else
                    {
                        spawnedMain = EquippedWeapon.Spawn(main);
                        finalMain = spawnedMain;
                    }
                }

                if (off is not null)
                {
                    if (!forceRespawn
                        && !ActiveLoadout.IsTwoHanded
                        && offSlot.Item is { } existingOff
                        && !ReferenceEquals(existingOff, mainSlot.Item)
                        && ReferenceEquals(existingOff.Definition, off))
                    {
                        finalOff = existingOff;
                    }
                    else
                    {
                        spawnedOff = EquippedWeapon.Spawn(off);
                        finalOff = spawnedOff;
                    }
                }
            }

            var retired = new HashSet<EquippedWeapon>();
            CollectRetired(mainSlot.Item, finalMain, finalOff, retired);
            CollectRetired(offSlot.Item, finalMain, finalOff, retired);

            mainSlot.Clear();
            offSlot.Clear();

            if (main is { Position: WeaponPosition.BOTH })
            {
                mainSlot.Mount(finalMain!);
                offSlot.Mount(finalMain!, addChild: false);
            }
            else
            {
                if (finalMain is not null)
                {
                    mainSlot.Mount(finalMain);
                }

                if (finalOff is not null)
                {
                    offSlot.Mount(finalOff);
                }
            }

            SetActiveLoadout(nextLoadout, notify);

            foreach (EquippedWeapon old in retired)
            {
                old.QueueFree();
            }
        }
        finally
        {
            if (spawnedMain is not null && spawnedMain.GetParent() is null)
            {
                spawnedMain.Free();
            }

            if (spawnedOff is not null && spawnedOff.GetParent() is null)
            {
                spawnedOff.Free();
            }
        }
    }

    private static ArmorSlot RequireArmorSlot(ArmorSlot? slot, string slotPropertyName, ArmorPosition expectedPosition)
    {
        ArmorSlot resolved = RequireSlot(slot, slotPropertyName);
        if (resolved.Position != expectedPosition)
        {
            throw new InvalidOperationException(
                $"ArmorSlot '{resolved.SlotName}' ({resolved.Position}) must have position {expectedPosition} for '{slotPropertyName}'.");
        }

        return resolved;
    }

    private static AccessorySlot RequireAccessorySlot(AccessorySlot? slot, string slotPropertyName, AccessoryPosition expectedPosition)
    {
        AccessorySlot resolved = RequireSlot(slot, slotPropertyName);
        if (resolved.Position != expectedPosition)
        {
            throw new InvalidOperationException(
                $"AccessorySlot '{resolved.SlotName}' ({resolved.Position}) must have position {expectedPosition} for '{slotPropertyName}'.");
        }

        return resolved;
    }

    private static void AddIfAssigned(List<EquipmentSlot> slots, EquipmentSlot? slot)
    {
        if (slot is not null)
        {
            slots.Add(slot);
        }
    }

    private static void CollectRetired(
        EquippedWeapon? current,
        EquippedWeapon? finalMain,
        EquippedWeapon? finalOff,
        HashSet<EquippedWeapon> retired)
    {
        if (current is not null
            && !ReferenceEquals(current, finalMain)
            && !ReferenceEquals(current, finalOff))
        {
            retired.Add(current);
        }
    }
}
