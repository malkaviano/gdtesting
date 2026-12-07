using System;
using System.Collections.Generic;
using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;

namespace GdTesting.Scenes.World;

/// <summary>
/// Stateless repopulating spawner that instantiates <see cref="SpawnCount"/> unweighted random enemies from <see cref="PawnScenes"/> inside <see cref="SpawnRadius"/> whenever the scene loads.
/// </summary>
[Tool, GlobalClass]
public partial class RandomSpawner : PawnSpawner
{
    public const float DefaultSpawnSpacing = 16.0f;

    private const int AttemptsPerRadius = 5;
    private const int MaxRadiusExpansions = 3;
    private static readonly FacingDirection[] AllFacings =
    [
        FacingDirection.Down,
        FacingDirection.Left,
        FacingDirection.Right,
        FacingDirection.Up,
    ];
    private static readonly Color RandomFill = new(0.55f, 0.42f, 0.96f, 0.24f);
    private static readonly Color RandomOutline = new(0.68f, 0.56f, 1.00f, 0.90f);

    private Godot.Collections.Array<PackedScene> _pawnScenes = [];
    private int _spawnCount = 1;
    private float _spawnRadius = 96.0f;
    private readonly List<Pawn> _spawnedPawns = [];
    private bool _hasSpawned;

    [Export]
    public Godot.Collections.Array<PackedScene> PawnScenes
    {
        get => _pawnScenes;
        set
        {
            _pawnScenes = value ?? [];
            NotifyEditorChanged();
        }
    }

    [Export(PropertyHint.Range, "0,64,1,or_greater")]
    public int SpawnCount
    {
        get => _spawnCount;
        set
        {
            _spawnCount = value;
            NotifyEditorChanged();
        }
    }

    [Export(PropertyHint.Range, "0,512,1,or_greater,suffix:px")]
    public float SpawnRadius
    {
        get => _spawnRadius;
        set
        {
            _spawnRadius = value;
            NotifyEditorChanged();
        }
    }

    public override IReadOnlyList<Pawn> ActivePawns
    {
        get
        {
            var alive = new List<Pawn>(_spawnedPawns.Count);
            foreach (Pawn pawn in _spawnedPawns)
            {
                if (GodotObject.IsInstanceValid(pawn) && !pawn.IsQueuedForDeletion() && pawn.IsAlive)
                {
                    alive.Add(pawn);
                }
            }

            return alive;
        }
    }

    protected override Color MarkerFill => RandomFill;
    protected override Color MarkerOutline => RandomOutline;

    public override IReadOnlyList<Pawn> SpawnInto(Node sceneRoot)
    {
        ArgumentNullException.ThrowIfNull(sceneRoot);
        if (_hasSpawned)
        {
            return ActivePawns;
        }

        _hasSpawned = true;
        if (_spawnCount <= 0)
        {
            return [];
        }

        var validScenes = new List<PackedScene>(_pawnScenes.Count);
        foreach (PackedScene? candidate in _pawnScenes)
        {
            if (candidate is not null)
            {
                validScenes.Add(candidate);
            }
        }

        if (validScenes.Count == 0)
        {
            return [];
        }

        float effectiveRadius = float.IsFinite(_spawnRadius) ? MathF.Max(0.0f, _spawnRadius) : 0.0f;
        var usedOffsets = new List<Vector2>(_spawnCount);

        for (int i = 0; i < _spawnCount; i++)
        {
            if (!TrySampleSpawnOffset(effectiveRadius, usedOffsets, out Vector2 offset))
            {
                break;
            }

            usedOffsets.Add(offset);
            PackedScene scene = PickScene(validScenes);
            FacingDirection facing = PickFacing();
            Pawn pawn = InstantiateAndAddPawn(sceneRoot, scene, GlobalPosition + offset, facing);
            _spawnedPawns.Add(pawn);
        }

        return ActivePawns;
    }

    protected override void DrawEditorOverlay()
    {
        if (!float.IsFinite(_spawnRadius) || _spawnRadius <= 0.0f)
        {
            return;
        }

        DrawCircle(Vector2.Zero, _spawnRadius, new Color(RandomFill.R, RandomFill.G, RandomFill.B, 0.10f));
        DrawArc(Vector2.Zero, _spawnRadius, 0.0f, MathF.Tau, 48, MarkerOutline, 1.0f);
    }

