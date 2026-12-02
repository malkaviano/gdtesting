namespace GdTesting.Simulation;

/// <summary>
/// Combat allegiance used to determine hostility and collision masks.
/// </summary>
public enum Faction
{
    Player = 0,
    Enemy = 1,
    Neutral = 2,
}

/// <summary>
/// Helpers for <see cref="Faction"/>.
/// </summary>
public static class FactionExtensions
{
    /// <summary>
    /// Returns whether two factions treat each other as combat hostiles.
    /// </summary>
    public static bool IsHostileTo(this Faction self, Faction other) =>
        self != Faction.Neutral && other != Faction.Neutral && self != other;
}
