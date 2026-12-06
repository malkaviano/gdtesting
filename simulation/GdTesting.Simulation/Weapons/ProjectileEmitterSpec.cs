using System.Numerics;

namespace GdTesting.Simulation.Weapons;

/// <summary>
/// Pawn-local pixel offsets indexed by cardinal <see cref="FacingDirection"/>.
/// </summary>
public readonly record struct CardinalOffsets(
    Vector2 Down,
    Vector2 Left,
    Vector2 Right,
    Vector2 Up)
{
    /// <summary>
    /// Returns the local offset matching <paramref name="facing"/>.
    /// </summary>
    public Vector2 For(FacingDirection facing) => facing switch
    {
        FacingDirection.Down => Down,
        FacingDirection.Left => Left,
        FacingDirection.Right => Right,
        FacingDirection.Up => Up,
        _ => throw new ArgumentOutOfRangeException(nameof(facing), facing, "Unsupported facing direction."),
    };
}

/// <summary>
/// Base ballistic emitter specification pairing a projectile scene path with spawn offset resolution.
/// </summary>
public abstract record ProjectileEmitterSpec
{
    public string ProjectileScenePath { get; }

    protected ProjectileEmitterSpec(string projectileScenePath)
    {
        if (string.IsNullOrWhiteSpace(projectileScenePath))
        {
            throw new ArgumentException("Projectile scene path cannot be empty.", nameof(projectileScenePath));
        }

        ProjectileScenePath = projectileScenePath;
    }

    /// <summary>
    /// Computes the pawn-local preview offset used by debug/editor gizmos for <paramref name="facing"/>.
    /// </summary>
    public abstract Vector2 GetPreviewOffset(Vector2 localBodyCenter, FacingDirection facing);
}

/// <summary>
/// Projectile emitter firing along the shooter's cardinal facing from explicit per-direction muzzle offsets.
/// </summary>
public sealed record CardinalMuzzleEmitterSpec : ProjectileEmitterSpec
{
    public CardinalOffsets Muzzles { get; }

    public CardinalMuzzleEmitterSpec(string projectileScenePath, CardinalOffsets muzzles)
        : base(projectileScenePath)
    {
        Muzzles = muzzles;
    }

    /// <summary>
    /// Returns the local muzzle offset relative to the pawn pivot for <paramref name="facing"/>.
    /// </summary>
    public Vector2 GetMuzzleOffset(FacingDirection facing) => Muzzles.For(facing);

    public override Vector2 GetPreviewOffset(Vector2 localBodyCenter, FacingDirection facing) =>
        Muzzles.For(facing);
}

/// <summary>
/// Omnidirectional projectile emitter spawning at a fixed scalar radius from body center along the aim vector.
/// </summary>
public sealed record RadialProjectileEmitterSpec : ProjectileEmitterSpec
{
    public float SpawnDistance { get; }

    public RadialProjectileEmitterSpec(string projectileScenePath, float spawnDistance)
        : base(projectileScenePath)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(spawnDistance);
        SpawnDistance = spawnDistance;
    }

    /// <summary>
    /// Resolves the body-center spawn offset and normalized world travel direction from <paramref name="aimDirection"/> or <paramref name="facing"/>.
    /// </summary>
    public (Vector2 Offset, Vector2 Direction) ResolveLaunch(FacingDirection facing, Vector2? aimDirection)
    {
        Vector2 direction = aimDirection is { } aim && aim != Vector2.Zero
            ? Vector2.Normalize(aim)
            : facing.ToUnitVector();
        return (direction * SpawnDistance, direction);
    }

    public override Vector2 GetPreviewOffset(Vector2 localBodyCenter, FacingDirection facing) =>
        localBodyCenter + facing.ToUnitVector() * SpawnDistance;
}
