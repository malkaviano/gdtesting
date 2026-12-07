namespace GdTesting.Simulation.Persistence;

/// <summary>
/// Data-only store staging serialized pawn JSON and target spawn ID across scene swaps.
/// Holds no engine nodes or object references.
/// </summary>
public sealed class SceneTransitionStore
{
    public const string DefaultSpawnId = "default";

    private string? _pendingPawnJson;
    private string? _pendingSpawnId;

    public bool HasPendingPawnSnapshot => !string.IsNullOrEmpty(_pendingPawnJson);
    public string? PendingPawnJson => _pendingPawnJson;
    public string? PendingSpawnId => _pendingSpawnId;

    /// <summary>
    /// Validates and serializes <paramref name="snapshot"/> for the next loaded scene, optionally targeting <paramref name="targetSpawnId"/>.
    /// </summary>
    public void StagePawnSnapshot(PawnSnapshot snapshot, string? targetSpawnId = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _pendingPawnJson = PawnSnapshotSerializer.Serialize(snapshot);
        _pendingSpawnId = string.IsNullOrWhiteSpace(targetSpawnId) ? null : targetSpawnId.Trim();
    }

    /// <summary>
    /// Atomically reads, validates, and clears any staged <see cref="PawnSnapshot"/> and target spawn ID.
    /// </summary>
    public PawnSnapshot? ConsumePendingPawnSnapshot()
    {
        if (string.IsNullOrEmpty(_pendingPawnJson))
        {
            _pendingSpawnId = null;
            return null;
        }

        string json = _pendingPawnJson;
        _pendingPawnJson = null;
        _pendingSpawnId = null;
        return PawnSnapshotSerializer.Deserialize(json);
    }

    /// <summary>
    /// Drops any staged transition payload.
    /// </summary>
    public void Clear()
    {
        _pendingPawnJson = null;
        _pendingSpawnId = null;
    }

    /// <summary>
    /// Selects the spawn matching <paramref name="requestedSpawnId"/>, falling back to <see cref="DefaultSpawnId"/> or the first entry.
    /// </summary>
    public static T SelectSpawn<T>(
        IReadOnlyList<T> spawns,
        Func<T, string?> idSelector,
        string? requestedSpawnId)
    {
        ArgumentNullException.ThrowIfNull(spawns);
        ArgumentNullException.ThrowIfNull(idSelector);
        if (spawns.Count == 0)
        {
            throw new InvalidOperationException("Cannot select a spawn point from an empty collection.");
        }

        if (!string.IsNullOrWhiteSpace(requestedSpawnId))
        {
            string requested = requestedSpawnId.Trim();
            foreach (T candidate in spawns)
            {
                if (string.Equals(idSelector(candidate)?.Trim(), requested, StringComparison.OrdinalIgnoreCase))
                {
                    return candidate;
                }
            }
        }

        foreach (T candidate in spawns)
        {
            if (string.Equals(idSelector(candidate)?.Trim(), DefaultSpawnId, StringComparison.OrdinalIgnoreCase))
            {
                return candidate;
            }
        }

        return spawns[0];
    }
}
