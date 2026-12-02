using Godot;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Optional ranged-weapon emitter binding a projectile scene and directional muzzle offsets.
/// </summary>
[Tool]
[GlobalClass]
public partial class ProjectileEmitterProfile : Resource
{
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
