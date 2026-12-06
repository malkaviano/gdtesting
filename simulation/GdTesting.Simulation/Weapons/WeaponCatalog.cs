using System.Numerics;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Equipment;

namespace GdTesting.Simulation.Weapons;

/// <summary>
/// Explicit, strongly-typed catalog of every atomic weapon and off-hand item in the game.
/// </summary>
public static class WeaponCatalog
{
    private static readonly AttackMove LongswordSlash = new(
        AnimationNames.Attack,
        0.36666666666666664,
        AttackMotion.None,
        new MeleeStrikeEffect(0.09166666666666666, 5.0f, 15.0f, Damage: 1, Knockback: 0.0f));

    private static readonly AttackMove LongswordThrust = new(
        AnimationNames.Thrust,
        0.30,
        new AttackMotion(0.05, 0.10, 8.0f),
        new SweptMeleeEffect(0.05, 12.0f, 10.0f, ActiveDurationSeconds: 0.10, Damage: 1, Knockback: 0.0f));

    private static readonly AttackMove AxeCut = new(
        AnimationNames.Attack,
        0.36666666666666664,
        AttackMotion.None,
        new MeleeStrikeEffect(0.09166666666666666, 6.0f, 14.0f, Damage: 1, Knockback: 4.0f));

    private static readonly AttackMove AxeOverheadChop = new(
        AnimationNames.OverheadSlam,
        0.50,
        new AttackMotion(0.125, 0.05, 5.0f),
        new MeleeStrikeEffect(0.175, 8.0f, 12.0f, Damage: 2, Knockback: 8.0f));

    private static readonly AttackMove MaceSwing = new(
        AnimationNames.Attack,
        0.36666666666666664,
        AttackMotion.None,
        new MeleeStrikeEffect(0.09166666666666666, 5.0f, 15.0f, Damage: 1, Knockback: 6.0f));

    private static readonly AttackMove MaceOverheadSlam = new(
        AnimationNames.OverheadSlam,
        0.50,
        new AttackMotion(0.125, 0.075, 5.0f),
        new MeleeStrikeEffect(0.20, 6.0f, 13.0f, Damage: 2, Knockback: 12.0f));

    public static IReadOnlyDictionary<WeaponId, WeaponDefinition> All { get; } = BuildCatalog();

    /// <summary>
    /// Returns the strongly-typed <see cref="WeaponDefinition"/> registered for <paramref name="id"/>.
    /// </summary>
    public static WeaponDefinition Get(WeaponId id)
    {
        if (!All.TryGetValue(id, out WeaponDefinition? definition))
        {
            throw new ArgumentOutOfRangeException(nameof(id), id, $"No weapon registered in {nameof(WeaponCatalog)} for '{id}'.");
        }

        return definition;
    }

    /// <summary>
    /// Resolves <paramref name="id"/> when it names a catalog item; returns <see langword="false"/> for <see cref="WeaponId.None"/>.
    /// </summary>
    public static bool TryGet(WeaponId id, out WeaponDefinition? definition) =>
        All.TryGetValue(id, out definition);

    /// <summary>
    /// Instantiates a standalone simulation <see cref="Weapon"/> for <paramref name="id"/> (<see cref="UnarmedWeapon"/> when <see cref="WeaponId.None"/>).
    /// </summary>
    public static Weapon CreateWeapon(WeaponId id) =>
        id == WeaponId.None ? new UnarmedWeapon() : Get(id).CreateWeapon();

    /// <summary>
    /// Composes a combat <see cref="WeaponLoadout"/> from atomic <paramref name="mainId"/> and <paramref name="offId"/> catalog IDs.
    /// </summary>
    public static WeaponLoadout ResolveLoadout(WeaponId mainId, WeaponId offId = WeaponId.None)
    {
        WeaponDefinition? main = mainId == WeaponId.None ? null : Get(mainId);
        WeaponDefinition? off = offId == WeaponId.None ? null : Get(offId);
        return ResolveLoadout(main, off);
    }

