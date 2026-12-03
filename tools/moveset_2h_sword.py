#!/usr/bin/env python3
"""
Generates 2H weapon spritesheets and optional Godot SpriteFrames by injecting any
registered 2H weapon and skin into either the legacy 19x4 base sheet or on-demand
composable 2H clips (`heavy_slash_2h`, `whirlwind_2h`, `ground_slam_2h`).

Legacy 2H base layout (19x4, 1216x256 px, 64x64 px cells, foot pivot at local y=30 -> canvas y=46):
  Row 0 (y=0):   down  (front view)
  Row 1 (y=64):  left  (profile left)
  Row 2 (y=128): right (profile right = horizontal mirror of left)
  Row 3 (y=192): up    (back view)

Base columns:
  0..3:   Idle + walk cycle (two-handed guard)
  4..9:   Heavy slash windup start/peak, active smear, extension, settle, recovery
  10..18: Whirlwind brace and eight 45-degree steps
"""

import argparse
from pathlib import Path
from PIL import Image

from canvas import Canvas
import character_parts as cp
from ground_slam_2h import GROUND_SLAM_2H_SPEC
from moveset_rig import (
    BoundWeapon2H,
    GREATSWORD_2H,
    MovesetSpec,
    SPRITES_DIR,
    WEAPONS_2H,
    draw_2h_weapon_and_hands,
    draw_up_left_shoulder_tucked,
    render_packed_clips_atlas,
    save_diagnostic_previews,
    stamp_2h_hand,
    write_packed_sprite_frames,
    write_png_checked,
)
from palette import T, WEAPON_SKINS
from symmetry import validate_mirrored_poses
from weapons import draw_slash_smear

WHIRLWIND_COL = 10
SHEET_COLS = WHIRLWIND_COL + 9
ATTACK_SPEED = 12.0
ATTACK_DURATIONS = (1.1, 1.4, 0.7, 1.1, 1.0, 1.1)


def _walk_params(frame_idx):
    bob = -1 if frame_idx in (1, 3) else 0
    hair_bounce = 1 if frame_idx == 2 else (-1 if frame_idx == 1 else (1 if frame_idx == 3 else 0))
    hip_shift = -1 if frame_idx == 1 else (1 if frame_idx == 3 else 0)
    sway = 1 if frame_idx == 1 else 0
    return bob, hair_bounce, hip_shift, sway


