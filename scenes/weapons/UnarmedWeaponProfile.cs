using Godot;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Specialized <see cref="WeaponProfile"/> representing an unarmed stance without moves, cooldowns, or emitters.
/// </summary>
[Tool]
[GlobalClass]
public partial class UnarmedWeaponProfile : WeaponProfile
{
    public override Weapon CreateWeapon()
    {
        if (Kind != WeaponKind.Unarmed)
        {
            throw new InvalidOperationException(
                $"{nameof(UnarmedWeaponProfile)} must use {WeaponKind.Unarmed}, found {Kind}.");
        }

        return new UnarmedWeapon();
    }
}
