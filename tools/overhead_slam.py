"""Six poses for an overhead downward smash driven by any injected 1H main weapon."""

from PIL import Image

from canvas import Canvas
import character_parts as cp
from moveset_rig import BoundWeapon, MovesetSpec
from weapons import draw_slash_smear

# 0: raise windup, 1: high overhead apex telegraph, 2: downward crush + impact,
# 3: impact settle + fading smear, 4: heavy lift-off, 5: guard recovery.
_STANCES = ("windup", "windup", "lunge", "follow", 0, 0)


def _draw_arm(layer: Canvas, shoulder, hand, weapon: BoundWeapon | None, angle: str | None, near: bool):
    cp.draw_arm_to_hand(layer, shoulder, hand, is_front=near, skin_tone="hi" if near else "mid")
    if weapon is not None and angle is not None:
        weapon(layer, hand[0], hand[1], angle)


def _draw_vertical_crush_fx(c: Canvas, x: int, y_start: int, y_end: int, impact_y: int, skin: dict, active: bool):
    """Draw vertical downward crush streak and ground shockburst pixels."""
    hi = skin["slash_hi"]
    mid = skin["slash_mid"]
    tail = skin["slash_tail"]
    ghost = skin["slash_ghost"]
    if active:
        for y in range(y_start, y_end + 1):
            col = hi if y >= y_end - 8 else (mid if y >= y_start + 3 else tail)
            c.blend_p(x, y, col)
            if y >= y_end - 10:
                c.blend_p(x - 1, y, mid)
                c.blend_p(x + 1, y, tail)
        for ox, oy, key in (
            (-4, 0, mid), (-3, 0, hi), (-2, 1, hi), (2, 1, hi), (3, 0, hi), (4, 0, mid),
            (-5, -1, tail), (5, -1, tail), (-2, -1, mid), (2, -1, mid),
        ):
            c.blend_p(x + ox, impact_y + oy, key)
    else:
        for y in range(y_start + 4, y_end - 2):
            c.blend_p(x, y, ghost)
        for ox, oy in ((-4, 0), (-3, 1), (3, 1), (4, 0)):
            c.blend_p(x + ox, impact_y + oy, ghost)


def _draw_side_impact_burst(c: Canvas, origin: tuple[int, int], skin: dict, active: bool):
    """Draw compact ground impact burst pixels ahead of the left-facing strike."""
    ox, oy = origin
    if active:
        for dx, dy, key in (
            (-2, 0, "slash_hi"), (-1, 0, "slash_hi"), (0, 1, "slash_mid"),
            (-3, -1, "slash_mid"), (-1, -2, "slash_mid"), (1, -1, "slash_tail"),
            (-4, 0, "slash_tail"), (2, 1, "slash_tail"),
        ):
            c.blend_p(ox + dx, oy + dy, skin[key])
    else:
        for dx, dy in ((-3, 0), (-2, -1), (0, 1), (1, 0)):
            c.blend_p(ox + dx, oy + dy, skin["slash_ghost"])


def _render_down(pose: int, main: BoundWeapon, offhand) -> Image.Image:
    c = Canvas()
    stance = _STANCES[pose]
    dx = (-1, 0, 0, 0, 0, 0)[pose]
    dy = (-1, -2, 2, 2, 1, 0)[pose]
    cp.draw_shadow(c, dx=dx, wide=2 if pose in (2, 3) else (1 if pose in (0, 1, 4) else 0))
    cp.draw_legs_down(c, stance, dx=dx)
    cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=-1 if pose == 0 else (1 if pose == 2 else 0))

    resting = offhand.guarded if isinstance(offhand, BoundWeapon) else offhand
    off_hand = cp.draw_down_viewer_right_arm(c, dx=dx, dy=dy, swing=1 if pose in (0, 1) else (-2 if pose in (2, 3) else 0))
    if resting is not None:
        resting.draw(c, resting.front, off_hand)

    hand, angle = (
        ((6, 13), "up_left"),
        ((8, 9), "up"),
        ((11, 22), "down"),
        ((11, 23), "down"),
        ((10, 22), "down_left"),
        ((9, 21), "down_left"),
    )[pose]

    if pose == 2:
        _draw_vertical_crush_fx(c, 11, 10, 32, 34, main.skin, active=True)
    elif pose == 3:
        _draw_vertical_crush_fx(c, 11, 10, 32, 34, main.skin, active=False)

    arm_layer = Canvas()
    _draw_arm(arm_layer, (dx + 9, 17 + dy), hand, main, angle, near=True)
    if pose in (0, 1):
        # Draw head behind raised overhead arm so the high telegraph stays clear above the head.
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=-1)
        c.composite_layer(arm_layer.img)
    else:
        c.composite_layer(arm_layer.img)
        cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=1 if pose in (2, 3) else 0)
    return c.img


