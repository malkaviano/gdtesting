# Testing Guide

Testing architecture, commands, and conventions for C# gameplay code and Godot 4 scenes.

## Layer Split

1. **Pure Simulation (`simulation/Test.Simulation/` → `tests/Test.Simulation.Tests/`, xUnit)**
   - Targets pure `.NET` (`net10.0`) with **zero** `GodotSharp` or Godot engine dependencies (use `System.Numerics.Vector2`, pure C# types).
   - Both `simulation/` and `tests/` contain `.gdignore` so Godot skips them during resource scanning.
   - Put all deterministic gameplay rules here: movement math, facing resolution, stances, attack state machines, projectiles, damage, timers, and cooldowns.

2. **Scene Integration Specs (`specs/`, GdUnit4 in `Test.csproj`)**
   - Runs inside a real headless Godot runtime via `gdUnit4.api`, `gdUnit4.test.adapter`, and `ISceneRunner.Load(...)`.
   - Use for Godot wiring only: node hierarchy, `[Export]` resource assignments (`SpriteFrames`), pivot offsets, input handling, and `AnimatedSprite2D` playback.

## Solution & Folder Layout

```text
Test.sln
Test.csproj                        # Godot.NET.Sdk/4.7.2 (scenes/ + specs/ in Debug)
.runsettings                       # Sets GODOT_BIN for gdUnit4.test.adapter
simulation/
  .gdignore
  Test.Simulation/                 # Pure .NET 10 library (no Godot deps)
tests/
  .gdignore
  Test.Simulation.Tests/           # xUnit unit tests referencing Test.Simulation
scenes/                            # Godot Node scripts (*.cs) and *.tscn scenes
specs/                             # GdUnit4 scene specs (*Spec.cs), excluded from ExportRelease
```

## Commands

- **Run fast xUnit simulation tests only:**
  ```bash
  dotnet test tests/Test.Simulation.Tests/Test.Simulation.Tests.csproj
  ```
- **Run GdUnit4 scene specs only:**
  ```bash
  dotnet test Test.csproj --settings .runsettings
  ```
- **Run full solution (xUnit + GdUnit4):**
  ```bash
  dotnet test Test.sln --settings .runsettings
  ```
- **Verify release export build (ensures test/spec code is excluded):**
  ```bash
  dotnet build Test.csproj -c ExportRelease
  ```

## Conventions & Pitfalls

- **Naming & language:** Write all test classes, methods, comments, and docs in English. Name xUnit suites `*Tests.cs` (`tests/Test.Simulation.Tests/`) and GdUnit4 suites `*Spec.cs` (`specs/`).
- **Keep `Test.Simulation` engine-free:** Never add `using Godot;` or reference `GodotSharp` inside `simulation/Test.Simulation/`.
- **GdUnit4 5.x runtime attributes:** Decorate scene spec classes (or test methods) with `[RequireGodotRuntime]` and use `[TestSuite]` / `[TestCase]`.
- **`ISceneRunner` lifetime & fluent input:** Pass `autoFree: true` to `ISceneRunner.Load(scenePath, autoFree: true)`. Methods like `SimulateKeyPressed(...)` return `ISceneRunner` (not `Task`), so chain `await runner.SimulateKeyPressed(Key.Key1).AwaitInputProcessed();`.
- **Release build exclusions:** `Test.csproj` excludes `specs/**/*.cs`, `gdunit4_testadapter_v5/**/*.cs`, and `gdUnit4.*` NuGet packages when `Configuration == ExportRelease`.
- **Generated adapter folder:** `gdUnit4.test.adapter` generates `gdunit4_testadapter_v5/` in the repo root during `dotnet test`; it is ignored in `.gitignore`.
