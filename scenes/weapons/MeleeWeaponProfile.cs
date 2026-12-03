using Godot;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Specialized <see cref="WeaponProfile"/> for non-projectile weapons; individual effects validate their own dependencies.
/// </summary>
[Tool]
[GlobalClass]
public partial class MeleeWeaponProfile : ArmedWeaponProfile
{
}
