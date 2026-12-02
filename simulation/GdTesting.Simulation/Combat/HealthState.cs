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
    public HealthState(int maxHealth)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxHealth);
        MaxHealth = maxHealth;
        Current = maxHealth;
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