    /// <summary>
    /// Composes a combat <see cref="WeaponLoadout"/> and resolves sprite/emitter properties from <paramref name="main"/> and <paramref name="off"/>.
    /// </summary>
    public static WeaponLoadout ResolveLoadout(WeaponDefinition? main, WeaponDefinition? off = null)
    {
        if (main is { Position: WeaponPosition.OFF })
        {
            throw new InvalidOperationException($"Off-hand item '{main.Name}' ({main.Id}) cannot occupy the main slot.");
        }

        if (off is { Position: not WeaponPosition.OFF })
        {
            throw new InvalidOperationException($"Item '{off.Name}' ({off.Id}) has position {off.Position} and cannot occupy the off-hand slot.");
        }

        if (main is { Position: WeaponPosition.BOTH } && off is not null)
        {
            throw new InvalidOperationException($"Two-handed weapon '{main.Name}' ({main.Id}) cannot be combined with off-hand '{off.Name}'.");
        }

        if (main is null && off is null)
        {
            return WeaponLoadout.Empty;
        }

        if (main is null)
        {
            return new WeaponLoadout(null, off, new UnarmedWeapon(), WeaponSpriteCatalog.Resolve(WeaponId.None, off!.Id), null, null);
        }

        if (main.Position == WeaponPosition.BOTH)
        {
            return new WeaponLoadout(
                main,
                null,
                main.CreateWeapon(),
                WeaponSpriteCatalog.Resolve(main.Id, WeaponId.None, main.SpriteFramesPath),
                main.ProjectileEmitter,
                main.CastTipOffsets);
        }

        IReadOnlyList<AttackMove> secondary = off is { SecondaryMoves.Count: > 0 } ? off.SecondaryMoves : main.SecondaryMoves;
        ProjectileEmitterSpec? emitter = off?.ProjectileEmitter ?? main.ProjectileEmitter;
        CardinalOffsets? castTips = main.CastTipOffsets ?? off?.CastTipOffsets;
        Weapon weapon = new ConfiguredWeapon(main.Kind, main.CooldownSeconds, main.PrimaryMoves, secondary, main.EngagementRange);
        string? spriteFramesPath = WeaponSpriteCatalog.Resolve(main.Id, off?.Id ?? WeaponId.None, main.SpriteFramesPath);
        return new WeaponLoadout(main, off, weapon, spriteFramesPath, emitter, castTips);
    }

