using Godot;
using GdTesting.Simulation;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Godot resource pairing a concrete simulation <see cref="Weapon"/> with its visual and projectile assets.
/// </summary>
[GlobalClass]
public partial class WeaponProfile : Resource
{
    [Export]
    public WeaponKind Kind { get; set; } = WeaponKind.Unarmed;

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
    /// Instantiates the concrete simulation <see cref="Weapon"/> represented by this profile.
    /// </summary>
    public Weapon CreateWeapon() => WeaponCatalog.Create(Kind);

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
