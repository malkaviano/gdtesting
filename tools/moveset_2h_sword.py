#!/usr/bin/env python3
"""
Generates the 19x4 (1216x256 px) 64x64-cell RGBA spritesheet and SpriteFrames (.tres)
for the 2H Greatsword moveset, plus diagnostic zoom previews in the artifact scratch dir.

Layout (64x64 cells, foot pivot at local y=30 -> canvas y=46):
  Row 0 (y=0):   down  (front view)
  Row 1 (y=64):  left  (profile left)
  Row 2 (y=128): right (profile right = horizontal mirror of left)
  Row 3 (y=192): up    (back view)

Columns:
  0: Idle / Walk frame 0 (two-handed combat guard)
  1: Walk step A
  2: Walk pass
  3: Walk step B
  4: Attack Windup Start
  5: Attack Windup Peak
  6: Attack Active Heavy Smear (~28-35% wider reach than 1H)
  7: Attack Heavy Extension / Follow-through
  8: Attack Heavy Settle
  9: Attack Recovery
  10..18: Whirlwind brace and eight 45-degree steps
"""

import base64
from pathlib import Path
from PIL import Image, ImageDraw

from palette import T, PAL, WEAPON_SKINS
from canvas import Canvas
import character_parts as cp
from symmetry import validate_mirrored_poses
from weapons import draw_2h_greatsword, greatsword_rear_hand, draw_slash_smear


DEFAULT_SKIN_NAME = "steel_greatsword_2h"
WHIRLWIND_COL = 10
SHEET_COLS = WHIRLWIND_COL + 9
ATTACK_SPEED = 12.0
ATTACK_DURATIONS = (1.1, 1.4, 0.7, 1.1, 1.0, 1.1)

PROJECT_ROOT = Path(__file__).resolve().parent.parent
SPRITES_DIR = PROJECT_ROOT / "assets" / "sprites"
ARTIFACT_SCRATCH = Path(
    "/home/malk/.gemini/antigravity/brain/acf49423-4b62-4063-b48c-2b58273de8be/scratch"
)


def _walk_params(frame_idx):
    bob = -1 if frame_idx in (1, 3) else 0
    hair_bounce = 1 if frame_idx == 2 else (-1 if frame_idx == 1 else (1 if frame_idx == 3 else 0))
    hip_shift = -1 if frame_idx == 1 else (1 if frame_idx == 3 else 0)
    sway = 1 if frame_idx == 1 else (0 if frame_idx in (0, 2) else 0)
    return bob, hair_bounce, hip_shift, sway


def _stamp_hand(c, hx, hy, tone="hi"):
    """Stamp a crisp 2x2 outlined hand over the 2H hilt so both hands read clearly."""
    hx, hy = int(hx), int(hy)
    h_hi = PAL["skin_hi"] if tone == "hi" else PAL["skin_mid"]
    h_shd = PAL["skin_mid"] if tone == "hi" else PAL["skin_shd"]
    c.hline(hx, hx + 1, hy - 1, PAL["out_skin"])
    c.hline(hx, hx + 1, hy + 2, PAL["out_skin"])
    c.vline(hx - 1, hy, hy + 1, PAL["out_skin"])
    c.vline(hx + 2, hy, hy + 1, PAL["out_skin"])
    c.p(hx, hy, h_hi)
    c.p(hx + 1, hy, h_hi)
    c.p(hx, hy + 1, h_shd)
    c.p(hx + 1, hy + 1, h_shd)


def _draw_2h_sword_and_hands(c, lead_xy, orientation, skin, lead_tone="hi", rear_tone="hi", draw_hands=True):
    lx, ly = lead_xy
    rx, ry = greatsword_rear_hand(lx, ly, orientation)
    draw_2h_greatsword(c, lx, ly, orientation, skin, draw_grip=True)
    if draw_hands:
        _stamp_hand(c, rx, ry, tone=rear_tone)
        _stamp_hand(c, lx, ly, tone=lead_tone)
    return (lx, ly), (rx, ry)


def _draw_up_left_shoulder_tucked(c, dx=0, dy=0, raised=False):
    """In back view, left arm reaches forward across waist (or up) to grip the 2H hilt."""
    x0 = dx
    yt = 15 + dy
    if raised:
        c.p(x0 + 8, yt + 1, PAL["out_cloth"])
        c.p(x0 + 9, yt + 1, PAL["out_cloth"])
        c.p(x0 + 9, yt + 2, PAL["tunic_mid"])
        c.p(x0 + 8, yt + 2, PAL["tunic_shd"])
        c.p(x0 + 7, yt + 2, PAL["out_cloth"])
        c.p(x0 + 9, yt + 3, PAL["tunic_shd"])
        c.p(x0 + 8, yt + 3, PAL["out_cloth"])
    else:
        # Left shoulder cap curving forward-inward without hanging loosely
        c.vline(x0 + 8, yt + 2, yt + 4, PAL["out_cloth"])
        c.rect(x0 + 9, yt + 2, x0 + 10, yt + 4, PAL["tunic_mid"])
        c.p(x0 + 10, yt + 3, PAL["tunic_shd"])
        c.p(x0 + 9, yt + 5, PAL["out_cloth"])


