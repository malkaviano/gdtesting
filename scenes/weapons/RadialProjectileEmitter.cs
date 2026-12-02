using Godot;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Omnidirectional projectile emitter spawning at an explicit scalar radius from the pawn body center along the aim vector.
/// </summary>
[Tool]
[GlobalClass]
public partial class RadialProjectileEmitter : ProjectileEmitterProfile
{
    [Export(PropertyHint.Range, "0,128,0.5,or_greater,suffix:px")]
    public float SpawnDistance { get; set; } = 11.0f;

    public override void Validate()
    {
        base.Validate();
        if (SpawnDistance < 0.0f)
        {
            throw new InvalidOperationException($"{nameof(RadialProjectileEmitter)} requires a non-negative {nameof(SpawnDistance)}.");
        }
    }

    public override (Vector2 SpawnPosition, System.Numerics.Vector2 Direction) ResolveLaunch(
        Node2D shooter,
        Vector2 bodyCenter,
        FacingDirection facing,
        System.Numerics.Vector2? aimDirection)
    {
        System.Numerics.Vector2 direction = aimDirection is { } aim && aim != System.Numerics.Vector2.Zero
            ? System.Numerics.Vector2.Normalize(aim)
            : facing.ToUnitVector();
        Vector2 spawnPosition = bodyCenter + new Vector2(direction.X, direction.Y) * SpawnDistance;
        return (spawnPosition, direction);
    }

    public override Vector2 GetPreviewOffset(Vector2 localBodyCenter, FacingDirection facing)
    {
        System.Numerics.Vector2 direction = facing.ToUnitVector();
        return localBodyCenter + new Vector2(direction.X, direction.Y) * SpawnDistance;
    }
}
