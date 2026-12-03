"""Seven poses for a 2H overhead ground slam with direct impact followed by an expanding shockwave."""

import math
from PIL import Image

from canvas import Canvas
import character_parts as cp
from moveset_rig import (
    BoundWeapon2H,
    MovesetSpec,
    draw_2h_weapon_and_hands,
    draw_up_left_shoulder_tucked,
    stamp_2h_hand,
)
from weapons import draw_slash_smear

# 0: hoist windup, 1: overhead apex, 2: direct impact,
# 3: expanding shockwave, 4: dissipating shockwave + lift, 5: waist recover, 6: 2H guard.
_STANCES = ("windup", "windup", "lunge", "follow", "follow", 0, 0)


def _draw_shockwave_ring(c: Canvas, cx: int, cy: int, rx: float, ry: float, skin: dict, stage: int):
    """Draw a pixel-crisp horizontal elliptical shockwave ring and sparks around ground impact."""
    if stage == 0:
        # Tight bright central burst right at impact
        for dx, dy, key in (
            (-3, 0, "slash_mid"), (-2, 0, "slash_hi"), (-1, 0, "slash_hi"),
            (0, 0, "slash_hi"), (1, 0, "slash_hi"), (2, 0, "slash_hi"), (3, 0, "slash_mid"),
            (-2, -1, "slash_hi"), (0, -1, "slash_hi"), (2, -1, "slash_hi"),
            (-2, 1, "slash_mid"), (0, 1, "slash_hi"), (2, 1, "slash_mid"),
            (-5, -1, "slash_tail"), (5, -1, "slash_tail"),
        ):
            c.blend_p(cx + dx, cy + dy, skin[key])
        return

    inner = 0.62 if stage == 1 else 0.72
    edge_col = skin["slash_hi"] if stage == 1 else skin["slash_ghost"]
    body_col = skin["slash_mid"] if stage == 1 else skin["slash_ghost"]
    tail_col = skin["slash_tail"] if stage == 1 else skin["slash_ghost"]

    min_x, max_x = int(math.floor(cx - rx - 1)), int(math.ceil(cx + rx + 1))
    min_y, max_y = int(math.floor(cy - ry - 1)), int(math.ceil(cy + ry + 1))
    for y in range(min_y, max_y + 1):
        for x in range(min_x, max_x + 1):
            r = math.hypot((x - cx) / rx, (y - cy) / ry)
            if r < inner or r > 1.06:
                continue
            if stage == 1:
                col = edge_col if r >= 0.88 else (body_col if r >= 0.72 else tail_col)
            else:
                col = edge_col
            c.blend_p(x, y, col)

    if stage == 1:
        # Radial flying stone/ember shards on expanding wave
        for sx, sy, key in (
            (int(-rx + 1), -2, "slash_hi"), (int(rx - 1), -2, "slash_hi"),
            (int(-rx - 1), 0, "slash_mid"), (int(rx + 1), 0, "slash_mid"),
            (-3, int(-ry - 1), "slash_mid"), (3, int(-ry - 1), "slash_mid"),
            (-4, int(ry), "slash_tail"), (4, int(ry), "slash_tail"),
        ):
            c.blend_p(cx + sx, cy + sy, skin[key])


def _draw_vertical_crush_streak(c: Canvas, x: int, y0: int, y1: int, skin: dict, active: bool):
    hi = skin["slash_hi"]
    mid = skin["slash_mid"]
    tail = skin["slash_tail"]
    ghost = skin["slash_ghost"]
    for y in range(y0, y1 + 1):
        if active:
            col = hi if y >= y1 - 8 else (mid if y >= y0 + 3 else tail)
            c.blend_p(x, y, col)
            if y >= y1 - 10:
                c.blend_p(x - 1, y, mid)
                c.blend_p(x + 1, y, tail)
        elif y >= y0 + 4:
            c.blend_p(x, y, ghost)


