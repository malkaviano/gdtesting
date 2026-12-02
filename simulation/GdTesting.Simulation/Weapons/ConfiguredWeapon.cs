using GdTesting.Simulation.Combat;

namespace GdTesting.Simulation.Weapons;

/// <summary>
/// Data-driven <see cref="Weapon"/> constructed from serialized or editor-authored move lists and cooldowns.
/// </summary>
public sealed class ConfiguredWeapon : Weapon
{
    private readonly IReadOnlyList<AttackMove> _primaryMoves;
    private readonly IReadOnlyList<AttackMove> _secondaryMoves;

    /// <summary>
    /// Initializes a configurable weapon with explicit cooldown and primary/secondary move pools.
    /// </summary>
    public ConfiguredWeapon(
        WeaponKind kind,
        double cooldownSeconds,
        IReadOnlyList<AttackMove>? primaryMoves = null,
        IReadOnlyList<AttackMove>? secondaryMoves = null,
        float engagementRange = 0.0f)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cooldownSeconds);
        ArgumentOutOfRangeException.ThrowIfNegative(engagementRange);

        Kind = kind;
        CooldownSeconds = cooldownSeconds;
        EngagementRange = engagementRange;
        _primaryMoves = primaryMoves is null ? [] : primaryMoves.ToArray();
        _secondaryMoves = secondaryMoves is null ? [] : secondaryMoves.ToArray();
    }

    public override WeaponKind Kind { get; }
    public override AttackMove? PrimaryAttack => _primaryMoves.Count > 0 ? _primaryMoves[0] : null;
    public override AttackMove? SecondaryAttack => _secondaryMoves.Count > 0 ? _secondaryMoves[0] : null;
    public override double CooldownSeconds { get; }
    public override float EngagementRange { get; }

    public override IReadOnlyList<AttackMove> GetPrimaryMoves() => _primaryMoves;
    public override IReadOnlyList<AttackMove> GetSecondaryMoves() => _secondaryMoves;

    /// <summary>
    /// Resolves the move for <paramref name="input"/>, randomly picking when multiple moves are configured.
    /// </summary>
    public override AttackMove? ResolveAttack(AttackInput input, Func<int, int>? randomIndex)
    {
        IReadOnlyList<AttackMove> pool = input switch
        {
            AttackInput.Primary => _primaryMoves,
            AttackInput.Secondary => _secondaryMoves,
            _ => [],
        };

        if (pool.Count == 0)
        {
            return null;
        }

        if (pool.Count == 1 || randomIndex is null)
        {
            return pool[0];
        }

        int raw = randomIndex(pool.Count);
        int index = ((raw % pool.Count) + pool.Count) % pool.Count;
        return pool[index];
    }
}
