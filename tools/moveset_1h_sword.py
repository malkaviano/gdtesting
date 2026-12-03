#!/usr/bin/env python3
"""
Generates 1H weapon spritesheets and optional Godot SpriteFrames by injecting main
and optional left-hand weapons/shields into registered movesets (`base`, `paired_cut`, `swipe_throw`).

Base layout (13x4, 832x256 px, 64x64 px cells, foot pivot at local y=30 -> canvas y=46):
  Row 0 (y=0):   down  (front view)
  Row 1 (y=64):  left  (profile left)
  Row 2 (y=128): right (profile right, left-hand item on the far arm)
  Row 3 (y=192): up    (back view)

Base columns:
  0..3:  Idle + walk cycle
  4..8:  Slash windup, active smear, follow-through, settle, recovery
  9..12: Thrust / offhand_thrust chamber, push-off, full reach, recovery
"""

import argparse
from pathlib import Path
from PIL import Image

from canvas import Canvas
import character_parts as cp
from moveset_rig import (
    BoundWeapon,
    LONGSWORD,
    MovesetSpec,
    SPRITES_DIR,
    WEAPONS,
    generate_thrown_dagger_assets,
    render_moveset_atlas,
    render_packed_clips_atlas,
    save_diagnostic_previews,
    write_loadout_sprite_frames,
    write_packed_sprite_frames,
    write_png_checked,
)
from overhead_slam import OVERHEAD_SLAM_SPEC
from paired_cut import PAIRED_CUT_SPEC
from palette import WEAPON_SKINS
from shields import SHIELDS
from swipe_throw import SWIPE_THROW_SPEC
from weapons import draw_slash_smear


def _walk_params(frame_idx):
    bob = -1 if frame_idx in (1, 3) else 0
    hair_bounce = 1 if frame_idx == 2 else (-1 if frame_idx == 1 else (1 if frame_idx == 3 else 0))
    hip_shift = -1 if frame_idx == 1 else (1 if frame_idx == 3 else 0)
    return bob, hair_bounce, hip_shift


def draw_front_offhand(c, offhand, dx=0, dy=0, swing=0):
    hand = cp.draw_down_viewer_right_arm(c, dx=dx, dy=dy, swing=swing)
    if offhand is not None:
        offhand.draw(c, offhand.front, hand)


def draw_back_torso(c, offhand, dx=0, dy=0, swing=0, raised_shoulder=False):
    arm = Canvas()
    hand = cp.draw_up_viewer_left_arm(arm, dx=dx, dy=dy, swing=swing)
    if offhand is not None:
        offhand.draw(c, offhand.back, hand)
        c.composite_layer(arm.img)
    cp.draw_torso_up(c, dx=dx, dy=dy)
    if raised_shoulder:
        cp.draw_up_right_shoulder_raised(c, dx=dx, dy=dy)
    if offhand is None:
        c.composite_layer(arm.img)


