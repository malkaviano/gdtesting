using Godot;
using GdTesting.Simulation.Persistence;

namespace GdTesting.Scenes.World;

/// <summary>
/// Data-only autoload staging serialized pawn JSON across natural <see cref="SceneTree.ChangeSceneToFile"/> swaps.
/// Holds no live scene nodes or object references.
/// </summary>
public partial class SceneTransitionStore : Node
{
    public const string AutoloadName = nameof(SceneTransitionStore);

    private string? _pendingPawnJson;

    public bool HasPendingPawnSnapshot => !string.IsNullOrEmpty(_pendingPawnJson);
    public string? PendingPawnJson => _pendingPawnJson;

    public static SceneTransitionStore? Find(Node context) =>
        context.GetTree()?.Root.GetNodeOrNull<SceneTransitionStore>(AutoloadName);

    /// <summary>
    /// Validates and serializes <paramref name="snapshot"/> for the next loaded scene.
    /// </summary>
    public void StagePawnSnapshot(PawnSnapshot snapshot) =>
        _pendingPawnJson = PawnSnapshotSerializer.Serialize(snapshot);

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
