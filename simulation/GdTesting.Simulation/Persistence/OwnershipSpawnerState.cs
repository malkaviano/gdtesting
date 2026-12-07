using System.Text.Json;
using System.Text.Json.Serialization;

namespace GdTesting.Simulation.Persistence;

/// <summary>
/// Serializable 2D world coordinate captured when persisting spawner-managed entities.
/// </summary>
public sealed record PositionSnapshot(float X, float Y)
{
    /// <summary>
    /// Validates that both coordinates are finite floating-point numbers.
    /// </summary>
    public void Validate()
    {
        if (!float.IsFinite(X) || !float.IsFinite(Y))
        {
            throw new InvalidOperationException($"Invalid position coordinates ({X}, {Y}) in {nameof(PositionSnapshot)}.");
        }
    }
}

/// <summary>
/// Serializable floor corpse appearance captured when a persistent pawn is defeated.
/// </summary>
public sealed record CorpseSnapshot(
    string SpriteFramesPath,
    FacingDirection Facing,
    PositionSnapshot Offset,
    PositionSnapshot Scale)
{
    /// <summary>
    /// Validates sprite resource path, facing direction, and transform vectors.
    /// </summary>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(SpriteFramesPath))
        {
            throw new InvalidOperationException($"{nameof(CorpseSnapshot)} requires a non-empty {nameof(SpriteFramesPath)}.");
        }

        if (!Enum.IsDefined(Facing))
        {
            throw new InvalidOperationException($"Invalid facing value '{Facing}' in {nameof(CorpseSnapshot)}.");
        }

        if (Offset is null)
        {
            throw new InvalidOperationException($"{nameof(CorpseSnapshot)} requires a non-null {nameof(Offset)}.");
        }

        if (Scale is null)
        {
            throw new InvalidOperationException($"{nameof(CorpseSnapshot)} requires a non-null {nameof(Scale)}.");
        }

        Offset.Validate();
        Scale.Validate();
    }
}

/// <summary>
/// Compact versioned persistence payload owned by an <c>OwnershipSpawner</c>.
/// </summary>
public sealed record OwnershipSpawnerState(
    int SchemaVersion,
    Guid PawnId,
    bool IsAlive,
    PositionSnapshot? LastPosition = null,
    PawnSnapshot? Pawn = null,
    CorpseSnapshot? Corpse = null)
{
    public const int CurrentSchemaVersion = 1;

    /// <summary>
    /// Validates schema version, identity, position bounds, and life-state invariants.
    /// </summary>
    public void Validate()
    {
        if (SchemaVersion != CurrentSchemaVersion)
        {
            throw new InvalidOperationException(
                $"Unsupported ownership spawner schema version {SchemaVersion}; expected {CurrentSchemaVersion}.");
        }

        if (PawnId == Guid.Empty)
        {
            throw new InvalidOperationException("Ownership spawner state requires a non-empty UUID PawnId.");
        }

        LastPosition?.Validate();

        if (IsAlive)
        {
            if (Pawn is null)
            {
                throw new InvalidOperationException(
                    $"Alive ownership spawner state '{PawnId}' requires a non-null {nameof(Pawn)} snapshot.");
            }

            if (Corpse is not null)
            {
                throw new InvalidOperationException(
                    $"Alive ownership spawner state '{PawnId}' cannot retain a {nameof(Corpse)} snapshot.");
            }

            PawnSnapshotSerializer.Validate(Pawn);
            if (Pawn.Id != PawnId)
            {
                throw new InvalidOperationException(
                    $"Ownership spawner UUID '{PawnId}' does not match pawn snapshot Id '{Pawn.Id}'.");
            }

            return;
        }

        if (Pawn is not null)
        {
            throw new InvalidOperationException(
                $"Defeated ownership spawner state '{PawnId}' cannot retain a live {nameof(Pawn)} snapshot.");
        }

        Corpse?.Validate();
    }
}

