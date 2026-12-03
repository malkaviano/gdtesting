"""Five poses for a simultaneous inward cut, using the equipped blade in each hand."""

from PIL import Image

from canvas import Canvas
import character_parts as cp


# Windup, closing step, contact, follow-through, recovery. Each hand pose
# stores a grip in body coordinates and the blade direction at that grip.
_FRONT = (
    ((6, 17, "up_left"), (25, 17, "up_right")),
    ((6, 21, "down_left"), (25, 20, "down_right")),
    ((11, 23, "down_right"), (21, 23, "down_left")),
    ((17, 23, "right"), (15, 21, "left")),
    ((10, 21, "down_left"), (22, 20, "up_right")),
)
_BACK = (
    ((25, 17, "down_right"), (6, 17, "down_left")),
    ((26, 15, "up_right"), (6, 15, "up_left")),
    ((20, 13, "up_left"), (10, 13, "up_right")),
    ((14, 14, "left"), (17, 15, "right")),
    ((22, 20, "down_right"), (8, 20, "up_left")),
)
_SIDE = (
    ((19, 15, "up_right"), (16, 22, "down_right")),
    ((10, 13, "up_left"), (10, 23, "down_left")),
    ((5, 14, "down_left"), (5, 24, "up_left")),
    ((8, 21, "down_left"), (9, 16, "up_left")),
    ((12, 20, "shallow_down_left"), (13, 19, "up_left")),
)
_STANCES = ("windup", "lunge", "lunge", "follow", 0)


def _arm(shoulder, grip, render, near):
    layer = Canvas()
    x, y, angle = grip
    cp.draw_arm_to_hand(layer, shoulder, (x, y), is_front=near,
                        skin_tone="hi" if near else "mid")
    render(layer, x, y, angle)
    return layer.img


def make_paired_cut_frame(direction, pose, main_blade, second_blade):
    c = Canvas()
    stance = _STANCES[pose]
    cp.draw_shadow(c, wide=1)
    if direction in ("left", "right"):
        # Work in left-facing coordinates and swap the near arm before reflection.
        dx = (1, -1, -3, -2, 0)[pose]
        main, second = _SIDE[pose]
        main_near = direction == "right"
        sword = _arm((15 + dx, 17), main, main_blade, main_near)
        dagger = _arm((14 + dx, 18), second, second_blade, not main_near)
        far, near = (dagger, sword) if main_near else (sword, dagger)
        c.composite_layer(far)
        cp.draw_legs_left(c, stance, dx=dx)
        cp.draw_torso_left(c, dx=dx)
        c.composite_layer(near)
        cp.draw_head_left(c, dx=dx)
        return c.img.transpose(Image.Transpose.FLIP_LEFT_RIGHT) if main_near else c.img

    dy = (-1, 1, 2, 1, 0)[pose]
    if direction == "down":
        main, second = _FRONT[pose]
        cp.draw_legs_down(c, stance)
        cp.draw_torso_down(c, dy=dy)
        c.composite_layer(_arm((22, 17 + dy), second, second_blade, True))
        c.composite_layer(_arm((9, 17 + dy), main, main_blade, True))
        cp.draw_head_down(c, dy=dy)
    else:
        main, second = _BACK[pose]
        cp.draw_legs_up(c, stance)
        c.composite_layer(_arm((22, 17 - dy), main, main_blade, False))
        c.composite_layer(_arm((9, 17 - dy), second, second_blade, False))
        cp.draw_torso_up(c, dy=-dy)
        cp.draw_head_up(c, dy=-dy)
    return c.img
