using GdTesting.Simulation;

namespace GdTesting.Scenes.Combat;

/// <summary>
/// Central physics layer bitmasks and faction-to-mask mappings.
/// </summary>
public static class PhysicsLayers
{
    public const uint Static = 1u << 0;
    public const uint Destroyable = 1u << 1;
    public const uint AllyBody = 1u << 2;
    public const uint EnemyBody = 1u << 3;
    public const uint AllyHurtbox = 1u << 4;
    public const uint EnemyHurtbox = 1u << 5;
    public const uint NeutralBody = 1u << 6;

    public static uint AttackMaskFor(Faction attackerFaction) => attackerFaction switch
    {
        Faction.Ally => EnemyHurtbox | Destroyable,
        Faction.Enemy => AllyHurtbox | Destroyable,
        _ => 0u,
    };

    /// <summary>
    /// Body layer an observer monitors to notice hostile pawns.
    /// Enemies watch <see cref="AllyBody"/> and allies watch <see cref="EnemyBody"/>.
    /// </summary>
    public static uint HostileBodyMaskFor(Faction observerFaction) => observerFaction switch
    {
        Faction.Ally => EnemyBody,
        Faction.Enemy => AllyBody,
        _ => 0u,
    };
}