def make_down_frame(col, skin, offhand, draw_weapon):
    c = Canvas(64, 64, ox=16, oy=16)

    if col < 4:
        bob, hair_bounce, hip_shift = _walk_params(col)
        l_swing = -1 if col == 1 else (1 if col == 3 else 0)
        r_swing = 1 if col == 1 else (-1 if col == 3 else 0)

        cp.draw_shadow(c, dx=0, dy=0, wide=1 if col in (1, 3) else 0)
        cp.draw_legs_down(c, col, dx=0, dy=0)
        cp.draw_torso_down(c, dx=0, dy=bob, hip_shift=hip_shift)
        draw_front_offhand(c, offhand, dx=0, dy=bob, swing=r_swing)
        hx, hy = cp.draw_down_viewer_left_arm(c, dx=0, dy=bob, swing=l_swing)
        draw_weapon(c, hx, hy - 1, "down_left")
        cp.draw_head_down(c, dx=0, dy=bob, hair_bounce=hair_bounce)
        return c.img

    if col == 4:
        dx, dy = -1, -1
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_down(c, "windup", dx=dx, dy=0)
        cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=-1)
        draw_front_offhand(c, offhand, dx=dx, dy=dy, swing=1)
        cp.draw_arm_to_hand(c, (dx + 8, 17 + dy), (dx + 6, 13), is_front=True, skin_tone="hi")
        draw_weapon(c, dx + 6, 13, "up_left")
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=-1)
        return c.img

    if col == 5:
        dx, dy = 1, 2
        cp.draw_shadow(c, dx=dx, dy=0, wide=2)
        cp.draw_legs_down(c, "lunge", dx=dx, dy=0)
        cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=1)
        draw_front_offhand(c, offhand, dx=dx, dy=dy, swing=-4)
        draw_slash_smear(
            c,
            center_xy=(17, 21),
            rx=22,
            ry=18,
            start_deg=178,
            sweep_deg=-175,
            max_thickness=6.5,
            skin=skin,
            mode="active",
        )
        cp.draw_arm_to_hand(c, (dx + 9, 17 + dy), (dx + 20, 22), is_front=True, skin_tone="hi")
        draw_weapon(c, dx + 20, 22, "right")
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=1)
        return c.img

    if col == 6:
        dx, dy = 1, 2
        cp.draw_shadow(c, dx=dx, dy=0, wide=2)
        cp.draw_legs_down(c, "follow", dx=dx, dy=0)
        cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=1)
        draw_front_offhand(c, offhand, dx=dx, dy=dy, swing=-4)
        draw_slash_smear(
            c,
            center_xy=(17, 21),
            rx=21,
            ry=17,
            start_deg=170,
            sweep_deg=-124,
            max_thickness=4.0,
            skin=skin,
            mode="trail",
        )
        cp.draw_arm_to_hand(c, (dx + 9, 17 + dy), (dx + 20, 23), is_front=True, skin_tone="hi")
        draw_weapon(c, dx + 20, 23, "down_right")
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=1)
        return c.img

    if col == 7:
        dx, dy = 0, 1
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_down(c, 0, dx=dx, dy=0)
        cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=0)
        draw_front_offhand(c, offhand, dx=dx, dy=dy, swing=0)
        cp.draw_arm_to_hand(c, (8, 17 + dy), (11, 23), is_front=True, skin_tone="hi")
        draw_weapon(c, 11, 23, "down")
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=0)
        return c.img

    cp.draw_shadow(c, dx=0, dy=0, wide=0)
    cp.draw_legs_down(c, 0, dx=0, dy=0)
    cp.draw_torso_down(c, dx=0, dy=0, hip_shift=0)
    draw_front_offhand(c, offhand, dx=0, dy=0, swing=0)
    cp.draw_arm_to_hand(c, (8, 17), (10, 22), is_front=True, skin_tone="hi")
    draw_weapon(c, 10, 22, "down_left")
    cp.draw_head_down(c, dx=0, dy=0, hair_bounce=0)
    return c.img


