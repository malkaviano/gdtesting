using System.Text.Json;
using System.Text.Json.Serialization;

namespace GdTesting.Simulation.Persistence;

/// <summary>
/// Engine-free JSON serializer and validator for polymorphic <see cref="PawnSnapshot"/> payloads.
/// </summary>
public static class PawnSnapshotSerializer
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>
    /// Validates and serializes <paramref name="snapshot"/> into JSON text.
    /// </summary>
    public static string Serialize(PawnSnapshot snapshot)
    {
        Validate(snapshot);
        return JsonSerializer.Serialize(snapshot, SerializerOptions);
    }

    /// <summary>
    /// Deserializes and validates a <see cref="PawnSnapshot"/> JSON payload.
    /// </summary>
    public static PawnSnapshot Deserialize(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        PawnSnapshot? snapshot = JsonSerializer.Deserialize<PawnSnapshot>(json, SerializerOptions)
            ?? throw new InvalidOperationException("Deserialized pawn snapshot was null.");
        Validate(snapshot);
        return snapshot;
    }

    /// <summary>
    /// Validates schema version, pawn invariants, and any attached controller payload.
    /// </summary>
    public static void Validate(PawnSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.SchemaVersion != PawnSnapshot.CurrentSchemaVersion)
        {
            throw new InvalidOperationException(
                $"Unsupported pawn snapshot schema version {snapshot.SchemaVersion}; expected {PawnSnapshot.CurrentSchemaVersion}.");
        }

        if (snapshot.Id == Guid.Empty)
        {
            throw new InvalidOperationException("Pawn snapshot requires a non-empty UUID Id.");
        }

        if (snapshot.Health is null)
        {
            throw new InvalidOperationException("Pawn snapshot is missing health data.");
        }

        HealthSnapshot health = snapshot.Health;
        if (health.Max <= 0 || health.Current < 0 || health.Current > health.Max)
        {
            throw new InvalidOperationException(
                $"Invalid health bounds in pawn snapshot: {health.Current}/{health.Max}.");
        }

        if (!Enum.IsDefined(snapshot.Facing))
        {
            throw new InvalidOperationException($"Invalid facing value '{snapshot.Facing}' in pawn snapshot.");
        }

        double cooldown = snapshot.AttackCooldownRemainingSeconds;
        if (!double.IsFinite(cooldown) || cooldown < 0.0)
        {
            throw new InvalidOperationException(
                $"Invalid cooldown value {cooldown} in pawn snapshot.");
        }

        if (snapshot.EquippedWeaponPath is null)
        {
            throw new InvalidOperationException("Pawn snapshot requires a non-null EquippedWeaponPath.");
        }

        snapshot.Controller?.Validate();
    }
}
