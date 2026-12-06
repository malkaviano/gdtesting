using Godot;
using GdTesting.Simulation.Equipment;

namespace GdTesting.Scenes.Equipment;

[Tool]
[GlobalClass]
public partial class ArmorSlot : EquipmentSlot
{
    [Export] public ArmorPosition Position { get; set; }
}
