#!/usr/bin/env python3
"""
Generates the 13x4 (832x256 px) 64x64-cell RGBA spritesheet for the 1H Longsword moveset
plus diagnostic zoom previews in the artifact scratch directory.

Grid layout (64x64 cells, foot pivot at local y=30 -> canvas y=46):
  Row 0 (y=0):   down  (front view)
  Row 1 (y=64):  left  (profile left)
  Row 2 (y=128): right (profile right = horizontal mirror of left)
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

import base64
from pathlib import Path
from PIL import Image, ImageDraw

from palette import T, PAL, WEAPON_SKINS
from canvas import Canvas
import character_parts as cp
from symmetry import validate_mirrored_poses
from weapons import draw_1h_longsword, draw_slash_smear


DEFAULT_SKIN_NAME = "steel_longsword_1h"
PROJECT_ROOT = Path(__file__).resolve().parent.parent
SPRITES_DIR = PROJECT_ROOT / "assets" / "sprites"
ARTIFACT_SCRATCH = Path(
    "/home/malk/.gemini/antigravity/brain/acf49423-4b62-4063-b48c-2b58273de8be/scratch"
)


def _walk_params(frame_idx):
    bob = -1 if frame_idx in (1, 3) else 0
    hair_bounce = 1 if frame_idx == 2 else (-1 if frame_idx == 1 else (1 if frame_idx == 3 else 0))
    hip_shift = -1 if frame_idx == 1 else (1 if frame_idx == 3 else 0)
    return bob, hair_bounce, hip_shift


def make_down_frame(col, skin):
    c = Canvas(64, 64, ox=16, oy=16)

    if col < 4:
        bob, hair_bounce, hip_shift = _walk_params(col)
        l_swing = -1 if col == 1 else (1 if col == 3 else 0)
        r_swing = 1 if col == 1 else (-1 if col == 3 else 0)

        cp.draw_shadow(c, dx=0, dy=0, wide=1 if col in (1, 3) else 0)
        cp.draw_legs_down(c, col, dx=0, dy=0)
        cp.draw_torso_down(c, dx=0, dy=bob, hip_shift=hip_shift)
        # Off-hand (viewer-right)
        cp.draw_down_viewer_right_arm(c, dx=0, dy=bob, swing=r_swing)
        # Weapon hand (viewer-left = character's right hand)
        hx, hy = cp.draw_down_viewer_left_arm(c, dx=0, dy=bob, swing=l_swing)
        draw_1h_longsword(c, hx, hy - 1, "down_left", skin, draw_grip_over_hand=True)
        cp.draw_head_down(c, dx=0, dy=bob, hair_bounce=hair_bounce)
        return c.img

    if col == 4:
        # Windup: coil slightly back-left, sword raised up-left
        dx, dy = -1, -1
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_down(c, "windup", dx=dx, dy=0)
        cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=-1)
        cp.draw_down_viewer_right_arm(c, dx=dx, dy=dy, swing=1)
        cp.draw_arm_to_hand(c, (dx + 8, 17 + dy), (dx + 6, 13), is_front=True, skin_tone="hi")
        draw_1h_longsword(c, dx + 6, 13, "up_left", skin, draw_grip_over_hand=True)
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=-1)
        return c.img

    if col == 5:
        # Active Smear: lunge forward-down, wide crescent arc terminating right at the blade
        dx, dy = 1, 2
        cp.draw_shadow(c, dx=dx, dy=0, wide=2)
        cp.draw_legs_down(c, "lunge", dx=dx, dy=0)
        cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=1)
        # Off-hand raised/pulled back so it stays completely clear of the sword crossguard
        cp.draw_down_viewer_right_arm(c, dx=dx, dy=dy, swing=-4)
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
        draw_1h_longsword(c, dx + 20, 22, "right", skin, draw_grip_over_hand=True)
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=1)
        return c.img

    if col == 6:
        # Extension / Follow-through: sword extended down-right, ghost trail
        dx, dy = 1, 2
        cp.draw_shadow(c, dx=dx, dy=0, wide=2)
        cp.draw_legs_down(c, "follow", dx=dx, dy=0)
        cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=1)
        cp.draw_down_viewer_right_arm(c, dx=dx, dy=dy, swing=-4)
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
        draw_1h_longsword(c, dx + 20, 23, "down_right", skin, draw_grip_over_hand=True)
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=1)
        return c.img

    if col == 7:
        # Settle: decompress slightly, bringing blade down to viewer-left side of front
        dx, dy = 0, 1
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_down(c, 0, dx=dx, dy=0)
        cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=0)
        cp.draw_down_viewer_right_arm(c, dx=dx, dy=dy, swing=0)
        cp.draw_arm_to_hand(c, (8, 17 + dy), (11, 23), is_front=True, skin_tone="hi")
        draw_1h_longsword(c, 11, 23, "down", skin, draw_grip_over_hand=True)
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=0)
        return c.img

    # col == 8: Recovery back toward guard
    cp.draw_shadow(c, dx=0, dy=0, wide=0)
    cp.draw_legs_down(c, 0, dx=0, dy=0)
    cp.draw_torso_down(c, dx=0, dy=0, hip_shift=0)
    cp.draw_down_viewer_right_arm(c, dx=0, dy=0, swing=0)
    cp.draw_arm_to_hand(c, (8, 17), (10, 22), is_front=True, skin_tone="hi")
    draw_1h_longsword(c, 10, 22, "down_left", skin, draw_grip_over_hand=True)
    cp.draw_head_down(c, dx=0, dy=0, hair_bounce=0)
    return c.img


def make_left_frame(col, skin):
    c = Canvas(64, 64, ox=16, oy=16)

    if col < 4:
        bob = -1 if col in (1, 3) else 0
        hair_bounce = 1 if col == 2 else (-1 if col in (1, 3) else 0)
        hand_dx = 1 if col == 1 else (-1 if col == 3 else 0)

        cp.draw_shadow(c, dx=0, dy=0, wide=1 if col in (1, 3) else 0)
        cp.draw_left_far_arm(c, col, dx=0, dy=0)
        cp.draw_legs_left(c, col, dx=0, dy=0)
        cp.draw_torso_left(c, dx=0, dy=bob)
        hx, hy = 12 + hand_dx, 20 + bob
        cp.draw_arm_to_hand(c, (15, 17 + bob), (hx, hy), is_front=True, skin_tone="hi", outline_sleeve=False)
        draw_1h_longsword(c, hx, hy, "shallow_down_left", skin, draw_grip_over_hand=True)
        cp.draw_head_left(c, dx=0, dy=bob, hair_bounce=hair_bounce)
        return c.img

    if col == 4:
        # Windup: coil back-right, arm pulled up-right behind shoulder
        dx, dy = 1, 0
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_left_far_arm(c, "windup", dx=dx, dy=dy)
        cp.draw_legs_left(c, "windup", dx=dx, dy=0)
        cp.draw_torso_left(c, dx=dx, dy=dy)
        hx, hy = dx + 20, 14
        cp.draw_head_left(c, dx=dx, dy=dy, hair_bounce=1)
        draw_1h_longsword(c, hx, hy, "up_right", skin, draw_grip_over_hand=True)
        cp.draw_arm_to_hand(c, (dx + 15, 17 + dy), (hx, hy), is_front=True, skin_tone="hi")
        return c.img

    if col == 5:
        # Active Smear: strong forward-left lunge + overhead-to-front-low crescent ending on down_left blade
        dx, dy = -3, 1
        cp.draw_shadow(c, dx=dx, dy=0, wide=2)
        cp.draw_left_far_arm(c, "lunge", dx=dx, dy=dy)
        cp.draw_legs_left(c, "lunge", dx=dx, dy=0)
        cp.draw_torso_left(c, dx=dx, dy=dy)
        draw_slash_smear(
            c,
            center_xy=(11, 20),
            rx=21,
            ry=19,
            start_deg=252,
            sweep_deg=-118,
            max_thickness=6.5,
            skin=skin,
            mode="active",
        )
        hx, hy = dx + 9, 21
        cp.draw_arm_to_hand(c, (dx + 14, 17 + dy), (hx, hy), is_front=True, skin_tone="hi")
        draw_1h_longsword(c, hx, hy, "down_left", skin, draw_grip_over_hand=True)
        cp.draw_head_left(c, dx=dx, dy=dy, hair_bounce=-1)
        return c.img

    if col == 6:
        # Extension / Follow-through: low forward-left slash finish + ghost trail
        dx, dy = -2, 1
        cp.draw_shadow(c, dx=dx, dy=0, wide=2)
        cp.draw_left_far_arm(c, "follow", dx=dx, dy=dy)
        cp.draw_legs_left(c, "follow", dx=dx, dy=0)
        cp.draw_torso_left(c, dx=dx, dy=dy)
        draw_slash_smear(
            c,
            center_xy=(11, 20),
            rx=20,
            ry=18,
            start_deg=248,
            sweep_deg=-96,
            max_thickness=4.0,
            skin=skin,
            mode="trail",
        )
        hx, hy = dx + 10, 22
        cp.draw_arm_to_hand(c, (dx + 14, 17 + dy), (hx, hy), is_front=True, skin_tone="hi")
        draw_1h_longsword(c, hx, hy, "down_left", skin, draw_grip_over_hand=True)
        cp.draw_head_left(c, dx=dx, dy=dy, hair_bounce=-1)
        return c.img

    if col == 7:
        # Settle
        dx, dy = -1, 0
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_left(c, 0, dx=dx, dy=0)
        cp.draw_torso_left(c, dx=dx, dy=dy)
        hx, hy = dx + 11, 21
        cp.draw_arm_to_hand(c, (dx + 15, 17 + dy), (hx, hy), is_front=True, skin_tone="hi", outline_sleeve=False)
        draw_1h_longsword(c, hx, hy, "down_left", skin, draw_grip_over_hand=True)
        cp.draw_head_left(c, dx=dx, dy=dy, hair_bounce=0)
        return c.img

    # col == 8: Recovery
    cp.draw_shadow(c, dx=0, dy=0, wide=0)
    cp.draw_legs_left(c, 0, dx=0, dy=0)
    cp.draw_torso_left(c, dx=0, dy=0)
    hx, hy = 12, 20
    cp.draw_arm_to_hand(c, (15, 17), (hx, hy), is_front=True, skin_tone="hi", outline_sleeve=False)
    draw_1h_longsword(c, hx, hy, "shallow_down_left", skin, draw_grip_over_hand=True)
    cp.draw_head_left(c, dx=0, dy=0, hair_bounce=0)
    return c.img


def make_right_frame(col, skin):
    return make_left_frame(col, skin).transpose(Image.Transpose.FLIP_LEFT_RIGHT)


def make_up_frame(col, skin):
    c = Canvas(64, 64, ox=16, oy=16)

    if col < 4:
        bob, hair_bounce, _ = _walk_params(col)
        l_swing = 1 if col == 1 else (-1 if col == 3 else 0)
        r_swing = -1 if col == 1 else (1 if col == 3 else 0)

        cp.draw_shadow(c, dx=0, dy=0, wide=1 if col in (1, 3) else 0)
        cp.draw_legs_up(c, col, dx=0, dy=0)
        cp.draw_torso_up(c, dx=0, dy=bob)
        cp.draw_up_viewer_left_arm(c, dx=0, dy=bob, swing=l_swing)
        hx, hy = cp.draw_up_viewer_right_arm(c, dx=0, dy=bob, swing=r_swing)
        draw_1h_longsword(c, hx, hy - 1, "down_right", skin, draw_grip_over_hand=True)
        cp.draw_head_up(c, dx=0, dy=bob, hair_bounce=hair_bounce)
        return c.img

    if col == 4:
        # Windup: back-right coil, sword raised up-right
        dx, dy = 1, 1
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_up(c, "windup", dx=dx, dy=0)
        cp.draw_torso_up(c, dx=dx, dy=dy)
        cp.draw_up_viewer_left_arm(c, dx=dx, dy=dy, swing=1)
        hx, hy = dx + 25, 16
        draw_1h_longsword(c, hx, hy, "up_right", skin, draw_grip_over_hand=True)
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
        draw_1h_longsword(c, hx, hy, "left", skin, draw_grip_over_hand=True)
        cp.draw_arm_to_hand(c, (dx + 20, 17 + dy), (hx, hy), is_front=False, skin_tone="mid")
        cp.draw_legs_up(c, "lunge", dx=dx, dy=0)
        cp.draw_torso_up(c, dx=dx, dy=dy)
        cp.draw_up_right_shoulder_raised(c, dx=dx, dy=dy)
        cp.draw_up_viewer_left_arm(c, dx=dx, dy=dy, swing=0)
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
        draw_1h_longsword(c, hx, hy, "up_left", skin, draw_grip_over_hand=True)
        cp.draw_arm_to_hand(c, (dx + 20, 17 + dy), (hx, hy), is_front=False, skin_tone="mid")
        cp.draw_legs_up(c, "follow", dx=dx, dy=0)
        cp.draw_torso_up(c, dx=dx, dy=dy)
        cp.draw_up_right_shoulder_raised(c, dx=dx, dy=dy)
        cp.draw_up_viewer_left_arm(c, dx=dx, dy=dy, swing=0)
        cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=-1)
        return c.img

    if col == 7:
        # Settle: right arm swings back down cleanly on viewer-right side
        dx, dy = 0, -1
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_up(c, 0, dx=dx, dy=0)
        cp.draw_torso_up(c, dx=dx, dy=dy)
        cp.draw_up_viewer_left_arm(c, dx=dx, dy=dy, swing=0)
        hx, hy = 24, 19
        draw_1h_longsword(c, hx, hy, "right", skin, draw_grip_over_hand=True)
        cp.draw_arm_to_hand(c, (21, 17 + dy), (hx, hy), is_front=False, skin_tone="mid")
        cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=0)
        return c.img

    # col == 8: Recovery back toward viewer-right guard
    cp.draw_shadow(c, dx=0, dy=0, wide=0)
    cp.draw_legs_up(c, 0, dx=0, dy=0)
    cp.draw_torso_up(c, dx=0, dy=0)
    cp.draw_up_viewer_left_arm(c, dx=0, dy=0, swing=0)
    hx, hy = 22, 20
    cp.draw_arm_to_hand(c, (21, 17), (hx, hy), is_front=False, skin_tone="mid")
    draw_1h_longsword(c, hx, hy, "down_right", skin, draw_grip_over_hand=True)
    cp.draw_head_up(c, dx=0, dy=0, hair_bounce=0)
    return c.img


def make_thrust_frame(direction, pose, skin):
    if direction == "right":
        return make_thrust_frame("left", pose, skin).transpose(Image.Transpose.FLIP_LEFT_RIGHT)

    c = Canvas()
    stance = ("windup", "lunge", "lunge", "follow")[pose]
    cp.draw_shadow(c, wide=1)
    if direction == "left":
        dx = (1, -1, -3, -1)[pose]
        hand = ((16, 21), (9, 20), (4, 19), (10, 20))[pose]
        cp.draw_left_far_arm(c, stance, dx=dx)
        cp.draw_legs_left(c, stance)
        cp.draw_torso_left(c, dx=dx)
        cp.draw_arm_to_hand(c, (15 + dx, 17), hand, is_front=True)
        cp.draw_head_left(c, dx=dx)
    elif direction == "down":
        dy = (-1, 1, 2, 1)[pose]
        hand = ((9, 18), (9, 22), (9, 27), (10, 22))[pose]
        cp.draw_legs_down(c, stance)
        cp.draw_torso_down(c, dy=dy)
        cp.draw_down_viewer_right_arm(c, dy=dy, swing=-2)
        cp.draw_arm_to_hand(c, (8, 17 + dy), hand, is_front=True)
        cp.draw_head_down(c, dy=dy)
    else:
        dy = (1, -1, -2, 0)[pose]
        hand = ((23, 21), (24, 15), (25, 9), (24, 15))[pose]
        cp.draw_legs_up(c, stance)
        cp.draw_torso_up(c, dy=dy)
        cp.draw_up_viewer_left_arm(c, dy=dy, swing=1)
        cp.draw_arm_to_hand(c, (21, 17 + dy), hand, is_front=False)
        cp.draw_head_up(c, dy=dy)

    if pose in (1, 2):
        # Two short streaks parallel to the blade mark the forward impulse.
        ux, uy = {"left": (-1, 0), "up": (0, -1), "down": (0, 1)}[direction]
        for offset, length in ((3, 7), (-3, 4)):
            for i in range(length):
                x = hand[0] + ux * (4 + i) - uy * offset
                y = hand[1] + uy * (4 + i) + ux * offset
                c.blend_p(x, y, skin["slash_tail"] if i < 2 else skin["slash_mid"])
    draw_1h_longsword(c, *hand, direction, skin, draw_grip_over_hand=True)
    return c.img


def _save_diagnostic_previews(atlas: Image.Image, atlas_path: Path):
    ARTIFACT_SCRATCH.mkdir(parents=True, exist_ok=True)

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

    full.save(ARTIFACT_SCRATCH / "preview_1h_full_3x.png")

    # 2. Attack frames (Cols 4..8) for Down, Left, Up scaled 5x
    atk_rows = [0, 1, 3]  # down, left, up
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
        for ci, src_col in enumerate(range(4, 9)):
            cell = atlas.crop((src_col * 64, src_row * 64, (src_col + 1) * 64, (src_row + 1) * 64))
            atk.alpha_composite(cell.resize((64 * z, 64 * z), Image.Resampling.NEAREST), (ci * 64 * z, ri * 64 * z))

    for ci in range(1, 5):
        adraw.line([(ci * 64 * z, 0), (ci * 64 * z, ah)], fill=(255, 255, 255, 80), width=2)
    for ri in range(len(atk_rows)):
        if ri > 0:
            adraw.line([(0, ri * 64 * z), (aw, ri * 64 * z)], fill=(255, 255, 255, 80), width=2)
        by = (ri * 64 + 46) * z
        adraw.line([(0, by), (aw, by)], fill=(255, 200, 80, 90), width=1)

    atk.save(ARTIFACT_SCRATCH / "preview_1h_attacks_5x.png")

    # 3. Base64 string for interactive HTML widget
    b64 = base64.b64encode(atlas_path.read_bytes()).decode("ascii")
    (ARTIFACT_SCRATCH / "sword_1h_b64.txt").write_text(b64)


def build_atlas(out_dir=SPRITES_DIR, skin_name=DEFAULT_SKIN_NAME):
    out_dir.mkdir(parents=True, exist_ok=True)
    skin = WEAPON_SKINS[skin_name]
    atlas = Image.new("RGBA", (13 * 64, 4 * 64), T)

    builders = [
        make_down_frame,   # Row 0: Down
        make_left_frame,   # Row 1: Left
        make_right_frame,  # Row 2: Right
        make_up_frame,     # Row 3: Up
    ]

    for row, fn in enumerate(builders):
        for col in range(9):
            atlas.paste(fn(col, skin), (col * 64, row * 64))

        direction = ("down", "left", "right", "up")[row]
        for pose in range(4):
            atlas.paste(make_thrust_frame(direction, pose, skin), ((9 + pose) * 64, row * 64))

    validate_mirrored_poses(atlas, 64, 64, allow_mirrored_du_x=True, du_cols=range(4))
    atlas_path = out_dir / "character_1h_longsword_64x64.png"
    atlas.save(atlas_path)
    if ARTIFACT_SCRATCH.exists():
        _save_diagnostic_previews(atlas, atlas_path)
    print(f"Saved {atlas_path} ({atlas.size}, {atlas.mode})")


if __name__ == "__main__":
    build_atlas()
