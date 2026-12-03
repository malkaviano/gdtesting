"""Seven poses for a main-hand sword swipe followed by an off-hand thrown release."""

from PIL import Image

from canvas import Canvas
import character_parts as cp
from moveset_rig import BoundWeapon, MovesetSpec
from weapons import draw_slash_smear

# 0: windup, 1: sword swipe active, 2: swipe trail + throw chamber,
# 3: throw release (empty throwing hand + release snap), 4: throw follow-through,
# 5: belt redraw, 6: guard recovery.
_STANCES = ("windup", "lunge", "follow", "lunge", "follow", 0, 0)


def _draw_release_snap(c: Canvas, origin: tuple[int, int], direction: str, offhand: BoundWeapon, fade: bool = False):
    """Draw directional air-snap streaks showing the thrown weapon leaving the open hand."""
    ux, uy = {"left": (-1, 0), "right": (1, 0), "down": (0, 1), "up": (0, -1)}[direction]
    ox, oy = origin
    if fade:
        for i in range(2, 5):
            c.blend_p(ox + ux * i, oy + uy * i, offhand.skin["slash_ghost"])
        return

    c.p(ox + ux * 2, oy + uy * 2, offhand.skin["slash_hi"])
    c.p(ox + ux * 3, oy + uy * 3, offhand.skin["slash_hi"])
    c.blend_p(ox + ux * 4, oy + uy * 4, offhand.skin["slash_mid"])
    c.blend_p(ox + ux * 5, oy + uy * 5, offhand.skin["slash_tail"])
    # Tight perpendicular flare right ahead of the fingertips
    px, py = (-uy, ux)
    c.blend_p(ox + ux * 2 + px, oy + uy * 2 + py, offhand.skin["slash_mid"])
    c.blend_p(ox + ux * 2 - px, oy + uy * 2 - py, offhand.skin["slash_mid"])


def _draw_arm(layer: Canvas, shoulder, hand, weapon: BoundWeapon | None, angle: str | None, near: bool):
    cp.draw_arm_to_hand(layer, shoulder, hand, is_front=near, skin_tone="hi" if near else "mid")
    if weapon is not None and angle is not None:
        weapon(layer, hand[0], hand[1], angle)


def _render_down(pose: int, main: BoundWeapon, offhand: BoundWeapon) -> Image.Image:
    c = Canvas()
    stance = _STANCES[pose]
    dx = (-1, 1, 1, 1, 0, 0, 0)[pose]
    dy = (-1, 2, 2, 1, 1, 0, 0)[pose]
    cp.draw_shadow(c, dx=dx, wide=2 if pose in (1, 2, 3) else (1 if pose in (0, 4) else 0))
    cp.draw_legs_down(c, stance, dx=dx)
    cp.draw_torso_down(c, dx=dx, dy=dy, hip_shift=1 if pose in (1, 2) else (-1 if pose == 0 else 0))

    # Off-hand (character's left = viewer-right) kept laterally clear of the leg silhouette
    off_shoulder = (dx + 22, 17 + dy)
    if pose == 0:
        _draw_arm(c, off_shoulder, (24, 19), offhand, offhand.guarded.front, near=True)
    elif pose == 1:
        _draw_arm(c, off_shoulder, (25, 17), offhand, "up_right", near=True)
    elif pose == 2:
        _draw_arm(c, off_shoulder, (26, 15), offhand, "up_right", near=True)
    elif pose == 3:
        _draw_arm(c, off_shoulder, (24, 23), None, None, near=True)
        _draw_release_snap(c, (24, 23), "down", offhand)
    elif pose == 4:
        _draw_arm(c, off_shoulder, (23, 24), None, None, near=True)
        _draw_release_snap(c, (23, 24), "down", offhand, fade=True)
    elif pose == 5:
        _draw_arm(c, off_shoulder, (23, 21), offhand, "down_right", near=True)
    else:
        _draw_arm(c, off_shoulder, (22, 21), offhand, offhand.guarded.front, near=True)

    if pose == 1:
        draw_slash_smear(c, (17, 21), rx=22, ry=18, start_deg=178, sweep_deg=-175, max_thickness=6.5, skin=main.skin, mode="active")
    elif pose == 2:
        draw_slash_smear(c, (17, 21), rx=21, ry=17, start_deg=170, sweep_deg=-124, max_thickness=4.0, skin=main.skin, mode="trail")

    main_hand, main_angle = (
        ((dx + 6, 13), "up_left"),
        ((dx + 20, 22), "right"),
        ((11, 23), "down"),
        ((9, 22), "down_left"),
        ((9, 22), "down_left"),
        ((8, 21), "down_left"),
        ((8, 20), "down_left"),
    )[pose]
    _draw_arm(c, (dx + 9, 17 + dy), main_hand, main, main_angle, near=True)
    cp.draw_head_down(c, dx=dx, dy=dy, hair_bounce=-1 if pose == 0 else (1 if pose in (1, 3) else 0))
    return c.img


