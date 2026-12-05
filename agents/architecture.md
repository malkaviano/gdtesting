# Architecture Guide

Overview of the C# (`net10.0`) and Godot `4.7.2` Mono project structure, boundaries, and build configuration.

## Layer Split

1. **Pure Simulation (`simulation/GdTesting.Simulation/`)**
   - Pure `.NET 10` class library with **zero** `GodotSharp` or Godot engine references.
   - Uses `System.Numerics.Vector2` and deterministic domain types:
     - Core enums & helpers: `FacingDirection`, `Faction`.
     - Combat (`Combat/`): `HealthState`, `AttackInput`, `AttackMotion`, multi-effect `AttackMove` (`Effects` collection + value equality), `EffectOrigin`, specialized `AttackEffect` records (`MeleeAttackEffect` -> `MeleeStrikeEffect`, `SweptMeleeEffect`, `GrabMeleeEffect`, `SweptGrabMeleeEffect` with explicit `IContinuousMeleeEffect` / `IGrabMeleeEffect` contracts, derived `ShockwaveEffect`, plus `ProjectileShotEffect`), `ProjectileSpec`, `ProjectileFlight`.
     - Weapons (`Weapons/`): `WeaponKind`, abstract `Weapon` (exposing `CooldownSeconds`, `EngagementRange`, `GetPrimaryMoves()`, and `GetSecondaryMoves()`), `UnarmedWeapon`, and `ConfiguredWeapon` (data-driven moves, cooldown, and engagement range instantiated from `.tres` profiles). Test-only `WeaponCatalog` and preset weapon fixtures live under `tests/GdTesting.Simulation.Tests/Weapons/`.
     - Pawns (`Pawns/`): `PawnState`, `PawnIntent`, `PawnStep` (with `AllTriggeredEffects` emitting per-effect triggers deterministically across steps), post-attack cooldown enforcement, randomized attack selection, `ApplyHold` root duration, and explicit `IGrabMeleeEffect { AbortOnMiss: true }` miss-abort handling.
     - AI (`AI/`): stateless static `ChaseAndStrikeBrain` (`Decide`, `AlignForStrike`).
   - Excluded from Godot resource scanning via `simulation/.gdignore` and excluded from `GdTesting.csproj` compilation.

2. **Godot Presentation & Scenes (`scenes/` & `assets/weapons/`)**
   - Thin `Godot.Node` adapters compiled inside `GdTesting.csproj` (referencing `GdTesting.Simulation`):
     - Combat contracts (`scenes/combat/`): `PhysicsLayers`, `HitInfo`, `HoldLink` (lifecycle `TreeExiting` hold release), `IDamageable`, `IHurtbox`, `HurtboxGeometry` (pure geometry with explicit center override), `SimpleHurtbox` (one collider for every facing), `OrientedHurtbox` (one horizontal and one vertical collider), `AttackEffectNotification`, `CombatQueries` (shared 2D origin projection, blocked-travel sampling, and hostile physics shape queries), `MeleeCombat` (`ComputeLocalSweep`, reach queries, and melee strike delivery), `ShockwaveCombat` (`ComputeLocalPulse`, `PulseCenter`, and radial shockwave resolution), `AttackEffectHandlers` (`IAttackEffectHandler` registry dispatching execution, preview gizmos, and runtime flashes by effect type), `RangedCombat` (`HasClearLineOfSight`), and analytical `SurfaceTrace` (`MeasureSurfaceGap`, `FindFrontSurface`, `FindLocalFrontSurface`).
     - Specialized weapon resources (`scenes/weapons/` + `assets/weapons/*.tres`): lean `[GlobalClass] Resource` hierarchy with fail-fast self-validation and no silent `WeaponCatalog` fallback — `WeaponProfile` -> `UnarmedWeaponProfile`, `ArmedWeaponProfile` -> `MeleeWeaponProfile` / `RangedWeaponProfile` / `HybridWeaponProfile` (implementing `IProjectileWeaponProfile`); `AttackMoveProfile` (`Effects` array); self-validating `AttackEffectProfile` (`ValidateFor` + semantic `AttackEffectCategory`) -> `MeleeAttackEffectProfile` (`MeleeStrikeProfile`, `SweptMeleeProfile`, `GrabMeleeProfile`) / `ShockwaveProfile` / `ProjectileShotProfile`; and `ProjectileEmitterProfile` -> `CardinalMuzzleEmitter` / `RadialProjectileEmitter` (`SpawnDistance`).
     - Pawns and controllers (`scenes/pawns/`, `scenes/player/`, `scenes/enemies/`): `Pawn` applies simulated movement, delegates initial weapon setup cleanly to `Controller?.Attach(this)` or `InitialWeapon` (without double equipping), requires a valid `IHurtbox` child, resolves triggered effects explicitly through its child `WeaponEffects.ResolveEffect(...)` (handling melee miss-abort feedback directly), and publishes `EffectTriggered` as a pure observation stream for gizmos and tests. AI enemies use `HostileTargetSensor` plus specialized `EnemyController` subclasses (`MeleeChaseController` and `RangedChaseController`).
     - Weapon effects and debug (`scenes/weapons/`, `scenes/debug/`): `WeaponEffects` maintains per-attack hit deduplication and delegates effect resolution cleanly through `AttackEffectHandlers` without mutating simulation behind the pawn's back. Two optional child components under `scenes/debug/` assist design time and debugging: `CombatGizmos` (owns `ShowCombatGizmos`, `ShowAllDirectionsInEditor`, and `ShowGizmosInGame`, delegates preview/flash building to `AttackEffectHandlers`, renders active facing gizmos and simultaneous multi-effect flashes) and `PawnPreview` (exposes an editor-only, non-serialized `Facing` property synced with `Pawn.InitialWeapon` / `Hurtbox` and restored to `PawnState.DefaultFacing` + `Autoplay` on save via `NotificationEditorPreSave`).
     - Staff casting uses the existing attack clock. The mage’s `WeaponEffects` component is a `SpellCaster` that emits its own `CastReleased(origin, direction)` signal at the authored release time. Each caster instance has its own signal.
     - Projectiles: `ProjectileEmitterProfile` subclasses validate scene configuration and launch `Projectile` siblings driven by `ProjectileFlight` and `IDamageable`.
     - World & Arenas (`scenes/world/`, `scenes/arenas/`): `TeleportPad` (`Area2D`) connects the enemy-free hub (`scenes/demo_world.tscn`) two-way with each individual enemy arena (`scenes/arenas/*_arena.tscn`).