def make_profile_frame(direction, col, skin, offhand, draw_weapon):
    """Draw in left-facing coordinates and composite arms in anatomical order."""
    if col < 4:
        dy, hair, _ = _walk_params(col)
        if offhand is None and col == 3:
            hair = -1
        dx = 0
        stance = col
        hand = (12 + (0, 1, 0, -1)[col], 20 + dy)
        guard = (13 + (0, -1, 0, 1)[col], 20 + dy)
        blade = "shallow_down_left"
    elif col < 9:
        dx, dy, hair, stance, hand, guard, blade = (
            (1, 0, 1, "windup", (21, 14), (12, 19), "up_right"),
            (-3, 1, -1, "lunge", (6, 21), (13, 20), "down_left"),
            (-2, 1, -1, "follow", (8, 22), (14, 21), "down_left"),
            (-1, 0, 0, 0, (10, 21), (13, 20), "down_left"),
            (0, 0, 0, 0, (12, 20), (13, 20), "shallow_down_left"),
        )[col - 4]
    else:
        dx, stance, hand, guard = (
            (1, "windup", (16, 21), (12, 19)),
            (-1, "lunge", (9, 20), (13, 20)),
            (-3, "lunge", (4, 19), (14, 20)),
            (-1, "follow", (10, 20), (13, 20)),
        )[col - 9]
        dy = hair = 0
        blade = "left"

    c, sword_arm, offhand_arm, torso = Canvas(), Canvas(), Canvas(), Canvas()
    offhand_near = direction == "left" and offhand is not None
    wide = 2 if col in (5, 6) else int(col in (1, 3, 4, 7) or col >= 9)
    cp.draw_shadow(c, dx=dx if col < 9 else 0, wide=wide)
    cp.draw_legs_left(torso, stance, dx=dx if col < 9 else 0)
    cp.draw_torso_left(torso, dx=dx, dy=dy)

    if offhand is None:
        cp.draw_left_far_arm(offhand_arm, stance, dx=dx, dy=dy if col >= 4 else 0)
    else:
        if not offhand_near:
            offhand.draw(offhand_arm, offhand.far_side, guard)
        cp.draw_arm_to_hand(offhand_arm, (15 + dx, 17 + dy), guard, is_front=offhand_near,
                            skin_tone="hi" if offhand_near else "mid", outline_sleeve=False)
        if offhand_near:
            offhand.draw(offhand_arm, offhand.near_side, guard)

    if col in (5, 6):
        active = col == 5
        draw_slash_smear(sword_arm, center_xy=(11, 20), rx=21 if active else 20,
                         ry=19 if active else 18, start_deg=252 if active else 248,
                         sweep_deg=-118 if active else -96, max_thickness=6.5 if active else 4.0,
                         skin=skin, mode="active" if active else "trail")
    fingers_over_hilt = offhand is None and col == 4
    if fingers_over_hilt:
        draw_weapon(sword_arm, *hand, blade)
    cp.draw_arm_to_hand(sword_arm, (dx + (14 if col in (5, 6) else 15), 17 + dy), hand,
                        is_front=not offhand_near, skin_tone="mid" if offhand_near else "hi",
                        outline_sleeve=col in (4, 5, 6) or col >= 9)
    if col in (10, 11):
        draw_thrust_streaks(sword_arm, "left", hand, skin)
    if not fingers_over_hilt:
        draw_weapon(sword_arm, *hand, blade)

    far_arm, near_arm = (sword_arm, offhand_arm) if offhand_near else (offhand_arm, sword_arm)
    c.composite_layer(far_arm.img)
    c.composite_layer(torso.img)
    if col == 4:
        cp.draw_head_left(c, dx=dx, dy=dy, hair_bounce=hair)
    c.composite_layer(near_arm.img)
    if col != 4:
        cp.draw_head_left(c, dx=dx, dy=dy, hair_bounce=hair)
    if direction == "right":
        return c.img.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    return c.img


