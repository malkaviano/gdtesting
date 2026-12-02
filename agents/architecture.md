# Architecture Guide

Overview of the C# (`net10.0`) and Godot `4.7.2` Mono project structure, boundaries, and build configuration.

## Layer Split

1. **Pure Simulation (`simulation/GdTesting.Simulation/`)**
   - Pure `.NET 10` class library with **zero** `GodotSharp` or Godot engine references.
   - Uses `System.Numerics.Vector2` and deterministic state classes (for example `PlayerControllerState`, `WeaponStance`, `FacingDirection`).
   - Excluded from Godot resource scanning via `simulation/.gdignore` and excluded from `GdTesting.csproj` compilation.

2. **Godot Presentation & Scenes (`scenes/`)**
   - Thin `Godot.Node` adapters compiled inside `GdTesting.csproj` (referencing `GdTesting.Simulation`), such as `scenes/player/Player.cs`.
   - Owns input capture (`_UnhandledInput`, `Input.GetVector`), `CharacterBody2D.MoveAndSlide()`, `AnimatedSprite2D` playback, and `[Export]` wiring in `.tscn` scenes (`scenes/player/player.tscn`, `scenes/demo_world.tscn`).

3. **Assets (`assets/sprites/`)**
   - Generated sprite atlases (`*.png`) and `SpriteFrames` resources (`*.tres`) live under `assets/sprites/` (with matching generator output paths in `tools/` and `generate_atlas.py`). `icon.svg` stays at `res://` root.

## Solution & Build Configuration

- **`GdTesting.sln`:** Classic `.sln` solution linking `GdTesting.csproj`, `simulation/GdTesting.Simulation/GdTesting.Simulation.csproj`, and `tests/GdTesting.Simulation.Tests/GdTesting.Simulation.Tests.csproj`.
- **`GdTesting.csproj` (`Godot.NET.Sdk/4.7.2`, `net10.0`):**
  - Excludes `simulation/**;tests/**;tools/**;agents/**;docs/**` from Godot project compilation (`DefaultItemExcludes`).
  - When `Configuration != ExportRelease`: includes `gdUnit4.api`, `gdUnit4.test.adapter`, `gdUnit4.analyzers`, `Microsoft.NET.Test.Sdk`, and compiles `specs/**/*.cs`.
  - When `Configuration == ExportRelease`: strips `gdUnit4.*` dependencies and removes `specs/**/*.cs` and `gdunit4_testadapter_v5/**/*.cs` so test code never ships in release exports.

## Godot Project Settings (`project.godot`)

- **Main scene:** `res://scenes/demo_world.tscn`
- **Viewport:** `320×180` px with `default_texture_filter=0` (nearest-neighbor crisp pixel rendering)
- **Renderer & features:** `4.7`, `C#`, `Forward Plus`
- **Player body (`scenes/player/player.tscn`):** `CharacterBody2D` with `y_sort_enabled = true`, `texture_filter = 1`, `motion_mode = 1` (top-down floating), `AnimatedSprite2D` offset `(0, -14)`, and `CapsuleShape2D` (radius 8 px, height 26 px, centered at `(0, -12)`).

## Ignore Boundaries

- **Godot ignores (`.gdignore`):** `simulation/`, `tests/`, and `tools/` are hidden from the Godot editor/importer.
- **Git ignores (`.gitignore`):** `.godot/`, `/android/`, `bin/`, `obj/`, `TestResults/`, `gdunit4_testadapter_v5/`, and `*.user`. `agents/` and `docs/` remain tracked.