def make_down_frame(col, skin):
    c = Canvas(64, 64, ox=16, oy=16)

    if col < 4:
        bob, hair_bounce, hip_shift, sway = _walk_params(col)
        lead = (10, 21 + bob + sway)
        rear = greatsword_rear_hand(lead[0], lead[1], "down_left")

        cp.draw_shadow(c, dx=0, dy=0, wide=1 if col in (1, 3) else 0)
        cp.draw_legs_down(c, col, dx=0, dy=0)
        cp.draw_torso_down(c, dx=0, dy=bob, hip_shift=hip_shift)
        # Both arms reach across torso onto the 2H hilt
        cp.draw_arm_to_hand(c, (8, 17 + bob), lead, is_front=True, draw_hand=False)
        cp.draw_arm_to_hand(c, (21, 17 + bob), rear, is_front=True, draw_hand=False)
        _draw_2h_sword_and_hands(c, lead, "down_left", skin, lead_tone="hi", rear_tone="mid")
        cp.draw_head_down(c, dx=0, dy=bob, hair_bounce=hair_bounce)
        return c.img

    if col == 4:
        # Windup Start: hoisting heavy blade up-left with both hands
        dx, dy = -1, 0
        lead = (dx + 8, 17)
        rear = greatsword_rear_hand(lead[0], lead[1], "up_left")
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_down(c, "windup", dx=dx, dy=0)
        cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=-1)
        cp.draw_arm_to_hand(c, (dx + 8, 17 + dy), lead, is_front=True, draw_hand=False)
        cp.draw_arm_to_hand(c, (dx + 20, 17 + dy), rear, is_front=True, draw_hand=False)
        _draw_2h_sword_and_hands(c, lead, "up_left", skin, lead_tone="hi", rear_tone="mid")
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=-1)
        return c.img

    if col == 5:
        # Windup Peak: coiled back-left, heavy greatsword poised high behind shoulder
        dx, dy = -2, -1
        lead = (dx + 6, 13)
        rear = greatsword_rear_hand(lead[0], lead[1], "up_left")
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_down(c, "windup", dx=dx, dy=0)
        cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=-1)
        cp.draw_arm_to_hand(c, (dx + 8, 17 + dy), lead, is_front=True, draw_hand=False)
        cp.draw_arm_to_hand(c, (dx + 19, 17 + dy), rear, is_front=True, draw_hand=False)
        _draw_2h_sword_and_hands(c, lead, "up_left", skin, lead_tone="hi", rear_tone="mid")
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=-1)
        return c.img

    if col == 6:
        # Active Heavy Smear: wide lunge + deep ~33% wider crescent arc across front
        dx, dy = 2, 2
        lead = (dx + 18, 22)
        rear = greatsword_rear_hand(lead[0], lead[1], "right")
        cp.draw_shadow(c, dx=dx, dy=0, wide=2)
        cp.draw_legs_down(c, "lunge", dx=dx, dy=0)
        cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=1)
        draw_slash_smear(
            c,
            center_xy=(16, 20),
            rx=28,
            ry=23,
            start_deg=178,
            sweep_deg=-175,
            max_thickness=8.0,
            skin=skin,
            mode="active",
        )
        cp.draw_arm_to_hand(c, (dx + 9, 17 + dy), rear, is_front=True, draw_hand=False)
        cp.draw_arm_to_hand(c, (dx + 20, 17 + dy), lead, is_front=True, draw_hand=False)
        _draw_2h_sword_and_hands(c, lead, "right", skin, lead_tone="hi", rear_tone="mid")
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=1)
        return c.img

    if col == 7:
        # Heavy Extension: extended down-right with both hands + lingering trail
        dx, dy = 2, 2
        lead = (dx + 19, 22)
        rear = greatsword_rear_hand(lead[0], lead[1], "down_right")
        cp.draw_shadow(c, dx=dx, dy=0, wide=2)
        cp.draw_legs_down(c, "follow", dx=dx, dy=0)
        cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=1)
        draw_slash_smear(
            c,
            center_xy=(16, 20),
            rx=27,
            ry=22,
            start_deg=172,
            sweep_deg=-128,
            max_thickness=4.5,
            skin=skin,
            mode="trail",
        )
        cp.draw_arm_to_hand(c, (dx + 9, 17 + dy), rear, is_front=True, draw_hand=False)
        cp.draw_arm_to_hand(c, (dx + 20, 17 + dy), lead, is_front=True, draw_hand=False)
        _draw_2h_sword_and_hands(c, lead, "down_right", skin, lead_tone="hi", rear_tone="mid")
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=1)
        return c.img

    if col == 8:
        # Heavy Settle: blade lowered vertically in front, weight decompressing
        dx, dy = 1, 1
        lead = (14, 23)
        rear = greatsword_rear_hand(lead[0], lead[1], "down")
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_down(c, 0, dx=dx, dy=0)
        cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=0)
        cp.draw_arm_to_hand(c, (dx + 8, 17 + dy), lead, is_front=True, draw_hand=False)
        cp.draw_arm_to_hand(c, (dx + 20, 17 + dy), rear, is_front=True, draw_hand=False)
        _draw_2h_sword_and_hands(c, lead, "down", skin, lead_tone="hi", rear_tone="mid")
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=0)
        return c.img

    # col == 9: Recovery back into Col 0 two-handed guard
    lead = (11, 22)
    rear = greatsword_rear_hand(lead[0], lead[1], "down_left")
    cp.draw_shadow(c, dx=0, dy=0, wide=0)
    cp.draw_legs_down(c, 0, dx=0, dy=0)
    cp.draw_torso_down(c, dx=0, dy=0, hip_shift=0)
    cp.draw_arm_to_hand(c, (8, 17), lead, is_front=True, draw_hand=False)
    cp.draw_arm_to_hand(c, (21, 17), rear, is_front=True, draw_hand=False)
    _draw_2h_sword_and_hands(c, lead, "down_left", skin, lead_tone="hi", rear_tone="mid")
    cp.draw_head_down(c, dx=0, dy=0, hair_bounce=0)
    return c.img


