using Godot;

namespace GdTesting.Scenes.Equipment;

[Tool]
public abstract partial class EquipmentSlot : Node
{
    [Export] public string DisplayName { get; set; } = "";
    [Export] public string SlotName { get; set; } = "";
}
