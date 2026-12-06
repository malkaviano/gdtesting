# Architecture Guide

Overview of the C# (`net10.0`) and Godot `4.7.2` Mono project structure, boundaries, and build configuration.

## Layer Split

1. **Pure Simulation (`simulation/GdTesting.Simulation/`)**
   - Pure `.NET 10` class library with **zero** `GodotSharp` or Godot engine references.
   - Uses `System.Numerics.Vector2` and deterministic domain types:
     - Core enums, identity & generation: `FacingDirection`, `Faction`, `IIdentifiable` (`Guid Id`), and stateless `ValueGenerator` (`NewUuid`, `NextInt`, `NextFloat` with optional `seed` for deterministic generation).
     - Combat (`Combat/`): `HealthState`, `AttackInput`, `AttackMotion`, multi-effect `AttackMove` (`Effects` collection + value equality), `EffectOrigin`, specialized `AttackEffect` records (`MeleeAttackEffect` -> `MeleeStrikeEffect`, `SweptMeleeEffect`, `GrabMeleeEffect`, `SweptGrabMeleeEffect` with explicit `IContinuousMeleeEffect` / `IGrabMeleeEffect` contracts, derived `ShockwaveEffect`, plus `ProjectileShotEffect`), `ProjectileSpec`, `ProjectileFlight`.
     - Equipment (`Equipment/`): pure slot position enums (`WeaponPosition`, `ArmorPosition`, `AccessoryPosition`).
     - Weapons (`Weapons/`): atomic `WeaponId` (`None` plus all 17 weapons & off-hand items), `WeaponKind`, `ProjectileEmitterSpec` (`CardinalMuzzleEmitterSpec`, `RadialProjectileEmitterSpec`) & `CardinalOffsets`, `WeaponDefinition` (self-validating catalog entry for `MAIN`, `OFF`, or `BOTH`), `WeaponSpriteCatalog` (translating `(Main, Off)` pairs to combined `SpriteFrames` paths with explicit fallback to `Main` or unarmed), `WeaponLoadout` (composed `(Main, Off)` moveset/sprite/emitter state), `WeaponCatalog` (`All`, `Get`, `TryGet`, `CreateWeapon`, `ResolveLoadout`), abstract `Weapon`, `UnarmedWeapon`, and `ConfiguredWeapon`.
     - Pawns (`Pawns/`): `PawnState`, `PawnIntent`, `PawnStep` (with `AllTriggeredEffects` emitting per-effect triggers deterministically across steps), post-attack cooldown enforcement, randomized attack selection, `ApplyHold` root duration, and explicit `IGrabMeleeEffect { AbortOnMiss: true }` miss-abort handling.
     - Persistence (`Persistence/`): engine-free `PawnSnapshot` (`SchemaVersion`, `Id`, `HealthSnapshot`, `EquipmentSnapshot` storing `MainWeapon` and `OffHandWeapon`, polymorphic `ControllerSnapshot` -> `PlayerControllerSnapshot`), `PawnSnapshotSerializer` (`System.Text.Json`), and atomic `PawnState.FromSnapshot(...)` / `HealthState.FromSnapshot(...)` hydration.
     - AI (`AI/`): stateless static `ChaseAndStrikeBrain` (`Decide`, `AlignForStrike`).
   - Excluded from Godot resource scanning via `simulation/.gdignore` and excluded from `GdTesting.csproj` compilation.

