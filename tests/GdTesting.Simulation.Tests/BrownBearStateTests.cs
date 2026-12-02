using System.Numerics;
using GdTesting.Simulation;
using Xunit;

namespace GdTesting.Simulation.Tests;

public sealed class BrownBearStateTests
{
    [Theory]
    [InlineData(30, true)]
    [InlineData(50, false)]
    [InlineData(-30, false)]
    public void SwipeTelegraphsThenChecksLockedDirectionOnce(float targetX, bool connects)
    {
        var bear = new BrownBearState();
        Assert.True(bear.Step(new Vector2(100, 0), 0.1).Velocity.X > 0);
        var windup = bear.Step(new Vector2(30, 0), 0.2);
        Assert.Equal(Vector2.Zero, windup.Velocity);
        Assert.False(windup.PawConnected);
        Assert.Equal(connects, bear.Step(new Vector2(targetX, 0), 0.21).PawConnected);
        Assert.False(bear.Step(new Vector2(30, 0), 0.15).PawConnected);
    }
}
