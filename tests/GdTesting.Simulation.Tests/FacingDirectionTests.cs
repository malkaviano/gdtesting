using System.Numerics;
using GdTesting.Simulation;
using Xunit;

namespace GdTesting.Simulation.Tests;

public sealed class FacingDirectionTests
{
    [Theory]
    [InlineData(1.0f, 0.0f, FacingDirection.Right, "right")]
    [InlineData(-1.0f, 0.0f, FacingDirection.Left, "left")]
    [InlineData(0.0f, 1.0f, FacingDirection.Down, "down")]
    [InlineData(0.0f, -1.0f, FacingDirection.Up, "up")]
    [InlineData(0.8f, 0.4f, FacingDirection.Right, "right")]
    [InlineData(0.5f, 0.5f, FacingDirection.Down, "down")]
    [InlineData(0.0f, 0.0f, FacingDirection.Down, "down")]
    public void FromVectorResolvesCardinalFacingAndSuffix(
        float x,
        float y,
        FacingDirection expectedFacing,
        string expectedSuffix)
    {
        FacingDirection actual = FacingDirectionExtensions.FromVector(new Vector2(x, y));

        Assert.Equal(expectedFacing, actual);
        Assert.Equal(expectedSuffix, actual.ToAnimationSuffix());
    }

    [Theory]
    [InlineData(FacingDirection.Down, 0.0f, 1.0f)]
    [InlineData(FacingDirection.Left, -1.0f, 0.0f)]
    [InlineData(FacingDirection.Right, 1.0f, 0.0f)]
    [InlineData(FacingDirection.Up, 0.0f, -1.0f)]
    public void ToUnitVectorMatchesCardinalAxes(FacingDirection facing, float expectedX, float expectedY)
    {
        Assert.Equal(new Vector2(expectedX, expectedY), facing.ToUnitVector());
    }
}