/// <summary>
/// Engine-free JSON serializer and validator for <see cref="OwnershipSpawnerState"/> payloads.
/// </summary>
public static class OwnershipSpawnerStateSerializer
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>
    /// Validates and serializes <paramref name="state"/> into JSON text.
    /// </summary>
    public static string Serialize(OwnershipSpawnerState state)
    {
        Validate(state);
        return JsonSerializer.Serialize(state, SerializerOptions);
    }

    /// <summary>
    /// Deserializes and validates an <see cref="OwnershipSpawnerState"/> JSON payload.
    /// </summary>
    public static OwnershipSpawnerState Deserialize(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        OwnershipSpawnerState? state = JsonSerializer.Deserialize<OwnershipSpawnerState>(json, SerializerOptions)
            ?? throw new InvalidOperationException("Deserialized ownership spawner state was null.");
        Validate(state);
        return state;
    }

    /// <summary>
    /// Validates <paramref name="state"/> invariants.
    /// </summary>
    public static void Validate(OwnershipSpawnerState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.Validate();
    }
}

/// <summary>
/// Standalone key-value store persisting serialized <see cref="OwnershipSpawnerState"/> JSON payloads across scene reloads.
/// </summary>
public sealed class OwnershipSpawnerStateStore
{
    private static readonly JsonSerializerOptions StoreSerializerOptions = new()
    {
        WriteIndented = true,
    };

    private readonly Dictionary<string, string> _entries = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Number of stored spawner state entries.
    /// </summary>
    public int Count => _entries.Count;

    /// <summary>
    /// Builds a deterministic persistence key from scene scope and spawner ID.
    /// </summary>
    public static string BuildKey(string sceneScope, string spawnId)
    {
        if (string.IsNullOrWhiteSpace(sceneScope))
        {
            throw new ArgumentException("Scene scope cannot be null or whitespace.", nameof(sceneScope));
        }

        if (string.IsNullOrWhiteSpace(spawnId))
        {
            throw new ArgumentException("Spawn ID cannot be null or whitespace.", nameof(spawnId));
        }

        return $"{sceneScope.Trim()}::{spawnId.Trim()}";
    }

    /// <summary>
    /// Validates and stores the serialized JSON of <paramref name="state"/> under <paramref name="key"/>.
    /// </summary>
    public void Save(string key, OwnershipSpawnerState state)
    {
        string normalizedKey = NormalizeKey(key);
        _entries[normalizedKey] = OwnershipSpawnerStateSerializer.Serialize(state);
    }

    /// <summary>
    /// Attempts to deserialize and validate the stored state for <paramref name="key"/>.
    /// </summary>
    public bool TryLoad(string key, out OwnershipSpawnerState? state)
    {
        if (!TryGetJson(key, out string? json) || json is null)
        {
            state = null;
            return false;
        }

        state = OwnershipSpawnerStateSerializer.Deserialize(json);
        return true;
    }

    /// <summary>
    /// Attempts to retrieve the raw serialized JSON stored under <paramref name="key"/>.
    /// </summary>
    public bool TryGetJson(string key, out string? json)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            json = null;
            return false;
        }

        return _entries.TryGetValue(key.Trim(), out json);
    }

    /// <summary>
    /// Removes the entry for <paramref name="key"/> if present.
    /// </summary>
    public bool Remove(string key) => !string.IsNullOrWhiteSpace(key) && _entries.Remove(key.Trim());

    /// <summary>
    /// Clears all stored spawner states.
    /// </summary>
    public void Clear() => _entries.Clear();

    /// <summary>
    /// Serializes all stored spawner state entries to JSON text.
    /// </summary>
    public string Serialize() => JsonSerializer.Serialize(_entries, StoreSerializerOptions);

    /// <summary>
    /// Deserializes and validates every entry into the store atomically, leaving existing state untouched if validation fails.
    /// </summary>
    public void LoadSerialized(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        Dictionary<string, string> decoded = JsonSerializer.Deserialize<Dictionary<string, string>>(json, StoreSerializerOptions)
            ?? throw new InvalidOperationException("Deserialized ownership spawner store payload was null.");

        var validated = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach ((string key, string? entryJson) in decoded)
        {
            string normalizedKey = NormalizeKey(key);
            OwnershipSpawnerState state = OwnershipSpawnerStateSerializer.Deserialize(entryJson ?? string.Empty);
            validated[normalizedKey] = OwnershipSpawnerStateSerializer.Serialize(state);
        }

        _entries.Clear();
        foreach ((string key, string entryJson) in validated)
        {
            _entries[key] = entryJson;
        }
    }

    private static string NormalizeKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Persistence key cannot be null or whitespace.", nameof(key));
        }

        return key.Trim();
    }
}
