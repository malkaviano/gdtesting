using GdTesting.Simulation.Persistence;

namespace GdTesting.Simulation.Combat;

/// <summary>
/// Deterministic hit-point tracker shared by all combat pawns.
/// </summary>
public sealed class HealthState
{
    public int MaxHealth { get; }
    public int Current { get; private set; }
    public bool IsAlive => Current > 0;

    /// <summary>
    /// Initializes a new health pool starting at full capacity.
    /// </summary>
    public HealthState(int maxHealth) : this(maxHealth, maxHealth)
    {
    }

    /// <summary>
    /// Initializes a health pool with explicit capacity and current hit points.
    /// </summary>
    public HealthState(int maxHealth, int currentHealth)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxHealth);
        ArgumentOutOfRangeException.ThrowIfNegative(currentHealth);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(currentHealth, maxHealth);
        MaxHealth = maxHealth;
        Current = currentHealth;
    }

    /// <summary>
    /// Captures a serializable <see cref="HealthSnapshot"/> of this health pool.
    /// </summary>
    public HealthSnapshot ToSnapshot() => new(Current, MaxHealth);

    /// <summary>
    /// Reconstructs a <see cref="HealthState"/> atomically from <paramref name="snapshot"/>.
    /// </summary>
    public static HealthState FromSnapshot(HealthSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return new HealthState(snapshot.Max, snapshot.Current);
    }

    /// <summary>
    /// Applies non-negative damage and returns whether health decreased.
    /// </summary>
    public bool ApplyDamage(int amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        if (amount == 0 || !IsAlive)
        {
            return false;
        }

        Current = Math.Max(0, Current - amount);
        return true;
    }
}