def make_left_frame(col, skin):
    c = Canvas(64, 64, ox=16, oy=16)

    if col < 4:
        bob = -1 if col in (1, 3) else 0
        hair_bounce = 1 if col == 2 else (-1 if col in (1, 3) else 0)
        hand_dx = 1 if col == 1 else (-1 if col == 3 else 0)

        lead = (9 + hand_dx, 21 + bob)
        rear = greatsword_rear_hand(lead[0], lead[1], "shallow_down_left")

        cp.draw_shadow(c, dx=0, dy=0, wide=1 if col in (1, 3) else 0)
        # Far arm reaches forward to clasp lead grip (behind torso/weapon)
        cp.draw_arm_to_hand(c, (12, 18 + bob), lead, is_front=False, draw_hand=False)
        cp.draw_legs_left(c, col, dx=0, dy=0)
        cp.draw_torso_left(c, dx=0, dy=bob)
        # Near arm connects to rear grip
        cp.draw_arm_to_hand(c, (16, 17 + bob), rear, is_front=True, outline_sleeve=False, draw_hand=False)
        _draw_2h_sword_and_hands(c, lead, "shallow_down_left", skin, lead_tone="mid", rear_tone="hi")
        cp.draw_head_left(c, dx=0, dy=bob, hair_bounce=hair_bounce)
        return c.img

    if col == 4:
        # Windup Start: both hands lifting greatsword back-right
        dx, dy = 1, 0
        lead = (dx + 18, 16)
        rear = greatsword_rear_hand(lead[0], lead[1], "up_right")
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_left(c, "windup", dx=dx, dy=0)
        cp.draw_torso_left(c, dx=dx, dy=dy)
        cp.draw_head_left(c, dx=dx, dy=dy, hair_bounce=1)
        cp.draw_arm_to_hand(c, (dx + 14, 17 + dy), lead, is_front=False, draw_hand=False)
        draw_2h_greatsword(c, lead[0], lead[1], "up_right", skin, draw_grip=True)
        cp.draw_arm_to_hand(c, (dx + 16, 17 + dy), rear, is_front=True, draw_hand=False)
        _stamp_hand(c, lead[0], lead[1], tone="mid")
        _stamp_hand(c, rear[0], rear[1], tone="hi")
        return c.img

    if col == 5:
        # Windup Peak: heavy coil back-right, blade poised high behind shoulder
        dx, dy = 2, -1
        lead = (dx + 19, 13)
        rear = greatsword_rear_hand(lead[0], lead[1], "up_right")
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_left(c, "windup", dx=dx, dy=0)
        cp.draw_torso_left(c, dx=dx, dy=dy)
        cp.draw_head_left(c, dx=dx, dy=dy, hair_bounce=1)
        cp.draw_arm_to_hand(c, (dx + 14, 17 + dy), lead, is_front=False, draw_hand=False)
        draw_2h_greatsword(c, lead[0], lead[1], "up_right", skin, draw_grip=True)
        cp.draw_arm_to_hand(c, (dx + 16, 17 + dy), rear, is_front=True, draw_hand=False)
        _stamp_hand(c, lead[0], lead[1], tone="mid")
        _stamp_hand(c, rear[0], rear[1], tone="hi")
        return c.img

    if col == 6:
        # Active Heavy Smear: wide forward-left lunge + ~30% larger frontal crescent arc
        dx, dy = -3, 1
        lead = (dx + 9, 20)
        rear = greatsword_rear_hand(lead[0], lead[1], "down_left")
        cp.draw_shadow(c, dx=dx, dy=0, wide=2)
        cp.draw_arm_to_hand(c, (dx + 12, 18 + dy), lead, is_front=False, draw_hand=False)
        cp.draw_legs_left(c, "lunge", dx=dx, dy=0)
        cp.draw_torso_left(c, dx=dx, dy=dy)
        draw_slash_smear(
            c,
            center_xy=(14, 20),
            rx=27,
            ry=23,
            start_deg=252,
            sweep_deg=-120,
            max_thickness=8.0,
            skin=skin,
            mode="active",
        )
        cp.draw_arm_to_hand(c, (dx + 15, 17 + dy), rear, is_front=True, draw_hand=False)
        _draw_2h_sword_and_hands(c, lead, "down_left", skin, lead_tone="mid", rear_tone="hi")
        cp.draw_head_left(c, dx=dx, dy=dy, hair_bounce=-1)
        return c.img

    if col == 7:
        # Heavy Extension: follow-through low forward-left + ghost trail
        dx, dy = -2, 1
        lead = (dx + 10, 21)
        rear = greatsword_rear_hand(lead[0], lead[1], "down_left")
        cp.draw_shadow(c, dx=dx, dy=0, wide=2)
        cp.draw_arm_to_hand(c, (dx + 12, 18 + dy), lead, is_front=False, draw_hand=False)
        cp.draw_legs_left(c, "follow", dx=dx, dy=0)
        cp.draw_torso_left(c, dx=dx, dy=dy)
        draw_slash_smear(
            c,
            center_xy=(14, 20),
            rx=26,
            ry=22,
            start_deg=248,
            sweep_deg=-98,
            max_thickness=4.5,
            skin=skin,
            mode="trail",
        )
        cp.draw_arm_to_hand(c, (dx + 15, 17 + dy), rear, is_front=True, draw_hand=False)
        _draw_2h_sword_and_hands(c, lead, "down_left", skin, lead_tone="mid", rear_tone="hi")
        cp.draw_head_left(c, dx=dx, dy=dy, hair_bounce=-1)
        return c.img

    if col == 8:
        # Heavy Settle
        dx, dy = -1, 0
        lead = (dx + 10, 21)
        rear = greatsword_rear_hand(lead[0], lead[1], "down_left")
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_arm_to_hand(c, (dx + 12, 18 + dy), lead, is_front=False, draw_hand=False)
        cp.draw_legs_left(c, 0, dx=dx, dy=0)
        cp.draw_torso_left(c, dx=dx, dy=dy)
        cp.draw_arm_to_hand(c, (dx + 16, 17 + dy), rear, is_front=True, outline_sleeve=False, draw_hand=False)
        _draw_2h_sword_and_hands(c, lead, "down_left", skin, lead_tone="mid", rear_tone="hi")
        cp.draw_head_left(c, dx=dx, dy=dy, hair_bounce=0)
        return c.img

    # col == 9: Recovery
    lead = (9, 21)
    rear = greatsword_rear_hand(lead[0], lead[1], "shallow_down_left")
    cp.draw_shadow(c, dx=0, dy=0, wide=0)
    cp.draw_arm_to_hand(c, (12, 18), lead, is_front=False, draw_hand=False)
    cp.draw_legs_left(c, 0, dx=0, dy=0)
    cp.draw_torso_left(c, dx=0, dy=0)
    cp.draw_arm_to_hand(c, (16, 17), rear, is_front=True, outline_sleeve=False, draw_hand=False)
    _draw_2h_sword_and_hands(c, lead, "shallow_down_left", skin, lead_tone="mid", rear_tone="hi")
    cp.draw_head_left(c, dx=0, dy=0, hair_bounce=0)
    return c.img


