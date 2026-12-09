using GdTesting.Simulation.AI;
using Xunit;

namespace GdTesting.Simulation.Tests;

public sealed class TargetTrackerTests
{
    [Fact]
    public void KeepsTheActiveTargetWhileItStaysValidAndInsidePursue()
    {
        var tracker = new TargetTracker<string>();
        tracker.Engage("player");
        int searches = 0;

        string? result = tracker.Update(
            isStillValid: target => target == "player",
            isInPursueSensor: _ => true,
            findNearestInDetectSensor: () =>
            {
                searches++;
                return "other";
            });

        Assert.Equal("player", result);
        Assert.Equal("player", tracker.ActiveTarget);
        Assert.Equal(0, searches);
    }

    [Fact]
    public void ReplacesAnInvalidOrOutOfPursueTargetWithTheNearestDetectHit()
    {
        var tracker = new TargetTracker<string>();
        tracker.Engage("player");

        string? afterDeath = tracker.Update(
            isStillValid: _ => false,
            isInPursueSensor: _ => true,
            findNearestInDetectSensor: () => "nearby");
        Assert.Equal("nearby", afterDeath);
        Assert.Equal("nearby", tracker.ActiveTarget);

        string? afterLeash = tracker.Update(
            isStillValid: _ => true,
            isInPursueSensor: _ => false,
            findNearestInDetectSensor: () => "intruder");
        Assert.Equal("intruder", afterLeash);

        string? afterEmptyDetect = tracker.Update(
            isStillValid: _ => true,
            isInPursueSensor: _ => false,
            findNearestInDetectSensor: () => null);
        Assert.Null(afterEmptyDetect);
        Assert.Null(tracker.ActiveTarget);
    }

    [Fact]
    public void AcquiresFromDetectWhenIdleAndDoesNotSwitchWhilePursueStillHolds()
    {
        var tracker = new TargetTracker<string>();
        int searches = 0;

        string? acquired = tracker.Update(
            isStillValid: _ => true,
            isInPursueSensor: _ => true,
            findNearestInDetectSensor: () =>
            {
                searches++;
                return "first";
            });
        Assert.Equal("first", acquired);
        Assert.Equal(1, searches);

        string? held = tracker.Update(
            isStillValid: target => target == "first",
            isInPursueSensor: _ => true,
            findNearestInDetectSensor: () =>
            {
                searches++;
                return "closer";
            });
        Assert.Equal("first", held);
        Assert.Equal(1, searches);
    }

    [Fact]
    public void EngageForcesATargetAndClearDropsIt()
    {
        var tracker = new TargetTracker<string>();
        tracker.Engage("damaged-by");
        Assert.Equal("damaged-by", tracker.ActiveTarget);

        tracker.Engage("other");
        Assert.Equal("other", tracker.ActiveTarget);

        tracker.Clear();
        Assert.Null(tracker.ActiveTarget);

        string? reacquired = tracker.Update(
            isStillValid: _ => true,
            isInPursueSensor: _ => true,
            findNearestInDetectSensor: () => "in-detect");
        Assert.Equal("in-detect", reacquired);
    }

    [Fact]
    public void RejectsNullDelegatesAndNullEngageTarget()
    {
        var tracker = new TargetTracker<string>();

        Assert.Throws<ArgumentNullException>(() => tracker.Update(null!, _ => true, () => "x"));
        Assert.Throws<ArgumentNullException>(() => tracker.Update(_ => true, null!, () => "x"));
        Assert.Throws<ArgumentNullException>(() => tracker.Update(_ => true, _ => true, null!));
        Assert.Throws<ArgumentNullException>(() => tracker.Engage(null!));
        Assert.Null(tracker.ActiveTarget);
    }
}
