using Godot;
using GdTesting.Simulation.Equipment;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Equipment;

[Tool]
[GlobalClass]
public partial class WeaponSlot : EquipmentSlot
{
    private WeaponPosition _position;
    private WeaponId _initialWeapon = WeaponId.None;

    [Export]
    public WeaponPosition Position
    {
        get => _position;
        set
        {
            _position = value;
            NotifyConfigurationChanged();
        }
    }

    [Export]
    public WeaponId InitialWeapon
    {
        get => _initialWeapon;
        set
        {
            _initialWeapon = value;
            NotifyConfigurationChanged();
        }
    }

    public EquippedWeapon? Item { get; private set; }
    public bool IsEmpty => Item is null;

    public void Mount(EquippedWeapon item, bool addChild = true)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (addChild && item.GetParent() is null)
        {
            AddChild(item);
        }

        Item = item;
    }

    public void Clear() => Item = null;

    private void NotifyConfigurationChanged()
    {
        if (Engine.IsEditorHint() && IsInsideTree())
        {
            UpdateConfigurationWarnings();
            GetParentOrNull<EquipmentManager>()?.UpdateConfigurationWarnings();
        }
    }
}
