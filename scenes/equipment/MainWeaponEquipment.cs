using Godot;
using GdTesting.Simulation.Equipment;
using GdTesting.Simulation.Persistence;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Equipment;

/// <summary>Equipment manager with a single exported main-hand weapon slot for actors that do not wield off-hand gear.</summary>
[Tool]
[GlobalClass]
public partial class MainWeaponEquipment : EquipmentManager
{
    [Export] public WeaponSlot? MainWeapon { get; set; }

    public WeaponDefinition? MainDefinition => ActiveLoadout.Main;
    public WeaponId MainWeaponId => ActiveLoadout.MainId;
    public EquippedWeapon? MainItem => MainWeapon?.Item;
    public override IReadOnlyList<EquipmentSlot> Slots => MainWeapon is null ? [] : [MainWeapon];

    public override WeaponLoadout ResolveInitialLoadout()
    {
        WeaponSlot mainSlot = RequireWeaponSlot(MainWeapon, nameof(MainWeapon), WeaponPosition.MAIN);
        if (mainSlot.InitialWeapon == WeaponId.None)
        {
            return WeaponLoadout.Empty;
        }

        WeaponDefinition def = WeaponCatalog.Get(mainSlot.InitialWeapon);
        if (def.Position != WeaponPosition.MAIN)
        {
            throw new InvalidOperationException(
                $"Initial weapon '{def.Name}' ({def.Position}) is not compatible with main-only slot '{mainSlot.SlotName}'.");
        }

        return WeaponCatalog.ResolveLoadout(def);
    }

    public override bool EquipInitialWeapon()
    {
        WeaponLoadout initial = ResolveInitialLoadout();
        return initial.Main is not null && Equip(initial.Main);
    }

    public override bool Equip(WeaponDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (!AllowEquipmentChange || definition.Position != WeaponPosition.MAIN)
        {
            return false;
        }

        ApplyWeapon(definition, forceRespawn: false, notify: true);
        return true;
    }

    public bool Unequip()
    {
        if (!AllowEquipmentChange)
        {
            return false;
        }

        ApplyWeapon(null, forceRespawn: false, notify: true);
        return true;
    }

    public override EquipmentSnapshot CaptureSnapshot() => new(MainWeaponId);

    public override Weapon RestoreSnapshot(EquipmentSnapshot? snapshot)
    {
        snapshot?.Validate();
        if (snapshot is { OffHandWeapon: not WeaponId.None }
            || snapshot is { Helmet: not ArmorId.None }
            || snapshot is { Cuirass: not ArmorId.None }
            || snapshot is { Greaves: not ArmorId.None }
            || snapshot is { Boots: not ArmorId.None })
        {
            throw new InvalidOperationException("Humanoid off-hand or armor equipment cannot be restored into MainWeaponEquipment.");
        }

        WeaponId mainId = snapshot?.MainWeapon ?? WeaponId.None;
        WeaponDefinition? main = mainId == WeaponId.None ? null : WeaponCatalog.Get(mainId);
        if (main is { Position: not WeaponPosition.MAIN })
        {
            throw new InvalidOperationException($"Weapon '{main.Name}' ({main.Position}) cannot be restored into MainWeaponEquipment.");
        }

        ApplyWeapon(main, forceRespawn: true, notify: false);
        return ActiveWeapon;
    }

    protected override void ValidateSlots() => RequireWeaponSlot(MainWeapon, nameof(MainWeapon), WeaponPosition.MAIN);

    private void ApplyWeapon(WeaponDefinition? definition, bool forceRespawn, bool notify)
    {
        WeaponSlot mainSlot = RequireWeaponSlot(MainWeapon, nameof(MainWeapon), WeaponPosition.MAIN);
        WeaponLoadout nextLoadout = WeaponCatalog.ResolveLoadout(definition);

        EquippedWeapon? finalItem = null;
        EquippedWeapon? spawned = null;

        try
        {
            if (definition is not null)
            {
                if (!forceRespawn
                    && mainSlot.Item is { } existing
                    && ReferenceEquals(existing.Definition, definition))
                {
                    finalItem = existing;
                }
                else
                {
                    spawned = EquippedWeapon.Spawn(definition);
                    finalItem = spawned;
                }
            }

            EquippedWeapon? retired = mainSlot.Item is { } current && !ReferenceEquals(current, finalItem)
                ? current
                : null;
            mainSlot.Clear();

            if (finalItem is not null)
            {
                mainSlot.Mount(finalItem);
            }

            SetActiveLoadout(nextLoadout, notify);
            retired?.QueueFree();
        }
        finally
        {
            if (spawned is not null && spawned.GetParent() is null)
            {
                spawned.Free();
            }
        }
    }
}
