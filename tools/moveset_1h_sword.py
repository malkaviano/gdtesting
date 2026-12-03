#!/usr/bin/env python3
"""
Generates a 13x4 RGBA atlas for a one-handed weapon and an optional left-hand item.
Each ordered pair has a separate 832x256 px PNG with 64x64 px cells.

Grid layout (64x64 cells, foot pivot at local y=30 -> canvas y=46):
  Row 0 (y=0):   down  (front view)
  Row 1 (y=64):  left  (profile left)
  Row 2 (y=128): right (profile right, left-hand item on the far arm)
  Row 3 (y=192): up    (back view)

Columns:
  0: Idle / Walk frame 0
  1: Walk step A
  2: Walk pass
  3: Walk step B
  4: Attack Windup
  5: Attack Active Smear
  6: Attack Extension / Follow-through
  7: Attack Settle
  8: Attack Recovery
  9..12: Thrust chamber, push-off, full reach, and retraction
"""

import argparse
import base64
from dataclasses import dataclass
from functools import partial
from io import BytesIO
from pathlib import Path
from collections.abc import Callable
from PIL import Image, ImageDraw

from palette import T, WEAPON_SKINS
from canvas import Canvas
import character_parts as cp
from paired_cut import make_paired_cut_frame
from shields import SHIELDS
from symmetry import validate_mirrored_poses
from weapons import draw_1h_longsword, draw_dagger, draw_slash_smear


@dataclass(frozen=True)
class GuardedBlade:
    """Bind a weapon renderer to the grip views used by the supporting hand."""
    renderer: Callable
    front: str
    back: str
    near_side: str
    far_side: str

    def draw(self, canvas, view, hand):
        self.renderer(canvas, *hand, view)


@dataclass(frozen=True)
class WeaponArt:
    name: str
    default_skin: str
    renderer: Callable
    guard_views: tuple[str, str, str, str] = ("down_right", "down_left", "shallow_down_left", "shallow_down_left")

    def bind(self, skin):
        return partial(self.renderer, skin=skin, draw_grip_over_hand=True)


LONGSWORD = WeaponArt("longsword", "steel_longsword_1h", draw_1h_longsword)
DAGGER = WeaponArt("dagger", "bronze_hilt_dagger", draw_dagger,
                   ("up_right", "up_left", "up_left", "up_left"))
WEAPONS = {item.name: item for item in (LONGSWORD, DAGGER)}
PROJECT_ROOT = Path(__file__).resolve().parent.parent
SPRITES_DIR = PROJECT_ROOT / "assets" / "sprites"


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
        # Off-hand (viewer-right)
        draw_front_offhand(c, offhand, dx=0, dy=bob, swing=r_swing)
        # Weapon hand (viewer-left = character's right hand)
        hx, hy = cp.draw_down_viewer_left_arm(c, dx=0, dy=bob, swing=l_swing)
        draw_weapon(c, hx, hy - 1, "down_left")
        cp.draw_head_down(c, dx=0, dy=bob, hair_bounce=hair_bounce)
        return c.img

    if col == 4:
        # Windup: coil slightly back-left, sword raised up-left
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
        # Active Smear: lunge forward-down, wide crescent arc terminating right at the blade
        dx, dy = 1, 2
        cp.draw_shadow(c, dx=dx, dy=0, wide=2)
        cp.draw_legs_down(c, "lunge", dx=dx, dy=0)
        cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=1)
        # Off-hand raised/pulled back so it stays completely clear of the sword crossguard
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
        # Arm swept across front to viewer-right; sword rides at leading edge of smear
        cp.draw_arm_to_hand(c, (dx + 9, 17 + dy), (dx + 20, 22), is_front=True, skin_tone="hi")
        draw_weapon(c, dx + 20, 22, "right")
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=1)
        return c.img

    if col == 6:
        # Extension / Follow-through: sword extended down-right, ghost trail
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
        # Settle: decompress slightly, bringing blade down to viewer-left side of front
        dx, dy = 0, 1
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_down(c, 0, dx=dx, dy=0)
        cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=0)
        draw_front_offhand(c, offhand, dx=dx, dy=dy, swing=0)
        cp.draw_arm_to_hand(c, (8, 17 + dy), (11, 23), is_front=True, skin_tone="hi")
        draw_weapon(c, 11, 23, "down")
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=0)
        return c.img

    # col == 8: Recovery back toward guard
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
    # The bare-sword windup shows the fingers wrapped over the raised hilt.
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
        # Windup: back-right coil, sword raised up-right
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
        # Active Smear: lunge upward; sword & arc behind head/shoulders, bursting above head!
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
        # Extension / Follow-through: sword extended up-left behind left shoulder + ghost trail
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
        # Settle: right arm swings back down cleanly on viewer-right side
        dx, dy = 0, -1
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_up(c, 0, dx=dx, dy=0)
        draw_back_torso(c, offhand, dx=dx, dy=dy, swing=0)
        hx, hy = 24, 19
        draw_weapon(c, hx, hy, "right")
        cp.draw_arm_to_hand(c, (21, 17 + dy), (hx, hy), is_front=False, skin_tone="mid")
        cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=0)
        return c.img

    # col == 8: Recovery back toward viewer-right guard
    cp.draw_shadow(c, dx=0, dy=0, wide=0)
    cp.draw_legs_up(c, 0, dx=0, dy=0)
    draw_back_torso(c, offhand, dx=0, dy=0, swing=0)
    hx, hy = 22, 20
    cp.draw_arm_to_hand(c, (21, 17), (hx, hy), is_front=False, skin_tone="mid")
    draw_weapon(c, hx, hy, "down_right")
    cp.draw_head_up(c, dx=0, dy=0, hair_bounce=0)
    return c.img


