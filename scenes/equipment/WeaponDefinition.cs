using Godot;
using GdTesting.Scenes.Weapons;

namespace GdTesting.Scenes.Equipment;

/// <summary>Inventory metadata shared by every equipped instance of an authored stance.</summary>
public sealed record WeaponDefinition(string Name, string Type, WeaponPosition Position, string CombatProfile, string Scene)
{
    private const string DefaultScene = "res://scenes/equipment/equipped_weapon.tscn";
    private static readonly Dictionary<string, (Json Source, WeaponDefinition Definition, WeaponProfile Profile)> AuthoredCache = new();

    public static WeaponDefinition Read(Json resource)
    {
        ArgumentNullException.ThrowIfNull(resource);
        using Variant rawData = resource.Data;
        if (rawData.VariantType != Variant.Type.Dictionary)
        {
            throw new InvalidOperationException($"Invalid weapon definition in '{resource.ResourcePath}'.");
        }

        using Godot.Collections.Dictionary data = rawData.AsGodotDictionary();
        string name = ReadRequiredString(data, nameof(Name), resource.ResourcePath);
        string type = ReadRequiredString(data, nameof(Type), resource.ResourcePath);
        string positionText = ReadRequiredString(data, nameof(Position), resource.ResourcePath);
        if (!Enum.TryParse<WeaponPosition>(positionText, ignoreCase: false, out WeaponPosition position)
            || !Enum.IsDefined(position))
        {
            throw new InvalidOperationException($"Invalid weapon position '{positionText}' in '{resource.ResourcePath}'.");
        }

        string combatProfile = ReadRequiredString(data, nameof(CombatProfile), resource.ResourcePath);
        string scene = ReadRequiredString(data, nameof(Scene), resource.ResourcePath);
        return new WeaponDefinition(name, type, position, combatProfile, scene);
    }

    public static WeaponDefinition For(WeaponProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (profile.EquipmentDefinition is not { } json)
        {
            // Programmatically built combat profiles can also be equipped.
            return new(profile.Kind.ToString(), profile.Kind.ToString(), WeaponPosition.MAIN, profile.ResourcePath, DefaultScene);
        }

        if (!string.IsNullOrEmpty(json.ResourcePath)
            && AuthoredCache.TryGetValue(json.ResourcePath, out var cached)
            && ReferenceEquals(cached.Source, json)
            && ReferenceEquals(cached.Profile, profile))
        {
            return cached.Definition;
        }

        var definition = Read(json);
        if (profile.ResourcePath.Length > 0 && definition.CombatProfile != profile.ResourcePath)
        {
            throw new InvalidOperationException($"Weapon definition '{json.ResourcePath}' points to a different combat profile.");
        }

        return definition;
    }

    public static WeaponProfile LoadProfile(Json json)
    {
        ArgumentNullException.ThrowIfNull(json);
        string path = json.ResourcePath;
        if (!string.IsNullOrEmpty(path)
            && AuthoredCache.TryGetValue(path, out var cached)
            && ReferenceEquals(cached.Source, json)
            && GodotObject.IsInstanceValid(cached.Profile))
        {
            return cached.Profile;
        }

        WeaponDefinition definition = Read(json);
        var profile = GD.Load<WeaponProfile>(definition.CombatProfile);
        if (profile is null || profile.EquipmentDefinition != json)
        {
            throw new InvalidOperationException($"Missing or mismatched combat profile for '{path}'.");
        }

        if (!string.IsNullOrEmpty(path))
        {
            AuthoredCache[path] = (json, definition, profile);
        }

        return profile;
    }

    private static string ReadRequiredString(Godot.Collections.Dictionary data, string key, string resourcePath)
    {
        if (!data.TryGetValue(key, out Variant value))
        {
            throw new InvalidOperationException($"Missing or non-string '{key}' in weapon definition '{resourcePath}'.");
        }

        using (value)
        {
            if (value.VariantType != Variant.Type.String)
            {
                throw new InvalidOperationException($"Missing or non-string '{key}' in weapon definition '{resourcePath}'.");
            }

            string text = value.AsString();
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new InvalidOperationException($"Empty '{key}' in weapon definition '{resourcePath}'.");
            }

            return text;
        }
    }
}