    private static IReadOnlyDictionary<WeaponId, WeaponDefinition> BuildCatalog()
    {
        WeaponDefinition[] definitions =
        [
            new(
                WeaponId.Longsword,
                name: "Longsword",
                type: "Longsword",
                WeaponKind.Longsword,
                WeaponPosition.MAIN,
                cooldownSeconds: 0.15,
                engagementRange: 14.0f,
                [LongswordSlash],
                [LongswordThrust],
                "res://assets/sprites/character_1h_longsword_frames.tres"),

            new(
                WeaponId.Axe,
                name: "Axe",
                type: "Axe",
                WeaponKind.Longsword,
                WeaponPosition.MAIN,
                cooldownSeconds: 0.18,
                engagementRange: 14.0f,
                [AxeCut],
                [AxeOverheadChop],
                "res://assets/sprites/character_1h_axe_frames.tres"),

            new(
                WeaponId.Mace,
                name: "Mace",
                type: "Mace",
                WeaponKind.Longsword,
                WeaponPosition.MAIN,
                cooldownSeconds: 0.15,
                engagementRange: 14.0f,
                [MaceSwing],
                [MaceOverheadSlam],
                "res://assets/sprites/character_1h_mace_frames.tres"),

            new(
                WeaponId.OakShield,
                name: "Oak Shield",
                type: "Shield",
                WeaponKind.Unarmed,
                WeaponPosition.OFF,
                cooldownSeconds: 0.0,
                engagementRange: 0.0f,
                [],
                null,
                spriteFramesPath: null),

            new(
                WeaponId.KiteShield,
                name: "Kite Shield",
                type: "Shield",
                WeaponKind.Unarmed,
                WeaponPosition.OFF,
                cooldownSeconds: 0.0,
                engagementRange: 0.0f,
                [],
                null,
                spriteFramesPath: null),

            new(
                WeaponId.Dagger,
                name: "Dagger",
                type: "Dagger",
                WeaponKind.Unarmed,
                WeaponPosition.OFF,
                cooldownSeconds: 0.0,
                engagementRange: 0.0f,
                [],
                [
                    new AttackMove(
                        AnimationNames.SwipeThrow,
                        0.50,
                        new AttackMotion(0.075, 0.075, 4.0f),
                        [
                            new MeleeStrikeEffect(0.075, 5.0f, 15.0f, Damage: 1, Knockback: 6.0f),
                            new ProjectileShotEffect(0.225, new ProjectileSpec(210.0f, 1.4, Damage: 1, Knockback: 4.0f)),
                        ]),
                ],
                spriteFramesPath: null,
                projectileEmitter: new CardinalMuzzleEmitterSpec(
                    "res://scenes/projectiles/thrown_dagger.tscn",
                    new CardinalOffsets(
                        Down: new Vector2(6.0f, -5.0f),
                        Left: new Vector2(-12.0f, -12.0f),
                        Right: new Vector2(12.0f, -12.0f),
                        Up: new Vector2(-6.0f, -24.0f)))),

            new(
                WeaponId.Shortsword,
                name: "Shortsword",
                type: "Shortsword",
                WeaponKind.Unarmed,
                WeaponPosition.OFF,
                cooldownSeconds: 0.0,
                engagementRange: 0.0f,
                [],
                [
                    new AttackMove(
                        AnimationNames.PairedCut,
                        0.40,
                        new AttackMotion(0.10, 0.05, 5.0f),
                        new MeleeStrikeEffect(0.15, 7.0f, 11.0f, Damage: 2, Knockback: 0.0f)),
                ],
                spriteFramesPath: null),

            new(
                WeaponId.Crossbow,
                name: "Crossbow",
                type: "Crossbow",
                WeaponKind.Crossbow,
                WeaponPosition.BOTH,
                cooldownSeconds: 0.35,
                engagementRange: 110.0f,
                [
                    new AttackMove(
                        AnimationNames.Attack,
                        0.38333333333333336,
                        AttackMotion.None,
                        new ProjectileShotEffect(0.09166666666666666, new ProjectileSpec(180.0f, 3.0, Damage: 1, Knockback: 0.0f))),
                ],
                [
                    new AttackMove(
                        AnimationNames.BackstepShot,
                        0.475,
                        new AttackMotion(0.075, 0.10, -24.0f),
                        new ProjectileShotEffect(0.25, new ProjectileSpec(180.0f, 3.0, Damage: 1, Knockback: 0.0f))),
                ],
                "res://assets/sprites/character_xbow_frames.tres",
                projectileEmitter: new CardinalMuzzleEmitterSpec(
                    "res://scenes/projectiles/crossbow_bolt.tscn",
                    new CardinalOffsets(
                        Down: new Vector2(-4.0f, -4.0f),
                        Left: new Vector2(-15.0f, -12.0f),
                        Right: new Vector2(14.0f, -12.0f),
                        Up: new Vector2(4.0f, -27.0f)))),

            new(
                WeaponId.Greatsword,
                name: "Greatsword",
                type: "Greatsword",
                WeaponKind.Greatsword,
                WeaponPosition.BOTH,
                cooldownSeconds: 0.20,
                engagementRange: 20.0f,
                [
                    new AttackMove(
                        AnimationNames.Attack,
                        0.5333333333333333,
                        AttackMotion.None,
                        new MeleeStrikeEffect(0.20833333333333337, 6.0f, 20.0f, Damage: 1, Knockback: 0.0f)),
                ],
                [
                    new AttackMove(
                        AnimationNames.Whirlwind,
                        0.4583333333333333,
                        AttackMotion.None,
                        new MeleeStrikeEffect(0.19166666666666668, 0.0f, 29.0f, Damage: 1, Knockback: 0.0f, EffectOrigin.BodyCenter)),
                ],
                "res://assets/sprites/character_2h_greatsword_frames.tres"),

            new(
                WeaponId.Warhammer,
                name: "Warhammer",
                type: "Warhammer",
                WeaponKind.Greatsword,
                WeaponPosition.BOTH,
                cooldownSeconds: 0.25,
                engagementRange: 18.0f,
                [
                    new AttackMove(
                        AnimationNames.Attack,
                        0.5333333333333333,
                        AttackMotion.None,
                        new MeleeStrikeEffect(0.20833333333333337, 6.0f, 18.0f, Damage: 1, Knockback: 8.0f)),
                ],
                [
                    new AttackMove(
                        AnimationNames.GroundSlam,
                        0.60,
                        new AttackMotion(0.125, 0.075, 5.0f),
                        [
                            new MeleeStrikeEffect(0.20, 8.0f, 12.0f, Damage: 2, Knockback: 12.0f),
                            new ShockwaveEffect(0.25, 8.0f, 24.0f, damage: 1, knockback: 10.0f),
                        ]),
                ],
                "res://assets/sprites/character_2h_warhammer_frames.tres"),

            new(
                WeaponId.BearClaws,
                name: "Bear Claws",
                type: "Claws",
                WeaponKind.BearClaws,
                WeaponPosition.MAIN,
                cooldownSeconds: 0.60,
                engagementRange: 5.0f,
                [
                    new AttackMove(
                        AnimationNames.Attack,
                        1.10,
                        AttackMotion.None,
                        new MeleeStrikeEffect(0.40, 1.0f, 8.0f, Damage: 1, Knockback: 12.0f)),
                ],
                null,
                "res://assets/sprites/brown_bear_frames.tres"),

            new(
                WeaponId.WolfBite,
                name: "Wolf Bite",
                type: "Bite",
                WeaponKind.WolfBite,
                WeaponPosition.MAIN,
                cooldownSeconds: 0.50,
                engagementRange: 10.0f,
                [
                    new AttackMove(
                        AnimationNames.Attack,
                        0.80,
                        new AttackMotion(0.24, 0.14, 10.0f),
                        new SweptMeleeEffect(0.24, 0.0f, 6.0f, ActiveDurationSeconds: 0.14, Damage: 1, Knockback: 6.0f)),
                ],
                null,
                "res://assets/sprites/wolf_frames.tres"),

            new(
                WeaponId.SpiderVenom,
                name: "Spider Venom",
                type: "Venom",
                WeaponKind.SpiderVenom,
                WeaponPosition.MAIN,
                cooldownSeconds: 0.80,
                engagementRange: 90.0f,
                [
                    new AttackMove(
                        AnimationNames.Attack,
                        1.20,
                        AttackMotion.None,
                        new ProjectileShotEffect(0.35, new ProjectileSpec(135.0f, 2.0, Damage: 1, Knockback: 0.0f))),
                ],
                null,
                "res://assets/sprites/spider_frames.tres",
                projectileEmitter: new RadialProjectileEmitterSpec(
                    "res://scenes/projectiles/venom_glob.tscn",
                    spawnDistance: 11.0f)),

            new(
                WeaponId.ZombieBite,
                name: "Zombie Bite",
                type: "Bite",
                WeaponKind.ZombieBite,
                WeaponPosition.MAIN,
                cooldownSeconds: 1.50,
                engagementRange: 1.0f,
                [
                    new AttackMove(
                        AnimationNames.Attack,
                        2.00,
                        AttackMotion.None,
                        new GrabMeleeEffect(0.0, 0.0f, 4.0f, HoldDurationSeconds: 2.0, AbortOnMiss: true, Damage: 1, Knockback: 0.0f)),
                ],
                null,
                "res://assets/sprites/zombie_frames.tres"),

            new(
                WeaponId.SkeletonAxe,
                name: "Skeleton Axe",
                type: "Axe",
                WeaponKind.SkeletonAxe,
                WeaponPosition.MAIN,
                cooldownSeconds: 0.45,
                engagementRange: 4.0f,
                [
                    new AttackMove(
                        AnimationNames.Attack,
                        0.70,
                        AttackMotion.None,
                        new MeleeStrikeEffect(0.25, 0.5f, 6.0f, Damage: 1, Knockback: 6.0f)),
                ],
                null,
                "res://assets/sprites/skeleton_frames.tres"),

            new(
                WeaponId.WerewolfClaws,
                name: "Werewolf Claws",
                type: "Claws",
                WeaponKind.WerewolfClaws,
                WeaponPosition.MAIN,
                cooldownSeconds: 0.40,
                engagementRange: 12.0f,
                [
                    new AttackMove(
                        AnimationNames.Attack,
                        0.65,
                        new AttackMotion(0.16, 0.10, 6.0f),
                        new SweptMeleeEffect(0.16, 2.0f, 12.0f, ActiveDurationSeconds: 0.10, Damage: 1, Knockback: 10.0f)),
                    new AttackMove(
                        AnimationNames.Rend,
                        0.85,
                        new AttackMotion(0.24, 0.12, 10.0f),
                        new SweptMeleeEffect(0.24, 2.0f, 12.0f, ActiveDurationSeconds: 0.12, Damage: 2, Knockback: 14.0f)),
                    new AttackMove(
                        AnimationNames.Pounce,
                        0.75,
                        new AttackMotion(0.18, 0.14, 12.0f),
                        new SweptMeleeEffect(0.18, 2.0f, 12.0f, ActiveDurationSeconds: 0.14, Damage: 1, Knockback: 8.0f)),
                ],
                null,
                "res://assets/sprites/werewolf_frames.tres"),

            new(
                WeaponId.MageStaff,
                name: "Mage Staff",
                type: "Staff",
                WeaponKind.MageStaff,
                WeaponPosition.MAIN,
                cooldownSeconds: 2.30,
                engagementRange: 96.0f,
                [
                    new AttackMove(
                        AnimationNames.Cast,
                        0.6888888888888889,
                        AttackMotion.None,
                        new CastReleaseEffect(0.3111111111111111)),
                ],
                null,
                "res://assets/sprites/mage_frames.tres",
                castTipOffsets: new CardinalOffsets(
                    Down: new Vector2(8.0f, -4.0f),
                    Left: new Vector2(-29.0f, -24.0f),
                    Right: new Vector2(28.0f, -24.0f),
                    Up: new Vector2(-10.0f, -30.0f))),
        ];

        var catalog = definitions.ToDictionary(definition => definition.Id);
        foreach (WeaponId id in Enum.GetValues<WeaponId>())
        {
            if (id != WeaponId.None && !catalog.ContainsKey(id))
            {
                throw new InvalidOperationException($"Missing {nameof(WeaponCatalog)} entry for '{id}'.");
            }
        }

        return catalog;
    }
}
