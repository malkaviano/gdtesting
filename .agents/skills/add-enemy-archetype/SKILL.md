---
name: add-enemy-archetype
description: >-
  Guides adding a new enemy archetype (melee or ranged) reusing Pawn, Weapon subclasses,
  ChaseAndStrikeController, SurfaceTrace, procedural pixel-art generators, and xUnit + GdUnit4 specs.
  Use when the user asks to create or add a new enemy type to the Godot/C# project.
---

# Add Enemy Archetype

Follow this workflow to add a new enemy without creating duplicate `CharacterBody2D` or projectile scripts.

## Steps

1. **Add the Concrete Weapon in Pure Simulation (`simulation/GdTesting.Simulation/Weapons/`)**
   - Keep `GdTesting.Simulation` 100% engine-free (zero `using Godot;` references).
   - Add a new entry to `WeaponKind` and create `<EnemyAttack>Weapon.cs` inheriting `Weapon`.
   - Register it in `WeaponCatalog.Create`.
   - Define `PrimaryAttack` with simulation-owned `DurationSeconds`, optional `AttackMotion` (windup, drive, distance), and `AttackEffect`:
     - Melee: `MeleeStrikeEffect` with `MeleeOrigin.FrontSurface` so `SurfaceTrace.FindFrontSurface` anchors the hit past the real front collider surface.
     - Ranged: `ProjectileShotEffect` with `ProjectileSpec` (`Speed`, `LifetimeSeconds`, `Damage`, `Knockback`).

2. **Generate Spritesheet & `SpriteFrames` (`tools/generate_<name>.py`)**
   - Follow the 4-row order (`down`, `left`, `right`, `up`) and match `attack_{dir}` frame durations to the weapon's `DurationSeconds`.
   - **Quadruped `up` (back) view:** Keep both hind paws planted on the ground during frontal attacks rather than lifting a rear paw.
   - **Top-down Pillow rotations:** Rotating a canonical `down` sprite with `Image.Transpose.ROTATE_270` produces `left`, `ROTATE_90` produces `right`, and `ROTATE_180` produces `up`.
   - Run `python3 tools/generate_<name>.py` and visually inspect every generated PNG with `read_file`.

3. **Create Godot Resources & Scene (`assets/weapons/`, `scenes/`)**
   - Create `assets/weapons/<weapon>.tres` (`WeaponProfile` referencing `WeaponKind` and `<name>_frames.tres`).
   - For ranged enemies, create `scenes/projectiles/<projectile>.tscn` reusing `res://scenes/projectiles/Projectile.cs` and set directional `Muzzle*` offsets on the `WeaponProfile`.
   - Create `scenes/enemies/<name>.tscn` with root `Pawn` (`Faction = 1`, `collision_layer = 2`, `collision_mask = 1`, `InitialWeapon`), child `AnimatedSprite2D`, collider (`CollisionShape2D` or `CollisionPolygon2D` covering `y = -12` so horizontal crossbow bolts hit cleanly), and child `ChaseAndStrikeController` with surface-clearance `EngagementRange`.

4. **Demo World & Spec Isolation**
   - If adding the enemy to `scenes/demo_world.tscn`, update single-entity `demo_world.tscn` specs (`PlayerSceneSpec` and existing enemy specs) to free unrelated enemy nodes at test startup.

5. **Write Simulation Tests & GdUnit4 Scene Specs**
   - Add concrete weapon and `PawnState` tests in `tests/GdTesting.Simulation.Tests/WeaponTests.cs` and `PawnStateTests.cs`.
   - Create `specs/<Name>SceneSpec.cs` verifying:
     - Default `Faction`, `WeaponKind`, `MaxHealth`, `MoveSpeed`, `EngagementRange`, and `AnimatedSprite2D` offset.
     - Approaching from outside colliders and hitting the player across all 4 cardinal directions (plus diagonals for aimed projectiles). Call `EquipWeapon(EquippedProfile!)` right after repositioning if the enemy starts within `EngagementRange` in `demo_world.tscn`.
     - Defeating the enemy in the expected number of hits.

6. **Update Docs & Validate**
   - Update `agents/architecture.md`, `agents/sprites.md`, and `docs/weapons.md` in English.
   - Run and verify 0 errors/warnings and 100% pass:
     - `dotnet build GdTesting.sln`
     - `/home/malk/Godot/Godot_v4.7.2-stable_mono_linux.x86_64 --headless --path . --import`
     - `dotnet build GdTesting.csproj -c ExportRelease`
     - `dotnet test GdTesting.sln --settings .runsettings`
