namespace GdTesting.Simulation;

/// <summary>
/// Active weapon stance carried by the player character.
/// </summary>
public enum WeaponStance
{
    Unarmed,
    Longsword1H,
    Crossbow,
    Greatsword2H,
}

/// <summary>
/// Helpers for <see cref="WeaponStance"/>.
/// </summary>
public static class WeaponStanceExtensions
{
    /// <summary>
    /// Returns whether the stance carries an attack-capable weapon.
    /// </summary>
    public static bool HasWeapon(this WeaponStance stance) => stance != WeaponStance.Unarmed;
}
