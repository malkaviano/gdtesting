# Sprite & Asset Guide

Godot 4 pixel-art spritesheet conventions, `SpriteFrames` animation layout, and Python generator tools.

## Cell & Pivot Conventions

- **Armed character sheets (`64×64` px cells):** Character body is drawn in `32×32` local space centered horizontally, with the foot pivot at local `y = 30` → canvas `y = 46`. `AnimatedSprite2D` uses `offset = Vector2(0, -14)` so the character stands on its feet pivot.
- **Wolf sheet (`wolf_48x48.png`):** `288×192` RGBA (`6×4` grid of `48×48` px cells) with foot baseline at `y = 37` and `AnimatedSprite2D` `offset = Vector2(0, -13)`.
- **Spider sheet (`spider_32x32.png`):** `192×128` RGBA (`6×4` grid of `32×32` px cells) drawn in pure top-down view with `AnimatedSprite2D` `offset = Vector2(0, -10)`.
- **Zombie sheet (`zombie_48x48.png`):** `288×192` RGBA (`6×4` grid of `48×48` px cells) with foot baseline at `y = 37` and `AnimatedSprite2D` `offset = Vector2(0, -13)`.
- **Skeleton sheet (`skeleton_64x64.png`):** `384×256` RGBA (`6×4` grid of `64×64` px cells) with foot baseline at `y = 46` and `AnimatedSprite2D` `offset = Vector2(0, -14)`.
- **Werewolf sheet (`werewolf_64x64.png`):** `640×256` RGBA (`10×4` grid of `64×64` px cells) with foot baseline at `y = 50` and `AnimatedSprite2D` `offset = Vector2(0, -18)`.
- **Venom glob strip (`venom_glob_16x16.png`):** `64×16` RGBA (`4×1` strip of `16×16` px cells: `down`, `left`, `right`, `up`).
- **Teleport pad (`teleport_pad_32x32.png`):** `32×32` RGBA arcane stone portal ring used by `scenes/world/teleport_pad.tscn`.
- **Unarmed character sheet (`character_unarmed_32x32.png`):** `128×128` RGBA (`4×4` grid of `32×32` px cells).
- **Crossbow bolt strip (`bolt_xbow_16x16.png`):** `64×16` RGBA (`4×1` horizontal strip of `16×16` px cells: `down`, `left`, `right`, `up`, with the tip leading each cell).

## Row Order & Visual Style

- Every character sheet uses **4 rows** in fixed order:
  1. Row 0: `down` (front view)
  2. Row 1: `left` (profile left)
  3. Row 2: `right` (usually a horizontal mirror of `left`; the sword-and-shield sheet swaps arm depth to preserve handedness)
  4. Row 3: `up` (back view)
- Pixel rendering uses nearest-neighbor filtering (`default_texture_filter=0` / `texture_filter = 1`), selective hue-shifted outlines (`tools/palette.py`), and a semi-transparent ground oval shadow anchored at local `y = 28..30`.

## Animation Specs (`*_frames.tres`)

| Animation | Frames | FPS | Loop | Notes |
| --- | --- | --- | --- | --- |
| `idle_{dir}` | 1 | `5.0` | `true` | `{dir}` in `down`, `left`, `right`, `up` |
| `walk_{dir}` | 4 | `8.0` | `true` | Walk cycle across 4 columns |
| `attack_{dir}` | 3, 5, or 6 | `10.0` or `12.0` | `false` | `5` frames for 1H longsword & crossbow; `6` frames for 2H greatsword; `3` poses (`4 → 5 → 0`) @ `10.0` fps (`1.10 s` bear, `0.80 s` wolf, `1.20 s` spider, `0.70 s` skeleton, `0.65 s` werewolf slash); `6` poses @ `10.0` fps (`2.00 s`) for zombie bite |
| `rend_{dir}` | 3 | `10.0` | `false` | Werewolf heavy overhead claw slam (`0.85 s`) |
| `pounce_{dir}` | 3 | `10.0` | `false` | Werewolf crouch and forward claw pounce (`0.75 s`) |
| `thrust_{dir}` | 5 | `20.0` | `false` | 1H longsword chamber, push-off, held extension, retraction, and guard |
| `whirlwind_{dir}` | 10 | `24.0` | `false` | 2H greatsword brace, eight rotation steps, then recovery |
| `backstep_shot_{dir}` | 6 | `20.0` | `false` | Crossbow crouch, backstep, plant, fire, recoil, and reload |
| `bolt_{dir}` | 1 | `5.0` | `true` | Stored in `bolt_xbow_frames.tres` |
| `venom_{dir}` | 1 | `5.0` | `true` | Stored in `venom_glob_frames.tres` |

## Generator Pipeline (`tools/`)

