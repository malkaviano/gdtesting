# Sprite & Asset Guide

Godot 4 pixel-art spritesheet conventions, `SpriteFrames` animation layout, and Python generator tools.

## Cell & Pivot Conventions

- **Armed character sheets (`64×64` px cells):** Character body is drawn in `32×32` local space centered horizontally, with the foot pivot at local `y = 30` → canvas `y = 46`. `AnimatedSprite2D` uses `offset = Vector2(0, -14)` so the character stands on its feet pivot.
- **Wolf sheet (`wolf_48x48.png`):** `528×192` RGBA (`11×4` grid of `48×48` px cells) with foot baseline at `y = 37` and `AnimatedSprite2D` `offset = Vector2(0, -13)`.
- **Spider sheet (`spider_32x32.png`):** `352×128` RGBA (`11×4` grid of `32×32` px cells) drawn in pure top-down view with `AnimatedSprite2D` `offset = Vector2(0, -10)`.
- **Zombie sheet (`zombie_48x48.png`):** `528×192` RGBA (`11×4` grid of `48×48` px cells) with foot baseline at `y = 37` and `AnimatedSprite2D` `offset = Vector2(0, -13)`.
- **Skeleton sheet (`skeleton_64x64.png`):** `768×256` RGBA (`12×4` grid of `64×64` px cells) with foot baseline at `y = 46` and `AnimatedSprite2D` `offset = Vector2(0, -14)`.
- **Werewolf sheet (`werewolf_64x64.png`):** `960×256` RGBA (`15×4` grid of `64×64` px cells) with foot baseline at `y = 50` and `AnimatedSprite2D` `offset = Vector2(0, -18)`.
- **Brown bear sheet (`brown_bear_64x64.png`):** `704×256` RGBA (`11×4` grid of `64×64` px cells) with foot baseline at `y = 49` and `AnimatedSprite2D` `offset = Vector2(0, -17)`.
- **Mage sheet (`mage_64x64.png`):** `832×256` RGBA (`13×4` grid of `64×64` px cells) with foot pivot `(32, 46)` and `AnimatedSprite2D` `offset = Vector2(0, -14)`.
- **Venom glob strip (`venom_glob_16x16.png`):** `64×16` RGBA (`4×1` strip of `16×16` px cells: `down`, `left`, `right`, `up`).
- **Teleport pad (`teleport_pad_32x32.png`):** `32×32` RGBA arcane stone portal ring used by `scenes/world/teleport_pad.tscn`.
- **Unarmed character sheet (`character_unarmed_32x32.png`):** `128×128` RGBA (`4×4` grid of `32×32` px cells).
- **Helmet overlay strips (`helmet_hood_32x32.png`, `helmet_cap_32x32.png`, `helmet_full_32x32.png`):** `128×32` RGBA (`4×1` horizontal strips of `32×32` px cells: `down`, `left`, `right`, `up`) aligned to the character's local `32×32` head space (`AnimatedSprite2D/HelmetOverlay`, synchronized via `PlayerHeadAnchors`).
- **Cuirass, sleeve, pants & boots overlay assets (`cuirass_leather_32x32.png`, `cuirass_plate_32x32.png`, `cuirass_*_sleeves.png`, `pants_*_lut.png`, `boots_*_lut.png`):** `128×32` RGBA 4-direction torso strips, `7×1` sleeve palette LUTs, `4×5` pants row LUTs (`local_y = 22..26`), and `5×6` boot row LUTs (`local_y = 25..30`) applied by `assets/shaders/player_armor.gdshader` (`AnimatedSprite2D/BodyArmorOverlay`) strictly under arms, weapons, shields, crossbows, and slash arcs.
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
| `paired_cut_{dir}` | 5 | `20.0` | `false` | Dual-wield inward cut (`character_1h_<main>_<offhand>_paired_cut_64x64.png`, e.g., Longsword + Shortsword slot 7) |
| `swipe_throw_{dir}` | 7 | `20.0` | `false` | Dual-wield sword swipe followed by throwing off-hand weapon and belt redraw (`character_1h_<main>_<offhand>_swipe_throw_64x64.png`, slot 6) |
| `overhead_slam_{dir}` | 6 | `20.0` | `false` | Composable 1H overhead downward crush + ground shockburst (`tools/overhead_slam.py`, packed in `character_1h_mace_64x64.png` / `character_1h_mace_kite_shield_64x64.png`, slot 8) |
| `ground_slam_{dir}` | 7 | `20.0` | `false` | Composable 2H overhead slam + expanding ground shockwave ring (`tools/ground_slam_2h.py`, packed in `character_2h_warhammer_64x64.png`, slot 9) |
| `offhand_thrust_{dir}` | 5 | `25.0` | `false` | Off-hand thrust animation stored in dual-wield `*_frames.tres` |
| `dagger_{dir}` | 1 | `5.0` | `true` | Thrown bronze-hilted dagger projectile strip stored in `dagger_frames.tres` (`dagger_16x16.png`) |
| `bolt_{dir}` | 1 | `5.0` | `true` | Stored in `bolt_xbow_frames.tres` |
| `venom_{dir}` | 1 | `5.0` | `true` | Stored in `venom_glob_frames.tres` |