def draw_thrust_streaks(c, direction, hand, skin):
    # Two short streaks parallel to the blade mark the forward impulse.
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


def _save_diagnostic_previews(atlas: Image.Image, atlas_path: Path, preview_dir: Path, attack_columns):
    preview_dir = preview_dir / atlas_path.stem
    preview_dir.mkdir(parents=True, exist_ok=True)

    # 1. Full atlas grid scaled 3x with checkerboard & cell grid & foot-baseline guides
    scale = 3
    pw, ph = atlas.width * scale, atlas.height * scale
    full = Image.new("RGBA", (pw, ph), (34, 38, 50, 255))
    draw = ImageDraw.Draw(full)
    tile = 16 * scale // 2
    for gy in range(0, ph, tile):
        for gx in range(0, pw, tile):
            if ((gx // tile) + (gy // tile)) % 2 == 1:
                draw.rectangle([gx, gy, gx + tile - 1, gy + tile - 1], fill=(42, 47, 62, 255))

    full.alpha_composite(atlas.resize((pw, ph), Image.Resampling.NEAREST))
    for col in range(1, atlas.width // 64):
        x = col * 64 * scale
        draw.line([(x, 0), (x, ph)], fill=(255, 255, 255, 75), width=2)
    for row in range(4):
        y = row * 64 * scale
        if row > 0:
            draw.line([(0, y), (pw, y)], fill=(255, 255, 255, 75), width=2)
        # Foot baseline guide at local y=30 -> cell y=46
        by = (row * 64 + 46) * scale
        draw.line([(0, by), (pw, by)], fill=(255, 200, 80, 75), width=1)

    full.save(preview_dir / "preview_1h_full_3x.png")

    # 2. Attack frames for all directions scaled 5x
    atk_rows = range(4)
    z = 5
    aw, ah = 5 * 64 * z, len(atk_rows) * 64 * z
    atk = Image.new("RGBA", (aw, ah), (34, 38, 50, 255))
    adraw = ImageDraw.Draw(atk)
    ztile = 16 * z // 2
    for gy in range(0, ah, ztile):
        for gx in range(0, aw, ztile):
            if ((gx // ztile) + (gy // ztile)) % 2 == 1:
                adraw.rectangle([gx, gy, gx + ztile - 1, gy + ztile - 1], fill=(42, 47, 62, 255))

    for ri, src_row in enumerate(atk_rows):
        for ci, src_col in enumerate(attack_columns):
            cell = atlas.crop((src_col * 64, src_row * 64, (src_col + 1) * 64, (src_row + 1) * 64))
            atk.alpha_composite(cell.resize((64 * z, 64 * z), Image.Resampling.NEAREST), (ci * 64 * z, ri * 64 * z))

    for ci in range(1, 5):
        adraw.line([(ci * 64 * z, 0), (ci * 64 * z, ah)], fill=(255, 255, 255, 80), width=2)
    for ri in range(len(atk_rows)):
        if ri > 0:
            adraw.line([(0, ri * 64 * z), (aw, ri * 64 * z)], fill=(255, 255, 255, 80), width=2)
        by = (ri * 64 + 46) * z
        adraw.line([(0, by), (aw, by)], fill=(255, 200, 80, 90), width=1)

    atk.save(preview_dir / "preview_1h_attacks_5x.png")

    # 3. Base64 string for interactive HTML widget
    b64 = base64.b64encode(atlas_path.read_bytes()).decode("ascii")
    (preview_dir / "sword_1h_b64.txt").write_text(b64)


def make_pose(direction, col, skin, offhand, draw_weapon):
    if direction in ("left", "right"):
        return make_profile_frame(direction, col, skin, offhand, draw_weapon)
    if col >= 9:
        return make_thrust_frame(direction, col - 9, skin, offhand, draw_weapon)
    builder = make_down_frame if direction == "down" else make_up_frame
    return builder(col, skin, offhand, draw_weapon)


def build_atlas(out_dir=SPRITES_DIR, skin_name=None, shield=None, preview_dir=None, *,
                weapon=LONGSWORD, offhand_weapon=None, replace=False, paired_cut=False):
    out_dir.mkdir(parents=True, exist_ok=True)
    skin_name = skin_name or weapon.default_skin
    skin = WEAPON_SKINS[skin_name]
    draw_weapon = weapon.bind(skin)
    resting_item = shield
    if offhand_weapon is not None:
        if shield is not None:
            raise ValueError("The left hand can hold one item.")
        secondary_skin = WEAPON_SKINS[offhand_weapon.default_skin]
        draw_secondary = offhand_weapon.bind(secondary_skin)
        resting_item = GuardedBlade(draw_secondary, *offhand_weapon.guard_views)
        resting_primary = GuardedBlade(draw_weapon, *weapon.guard_views)
    if paired_cut and offhand_weapon is None:
        raise ValueError("A paired cut requires an off-hand weapon.")
    columns = 5 if paired_cut else 13
    atlas = Image.new("RGBA", (columns * 64, 4 * 64), T)

    for row, direction in enumerate(("down", "left", "right", "up")):
        for col in range(columns):
            if paired_cut:
                frame = make_paired_cut_frame(direction, col, draw_weapon, draw_secondary)
            elif offhand_weapon is not None and col >= 9:
                # Reflect the thrust rig to extend the left arm and keep the sword in the right.
                facing = {"left": "right", "right": "left"}.get(direction, direction)
                frame = make_pose(facing, col, secondary_skin, resting_primary, draw_secondary)
                frame = frame.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            else:
                frame = make_pose(direction, col, skin, resting_item, draw_weapon)
            bounds = frame.getbbox()
            if bounds is None or min(bounds[:2]) == 0 or max(bounds[2:]) == 64:
                raise ValueError(f"Empty or clipped {direction} pose in column {col}")
            atlas.paste(frame, (col * 64, row * 64))

    if resting_item is None:
        validate_mirrored_poses(atlas, 64, 64, allow_mirrored_du_x=True, du_cols=range(4))
    parts = ["character", "1h", weapon.name]
    if skin_name != weapon.default_skin:
        parts.append(skin_name)
    left_item = offhand_weapon or shield
    if left_item is not None:
        parts.append(left_item.name)
    if paired_cut:
        parts.append("paired_cut")
    atlas_path = out_dir / ("_".join(parts) + "_64x64.png")
    png = BytesIO()
    atlas.save(png, format="PNG")
    data = png.getvalue()
    if atlas_path.exists() and atlas_path.read_bytes() == data:
        print(f"Up to date: {atlas_path}")
    else:
        try:
            with atlas_path.open("wb" if replace else "xb") as output:
                output.write(data)
        except FileExistsError:
            raise FileExistsError(f"{atlas_path} already exists with different content. "
                                  "Use --out-dir for an experiment or --replace to update it.") from None
        print(f"Saved {atlas_path} ({atlas.size}, {atlas.mode})")
    if preview_dir is not None:
        _save_diagnostic_previews(atlas, atlas_path, preview_dir, range(5) if paired_cut else range(4, 9))
    return atlas_path


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--preview-dir", type=Path, help="Output directory for optional diagnostic previews")
    parser.add_argument("--weapon", choices=WEAPONS, default=LONGSWORD.name)
    offhand = parser.add_mutually_exclusive_group()
    offhand.add_argument("--shield", choices=["none", *SHIELDS], default="none")
    offhand.add_argument("--offhand-weapon", choices=WEAPONS, help="Left-hand weapon for a dual-wield set")
    parser.add_argument("--out-dir", type=Path, default=SPRITES_DIR)
    parser.add_argument("--replace", action="store_true", help="Update the selected PNG if its content differs")
    parser.add_argument("--paired-cut", action="store_true", help="Generate the simultaneous two-blade attack sheet")
    args = parser.parse_args()
    if args.paired_cut and not args.offhand_weapon:
        parser.error("--paired-cut requires --offhand-weapon")
    try:
        build_atlas(args.out_dir, shield=SHIELDS.get(args.shield), weapon=WEAPONS[args.weapon],
                    offhand_weapon=WEAPONS.get(args.offhand_weapon), preview_dir=args.preview_dir, replace=args.replace,
                    paired_cut=args.paired_cut)
    except FileExistsError as error:
        parser.exit(1, f"{error}\n")
