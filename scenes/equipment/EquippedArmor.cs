using Godot;
using GdTesting.Simulation.Equipment;

namespace GdTesting.Scenes.Equipment;

/// <summary>A pawn-owned equipped armor piece node hosted inside an <see cref="ArmorSlot"/>.</summary>
public partial class EquippedArmor : Node
{
    public ArmorDefinition Definition { get; private set; } = null!;

    public static EquippedArmor Create(ArmorDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return new EquippedArmor
        {
            Name = definition.Id.ToString(),
            Definition = definition,
        };
    }
}