def _render_down(pose: int, weapon: BoundWeapon2H) -> Image.Image:
    c = Canvas()
    stance = _STANCES[pose]
    dx = (-1, 0, 0, 0, 0, 0, 0)[pose]
    dy = (-1, -2, 2, 2, 1, 0, 0)[pose]
    lead, orient = (
        ((8, 16), "up_left"),
        ((11, 11), "up"),
        ((15, 21), "down"),
        ((15, 21), "down"),
        ((14, 22), "down"),
        ((12, 22), "down_left"),
        ((10, 21), "down_left"),
    )[pose]
    rear = weapon.rear_hand(lead[0], lead[1], orient)

    cp.draw_shadow(c, dx=dx, wide=2 if pose in (2, 3, 4) else (1 if pose in (0, 1) else 0))
    cp.draw_legs_down(c, stance, dx=dx)
    cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=-1 if pose == 0 else (1 if pose in (2, 3) else 0))

    if pose == 2:
        _draw_vertical_crush_streak(c, 15, 11, 36, weapon.skin, active=True)
        _draw_shockwave_ring(c, 15, 38, rx=7, ry=3, skin=weapon.skin, stage=0)
    elif pose == 3:
        _draw_vertical_crush_streak(c, 15, 11, 36, weapon.skin, active=False)
        _draw_shockwave_ring(c, 15, 38, rx=14, ry=5, skin=weapon.skin, stage=1)
    elif pose == 4:
        _draw_shockwave_ring(c, 15, 38, rx=16, ry=6, skin=weapon.skin, stage=2)

    arms = Canvas()
    cp.draw_arm_to_hand(arms, (dx + 8, 17 + dy), lead, is_front=True, draw_hand=False)
    cp.draw_arm_to_hand(arms, (dx + 21, 17 + dy), rear, is_front=True, draw_hand=False)
    draw_2h_weapon_and_hands(arms, lead, orient, weapon, lead_tone="hi", rear_tone="mid")

    if pose in (0, 1):
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=-1)
        c.composite_layer(arms.img)
    else:
        c.composite_layer(arms.img)
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=1 if pose in (2, 3) else 0)
    return c.img


def _render_up(pose: int, weapon: BoundWeapon2H) -> Image.Image:
    c = Canvas()
    stance = _STANCES[pose]
    dx = (1, 0, 0, 0, 0, 0, 0)[pose]
    dy = (1, -1, -2, -2, -1, 0, 0)[pose]
    lead, orient = (
        ((23, 15), "up_right"),
        ((20, 11), "up"),
        ((16, 12), "up"),
        ((16, 12), "up"),
        ((18, 15), "up_right"),
        ((21, 19), "down_right"),
        ((20, 21), "down_right"),
    )[pose]
    rear = weapon.rear_hand(lead[0], lead[1], orient)

    cp.draw_shadow(c, dx=dx, wide=2 if pose in (2, 3, 4) else (1 if pose in (0, 1) else 0))

    if pose == 2:
        _draw_vertical_crush_streak(c, 16, -5, 13, weapon.skin, active=True)
        _draw_shockwave_ring(c, 16, -5, rx=7, ry=3, skin=weapon.skin, stage=0)
    elif pose == 3:
        _draw_vertical_crush_streak(c, 16, -5, 13, weapon.skin, active=False)
        _draw_shockwave_ring(c, 16, -5, rx=14, ry=5, skin=weapon.skin, stage=1)
    elif pose == 4:
        _draw_shockwave_ring(c, 16, -5, rx=16, ry=6, skin=weapon.skin, stage=2)

    if pose == 6:
        cp.draw_arm_to_hand(c, (9, 17), rear, is_front=False, draw_hand=False)
        cp.draw_legs_up(c, stance, dx=dx)
        weapon(c, lead[0], lead[1], orient, draw_grip=True)
        cp.draw_torso_up(c, dx=dx, dy=dy)
        draw_up_left_shoulder_tucked(c, dx=dx, dy=dy, raised=False)
        cp.draw_arm_to_hand(c, (21, 17), lead, is_front=False, outline_sleeve=False, draw_hand=False)
        stamp_2h_hand(c, lead[0], lead[1], tone="mid")
        cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=0)
        return c.img

    weapon(c, lead[0], lead[1], orient, draw_grip=True)
    cp.draw_arm_to_hand(c, (dx + 20, 17 + dy), lead, is_front=False, draw_hand=False)
    cp.draw_arm_to_hand(c, (dx + 10, 17 + dy), rear, is_front=False, draw_hand=False)
    stamp_2h_hand(c, rear[0], rear[1], tone="mid")
    stamp_2h_hand(c, lead[0], lead[1], tone="mid")
    cp.draw_legs_up(c, stance, dx=dx)
    cp.draw_torso_up(c, dx=dx, dy=dy)
    if pose in (1, 2, 3):
        cp.draw_up_right_shoulder_raised(c, dx=dx, dy=dy)
        draw_up_left_shoulder_tucked(c, dx=dx, dy=dy, raised=True)
    else:
        draw_up_left_shoulder_tucked(c, dx=dx, dy=dy, raised=False)
    cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=1 if pose == 0 else (-1 if pose in (2, 3) else 0))
    return c.img


