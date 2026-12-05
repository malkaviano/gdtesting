# AGENTS.md

Mandatory instructions for agents working in this repository.

## Language & Documentation Rules (Mandatory)
- **Always write documentation in English:** All docs, markdown files (including `docs/` and `agents/`), comments, and docstrings must be written in English.
- **Always write code in English:** All identifiers (variables, functions, classes, animation names, filenames) and code comments/docstrings must be in English.

## Git Rules (Mandatory)
- **Edit the working tree and leave staging to the user.** Edit files as needed even when they already have staged changes. The user reviews the working-tree diff and stages it. Never run `git add`, `git mv`, `git rm`, `git reset`, `git restore --staged`, `git rm --cached`, or any command that modifies the Git index/staging area (use plain `mv` / `rm -f` instead).
- **Do NOT run `git commit` or `git push`:** Commits, pushes, and staging management are strictly reserved for the user.
- Read-only queries such as `git status` or `git diff` are allowed when needed.

## Guides & Documentation
- Keep `agents/` and `docs/` tracked and written in English; never save diagnostic previews or temporary files in the Godot project root.
- [agents/architecture.md](agents/architecture.md) — C# (`net10.0`) and Godot 4.7 project layout, simulation vs scene boundaries, and build configuration.
- [agents/testing.md](agents/testing.md) — xUnit simulation tests (`tests/`), GdUnit4 scene specs (`specs/`), and test commands.
- [agents/sprites.md](agents/sprites.md) — Godot 4 spritesheet conventions, animation specs, and `tools/` Python generators.
- [docs/docker.md](docs/docker.md) — Build the Ubuntu test image and run a branch in a disposable container.
- [docs/harness.md](docs/harness.md) — Gameplay design review using Firebolt as an example of what tests, clips, and playtesting can establish.
- [docs/weapons.md](docs/weapons.md) — Implemented weapon stances, controls, and combat design notes.