def make_down_frame(col, weapon: BoundWeapon2H):
    c = Canvas(64, 64, ox=16, oy=16)

    if col < 4:
        bob, hair_bounce, hip_shift, sway = _walk_params(col)
        lead = (10, 21 + bob + sway)
        rear = weapon.rear_hand(lead[0], lead[1], "down_left")

        cp.draw_shadow(c, dx=0, dy=0, wide=1 if col in (1, 3) else 0)
        cp.draw_legs_down(c, col, dx=0, dy=0)
        cp.draw_torso_down(c, dx=0, dy=bob, hip_shift=hip_shift)
        cp.draw_arm_to_hand(c, (8, 17 + bob), lead, is_front=True, draw_hand=False)
        cp.draw_arm_to_hand(c, (21, 17 + bob), rear, is_front=True, draw_hand=False)
        draw_2h_weapon_and_hands(c, lead, "down_left", weapon, lead_tone="hi", rear_tone="mid")
        cp.draw_head_down(c, dx=0, dy=bob, hair_bounce=hair_bounce)
        return c.img

    if col == 4:
        dx, dy = -1, 0
        lead = (dx + 8, 17)
        rear = weapon.rear_hand(lead[0], lead[1], "up_left")
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_down(c, "windup", dx=dx, dy=0)
        cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=-1)
        cp.draw_arm_to_hand(c, (dx + 8, 17 + dy), lead, is_front=True, draw_hand=False)
        cp.draw_arm_to_hand(c, (dx + 20, 17 + dy), rear, is_front=True, draw_hand=False)
        draw_2h_weapon_and_hands(c, lead, "up_left", weapon, lead_tone="hi", rear_tone="mid")
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=-1)
        return c.img

    if col == 5:
        dx, dy = -2, -1
        lead = (dx + 6, 13)
        rear = weapon.rear_hand(lead[0], lead[1], "up_left")
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_down(c, "windup", dx=dx, dy=0)
        cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=-1)
        cp.draw_arm_to_hand(c, (dx + 8, 17 + dy), lead, is_front=True, draw_hand=False)
        cp.draw_arm_to_hand(c, (dx + 19, 17 + dy), rear, is_front=True, draw_hand=False)
        draw_2h_weapon_and_hands(c, lead, "up_left", weapon, lead_tone="hi", rear_tone="mid")
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=-1)
        return c.img

    if col == 6:
        dx, dy = 2, 2
        lead = (dx + 18, 22)
        rear = weapon.rear_hand(lead[0], lead[1], "right")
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
            skin=weapon.skin,
            mode="active",
        )
        cp.draw_arm_to_hand(c, (dx + 9, 17 + dy), rear, is_front=True, draw_hand=False)
        cp.draw_arm_to_hand(c, (dx + 20, 17 + dy), lead, is_front=True, draw_hand=False)
        draw_2h_weapon_and_hands(c, lead, "right", weapon, lead_tone="hi", rear_tone="mid")
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=1)
        return c.img

    if col == 7:
        dx, dy = 2, 2
        lead = (dx + 19, 22)
        rear = weapon.rear_hand(lead[0], lead[1], "down_right")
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
            skin=weapon.skin,
            mode="trail",
        )
        cp.draw_arm_to_hand(c, (dx + 9, 17 + dy), rear, is_front=True, draw_hand=False)
        cp.draw_arm_to_hand(c, (dx + 20, 17 + dy), lead, is_front=True, draw_hand=False)
        draw_2h_weapon_and_hands(c, lead, "down_right", weapon, lead_tone="hi", rear_tone="mid")
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=1)
        return c.img

    if col == 8:
        dx, dy = 1, 1
        lead = (14, 23)
        rear = weapon.rear_hand(lead[0], lead[1], "down")
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_down(c, 0, dx=dx, dy=0)
        cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=0)
        cp.draw_arm_to_hand(c, (dx + 8, 17 + dy), lead, is_front=True, draw_hand=False)
        cp.draw_arm_to_hand(c, (dx + 20, 17 + dy), rear, is_front=True, draw_hand=False)
        draw_2h_weapon_and_hands(c, lead, "down", weapon, lead_tone="hi", rear_tone="mid")
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=0)
        return c.img

    lead = (11, 22)
    rear = weapon.rear_hand(lead[0], lead[1], "down_left")
    cp.draw_shadow(c, dx=0, dy=0, wide=0)
    cp.draw_legs_down(c, 0, dx=0, dy=0)
    cp.draw_torso_down(c, dx=0, dy=0, hip_shift=0)
    cp.draw_arm_to_hand(c, (8, 17), lead, is_front=True, draw_hand=False)
    cp.draw_arm_to_hand(c, (21, 17), rear, is_front=True, draw_hand=False)
    draw_2h_weapon_and_hands(c, lead, "down_left", weapon, lead_tone="hi", rear_tone="mid")
    cp.draw_head_down(c, dx=0, dy=0, hair_bounce=0)
    return c.img


