using System;
using System.Collections.Generic;
using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;
using GdTesting.Simulation.Pawns;
using GdTesting.Simulation.Persistence;

namespace GdTesting.Scenes.World;

/// <summary>
/// Standalone persistent unique-pawn spawner that saves <see cref="OwnershipSpawnerState"/> to <see cref="StateStore"/> on exit and restores or preserves defeat across reloads.
/// </summary>
[Tool, GlobalClass]
public partial class OwnershipSpawner : PawnSpawner
{
    public const string DefaultSpawnId = "default";

    private static readonly Color OwnershipFill = new(0.95f, 0.58f, 0.18f, 0.28f);
    private static readonly Color OwnershipOutline = new(1.00f, 0.72f, 0.25f, 0.90f);

    /// <summary>
    /// Process-wide default store used by standalone <see cref="OwnershipSpawner"/> instances across scene reloads.
    /// </summary>
    public static OwnershipSpawnerStateStore DefaultStore { get; } = new();

    private string _spawnId = DefaultSpawnId;
    private PackedScene? _pawnScene;
    private FacingDirection _initialFacing = PawnState.DefaultFacing;
    private Pawn? _ownedPawn;
    private Corpse? _restoredCorpse;
    private Action? _pawnExitingHandler;
    private string? _activePersistenceKey;
    private bool _hasSpawned;
    private bool _statePersisted;

    [Export]
    public string SpawnId
    {
        get => _spawnId;
        set
        {
            _spawnId = value ?? string.Empty;
            NotifyEditorChanged();
        }
    }

    [Export]
    public PackedScene? PawnScene
    {
        get => _pawnScene;
        set
        {
            _pawnScene = value;
            NotifyEditorChanged();
        }
    }

    [Export]
    public FacingDirection InitialFacing
    {
        get => _initialFacing;
        set
        {
            _initialFacing = value;
            NotifyEditorChanged();
        }
    }

    /// <summary>
    /// Store backing this spawner's serialized state (defaults to <see cref="DefaultStore"/>; override for isolated scopes or saves).
    /// </summary>
    public OwnershipSpawnerStateStore StateStore { get; set; } = DefaultStore;

    /// <summary>
    /// Currently spawned unique pawn, or <see langword="null"/> if not spawned or defeated.
    /// </summary>
    public Pawn? OwnedPawn => _ownedPawn is not null && GodotObject.IsInstanceValid(_ownedPawn) ? _ownedPawn : null;

    /// <summary>
    /// Floor corpse spawned on reload when the owned pawn was previously defeated, or <see langword="null"/>.
    /// </summary>
    public Corpse? RestoredCorpse => _restoredCorpse is not null && GodotObject.IsInstanceValid(_restoredCorpse) ? _restoredCorpse : null;

    /// <summary>
    /// Indicates whether this spawner's owned pawn was recorded as defeated.
    /// </summary>
    public bool IsDefeated { get; private set; }

    public override IReadOnlyList<Pawn> ActivePawns => OwnedPawn is { } pawn && pawn.IsAlive ? [pawn] : [];

    protected override Color MarkerFill => OwnershipFill;
    protected override Color MarkerOutline => OwnershipOutline;

    public override void _ExitTree()
    {
        if (!Engine.IsEditorHint())
        {
            PersistOwnedPawnState();
        }

        base._ExitTree();
    }

    protected override void DrawEditorOverlay()
    {
        var center = new Vector2(0.0f, -13.0f);
        var unit = _initialFacing.ToUnitVector();
        var dir = new Vector2(unit.X, unit.Y);
        Vector2 tip = center + dir * 9.0f;
        Vector2 side = new(-dir.Y, dir.X);
        DrawLine(center, tip, MarkerOutline, 1.5f);
        DrawLine(tip, tip - dir * 3.0f + side * 2.5f, MarkerOutline, 1.5f);
        DrawLine(tip, tip - dir * 3.0f - side * 2.5f, MarkerOutline, 1.5f);
    }

    protected override void ValidateConfiguration(List<string> warnings)
    {
        if (string.IsNullOrWhiteSpace(_spawnId))
        {
            warnings.Add("SpawnId cannot be empty.");
        }
        else if (ResolveSceneRoot() is { } root)
        {
            string normalized = _spawnId.Trim();
            if (CountMatchingSpawners(root, normalized) > 1)
            {
                warnings.Add($"Duplicate OwnershipSpawner SpawnId '{normalized}' in scene '{root.Name}'.");
            }
        }

        if (_pawnScene is null)
        {
            warnings.Add("PawnScene must be assigned.");
        }
    }

