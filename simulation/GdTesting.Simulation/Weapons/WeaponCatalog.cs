namespace GdTesting.Simulation.Weapons;

/// <summary>
/// Instantiates concrete <see cref="Weapon"/> implementations from serialized <see cref="WeaponKind"/> keys.
/// </summary>
public static class WeaponCatalog
{
    /// <summary>
    /// Creates a concrete <see cref="Weapon"/> instance matching <paramref name="kind"/>.
    /// </summary>
    public static Weapon Create(WeaponKind kind) => kind switch
    {
        WeaponKind.Unarmed => new UnarmedWeapon(),
        WeaponKind.Longsword1H => new LongswordWeapon(),
        WeaponKind.Crossbow => new CrossbowWeapon(),
        WeaponKind.Greatsword2H => new GreatswordWeapon(),
        WeaponKind.BearClaws => new BearClawsWeapon(),
        WeaponKind.WolfBite => new WolfBiteWeapon(),
        WeaponKind.SpiderVenom => new SpiderVenomWeapon(),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unsupported weapon kind."),
    };
}
