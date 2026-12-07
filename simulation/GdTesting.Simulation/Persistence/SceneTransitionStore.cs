namespace GdTesting.Simulation.Persistence;

/// <summary>
/// Priority rank returned by an entry mechanism for a staged <see cref="SceneTransitionContext"/>.
/// </summary>
public enum EntryMatch
{
    None = 0,
    Default = 1,
    LinkedScene = 2,
}

/// <summary>
/// Data-only transition metadata identifying the departing scene.
/// </summary>
public sealed record SceneTransitionContext(string? SourceScenePath = null);

/// <summary>
/// Data-only store staging serialized pawn JSON and incoming transition metadata across scene swaps.
/// Holds no engine nodes or object references.
/// </summary>
public sealed class SceneTransitionStore
{
    public const string DefaultStartId = "default";

    private string? _pendingPawnJson;
    private SceneTransitionContext? _pendingTransition;

    public bool HasPendingPawnSnapshot => !string.IsNullOrEmpty(_pendingPawnJson);
    public string? PendingPawnJson => _pendingPawnJson;
    public SceneTransitionContext? PendingTransition => _pendingTransition;

    /// <summary>
    /// Validates and serializes <paramref name="snapshot"/> for the next loaded scene along with optional <paramref name="context"/>.
    /// </summary>
    public void StagePawnSnapshot(PawnSnapshot snapshot, SceneTransitionContext? context = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _pendingPawnJson = PawnSnapshotSerializer.Serialize(snapshot);

        string? sourceScene = string.IsNullOrWhiteSpace(context?.SourceScenePath) ? null : context.SourceScenePath.Trim();
        _pendingTransition = new SceneTransitionContext(sourceScene);
    }

    /// <summary>
    /// Atomically reads, validates, and clears any staged <see cref="PawnSnapshot"/> and transition metadata.
    /// </summary>
    public PawnSnapshot? ConsumePendingPawnSnapshot()
    {
        if (string.IsNullOrEmpty(_pendingPawnJson))
        {
            _pendingTransition = null;
            return null;
        }

        string json = _pendingPawnJson;
        _pendingPawnJson = null;
        _pendingTransition = null;
        return PawnSnapshotSerializer.Deserialize(json);
    }

    /// <summary>
    /// Drops any staged transition payload.
    /// </summary>
    public void Clear()
    {
        _pendingPawnJson = null;
        _pendingTransition = null;
    }

    /// <summary>
    /// Selects the highest-priority entry where <paramref name="matcher"/> returns above <see cref="EntryMatch.None"/>, preserving first-seen order on ties.
    /// </summary>
    public static T? SelectEntry<T>(
        IReadOnlyList<T> entries,
        Func<T, EntryMatch> matcher)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(matcher);

        T? best = default;
        EntryMatch bestScore = EntryMatch.None;
        foreach (T candidate in entries)
        {
            EntryMatch score = matcher(candidate);
            if (score > bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }

        return best;
    }

    /// <summary>
    /// Selects the start matching <paramref name="requestedStartId"/>, falling back to <see cref="DefaultStartId"/> or the first entry.
    /// </summary>
    public static T SelectStart<T>(
        IReadOnlyList<T> starts,
        Func<T, string?> idSelector,
        string? requestedStartId = null)
    {
        ArgumentNullException.ThrowIfNull(starts);
        ArgumentNullException.ThrowIfNull(idSelector);
        if (starts.Count == 0)
        {
            throw new InvalidOperationException("Cannot select a start point from an empty collection.");
        }

        if (!string.IsNullOrWhiteSpace(requestedStartId))
        {
            string requested = requestedStartId.Trim();
            foreach (T candidate in starts)
            {
                if (string.Equals(idSelector(candidate)?.Trim(), requested, StringComparison.OrdinalIgnoreCase))
                {
                    return candidate;
                }
            }
        }

        foreach (T candidate in starts)
        {
            if (string.Equals(idSelector(candidate)?.Trim(), DefaultStartId, StringComparison.OrdinalIgnoreCase))
            {
                return candidate;
            }
        }

        return starts[0];
    }
}