def _render_up(pose: int, main: BoundWeapon, offhand: BoundWeapon) -> Image.Image:
    c = Canvas()
    stance = _STANCES[pose]
    dx = (1, -1, -1, -1, 0, 0, 0)[pose]
    dy = (1, -2, -2, -1, -1, 0, 0)[pose]
    cp.draw_shadow(c, dx=dx, wide=2 if pose in (1, 2, 3) else (1 if pose in (0, 4) else 0))

    if pose == 1:
        draw_slash_smear(c, (14, 13), rx=23, ry=18, start_deg=352, sweep_deg=-168, max_thickness=6.5, skin=main.skin, mode="active")
    elif pose == 2:
        draw_slash_smear(c, (14, 13), rx=21, ry=17, start_deg=345, sweep_deg=-124, max_thickness=4.0, skin=main.skin, mode="trail")

    main_hand, main_angle = (
        ((dx + 25, 16), "up_right"),
        ((dx + 7, 13), "left"),
        ((24, 19), "right"),
        ((23, 21), "down_right"),
        ((23, 21), "down_right"),
        ((22, 20), "down_right"),
        ((22, 20), "down_right"),
    )[pose]
    _draw_arm(c, (dx + 21, 17 + dy), main_hand, main, main_angle, near=False)

    # Extend the off-hand wide left so the chamber & release hand clear the hair silhouette cleanly.
    off_shoulder = (dx + 9, 17 + dy)
    if pose == 0:
        _draw_arm(c, off_shoulder, (7, 19), offhand, offhand.guarded.back, near=False)
    elif pose == 1:
        _draw_arm(c, off_shoulder, (6, 17), offhand, "up_left", near=False)
    elif pose == 2:
        _draw_arm(c, off_shoulder, (6, 13), offhand, "up_left", near=False)
    elif pose == 3:
        _draw_arm(c, off_shoulder, (8, 8), None, None, near=False)
        _draw_release_snap(c, (8, 8), "up", offhand)
    elif pose == 4:
        _draw_arm(c, off_shoulder, (7, 11), None, None, near=False)
        _draw_release_snap(c, (7, 11), "up", offhand, fade=True)
    elif pose == 5:
        _draw_arm(c, off_shoulder, (8, 20), offhand, "up_left", near=False)
    else:
        _draw_arm(c, off_shoulder, (8, 20), offhand, offhand.guarded.back, near=False)

    cp.draw_legs_up(c, stance, dx=dx)
    cp.draw_torso_up(c, dx=dx, dy=dy)
    if pose in (1, 2):
        cp.draw_up_right_shoulder_raised(c, dx=dx, dy=dy)
    cp.draw_head_up(c, dx=dx, dy=dy, hair_bounce=1 if pose == 0 else (-1 if pose in (1, 3) else 0))
    return c.img


