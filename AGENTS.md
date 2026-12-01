# AGENTS.md

Mandatory instructions for agents working in this repository.

## Language & Documentation Rules (Mandatory)
- **Always write documentation in English:** All docs, markdown files (including `docs/` and `agents/`), comments, and docstrings must be written in English.
- **Always write code in English:** All identifiers (variables, functions, classes, animation names, filenames) and code comments/docstrings must be in English.

## Git Rules (Mandatory)
- **Do NOT touch staged files:** Never run `git add`, `git reset`, `git restore --staged`, `git rm --cached`, or any command that modifies the Git index/staging area.
- **Do NOT run `git commit` or `git push`:** Commits, pushes, and staging management are strictly reserved for the user.
- Read-only queries such as `git status` or `git diff` are allowed when needed.

## Documentation Folders
- `agents/` and `docs/` are tracked repository folders reserved for agent notes, plans, and project documentation (all written in English).

## Sprite Project Conventions (Godot 4)
- Weapon spritesheets use `64×64` px cells with foot pivot at `y = 46` (`offset = Vector2(0, -14)` on `AnimatedSprite2D`), 4 rows in order: `down`, `left`, `right` (horizontal mirror of `left`), `up`.
- Generator scripts live in `tools/` (ignored by Godot via `tools/.gdignore`).
- Do not save diagnostic previews or temporary files in the Godot project root.
