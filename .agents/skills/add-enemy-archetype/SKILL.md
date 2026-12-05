---
name: add-enemy-archetype
description: >-
  Guides adding a new enemy archetype (melee or ranged) reusing Pawn, ConfiguredWeapon profiles,
  MeleeChaseController/RangedChaseController, SurfaceTrace, procedural pixel-art generators, and xUnit + GdUnit4 specs.
  Use when the user asks to create or add a new enemy type to the Godot/C# project.
---

# Add Enemy Archetype

Follow this workflow to add a new enemy without creating duplicate `CharacterBody2D` or projectile scripts.

## Steps

1. **Add the `WeaponKind` Key in Pure Simulation (`simulation/GdTesting.Simulation/Weapons/`)**
   - Keep `GdTesting.Simulation` 100% engine-free (zero `using Godot;` references).
   - Add a new entry to `WeaponKind`. Runtime weapons are constructed from `.tres` profiles as `ConfiguredWeapon` instances; optionally add a test-only preset class in `tests/GdTesting.Simulation.Tests/Weapons/` and register it in `WeaponCatalog.Create` if dedicated xUnit simulation fixtures are helpful.

2. **Generate Spritesheet & `SpriteFrames` (`tools/generate_<name>.py`)**
   - Follow the 4-row order (`down`, `left`, `right`, `up`), preserve mirrored pose symmetry via `tools/symmetry.py`, and match `attack_{dir}` frame durations to the weapon's `DurationSeconds`.
   - **Quadruped `up` (back) view:** Keep both hind paws planted on the ground during frontal attacks rather than lifting a rear paw.
   - **Top-down Pillow rotations:** Rotating a canonical `down` sprite with `Image.Transpose.ROTATE_270` produces `left`, `ROTATE_90` produces `right`, and `ROTATE_180` produces `up`.
   - Run `python3 tools/generate_<name>.py` and visually inspect every generated PNG with `read_file`.

3. **Create Godot Resources & Scene (`assets/weapons/`, `scenes/`)**
   - Create `assets/weapons/<weapon>.tres` using `MeleeWeaponProfile` or `RangedWeaponProfile` with explicit `AttackMoveProfile` entries and typed effects:
     - Melee: `MeleeStrikeProfile` (instant), `SweptMeleeProfile` (continuous `ActiveDurationSeconds > 0`), or `GrabMeleeProfile` (`HoldDurationSeconds > 0` + explicit `AbortOnMiss`), using `MeleeOrigin.FrontSurface` so `SurfaceTrace.FindFrontSurface` anchors hits past the front surface of the active hurtbox.
     - Ranged: `ProjectileShotProfile` paired with `CardinalMuzzleEmitter` (directional offsets) or `RadialProjectileEmitter` (scalar `SpawnDistance`) targeting a projectile scene under `scenes/projectiles/<projectile>.tscn` reusing `res://scenes/projectiles/Projectile.cs`.
   - Create `scenes/enemies/<name>.tscn` with a root `Pawn` (`Faction = 1`, `InitialWeapon`), an `AnimatedSprite2D`, `WeaponEffects`, and a melee or ranged chase controller. Add `CombatGizmos` or `PawnPreview` as needed.
   - Put the root on `enemy_body` and set its movement mask to `static | ally_body | enemy_body`. Add a direct child named `GeometryCollider` for the footprint that blocks movement.
   - Add a separate direct child `HurtboxArea` (`Area2D`) on `enemy_hurtbox` with mask `0`. Put the damage-receiving shape or polygon under this area. On the pawn's `Hurtbox` component, point `SimpleHurtbox.Collider` at that shape, or assign both directional shapes on `OrientedHurtbox`. An optional `HurtboxCenter` marker goes directly under the pawn. See the [layer table](../../../agents/architecture.md#2d-physics-layers-and-masks), [mage](../../../scenes/enemies/mage.tscn), and [brown bear](../../../scenes/enemies/brown_bear.tscn).

4. **Demo World & Arena Isolation**
   - Create a dedicated arena `scenes/arenas/<name>_arena.tscn` linked from `scenes/demo_world.tscn` via `TeleportPad` without spawning enemies into the Hub directly.

5. **Write Simulation Tests & GdUnit4 Scene Specs**
   - Add xUnit simulation tests in `tests/GdTesting.Simulation.Tests/WeaponTests.cs` and `PawnStateTests.cs`.
   - Create `specs/<Name>SceneSpec.cs` verifying:
     - Default `Faction`, `WeaponKind`, `MeleeChaseController`/`RangedChaseController`, `MeleeWeaponProfile`/`RangedWeaponProfile`, `MaxHealth`, `MoveSpeed`, `EngagementRange`, and `AnimatedSprite2D` offset.
     - Approaching from outside colliders and hitting the player across all 4 cardinal directions (plus diagonals for aimed projectiles). Call `EquipWeapon(EquippedProfile!)` right after repositioning if spawning inside `EngagementRange`.
     - Defeating the enemy in the expected number of hits.

6. **Update Docs & Validate**
   - Update `agents/architecture.md`, `agents/sprites.md`, and `docs/weapons.md` in English.
   - Run and verify 0 errors/warnings and 100% pass:
     - `dotnet build GdTesting.sln`
     - `/home/malk/Godot/Godot_v4.7.2-stable_mono_linux.x86_64 --headless --path . --import`
     - `dotnet build GdTesting.csproj -c ExportRelease`
     - `dotnet test --logger "console;verbosity=detailed"`