## Generator Pipeline (`tools/`)

- `tools/` is ignored by Godot (`tools/.gdignore`) and uses Python 3 + Pillow (`PIL`). Sprite textures go into `assets/sprites/`. The [Meadow generator](#meadow-terrain) also writes native resources into `scenes/terrain/`.
- **Shared modules:** `tools/palette.py`, `tools/canvas.py`, `tools/character_parts.py`, `tools/weapons.py`, `tools/shields.py`, `tools/moveset_rig.py`, `tools/overhead_slam.py`, `tools/ground_slam_2h.py`, `tools/paired_cut.py`, `tools/swipe_throw.py`.
- **Entry generators:**
  - `tools/generate_helmets.py` → `assets/sprites/helmet_hood_32x32.png`, `assets/sprites/helmet_cap_32x32.png`, `assets/sprites/helmet_full_32x32.png` (`128×32` 4-direction overlay strips)
  - `tools/generate_armor.py` → `assets/sprites/cuirass_leather_32x32.png`, `assets/sprites/cuirass_plate_32x32.png` (`128×32` 4-direction cuirass strips), `cuirass_*_sleeves.png` (`7×1` sleeve LUTs), `pants_*_lut.png` (`4×5` pants LUTs), and `boots_*_lut.png` (`5×6` boot LUTs)
  - `generate_atlas.py` (root) → `assets/sprites/character_unarmed_32x32.png` (`128×128`) + `assets/sprites/character_sprite_frames.tres`
  - Run `python3 -B tools/generate_villagers.py --replace` to rebuild the farmer, smith, hooded clerk and child sheets and their `SpriteFrames`. The first 160 px of each `208×128` sheet use four walk poses and one extra idle pose per row. The adults reuse the unarmed rig. The child has a 21 px silhouette with the same foot pivot. Idle loops use columns 0 and 4 at 2 fps. Walking uses columns 1, 2, 3 and 0 at 7 fps for adults and 10 fps for the child. The last 48 px hold four vertically stacked `48×32` poses for `scatter_grain`, `hammer`, `read` (4 fps) or `hop` (8 fps).
  - `tools/moveset_1h_sword.py` → weapon-injected 1H loadout generator supporting both legacy fixed sheets (`base` `832×256`, `paired_cut` `320×256`, `swipe_throw` `448×256`) and on-demand packed clip atlases via `--moves <clip[:anim_name]> ...` (plus thrown dagger strip `dagger_16x16.png`, `64×16`, and matching `SpriteFrames` `.tres` files; see below)
  - `tools/moveset_2h_sword.py` → weapon-injected 2H loadout generator (`greatsword`, `warhammer`) supporting both the legacy 2H greatsword sheet (`1216×256`, `19×4`) and on-demand packed 2H clip atlases via `--moves <clip[:anim_name]> ...` (`heavy_slash_2h`, `whirlwind_2h`, `ground_slam_2h`), plus matching `SpriteFrames` `.tres` files (see below)
  - `tools/moveset_xbow.py` → `assets/sprites/character_xbow_64x64.png` (`768×256`, `12×4`) + `assets/sprites/character_xbow_frames.tres`, plus `assets/sprites/bolt_xbow_16x16.png` (`64×16`) + `assets/sprites/bolt_xbow_frames.tres`
  - `tools/generate_bear.py` → `assets/sprites/brown_bear_64x64.png` (`704×256`, `11×4`) + `assets/sprites/brown_bear_frames.tres` (`walk_{dir}` @ `7.0` fps, non-looping 5-frame `death_{dir}` @ `10.0` fps sideways/head-down collapse)
  - `tools/generate_wolf.py` → `assets/sprites/wolf_48x48.png` (`528×192`, `11×4`) + `assets/sprites/wolf_frames.tres` (`walk_{dir}` @ `10.0` fps, non-looping 5-frame `death_{dir}` @ `10.0` fps sideways/head-down collapse)
  - `tools/generate_spider.py` → `assets/sprites/spider_32x32.png` (`352×128`, `11×4`) + `assets/sprites/spider_frames.tres` (`walk_{dir}` @ `10.0` fps, non-looping 5-frame `death_{dir}` @ `10.0` fps squashed/split arachnid with severed legs), plus `assets/sprites/venom_glob_16x16.png` (`64×16`) + `assets/sprites/venom_glob_frames.tres`
  - Run `python3 tools/generate_firebolt.py` to regenerate the three-frame flame and `firebolt_frames.tres` in four directions. Firebolt uses the shared particle droplet for its embers and impact sparks.
  - Run `python3 tools/generate_particle_textures.py` to regenerate the tintable 5×5 droplet. The trail and both splashes in `scenes/effects/` share this texture. For a new splash color, inherit `droplet_splash.tscn` and set **Self Modulate** on its root. Assign the blood variant to `BloodSplashScene` on a pawn (gated by `ShowBloodSplash`) or other hit impacts to `ImpactScene` on a projectile (`CausesBloodSplash` controls whether hits trigger target blood splash). The projectile's child trail emitter goes in `Trail`.
  - `tools/generate_zombie.py` → `assets/sprites/zombie_48x48.png` (`528×192`, `11×4`) + `assets/sprites/zombie_frames.tres` (`walk_{dir}` @ `5.0` fps, `attack_{dir}` `2.00 s` immediate grab/bite, non-looping 5-frame `death_{dir}` @ `10.0` fps dismembered floor parts)
  - `tools/generate_skeleton.py` → `assets/sprites/skeleton_64x64.png` (`768×256`, `12×4`) + `assets/sprites/skeleton_frames.tres` (`walk_{dir}` @ `8.0` fps, `attack_{dir}` `0.70 s` with subtle 1 px blade-aligned trail on strike frame and clean follow-through last frame, plus non-looping 5-frame `death_{dir}` @ `10.0` fps bone-pile collapse ending on a permanent floor corpse pile)
  - `tools/generate_werewolf.py` → `assets/sprites/werewolf_64x64.png` (`960×256`, `15×4`) + `assets/sprites/werewolf_frames.tres` (`walk_{dir}` @ `11.0` fps, non-looping 5-frame `death_{dir}` @ `10.0` fps collapse in blood pool)
  - `tools/generate_teleport_pad.py` → `assets/sprites/teleport_pad_32x32.png` (`32×32`)
  - `tools/generate_village_small.py` → the small village stamps in `assets/sprites/`. Ground marks: `dirt_patch_24x16.png`, `pebble_cluster_24x16.png`, `weed_flower_16x16.png`, and `grass_tuft_16x16.png` (`64×16`, four `16×16` sway frames) with `grass_tuft_frames.tres` (`sway` at 4 fps, looping). Clutter has no baked shadow: `grain_sack_24x24.png`, `crate_24x24.png`, `bucket_16x24.png`, `stool_24x16.png`, `chopped_log_24x16.png`, `fence_post_16x24.png`, `milestone_16x24.png`. Intact props fit within 24×24 px. The destructible crate swaps to `crate_destroyed_32x24.png` at the same foot pivot, with space for the fallen boards. Scenes live in `scenes/props/` and are laid out in `scenes/arenas/village_yard.tscn`.
  - The cart lane in `village_yard.tscn` uses three Pillow generators. Run `python3 tools/generate_wattle.py` for the straight, corner and end of the fence and both field gate poses, `python3 tools/generate_haystack.py` for the loose straw mound, and `python3 tools/generate_handcart.py` for the empty oak cart. Each pose has a matching scene in `scenes/props/`. The open gate leaves a 20 px passage, and the cart handles extend past its footprint.
  - Run `python3 tools/generate_mage.py --replace` to build `mage_64x64.png` (`832×256`, `13×4`) and `mage_frames.tres`. Each directional row has one idle pose, five staff-casting poses, two walking poses, and five humanoid collapse `death_{dir}` poses. The crystal points toward the target on frame 2 (zero-based) of each `cast_{dir}` clip. The release time is the sum of the first two frame weights divided by 9 FPS. The staff profile stores the crystal offsets relative to the foot pivot (32, 46).
- **Clean root rule:** Never write diagnostic zoom previews or temporary test PNGs into the Godot project root.

### Meadow terrain

Edit [the village grid](../tools/maps/village_yard.txt) and run `python3 -B tools/generate_meadow.py` from the project root. Each character covers 16×16 pixels. Use `.` for grass and `#` for dirt. Keep every row the same width. The village places the top-left corner of the grid at (0, 88). Buildings, animated grass tufts and other props remain in the arena scene.

For another map, add `tools/maps/<name>.txt`, run the same command and instance `scenes/terrain/<name>_meadow.tscn` in the new scene. Changes to generated scenes are overwritten on regeneration. The shared [meadow.tscn](../scenes/terrain/meadow.tscn) supplies the repeating grass and a collision-free `TileMapLayer`. Empty cells reveal grass. The Godot **Terrains → Dirt → Connect** brush can preview edits on this layer.

The generator builds `meadow_grass.png`, `meadow_dirt_16x16.png` and `meadow.tres`. Side connections and corners shared by four dirt cells give 47 distinct shapes. Common shapes have three variants selected by cell coordinates, so changing one path leaves distant tiles stable. The generator writes Godot 4 format 0 cell data. Run `dotnet test GdTesting.csproj --filter FullyQualifiedName~MeadowSpec` to compare the village grid and baked connections with Godot's terrain brush.

### One-handed equipment combinations

`tools/moveset_1h_sword.py` uses [moveset_rig.py](../tools/moveset_rig.py) (`WeaponArt` / `BoundWeapon` / `MovesetSpec`) so any registered 1H weapon (`longsword`, `shortsword`, `dagger`, `mace`, `axe`) and palette skin (`--skin`, `--offhand-skin`) can be injected cleanly either into fixed movesets (`--moveset base|paired_cut|swipe_throw|overhead_slam|all`) or packed on demand after `locomotion` (`4×4`) via `--moves <clip[:anim_name]> ...` (for example `--moves slash overhead_slam` or `--moves thrust:attack overhead_slam`). Run `python3 tools/moveset_1h_sword.py --list` to inspect all registered weapons, shields, skins, movesets, and clips.

| Command | Output in `assets/sprites/` |
| --- | --- |
| `python3 tools/moveset_1h_sword.py` | `character_1h_longsword_64x64.png` (original sword alone) |
| `python3 tools/moveset_1h_sword.py --weapon longsword --shield oak_shield` | `character_1h_longsword_oak_shield_64x64.png` (second press of `2`) |
| `python3 tools/moveset_1h_sword.py --weapon longsword --offhand-weapon dagger --moveset swipe_throw --write-frames --projectile-strip` | `character_1h_longsword_dagger_64x64.png`, `character_1h_longsword_dagger_swipe_throw_64x64.png`, `dagger_16x16.png`, `dagger_frames.tres`, and `character_1h_longsword_dagger_frames.tres` (player slot 6) |
| `python3 tools/moveset_1h_sword.py --weapon longsword --offhand-weapon shortsword --moveset base` + `--moveset paired_cut --write-frames` | `character_1h_longsword_shortsword_64x64.png`, `character_1h_longsword_shortsword_paired_cut_64x64.png`, and `character_1h_longsword_shortsword_frames.tres` (player slot 7) |
| `python3 tools/moveset_1h_sword.py --weapon mace --moves slash overhead_slam --write-frames` | `character_1h_mace_64x64.png` (`960×256`, `15×4`, zero unused `thrust` columns) and `character_1h_mace_frames.tres` |
| `python3 tools/moveset_1h_sword.py --weapon mace --shield kite_shield --moves slash overhead_slam --write-frames` | `character_1h_mace_kite_shield_64x64.png` (`960×256`, `15×4`, metallic kite shield on off-hand) and `character_1h_mace_kite_shield_frames.tres` (player slot 8) |

Generate the axe with `python3 tools/moveset_1h_sword.py --weapon axe --moves slash overhead_slam --write-frames`. Add `--shield oak_shield` or `--shield kite_shield` for either shield variant. The mace uses the same clips. For the longsword with kite shield, use `--weapon longsword --shield kite_shield --write-frames` with the default moveset.

### Two-handed equipment combinations

`tools/moveset_2h_sword.py` uses `WeaponArt2H` / `BoundWeapon2H` in [moveset_rig.py](../tools/moveset_rig.py) (`greatsword`, `warhammer`) and supports legacy `character_2h_greatsword_64x64.png` generation or on-demand clip packing after `locomotion_2h` (`4×4`) via `--moves <clip[:anim_name]> ...` (`heavy_slash_2h`, `whirlwind_2h`, `ground_slam_2h`). Run `python3 tools/moveset_2h_sword.py --list` to inspect registered 2H weapons, skins, and clips.

| Command | Output in `assets/sprites/` |
| --- | --- |
| `python3 tools/moveset_2h_sword.py` | `character_2h_greatsword_64x64.png` (`1216×256`, `19×4`, player slot 4) |
| `python3 tools/moveset_2h_sword.py --weapon warhammer --moves heavy_slash_2h ground_slam_2h --write-frames` | `character_2h_warhammer_64x64.png` (`1088×256`, `17×4`, zero unused `whirlwind` columns) and `character_2h_warhammer_frames.tres` (player slot 9) |

Use `--out-dir /tmp/sword-trials` to test changes or inject new combinations without touching project assets. Identical PNGs are left in place. Updating an existing PNG requires `--replace`. Optional `--preview-dir /tmp/sword-preview` writes 3x full-sheet and 5x zoomed attack previews per atlas.

- **New shield:** Define a `ShieldModel` in `tools/shields.py` and register it in `SHIELDS` under its filename-safe name. Supply a palette and four pixel views (front, back, near side, far side). In each view, `.` is transparent and `grip` is the zero-based pixel aligned with the hand. Draw both side views facing left. The generator handles pose offsets and draw order.
- **Injecting a new 1H weapon across movesets:** Add a palette skin in `tools/palette.py` (`WEAPON_SKINS`), implement a hand-anchored renderer in `tools/weapons.py` accepting `(canvas, hand_x, hand_y, orientation, skin, draw_grip_over_hand=False)`, and register a `WeaponArt` in `tools/moveset_rig.py` (`WEAPONS`) with `guard_views`. Any clip or moveset (`slash`, `thrust`, `overhead_slam`, `paired_cut`, `swipe_throw`) renders automatically with that weapon in either hand.
- **Adding a new composable clip/moveset:** Implement `render_frame(direction, col, main: BoundWeapon, offhand)` and export a `MovesetSpec`, then register it in `CLIPS` (and `MOVESETS` if standalone) in `tools/moveset_1h_sword.py`. Pass `--moves ... --write-frames` to pack only the needed clips and generate the corresponding Godot `SpriteFrames` `.tres` automatically.
