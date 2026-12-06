using GdTesting.Simulation.Equipment;

namespace GdTesting.Simulation.Weapons;

/// <summary>
/// Resolved combat moveset, slot definitions, and visual sprite path for a <c>(Main, Off)</c> pair.
/// </summary>
public sealed record WeaponLoadout(
    WeaponDefinition? Main,
    WeaponDefinition? Off,
    Weapon Weapon,
    string? SpriteFramesPath,
    ProjectileEmitterSpec? ProjectileEmitter,
    CardinalOffsets? CastTipOffsets)
{
    public static WeaponLoadout Empty { get; } = new(null, null, new UnarmedWeapon(), null, null, null);

    public WeaponId MainId => Main?.Id ?? WeaponId.None;
    public WeaponId OffId => Off?.Id ?? WeaponId.None;
    public bool IsEmpty => Main is null && Off is null;
    public bool IsTwoHanded => Main is { Position: WeaponPosition.BOTH };
}
