using Xunit;

namespace GdTesting.Simulation.Tests;

public sealed class ValueGeneratorTests
{
    [Fact]
    public void StatelessUuidGenerationSupportsUnseededAndDeterministicSeeds()
    {
        Guid a = ValueGenerator.NewUuid();
        Guid b = ValueGenerator.NewUuid();
        Assert.NotEqual(Guid.Empty, a);
        Assert.NotEqual(Guid.Empty, b);
        Assert.NotEqual(a, b);

        Guid seeded1 = ValueGenerator.NewUuid(seed: 1337);
        Guid seeded2 = ValueGenerator.NewUuid(seed: 1337);
        Guid differentSeed = ValueGenerator.NewUuid(seed: 1338);
        Assert.NotEqual(Guid.Empty, seeded1);
        Assert.Equal(seeded1, seeded2);
        Assert.NotEqual(seeded1, differentSeed);

        byte[] uuidBytes = seeded1.ToByteArray(bigEndian: true);
        Assert.Equal(4, seeded1.Version);
        Assert.Equal(0x40, uuidBytes[6] & 0xF0);
        Assert.Equal(0x80, uuidBytes[8] & 0xC0);
    }

    [Fact]
    public void StatelessRandomIntRespectsBoundsAndSeedDeterminism()
    {
        for (int i = 0; i < 32; i++)
        {
            int nonNegative = ValueGenerator.NextInt(0, 10);
            Assert.InRange(nonNegative, 0, 9);

            int negativeToPositive = ValueGenerator.NextInt(-5, 6);
            Assert.InRange(negativeToPositive, -5, 5);

            int tightRange = ValueGenerator.NextInt(0, 1);
            Assert.Equal(0, tightRange);
        }

        int seededA = ValueGenerator.NextInt(10, 50, seed: 42);
        int seededB = ValueGenerator.NextInt(10, 50, seed: 42);
        int seededNegative = ValueGenerator.NextInt(-20, -10, seed: 42);
        Assert.Equal(seededA, seededB);
        Assert.InRange(seededA, 10, 49);
        Assert.InRange(seededNegative, -20, -11);

        Assert.Throws<ArgumentOutOfRangeException>(() => ValueGenerator.NextInt(5, 5));
        Assert.Throws<ArgumentOutOfRangeException>(() => ValueGenerator.NextInt(6, 5));
        Assert.Throws<ArgumentOutOfRangeException>(() => ValueGenerator.NextInt(5, 5, seed: 42));
    }

    [Fact]
    public void StatelessRandomFloatRespectsBoundsAndSeedDeterminism()
    {
        for (int i = 0; i < 32; i++)
        {
            float unitFloat = ValueGenerator.NextFloat();
            Assert.True(unitFloat is >= 0.0f and < 1.0f);

            float rangedFloat = ValueGenerator.NextFloat(2.5f, 7.5f);
            Assert.True(rangedFloat is >= 2.5f and < 7.5f);

            float negativeFloat = ValueGenerator.NextFloat(-8.5f, -2.5f);
            Assert.True(negativeFloat is >= -8.5f and < -2.5f);
        }

        float next = MathF.BitIncrement(1.0f);
        float tightFloat = ValueGenerator.NextFloat(1.0f, next, seed: 99);
        Assert.True(tightFloat >= 1.0f && tightFloat < next);

        float seededUnitA = ValueGenerator.NextFloat(seed: 42);
        float seededUnitB = ValueGenerator.NextFloat(seed: 42);
        Assert.Equal(seededUnitA, seededUnitB);
        Assert.True(seededUnitA is >= 0.0f and < 1.0f);

        float seededRangeA = ValueGenerator.NextFloat(0.5f, 9.5f, seed: 42);
        float seededRangeB = ValueGenerator.NextFloat(0.5f, 9.5f, seed: 42);
        Assert.Equal(seededRangeA, seededRangeB);
        Assert.True(seededRangeA is >= 0.5f and < 9.5f);

        Assert.Throws<ArgumentOutOfRangeException>(() => ValueGenerator.NextFloat(3.0f, 3.0f));
        Assert.Throws<ArgumentOutOfRangeException>(() => ValueGenerator.NextFloat(4.0f, 3.0f, seed: 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ValueGenerator.NextFloat(float.NaN, 1.0f));
        Assert.Throws<ArgumentOutOfRangeException>(() => ValueGenerator.NextFloat(0.0f, float.PositiveInfinity));
        Assert.Throws<ArgumentOutOfRangeException>(() => ValueGenerator.NextFloat(float.NegativeInfinity, 1.0f));
    }
}
