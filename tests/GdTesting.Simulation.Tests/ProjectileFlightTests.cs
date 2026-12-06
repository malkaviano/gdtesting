using System.Numerics;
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
        ProjectileSpec boltSpec = ((ProjectileShotEffect)WeaponCatalog.Get(WeaponId.Crossbow).PrimaryMoves[0].Effect!).Projectile;
        var flight = new ProjectileFlight(facing, boltSpec);
        var velocity = new Vector2(x, y);

        Assert.Equal(velocity * 2.5f, flight.Advance(2.5));
        Assert.False(flight.HasExpired);
        Assert.Equal(velocity * 0.5f, flight.Advance(0.75));
        Assert.True(flight.HasExpired);
        Assert.Equal(Vector2.Zero, flight.Advance(1.0));
    }

    [Fact]
    public void ArbitraryDirectionNormalizesVelocityAndResolvesFacing()
    {
        ProjectileSpec venomSpec = ((ProjectileShotEffect)WeaponCatalog.Get(WeaponId.SpiderVenom).PrimaryMoves[0].Effect!).Projectile;
        var flight = new ProjectileFlight(new Vector2(3.0f, -4.0f), venomSpec);

        Assert.Equal(FacingDirection.Up, flight.Facing);
        Assert.Equal(new Vector2(0.6f, -0.8f), flight.Direction);

        Vector2 step = flight.Advance(1.0);
        Assert.Equal(81.0f, step.X, precision: 3);
        Assert.Equal(-108.0f, step.Y, precision: 3);
    }
}