def _render_side(direction: str, pose: int, weapon: BoundWeapon2H) -> Image.Image:
    stance = _STANCES[pose]
    dx = (1, 1, -3, -2, -1, 0, 0)[pose]
    dy = (0, -1, 2, 2, 1, 0, 0)[pose]
    hair = (1, 1, -1, -1, 0, 0, 0)[pose]
    lead, orient = (
        ((18, 16), "up_right"),
        ((16, 11), "up"),
        ((8, 18), "down_left"),
        ((8, 19), "down_left"),
        ((9, 20), "down_left"),
        ((9, 21), "shallow_down_left"),
        ((9, 21), "shallow_down_left"),
    )[pose]
    rear = weapon.rear_hand(lead[0], lead[1], orient)

    c = Canvas()
    cp.draw_shadow(c, dx=dx, wide=2 if pose in (2, 3, 4) else (1 if pose in (0, 1) else 0))

    if pose == 2:
        draw_slash_smear(
            c,
            center_xy=(13, 18),
            rx=23,
            ry=21,
            start_deg=268,
            sweep_deg=-124,
            max_thickness=7.5,
            skin=weapon.skin,
            mode="active",
        )
        _draw_shockwave_ring(c, -4, 32, rx=6, ry=3, skin=weapon.skin, stage=0)
    elif pose == 3:
        draw_slash_smear(
            c,
            center_xy=(13, 18),
            rx=22,
            ry=20,
            start_deg=256,
            sweep_deg=-96,
            max_thickness=4.0,
            skin=weapon.skin,
            mode="trail",
        )
        _draw_shockwave_ring(c, -4, 32, rx=10, ry=4, skin=weapon.skin, stage=1)
    elif pose == 4:
        _draw_shockwave_ring(c, -4, 32, rx=11, ry=4, skin=weapon.skin, stage=2)

    if pose in (0, 1):
        cp.draw_legs_left(c, stance, dx=dx)
        cp.draw_torso_left(c, dx=dx, dy=dy)
        cp.draw_head_left(c, dx=dx, dy=dy, hair_bounce=hair)
        cp.draw_arm_to_hand(c, (dx + 14, 17 + dy), lead, is_front=False, draw_hand=False)
        weapon(c, lead[0], lead[1], orient, draw_grip=True)
        cp.draw_arm_to_hand(c, (dx + 16, 17 + dy), rear, is_front=True, draw_hand=False)
        stamp_2h_hand(c, lead[0], lead[1], tone="mid")
        stamp_2h_hand(c, rear[0], rear[1], tone="hi")
    else:
        cp.draw_arm_to_hand(c, (dx + 12, 18 + dy), lead, is_front=False, draw_hand=False)
        cp.draw_legs_left(c, stance, dx=dx)
        cp.draw_torso_left(c, dx=dx, dy=dy)
        cp.draw_arm_to_hand(c, (dx + 16, 17 + dy), rear, is_front=True, outline_sleeve=pose < 5, draw_hand=False)
        draw_2h_weapon_and_hands(c, lead, orient, weapon, lead_tone="mid", rear_tone="hi")
        cp.draw_head_left(c, dx=dx, dy=dy, hair_bounce=hair)

    return c.img.transpose(Image.Transpose.FLIP_LEFT_RIGHT) if direction == "right" else c.img


def make_ground_slam_2h_frame(direction: str, pose: int, main: BoundWeapon2H, offhand=None) -> Image.Image:
    """Render one frame of a two-handed overhead slam + expanding ground shockwave."""
    if direction in ("left", "right"):
        return _render_side(direction, pose, main)
    if direction == "down":
        return _render_down(pose, main)
    return _render_up(pose, main)


GROUND_SLAM_2H_SPEC = MovesetSpec(
    name="ground_slam_2h",
    columns=7,
    requires_offhand=False,
    render_frame=make_ground_slam_2h_frame,
    preview_columns=range(7),
    animation_name="ground_slam",
    fps=20.0,
    frame_durations=(1.5, 2.0, 1.5, 1.5, 1.5, 2.0, 2.0),
)
