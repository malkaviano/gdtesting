using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation.Persistence;

namespace GdTesting.Scenes.World;

/// <summary>
/// Autoload orchestrator composing scene transitions, player spawning, and combat resolution.
/// </summary>
public partial class GameMaster : Node
{
    public const string DefaultPlayerScenePath = PlayerSpawner.DefaultPlayerScenePath;

    public static GameMaster Instance { get; private set; } = null!;

    public SceneTransitionStore Transitions { get; }
    public PlayerSpawner Spawner { get; }
    public CombatSystem Combat { get; }

    public GameMaster()
    {
        Transitions = new SceneTransitionStore();
        Spawner = new PlayerSpawner(Transitions);
        Combat = new CombatSystem();
    }

    public override void _EnterTree() => Instance = this;

    public override void _ExitTree()
    {
        Combat.Clear();
        Spawner.Clear();
        Transitions.Clear();

        if (ReferenceEquals(Instance, this))
        {
            Instance = null!;
        }
    }

    /// <summary>Delegates registration of a <see cref="PlayerSpawn"/> to <see cref="Spawner"/>.</summary>
    public void RegisterPlayerSpawn(PlayerSpawn spawn) => Spawner.RegisterPlayerSpawn(spawn);

    /// <summary>Delegates player spawning for <paramref name="sceneRoot"/> to <see cref="Spawner"/>.</summary>
    public Pawn? SpawnPlayerForScene(Node sceneRoot) => Spawner.SpawnPlayerForScene(sceneRoot);

    /// <summary>Delegates combat hit resolution to <see cref="Combat"/>.</summary>
    public void ApplyHit(HitInfo hit) => Combat.ApplyHit(hit);

    /// <summary>Delegates corpse creation to <see cref="Combat"/>.</summary>
    public Corpse? SpawnCorpse(Pawn pawn) => Combat.SpawnCorpse(pawn);
}
