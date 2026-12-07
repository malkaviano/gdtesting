using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation.Persistence;

namespace GdTesting.Scenes.World;

/// <summary>
/// Autoload orchestrator composing scene transitions, active player placement/tracking, and combat resolution.
/// </summary>
public partial class GameMaster : Node
{
    public const string DefaultPlayerScenePath = PlayerStore.DefaultPlayerScenePath;

    public static GameMaster Instance { get; private set; } = null!;

    public SceneTransitionStore Transitions { get; }
    public PlayerStore PlayerStore { get; }
    public CombatSystem Combat { get; }

    /// <summary>
    /// Safe non-owning pointer to the active player <see cref="Pawn"/> in the current scene, auto-cleared when exiting the tree.
    /// </summary>
    public Pawn? Player => PlayerStore.CurrentPlayer;

    public GameMaster()
    {
        Transitions = new SceneTransitionStore();
        PlayerStore = new PlayerStore(Transitions);
        Combat = new CombatSystem();
    }

    public override void _EnterTree() => Instance = this;

    public override void _ExitTree()
    {
        Combat.Clear();
        PlayerStore.Clear();
        Transitions.Clear();

        if (ReferenceEquals(Instance, this))
        {
            Instance = null!;
        }
    }

    /// <summary>Delegates registration of a <see cref="PlayerStart"/> to <see cref="PlayerStore"/>.</summary>
    public void RegisterPlayerStart(PlayerStart start) => PlayerStore.RegisterPlayerStart(start);

    /// <summary>Delegates canonical player placement for <paramref name="sceneRoot"/> to <see cref="PlayerStore"/>.</summary>
    public Pawn? PlacePlayerForScene(Node sceneRoot) => PlayerStore.PlacePlayerForScene(sceneRoot);

    /// <summary>Delegates combat hit resolution to <see cref="Combat"/>.</summary>
    public void ApplyHit(HitInfo hit) => Combat.ApplyHit(hit);

    /// <summary>Delegates corpse creation to <see cref="Combat"/>.</summary>
    public Corpse? SpawnCorpse(Pawn pawn) => Combat.SpawnCorpse(pawn);
}
