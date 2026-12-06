namespace GdTesting.Simulation.Equipment;

/// <summary>
/// Immutable catalog entry describing an equippable armor piece and its directional overlay asset.
/// </summary>
public sealed class ArmorDefinition
{
    public ArmorDefinition(ArmorId id, string name, ArmorPosition position, string overlayTexturePath)
    {
        if (id == ArmorId.None || !Enum.IsDefined(id))
        {
            throw new ArgumentOutOfRangeException(nameof(id), id, "Armor definition requires a concrete ArmorId.");
        }

        if (!Enum.IsDefined(position))
        {
            throw new ArgumentOutOfRangeException(nameof(position), position, "Unsupported armor slot position.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Armor name is required.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(overlayTexturePath))
        {
            throw new ArgumentException("Overlay texture path is required.", nameof(overlayTexturePath));
        }

        Id = id;
        Name = name;
        Position = position;
        OverlayTexturePath = overlayTexturePath;
    }

    public ArmorId Id { get; }
    public string Name { get; }
    public ArmorPosition Position { get; }
    public string OverlayTexturePath { get; }
}