def make_left_frame(col, weapon: BoundWeapon2H):
    c = Canvas(64, 64, ox=16, oy=16)

    if col < 4:
        bob = -1 if col in (1, 3) else 0
        hair_bounce = 1 if col == 2 else (-1 if col in (1, 3) else 0)
        hand_dx = 1 if col == 1 else (-1 if col == 3 else 0)

        lead = (9 + hand_dx, 21 + bob)
        rear = weapon.rear_hand(lead[0], lead[1], "shallow_down_left")

        cp.draw_shadow(c, dx=0, dy=0, wide=1 if col in (1, 3) else 0)
        cp.draw_arm_to_hand(c, (12, 18 + bob), lead, is_front=False, draw_hand=False)
        cp.draw_legs_left(c, col, dx=0, dy=0)
        cp.draw_torso_left(c, dx=0, dy=bob)
        cp.draw_arm_to_hand(c, (16, 17 + bob), rear, is_front=True, outline_sleeve=False, draw_hand=False)
        draw_2h_weapon_and_hands(c, lead, "shallow_down_left", weapon, lead_tone="mid", rear_tone="hi")
        cp.draw_head_left(c, dx=0, dy=bob, hair_bounce=hair_bounce)
        return c.img

    if col == 4:
        dx, dy = 1, 0
        lead = (dx + 18, 16)
        rear = weapon.rear_hand(lead[0], lead[1], "up_right")
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_left(c, "windup", dx=dx, dy=0)
        cp.draw_torso_left(c, dx=dx, dy=dy)
        cp.draw_head_left(c, dx=dx, dy=dy, hair_bounce=1)
        cp.draw_arm_to_hand(c, (dx + 14, 17 + dy), lead, is_front=False, draw_hand=False)
        weapon(c, lead[0], lead[1], "up_right", draw_grip=True)
        cp.draw_arm_to_hand(c, (dx + 16, 17 + dy), rear, is_front=True, draw_hand=False)
        stamp_2h_hand(c, lead[0], lead[1], tone="mid")
        stamp_2h_hand(c, rear[0], rear[1], tone="hi")
        return c.img

    if col == 5:
        dx, dy = 2, -1
        lead = (dx + 19, 13)
        rear = weapon.rear_hand(lead[0], lead[1], "up_right")
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_left(c, "windup", dx=dx, dy=0)
        cp.draw_torso_left(c, dx=dx, dy=dy)
        cp.draw_head_left(c, dx=dx, dy=dy, hair_bounce=1)
        cp.draw_arm_to_hand(c, (dx + 14, 17 + dy), lead, is_front=False, draw_hand=False)
        weapon(c, lead[0], lead[1], "up_right", draw_grip=True)
        cp.draw_arm_to_hand(c, (dx + 16, 17 + dy), rear, is_front=True, draw_hand=False)
        stamp_2h_hand(c, lead[0], lead[1], tone="mid")
        stamp_2h_hand(c, rear[0], rear[1], tone="hi")
        return c.img

    if col == 6:
        dx, dy = -3, 1
        lead = (dx + 9, 20)
        rear = weapon.rear_hand(lead[0], lead[1], "down_left")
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
            skin=weapon.skin,
            mode="active",
        )
        cp.draw_arm_to_hand(c, (dx + 15, 17 + dy), rear, is_front=True, draw_hand=False)
        draw_2h_weapon_and_hands(c, lead, "down_left", weapon, lead_tone="mid", rear_tone="hi")
        cp.draw_head_left(c, dx=dx, dy=dy, hair_bounce=-1)
        return c.img

    if col == 7:
        dx, dy = -2, 1
        lead = (dx + 10, 21)
        rear = weapon.rear_hand(lead[0], lead[1], "down_left")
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
            skin=weapon.skin,
            mode="trail",
        )
        cp.draw_arm_to_hand(c, (dx + 15, 17 + dy), rear, is_front=True, draw_hand=False)
        draw_2h_weapon_and_hands(c, lead, "down_left", weapon, lead_tone="mid", rear_tone="hi")
        cp.draw_head_left(c, dx=dx, dy=dy, hair_bounce=-1)
        return c.img

    if col == 8:
        dx, dy = -1, 0
        lead = (dx + 10, 21)
        rear = weapon.rear_hand(lead[0], lead[1], "down_left")
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_arm_to_hand(c, (dx + 12, 18 + dy), lead, is_front=False, draw_hand=False)
        cp.draw_legs_left(c, 0, dx=dx, dy=0)
        cp.draw_torso_left(c, dx=dx, dy=dy)
        cp.draw_arm_to_hand(c, (dx + 16, 17 + dy), rear, is_front=True, outline_sleeve=False, draw_hand=False)
        draw_2h_weapon_and_hands(c, lead, "down_left", weapon, lead_tone="mid", rear_tone="hi")
        cp.draw_head_left(c, dx=dx, dy=dy, hair_bounce=0)
        return c.img

    lead = (9, 21)
    rear = weapon.rear_hand(lead[0], lead[1], "shallow_down_left")
    cp.draw_shadow(c, dx=0, dy=0, wide=0)
    cp.draw_arm_to_hand(c, (12, 18), lead, is_front=False, draw_hand=False)
    cp.draw_legs_left(c, 0, dx=0, dy=0)
    cp.draw_torso_left(c, dx=0, dy=0)
    cp.draw_arm_to_hand(c, (16, 17), rear, is_front=True, outline_sleeve=False, draw_hand=False)
    draw_2h_weapon_and_hands(c, lead, "shallow_down_left", weapon, lead_tone="mid", rear_tone="hi")
    cp.draw_head_left(c, dx=0, dy=0, hair_bounce=0)
    return c.img


