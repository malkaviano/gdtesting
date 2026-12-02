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
    public bool CanAttack => PrimaryAttack is not null || SecondaryAttack is not null;

    /// <summary>
    /// Resolves the <see cref="AttackMove"/> mapped to <paramref name="input"/>, if supported.
    /// </summary>
    public AttackMove? ResolveAttack(AttackInput input) => input switch
    {
        AttackInput.Primary => PrimaryAttack,
        AttackInput.Secondary => SecondaryAttack,
        _ => null,
    };
}
