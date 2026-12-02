using Godot;
using GdTesting.Scenes.Projectiles;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;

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
    /// Launches a projectile into the shooter's world using the authored muzzle or a locked aim direction.
    /// </summary>
    public void Fire(
        Node2D shooter,
        Vector2 bodyCenter,
        FacingDirection facing,
        System.Numerics.Vector2? aimDirection,
        ProjectileSpec spec,
        uint targetMask)
    {
        if (ProjectileScene is null)
        {
            return;
        }

        var direction = facing.ToUnitVector();
        Vector2 muzzle = shooter.ToGlobal(GetMuzzleOffset(facing));
        if (aimDirection is { } aim && aim != System.Numerics.Vector2.Zero)
        {
            direction = aim;
            muzzle = bodyCenter + new Vector2(aim.X, aim.Y) * muzzle.DistanceTo(bodyCenter);
        }

        var projectile = ProjectileScene.Instantiate<Projectile>();
        projectile.Launch(direction, facing, spec, targetMask, shooter);
        shooter.AddSibling(projectile);
        projectile.GlobalPosition = muzzle;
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
