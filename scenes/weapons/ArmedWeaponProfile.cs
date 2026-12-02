using System.Collections.Generic;
using System.Linq;
using Godot;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Base <see cref="WeaponProfile"/> for weapons with authored cooldowns, engagement range, and attack moves.
/// </summary>
[Tool]
[GlobalClass]
public abstract partial class ArmedWeaponProfile : WeaponProfile
{
    [Export(PropertyHint.Range, "0,10,0.01,or_greater,suffix:s")]
    public double CooldownSeconds { get; set; }

    [Export(PropertyHint.Range, "0,300,0.5,or_greater,suffix:px")]
    public float EngagementRange { get; set; }

    [Export]
    public AttackMoveProfile[] PrimaryMoves { get; set; } = [];

    [Export]
    public AttackMoveProfile[] SecondaryMoves { get; set; } = [];

    /// <summary>
    /// Validates and instantiates a <see cref="ConfiguredWeapon"/> from the authored moves without falling back to defaults.
    /// </summary>
    public sealed override Weapon CreateWeapon()
    {
        if (Kind == WeaponKind.Unarmed)
        {
            throw new InvalidOperationException($"{GetType().Name} cannot use {WeaponKind.Unarmed}; use {nameof(UnarmedWeaponProfile)}.");
        }

        if (CooldownSeconds < 0.0)
        {
            throw new InvalidOperationException($"{GetType().Name} ({Kind}) requires non-negative {nameof(CooldownSeconds)}.");
        }

        if (EngagementRange < 0.0f)
        {
            throw new InvalidOperationException($"{GetType().Name} ({Kind}) requires non-negative {nameof(EngagementRange)}.");
        }

        AttackMoveProfile[] primaryProfiles = PrimaryMoves.Where(move => move is not null).ToArray();
        AttackMoveProfile[] secondaryProfiles = SecondaryMoves.Where(move => move is not null).ToArray();
        if (primaryProfiles.Length == 0 && secondaryProfiles.Length == 0)
        {
            throw new InvalidOperationException(
                $"{GetType().Name} ({Kind}) requires at least one authored primary or secondary move.");
        }

        ValidateProfile(primaryProfiles, secondaryProfiles);

        AttackMove[] primary = primaryProfiles.Select(move => move.ToAttackMove()).ToArray();
        AttackMove[] secondary = secondaryProfiles.Select(move => move.ToAttackMove()).ToArray();
        return new ConfiguredWeapon(Kind, CooldownSeconds, primary, secondary, EngagementRange);
    }

    internal (IReadOnlyList<AttackMove> Primary, IReadOnlyList<AttackMove> Secondary) BuildPreviewMoves() =>
        (
            PrimaryMoves.Where(move => move is not null).Select(move => move.ToAttackMove()).ToArray(),
            SecondaryMoves.Where(move => move is not null).Select(move => move.ToAttackMove()).ToArray());

    protected abstract void ValidateProfile(
        IReadOnlyList<AttackMoveProfile> primaryMoves,
        IReadOnlyList<AttackMoveProfile> secondaryMoves);
}