def _render_side(direction: str, pose: int, main: BoundWeapon, offhand: BoundWeapon) -> Image.Image:
    """Author in left-facing coordinates, respecting arm depth before horizontal mirror for right."""
    stance = _STANCES[pose]
    dx = (1, -3, -2, -2, -1, 0, 0)[pose]
    dy = (0, 1, 1, 0, 0, 0, 0)[pose]
    hair = (1, -1, -1, 0, 0, 0, 0)[pose]

    main_hand, main_angle = (
        ((21, 14), "up_right"),
        ((6, 21), "down_left"),
        ((10, 22), "shallow_down_left"),
        ((14, 21), "shallow_down_left"),
        ((14, 21), "shallow_down_left"),
        ((13, 21), "shallow_down_left"),
        ((12, 20), "shallow_down_left"),
    )[pose]

    c, sword_arm, offhand_arm, torso = Canvas(), Canvas(), Canvas(), Canvas()
    offhand_near = direction == "left"
    cp.draw_shadow(c, dx=dx, wide=2 if pose in (1, 2, 3) else (1 if pose in (0, 4) else 0))
    cp.draw_legs_left(torso, stance, dx=dx)
    cp.draw_torso_left(torso, dx=dx, dy=dy)

    off_shoulder = (15 + dx, 17 + dy)
    if pose == 0:
        side_view = offhand.guarded.near_side if offhand_near else offhand.guarded.far_side
        _draw_arm(offhand_arm, off_shoulder, (13, 20), offhand, side_view, near=offhand_near)
    elif pose == 1:
        _draw_arm(offhand_arm, off_shoulder, (19, 17), offhand, "up_right", near=offhand_near)
    elif pose == 2:
        # Coil back-right behind torso so the weapon clearly chambers without overlapping the neck.
        _draw_arm(offhand_arm, off_shoulder, (20, 15), offhand, "up_right", near=offhand_near)
    elif pose == 3:
        _draw_arm(offhand_arm, off_shoulder, (6, 18), None, None, near=offhand_near)
        _draw_release_snap(offhand_arm, (6, 18), "left", offhand)
    elif pose == 4:
        _draw_arm(offhand_arm, off_shoulder, (7, 19), None, None, near=offhand_near)
        _draw_release_snap(offhand_arm, (7, 19), "left", offhand, fade=True)
    elif pose == 5:
        _draw_arm(offhand_arm, off_shoulder, (14, 21), offhand, "shallow_down_left", near=offhand_near)
    else:
        side_view = offhand.guarded.near_side if offhand_near else offhand.guarded.far_side
        _draw_arm(offhand_arm, off_shoulder, (13, 20), offhand, side_view, near=offhand_near)

    if pose == 1:
        draw_slash_smear(sword_arm, center_xy=(11, 20), rx=21, ry=19, start_deg=252, sweep_deg=-118, max_thickness=6.5, skin=main.skin, mode="active")
    elif pose == 2:
        draw_slash_smear(sword_arm, center_xy=(11, 20), rx=20, ry=18, start_deg=248, sweep_deg=-96, max_thickness=4.0, skin=main.skin, mode="trail")

    sword_shoulder = (dx + (14 if pose in (1, 2) else 15), 17 + dy)
    cp.draw_arm_to_hand(sword_arm, sword_shoulder, main_hand, is_front=not offhand_near, skin_tone="mid" if offhand_near else "hi", outline_sleeve=pose <= 2)
    main(sword_arm, *main_hand, main_angle)

    far_arm, near_arm = (sword_arm, offhand_arm) if offhand_near else (offhand_arm, sword_arm)
    c.composite_layer(far_arm.img)
    c.composite_layer(torso.img)
    if pose == 0:
        cp.draw_head_left(c, dx=dx, dy=dy, hair_bounce=hair)
    c.composite_layer(near_arm.img)
    if pose != 0:
        cp.draw_head_left(c, dx=dx, dy=dy, hair_bounce=hair)

    return c.img.transpose(Image.Transpose.FLIP_LEFT_RIGHT) if direction == "right" else c.img


def make_swipe_throw_frame(direction: str, pose: int, main: BoundWeapon, offhand: BoundWeapon) -> Image.Image:
    """Render one frame of the sword-swipe + offhand-throw moveset for any injected weapon pair."""
    if direction in ("left", "right"):
        return _render_side(direction, pose, main, offhand)
    if direction == "down":
        return _render_down(pose, main, offhand)
    return _render_up(pose, main, offhand)


SWIPE_THROW_SPEC = MovesetSpec(
    name="swipe_throw",
    columns=7,
    requires_offhand=True,
    render_frame=make_swipe_throw_frame,
    preview_columns=range(7),
    animation_name="swipe_throw",
    fps=20.0,
    frame_durations=(1.5, 1.5, 1.5, 1.5, 1.5, 1.25, 1.25),
)
