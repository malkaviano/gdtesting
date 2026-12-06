using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Projectiles;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Resolves launch geometry and spawns projectile scenes from pure <see cref="ProjectileEmitterSpec"/> definitions.
/// </summary>
public static class ProjectileLauncher
{
    /// <summary>
    /// Computes world-space spawn position and normalized travel direction for <paramref name="emitter"/>.
    /// </summary>
    public static (Vector2 SpawnPosition, System.Numerics.Vector2 Direction) ResolveLaunch(
        ProjectileEmitterSpec emitter,
        Node2D shooter,
        Vector2 bodyCenter,
        FacingDirection facing,
        System.Numerics.Vector2? aimDirection)
    {
        ArgumentNullException.ThrowIfNull(emitter);
        ArgumentNullException.ThrowIfNull(shooter);

        return emitter switch
        {
            CardinalMuzzleEmitterSpec cardinal => (
                shooter.ToGlobal(ToGodotVector(cardinal.GetMuzzleOffset(facing))),
                facing.ToUnitVector()),
            RadialProjectileEmitterSpec radial => ResolveRadialLaunch(radial, bodyCenter, facing, aimDirection),
            _ => throw new NotSupportedException($"Unsupported emitter type '{emitter.GetType().Name}'."),
        };
    }

    /// <summary>
    /// Computes the pawn-local gizmo preview point for <paramref name="emitter"/>.
    /// </summary>
    public static Vector2 GetPreviewOffset(ProjectileEmitterSpec emitter, Vector2 localBodyCenter, FacingDirection facing)
    {
        ArgumentNullException.ThrowIfNull(emitter);
        System.Numerics.Vector2 local = emitter.GetPreviewOffset(
            new System.Numerics.Vector2(localBodyCenter.X, localBodyCenter.Y),
            facing);
        return ToGodotVector(local);
    }

    /// <summary>
    /// Loads the configured projectile scene and launches an instance into the shooter's world.
    /// </summary>
    public static void Fire(
        ProjectileEmitterSpec emitter,
        Pawn shooter,
        Vector2 bodyCenter,
        FacingDirection facing,
        System.Numerics.Vector2? aimDirection,
        ProjectileSpec spec,
        uint targetMask)
    {
        ArgumentNullException.ThrowIfNull(emitter);
        PackedScene projectileScene = GD.Load<PackedScene>(emitter.ProjectileScenePath)
            ?? throw new InvalidOperationException($"Missing projectile scene '{emitter.ProjectileScenePath}'.");
        Fire(emitter, projectileScene, shooter, bodyCenter, facing, aimDirection, spec, targetMask);
    }

    /// <summary>
    /// Instantiates <paramref name="projectileScene"/> and launches it using <paramref name="emitter"/> geometry.
    /// </summary>
    public static void Fire(
        ProjectileEmitterSpec emitter,
        PackedScene projectileScene,
        Pawn shooter,
        Vector2 bodyCenter,
        FacingDirection facing,
        System.Numerics.Vector2? aimDirection,
        ProjectileSpec spec,
        uint targetMask)
    {
        ArgumentNullException.ThrowIfNull(emitter);
        ArgumentNullException.ThrowIfNull(projectileScene);
        ArgumentNullException.ThrowIfNull(shooter);

        (Vector2 spawnPosition, System.Numerics.Vector2 direction) =
            ResolveLaunch(emitter, shooter, bodyCenter, facing, aimDirection);

        var projectile = projectileScene.Instantiate<Projectile>();
        shooter.AddSibling(projectile);
        projectile.GlobalPosition = spawnPosition;
        projectile.Launch(direction, facing, spec, targetMask, shooter);
    }

    private static (Vector2 SpawnPosition, System.Numerics.Vector2 Direction) ResolveRadialLaunch(
        RadialProjectileEmitterSpec radial,
        Vector2 bodyCenter,
        FacingDirection facing,
        System.Numerics.Vector2? aimDirection)
    {
        (System.Numerics.Vector2 offset, System.Numerics.Vector2 direction) = radial.ResolveLaunch(facing, aimDirection);
        return (bodyCenter + ToGodotVector(offset), direction);
    }

    private static Vector2 ToGodotVector(System.Numerics.Vector2 value) => new(value.X, value.Y);
}
