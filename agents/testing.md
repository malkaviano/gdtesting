# Testing Guide

Testing architecture, commands, and conventions for C# gameplay code and Godot 4 scenes.

## Layer Split

1. **Pure Simulation (`simulation/GdTesting.Simulation/` → `tests/GdTesting.Simulation.Tests/`, xUnit)**
   - Targets pure `.NET` (`net10.0`) with **zero** `GodotSharp` or Godot engine dependencies (use `System.Numerics.Vector2`, pure C# types).
   - Both `simulation/` and `tests/` contain `.gdignore` so Godot skips them during resource scanning.
   - Put all deterministic gameplay rules here: movement math, facing resolution, explicit `WeaponCatalog` / `WeaponDefinition` / `WeaponId` definitions, weapon movesets (`Weapon` / `ConfiguredWeapon`), attack clocks in seconds (`PawnState`), projectiles (`ProjectileFlight`), health (`HealthState`), and AI policies (`ChaseAndStrikeBrain`, `TargetTracker<TTarget>`).

2. **Scene Integration Specs (`specs/`, GdUnit4 in `GdTesting.csproj`)**
   - Runs inside a real headless Godot runtime via `gdUnit4.api`, `gdUnit4.test.adapter`, and `ISceneRunner.Load(...)`.
   - Use for Godot wiring only: `Pawn` + specialized `PawnController` composition (`PlayerController`, `MeleeChaseController`, `RangedChaseController`), `EquipmentManager` slot occupancy and snapshot hydration, `WeaponCatalog` `SpriteFrames` / projectile scene asset verification, multi-effect moves (`swipe_throw` melee swipe + thrown dagger projectile), ranged line-of-sight blocking (`RangedCombat`), physics layers (`PhysicsLayers`), `IDamageable` / `Projectile` collision wiring, `CombatGizmos` ownership, and `AnimatedSprite2D` playback.

## Solution & Folder Layout

```text
GdTesting.sln
GdTesting.csproj                   # Godot.NET.Sdk/4.7.2 (scenes/ + specs/ in Debug)
.runsettings                       # Sets GODOT_BIN and --headless for gdUnit4.test.adapter
simulation/
  .gdignore
  GdTesting.Simulation/            # Pure .NET 10 library (Combat/, Weapons/, Pawns/, AI/)
tests/
  .gdignore
  GdTesting.Simulation.Tests/      # xUnit unit tests referencing GdTesting.Simulation
scenes/                            # Godot Node scripts (*.cs) and *.tscn scenes
specs/                             # GdUnit4 scene specs (*Spec.cs), excluded from ExportRelease
```

## Commands

- **Run fast xUnit simulation tests only:**
  ```bash
  dotnet test tests/GdTesting.Simulation.Tests/GdTesting.Simulation.Tests.csproj
  ```
- **Run GdUnit4 scene specs only:**
  ```bash
  dotnet test GdTesting.csproj
  ```
- **Run full solution (xUnit + GdUnit4):**
  ```bash
  dotnet test
  ```
- **Verify release export build (ensures test/spec code is excluded):**
  ```bash
  dotnet build GdTesting.csproj -c ExportRelease
  ```

## Firebolt verification

Run from the repository root. Use the xUnit command above for flight math. Run the mage suite for the staff-tip origin, the `(60, -40)` diagonal hit, and the dodge.

```sh
dotnet test GdTesting.csproj --filter FullyQualifiedName~MageSceneSpec
```

To check generated flight art, write both outputs to a temporary directory. Each `cmp` exits silently when its files match. The suite does not run these comparisons automatically.

```sh
preview_dir=$(mktemp -d)
python3 tools/generate_firebolt.py --out-dir "$preview_dir"
cmp "$preview_dir/firebolt_16x16.png" assets/sprites/firebolt_16x16.png
cmp "$preview_dir/firebolt_frames.tres" assets/sprites/firebolt_frames.tres
```

For a hit clip, set `GODOT_BIN` in the shell to the .NET-enabled Godot executable. Leave the player at the starting position and record three seconds. Use a different filename for each take. [Godot Movie Maker](https://docs.godotengine.org/en/stable/tutorials/animation/creating_movies.html)

```sh
dotnet build GdTesting.csproj
"$GODOT_BIN" --path . --write-movie /tmp/mage-hit.avi --fixed-fps 60 --quit-after 180 \
  res://scenes/arenas/mage_arena.tscn
```

Keep the renderer, camera scale, and starting positions the same between takes. To repeat a dodge, move the player on the same frame of the windup. Fix the particle seed if comparing individual sparks. [Gameplay review criteria](../docs/harness.md#gameplay-review-checklist)

## Conventions & Pitfalls

The scene test project loads the repository's `.runsettings` by default. It supplies `GODOT_BIN` and runs Godot headless. The checked-in path is specific to one machine. Use `--settings <path>` to select local settings on another checkout. A portability improvement would be to give a shell-supplied `GODOT_BIN` precedence over this default and run the full solution on a clean checkout in CI. The repository currently has no CI workflow.

- **Naming & language:** Write all test classes, methods, comments, and docs in English. Name xUnit suites `*Tests.cs` (`tests/GdTesting.Simulation.Tests/`) and GdUnit4 suites `*Spec.cs` (`specs/`).
- **Keep `GdTesting.Simulation` engine-free:** Never add `using Godot;` or reference `GodotSharp` inside `simulation/GdTesting.Simulation/`.
- **GdUnit4 5.x runtime attributes:** Decorate scene spec classes (or test methods) with `[RequireGodotRuntime]` and use `[TestSuite]` / `[TestCase]`.
- **`ISceneRunner` lifetime & fluent input:** Pass `autoFree: true` to `ISceneRunner.Load(scenePath, autoFree: true)`. Methods like `SimulateKeyPressed(...)` return `ISceneRunner` (not `Task`), so chain `await runner.SimulateKeyPressed(Key.Key1).AwaitInputProcessed();`.
- **Release build exclusions:** `GdTesting.csproj` excludes `specs/**/*.cs`, `gdunit4_testadapter_v5/**/*.cs`, and `gdUnit4.*` NuGet packages when `Configuration == ExportRelease`.
- **Generated adapter folder:** `gdUnit4.test.adapter` generates `gdunit4_testadapter_v5/` in the repo root during `dotnet test`; it is ignored in `.gitignore`.
- **Directional & isolated scene specs:** Test melee and ranged engagement from outside colliders across all 4 cardinal directions (plus diagonals for aimed ranged attacks). `EquipmentManager.Equip` rejects swaps while `IsAttacking || IsOnCooldown` (`PawnState.CanChangeWeapon`), so specs should pause physics (`SetPhysicsProcess(false)`), reposition enemies before their attack starts, or wait for recovery before equipping a different weapon.
- **Synthetic test worlds vs. authored map specs:** Behavioral, combat, equipment, prop, and enemy specs must build isolated synthetic `Node2D` worlds through `SpecWorld` helpers (`CreateWorldAsync`, `CreatePlayerWorldAsync`, `CreateDuelAsync`) in `specs/SceneFixtures.cs`, instantiating only the pawn or prop scenes under test. Only map-contract, portal-routing, and start-marker specs (`TeleportHubSceneSpec`, `PlayerStartSpec`, `SceneTransitionSpec`) load `SpecScenes.Hub` or `SpecScenes.*Arena` so authored map edits never break unrelated mechanic tests.
