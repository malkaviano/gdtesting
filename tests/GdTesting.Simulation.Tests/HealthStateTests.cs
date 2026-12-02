using GdTesting.Simulation.Combat;
using Xunit;

namespace GdTesting.Simulation.Tests;

public sealed class HealthStateTests
{
    [Fact]
    public void ApplyDamageDecreasesHealthClampedAtZero()
    {
        var health = new HealthState(3);

        Assert.Equal(3, health.MaxHealth);
        Assert.Equal(3, health.Current);
        Assert.True(health.IsAlive);

        Assert.False(health.ApplyDamage(0));
        Assert.True(health.ApplyDamage(2));
        Assert.Equal(1, health.Current);
        Assert.True(health.IsAlive);

        Assert.True(health.ApplyDamage(5));
        Assert.Equal(0, health.Current);
        Assert.False(health.IsAlive);
        Assert.False(health.ApplyDamage(1));
    }

    [Fact]
    public void RejectsNonPositiveMaxHealthAndNegativeDamage()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new HealthState(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new HealthState(-2));

        var health = new HealthState(2);
        Assert.Throws<ArgumentOutOfRangeException>(() => health.ApplyDamage(-1));
    }
}
