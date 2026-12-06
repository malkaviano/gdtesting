namespace GdTesting.Simulation.Weapons;

/// <summary>
/// Translates <c>(Main, Off)</c> equipment combinations into combined <c>SpriteFrames</c> paths with explicit fallback.
/// </summary>
public static class WeaponSpriteCatalog
{
    public static IReadOnlyDictionary<(WeaponId Main, WeaponId Off), string> AllCombined { get; } =
        new Dictionary<(WeaponId Main, WeaponId Off), string>
        {
            [(WeaponId.Longsword, WeaponId.OakShield)] = "res://assets/sprites/character_1h_longsword_oak_shield_frames.tres",
            [(WeaponId.Longsword, WeaponId.KiteShield)] = "res://assets/sprites/character_1h_longsword_kite_shield_frames.tres",
            [(WeaponId.Longsword, WeaponId.Dagger)] = "res://assets/sprites/character_1h_longsword_dagger_frames.tres",
            [(WeaponId.Longsword, WeaponId.Shortsword)] = "res://assets/sprites/character_1h_longsword_shortsword_frames.tres",
            [(WeaponId.Axe, WeaponId.OakShield)] = "res://assets/sprites/character_1h_axe_oak_shield_frames.tres",
            [(WeaponId.Axe, WeaponId.KiteShield)] = "res://assets/sprites/character_1h_axe_kite_shield_frames.tres",
            [(WeaponId.Mace, WeaponId.OakShield)] = "res://assets/sprites/character_1h_mace_oak_shield_frames.tres",
            [(WeaponId.Mace, WeaponId.KiteShield)] = "res://assets/sprites/character_1h_mace_kite_shield_frames.tres",
        };

    /// <summary>
    /// Returns the combined sprite path for <paramref name="main"/> and <paramref name="off"/>, falling back to <paramref name="main"/>'s sprite (or <see langword="null"/> when main is empty).
    /// </summary>
    public static string? Resolve(WeaponId main, WeaponId off, string? fallbackMainSpritePath = null)
    {
        if (main == WeaponId.None)
        {
            return null;
        }

        if (off != WeaponId.None && AllCombined.TryGetValue((main, off), out string? combined))
        {
            return combined;
        }

        if (fallbackMainSpritePath is not null)
        {
            return fallbackMainSpritePath;
        }

        return WeaponCatalog.TryGet(main, out WeaponDefinition? mainDef) ? mainDef!.SpriteFramesPath : null;
    }
}