2. **Godot Presentation & Scenes (`scenes/`)**
   - Thin `Godot.Node` adapters compiled inside `GdTesting.csproj` (referencing `GdTesting.Simulation`):
     - Combat contracts (`scenes/combat/`): `PhysicsLayers`, `HitInfo` (carrying required `Pawn Attacker`, `IDamageable Target`, damage, knockback, optional hold, impact point, blood splash flag, and optional `ImpactScene`), `IDamageable` (`ApplyDamage` target contract), `IKnockbackable` (`ApplyKnockback`), `IHoldable` (`IsHeld`, `ApplyHold`, `ClearHold`), `IHurtbox`, `HurtboxGeometry` (pure geometry with explicit center override), `SimpleHurtbox` (one collider for every facing), `OrientedHurtbox` (one horizontal and one vertical collider), `AttackEffectNotification`, `CombatQueries` (shared 2D origin projection, blocked-travel sampling, and hostile physics shape queries), `MeleeCombat` (`ComputeLocalSweep`, reach queries, and melee strike delivery), `ShockwaveCombat` (`ComputeLocalPulse`, `PulseCenter`, and radial shockwave resolution), `AttackEffectHandlers` (`IAttackEffectHandler` registry dispatching execution, preview gizmos, and runtime flashes by effect type), `RangedCombat` (`HasClearLineOfSight`), and analytical `SurfaceTrace` (`MeasureSurfaceGap`, `FindFrontSurface`, `FindLocalFrontSurface`).
     - Pawns and controllers (`scenes/pawns/`, `scenes/player/`, `scenes/enemies/`): `Pawn` (`IIdentifiable`) exposes `Id` (generated on construction, restored on snapshot hydration, and displayed read-only without `.tscn` storage as `EntityId` in the Editor), owns base unarmed visuals (`UnarmedFrames`), applies simulated movement, equips starting equipment from its child `EquipmentManager` before attaching `Controller` (defaulting cleanly to unarmed when no slot defines `InitialWeapon`), owns top-down snapshot capture/inflation (`CaptureSnapshot()` / `ApplySnapshot(...)`, delegating equipment to `EquipmentManager` and optional controller state to `PawnController`), requires a valid `IHurtbox` child, resolves triggered effects explicitly through its child `WeaponEffects.ResolveEffect(...)` (handling melee miss-abort feedback directly), publishes `EffectTriggered` as a pure observation stream for gizmos and tests, and exposes damage/hold/knockback primitives while leaving hit rules, blood splashes, `Corpse` spawning, and freeing to `GameMaster`. AI enemies use `HostileTargetSensor` plus specialized `EnemyController` subclasses (`MeleeChaseController` and `RangedChaseController`).
     - Equipment (`scenes/equipment/`): `WeaponSlot` optionally selects a `WeaponId InitialWeapon` exposed per-pawn via editable equipment subscenes (`WeaponId.None` denotes an empty slot). Abstract `EquipmentManager` handles universal weapon resolution, attack/cooldown locking via `CanChangeWeapon`, snapshot capture/restore delegation, `EquipmentChanged` notifications, and slot validation without scanning child trees. `MainWeaponEquipment` exposes one `[Export]` `MainWeapon` slot for single-weapon/beast enemies (`main_weapon_equipment.tscn`), while `HumanEquipment` exposes explicit `[Export]` `Main`/`Off` weapon, 4 armor, and 4 accessory slots (`human_equipment.tscn` used by `player.tscn` and `mage.tscn`), composes `(Main, Off)` via `WeaponCatalog.ResolveLoadout` + `WeaponSpriteCatalog`, and mounts `EquippedWeapon` nodes (sharing one node across `Main` + `Off` for `BOTH`). `PlayerController` requires `HumanEquipment`. Snapshots store `EquipmentSnapshot(MainWeapon, OffHandWeapon)` and reconstruct the loadout on restore. [Equipment and slot layouts](../docs/weapons.md#equipment-on-pawns)
     - Weapon effects, launchers, and debug (`scenes/weapons/`, `scenes/debug/`): `WeaponEffects` maintains per-attack hit deduplication and delegates effect resolution cleanly through `AttackEffectHandlers` without mutating simulation behind the pawn's back. `ProjectileLauncher` resolves `CardinalMuzzleEmitterSpec` / `RadialProjectileEmitterSpec` launch geometry and instantiates projectile `PackedScene`s. Two optional child components under `scenes/debug/` assist design time and debugging: `CombatGizmos` (owns `ShowCombatGizmos`, `ShowAllDirectionsInEditor`, and `ShowGizmosInGame`, delegates preview/flash building to `AttackEffectHandlers`, renders active facing gizmos and simultaneous multi-effect flashes) and `PawnPreview` (exposes an editor-only, non-serialized `Facing` property synced with `EquipmentManager.TryResolveInitialLoadout()` / `UnarmedFrames` / `Hurtbox` and restored to `PawnState.DefaultFacing` + `Autoplay` on save via `NotificationEditorPreSave`).
     - Staff casting uses the existing attack clock. The mage’s `WeaponEffects` component is a `SpellCaster` that resolves `WeaponDefinition.CastTipOffsets` and emits its own `CastReleased(origin, direction)` signal at the release time. Each caster instance has its own signal.
     - World & Arenas (`scenes/world/`, `scenes/arenas/`): `GameMaster` (autoload resolving combat hits across `Pawn` and `DestructibleProp`, spawning blood splashes and impact scenes, tracking active attacker-to-victim holds to release them on attacker death or `TreeExiting`, handling pawn death + non-colliding floor `Corpse` spawning with `ZIndex = -1`, and breaking/freeing destroyed props), `SceneTransitionStore` (data-only autoload staging serialized `PawnSnapshot` JSON across scene changes without holding live nodes), and `TeleportPad` (`Area2D`, capturing the departing `Pawn`'s snapshot before `ChangeSceneToFile`) connect the enemy-free hub (`scenes/demo_world.tscn`) two-way with each individual enemy arena (`scenes/arenas/*_arena.tscn`).

3. **Assets (`assets/sprites/`)**
   - Generated sprite atlases (`*.png`) and `SpriteFrames` resources (`*.tres`) live under `assets/sprites/` (with matching generator output paths in `tools/` and `generate_atlas.py`). Godot loads only native `SpriteFrames` and `PackedScene` assets at presentation boundaries — never custom C# `Resource` files for weapons. `icon.svg` stays at `res://` root.

## Guardrails

- **Surface-trace combat distances (`SurfaceTrace` & `IHurtbox`):** Never measure AI engagement or directional melee reach from raw pivot-to-pivot offsets or reach into `CollisionShape2D`/`CollisionPolygon2D` nodes outside the hurtbox implementation. Query `Pawn.Hurtbox` (`IHurtbox`), `SurfaceTrace.MeasureSurfaceGap`, and `SurfaceTrace.FindFrontSurface` (which project outermost active/directional analytical support extents).
- **Pawn, Weapon, and Controller boundaries:** Keep `Pawn` generic (`CharacterBody2D, IDamageable, IKnockbackable, IHoldable`) and attach human/AI logic via specialized `PawnController` subclasses (`PlayerController`, `MeleeChaseController`, `RangedChaseController`) wired in `Attach(Pawn)` (never access the parent pawn inside a child controller's `_Ready()`). Define all weapon stats, movesets, and emitters explicitly in `WeaponCatalog` (`simulation/GdTesting.Simulation/Weapons/`).
- **Decoupled combat contracts:** Never couple attacks or projectiles to concrete enemy or player scripts; route hits through `GameMaster.Instance.ApplyHit(...)`, `IDamageable`, `HitInfo`, `Faction`, and `PhysicsLayers`.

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
- **Player pawn (`scenes/player/player.tscn`):** `Pawn` (`CharacterBody2D`, `Faction = Player`, `y_sort_enabled = true`, `texture_filter = 1`, `motion_mode = 1`), `AnimatedSprite2D` offset `(0, -14)`, an 8×7 px rectangular movement footprint, a capsule hurtbox (radius 8 px, height 26 px, centered at `(0, -12)`), and child `PlayerController`.
- **Brown bear pawn (`scenes/enemies/brown_bear.tscn`):** `Pawn` (`CharacterBody2D`, `Faction = Enemy`, `motion_mode = 1`), `AnimatedSprite2D` offset `(0, -17)`, an `OrientedHurtbox` with a side polygon that mirrors the muzzle about local X = 0 and a 34×37 px front/back capsule at `(0, -17.5)`, a shared `HurtboxCenter` at the same point, and child `MeleeChaseController`.
- **Wolf pawn (`scenes/enemies/wolf.tscn`):** `Pawn` (`CharacterBody2D`, `Faction = Enemy`, `MoveSpeed = 52.0`, `MaxHealth = 2`, `motion_mode = 1`), `AnimatedSprite2D` offset `(0, -13)`, a horizontal `CollisionPolygon2D` and a vertical `CapsuleShape2D` selected by `OrientedHurtbox`, and child `MeleeChaseController`.
- **Spider pawn (`scenes/enemies/spider.tscn`):** `Pawn` (`CharacterBody2D`, `Faction = Enemy`, `MoveSpeed = 42.0`, `MaxHealth = 2`, `motion_mode = 1`), top-down `AnimatedSprite2D` offset `(0, -10)`, a capsule footprint, a circular hurtbox (`radius = 10.0` at `(0, -10)`), and child `RangedChaseController`.
- **Zombie pawn (`scenes/enemies/zombie.tscn`):** `Pawn` (`CharacterBody2D`, `Faction = Enemy`, `MoveSpeed = 24.0`, `MaxHealth = 3`, `motion_mode = 1`), `AnimatedSprite2D` offset `(0, -13)`, a rectangular footprint and a capsule hurtbox (radius 7 px, height 28 px, centered at `(0, -14)`), and child `MeleeChaseController`.
- **Skeleton pawn (`scenes/enemies/skeleton.tscn`):** `Pawn` (`CharacterBody2D`, `Faction = Enemy`, `MoveSpeed = 48.0`, `MaxHealth = 2`, `motion_mode = 1`), `AnimatedSprite2D` offset `(0, -14)`, a rectangular footprint and a capsule hurtbox (radius 6 px, centered at `(0, -15)`), and child `MeleeChaseController`.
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

Each pawn defines its movement footprint and damage-receiving shapes independently. Its direct child `GeometryCollider` is the footprint used by the `CharacterBody2D` for movement. The body mask is `13` (`static | ally_body | enemy_body`). Its direct child `HurtboxArea` is an `Area2D` with its own damage-receiving shape or directional shapes. The area's mask is `0` because the attack initiates the query. The sibling `Hurtbox` component references the shapes inside that area. Combat centers and surface distances come from this component.

For example, the mage has a 12×8 px rectangular footprint at its feet and a 26 px tall capsule covering its body. To adjust where the mage can walk, edit `GeometryCollider`. To adjust where a Firebolt or sword can hit it, edit the capsule under `HurtboxArea`. [Mage scene](../scenes/enemies/mage.tscn)

Teleport pads detect bodies on `ally_body`. Ranged line of sight checks bodies on `static` and the target’s body layer. For damage, melee attacks, shockwaves, and projectiles query areas using `PhysicsLayers.AttackMaskFor`. Player attacks select `enemy_hurtbox | destroyable` (34), and enemy attacks select `ally_hurtbox | destroyable` (18). The matching area’s direct parent (`IDamageable`) becomes `HitInfo.Target` passed to `GameMaster.Instance.ApplyHit`. [Layer constants](../scenes/combat/PhysicsLayers.cs) · [GameMaster](../scenes/world/GameMaster.cs) · [Line-of-sight query](../scenes/combat/RangedCombat.cs)

## Ignore Boundaries

- **Godot ignores (`.gdignore`):** `simulation/`, `tests/`, and `tools/` are hidden from the Godot editor/importer.
- **Git ignores (`.gitignore`):** `.godot/`, `/android/`, `bin/`, `obj/`, `TestResults/`, `gdunit4_testadapter_v5/`, and `*.user`. `agents/` and `docs/` remain tracked.
