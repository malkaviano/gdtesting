using Godot;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Base Godot resource pairing a <see cref="WeaponKind"/> and its <see cref="SpriteFrames"/>.
/// </summary>
[Tool]
[GlobalClass]
public abstract partial class WeaponProfile : Resource
{
    [Export]
    public Json? EquipmentDefinition { get; set; }

    [Export]
    public WeaponKind Kind { get; set; } = WeaponKind.Unarmed;

    [Export]
    public SpriteFrames? Frames { get; set; }

    /// <summary>
    /// Instantiates and validates the runtime simulation <see cref="Weapon"/> represented by this profile.
    /// </summary>
    public abstract Weapon CreateWeapon();
}
