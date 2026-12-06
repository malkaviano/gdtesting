namespace GdTesting.Simulation.Equipment;

/// <summary>
/// Active equipped armor IDs across the four humanoid armor slots.
/// </summary>
public sealed record ArmorLoadout(
    ArmorId Helmet = ArmorId.None,
    ArmorId Cuirass = ArmorId.None,
    ArmorId Greaves = ArmorId.None,
    ArmorId Boots = ArmorId.None)
{
    public static ArmorLoadout Empty { get; } = new();

    public ArmorId Get(ArmorPosition position) => position switch
    {
        ArmorPosition.HELMET => Helmet,
        ArmorPosition.CUIRASS => Cuirass,
        ArmorPosition.GREAVES => Greaves,
        ArmorPosition.BOOTS => Boots,
        _ => throw new ArgumentOutOfRangeException(nameof(position), position, "Unsupported armor slot position."),
    };

    public ArmorLoadout With(ArmorPosition position, ArmorId armorId) => position switch
    {
        ArmorPosition.HELMET => this with { Helmet = armorId },
        ArmorPosition.CUIRASS => this with { Cuirass = armorId },
        ArmorPosition.GREAVES => this with { Greaves = armorId },
        ArmorPosition.BOOTS => this with { Boots = armorId },
        _ => throw new ArgumentOutOfRangeException(nameof(position), position, "Unsupported armor slot position."),
    };
}