3. **Assets (`assets/sprites/`, `assets/weapons/`)**
   - Generated sprite atlases (`*.png`) and `SpriteFrames` resources (`*.tres`) live under `assets/sprites/` (with matching generator output paths in `tools/` and `generate_atlas.py`). Specialized `WeaponProfile` resources live under `assets/weapons/`. `icon.svg` stays at `res://` root.

## Guardrails

- **Surface-trace combat distances (`SurfaceTrace` & `IHurtbox`):** Never measure AI engagement or directional melee reach from raw pivot-to-pivot offsets or reach into `CollisionShape2D`/`CollisionPolygon2D` nodes outside the hurtbox implementation. Query `Pawn.Hurtbox` (`IHurtbox`), `SurfaceTrace.MeasureSurfaceGap`, and `SurfaceTrace.FindFrontSurface` (which project outermost active/directional analytical support extents).
- **Pawn, Weapon, and Controller boundaries:** Keep `Pawn` generic (`CharacterBody2D, IDamageable`) and attach human/AI logic via specialized `PawnController` subclasses (`PlayerController`, `MeleeChaseController`, `RangedChaseController`) wired in `Attach(Pawn)` (never access the parent pawn inside a child controller's `_Ready()`). Pair simulation weapons cleanly with fail-fast `WeaponProfile` `.tres` resources in `assets/weapons/` with no silent runtime fallback.
- **Decoupled combat contracts:** Never couple attacks or projectiles to concrete enemy or player scripts; route hits through `IDamageable`, `HitInfo`, `Faction`, `PhysicsLayers`, and lifecycle `HoldLink`.

## Solution & Build Configuration

- **`GdTesting.sln`:** Classic `.sln` solution linking `GdTesting.csproj`, `simulation/GdTesting.Simulation/GdTesting.Simulation.csproj`, and `tests/GdTesting.Simulation.Tests/GdTesting.Simulation.Tests.csproj`.
- **`GdTesting.csproj` (`Godot.NET.Sdk/4.7.2`, `net10.0`):**
  - Excludes `simulation/**;tests/**;tools/**;agents/**;docs/**` from Godot project compilation (`DefaultItemExcludes`).
  - When `Configuration != ExportRelease`: includes `gdUnit4.api`, `gdUnit4.test.adapter`, `gdUnit4.analyzers`, `Microsoft.NET.Test.Sdk`, and compiles `specs/**/*.cs`.
  - When `Configuration == ExportRelease`: strips `gdUnit4.*` dependencies and removes `specs/**/*.cs` and `gdunit4_testadapter_v5/**/*.cs` so test code never ships in release exports.

## Godot Project Settings (`project.godot`)

- **Main scene (Hub):** `res://scenes/demo_world.tscn` (enemy-free hub with seven two-way `TeleportPad`s leading to individual arenas in `scenes/arenas/`).
- **Viewport:** `320×180` px with `default_texture_filter=0` (nearest-neighbor crisp pixel rendering)
- **Renderer & features:** `4.7`, `C#`, `Forward Plus`
- **Player pawn (`scenes/player/player.tscn`):** `Pawn` (`CharacterBody2D`, `Faction = Player`, `y_sort_enabled = true`, `texture_filter = 1`, `motion_mode = 1`), `AnimatedSprite2D` offset `(0, -14)`, `CapsuleShape2D` (radius 8 px, height 26 px, centered at `(0, -12)`), and child `PlayerController`.
- **Brown bear pawn (`scenes/enemies/brown_bear.tscn`):** `Pawn` (`CharacterBody2D`, `Faction = Enemy`, `motion_mode = 1`), `AnimatedSprite2D` offset `(0, -17)`, an `OrientedHurtbox` with a side polygon that mirrors the muzzle about local X = 0 and a 34×37 px front/back capsule at `(0, -17.5)`, a shared `HurtboxCenter` at the same point, and child `MeleeChaseController`.
- **Wolf pawn (`scenes/enemies/wolf.tscn`):** `Pawn` (`CharacterBody2D`, `Faction = Enemy`, `MoveSpeed = 52.0`, `MaxHealth = 2`, `motion_mode = 1`), `AnimatedSprite2D` offset `(0, -13)`, a horizontal `CollisionPolygon2D` and a vertical `CapsuleShape2D` selected by `OrientedHurtbox`, and child `MeleeChaseController`.
- **Spider pawn (`scenes/enemies/spider.tscn`):** `Pawn` (`CharacterBody2D`, `Faction = Enemy`, `MoveSpeed = 42.0`, `MaxHealth = 2`, `motion_mode = 1`), top-down `AnimatedSprite2D` offset `(0, -10)`, `CircleShape2D` (`radius = 10.0` at `(0, -10)`), and child `RangedChaseController`.
- **Zombie pawn (`scenes/enemies/zombie.tscn`):** `Pawn` (`CharacterBody2D`, `Faction = Enemy`, `MoveSpeed = 24.0`, `MaxHealth = 3`, `motion_mode = 1`), `AnimatedSprite2D` offset `(0, -13)`, `CapsuleShape2D` (`6×28` at `(-1, -14)`), and child `MeleeChaseController`.
- **Skeleton pawn (`scenes/enemies/skeleton.tscn`):** `Pawn` (`CharacterBody2D`, `Faction = Enemy`, `MoveSpeed = 48.0`, `MaxHealth = 2`, `motion_mode = 1`), `AnimatedSprite2D` offset `(0, -14)`, `CapsuleShape2D` (`8×26` at `(0, -16)`), and child `MeleeChaseController`.
- **Werewolf pawn (`scenes/enemies/werewolf.tscn`):** `Pawn` (`CharacterBody2D`, `Faction = Enemy`, `MoveSpeed = 68.0`, `MaxHealth = 4`, `motion_mode = 1`), `AnimatedSprite2D` offset `(0, -18)`, a mirrored horizontal `CollisionPolygon2D` and a vertical `CapsuleShape2D` selected by `OrientedHurtbox`, and child `MeleeChaseController`.

### 2D physics layers and masks

The editor numbers layers from 1. In scene files, `collision_layer` stores the bits an object belongs to, and `collision_mask` selects the layers it checks.

| Editor layer | Name in `project.godot` | Bit value | Role in the scene layout |
| --- | --- | ---: | --- |
| 1 | `static` | 1 | Solid world geometry that blocks movement, including the barrel's `StaticBody2D`. |
| 2 | `destroyable` | 2 | Damage-receiving area of a breakable prop, such as the barrel's `HurtboxArea`. |
| 3 | `ally_body` | 4 | Physical body of a pawn on the player's side, used for movement collisions. |
| 4 | `enemy_body` | 8 | Physical body of an enemy pawn, used for movement collisions. |
| 5 | `ally_hurtbox` | 16 | Area on an allied pawn where an enemy attack can register a hit. |
| 6 | `enemy_hurtbox` | 32 | Area on an enemy pawn where an allied attack can register a hit. |

The player and enemy scenes set their body mask to `13` (`static` + `ally_body` + `enemy_body`). Their hurtbox areas have mask `0`: an attack query selects the target area through the query's own mask.

Pawn body layers and movement masks are set in the actor scenes. Teleport pads detect bodies on `ally_body`. Melee attacks, shockwaves, and projectiles query the opposing hurtbox layer and `destroyable`. Each matching `Area2D` is a direct child of the pawn or prop that receives the hit through `IDamageable`.

## Ignore Boundaries

- **Godot ignores (`.gdignore`):** `simulation/`, `tests/`, and `tools/` are hidden from the Godot editor/importer.
- **Git ignores (`.gitignore`):** `.godot/`, `/android/`, `bin/`, `obj/`, `TestResults/`, `gdunit4_testadapter_v5/`, and `*.user`. `agents/` and `docs/` remain tracked.