def make_right_frame(col, skin):
    return make_left_frame(col, skin).transpose(Image.Transpose.FLIP_LEFT_RIGHT)


def make_up_frame(col, skin):
    c = Canvas(64, 64, ox=16, oy=16)

    if col < 4:
        bob, hair_bounce, _, sway = _walk_params(col)
        lead = (20, 21 + bob + sway)
        rear = greatsword_rear_hand(lead[0], lead[1], "down_right")

        cp.draw_shadow(c, dx=0, dy=0, wide=1 if col in (1, 3) else 0)
        # Left arm reaches forward across waist behind torso to grip rear hilt
        cp.draw_arm_to_hand(c, (9, 17 + bob), rear, is_front=False, draw_hand=False)
        cp.draw_legs_up(c, col, dx=0, dy=0)
        # Draw sword before torso so rear grip/pommel sit naturally in front of chest (occluded by back)
        draw_2h_greatsword(c, lead[0], lead[1], "down_right", skin, draw_grip=True)
        cp.draw_torso_up(c, dx=0, dy=bob)
        _draw_up_left_shoulder_tucked(c, dx=0, dy=bob, raised=False)
        cp.draw_arm_to_hand(c, (21, 17 + bob), lead, is_front=False, outline_sleeve=False, draw_hand=False)
        _stamp_hand(c, lead[0], lead[1], tone="mid")
        cp.draw_head_up(c, dx=0, dy=bob, hair_bounce=hair_bounce)
        return c.img

    if col == 4:
        # Windup Start: both shoulders pulling hilt back-right (strictly inside cell bounds)
        dx, dy = 0, 1
        lead = (22, 17)
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_up(c, "windup", dx=dx, dy=0)
        draw_2h_greatsword(c, lead[0], lead[1], "right", skin, draw_grip=True)
        cp.draw_torso_up(c, dx=dx, dy=dy)
        _draw_up_left_shoulder_tucked(c, dx=dx, dy=dy, raised=False)
        cp.draw_arm_to_hand(c, (dx + 21, 17 + dy), lead, is_front=False, draw_hand=False)
        _stamp_hand(c, lead[0], lead[1], tone="mid")
        cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=1)
        return c.img

    if col == 5:
        # Windup Peak: coiled deeply back-right, heavy sword raised high
        dx, dy = 2, 1
        lead = (dx + 23, 15)
        rear = greatsword_rear_hand(lead[0], lead[1], "up_right")
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_up(c, "windup", dx=dx, dy=0)
        cp.draw_torso_up(c, dx=dx, dy=dy)
        _draw_up_left_shoulder_tucked(c, dx=dx, dy=dy, raised=True)
        draw_2h_greatsword(c, lead[0], lead[1], "up_right", skin, draw_grip=True)
        cp.draw_arm_to_hand(c, (dx + 21, 17 + dy), lead, is_front=False, draw_hand=False)
        _stamp_hand(c, lead[0], lead[1], tone="mid")
        cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=1)
        return c.img

    if col == 6:
        # Active Heavy Smear: lunge upward; broad blade & deep crescent smear behind head/shoulders
        dx, dy = -1, -2
        lead = (dx + 10, 13)
        rear = greatsword_rear_hand(lead[0], lead[1], "left")
        cp.draw_shadow(c, dx=dx, dy=0, wide=2)
        draw_slash_smear(
            c,
            center_xy=(16, 13),
            rx=28,
            ry=24,
            start_deg=352,
            sweep_deg=-168,
            max_thickness=8.0,
            skin=skin,
            mode="active",
        )
        draw_2h_greatsword(c, lead[0], lead[1], "left", skin, draw_grip=True)
        cp.draw_arm_to_hand(c, (dx + 20, 17 + dy), rear, is_front=False, draw_hand=False)
        cp.draw_arm_to_hand(c, (dx + 10, 17 + dy), lead, is_front=False, draw_hand=False)
        _stamp_hand(c, rear[0], rear[1], tone="mid")
        _stamp_hand(c, lead[0], lead[1], tone="mid")
        cp.draw_legs_up(c, "lunge", dx=dx, dy=0)
        cp.draw_torso_up(c, dx=dx, dy=dy)
        cp.draw_up_right_shoulder_raised(c, dx=dx, dy=dy)
        _draw_up_left_shoulder_tucked(c, dx=dx, dy=dy, raised=True)
        cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=-1)
        return c.img

    if col == 7:
        # Heavy Extension: sword extended up-left behind left shoulder + ghost trail
        dx, dy = -1, -2
        lead = (dx + 9, 14)
        rear = greatsword_rear_hand(lead[0], lead[1], "up_left")
        cp.draw_shadow(c, dx=dx, dy=0, wide=2)
        draw_slash_smear(
            c,
            center_xy=(16, 13),
            rx=27,
            ry=23,
            start_deg=346,
            sweep_deg=-124,
            max_thickness=4.5,
            skin=skin,
            mode="trail",
        )
        draw_2h_greatsword(c, lead[0], lead[1], "up_left", skin, draw_grip=True)
        cp.draw_arm_to_hand(c, (dx + 20, 17 + dy), rear, is_front=False, draw_hand=False)
        cp.draw_arm_to_hand(c, (dx + 10, 17 + dy), lead, is_front=False, draw_hand=False)
        _stamp_hand(c, rear[0], rear[1], tone="mid")
        _stamp_hand(c, lead[0], lead[1], tone="mid")
        cp.draw_legs_up(c, "follow", dx=dx, dy=0)
        cp.draw_torso_up(c, dx=dx, dy=dy)
        cp.draw_up_right_shoulder_raised(c, dx=dx, dy=dy)
        _draw_up_left_shoulder_tucked(c, dx=dx, dy=dy, raised=True)
        cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=-1)
        return c.img

    if col == 8:
        # Heavy Settle: bringing blade cleanly around viewer-right
        dx, dy = 0, -1
        lead = (22, 18)
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_up(c, 0, dx=dx, dy=0)
        draw_2h_greatsword(c, lead[0], lead[1], "right", skin, draw_grip=True)
        cp.draw_torso_up(c, dx=dx, dy=dy)
        _draw_up_left_shoulder_tucked(c, dx=dx, dy=dy, raised=False)
        cp.draw_arm_to_hand(c, (21, 17 + dy), lead, is_front=False, draw_hand=False)
        _stamp_hand(c, lead[0], lead[1], tone="mid")
        cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=0)
        return c.img

    # col == 9: Recovery
    lead = (22, 21)
    rear = greatsword_rear_hand(lead[0], lead[1], "down_right")
    cp.draw_shadow(c, dx=0, dy=0, wide=0)
    cp.draw_arm_to_hand(c, (9, 17), rear, is_front=False, draw_hand=False)
    cp.draw_legs_up(c, 0, dx=0, dy=0)
    draw_2h_greatsword(c, lead[0], lead[1], "down_right", skin, draw_grip=True)
    cp.draw_torso_up(c, dx=0, dy=0)
    _draw_up_left_shoulder_tucked(c, dx=0, dy=0, raised=False)
    cp.draw_arm_to_hand(c, (21, 17), lead, is_front=False, outline_sleeve=False, draw_hand=False)
    _stamp_hand(c, lead[0], lead[1], tone="mid")
    cp.draw_head_up(c, dx=0, dy=0, hair_bounce=0)
    return c.img


