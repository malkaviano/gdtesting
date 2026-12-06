namespace GdTesting.Simulation.Equipment;

/// <summary>
/// Authoritative catalog of armor definitions shared by pure simulation and Godot presentation.
/// </summary>
public static class ArmorCatalog
{
    private static readonly Dictionary<ArmorId, ArmorDefinition> Entries = BuildCatalog();

    public static IReadOnlyCollection<ArmorDefinition> All => Entries.Values;

    public static ArmorDefinition Get(ArmorId id)
    {
        if (TryGet(id, out ArmorDefinition? definition))
        {
            return definition!;
        }

        throw new ArgumentOutOfRangeException(nameof(id), id, $"No armor registered for id '{id}'.");
    }

    public static bool TryGet(ArmorId id, out ArmorDefinition? definition)
    {
        if (id == ArmorId.None)
        {
            definition = null;
            return false;
        }

        return Entries.TryGetValue(id, out definition);
    }

    public static IReadOnlyList<ArmorDefinition> ForPosition(ArmorPosition position)
    {
        if (!Enum.IsDefined(position))
        {
            throw new ArgumentOutOfRangeException(nameof(position), position, "Unsupported armor slot position.");
        }

        return [.. Entries.Values.Where(def => def.Position == position)];
    }

    private static Dictionary<ArmorId, ArmorDefinition> BuildCatalog()
    {
        ArmorDefinition[] definitions =
        [
            new ArmorDefinition(ArmorId.Hood, "Cloth Hood", ArmorPosition.HELMET, "res://assets/sprites/helmet_hood_32x32.png"),
            new ArmorDefinition(ArmorId.Cap, "Leather Cap", ArmorPosition.HELMET, "res://assets/sprites/helmet_cap_32x32.png"),
            new ArmorDefinition(ArmorId.FullHelm, "Full Helm", ArmorPosition.HELMET, "res://assets/sprites/helmet_full_32x32.png"),
            new ArmorDefinition(ArmorId.LeatherArmor, "Leather Armor", ArmorPosition.CUIRASS, "res://assets/sprites/cuirass_leather_32x32.png", "res://assets/sprites/cuirass_leather_sleeves.png"),
            new ArmorDefinition(ArmorId.PlateArmor, "Plate Armor", ArmorPosition.CUIRASS, "res://assets/sprites/cuirass_plate_32x32.png", "res://assets/sprites/cuirass_plate_sleeves.png"),
            new ArmorDefinition(ArmorId.LeatherPants, "Leather Pants", ArmorPosition.GREAVES, "res://assets/sprites/pants_leather_lut.png"),
            new ArmorDefinition(ArmorId.PlatePants, "Plate Pants", ArmorPosition.GREAVES, "res://assets/sprites/pants_plate_lut.png"),
            new ArmorDefinition(ArmorId.IronBoots, "Iron Boots", ArmorPosition.BOOTS, "res://assets/sprites/boots_iron_lut.png"),
            new ArmorDefinition(ArmorId.RangerBoots, "Ranger Boots", ArmorPosition.BOOTS, "res://assets/sprites/boots_ranger_lut.png"),
        ];

        var map = new Dictionary<ArmorId, ArmorDefinition>(definitions.Length);
        foreach (ArmorDefinition definition in definitions)
        {
            map.Add(definition.Id, definition);
        }

        return map;
    }
}