    protected override void ValidateConfiguration(List<string> warnings)
    {
        int validCount = 0;
        bool hasNullEntry = false;
        foreach (PackedScene? scene in _pawnScenes)
        {
            if (scene is null)
            {
                hasNullEntry = true;
            }
            else
            {
                validCount++;
            }
        }

        if (validCount == 0)
        {
            warnings.Add("PawnScenes must contain at least one PackedScene.");
        }

        if (hasNullEntry)
        {
            warnings.Add("PawnScenes contains empty entries that will be ignored.");
        }

        if (_spawnCount <= 0)
        {
            warnings.Add("SpawnCount should be greater than 0.");
        }

        if (!float.IsFinite(_spawnRadius) || _spawnRadius < 0.0f)
        {
            warnings.Add("SpawnRadius cannot be negative.");
        }
    }

    /// <summary>
    /// Picks one scene uniformly at random from <paramref name="validScenes"/>.
    /// </summary>
    internal static PackedScene PickScene(IReadOnlyList<PackedScene> validScenes, int? seed = null)
    {
        ArgumentNullException.ThrowIfNull(validScenes);
        if (validScenes.Count == 0)
        {
            throw new ArgumentException("At least one scene is required.", nameof(validScenes));
        }

        return validScenes.Count == 1
            ? validScenes[0]
            : validScenes[ValueGenerator.NextInt(0, validScenes.Count, seed)];
    }

    /// <summary>
    /// Picks one cardinal <see cref="FacingDirection"/> uniformly at random.
    /// </summary>
    internal static FacingDirection PickFacing(int? seed = null) =>
        AllFacings[ValueGenerator.NextInt(0, AllFacings.Length, seed)];

    /// <summary>
    /// Samples a uniformly distributed offset inside a disk of radius <paramref name="radius"/>.
    /// </summary>
    internal static Vector2 SampleDiskOffset(float radius, int? seed = null)
    {
        if (!float.IsFinite(radius) || radius < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(radius), radius, "Spawn radius must be finite and non-negative.");
        }

        if (radius == 0.0f)
        {
            return Vector2.Zero;
        }

        int? distanceSeed = seed is { } explicitSeed ? unchecked((explicitSeed * 397) ^ 0x51F15E) : null;
        float angle = ValueGenerator.NextFloat(seed) * MathF.Tau;
        float distance = MathF.Sqrt(ValueGenerator.NextFloat(distanceSeed)) * radius;
        return new Vector2(MathF.Cos(angle) * distance, MathF.Sin(angle) * distance);
    }

    /// <summary>
    /// Tries to sample an offset inside <paramref name="radius"/> while avoiding clearance circles of radius <paramref name="minSpacing"/> around <paramref name="usedOffsets"/>,
    /// making up to 5 attempts per radius and doubling the radius up to 3 times before aborting.
    /// </summary>
    internal static bool TrySampleSpawnOffset(
        float radius,
        IReadOnlyList<Vector2> usedOffsets,
        out Vector2 offset,
        float minSpacing = DefaultSpawnSpacing,
        int? seed = null)
    {
        ArgumentNullException.ThrowIfNull(usedOffsets);
        if (!float.IsFinite(radius) || radius < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(radius), radius, "Spawn radius must be finite and non-negative.");
        }

        if (!float.IsFinite(minSpacing) || minSpacing < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(minSpacing), minSpacing, "Minimum spacing must be finite and non-negative.");
        }

        if (usedOffsets.Count == 0 || minSpacing == 0.0f)
        {
            offset = SampleDiskOffset(radius, seed);
            return true;
        }

        float currentRadius = radius;
        float minSpacingSq = minSpacing * minSpacing;

        for (int expansion = 0; expansion <= MaxRadiusExpansions; expansion++)
        {
            for (int attempt = 0; attempt < AttemptsPerRadius; attempt++)
            {
                int sampleIndex = (expansion * AttemptsPerRadius) + attempt;
                int? attemptSeed = seed is { } explicitSeed ? unchecked((explicitSeed * 31) + sampleIndex) : null;
                Vector2 candidate = SampleDiskOffset(currentRadius, attemptSeed);
                if (MinSquaredDistance(candidate, usedOffsets) >= minSpacingSq)
                {
                    offset = candidate;
                    return true;
                }
            }

            float nextRadius = currentRadius > 0.0f ? currentRadius * 2.0f : minSpacing;
            if (!float.IsFinite(nextRadius))
            {
                break;
            }

            currentRadius = nextRadius;
        }

        offset = Vector2.Zero;
        return false;
    }

    private static float MinSquaredDistance(Vector2 candidate, IReadOnlyList<Vector2> existing)
    {
        float minDistSq = float.PositiveInfinity;
        for (int i = 0; i < existing.Count; i++)
        {
            float distSq = candidate.DistanceSquaredTo(existing[i]);
            if (distSq < minDistSq)
            {
                minDistSq = distSq;
            }
        }

        return minDistSq;
    }
}
