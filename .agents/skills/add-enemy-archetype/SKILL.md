---
name: add-enemy-archetype
description: >-
  Guides adding a new enemy archetype (melee or ranged) reusing Pawn, WeaponCatalog definitions,
  MeleeChaseController/RangedChaseController, SurfaceTrace, procedural pixel-art generators, and xUnit + GdUnit4 specs.
  Use when the user asks to create or add a new enemy type to the Godot/C# project.
---

# Add Enemy Archetype

Follow this workflow to add a new enemy without creating duplicate `CharacterBody2D` or projectile scripts.

## Steps

1. **Add `WeaponKind`, `WeaponId`, and `WeaponDefinition` in Pure Simulation (`simulation/GdTesting.Simulation/Weapons/`)**
   - Keep `GdTesting.Simulation` 100% engine-free (zero `using Godot;` references).
   - Add a new entry to `WeaponKind` and `WeaponId`.
   - Register a new strongly-typed `WeaponDefinition` inside `WeaponCatalog.BuildCatalog()` with explicit `AttackMove` entries, typed effects (`MeleeStrikeEffect`, `SweptMeleeEffect`, `GrabMeleeEffect`, `ShockwaveEffect`, `ProjectileShotEffect`, or `CastReleaseEffect`), `SpriteFramesPath`, and optional `ProjectileEmitterSpec` (`CardinalMuzzleEmitterSpec` or `RadialProjectileEmitterSpec`) or `CastTipOffsets`.

2. **Generate Spritesheet & `SpriteFrames` (`tools/generate_<name>.py`)**
   - Follow the 4-row order (`down`, `left`, `right`, `up`), preserve mirrored pose symmetry via `tools/symmetry.py`, and match `attack_{dir}` frame durations to the weapon's `DurationSeconds`.
   - **Quadruped `up` (back) view:** Keep both hind paws planted on the ground during frontal attacks rather than lifting a rear paw.
   - **Top-down Pillow rotations:** Rotating a canonical `down` sprite with `Image.Transpose.ROTATE_270` produces `left`, `ROTATE_90` produces `right`, and `ROTATE_180` produces `up`.
   - Run `python3 tools/generate_<name>.py` and visually inspect every generated PNG with `read_file`.

3. **Create Enemy Scene (`scenes/enemies/<name>.tscn`)**
   - Create `scenes/enemies/<name>.tscn` with a root `Pawn` (`Faction = 1`), an `AnimatedSprite2D`, `WeaponEffects`, and a melee or ranged chase controller (`MeleeChaseController` or `RangedChaseController`). Add `CombatGizmos` or `PawnPreview` as needed.
   - Instance `res://scenes/equipment/main_weapon_equipment.tscn` as `EquipmentManager` (`[editable path="EquipmentManager"]`) and assign `InitialWeapon = <WeaponId integer>` on `MainWeapon`.
   - If the enemy shoots a new projectile type, create `scenes/projectiles/<projectile>.tscn` reusing `res://scenes/projectiles/Projectile.cs` and reference it in `WeaponCatalog`'s `ProjectileEmitterSpec.ProjectileScenePath`.
   - Put the root on `enemy_body` and set its movement mask to `static | ally_body | enemy_body`. Add a direct child named `GeometryCollider` for the footprint that blocks movement.
   - Add a separate direct child `HurtboxArea` (`Area2D`) on `enemy_hurtbox` with mask `0`. Put the damage-receiving shape or polygon under this area. On the pawn's `Hurtbox` component, point `SimpleHurtbox.Collider` at that shape, or assign both directional shapes on `OrientedHurtbox`. An optional `HurtboxCenter` marker goes directly under the pawn. See the [layer table](../../../agents/architecture.md#2d-physics-layers-and-masks), [mage](../../../scenes/enemies/mage.tscn), and [brown bear](../../../scenes/enemies/brown_bear.tscn).
   - Instance `res://scenes/enemies/target_sensors.tscn` as a direct child named `TargetSensors`. Defaults are `DetectRadius = 150` and `PursueRadius = 240`. Adjust them per archetype in the Inspector. `EnemyController` binds this `ITargetSensors` child in `Attach` and acquires hostiles only through it.

4. **Demo World & Arena Isolation**
   - Create a dedicated arena `scenes/arenas/<name>_arena.tscn` with `ReturnPad`, `PlayerStart`, and an `OwnershipSpawner` (`EnemySpawner` referencing `res://scenes/enemies/<name>.tscn`, rather than embedding the enemy scene directly) linked from `scenes/demo_world.tscn` via `TeleportPad` without spawning enemies into the Hub directly.

5. **Write Simulation Tests & GdUnit4 Scene Specs**
   - Add xUnit simulation tests in `tests/GdTesting.Simulation.Tests/WeaponTests.cs` and `PawnStateTests.cs`.
   - Create `specs/<Name>SceneSpec.cs` verifying:
     - Default `Faction`, `WeaponKind`, `Equipment.ActiveLoadout.MainId`, `MeleeChaseController`/`RangedChaseController`, `Equipment.ActiveLoadout.Main` (`EngagementRange`), `MaxHealth`, `MoveSpeed`, and `AnimatedSprite2D` offset (load `<name>.tscn` directly).
     - Approaching from outside colliders and hitting the player across all 4 cardinal directions (plus diagonals for aimed projectiles). Build an isolated synthetic world with `SpecWorld.CreateDuelAsync(...)` from `specs/SceneFixtures.cs` rather than loading `*_arena.tscn`, and call `Equipment.Equip(WeaponId.<Weapon>)` right after repositioning if spawning inside `EngagementRange`.
     - Defeating the enemy in the expected number of hits using `SpecWorld.CreateDuelAsync(...)`.

6. **Update Docs & Validate**
   - Update `agents/architecture.md`, `agents/sprites.md`, and `docs/weapons.md` in English.
   - Run and verify 0 errors/warnings and 100% pass:
     - `dotnet build GdTesting.sln`
     - `dotnet build GdTesting.csproj -c ExportRelease`
     - `dotnet test --logger "console;verbosity=detailed"`
