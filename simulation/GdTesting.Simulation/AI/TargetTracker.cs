namespace GdTesting.Simulation.AI;

/// <summary>
/// Holds one target while it stays valid and inside the pursue sensor.
/// When that stops being true, the tracker clears it and adopts the nearest target currently inside the detect sensor.
/// <see cref="Engage"/> and <see cref="Clear"/> are the hooks for later damage aggro.
/// </summary>
public sealed class TargetTracker<TTarget>
    where TTarget : class
{
    public TTarget? ActiveTarget { get; private set; }

    /// <summary>
    /// Keeps <see cref="ActiveTarget"/> when <paramref name="isStillValid"/> and <paramref name="isInPursueSensor"/> both pass.
    /// Otherwise clears it and stores the result of <paramref name="findNearestInDetectSensor"/>.
    /// </summary>
    public TTarget? Update(
        Func<TTarget, bool> isStillValid,
        Func<TTarget, bool> isInPursueSensor,
        Func<TTarget?> findNearestInDetectSensor)
    {
        ArgumentNullException.ThrowIfNull(isStillValid);
        ArgumentNullException.ThrowIfNull(isInPursueSensor);
        ArgumentNullException.ThrowIfNull(findNearestInDetectSensor);

        if (ActiveTarget is { } current
            && isStillValid(current)
            && isInPursueSensor(current))
        {
            return current;
        }

        ActiveTarget = null;
        ActiveTarget = findNearestInDetectSensor();
        return ActiveTarget;
    }

    /// <summary>
    /// Forces <paramref name="target"/> to become the active target even when it is outside the detect sensor.
    /// </summary>
    public void Engage(TTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);
        ActiveTarget = target;
    }

    /// <summary>
    /// Drops the active target so the next <see cref="Update"/> acquires only from the detect sensor.
    /// </summary>
    public void Clear() => ActiveTarget = null;
}
