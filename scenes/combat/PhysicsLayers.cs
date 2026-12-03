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

    public static uint AttackMaskFor(Faction attackerFaction) => attackerFaction switch
    {
        Faction.Player => EnemyHurtbox | Destroyable,
        Faction.Enemy => AllyHurtbox | Destroyable,
        _ => 0u,
    };
}
