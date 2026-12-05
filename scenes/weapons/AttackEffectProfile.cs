using Godot;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Broad gameplay role of an authored effect profile used by weapon archetypes without naming concrete subclasses.
/// </summary>
internal enum AttackEffectCategory
{
    DirectMelee,
    DerivedArea,
    Projectile,
    CastRelease,
}

/// <summary>
/// Base editor resource for single-shot combat effects emitted at <see cref="TriggerTimeSeconds"/>.
/// </summary>
[Tool]
[GlobalClass]
public abstract partial class AttackEffectProfile : Resource
{
    [Export(PropertyHint.Range, "0,10,0.005,or_greater,suffix:s")]
    public double TriggerTimeSeconds { get; set; } = 0.20;

    [Export(PropertyHint.Range, "0,100,1,or_greater")]
    public int Damage { get; set; } = 1;

    [Export(PropertyHint.Range, "0,200,0.5,or_greater,suffix:px")]
    public float Knockback { get; set; }

    internal abstract AttackEffectCategory Category { get; }

    /// <summary>
    /// Validates effect parameters and any weapon capability requirements on <paramref name="owner"/>.
    /// </summary>
    public virtual void ValidateFor(ArmedWeaponProfile owner, AttackMoveProfile move)
    {
        if (TriggerTimeSeconds < 0.0 || TriggerTimeSeconds >= move.DurationSeconds)
        {
            throw new InvalidOperationException(
                $"{owner.GetType().Name} ({owner.Kind}) move '{move.AnimationPrefix}' {GetType().Name} requires {nameof(TriggerTimeSeconds)} in [0, {move.DurationSeconds}).");
        }

        if (Damage < 0)
        {
            throw new InvalidOperationException(
                $"{owner.GetType().Name} ({owner.Kind}) move '{move.AnimationPrefix}' {GetType().Name} requires non-negative {nameof(Damage)}.");
        }

        if (Knockback < 0.0f)
        {
            throw new InvalidOperationException(
                $"{owner.GetType().Name} ({owner.Kind}) move '{move.AnimationPrefix}' {GetType().Name} requires non-negative {nameof(Knockback)}.");
        }
    }

    /// <summary>
    /// Converts this authored resource into its immutable simulation <see cref="AttackEffect"/>.
    /// </summary>
    public abstract AttackEffect ToAttackEffect();
}
