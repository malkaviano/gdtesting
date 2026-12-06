using Godot;
using GdTesting.Simulation.Equipment;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Equipment;

[Tool]
[GlobalClass]
public partial class WeaponSlot : EquipmentSlot
{
    private WeaponId _initialWeapon = WeaponId.None;

    [Export] public WeaponPosition Position { get; set; }

    [Export]
    public WeaponId InitialWeapon
    {
        get => _initialWeapon;
        set
        {
            _initialWeapon = value;
            if (Engine.IsEditorHint() && IsInsideTree())
            {
                UpdateConfigurationWarnings();
                GetParentOrNull<EquipmentManager>()?.UpdateConfigurationWarnings();
            }
        }
    }

    public EquippedWeapon? Item { get; private set; }
    public bool IsEmpty => Item is null;

    public void SetItem(EquippedWeapon item)
    {
        ArgumentNullException.ThrowIfNull(item);
        Item = item;
    }

    public void Clear() => Item = null;
}
