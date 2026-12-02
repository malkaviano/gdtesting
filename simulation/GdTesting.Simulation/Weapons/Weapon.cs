using GdTesting.Simulation.Combat;

namespace GdTesting.Simulation.Weapons;

/// <summary>
/// Base combat archetype defining the moveset available to any wielding pawn.
/// </summary>
public abstract class Weapon
{
    public abstract WeaponKind Kind { get; }
    public abstract AttackMove? PrimaryAttack { get; }
    public virtual AttackMove? SecondaryAttack => null;

    /// <summary>
    /// Post-attack recovery cooldown in seconds before the weapon can start another attack.
    /// </summary>
    public abstract double CooldownSeconds { get; }

    /// <summary>
    /// Preferred surface-to-surface distance in pixels at which AI stops chasing and engages with this weapon.
    /// </summary>
    public abstract float EngagementRange { get; }

    public bool CanAttack => PrimaryAttack is not null || SecondaryAttack is not null;

    /// <summary>
    /// Returns all moves available to primary attack input for UI or debug inspection.
    /// </summary>
    public virtual IReadOnlyList<AttackMove> GetPrimaryMoves() => PrimaryAttack is { } move ? [move] : [];

    /// <summary>
    /// Returns all moves available to secondary attack input for UI or debug inspection.
    /// </summary>
    public virtual IReadOnlyList<AttackMove> GetSecondaryMoves() => SecondaryAttack is { } move ? [move] : [];

    /// <summary>
    /// Resolves the <see cref="AttackMove"/> mapped to <paramref name="input"/>, if supported.
    /// </summary>
    public AttackMove? ResolveAttack(AttackInput input) => ResolveAttack(input, null);

    /// <summary>
    /// Resolves the <see cref="AttackMove"/> mapped to <paramref name="input"/> using an optional RNG selector.
    /// </summary>
    public virtual AttackMove? ResolveAttack(AttackInput input, Func<int, int>? randomIndex) => input switch
    {
        AttackInput.Primary => PrimaryAttack,
        AttackInput.Secondary => SecondaryAttack,
        _ => null,
    };
}
