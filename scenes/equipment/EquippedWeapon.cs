using Godot;
using GdTesting.Scenes.Weapons;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Equipment;

/// <summary>A pawn-owned weapon instance. Its simulation weapon is also used by the pawn's attack clock.</summary>
public partial class EquippedWeapon : Node
{
    public WeaponDefinition Definition { get; private set; } = null!;
    public WeaponProfile Profile { get; private set; } = null!;
    public Weapon Weapon { get; private set; } = null!;

    public static EquippedWeapon Spawn(WeaponDefinition definition, WeaponProfile profile)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(profile);

        Weapon weapon = profile.CreateWeapon();
        var scene = GD.Load<PackedScene>(definition.Scene)
            ?? throw new InvalidOperationException($"Missing weapon scene '{definition.Scene}'.");
        var root = scene.Instantiate();
        if (root is not EquippedWeapon item)
        {
            root.Free();
            throw new InvalidOperationException($"Weapon scene '{definition.Scene}' requires an EquippedWeapon root.");
        }

        item.Definition = definition;
        item.Profile = profile;
        item.Weapon = weapon;
        return item;
    }
}
