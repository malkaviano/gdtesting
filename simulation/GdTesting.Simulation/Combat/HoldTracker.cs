namespace GdTesting.Simulation.Combat;

/// <summary>
/// Edge transitions reported when recording an attacker-to-victim hold relationship.
/// </summary>
public readonly record struct HoldTrackResult<TAttacker>(
    bool AttackerBecameActive,
    TAttacker? EmptiedPreviousAttacker);

/// <summary>
/// Tracks active movement holds from attackers to victims, including ownership transfer and release cleanup.
/// </summary>
public sealed class HoldTracker<TAttacker, TVictim>
    where TAttacker : notnull
    where TVictim : notnull
{
    private readonly Dictionary<TAttacker, HashSet<TVictim>> _victimsByAttacker = [];
    private readonly Dictionary<TVictim, TAttacker> _attackerByVictim = [];

    public IReadOnlyCollection<TAttacker> ActiveAttackers => _victimsByAttacker.Keys;

    public bool HasActiveHolds(TAttacker attacker) => _victimsByAttacker.ContainsKey(attacker);

    public bool TryGetHolder(TVictim victim, out TAttacker? attacker) =>
        _attackerByVictim.TryGetValue(victim, out attacker);

    /// <summary>
    /// Records an active hold from <paramref name="attacker"/> onto <paramref name="victim"/>, transferring ownership if needed.
    /// </summary>
    public HoldTrackResult<TAttacker> Track(TAttacker attacker, TVictim victim)
    {
        TAttacker? emptiedPrevious = default;
        if (_attackerByVictim.TryGetValue(victim, out TAttacker? existingAttacker))
        {
            if (EqualityComparer<TAttacker>.Default.Equals(existingAttacker, attacker))
            {
                return new HoldTrackResult<TAttacker>(false, default);
            }

            emptiedPrevious = UntrackVictim(victim);
        }

        bool attackerBecameActive = false;
        if (!_victimsByAttacker.TryGetValue(attacker, out HashSet<TVictim>? victims))
        {
            victims = [];
            _victimsByAttacker.Add(attacker, victims);
            attackerBecameActive = true;
        }

        victims.Add(victim);
        _attackerByVictim[victim] = attacker;
        return new HoldTrackResult<TAttacker>(attackerBecameActive, emptiedPrevious);
    }

    /// <summary>
    /// Removes and returns every victim currently held by <paramref name="attacker"/>.
    /// </summary>
    public IReadOnlyList<TVictim> ReleaseByAttacker(TAttacker attacker)
    {
        if (!_victimsByAttacker.Remove(attacker, out HashSet<TVictim>? victims))
        {
            return [];
        }

        var released = new List<TVictim>(victims.Count);
        foreach (TVictim victim in victims)
        {
            _attackerByVictim.Remove(victim);
            released.Add(victim);
        }

        return released;
    }

    /// <summary>
    /// Stops tracking <paramref name="victim"/> and returns the previous attacker when its last hold ends.
    /// </summary>
    public TAttacker? UntrackVictim(TVictim victim)
    {
        if (!_attackerByVictim.Remove(victim, out TAttacker? attacker))
        {
            return default;
        }

        if (_victimsByAttacker.TryGetValue(attacker, out HashSet<TVictim>? victims)
            && victims.Remove(victim)
            && victims.Count == 0)
        {
            _victimsByAttacker.Remove(attacker);
            return attacker;
        }

        return default;
    }

    /// <summary>
    /// Clears all tracked hold relationships.
    /// </summary>
    public void Clear()
    {
        _victimsByAttacker.Clear();
        _attackerByVictim.Clear();
    }
}