def make_right_frame(col, weapon: BoundWeapon2H):
    return make_left_frame(col, weapon).transpose(Image.Transpose.FLIP_LEFT_RIGHT)


def make_up_frame(col, weapon: BoundWeapon2H):
    c = Canvas(64, 64, ox=16, oy=16)

    if col < 4:
        bob, hair_bounce, _, sway = _walk_params(col)
        lead = (20, 21 + bob + sway)
        rear = weapon.rear_hand(lead[0], lead[1], "down_right")

        cp.draw_shadow(c, dx=0, dy=0, wide=1 if col in (1, 3) else 0)
        cp.draw_arm_to_hand(c, (9, 17 + bob), rear, is_front=False, draw_hand=False)
        cp.draw_legs_up(c, col, dx=0, dy=0)
        weapon(c, lead[0], lead[1], "down_right", draw_grip=True)
        cp.draw_torso_up(c, dx=0, dy=bob)
        draw_up_left_shoulder_tucked(c, dx=0, dy=bob, raised=False)
        cp.draw_arm_to_hand(c, (21, 17 + bob), lead, is_front=False, outline_sleeve=False, draw_hand=False)
        stamp_2h_hand(c, lead[0], lead[1], tone="mid")
        cp.draw_head_up(c, dx=0, dy=bob, hair_bounce=hair_bounce)
        return c.img

    if col == 4:
        dx, dy = 0, 1
        lead = (22, 17)
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_up(c, "windup", dx=dx, dy=0)
        weapon(c, lead[0], lead[1], "right", draw_grip=True)
        cp.draw_torso_up(c, dx=dx, dy=dy)
        draw_up_left_shoulder_tucked(c, dx=dx, dy=dy, raised=False)
        cp.draw_arm_to_hand(c, (dx + 21, 17 + dy), lead, is_front=False, draw_hand=False)
        stamp_2h_hand(c, lead[0], lead[1], tone="mid")
        cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=1)
        return c.img

    if col == 5:
        dx, dy = 2, 1
        lead = (dx + 23, 15)
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_up(c, "windup", dx=dx, dy=0)
        cp.draw_torso_up(c, dx=dx, dy=dy)
        draw_up_left_shoulder_tucked(c, dx=dx, dy=dy, raised=True)
        weapon(c, lead[0], lead[1], "up_right", draw_grip=True)
        cp.draw_arm_to_hand(c, (dx + 21, 17 + dy), lead, is_front=False, draw_hand=False)
        stamp_2h_hand(c, lead[0], lead[1], tone="mid")
        cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=1)
        return c.img

    if col == 6:
        dx, dy = -1, -2
        lead = (dx + 10, 13)
        rear = weapon.rear_hand(lead[0], lead[1], "left")
        cp.draw_shadow(c, dx=dx, dy=0, wide=2)
        draw_slash_smear(
            c,
            center_xy=(16, 13),
            rx=28,
            ry=24,
            start_deg=352,
            sweep_deg=-168,
            max_thickness=8.0,
            skin=weapon.skin,
            mode="active",
        )
        weapon(c, lead[0], lead[1], "left", draw_grip=True)
        cp.draw_arm_to_hand(c, (dx + 20, 17 + dy), rear, is_front=False, draw_hand=False)
        cp.draw_arm_to_hand(c, (dx + 10, 17 + dy), lead, is_front=False, draw_hand=False)
        stamp_2h_hand(c, rear[0], rear[1], tone="mid")
        stamp_2h_hand(c, lead[0], lead[1], tone="mid")
        cp.draw_legs_up(c, "lunge", dx=dx, dy=0)
        cp.draw_torso_up(c, dx=dx, dy=dy)
        cp.draw_up_right_shoulder_raised(c, dx=dx, dy=dy)
        draw_up_left_shoulder_tucked(c, dx=dx, dy=dy, raised=True)
        cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=-1)
        return c.img

    if col == 7:
        dx, dy = -1, -2
        lead = (dx + 9, 14)
        rear = weapon.rear_hand(lead[0], lead[1], "up_left")
        cp.draw_shadow(c, dx=dx, dy=0, wide=2)
        draw_slash_smear(
            c,
            center_xy=(16, 13),
            rx=27,
            ry=23,
            start_deg=346,
            sweep_deg=-124,
            max_thickness=4.5,
            skin=weapon.skin,
            mode="trail",
        )
        weapon(c, lead[0], lead[1], "up_left", draw_grip=True)
        cp.draw_arm_to_hand(c, (dx + 20, 17 + dy), rear, is_front=False, draw_hand=False)
        cp.draw_arm_to_hand(c, (dx + 10, 17 + dy), lead, is_front=False, draw_hand=False)
        stamp_2h_hand(c, rear[0], rear[1], tone="mid")
        stamp_2h_hand(c, lead[0], lead[1], tone="mid")
        cp.draw_legs_up(c, "follow", dx=dx, dy=0)
        cp.draw_torso_up(c, dx=dx, dy=dy)
        cp.draw_up_right_shoulder_raised(c, dx=dx, dy=dy)
        draw_up_left_shoulder_tucked(c, dx=dx, dy=dy, raised=True)
        cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=-1)
        return c.img

    if col == 8:
        dx, dy = 0, -1
        lead = (22, 18)
        cp.draw_shadow(c, dx=dx, dy=0, wide=1)
        cp.draw_legs_up(c, 0, dx=dx, dy=0)
        weapon(c, lead[0], lead[1], "right", draw_grip=True)
        cp.draw_torso_up(c, dx=dx, dy=dy)
        draw_up_left_shoulder_tucked(c, dx=dx, dy=dy, raised=False)
        cp.draw_arm_to_hand(c, (21, 17 + dy), lead, is_front=False, draw_hand=False)
        stamp_2h_hand(c, lead[0], lead[1], tone="mid")
        cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=0)
        return c.img

    lead = (22, 21)
    rear = weapon.rear_hand(lead[0], lead[1], "down_right")
    cp.draw_shadow(c, dx=0, dy=0, wide=0)
    cp.draw_arm_to_hand(c, (9, 17), rear, is_front=False, draw_hand=False)
    cp.draw_legs_up(c, 0, dx=0, dy=0)
    weapon(c, lead[0], lead[1], "down_right", draw_grip=True)
    cp.draw_torso_up(c, dx=0, dy=0)
    draw_up_left_shoulder_tucked(c, dx=0, dy=0, raised=False)
    cp.draw_arm_to_hand(c, (21, 17), lead, is_front=False, outline_sleeve=False, draw_hand=False)
    stamp_2h_hand(c, lead[0], lead[1], tone="mid")
    cp.draw_head_up(c, dx=0, dy=0, hair_bounce=0)
    return c.img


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


