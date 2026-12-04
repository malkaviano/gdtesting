using Godot;
using GdTesting.Scenes.Projectiles;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Base resource binding a projectile scene and spawn resolution strategy for ranged weapons.
/// </summary>
[Tool]
[GlobalClass]
public abstract partial class ProjectileEmitterProfile : Resource
{
    [Export]
    public PackedScene? ProjectileScene { get; set; }

    /// <summary>
    /// Validates that this emitter is properly configured before firing.
    /// </summary>
    public virtual void Validate()
    {
        if (ProjectileScene is null)
        {
            throw new InvalidOperationException($"{GetType().Name} requires a configured {nameof(ProjectileScene)}.");
        }
    }

    /// <summary>
    /// Computes the world-space spawn position and world-space travel unit direction for a fired projectile.
    /// </summary>
    public abstract (Vector2 SpawnPosition, System.Numerics.Vector2 Direction) ResolveLaunch(
        Node2D shooter,
        Vector2 bodyCenter,
        FacingDirection facing,
        System.Numerics.Vector2? aimDirection);

    /// <summary>
    /// Returns the local-space preview point used by editor/debug gizmos for <paramref name="facing"/>.
    /// </summary>
    public abstract Vector2 GetPreviewOffset(Vector2 localBodyCenter, FacingDirection facing);

    /// <summary>
    /// Validates and instantiates a projectile into the shooter's world.
    /// </summary>
    public void Fire(
        Node2D shooter,
        Vector2 bodyCenter,
        FacingDirection facing,
        System.Numerics.Vector2? aimDirection,
        ProjectileSpec spec,
        uint targetMask)
    {
        Validate();
        (Vector2 spawnPosition, System.Numerics.Vector2 direction) =
            ResolveLaunch(shooter, bodyCenter, facing, aimDirection);

        var projectile = ProjectileScene!.Instantiate<Projectile>();
        shooter.AddSibling(projectile);
        projectile.GlobalPosition = spawnPosition;
        projectile.Launch(direction, facing, spec, targetMask, shooter);
    }
}
