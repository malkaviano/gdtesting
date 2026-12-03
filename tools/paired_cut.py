"""Five poses for a simultaneous inward paired cut, driven by injected main and off-hand weapons."""

from PIL import Image

from canvas import Canvas
import character_parts as cp
from moveset_rig import BoundWeapon, MovesetSpec


# Windup, closing step, contact, follow-through, recovery.
_FRONT = (
    ((6, 17, "up_left"), (25, 17, "up_right")),
    ((6, 21, "down_left"), (25, 20, "down_right")),
    ((11, 23, "down_right"), (21, 23, "down_left")),
    ((17, 23, "right"), (15, 21, "left")),
)
_BACK = (
    ((25, 17, "down_right"), (6, 17, "down_left")),
    ((26, 15, "up_right"), (6, 15, "up_left")),
    ((20, 13, "up_left"), (10, 13, "up_right")),
    ((14, 14, "left"), (17, 15, "right")),
)
_SIDE = (
    ((19, 15, "up_right"), (16, 22, "down_right")),
    ((10, 13, "up_left"), (10, 23, "down_left")),
    ((5, 14, "down_left"), (5, 24, "up_left")),
    ((8, 21, "down_left"), (9, 16, "up_left")),
)
_STANCES = ("windup", "lunge", "lunge", "follow", 0)


def _arm(shoulder, grip, weapon: BoundWeapon, near: bool):
    layer = Canvas()
    x, y, angle = grip
    cp.draw_arm_to_hand(layer, shoulder, (x, y), is_front=near, skin_tone="hi" if near else "mid")
    weapon(layer, x, y, angle)
    return layer.img


def _draw_crossed_gleam(c: Canvas, direction: str, main: BoundWeapon, offhand: BoundWeapon):
    """Add short crisp twin slash gleams at contact (pose 2) so both blades emphasize impact."""
    if direction == "down":
        for x, y in ((14, 29), (15, 30), (16, 30)):
            c.blend_p(x, y, main.skin["slash_hi"])
        for x, y in ((17, 29), (18, 28)):
            c.blend_p(x, y, offhand.skin["slash_mid"])
    elif direction == "up":
        for x, y in ((14, 8), (15, 7), (16, 7)):
            c.blend_p(x, y, main.skin["slash_hi"])
        for x, y in ((17, 8), (18, 9)):
            c.blend_p(x, y, offhand.skin["slash_mid"])
    else:
        for y in range(15, 22):
            c.blend_p(2 if y % 2 == 0 else 1, y, main.skin["slash_hi"] if y < 19 else offhand.skin["slash_mid"])


def make_paired_cut_frame(direction: str, pose: int, main: BoundWeapon, offhand: BoundWeapon) -> Image.Image:
    """Render one frame of the simultaneous inward cut using injected main and off-hand blades."""
    c = Canvas()
    stance = _STANCES[pose]
    cp.draw_shadow(c, wide=1)
    if direction in ("left", "right"):
        # Work in left-facing coordinates and swap the near arm before reflection.
        dx = (1, -1, -3, -2, 0)[pose]
        if pose < 4:
            main_grip, second_grip = _SIDE[pose]
        else:
            main_grip = (12, 20, "shallow_down_left")
            second_grip = (13, 19, offhand.guarded.near_side)
        main_near = direction == "right"
        sword = _arm((15 + dx, 17), main_grip, main, main_near)
        companion = _arm((14 + dx, 18), second_grip, offhand, not main_near)
        far, near = (companion, sword) if main_near else (sword, companion)
        c.composite_layer(far)
        cp.draw_legs_left(c, stance, dx=dx)
        cp.draw_torso_left(c, dx=dx)
        c.composite_layer(near)
        if pose == 2:
            _draw_crossed_gleam(c, "left", main, offhand)
        cp.draw_head_left(c, dx=dx)
        return c.img.transpose(Image.Transpose.FLIP_LEFT_RIGHT) if main_near else c.img

    dy = (-1, 1, 2, 1, 0)[pose]
    if direction == "down":
        if pose < 4:
            main_grip, second_grip = _FRONT[pose]
        else:
            main_grip = (10, 21, "down_left")
            second_grip = (22, 20, offhand.guarded.front)
        cp.draw_legs_down(c, stance)
        cp.draw_torso_down(c, dy=dy)
        c.composite_layer(_arm((22, 17 + dy), second_grip, offhand, True))
        c.composite_layer(_arm((9, 17 + dy), main_grip, main, True))
        if pose == 2:
            _draw_crossed_gleam(c, "down", main, offhand)
        cp.draw_head_down(c, dy=dy)
    else:
        if pose < 4:
            main_grip, second_grip = _BACK[pose]
        else:
            main_grip = (22, 20, "down_right")
            second_grip = (8, 20, offhand.guarded.back)
        cp.draw_legs_up(c, stance)
        c.composite_layer(_arm((22, 17 - dy), main_grip, main, False))
        c.composite_layer(_arm((9, 17 - dy), second_grip, offhand, False))
        cp.draw_torso_up(c, dy=-dy)
        if pose == 2:
            _draw_crossed_gleam(c, "up", main, offhand)
        cp.draw_head_up(c, dy=-dy)
    return c.img


PAIRED_CUT_SPEC = MovesetSpec(
    name="paired_cut",
    columns=5,
    requires_offhand=True,
    render_frame=make_paired_cut_frame,
    preview_columns=range(5),
    animation_name="paired_cut",
    fps=20.0,
    frame_durations=(2.0, 1.0, 1.5, 1.5, 2.0),
)