# Blade direction, lead grip, and body view at each eighth of the turn.
# Right profiles are drawn in left-facing local space and mirrored as a layer.
SPIN_POSES = (
    ("left", (7, 18), "right"),
    ("down_right", (21, 20), "down"),
    ("down", (16, 22), "down"),
    ("down_left", (10, 20), "down"),
    ("left", (7, 18), "left"),
    ("up_left", (10, 14), "up"),
    ("up", (15, 13), "up"),
    ("up_right", (21, 14), "up"),
)


def make_whirlwind_frame(row, step, skin):
    # Begin in the facing's guard quadrant, then arc back to it.
    phase = ((3, 4, 4, 7)[row] + step) % 8
    orientation, lead, view = SPIN_POSES[phase]
    c = Canvas()
    cp.draw_shadow(c, wide=1)
    trail = Canvas()
    if step:
        angle = phase * 45
        sweep = min(135, step * 45)
        draw_slash_smear(trail, (16, 18), 29, 25, angle - sweep, sweep, 5, skin)
        draw_slash_smear(trail, (16, 18), 24, 20, angle - sweep - 18, sweep, 2, skin, "trail")
    # Keep the far half of the sweep behind the silhouette.
    waist_y = c.oy + 18
    c.img.alpha_composite(trail.img.crop((0, 0, 64, waist_y)))
    body = Canvas()
    legs, torso, head = {
        "down": (cp.draw_legs_down, cp.draw_torso_down, cp.draw_head_down),
        "left": (cp.draw_legs_left, cp.draw_torso_left, cp.draw_head_left),
        "right": (cp.draw_legs_left, cp.draw_torso_left, cp.draw_head_left),
        "up": (cp.draw_legs_up, cp.draw_torso_up, cp.draw_head_up),
    }[view]
    bob = phase % 2
    legs(body, "windup" if step == 0 else (1 if bob else 2))
    rear = greatsword_rear_hand(*lead, orientation)
    if view != "up":
        torso(body, dy=bob)
    shoulders = (12, 16) if view in ("left", "right") else (9, 21)
    grips = sorted((lead, rear))
    for shoulder, grip in zip(shoulders, grips):
        cp.draw_arm_to_hand(body, (shoulder, 17 + bob), grip, is_front=view != "up", draw_hand=False)
    _draw_2h_sword_and_hands(body, lead, orientation, skin, rear_tone="mid")
    if view == "up":
        torso(body, dy=bob)
        _draw_up_left_shoulder_tucked(body, dy=bob)
    head(body, dy=bob, hair_bounce=-bob)
    silhouette = body.img.transpose(Image.Transpose.FLIP_LEFT_RIGHT) if view == "right" else body.img
    c.composite_layer(silhouette)
    c.img.alpha_composite(trail.img.crop((0, waist_y, 64, 64)), (0, waist_y))
    return c.img.transpose(Image.Transpose.FLIP_LEFT_RIGHT) if row == 2 else c.img