def make_up_frame(col, skin, offhand, draw_weapon):
    c = Canvas(64, 64, ox=16, oy=16)

    if col < 4:
        bob, hair_bounce, _ = _walk_params(col)
        l_swing = 1 if col == 1 else (-1 if col == 3 else 0)
        r_swing = -1 if col == 1 else (1 if col == 3 else 0)

        cp.draw_shadow(c, dx=0, dy=0, wide=1 if col in (1, 3) else 0)
        cp.draw_legs_up(c, col, dx=0, dy=0)
        draw_back_torso(c, offhand, dx=0, dy=bob, swing=l_swing)
        hx, hy = cp.draw_up_viewer_right_arm(c, dx=0, dy=bob, swing=r_swing)
        draw_weapon(c, hx, hy - 1, "down_right")
        cp.draw_head_up(c, dx=0, dy=bob, hair_bounce=hair_bounce)
        return c.img

    if col == 4:
        dx, dy = 1, 1
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_up(c, "windup", dx=dx, dy=0)
        draw_back_torso(c, offhand, dx=dx, dy=dy, swing=1)
        hx, hy = dx + 25, 16
        draw_weapon(c, hx, hy, "up_right")
        cp.draw_arm_to_hand(c, (dx + 22, 17 + dy), (hx, hy), is_front=False, skin_tone="mid")
        cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=1)
        return c.img

    if col == 5:
        dx, dy = -1, -2
        cp.draw_shadow(c, dx=dx, dy=0, wide=2)
        draw_slash_smear(
            c,
            center_xy=(14, 13),
            rx=23,
            ry=18,
            start_deg=352,
            sweep_deg=-168,
            max_thickness=6.5,
            skin=skin,
            mode="active",
        )
        hx, hy = dx + 7, 13
        draw_weapon(c, hx, hy, "left")
        cp.draw_arm_to_hand(c, (dx + 20, 17 + dy), (hx, hy), is_front=False, skin_tone="mid")
        cp.draw_legs_up(c, "lunge", dx=dx, dy=0)
        draw_back_torso(c, offhand, dx=dx, dy=dy, swing=0, raised_shoulder=True)
        cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=-1)
        return c.img

    if col == 6:
        dx, dy = -1, -2
        cp.draw_shadow(c, dx=dx, dy=0, wide=2)
        draw_slash_smear(
            c,
            center_xy=(14, 13),
            rx=21,
            ry=17,
            start_deg=345,
            sweep_deg=-124,
            max_thickness=4.0,
            skin=skin,
            mode="trail",
        )
        hx, hy = dx + 7, 14
        draw_weapon(c, hx, hy, "up_left")
        cp.draw_arm_to_hand(c, (dx + 20, 17 + dy), (hx, hy), is_front=False, skin_tone="mid")
        cp.draw_legs_up(c, "follow", dx=dx, dy=0)
        draw_back_torso(c, offhand, dx=dx, dy=dy, swing=0, raised_shoulder=True)
        cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=-1)
        return c.img

    if col == 7:
        dx, dy = 0, -1
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_up(c, 0, dx=dx, dy=0)
        draw_back_torso(c, offhand, dx=dx, dy=dy, swing=0)
        hx, hy = 24, 19
        draw_weapon(c, hx, hy, "right")
        cp.draw_arm_to_hand(c, (21, 17 + dy), (hx, hy), is_front=False, skin_tone="mid")
        cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=0)
        return c.img

    cp.draw_shadow(c, dx=0, dy=0, wide=0)
    cp.draw_legs_up(c, 0, dx=0, dy=0)
    draw_back_torso(c, offhand, dx=0, dy=0, swing=0)
    hx, hy = 22, 20
    cp.draw_arm_to_hand(c, (21, 17), (hx, hy), is_front=False, skin_tone="mid")
    draw_weapon(c, hx, hy, "down_right")
    cp.draw_head_up(c, dx=0, dy=0, hair_bounce=0)
    return c.img


def draw_thrust_streaks(c, direction, hand, skin):
    ux, uy = {"left": (-1, 0), "up": (0, -1), "down": (0, 1)}[direction]
    for offset, length in ((3, 7), (-3, 4)):
        for i in range(length):
            x = hand[0] + ux * (4 + i) - uy * offset
            y = hand[1] + uy * (4 + i) + ux * offset
            c.blend_p(x, y, skin["slash_tail"] if i < 2 else skin["slash_mid"])


def make_thrust_frame(direction, pose, skin, offhand, draw_weapon):
    c = Canvas()
    stance = ("windup", "lunge", "lunge", "follow")[pose]
    cp.draw_shadow(c, wide=1)
    if direction == "down":
        dy = (-1, 1, 2, 1)[pose]
        hand = ((9, 18), (9, 22), (9, 27), (10, 22))[pose]
        cp.draw_legs_down(c, stance)
        cp.draw_torso_down(c, dy=dy)
        draw_front_offhand(c, offhand, dy=dy, swing=-2)
        cp.draw_arm_to_hand(c, (8, 17 + dy), hand, is_front=True)
        cp.draw_head_down(c, dy=dy)
    else:
        dy = (1, -1, -2, 0)[pose]
        hand = ((23, 21), (24, 15), (25, 9), (24, 15))[pose]
        cp.draw_legs_up(c, stance)
        draw_back_torso(c, offhand, dy=dy, swing=1)
        cp.draw_arm_to_hand(c, (21, 17 + dy), hand, is_front=False)
        cp.draw_head_up(c, dy=dy)

    if pose in (1, 2):
        draw_thrust_streaks(c, direction, hand, skin)
    draw_weapon(c, *hand, direction)
    return c.img


