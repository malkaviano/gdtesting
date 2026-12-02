using Godot;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Projectile emitter firing along the shooter's cardinal facing from authored per-direction muzzle offsets.
/// </summary>
[Tool]
[GlobalClass]
public partial class CardinalMuzzleEmitter : ProjectileEmitterProfile
{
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

    public override (Vector2 SpawnPosition, System.Numerics.Vector2 Direction) ResolveLaunch(
        Node2D shooter,
        Vector2 bodyCenter,
        FacingDirection facing,
        System.Numerics.Vector2? aimDirection) =>
        (shooter.ToGlobal(GetMuzzleOffset(facing)), facing.ToUnitVector());

    public override Vector2 GetPreviewOffset(Vector2 localBodyCenter, FacingDirection facing) =>
        GetMuzzleOffset(facing);
}
