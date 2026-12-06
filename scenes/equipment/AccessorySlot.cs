using Godot;

namespace GdTesting.Scenes.Equipment;

[Tool]
[GlobalClass]
public partial class AccessorySlot : EquipmentSlot
{
    [Export] public AccessoryPosition Position { get; set; }
}
