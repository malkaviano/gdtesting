using GdTesting.Simulation.Combat;
using Xunit;

namespace GdTesting.Simulation.Tests;

public sealed class HoldTrackerTests
{
    [Fact]
    public void TracksMultipleVictimsPerAttackerAndReportsFirstActivationOnce()
    {
        var tracker = new HoldTracker<string, string>();

        HoldTrackResult<string> first = tracker.Track("zombieA", "player");
        Assert.True(first.AttackerBecameActive);
        Assert.Null(first.EmptiedPreviousAttacker);
        Assert.True(tracker.HasActiveHolds("zombieA"));
        Assert.True(tracker.TryGetHolder("player", out string? holder));
        Assert.Equal("zombieA", holder);

        HoldTrackResult<string> second = tracker.Track("zombieA", "ally");
        Assert.False(second.AttackerBecameActive);
        Assert.Null(second.EmptiedPreviousAttacker);

        // Idempotent re-track of the same (attacker, victim) pair.
        HoldTrackResult<string> repeat = tracker.Track("zombieA", "player");
        Assert.False(repeat.AttackerBecameActive);
        Assert.Null(repeat.EmptiedPreviousAttacker);
    }

    [Fact]
    public void TransfersOwnershipAndReportsEmptiedPreviousAttackerOnlyWhenEmpty()
    {
        var tracker = new HoldTracker<string, string>();
        tracker.Track("zombieA", "victim1");
        tracker.Track("zombieA", "victim2");

        // Moving victim1 to zombieB leaves victim2 with zombieA, so zombieA is not emptied yet.
        HoldTrackResult<string> partialTransfer = tracker.Track("zombieB", "victim1");
        Assert.True(partialTransfer.AttackerBecameActive);
        Assert.Null(partialTransfer.EmptiedPreviousAttacker);
        Assert.True(tracker.HasActiveHolds("zombieA"));

        // Moving victim2 empties zombieA.
        HoldTrackResult<string> finalTransfer = tracker.Track("zombieB", "victim2");
        Assert.False(finalTransfer.AttackerBecameActive);
        Assert.Equal("zombieA", finalTransfer.EmptiedPreviousAttacker);
        Assert.False(tracker.HasActiveHolds("zombieA"));
        Assert.True(tracker.TryGetHolder("victim2", out string? newHolder));
        Assert.Equal("zombieB", newHolder);
    }

    [Fact]
    public void ReleaseByAttackerUntrackVictimAndClearRemoveAllStateCleanly()
    {
        var tracker = new HoldTracker<string, string>();
        tracker.Track("zombieA", "v1");
        tracker.Track("zombieA", "v2");

        Assert.Null(tracker.UntrackVictim("v1"));
        Assert.False(tracker.TryGetHolder("v1", out _));
        Assert.True(tracker.HasActiveHolds("zombieA"));

        IReadOnlyList<string> released = tracker.ReleaseByAttacker("zombieA");
        Assert.Equal(["v2"], released);
        Assert.False(tracker.HasActiveHolds("zombieA"));
        Assert.Empty(tracker.ReleaseByAttacker("zombieA"));

        tracker.Track("zombieB", "v3");
        tracker.Clear();
        Assert.Empty(tracker.ActiveAttackers);
        Assert.False(tracker.TryGetHolder("v3", out _));
    }
}