def _write_sprite_frames(path: Path):
    """Write Godot 4 SpriteFrames resource for the 2H Greatsword atlas."""
    directions = ("down", "left", "right", "up")
    load_steps = 1 + len(directions) * SHEET_COLS + 1
    lines = [
        f'[gd_resource type="SpriteFrames" load_steps={load_steps} format=3 uid="uid://c1y3hp0t5dejr"]',
        "",
        '[ext_resource type="Texture2D" uid="uid://bjto0kg7rb5fk" path="res://assets/sprites/character_2h_greatsword_64x64.png" id="1_atlas"]',
        "",
    ]
    for row, direction in enumerate(directions):
        for col in range(SHEET_COLS):
            lines.append(f'[sub_resource type="AtlasTexture" id="AtlasTexture_{direction}_{col}"]')
            lines.append('atlas = ExtResource("1_atlas")')
            lines.append(f"region = Rect2({col * 64}, {row * 64}, 64, 64)")
            lines.append("")

    def frame(direction, col, duration=1.0):
        tex = f'SubResource("AtlasTexture_{direction}_{col}")'
        return f'{{"duration": {duration}, "texture": {tex}}}'

    anims = []
    for direction in directions:
        anims.append(
            "{\n"
            f'"frames": [{frame(direction, 0)}],\n'
            '"loop": true,\n'
            f'"name": &"idle_{direction}",\n'
            '"speed": 5.0\n'
            "}"
        )
    for direction in directions:
        frames = ", ".join(frame(direction, col) for col in (1, 2, 3, 0))
        anims.append(
            "{\n"
            f'"frames": [{frames}],\n'
            '"loop": true,\n'
            f'"name": &"walk_{direction}",\n'
            '"speed": 8.0\n'
            "}"
        )
    for direction in directions:
        frames = ", ".join(
            frame(direction, 4 + i, ATTACK_DURATIONS[i]) for i in range(len(ATTACK_DURATIONS))
        )
        anims.append(
            "{\n"
            f'"frames": [{frames}],\n'
            '"loop": false,\n'
            f'"name": &"attack_{direction}",\n'
            f'"speed": {ATTACK_SPEED}\n'
            "}"
        )

    for direction in directions:
        poses = [frame(direction, WHIRLWIND_COL, 1.6)]
        poses.extend(frame(direction, col) for col in range(WHIRLWIND_COL + 1, SHEET_COLS))
        poses.append(frame(direction, 9, 1.4))
        anims.append(
            "{\n"
            f'"frames": [{", ".join(poses)}],\n'
            '"loop": false,\n'
            f'"name": &"whirlwind_{direction}",\n'
            '"speed": 24.0\n'
            "}"
        )

    lines.append("[resource]")
    lines.append("animations = [" + ", ".join(anims) + "]")
    lines.append("")
    path.write_text("\n".join(lines))