def make_pose(direction, col, skin, offhand, draw_weapon):
    if direction in ("left", "right"):
        return make_profile_frame(direction, col, skin, offhand, draw_weapon)
    if col >= 9:
        return make_thrust_frame(direction, col - 9, skin, offhand, draw_weapon)
    builder = make_down_frame if direction == "down" else make_up_frame
    return builder(col, skin, offhand, draw_weapon)


def make_base_frame(direction: str, col: int, main: BoundWeapon, offhand):
    """Render one frame of the base 13-column moveset for any injected weapon and off-hand item."""
    if isinstance(offhand, BoundWeapon) and col >= 9:
        # Reflect the thrust rig to extend the off-hand forward while keeping the main blade ready.
        facing = {"left": "right", "right": "left"}.get(direction, direction)
        frame = make_pose(facing, col, offhand.skin, main.guarded, offhand.draw)
        return frame.transpose(Image.Transpose.FLIP_LEFT_RIGHT)

    resting = offhand.guarded if isinstance(offhand, BoundWeapon) else offhand
    return make_pose(direction, col, main.skin, resting, main.draw)


def _make_slash_frame(direction: str, pose: int, main: BoundWeapon, offhand):
    resting = offhand.guarded if isinstance(offhand, BoundWeapon) else offhand
    return make_pose(direction, pose + 4, main.skin, resting, main.draw)


def _make_thrust_frame(direction: str, pose: int, main: BoundWeapon, offhand):
    mapped_col = (9, 10, 11, 12, 8)[pose]
    resting = offhand.guarded if isinstance(offhand, BoundWeapon) else offhand
    return make_pose(direction, mapped_col, main.skin, resting, main.draw)


def _make_offhand_thrust_frame(direction: str, pose: int, main: BoundWeapon, offhand):
    if not isinstance(offhand, BoundWeapon):
        raise ValueError("Clip 'offhand_thrust' requires --offhand-weapon.")
    if pose == 4:
        return make_base_frame(direction, 8, main, offhand)
    mapped_col = (9, 10, 11, 12)[pose]
    facing = {"left": "right", "right": "left"}.get(direction, direction)
    frame = make_pose(facing, mapped_col, offhand.skin, main.guarded, offhand.draw)
    return frame.transpose(Image.Transpose.FLIP_LEFT_RIGHT)


LOCOMOTION_SPEC = MovesetSpec(
    name="locomotion",
    columns=4,
    requires_offhand=False,
    render_frame=make_base_frame,
    preview_columns=range(4),
)
SLASH_SPEC = MovesetSpec(
    name="slash",
    columns=5,
    requires_offhand=False,
    render_frame=_make_slash_frame,
    preview_columns=range(5),
    animation_name="attack",
    fps=12.0,
    frame_durations=(1.1, 0.7, 0.9, 0.8, 0.9),
)
THRUST_SPEC = MovesetSpec(
    name="thrust",
    columns=5,
    requires_offhand=False,
    render_frame=_make_thrust_frame,
    preview_columns=range(5),
    animation_name="thrust",
    fps=20.0,
    frame_durations=(1.0, 1.0, 2.0, 1.0, 1.0),
)
OFFHAND_THRUST_SPEC = MovesetSpec(
    name="offhand_thrust",
    columns=5,
    requires_offhand=True,
    render_frame=_make_offhand_thrust_frame,
    preview_columns=range(5),
    animation_name="offhand_thrust",
    fps=25.0,
    frame_durations=(1.0, 1.0, 2.0, 1.0, 1.0),
)

BASE_SPEC = MovesetSpec(
    name="base",
    columns=13,
    requires_offhand=False,
    render_frame=make_base_frame,
    preview_columns=range(4, 9),
)
MOVESETS = {spec.name: spec for spec in (BASE_SPEC, PAIRED_CUT_SPEC, SWIPE_THROW_SPEC, OVERHEAD_SLAM_SPEC)}
CLIPS = {
    spec.name: spec
    for spec in (SLASH_SPEC, THRUST_SPEC, OFFHAND_THRUST_SPEC, OVERHEAD_SLAM_SPEC, PAIRED_CUT_SPEC, SWIPE_THROW_SPEC)
}


