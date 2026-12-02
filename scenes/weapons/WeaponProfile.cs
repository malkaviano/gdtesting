using System.Linq;
using Godot;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Godot resource pairing editor-authored movesets and visuals with optional projectile emission.
/// </summary>
[Tool]
[GlobalClass]
public partial class WeaponProfile : Resource
{
    [Export]
    public WeaponKind Kind { get; set; } = WeaponKind.Unarmed;

    [Export(PropertyHint.Range, "0,10,0.01,or_greater,suffix:s")]
    public double CooldownSeconds { get; set; }

    [Export(PropertyHint.Range, "0,300,0.5,or_greater,suffix:px")]
    public float EngagementRange { get; set; }

    [Export]
    public SpriteFrames? Frames { get; set; }

    [Export]
    public AttackMoveProfile[] PrimaryMoves { get; set; } = [];

    [Export]
    public AttackMoveProfile[] SecondaryMoves { get; set; } = [];

    [Export]
    public ProjectileEmitterProfile? ProjectileEmitter { get; set; }

    public PackedScene? ProjectileScene => ProjectileEmitter?.ProjectileScene;

    /// <summary>
    /// Instantiates a <see cref="ConfiguredWeapon"/> from authored move profiles, falling back to <see cref="WeaponCatalog"/> when none are authored.
    /// </summary>
    public Weapon CreateWeapon()
    {
        if (PrimaryMoves.Length == 0 && SecondaryMoves.Length == 0 && Kind != WeaponKind.Unarmed)
        {
            return WeaponCatalog.Create(Kind);
        }

        AttackMove[] primary = PrimaryMoves
            .Where(move => move is not null)
            .Select(move => move.ToAttackMove())
            .ToArray();
        AttackMove[] secondary = SecondaryMoves
            .Where(move => move is not null)
            .Select(move => move.ToAttackMove())
            .ToArray();

        return new ConfiguredWeapon(Kind, CooldownSeconds, primary, secondary, EngagementRange);
    }

    /// <summary>
    /// Returns the local projectile spawn offset for <paramref name="facing"/> relative to the pawn pivot.
    /// </summary>
    public Vector2 GetMuzzleOffset(FacingDirection facing) =>
        ProjectileEmitter?.GetMuzzleOffset(facing) ?? Vector2.Zero;
}
