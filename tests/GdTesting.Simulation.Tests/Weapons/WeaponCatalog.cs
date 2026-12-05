using GdTesting.Simulation.Weapons;
using GdTesting.Simulation.Combat;

namespace GdTesting.Simulation.Tests.Weapons;

/// <summary>
/// Test-fixture factory instantiating preset <see cref="Weapon"/> implementations from <see cref="WeaponKind"/> keys.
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
        WeaponKind.ZombieBite => new ZombieBiteWeapon(),
        WeaponKind.SkeletonAxe => new SkeletonAxeWeapon(),
        WeaponKind.WerewolfClaws => new WerewolfClawsWeapon(),
        WeaponKind.MageStaff => new ConfiguredWeapon(kind, 2.3,
            [new AttackMove("cast", 6.2 / 9, AttackMotion.None, new CastReleaseEffect(2.8 / 9))],
            engagementRange: 96),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unsupported weapon kind."),
    };
}