def _parse_move_tokens(tokens: list[str]) -> list[tuple[MovesetSpec, str]]:
    parsed: list[tuple[MovesetSpec, str]] = []
    used_names: set[str] = set()
    for token in tokens:
        if ":" in token:
            clip_name, anim_name = token.split(":", 1)
            if not anim_name:
                raise ValueError(f"Invalid move token '{token}': expected clip[:anim_name].")
        else:
            clip_name, anim_name = token, None

        if clip_name not in CLIPS:
            available = ", ".join(CLIPS)
            raise ValueError(f"Unknown move clip '{clip_name}'. Available clips: {available}.")

        spec = CLIPS[clip_name]
        resolved_anim = anim_name or spec.animation_name
        if not resolved_anim:
            raise ValueError(f"Move clip '{clip_name}' requires an explicit animation name alias.")
        if resolved_anim in used_names:
            raise ValueError(f"Duplicate animation name '{resolved_anim}' in --moves.")
        used_names.add(resolved_anim)
        parsed.append((spec, resolved_anim))
    return parsed


def _loadout_stem(main: BoundWeapon, left_item) -> str:
    parts = ["character", "1h", main.name]
    if main.skin_name != main.art.default_skin:
        parts.append(main.skin_name)
    if left_item is not None:
        parts.append(left_item.name)
        if isinstance(left_item, BoundWeapon) and left_item.skin_name != left_item.art.default_skin:
            parts.append(left_item.skin_name)
    return "_".join(parts)