def _render_up(pose: int, main: BoundWeapon, offhand) -> Image.Image:
    c = Canvas()
    stance = _STANCES[pose]
    dx = (1, 0, 0, 0, 0, 0)[pose]
    dy = (1, -1, -2, -2, -1, 0)[pose]
    cp.draw_shadow(c, dx=dx, wide=2 if pose in (2, 3) else (1 if pose in (0, 1, 4) else 0))

    hand, angle = (
        ((25, 14), "up_right"),
        ((23, 9), "up"),
        ((20, 12), "up"),
        ((20, 11), "up"),
        ((22, 18), "up_right"),
        ((22, 20), "down_right"),
    )[pose]

    if pose == 2:
        _draw_vertical_crush_fx(c, 20, -2, 14, -2, main.skin, active=True)
    elif pose == 3:
        _draw_vertical_crush_fx(c, 20, -2, 14, -2, main.skin, active=False)

    _draw_arm(c, (dx + 21, 17 + dy), hand, main, angle, near=False)

    resting = offhand.guarded if isinstance(offhand, BoundWeapon) else offhand
    off_arm = Canvas()
    off_hand = cp.draw_up_viewer_left_arm(off_arm, dx=dx, dy=dy, swing=1 if pose in (0, 1) else (-1 if pose in (2, 3) else 0))
    if resting is not None:
        resting.draw(off_arm, resting.back, off_hand)
        c.composite_layer(off_arm.img)

    cp.draw_legs_up(c, stance, dx=dx)
    cp.draw_torso_up(c, dx=dx, dy=dy)
    if pose in (1, 2):
        cp.draw_up_right_shoulder_raised(c, dx=dx, dy=dy)
    if resting is None:
        c.composite_layer(off_arm.img)
    cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=1 if pose == 0 else (-1 if pose in (2, 3) else 0))
    return c.img


def _render_side(direction: str, pose: int, main: BoundWeapon, offhand) -> Image.Image:
    stance = _STANCES[pose]
    dx = (1, 1, -3, -2, -1, 0)[pose]
    dy = (0, -1, 2, 2, 1, 0)[pose]
    hair = (1, 1, -1, -1, 0, 0)[pose]
    hand, angle = (
        ((19, 13), "up_right"),
        ((18, 8), "up"),
        ((6, 20), "down_left"),
        ((7, 21), "down_left"),
        ((9, 21), "shallow_down_left"),
        ((12, 20), "shallow_down_left"),
    )[pose]

    c, main_arm, offhand_arm, torso = Canvas(), Canvas(), Canvas(), Canvas()
    resting = offhand.guarded if isinstance(offhand, BoundWeapon) else offhand
    offhand_near = direction == "left" and resting is not None
    cp.draw_shadow(c, dx=dx, wide=2 if pose in (2, 3) else (1 if pose in (0, 1, 4) else 0))
    cp.draw_legs_left(torso, stance, dx=dx)
    cp.draw_torso_left(torso, dx=dx, dy=dy)

    if resting is None:
        cp.draw_left_far_arm(offhand_arm, stance, dx=dx, dy=dy)
    else:
        guard = (13, 19 + (dy if dy >= 0 else 0))
        if not offhand_near:
            resting.draw(offhand_arm, resting.far_side, guard)
        cp.draw_arm_to_hand(
            offhand_arm,
            (15 + dx, 17 + dy),
            guard,
            is_front=offhand_near,
            skin_tone="hi" if offhand_near else "mid",
            outline_sleeve=False,
        )
        if offhand_near:
            resting.draw(offhand_arm, resting.near_side, guard)

    if pose == 2:
        draw_slash_smear(
            main_arm,
            center_xy=(12, 18),
            rx=21,
            ry=20,
            start_deg=268,
            sweep_deg=-124,
            max_thickness=6.5,
            skin=main.skin,
            mode="active",
        )
        _draw_side_impact_burst(main_arm, (-1, 30), main.skin, active=True)
    elif pose == 3:
        draw_slash_smear(
            main_arm,
            center_xy=(12, 18),
            rx=20,
            ry=19,
            start_deg=256,
            sweep_deg=-96,
            max_thickness=4.0,
            skin=main.skin,
            mode="trail",
        )
        _draw_side_impact_burst(main_arm, (-1, 30), main.skin, active=False)

    cp.draw_arm_to_hand(
        main_arm,
        (dx + 15, 17 + dy),
        hand,
        is_front=not offhand_near,
        skin_tone="mid" if offhand_near else "hi",
        outline_sleeve=pose <= 3,
    )
    main(main_arm, *hand, angle)

    far_arm, near_arm = (main_arm, offhand_arm) if offhand_near else (offhand_arm, main_arm)
    c.composite_layer(far_arm.img)
    c.composite_layer(torso.img)
    if pose in (0, 1):
        cp.draw_head_left(c, dx=dx, dy=dy, hair_bounce=hair)
    c.composite_layer(near_arm.img)
    if pose not in (0, 1):
        cp.draw_head_left(c, dx=dx, dy=dy, hair_bounce=hair)

    return c.img.transpose(Image.Transpose.FLIP_LEFT_RIGHT) if direction == "right" else c.img


def make_overhead_slam_frame(direction: str, pose: int, main: BoundWeapon, offhand=None) -> Image.Image:
    """Render one frame of a heavy overhead downward slam for any injected 1H weapon."""
    if direction in ("left", "right"):
        return _render_side(direction, pose, main, offhand)
    if direction == "down":
        return _render_down(pose, main, offhand)
    return _render_up(pose, main, offhand)


OVERHEAD_SLAM_SPEC = MovesetSpec(
    name="overhead_slam",
    columns=6,
    requires_offhand=False,
    render_frame=make_overhead_slam_frame,
    preview_columns=range(6),
    animation_name="overhead_slam",
    fps=20.0,
    frame_durations=(1.5, 2.0, 1.5, 1.5, 1.5, 2.0),
)