def make_whirlwind_frame(row: int, step: int, weapon: BoundWeapon2H) -> Image.Image:
    phase = ((3, 4, 4, 7)[row] + step) % 8
    orientation, lead, view = SPIN_POSES[phase]
    c = Canvas()
    cp.draw_shadow(c, wide=1)
    trail = Canvas()
    if step:
        angle = phase * 45
        sweep = min(135, step * 45)
        draw_slash_smear(trail, (16, 18), 29, 25, angle - sweep, sweep, 5, weapon.skin)
        draw_slash_smear(trail, (16, 18), 24, 20, angle - sweep - 18, sweep, 2, weapon.skin, "trail")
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
    rear = weapon.rear_hand(*lead, orientation)
    if view != "up":
        torso(body, dy=bob)
    shoulders = (12, 16) if view in ("left", "right") else (9, 21)
    grips = sorted((lead, rear))
    for shoulder, grip in zip(shoulders, grips):
        cp.draw_arm_to_hand(body, (shoulder, 17 + bob), grip, is_front=view != "up", draw_hand=False)
    draw_2h_weapon_and_hands(body, lead, orientation, weapon, rear_tone="mid")
    if view == "up":
        torso(body, dy=bob)
        draw_up_left_shoulder_tucked(body, dy=bob)
    head(body, dy=bob, hair_bounce=-bob)
    silhouette = body.img.transpose(Image.Transpose.FLIP_LEFT_RIGHT) if view == "right" else body.img
    c.composite_layer(silhouette)
    c.img.alpha_composite(trail.img.crop((0, waist_y, 64, 64)), (0, waist_y))
    return c.img.transpose(Image.Transpose.FLIP_LEFT_RIGHT) if row == 2 else c.img


