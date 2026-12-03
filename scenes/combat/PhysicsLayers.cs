using GdTesting.Simulation;

namespace GdTesting.Scenes.Combat;

/// <summary>
/// Central physics layer bitmasks and faction-to-mask mappings.
/// </summary>
public static class PhysicsLayers
{
    public const uint Player = 1u << 0;
    public const uint Enemy = 1u << 1;
    public const uint Destructible = 1u << 2;

    /// <summary>
    /// Returns the collision layer bit owned by pawns belonging to <paramref name="faction"/>.
    /// </summary>
    public static uint ForFaction(Faction faction) => faction switch
    {
        Faction.Player => Player,
        Faction.Enemy => Enemy,
        _ => 0u,
    };

    /// <summary>
    /// Returns the collision mask of hostile targets for <paramref name="attackerFaction"/>.
    /// </summary>
    public static uint HostileMaskFor(Faction attackerFaction) => attackerFaction switch
    {
        Faction.Player => Enemy,
        Faction.Enemy => Player,
        _ => 0u,
    };

    public static uint AttackMaskFor(Faction attackerFaction) =>
        attackerFaction is Faction.Player or Faction.Enemy ? HostileMaskFor(attackerFaction) | Destructible : 0u;
}
