using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Equipment;

namespace GdTesting.Simulation.Weapons;

/// <summary>
/// Strongly-typed, fail-fast weapon or off-hand catalog entry pairing combat moveset, slot occupancy, and presentation assets.
/// </summary>
public sealed class WeaponDefinition
{
    public const string DefaultScenePath = "res://scenes/equipment/equipped_weapon.tscn";

    public WeaponId Id { get; }
    public string Name { get; }
    public string Type { get; }
    public WeaponKind Kind { get; }
    public WeaponPosition Position { get; }
    public double CooldownSeconds { get; }
    public float EngagementRange { get; }
    public IReadOnlyList<AttackMove> PrimaryMoves { get; }
    public IReadOnlyList<AttackMove> SecondaryMoves { get; }
    public string? SpriteFramesPath { get; }
    public string ScenePath { get; }
    public ProjectileEmitterSpec? ProjectileEmitter { get; }
    public CardinalOffsets? CastTipOffsets { get; }

    public WeaponDefinition(
        WeaponId id,
        string name,
        string type,
        WeaponKind kind,
        WeaponPosition position,
        double cooldownSeconds,
        float engagementRange,
        IReadOnlyList<AttackMove> primaryMoves,
        IReadOnlyList<AttackMove>? secondaryMoves,
        string? spriteFramesPath,
        string scenePath = DefaultScenePath,
        ProjectileEmitterSpec? projectileEmitter = null,
        CardinalOffsets? castTipOffsets = null)
    {
        if (id == WeaponId.None || !Enum.IsDefined(id))
        {
            throw new ArgumentException($"Catalog weapon definition requires a valid non-None {nameof(WeaponId)}.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Weapon name cannot be empty.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(type))
        {
            throw new ArgumentException("Weapon type cannot be empty.", nameof(type));
        }

        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentException($"Weapon '{id}' cannot use undefined {nameof(WeaponKind)}.", nameof(kind));
        }

        if (!Enum.IsDefined(position))
        {
            throw new ArgumentOutOfRangeException(nameof(position), position, "Unsupported weapon slot position.");
        }

        if (position != WeaponPosition.OFF && kind == WeaponKind.Unarmed)
        {
            throw new ArgumentException($"Main/Both-hand weapon '{id}' cannot use {WeaponKind.Unarmed}.", nameof(kind));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(cooldownSeconds);
        ArgumentOutOfRangeException.ThrowIfNegative(engagementRange);
        ArgumentNullException.ThrowIfNull(primaryMoves);

        if (position != WeaponPosition.OFF && string.IsNullOrWhiteSpace(spriteFramesPath))
        {
            throw new ArgumentException("SpriteFrames path cannot be empty for main or two-handed weapons.", nameof(spriteFramesPath));
        }

        if (string.IsNullOrWhiteSpace(scenePath))
        {
            throw new ArgumentException("Weapon scene path cannot be empty.", nameof(scenePath));
        }

        AttackMove[] primary = primaryMoves.Where(move => move is not null).ToArray();
        AttackMove[] secondary = (secondaryMoves ?? []).Where(move => move is not null).ToArray();
        if (position != WeaponPosition.OFF && primary.Length == 0 && secondary.Length == 0)
        {
            throw new InvalidOperationException(
                $"Weapon '{id}' ({kind}) requires at least one primary or secondary attack move.");
        }

        ValidateMoves(id, primary.Concat(secondary), projectileEmitter, castTipOffsets);

        Id = id;
        Name = name;
        Type = type;
        Kind = kind;
        Position = position;
        CooldownSeconds = cooldownSeconds;
        EngagementRange = engagementRange;
        PrimaryMoves = primary;
        SecondaryMoves = secondary;
        SpriteFramesPath = spriteFramesPath;
        ScenePath = scenePath;
        ProjectileEmitter = projectileEmitter;
        CastTipOffsets = castTipOffsets;
    }

    /// <summary>
    /// Instantiates a standalone runtime simulation <see cref="Weapon"/> matching this definition.
    /// </summary>
    public Weapon CreateWeapon() =>
        Position == WeaponPosition.OFF || (PrimaryMoves.Count == 0 && SecondaryMoves.Count == 0)
            ? new UnarmedWeapon()
            : new ConfiguredWeapon(Kind, CooldownSeconds, PrimaryMoves, SecondaryMoves, EngagementRange);

    private static void ValidateMoves(
        WeaponId id,
        IEnumerable<AttackMove> moves,
        ProjectileEmitterSpec? projectileEmitter,
        CardinalOffsets? castTipOffsets)
    {
        foreach (AttackMove move in moves)
        {
            if (string.IsNullOrWhiteSpace(move.AnimationPrefix))
            {
                throw new InvalidOperationException($"Weapon '{id}' has a move with an empty animation prefix.");
            }

            if (move.DurationSeconds <= 0.0)
            {
                throw new InvalidOperationException(
                    $"Weapon '{id}' move '{move.AnimationPrefix}' requires positive {nameof(AttackMove.DurationSeconds)}.");
            }

            if (move.Effects.Count == 0)
            {
                throw new InvalidOperationException(
                    $"Weapon '{id}' move '{move.AnimationPrefix}' requires at least one effect.");
            }

            foreach (AttackEffect effect in move.Effects)
            {
                if (effect.TriggerTimeSeconds < 0.0 || effect.TriggerTimeSeconds >= move.DurationSeconds)
                {
                    throw new InvalidOperationException(
                        $"Weapon '{id}' move '{move.AnimationPrefix}' effect requires trigger time in [0, {move.DurationSeconds}).");
                }

                if (effect is IContinuousMeleeEffect continuous
                    && continuous.ActiveEndSeconds > move.DurationSeconds + 0.0001)
                {
                    throw new InvalidOperationException(
                        $"Weapon '{id}' move '{move.AnimationPrefix}' continuous effect window exceeds move duration {move.DurationSeconds} s.");
                }

                if (effect is ProjectileShotEffect shot)
                {
                    if (shot.Projectile.Speed <= 0.0f || shot.Projectile.LifetimeSeconds <= 0.0)
                    {
                        throw new InvalidOperationException(
                            $"Weapon '{id}' move '{move.AnimationPrefix}' projectile requires positive speed and lifetime.");
                    }

                    if (projectileEmitter is null)
                    {
                        throw new InvalidOperationException(
                            $"Weapon '{id}' move '{move.AnimationPrefix}' uses {nameof(ProjectileShotEffect)} without a configured emitter.");
                    }
                }

                if (effect is CastReleaseEffect && castTipOffsets is null)
                {
                    throw new InvalidOperationException(
                        $"Weapon '{id}' move '{move.AnimationPrefix}' uses {nameof(CastReleaseEffect)} without configured {nameof(CastTipOffsets)}.");
                }
            }
        }
    }
}
