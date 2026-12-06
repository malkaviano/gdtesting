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
    public ArmorId HelmetId => ActiveArmor.Helmet;
    public EquippedArmor? HelmetItem => Helmet?.Item;
    public ArmorId CuirassId => ActiveArmor.Cuirass;
    public EquippedArmor? CuirassItem => Cuirass?.Item;
    public ArmorId GreavesId => ActiveArmor.Greaves;
    public EquippedArmor? GreavesItem => Greaves?.Item;
    public ArmorId BootsId => ActiveArmor.Boots;
    public EquippedArmor? BootsItem => Boots?.Item;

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

    public override ArmorLoadout ResolveInitialArmor()
    {
        ArmorSlot helmetSlot = RequireArmorSlot(Helmet, nameof(Helmet), ArmorPosition.HELMET);
        RequireArmorSlot(Cuirass, nameof(Cuirass), ArmorPosition.CUIRASS);
        RequireArmorSlot(Greaves, nameof(Greaves), ArmorPosition.GREAVES);
        RequireArmorSlot(Boots, nameof(Boots), ArmorPosition.BOOTS);

        ArmorId helmetId = ResolveSlotInitialArmor(helmetSlot, ArmorPosition.HELMET);
        ArmorId cuirassId = ResolveSlotInitialArmor(Cuirass!, ArmorPosition.CUIRASS);
        ArmorId greavesId = ResolveSlotInitialArmor(Greaves!, ArmorPosition.GREAVES);
        ArmorId bootsId = ResolveSlotInitialArmor(Boots!, ArmorPosition.BOOTS);
        return new ArmorLoadout(helmetId, cuirassId, greavesId, bootsId);
    }

    public override bool EquipInitialWeapon()
    {
        WeaponLoadout initial = ResolveInitialLoadout();
        return !initial.IsEmpty && TryChangeLoadout(initial.Main, initial.Off);
    }

    public override bool EquipInitialArmor()
    {
        ArmorLoadout initial = ResolveInitialArmor();
        if (initial == ArmorLoadout.Empty)
        {
            return false;
        }

        ApplyArmorSlot(ArmorPosition.HELMET, initial.Helmet, forceRespawn: false, notify: false);
        ApplyArmorSlot(ArmorPosition.CUIRASS, initial.Cuirass, forceRespawn: false, notify: false);
        ApplyArmorSlot(ArmorPosition.GREAVES, initial.Greaves, forceRespawn: false, notify: false);
        ApplyArmorSlot(ArmorPosition.BOOTS, initial.Boots, forceRespawn: false, notify: true);
        return true;
    }

    public bool EquipArmor(ArmorId armorId)
    {
        if (armorId == ArmorId.None)
        {
            return UnequipArmor(ArmorPosition.HELMET);
        }

        return EquipArmor(ArmorCatalog.Get(armorId));
    }

    public bool EquipArmor(ArmorDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        EnsureSupportedArmorPosition(definition.Position);

        if (!AllowEquipmentChange)
        {
            return false;
        }

        return ApplyArmorChange(definition.Position, definition, forceRespawn: false, notify: true);
    }

    public bool UnequipArmor(ArmorPosition position)
    {
        EnsureSupportedArmorPosition(position);

        if (!AllowEquipmentChange)
        {
            return false;
        }

        return ApplyArmorChange(position, null, forceRespawn: false, notify: true);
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

    public override EquipmentSnapshot CaptureSnapshot() =>
        new(MainWeaponId, OffHandWeaponId, HelmetId, CuirassId, GreavesId, BootsId);

    public override Weapon RestoreSnapshot(EquipmentSnapshot? snapshot)
    {
        snapshot?.Validate();
        WeaponId mainId = snapshot?.MainWeapon ?? WeaponId.None;
        WeaponId offId = snapshot?.OffHandWeapon ?? WeaponId.None;
        ArmorId helmetId = snapshot?.Helmet ?? ArmorId.None;
        ArmorId cuirassId = snapshot?.Cuirass ?? ArmorId.None;
        ArmorId greavesId = snapshot?.Greaves ?? ArmorId.None;
        ArmorId bootsId = snapshot?.Boots ?? ArmorId.None;
        WeaponDefinition? main = mainId == WeaponId.None ? null : WeaponCatalog.Get(mainId);
        WeaponDefinition? off = offId == WeaponId.None ? null : WeaponCatalog.Get(offId);

        ApplyLoadout(main, off, forceRespawn: true, notify: false);
        ApplyArmorSlot(ArmorPosition.HELMET, helmetId, forceRespawn: true, notify: false);
        ApplyArmorSlot(ArmorPosition.CUIRASS, cuirassId, forceRespawn: true, notify: false);
        ApplyArmorSlot(ArmorPosition.GREAVES, greavesId, forceRespawn: true, notify: false);
        ApplyArmorSlot(ArmorPosition.BOOTS, bootsId, forceRespawn: true, notify: false);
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

    private bool ApplyArmorSlot(ArmorPosition position, ArmorId armorId, bool forceRespawn, bool notify)
    {
        ArmorDefinition? definition = armorId == ArmorId.None ? null : ArmorCatalog.Get(armorId);
        return ApplyArmorChange(position, definition, forceRespawn, notify);
    }

    private bool ApplyArmorChange(ArmorPosition position, ArmorDefinition? definition, bool forceRespawn, bool notify)
    {
        if (definition is not null && definition.Position != position)
        {
            throw new InvalidOperationException(
                $"Armor '{definition.Name}' ({definition.Position}) cannot be equipped in {position} slot.");
        }

        ArmorSlot slot = ResolveArmorSlot(position);
        EquippedArmor? finalItem = null;
        EquippedArmor? spawned = null;

        try
        {
            if (definition is not null)
            {
                if (!forceRespawn
                    && slot.Item is { } existing
                    && ReferenceEquals(existing.Definition, definition))
                {
                    finalItem = existing;
                }
                else
                {
                    spawned = EquippedArmor.Create(definition);
                    finalItem = spawned;
                }
            }

            EquippedArmor? retired = slot.Item is { } current && !ReferenceEquals(current, finalItem)
                ? current
                : null;
            slot.Clear();

            if (finalItem is not null)
            {
                slot.Mount(finalItem);
            }

            SetActiveArmor(ActiveArmor.With(position, definition?.Id ?? ArmorId.None), notify);
            retired?.QueueFree();
            return true;
        }
        finally
        {
            if (spawned is not null && spawned.GetParent() is null)
            {
                spawned.Free();
            }
        }
    }

    private ArmorSlot ResolveArmorSlot(ArmorPosition position) => position switch
    {
        ArmorPosition.HELMET => RequireArmorSlot(Helmet, nameof(Helmet), ArmorPosition.HELMET),
        ArmorPosition.CUIRASS => RequireArmorSlot(Cuirass, nameof(Cuirass), ArmorPosition.CUIRASS),
        ArmorPosition.GREAVES => RequireArmorSlot(Greaves, nameof(Greaves), ArmorPosition.GREAVES),
        ArmorPosition.BOOTS => RequireArmorSlot(Boots, nameof(Boots), ArmorPosition.BOOTS),
        _ => throw new NotSupportedException($"Armor position '{position}' is not supported."),
    };

    private static void EnsureSupportedArmorPosition(ArmorPosition position)
    {
        if (!Enum.IsDefined(position))
        {
            throw new NotSupportedException($"Armor position '{position}' is not supported.");
        }
    }

    private static ArmorId ResolveSlotInitialArmor(ArmorSlot slot, ArmorPosition expectedPosition)
    {
        if (slot.InitialArmor == ArmorId.None)
        {
            return ArmorId.None;
        }

        ArmorDefinition def = ArmorCatalog.Get(slot.InitialArmor);
        if (def.Position != expectedPosition)
        {
            throw new InvalidOperationException(
                $"Initial armor '{def.Name}' ({def.Position}) is not compatible with slot '{slot.SlotName}' ({expectedPosition}).");
        }

        return def.Id;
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