- `tools/` is ignored by Godot (`tools/.gdignore`) and uses Python 3 + Pillow (`PIL`). All generators output into `assets/sprites/`.
- **Shared modules:** `tools/palette.py`, `tools/canvas.py`, `tools/character_parts.py`, `tools/weapons.py`.
- **Entry generators:**
  - `generate_atlas.py` (root) → `assets/sprites/character_unarmed_32x32.png` (`128×128`) + `assets/sprites/character_sprite_frames.tres`
  - `tools/moveset_1h_sword.py` → one `832×256` PNG per one-handed loadout (see below)
  - `tools/moveset_2h_sword.py` → `assets/sprites/character_2h_greatsword_64x64.png` (`1216×256`, `19×4`) + `assets/sprites/character_2h_greatsword_frames.tres`
  - `tools/moveset_xbow.py` → `assets/sprites/character_xbow_64x64.png` (`768×256`, `12×4`) + `assets/sprites/character_xbow_frames.tres`, plus `assets/sprites/bolt_xbow_16x16.png` (`64×16`) + `assets/sprites/bolt_xbow_frames.tres`
  - `tools/generate_bear.py` → `assets/sprites/brown_bear_64x64.png` (`384×256`, `6×4`) + `assets/sprites/brown_bear_frames.tres` (`walk_{dir}` @ `7.0` fps)
  - `tools/generate_wolf.py` → `assets/sprites/wolf_48x48.png` (`288×192`, `6×4`) + `assets/sprites/wolf_frames.tres` (`walk_{dir}` @ `10.0` fps)
  - `tools/generate_spider.py` → `assets/sprites/spider_32x32.png` (`192×128`, `6×4`) + `assets/sprites/spider_frames.tres` (`walk_{dir}` @ `10.0` fps), plus `assets/sprites/venom_glob_16x16.png` (`64×16`) + `assets/sprites/venom_glob_frames.tres`
  - `tools/generate_zombie.py` → `assets/sprites/zombie_48x48.png` (`288×192`, `6×4`) + `assets/sprites/zombie_frames.tres` (`walk_{dir}` @ `5.0` fps, `attack_{dir}` `2.00 s` immediate grab/bite)
  - `tools/generate_skeleton.py` → `assets/sprites/skeleton_64x64.png` (`448×256`, `7×4`) + `assets/sprites/skeleton_frames.tres` (`walk_{dir}` @ `8.0` fps, `attack_{dir}` `0.70 s` with subtle 1 px blade-aligned trail on strike frame and clean follow-through last frame)
  - `tools/generate_werewolf.py` → `assets/sprites/werewolf_64x64.png` (`640×256`, `10×4`) + `assets/sprites/werewolf_frames.tres` (`walk_{dir}` @ `11.0` fps)
  - `tools/generate_teleport_pad.py` → `assets/sprites/teleport_pad_32x32.png` (`32×32`)
- **Clean root rule:** Never write diagnostic zoom previews or temporary test PNGs into the Godot project root.

### One-handed equipment combinations

Player slot 2 equips the longsword alone. Slot 5 pairs it with a round oak shield. The shield art is baked into the longsword atlas so it follows the existing walk, slash, and thrust timing. The sword stays in the right hand. The left profile shows the shield in front of the torso, and the right profile lets the torso cover it.

| Command | PNG in `assets/sprites/` |
| --- | --- |
| `python3 tools/moveset_1h_sword.py` | `character_1h_longsword_64x64.png` (original sword alone) |
| `python3 tools/moveset_1h_sword.py --weapon longsword --shield oak_shield` | `character_1h_longsword_oak_shield_64x64.png` (player slot 5) |
| `python3 tools/moveset_1h_sword.py --weapon longsword --offhand-weapon dagger` | `character_1h_longsword_dagger_64x64.png` (player slot 6) |

Use `--out-dir /tmp/sword-trials` to try changes to an existing model. Identical PNGs are left in place. Updating a PNG with different contents at the same path requires `--replace`. Optional `--preview-dir /tmp/sword-preview` writes previews in a subdirectory for each combination.

- **New shield:** Define a `ShieldModel` in `tools/shields.py` and register it in `SHIELDS` under its filename-safe name. Supply a palette and four pixel views (front, back, near side, far side). In each view, `.` is transparent and `grip` is the zero-based pixel aligned with the hand. Draw both side views facing left. The generator handles pose offsets and draw order.
- **New one-handed weapon using the same poses:** Register a `WeaponArt` in `WEAPONS` in `tools/moveset_1h_sword.py` with a distinct filename-safe name, a palette key, and a renderer matching `draw_1h_longsword`'s hand and orientation parameters. The palette supplies slash and thrust effects. Registered equipment appears in `--help`. Each combination gets its own PNG.
- **Dual wield:** The first weapon occupies the right hand and drives the slash. The second occupies the left. For slot 6, the secondary closes both blades together. Generate its separate five-column sheet with `python3 tools/moveset_1h_sword.py --offhand-weapon dagger --paired-cut`. Column 2 is the contact pose at 0.15 s. Each weapon supplies its own blade renderer, palette and guard orientations. The ordered item names identify the atlas. The set profile owns attack timings, reach and movement.
- **Use a variant in Godot:** Give it a separate `SpriteFrames` resource with the original frame regions and timings. Set its atlas texture to the variant PNG and assign the frames to the weapon profile. The bare sword and oak shield both have frames in `assets/sprites/`.