def _check_cells(atlas: Image.Image):
    empty = []
    clipped = []
    for row in range(4):
        for col in range(SHEET_COLS):
            cell = atlas.crop((col * 64, row * 64, (col + 1) * 64, (row + 1) * 64))
            bbox = cell.getbbox()
            if bbox is None:
                empty.append((row, col))
            elif bbox[0] <= 0 or bbox[1] <= 0 or bbox[2] >= 64 or bbox[3] >= 64:
                clipped.append((row, col, bbox))
    return empty, clipped


def _draw_checker_bg(w, h, tile):
    img = Image.new("RGBA", (w, h), (34, 38, 50, 255))
    draw = ImageDraw.Draw(img)
    for gy in range(0, h, tile):
        for gx in range(0, w, tile):
            if ((gx // tile) + (gy // tile)) % 2 == 1:
                draw.rectangle([gx, gy, gx + tile - 1, gy + tile - 1], fill=(42, 47, 62, 255))
    return img, draw


def _save_diagnostic_previews(atlas: Image.Image, atlas_path: Path):
    ARTIFACT_SCRATCH.mkdir(parents=True, exist_ok=True)

    # 1. Full atlas grid scaled 3x
    scale = 3
    pw, ph = atlas.width * scale, atlas.height * scale
    full, draw = _draw_checker_bg(pw, ph, 8 * scale)
    full.alpha_composite(atlas.resize((pw, ph), Image.Resampling.NEAREST))
    for col in range(1, SHEET_COLS):
        x = col * 64 * scale
        draw.line([(x, 0), (x, ph)], fill=(255, 255, 255, 75), width=2)
    for row in range(4):
        if row > 0:
            y = row * 64 * scale
            draw.line([(0, y), (pw, y)], fill=(255, 255, 255, 75), width=2)
        by = (row * 64 + 46) * scale
        draw.line([(0, by), (pw, by)], fill=(255, 200, 80, 75), width=1)
    full.save(ARTIFACT_SCRATCH / "preview_2h_full_3x.png")

    # 2. Idle & Walk (Cols 0..3) for Down, Left, Up at 6x
    iw_rows = [0, 1, 3]
    z6 = 6
    iww, iwh = 4 * 64 * z6, len(iw_rows) * 64 * z6
    iw, idraw = _draw_checker_bg(iww, iwh, 8 * z6)
    for ri, src_row in enumerate(iw_rows):
        for ci in range(4):
            cell = atlas.crop((ci * 64, src_row * 64, (ci + 1) * 64, (src_row + 1) * 64))
            iw.alpha_composite(cell.resize((64 * z6, 64 * z6), Image.Resampling.NEAREST), (ci * 64 * z6, ri * 64 * z6))
    for ci in range(1, 4):
        idraw.line([(ci * 64 * z6, 0), (ci * 64 * z6, iwh)], fill=(255, 255, 255, 80), width=2)
    for ri in range(len(iw_rows)):
        if ri > 0:
            idraw.line([(0, ri * 64 * z6), (iww, ri * 64 * z6)], fill=(255, 255, 255, 80), width=2)
        by = (ri * 64 + 46) * z6
        idraw.line([(0, by), (iww, by)], fill=(255, 200, 80, 90), width=1)
    iw.save(ARTIFACT_SCRATCH / "preview_2h_idle_walk_6x.png")

    # 3. Attacks (Cols 4..9) for Down, Left, Up at 5x
    z5 = 5
    aw, ah = 6 * 64 * z5, len(iw_rows) * 64 * z5
    atk, adraw = _draw_checker_bg(aw, ah, 8 * z5)
    for ri, src_row in enumerate(iw_rows):
        for ci, src_col in enumerate(range(4, 10)):
            cell = atlas.crop((src_col * 64, src_row * 64, (src_col + 1) * 64, (src_row + 1) * 64))
            atk.alpha_composite(cell.resize((64 * z5, 64 * z5), Image.Resampling.NEAREST), (ci * 64 * z5, ri * 64 * z5))
    for ci in range(1, 6):
        adraw.line([(ci * 64 * z5, 0), (ci * 64 * z5, ah)], fill=(255, 255, 255, 80), width=2)
    for ri in range(len(iw_rows)):
        if ri > 0:
            adraw.line([(0, ri * 64 * z5), (aw, ri * 64 * z5)], fill=(255, 255, 255, 80), width=2)
        by = (ri * 64 + 46) * z5
        adraw.line([(0, by), (aw, by)], fill=(255, 200, 80, 90), width=1)
    atk.save(ARTIFACT_SCRATCH / "preview_2h_attacks_5x.png")

    b64 = base64.b64encode(atlas_path.read_bytes()).decode("ascii")
    (ARTIFACT_SCRATCH / "sword_2h_b64.txt").write_text(b64)


def build_atlas(out_dir=SPRITES_DIR, skin_name=DEFAULT_SKIN_NAME):
    out_dir.mkdir(parents=True, exist_ok=True)
    skin = WEAPON_SKINS[skin_name]
    atlas = Image.new("RGBA", (SHEET_COLS * 64, 4 * 64), T)

    builders = [
        make_down_frame,
        make_left_frame,
        make_right_frame,
        make_up_frame,
    ]
    for row, fn in enumerate(builders):
        for col in range(WHIRLWIND_COL):
            atlas.paste(fn(col, skin), (col * 64, row * 64))

        for col in range(WHIRLWIND_COL, SHEET_COLS):
            atlas.paste(make_whirlwind_frame(row, col - WHIRLWIND_COL, skin), (col * 64, row * 64))

    validate_mirrored_poses(atlas, 64, 64, allow_mirrored_du_x=True, du_cols=range(4))
    atlas_path = out_dir / "character_2h_greatsword_64x64.png"
    atlas.save(atlas_path)
    frames_path = out_dir / "character_2h_greatsword_frames.tres"
    _write_sprite_frames(frames_path)
    if ARTIFACT_SCRATCH.exists():
        _save_diagnostic_previews(atlas, atlas_path)
    empty, clipped = _check_cells(atlas)
    print(f"Saved {atlas_path} ({atlas.size}, {atlas.mode})")
    print(f"Saved {frames_path}")
    print(f"Empty cells: {empty}")
    print(f"Border touches: {clipped}")


if __name__ == "__main__":
    build_atlas()
