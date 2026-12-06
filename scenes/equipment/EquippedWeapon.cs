using Godot;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Equipment;

/// <summary>A pawn-owned equipped item node hosted inside one or both weapon slots.</summary>
public partial class EquippedWeapon : Node
{
    public WeaponDefinition Definition { get; private set; } = null!;

    public static EquippedWeapon Spawn(WeaponDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        var scene = GD.Load<PackedScene>(definition.ScenePath)
            ?? throw new InvalidOperationException($"Missing weapon scene '{definition.ScenePath}'.");
        var root = scene.Instantiate();
        if (root is not EquippedWeapon item)
        {
            root.Free();
            throw new InvalidOperationException($"Weapon scene '{definition.ScenePath}' requires an EquippedWeapon root.");
        }

        item.Definition = definition;
        return item;
    }
}