def build_atlas(
    out_dir=SPRITES_DIR,
    skin_name=None,
    shield=None,
    preview_dir=None,
    *,
    weapon=LONGSWORD,
    offhand_weapon=None,
    offhand_skin_name=None,
    replace=False,
    moveset="base",
    moves=None,
    paired_cut=False,
    write_frames=False,
):
    out_dir.mkdir(parents=True, exist_ok=True)
    main = weapon.bind(skin_name)
    if offhand_weapon is not None and shield is not None:
        raise ValueError("The left hand can hold one item.")

    offhand = offhand_weapon.bind(offhand_skin_name) if offhand_weapon is not None else shield
    stem = _loadout_stem(main, offhand)

    if moves is not None:
        parsed_moves = _parse_move_tokens(list(moves))
        clip_specs = [spec for spec, _anim in parsed_moves]
        atlas_path = out_dir / f"{stem}_64x64.png"
        atlas = render_packed_clips_atlas(
            LOCOMOTION_SPEC,
            clip_specs,
            main,
            offhand,
            validate_mirror=(offhand is None),
        )
        write_png_checked(atlas, atlas_path, replace=replace)
        total_cols = LOCOMOTION_SPEC.columns + sum(spec.columns for spec in clip_specs)
        if preview_dir is not None:
            save_diagnostic_previews(atlas, atlas_path, preview_dir, range(LOCOMOTION_SPEC.columns, total_cols))
        if write_frames:
            placements: list[tuple[MovesetSpec, str, int]] = []
            cursor = LOCOMOTION_SPEC.columns
            for spec, anim_name in parsed_moves:
                placements.append((spec, anim_name, cursor))
                cursor += spec.columns
            write_packed_sprite_frames(
                out_dir / f"{stem}_frames.tres",
                atlas_path.name,
                total_cols,
                placements,
            )
        return atlas_path

    if paired_cut:
        moveset = "paired_cut"

    specs = [spec for spec in (BASE_SPEC, PAIRED_CUT_SPEC, SWIPE_THROW_SPEC) if not spec.requires_offhand or isinstance(offhand, BoundWeapon)] if moveset == "all" else [MOVESETS[moveset]]

    written: list[Path] = []
    extra_for_frames: list[tuple[MovesetSpec, str]] = []
    for spec in specs:
        suffix = f"_{spec.name}" if spec.name != "base" else ""
        atlas_path = out_dir / f"{stem}{suffix}_64x64.png"
        atlas = render_moveset_atlas(
            spec,
            main,
            offhand,
            validate_mirror=(spec is BASE_SPEC and offhand is None),
        )
        write_png_checked(atlas, atlas_path, replace=replace)
        written.append(atlas_path)
        if spec.animation_name is not None:
            extra_for_frames.append((spec, atlas_path.name))
        if preview_dir is not None:
            save_diagnostic_previews(atlas, atlas_path, preview_dir, spec.preview_columns)

    if write_frames:
        # When running for a single non-base moveset, wire that moveset onto the base sheet cleanly.
        if not extra_for_frames and moveset == "base":
            extra_for_frames = []
        write_loadout_sprite_frames(
            out_dir / f"{stem}_frames.tres",
            f"{stem}_64x64.png",
            offhand_is_weapon=isinstance(offhand, BoundWeapon),
            extra_movesets=extra_for_frames,
        )

    return written[-1]


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--list", action="store_true", help="List registered weapons, shields, skins, and movesets")
    parser.add_argument("--preview-dir", type=Path, help="Output directory for optional diagnostic previews")
    parser.add_argument("--weapon", choices=WEAPONS, default=LONGSWORD.name)
    parser.add_argument("--skin", choices=WEAPON_SKINS, help="Optional palette skin override for main weapon")
    offhand_group = parser.add_mutually_exclusive_group()
    offhand_group.add_argument("--shield", choices=["none", *SHIELDS], default="none")
    offhand_group.add_argument("--offhand-weapon", choices=WEAPONS, help="Left-hand weapon for a dual-wield set")
    parser.add_argument("--offhand-skin", choices=WEAPON_SKINS, help="Optional palette skin override for off-hand weapon")
    parser.add_argument("--moveset", choices=[*MOVESETS, "all"], default="base", help="Legacy fixed moveset sheet(s) to generate")
    parser.add_argument(
        "--moves",
        nargs="+",
        metavar="CLIP[:ANIM]",
        help="On-demand composable clip(s) packed after locomotion (e.g. slash overhead_slam or thrust:attack)",
    )
    parser.add_argument("--paired-cut", action="store_true", help="Alias for --moveset paired_cut")
    parser.add_argument("--write-frames", action="store_true", help="Write/update matching SpriteFrames .tres")
    parser.add_argument("--projectile-strip", action="store_true", help="Also generate 16x16 thrown dagger projectile assets")
    parser.add_argument("--out-dir", type=Path, default=SPRITES_DIR)
    parser.add_argument("--replace", action="store_true", help="Update existing PNGs if content differs")
    args = parser.parse_args()

    if args.list:
        print("Weapons :", ", ".join(WEAPONS))
        print("Shields :", ", ".join(SHIELDS))
        print("Skins   :", ", ".join(WEAPON_SKINS))
        print("Movesets:", ", ".join(MOVESETS))
        print("Clips   :", ", ".join(CLIPS))
        raise SystemExit(0)

    if args.paired_cut and not args.offhand_weapon:
        parser.error("--paired-cut requires --offhand-weapon")

    try:
        build_atlas(
            args.out_dir,
            skin_name=args.skin,
            shield=SHIELDS.get(args.shield),
            weapon=WEAPONS[args.weapon],
            offhand_weapon=WEAPONS.get(args.offhand_weapon),
            offhand_skin_name=args.offhand_skin,
            preview_dir=args.preview_dir,
            replace=args.replace,
            moveset=args.moveset,
            moves=args.moves,
            paired_cut=args.paired_cut,
            write_frames=args.write_frames,
        )
        if args.projectile_strip:
            generate_thrown_dagger_assets(
                args.out_dir,
                skin_name=args.offhand_skin or WEAPONS["dagger"].default_skin,
                replace=args.replace,
                preview_dir=args.preview_dir,
            )
    except (FileExistsError, ValueError) as error:
        parser.exit(1, f"{error}\n")
