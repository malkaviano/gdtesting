namespace GdTesting.Simulation.Persistence;

/// <summary>
/// Data-only store staging serialized pawn JSON across scene swaps.
/// Holds no engine nodes or object references.
/// </summary>
public sealed class SceneTransitionStore
{
    private string? _pendingPawnJson;

    public bool HasPendingPawnSnapshot => !string.IsNullOrEmpty(_pendingPawnJson);
    public string? PendingPawnJson => _pendingPawnJson;

    /// <summary>
    /// Validates and serializes <paramref name="snapshot"/> for the next loaded scene.
    /// </summary>
    public void StagePawnSnapshot(PawnSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _pendingPawnJson = PawnSnapshotSerializer.Serialize(snapshot);
    }

    /// <summary>
    /// Atomically reads, validates, and clears any staged <see cref="PawnSnapshot"/>.
    /// </summary>
    public PawnSnapshot? ConsumePendingPawnSnapshot()
    {
        if (string.IsNullOrEmpty(_pendingPawnJson))
        {
            return null;
        }

        string json = _pendingPawnJson;
        _pendingPawnJson = null;
        return PawnSnapshotSerializer.Deserialize(json);
    }

    /// <summary>
    /// Drops any staged transition payload.
    /// </summary>
    public void Clear() => _pendingPawnJson = null;
}
