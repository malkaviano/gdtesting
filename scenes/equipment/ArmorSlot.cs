using Godot;
using GdTesting.Simulation.Equipment;

namespace GdTesting.Scenes.Equipment;

[Tool]
[GlobalClass]
public partial class ArmorSlot : EquipmentSlot
{
    private ArmorPosition _position;
    private ArmorId _initialArmor = ArmorId.None;

    [Export]
    public ArmorPosition Position
    {
        get => _position;
        set
        {
            _position = value;
            NotifyConfigurationChanged();
        }
    }

    [Export]
    public ArmorId InitialArmor
    {
        get => _initialArmor;
        set
        {
            _initialArmor = value;
            NotifyConfigurationChanged();
        }
    }

    public EquippedArmor? Item { get; private set; }
    public bool IsEmpty => Item is null;

    public void Mount(EquippedArmor item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.GetParent() is null)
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
