using System.Linq;
using Godot;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Godot resource pairing editor-authored combat tuning with visual and projectile assets.
/// </summary>
[GlobalClass]
public partial class WeaponProfile : Resource
{
    [Export]
    public WeaponKind Kind { get; set; } = WeaponKind.Unarmed;

    [Export(PropertyHint.Range, "0,10,0.01,or_greater,suffix:s")]
    public double CooldownSeconds { get; set; }

    [Export]
    public AttackMoveProfile[] PrimaryMoves { get; set; } = [];

    [Export]
    public AttackMoveProfile[] SecondaryMoves { get; set; } = [];

    [ExportGroup("Visuals & Projectiles")]
    [Export]
    public SpriteFrames? Frames { get; set; }

    [Export]
    public PackedScene? ProjectileScene { get; set; }

    [Export]
    public Vector2 MuzzleDown { get; set; }

    [Export]
    public Vector2 MuzzleLeft { get; set; }

    [Export]
    public Vector2 MuzzleRight { get; set; }

    [Export]
    public Vector2 MuzzleUp { get; set; }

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

        return new ConfiguredWeapon(Kind, CooldownSeconds, primary, secondary);
    }

    /// <summary>
    /// Returns the local projectile spawn offset for <paramref name="facing"/> relative to the pawn pivot.
    /// </summary>
    public Vector2 GetMuzzleOffset(FacingDirection facing) => facing switch
    {
        FacingDirection.Down => MuzzleDown,
        FacingDirection.Left => MuzzleLeft,
        FacingDirection.Right => MuzzleRight,
        FacingDirection.Up => MuzzleUp,
        _ => throw new ArgumentOutOfRangeException(nameof(facing), facing, "Unsupported facing direction."),
    };
}
