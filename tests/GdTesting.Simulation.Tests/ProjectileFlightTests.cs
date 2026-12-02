using System.Numerics;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Weapons;
using Xunit;

namespace GdTesting.Simulation.Tests;

public sealed class ProjectileFlightTests
{
    [Theory]
    [InlineData(FacingDirection.Down, 0, 180)]
    [InlineData(FacingDirection.Up, 0, -180)]
    [InlineData(FacingDirection.Right, 180, 0)]
    [InlineData(FacingDirection.Left, -180, 0)]
    public void TravelsForThreeSecondsAndStopsAtExpiry(FacingDirection facing, int x, int y)
    {
        var flight = new ProjectileFlight(facing, CrossbowWeapon.BoltSpec);
        var velocity = new Vector2(x, y);

        Assert.Equal(velocity * 2.5f, flight.Advance(2.5));
        Assert.False(flight.HasExpired);
        Assert.Equal(velocity * 0.5f, flight.Advance(0.75));
        Assert.True(flight.HasExpired);
        Assert.Equal(Vector2.Zero, flight.Advance(1.0));
    }
}
