namespace GdTesting.Simulation;

/// <summary>
/// Stateless generator providing UUIDs, random integers, and random floats with optional deterministic seeding.
/// </summary>
public static class ValueGenerator
{
    /// <summary>
    /// Generates an RFC 4122 version-4 UUID, deriving it deterministically when <paramref name="seed"/> is provided.
    /// </summary>
    public static Guid NewUuid(int? seed = null)
    {
        if (seed is not { } explicitSeed)
        {
            return Guid.NewGuid();
        }

        Span<byte> bytes = stackalloc byte[16];
        new Random(explicitSeed).NextBytes(bytes);
        bytes[6] = (byte)((bytes[6] & 0x0F) | 0x40);
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80);
        return new Guid(bytes, bigEndian: true);
    }

    /// <summary>
    /// Generates a random integer in [<paramref name="minInclusive"/>, <paramref name="maxExclusive"/>),
    /// deriving it deterministically when <paramref name="seed"/> is provided.
    /// </summary>
    public static int NextInt(int minInclusive, int maxExclusive, int? seed = null)
    {
        if (minInclusive >= maxExclusive)
        {
            throw new ArgumentOutOfRangeException(
                nameof(minInclusive),
                $"Lower bound ({minInclusive}) must be less than upper bound ({maxExclusive}).");
        }

        return ResolveRandom(seed).Next(minInclusive, maxExclusive);
    }

    /// <summary>
    /// Generates a random single-precision float in [0.0f, 1.0f),
    /// deriving it deterministically when <paramref name="seed"/> is provided.
    /// </summary>
    public static float NextFloat(int? seed = null) => ResolveRandom(seed).NextSingle();

    /// <summary>
    /// Generates a random single-precision float in [<paramref name="minInclusive"/>, <paramref name="maxExclusive"/>),
    /// deriving it deterministically when <paramref name="seed"/> is provided.
    /// </summary>
    public static float NextFloat(float minInclusive, float maxExclusive, int? seed = null)
    {
        if (!float.IsFinite(minInclusive))
        {
            throw new ArgumentOutOfRangeException(nameof(minInclusive), minInclusive, "Lower bound must be finite.");
        }

        if (!float.IsFinite(maxExclusive))
        {
            throw new ArgumentOutOfRangeException(nameof(maxExclusive), maxExclusive, "Upper bound must be finite.");
        }

        if (minInclusive >= maxExclusive)
        {
            throw new ArgumentOutOfRangeException(
                nameof(minInclusive),
                $"Lower bound ({minInclusive}) must be less than upper bound ({maxExclusive}).");
        }

        double span = (double)maxExclusive - minInclusive;
        float scaled = (float)(minInclusive + ResolveRandom(seed).NextSingle() * span);
        return scaled >= maxExclusive ? MathF.BitDecrement(maxExclusive) : scaled;
    }

    private static Random ResolveRandom(int? seed) =>
        seed is { } explicitSeed ? new Random(explicitSeed) : Random.Shared;
}
