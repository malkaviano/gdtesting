using Godot;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Equipment;

/// <summary>A pawn-owned weapon instance. Its simulation weapon is also used by the pawn's attack clock.</summary>
public partial class EquippedWeapon : Node
{
    public WeaponDefinition Definition { get; private set; } = null!;
    public Weapon Weapon { get; private set; } = null!;

    public static EquippedWeapon Spawn(WeaponDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        Weapon weapon = definition.CreateWeapon();
        var scene = GD.Load<PackedScene>(definition.ScenePath)
            ?? throw new InvalidOperationException($"Missing weapon scene '{definition.ScenePath}'.");
        var root = scene.Instantiate();
        if (root is not EquippedWeapon item)
        {
            root.Free();
            throw new InvalidOperationException($"Weapon scene '{definition.ScenePath}' requires an EquippedWeapon root.");
        }

        item.Definition = definition;
        item.Weapon = weapon;
        return item;
    }
}
