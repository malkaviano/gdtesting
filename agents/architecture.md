# Architecture Guide

Overview of the C# (`net10.0`) and Godot `4.7.2` Mono project structure, boundaries, and build configuration.

## Layer Split

1. **Pure Simulation (`simulation/GdTesting.Simulation/`)**
   - Pure `.NET 10` class library with **zero** `GodotSharp` or Godot engine references.
   - Uses `System.Numerics.Vector2` and deterministic domain types:
     - Core enums & helpers: `FacingDirection`, `Faction`.
     - Combat (`Combat/`): `HealthState`, `AttackInput`, `AttackMotion`, `AttackMove`, `AttackEffect` (`MeleeStrikeEffect`, `ProjectileShotEffect`), `ProjectileSpec`, `ProjectileFlight`.
     - Weapons (`Weapons/`): `WeaponKind`, abstract `Weapon` (with per-weapon `CooldownSeconds` and `EngagementRange`), `ConfiguredWeapon` (data-driven moves, cooldown, and engagement range), concrete subclasses (`UnarmedWeapon`, `LongswordWeapon`, `GreatswordWeapon`, `CrossbowWeapon`, `BearClawsWeapon`, `WolfBiteWeapon`, `SpiderVenomWeapon`, `ZombieBiteWeapon`, `SkeletonAxeWeapon`, `WerewolfClawsWeapon`), and `WeaponCatalog`.
     - Pawns (`Pawns/`): `PawnState`, `PawnIntent`, `PawnStep` with simulation-owned attack clocks (in seconds), post-attack cooldown enforcement, randomized attack selection, and `ApplyHold` root duration.
     - AI (`AI/`): `ChaseAndStrikeBrain`.
   - Excluded from Godot resource scanning via `simulation/.gdignore` and excluded from `GdTesting.csproj` compilation.

