# Testing Guide

Testing architecture, commands, and conventions for C# gameplay code and Godot 4 scenes.

## Layer Split

1. **Pure Simulation (`simulation/GdTesting.Simulation/` → `tests/GdTesting.Simulation.Tests/`, xUnit)**
   - Targets pure `.NET` (`net10.0`) with **zero** `GodotSharp` or Godot engine dependencies (use `System.Numerics.Vector2`, pure C# types).
   - Both `simulation/` and `tests/` contain `.gdignore` so Godot skips them during resource scanning.
   - Put all deterministic gameplay rules here: movement math, facing resolution, weapon movesets (`Weapon` / `ConfiguredWeapon`), attack clocks in seconds (`PawnState`), projectiles (`ProjectileFlight`), health (`HealthState`), and AI policies (`ChaseAndStrikeBrain`). `tests/GdTesting.Simulation.Tests/Weapons/` holds `WeaponCatalog` and preset weapon fixtures for unit testing without cluttering the runtime library.

2. **Scene Integration Specs (`specs/`, GdUnit4 in `GdTesting.csproj`)**
   - Runs inside a real headless Godot runtime via `gdUnit4.api`, `gdUnit4.test.adapter`, and `ISceneRunner.Load(...)`.
   - Use for Godot wiring only: `Pawn` + specialized `PawnController` composition (`PlayerController`, `MeleeChaseController`, `RangedChaseController`), fail-fast `WeaponProfile` (`MeleeWeaponProfile`, `RangedWeaponProfile`, `HybridWeaponProfile`) and `ProjectileEmitterProfile` validation, multi-effect moves (`swipe_throw` melee swipe + thrown dagger projectile), ranged line-of-sight blocking (`RangedCombat`), physics layers (`PhysicsLayers`), `IDamageable` / `Projectile` collision wiring, `CombatGizmos` ownership, and `AnimatedSprite2D` playback.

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

## Conventions & Pitfalls

The scene test project loads the repository's `.runsettings` by default. It supplies `GODOT_BIN` and runs Godot headless. Use `--settings <path>` to select a different Godot installation or test configuration.

- **Naming & language:** Write all test classes, methods, comments, and docs in English. Name xUnit suites `*Tests.cs` (`tests/GdTesting.Simulation.Tests/`) and GdUnit4 suites `*Spec.cs` (`specs/`).
- **Keep `GdTesting.Simulation` engine-free:** Never add `using Godot;` or reference `GodotSharp` inside `simulation/GdTesting.Simulation/`.
- **GdUnit4 5.x runtime attributes:** Decorate scene spec classes (or test methods) with `[RequireGodotRuntime]` and use `[TestSuite]` / `[TestCase]`.
- **`ISceneRunner` lifetime & fluent input:** Pass `autoFree: true` to `ISceneRunner.Load(scenePath, autoFree: true)`. Methods like `SimulateKeyPressed(...)` return `ISceneRunner` (not `Task`), so chain `await runner.SimulateKeyPressed(Key.Key1).AwaitInputProcessed();`.
- **Release build exclusions:** `GdTesting.csproj` excludes `specs/**/*.cs`, `gdunit4_testadapter_v5/**/*.cs`, and `gdUnit4.*` NuGet packages when `Configuration == ExportRelease`.
- **Generated adapter folder:** `gdUnit4.test.adapter` generates `gdunit4_testadapter_v5/` in the repo root during `dotnet test`; it is ignored in `.gitignore`.
- **Directional & isolated scene specs:** Test melee and ranged engagement from outside colliders across all 4 cardinal directions (plus diagonals for aimed ranged attacks). When loading `demo_world.tscn` in single-entity GdUnit4 specs, free unrelated enemy nodes and reset attack state (`EquipWeapon`) after repositioning any enemy that may already spawn inside `EngagementRange`.