    public override IReadOnlyList<Pawn> SpawnInto(Node sceneRoot)
    {
        ArgumentNullException.ThrowIfNull(sceneRoot);
        if (PawnScene is null || _hasSpawned)
        {
            return ActivePawns;
        }

        _hasSpawned = true;
        string key = ResolvePersistenceKey(sceneRoot);
        if (StateStore.TryLoad(key, out OwnershipSpawnerState? savedState) && savedState is not null)
        {
            if (!savedState.IsAlive)
            {
                IsDefeated = true;
                _ownedPawn = null;
                if (savedState.Corpse is { } corpseSnapshot)
                {
                    Vector2 corpsePosition = savedState.LastPosition is { } corpsePos
                        ? new Vector2(corpsePos.X, corpsePos.Y)
                        : GlobalPosition;
                    _restoredCorpse = Corpse.SpawnSettled(sceneRoot, corpseSnapshot, corpsePosition, $"{Name}Corpse");
                }

                return [];
            }

            Vector2 spawnPosition = savedState.LastPosition is { } pos
                ? new Vector2(pos.X, pos.Y)
                : GlobalPosition;
            Pawn restored = InstantiateAndAddPawn(
                sceneRoot,
                PawnScene,
                spawnPosition,
                facing: null);
            restored.ApplySnapshot(savedState.Pawn!);
            TrackOwnedPawn(restored, key);
            return [restored];
        }

        Pawn pawn = InstantiateAndAddPawn(
            sceneRoot,
            PawnScene,
            GlobalPosition,
            facing: InitialFacing);
        TrackOwnedPawn(pawn, key);
        return [pawn];
    }

    private string ResolvePersistenceKey(Node sceneRoot)
    {
        ArgumentNullException.ThrowIfNull(sceneRoot);
        string sceneScope = !string.IsNullOrWhiteSpace(sceneRoot.SceneFilePath)
            ? sceneRoot.SceneFilePath
            : sceneRoot.Name.ToString();
        return OwnershipSpawnerStateStore.BuildKey(sceneScope, _spawnId);
    }

    private static int CountMatchingSpawners(Node node, string normalizedSpawnId)
    {
        int count = node is OwnershipSpawner spawner
            && string.Equals(spawner.SpawnId.Trim(), normalizedSpawnId, StringComparison.OrdinalIgnoreCase)
                ? 1
                : 0;
        int childCount = node.GetChildCount();
        for (int i = 0; i < childCount; i++)
        {
            count += CountMatchingSpawners(node.GetChild(i), normalizedSpawnId);
        }

        return count;
    }

    private void TrackOwnedPawn(Pawn pawn, string persistenceKey)
    {
        _ownedPawn = pawn;
        _activePersistenceKey = persistenceKey;
        _statePersisted = false;
        IsDefeated = false;

        _pawnExitingHandler = PersistOwnedPawnState;
        pawn.TreeExiting += _pawnExitingHandler;
    }

    private void PersistOwnedPawnState()
    {
        if (_statePersisted)
        {
            return;
        }

        _statePersisted = true;
        Pawn? pawn = _ownedPawn;
        string? key = _activePersistenceKey;
        Action? handler = _pawnExitingHandler;

        _ownedPawn = null;
        _activePersistenceKey = null;
        _pawnExitingHandler = null;

        if (pawn is null || !GodotObject.IsInstanceValid(pawn))
        {
            return;
        }

        if (handler is not null)
        {
            pawn.TreeExiting -= handler;
        }

        if (string.IsNullOrEmpty(key))
        {
            return;
        }

        var lastPosition = new PositionSnapshot(pawn.GlobalPosition.X, pawn.GlobalPosition.Y);
        if (!pawn.IsAlive)
        {
            IsDefeated = true;
            CorpseSnapshot? corpse = Corpse.CaptureSnapshot(pawn);
            StateStore.Save(
                key,
                new OwnershipSpawnerState(
                    OwnershipSpawnerState.CurrentSchemaVersion,
                    pawn.Id,
                    IsAlive: false,
                    LastPosition: lastPosition,
                    Pawn: null,
                    Corpse: corpse));
            return;
        }

        StateStore.Save(
            key,
            new OwnershipSpawnerState(
                OwnershipSpawnerState.CurrentSchemaVersion,
                pawn.Id,
                IsAlive: true,
                LastPosition: lastPosition,
                Pawn: pawn.CaptureSnapshot()));
    }
}