_ROW_BUILDERS = {
    "down": make_down_frame,
    "left": make_left_frame,
    "right": make_right_frame,
    "up": make_up_frame,
}
_ROW_INDEX = {"down": 0, "left": 1, "right": 2, "up": 3}


def make_locomotion_2h_frame(direction: str, pose: int, weapon: BoundWeapon2H, offhand=None) -> Image.Image:
    return _ROW_BUILDERS[direction](pose, weapon)


def make_heavy_slash_2h_frame(direction: str, pose: int, weapon: BoundWeapon2H, offhand=None) -> Image.Image:
    return _ROW_BUILDERS[direction](pose + 4, weapon)


def make_whirlwind_clip_2h_frame(direction: str, pose: int, weapon: BoundWeapon2H, offhand=None) -> Image.Image:
    if pose == 9:
        return _ROW_BUILDERS[direction](9, weapon)
    return make_whirlwind_frame(_ROW_INDEX[direction], pose, weapon)


LOCOMOTION_2H_SPEC = MovesetSpec(
    name="locomotion_2h",
    columns=4,
    requires_offhand=False,
    render_frame=make_locomotion_2h_frame,
    preview_columns=range(4),
)
HEAVY_SLASH_2H_SPEC = MovesetSpec(
    name="heavy_slash_2h",
    columns=6,
    requires_offhand=False,
    render_frame=make_heavy_slash_2h_frame,
    preview_columns=range(6),
    animation_name="attack",
    fps=ATTACK_SPEED,
    frame_durations=ATTACK_DURATIONS,
)
WHIRLWIND_2H_SPEC = MovesetSpec(
    name="whirlwind_2h",
    columns=10,
    requires_offhand=False,
    render_frame=make_whirlwind_clip_2h_frame,
    preview_columns=range(10),
    animation_name="whirlwind",
    fps=24.0,
    frame_durations=(1.6, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.4),
)
CLIPS_2H = {
    spec.name: spec
    for spec in (HEAVY_SLASH_2H_SPEC, WHIRLWIND_2H_SPEC, GROUND_SLAM_2H_SPEC)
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

        if clip_name not in CLIPS_2H:
            available = ", ".join(CLIPS_2H)
            raise ValueError(f"Unknown 2H clip '{clip_name}'. Available clips: {available}.")

        spec = CLIPS_2H[clip_name]
        resolved_anim = anim_name or spec.animation_name
        if not resolved_anim:
            raise ValueError(f"2H clip '{clip_name}' requires an explicit animation name alias.")
        if resolved_anim in used_names:
            raise ValueError(f"Duplicate animation name '{resolved_anim}' in --moves.")
        used_names.add(resolved_anim)
        parsed.append((spec, resolved_anim))
    return parsed


def _write_legacy_sprite_frames(path: Path, atlas_png_name: str):
    directions = ("down", "left", "right", "up")
    load_steps = 1 + len(directions) * SHEET_COLS + 1
    lines = [
        f'[gd_resource type="SpriteFrames" load_steps={load_steps} format=3 uid="uid://c1y3hp0t5dejr"]',
        "",
        f'[ext_resource type="Texture2D" uid="uid://bjto0kg7rb5fk" path="res://assets/sprites/{atlas_png_name}" id="1_atlas"]',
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
        frames = ", ".join(frame(direction, 4 + i, ATTACK_DURATIONS[i]) for i in range(len(ATTACK_DURATIONS)))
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
    print(f"Saved {path}")


def _loadout_stem(weapon: BoundWeapon2H) -> str:
    parts = ["character", "2h", weapon.name]
    if weapon.skin_name != weapon.art.default_skin:
        parts.append(weapon.skin_name)
    return "_".join(parts)


def build_atlas(
    out_dir: Path = SPRITES_DIR,
    skin_name: str | None = None,
    *,
    weapon=GREATSWORD_2H,
    moves=None,
    preview_dir: Path | None = None,
    replace: bool = False,
    write_frames: bool = False,
):
    out_dir.mkdir(parents=True, exist_ok=True)
    bound = weapon.bind(skin_name)
    stem = _loadout_stem(bound)

    if moves is not None:
        parsed_moves = _parse_move_tokens(list(moves))
        clip_specs = [spec for spec, _anim in parsed_moves]
        atlas_path = out_dir / f"{stem}_64x64.png"
        atlas = render_packed_clips_atlas(
            LOCOMOTION_2H_SPEC,
            clip_specs,
            bound,
            offhand=None,
            validate_mirror=True,
        )
        write_png_checked(atlas, atlas_path, replace=replace)
        total_cols = LOCOMOTION_2H_SPEC.columns + sum(spec.columns for spec in clip_specs)
        if preview_dir is not None:
            save_diagnostic_previews(atlas, atlas_path, preview_dir, range(LOCOMOTION_2H_SPEC.columns, total_cols))
        if write_frames:
            placements: list[tuple[MovesetSpec, str, int]] = []
            cursor = LOCOMOTION_2H_SPEC.columns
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

    atlas = Image.new("RGBA", (SHEET_COLS * 64, 4 * 64), T)
    for row, direction in enumerate(("down", "left", "right", "up")):
        builder = _ROW_BUILDERS[direction]
        for col in range(WHIRLWIND_COL):
            frame = builder(col, bound)
            bounds = frame.getbbox()
            if bounds is None or min(bounds[:2]) == 0 or max(bounds[2:]) == 64:
                raise ValueError(f"Empty or clipped {direction} pose in 2H base column {col}")
            atlas.paste(frame, (col * 64, row * 64))

        for col in range(WHIRLWIND_COL, SHEET_COLS):
            frame = make_whirlwind_frame(row, col - WHIRLWIND_COL, bound)
            bounds = frame.getbbox()
            if bounds is None or min(bounds[:2]) == 0 or max(bounds[2:]) == 64:
                raise ValueError(f"Empty or clipped {direction} pose in 2H whirlwind column {col}")
            atlas.paste(frame, (col * 64, row * 64))

    validate_mirrored_poses(atlas, 64, 64, allow_mirrored_du_x=True, du_cols=range(4))
    atlas_path = out_dir / f"{stem}_64x64.png"
    write_png_checked(atlas, atlas_path, replace=replace)
    if preview_dir is not None:
        save_diagnostic_previews(atlas, atlas_path, preview_dir, range(4, 10))
    if write_frames:
        frames_path = out_dir / f"{stem}_frames.tres"
        _write_legacy_sprite_frames(frames_path, atlas_path.name)
    return atlas_path


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--list", action="store_true", help="List registered 2H weapons, skins, and clips")
    parser.add_argument("--weapon", choices=WEAPONS_2H, default=GREATSWORD_2H.name)
    parser.add_argument("--skin", choices=WEAPON_SKINS, help="Optional palette skin override for 2H weapon")
    parser.add_argument(
        "--moves",
        nargs="+",
        metavar="CLIP[:ANIM]",
        help="On-demand composable 2H clip(s) packed after locomotion (e.g. heavy_slash_2h ground_slam_2h)",
    )
    parser.add_argument("--write-frames", action="store_true", help="Write/update matching SpriteFrames .tres")
    parser.add_argument("--preview-dir", type=Path, help="Output directory for optional diagnostic previews")
    parser.add_argument("--out-dir", type=Path, default=SPRITES_DIR)
    parser.add_argument("--replace", action="store_true", help="Update existing PNGs if content differs")
    args = parser.parse_args()

    if args.list:
        print("Weapons:", ", ".join(WEAPONS_2H))
        print("Skins  :", ", ".join(WEAPON_SKINS))
        print("Clips  :", ", ".join(CLIPS_2H))
        raise SystemExit(0)

    try:
        build_atlas(
            args.out_dir,
            skin_name=args.skin,
            weapon=WEAPONS_2H[args.weapon],
            moves=args.moves,
            preview_dir=args.preview_dir,
            replace=args.replace,
            write_frames=args.write_frames,
        )
    except (FileExistsError, ValueError) as error:
        parser.exit(1, f"{error}\n")