2. **Godot Presentation & Scenes (`scenes/` & `assets/weapons/`)**
   - Thin `Godot.Node` adapters compiled inside `GdTesting.csproj` (referencing `GdTesting.Simulation`):
     - Combat contracts (`scenes/combat/`): `PhysicsLayers`, `HitInfo`, `IDamageable`, `IHurtbox`, `Hurtbox` (encapsulating single-collider vs directional `HurtboxCollider` overrides, failing fast at runtime and emitting `_GetConfigurationWarnings` when a collider is missing), `AttackEffectNotification`, `MeleeCombat`, and `SurfaceTrace` (outermost `IHurtbox` support projections along approach/facing direction with raycast traceback fallback for surface-to-surface gap measurement and front-surface melee origins).
     - Weapon resources (`scenes/weapons/` + `assets/weapons/*.tres`): lean compositional `[GlobalClass] Resource` types mirroring `GdTesting.Simulation.Combat` — `WeaponProfile` (`Kind`, `CooldownSeconds`, `EngagementRange`, `Frames`, `PrimaryMoves`, `SecondaryMoves`, optional `ProjectileEmitterProfile`) and `AttackMoveProfile` (`AnimationPrefix`, `DurationSeconds`, optional `AttackMotionProfile`, and typed `AttackEffectProfile` subclass `MeleeStrikeProfile` with optional `ActiveDurationSeconds` for swept movement hit windows, or `ProjectileShotProfile`), falling back to `WeaponCatalog` defaults when no moves are configured.
     - Pawns and controllers (`scenes/pawns/`, `scenes/player/`, `scenes/enemies/`). `Pawn` applies simulated movement, requires a valid `IHurtbox` child (syncing it with facing updates and failing fast if missing), publishes `EffectTriggered` (`AttackEffectNotification` with `AttackId`, `StepTravel`, and step window fractions) after moving, and plays the resulting animation. It receives damage and knockback and delegates collider center, bounds, and support queries through `Hurtbox` (which manages each actor's `HurtboxCollider` and optional per-direction overrides). Child `PawnController` nodes supply intents and loadouts.
     - Weapon effects and debug. Combat scenes attach a `WeaponEffects` child to each participating pawn. It subscribes to `EffectTriggered` on tree entry, resolves single-shot disks or continuous swept-capsule corridors across `StepTravel` with per-`AttackId` target deduplication via `MeleeCombat` (or launches projectiles), and unsubscribes on exit. Two optional child components under `scenes/debug/` assist in design time and debugging: `CombatGizmos` (observes `EffectTriggered` independently, renders continuous melee sweeps as stadium capsules in Editor and debug mode, and highlights the active preview facing in the Editor) and `PawnPreview` (exposes an editor-only, non-serialized `Facing` property synced with `Pawn.InitialWeapon` / `Hurtbox` and restored to `PawnState.DefaultFacing` (`FacingDirection.Right`) + `Autoplay` on save via `NotificationEditorPreSave`).
     - Projectiles. `ProjectileEmitterProfile` owns scene instantiation, muzzle placement, and launch. The resulting `Projectile` is a sibling of the shooter and uses `ProjectileFlight` and `IDamageable` for travel and impacts.
     - World & Arenas (`scenes/world/`, `scenes/arenas/`): `TeleportPad` (`Area2D`) connects the enemy-free hub (`scenes/demo_world.tscn`) two-way with each individual enemy arena (`scenes/arenas/*_arena.tscn`).

3. **Assets (`assets/sprites/`, `assets/weapons/`)**
   - Generated sprite atlases (`*.png`) and `SpriteFrames` resources (`*.tres`) live under `assets/sprites/` (with matching generator output paths in `tools/` and `generate_atlas.py`). `WeaponProfile` resources live under `assets/weapons/`. `icon.svg` stays at `res://` root.

## Guardrails

- **Surface-trace combat distances (`SurfaceTrace` & `IHurtbox`):** Never measure AI engagement or directional melee reach from raw pivot-to-pivot offsets or reach into `CollisionShape2D`/`CollisionPolygon2D` nodes outside `Hurtbox`. Query `Pawn.Hurtbox` (`IHurtbox`), `SurfaceTrace.MeasureSurfaceGap`, and `SurfaceTrace.FindFrontSurface` (which project outermost active/directional support extents with physics raycast fallback).
- **Pawn, Weapon, and Controller boundaries:** Keep `Pawn` generic (`CharacterBody2D, IDamageable`) and attach human/AI logic via child `PawnController` nodes wired in `Attach(Pawn)` (never access the parent pawn inside a child controller's `_Ready()`). Define weapons as concrete `Weapon` subclasses in `GdTesting.Simulation` with simulation-owned attack clocks in seconds, paired with `[GlobalClass] WeaponProfile` `.tres` resources in `assets/weapons/`.
- **Decoupled combat contracts:** Never couple attacks or projectiles to concrete enemy or player scripts; route hits through `IDamageable`, `HitInfo`, `Faction`, and `PhysicsLayers`.

## Solution & Build Configuration

- **`GdTesting.sln`:** Classic `.sln` solution linking `GdTesting.csproj`, `simulation/GdTesting.Simulation/GdTesting.Simulation.csproj`, and `tests/GdTesting.Simulation.Tests/GdTesting.Simulation.Tests.csproj`.
- **`GdTesting.csproj` (`Godot.NET.Sdk/4.7.2`, `net10.0`):**
  - Excludes `simulation/**;tests/**;tools/**;agents/**;docs/**` from Godot project compilation (`DefaultItemExcludes`).
  - When `Configuration != ExportRelease`: includes `gdUnit4.api`, `gdUnit4.test.adapter`, `gdUnit4.analyzers`, `Microsoft.NET.Test.Sdk`, and compiles `specs/**/*.cs`.
  - When `Configuration == ExportRelease`: strips `gdUnit4.*` dependencies and removes `specs/**/*.cs` and `gdunit4_testadapter_v5/**/*.cs` so test code never ships in release exports.

## Godot Project Settings (`project.godot`)

- **Main scene (Hub):** `res://scenes/demo_world.tscn` (enemy-free hub with six two-way `TeleportPad`s leading to individual arenas in `scenes/arenas/`).
- **Viewport:** `320×180` px with `default_texture_filter=0` (nearest-neighbor crisp pixel rendering)
- **Renderer & features:** `4.7`, `C#`, `Forward Plus`
- **Player pawn (`scenes/player/player.tscn`):** `Pawn` (`CharacterBody2D`, `Faction = Player`, `y_sort_enabled = true`, `texture_filter = 1`, `motion_mode = 1`), `AnimatedSprite2D` offset `(0, -14)`, `CapsuleShape2D` (radius 8 px, height 26 px, centered at `(0, -12)`), and child `PlayerController`.
- **Brown bear pawn (`scenes/enemies/brown_bear.tscn`):** `Pawn` (`CharacterBody2D`, `Faction = Enemy`, `motion_mode = 1`), `AnimatedSprite2D` offset `(0, -17)`, `CapsuleShape2D` (radius 17 px, height 48 px, rotated 90° at `(-3, -16)`), and child `ChaseAndStrikeController`.
- **Wolf pawn (`scenes/enemies/wolf.tscn`):** `Pawn` (`CharacterBody2D`, `Faction = Enemy`, `MoveSpeed = 52.0`, `MaxHealth = 2`, `motion_mode = 1`), `AnimatedSprite2D` offset `(0, -13)`, `CollisionPolygon2D` body collider, and child `ChaseAndStrikeController`.
- **Spider pawn (`scenes/enemies/spider.tscn`):** `Pawn` (`CharacterBody2D`, `Faction = Enemy`, `MoveSpeed = 42.0`, `MaxHealth = 2`, `motion_mode = 1`), top-down `AnimatedSprite2D` offset `(0, -10)`, `CircleShape2D` (`radius = 10.0` at `(0, -10)`), and child `ChaseAndStrikeController`.
- **Zombie pawn (`scenes/enemies/zombie.tscn`):** `Pawn` (`CharacterBody2D`, `Faction = Enemy`, `MoveSpeed = 24.0`, `MaxHealth = 3`, `motion_mode = 1`), `AnimatedSprite2D` offset `(0, -13)`, `CapsuleShape2D` (`6×28` at `(-1, -14)`), and child `ChaseAndStrikeController`.
- **Skeleton pawn (`scenes/enemies/skeleton.tscn`):** `Pawn` (`CharacterBody2D`, `Faction = Enemy`, `MoveSpeed = 48.0`, `MaxHealth = 2`, `motion_mode = 1`), `AnimatedSprite2D` offset `(0, -14)`, `CapsuleShape2D` (`8×26` at `(0, -16)`), and child `ChaseAndStrikeController`.
- **Werewolf pawn (`scenes/enemies/werewolf.tscn`):** `Pawn` (`CharacterBody2D`, `Faction = Enemy`, `MoveSpeed = 68.0`, `MaxHealth = 4`, `motion_mode = 1`), `AnimatedSprite2D` offset `(0, -18)`, `CollisionPolygon2D` body collider (~25% larger than Player), and child `ChaseAndStrikeController`.

## Ignore Boundaries

- **Godot ignores (`.gdignore`):** `simulation/`, `tests/`, and `tools/` are hidden from the Godot editor/importer.
- **Git ignores (`.gitignore`):** `.godot/`, `/android/`, `bin/`, `obj/`, `TestResults/`, `gdunit4_testadapter_v5/`, and `*.user`. `agents/` and `docs/` remain tracked.
