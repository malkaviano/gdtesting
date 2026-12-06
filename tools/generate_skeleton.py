"""Draw the skeleton warrior with a flared hand-axe (walk, chop with subtle blade arc, follow-through) at 64x64 resolution."""
import math
from pathlib import Path
from PIL import Image, ImageDraw
from symmetry import validate_mirrored_poses

ROOT = Path(__file__).resolve().parents[1]
INK = "#24222c"
BONE_SHD = "#9e9888"
BONE_MID = "#d4ceb8"
BONE_HI = "#f2eee0"
SOCKET = "#2a2736"
WOOD_SHD = "#5e3a24"
WOOD_MID = "#8c5938"
STEEL_SHD = "#6c7b96"
STEEL_MID = "#b8c7dc"
STEEL_HI = "#eef4ff"

DIRECTIONS = ("down", "left", "right", "up")


def _draw_subtle_blade_arc(
    img: Image.Image,
    pivot_x: float,
    pivot_y: float,
    blade_x: float,
    blade_y: float,
    sweep_deg: float,
    clockwise: bool,
) -> None:
    """Composite a 1 px low-opacity trail along the exact circular path swept by the axe head."""
    radius = math.hypot(blade_x - pivot_x, blade_y - pivot_y)
    if radius < 2.0:
        return

    overlay = Image.new("RGBA", img.size, (0, 0, 0, 0))
    od = ImageDraw.Draw(overlay)

    end_angle = math.atan2(blade_y - pivot_y, blade_x - pivot_x)
    # Trail sits immediately behind the blade head along its swing direction.
    direction_sign = 1.0 if clockwise else -1.0
    lead_rad = math.radians(6.0) * direction_sign
    sweep_rad = math.radians(sweep_deg) * direction_sign

    steps = 36
    for i in range(steps):
        t0 = i / steps
        t1 = (i + 1) / steps
        a0 = end_angle - lead_rad - sweep_rad * (1.0 - t0)
        a1 = end_angle - lead_rad - sweep_rad * (1.0 - t1)
        x0 = pivot_x + math.cos(a0) * radius
        y0 = pivot_y + math.sin(a0) * radius
        x1 = pivot_x + math.cos(a1) * radius
        y1 = pivot_y + math.sin(a1) * radius
        # Soft fade from 0 at tail up to ~125/255 (under 50% opacity) just behind the blade head.
        alpha = int(round(125.0 * (t1 ** 1.8)))
        if alpha > 2:
            od.line([(x0, y0), (x1, y1)], fill=(230, 240, 255, alpha), width=1)

    img.alpha_composite(overlay)


def _draw_axe(img: Image.Image, d: ImageDraw.ImageDraw, hx: int, hy: int, mode: str) -> None:
    """Draw a hand-axe with a flared bearded blade head and optional subtle chop trail on impact."""
    # (tip_dx, tip_dy, edge_side, dark, has_trail, sweep_deg, clockwise)
    specs = {
        "idle_down": (0.0, 9.0, 1.0, False, False, 0.0, False),
        "windup_down": (-4.0, -9.0, -1.0, False, False, 0.0, False),
        "chop_down": (8.0, 7.0, 1.0, False, True, 80.0, False),
        "follow_down": (6.0, 8.0, 1.0, False, False, 0.0, False),
        "idle_left": (-8.0, 3.0, -1.0, False, False, 0.0, False),
        "windup_left": (3.0, -10.0, -1.0, False, False, 0.0, False),
        "chop_left": (-11.0, 2.0, -1.0, False, True, 78.0, False),
        "follow_left": (-10.0, 5.0, -1.0, False, False, 0.0, False),
        "idle_up": (2.0, -8.0, 1.0, True, False, 0.0, False),
        "windup_up": (4.0, -11.0, -1.0, False, False, 0.0, False),
        "chop_up": (-3.0, -7.0, -1.0, False, True, 72.0, False),
        "follow_up": (-5.0, -10.0, -1.0, False, False, 0.0, False),
        "drop_down": (-8.0, 4.0, 1.0, False, False, 0.0, False),
        "drop_left": (-9.0, 3.0, -1.0, False, False, 0.0, False),
        "flat_ground": (-9.0, -2.0, 1.0, False, False, 0.0, False),
        "flat_left": (-9.0, -2.0, 1.0, False, False, 0.0, False),
    }

    tip_dx, tip_dy, edge_side, dark, has_trail, sweep_deg, clockwise = specs[mode]
    length = math.hypot(tip_dx, tip_dy)
    ux, uy = tip_dx / length, tip_dy / length
    nx, ny = -uy * edge_side, ux * edge_side

    def to_pt(s: float, w: float) -> tuple[int, int]:
        return (round(hx + ux * s + nx * w), round(hy + uy * s + ny * w))

    blade_center_s = length - 1.8
    blade_center_w = 4.8
    if has_trail:
        bx = hx + ux * blade_center_s + nx * blade_center_w
        by = hy + uy * blade_center_s + ny * blade_center_w
        _draw_subtle_blade_arc(img, hx, hy, bx, by, sweep_deg, clockwise)

    # Wooden shaft (+1 px longer than original, extending cleanly into socket cap).
    shaft_color = WOOD_SHD if dark else WOOD_MID
    d.line([to_pt(-1.0, 0.0), to_pt(length + 0.5, 0.0)], fill=INK, width=3)
    d.line([to_pt(0.0, 0.0), to_pt(length, 0.0)], fill=shaft_color, width=1)

    # Back poll & socket eye + flared bearded blade head.
    poll_poly = [
        to_pt(length - 2.6, -1.4),
        to_pt(length - 0.6, -1.4),
        to_pt(length - 0.6, 1.0),
        to_pt(length - 2.6, 1.0),
    ]
    blade_poly = [
        to_pt(length - 0.5, 0.6),
        to_pt(length + 1.1, 4.9),
        to_pt(length - 1.4, 5.9),
        to_pt(length - 4.3, 4.7),
        to_pt(length - 2.7, 0.7),
    ]

    mid_fill = STEEL_SHD if dark else STEEL_MID
    edge_fill = STEEL_MID if dark else STEEL_HI
    d.polygon(poll_poly, fill=STEEL_SHD, outline=INK)
    d.polygon(blade_poly, fill=mid_fill, outline=INK)
    d.line([to_pt(length - 0.9, 1.4), to_pt(length - 2.3, 1.6)], fill=STEEL_SHD)
    d.line([to_pt(length + 0.8, 4.6), to_pt(length - 1.4, 5.5), to_pt(length - 4.0, 4.4)], fill=edge_fill)


def _draw_dropped_bone(d: ImageDraw.ImageDraw, x0: float, y0: float, x1: float, y1: float, dark: bool = False) -> None:
    """Draw a loose femur/arm bone with outlined knobby ends."""
    fill = BONE_SHD if dark else BONE_MID
    p0 = (round(x0), round(y0))
    p1 = (round(x1), round(y1))
    d.line([p0, p1], fill=INK, width=4)
    for kx, ky in (p0, p1):
        d.ellipse((kx - 2, ky - 2, kx + 2, ky + 2), fill=fill, outline=INK)
    d.line([p0, p1], fill=fill, width=2)
    if not dark:
        mx = round((x0 + x1) * 0.5)
        my = round((y0 + y1) * 0.5)
        d.line([(p0[0], p0[1]), (mx, my)], fill=BONE_HI, width=1)


def _draw_dropped_skull(d: ImageDraw.ImageDraw, cx: int, cy: int, view: str, jaw_attached: bool = True) -> None:
    """Draw the skeleton skull in front, back, or left profile view with matching outer bounds."""
    if view == "left":
        d.ellipse((cx - 5, cy - 5, cx + 5, cy + 5), fill=BONE_MID, outline=INK)
        d.ellipse((cx - 3, cy - 4, cx + 3, cy - 1), fill=BONE_HI)
        if jaw_attached:
            d.rectangle((cx - 4, cy + 2, cx, cy + 5), fill=BONE_MID, outline=INK)
        d.rectangle((cx - 4, cy - 1, cx - 2, cy + 1), fill=SOCKET)
        return

    d.ellipse((cx - 5, cy - 5, cx + 5, cy + 5), fill=BONE_MID, outline=INK)
    d.ellipse((cx - 3, cy - 4, cx + 3, cy - 1), fill=BONE_HI)
    if view == "up":
        d.line([(cx - 3, cy + 3), (cx + 3, cy + 3)], fill=BONE_SHD, width=1)
        d.line([(cx - 2, cy + 4), (cx + 2, cy + 4)], fill=BONE_SHD, width=1)
    else:
        if jaw_attached:
            d.rectangle((cx - 3, cy + 2, cx + 2, cy + 5), fill=BONE_MID, outline=INK)
            for tx in (cx - 2, cx + 1):
                d.point((tx, cy + 4), fill=SOCKET)
        d.rectangle((cx - 4, cy - 1, cx - 3, cy + 1), fill=SOCKET)
        d.rectangle((cx + 2, cy - 1, cx + 3, cy + 1), fill=SOCKET)
        d.rectangle((cx - 1, cy + 1, cx, cy + 1), fill=SOCKET)


def _draw_crack_limb(
    d: ImageDraw.ImageDraw, x0: int, y0: int, mx: int, my: int, x1: int, y1: int, dark: bool = False
) -> None:
    """Draw a jointed skeletal limb buckling during the initial collapse."""
    fill = BONE_SHD if dark else BONE_MID
    d.line([(x0, y0), (mx, my), (x1, y1)], fill=INK, width=4)
    d.line([(x0, y0), (mx, my), (x1, y1)], fill=fill, width=2)


def _skeleton_death_frame(view: str, pose: int, include_skull: bool = True) -> Image.Image:
    """Draw death collapse frames (poses 7..11) crumbling into a permanent floor pile of bones."""
    if view == "up":
        skull_specs = {
            7: (32, 21, True),
            8: (32, 26, True),
            9: (33, 31, False),
            10: (32, 36, False),
            11: (33, 39, False),
        }
        img = _skeleton_death_frame("down", pose, include_skull=False).transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        cx, cy, jaw = skull_specs[pose]
        _draw_dropped_skull(ImageDraw.Draw(img), 63 - cx, cy, "up", jaw_attached=jaw)
        return img

    img = Image.new("RGBA", (64, 64))
    d = ImageDraw.Draw(img)
    side = view == "left"
    stage = pose - 7  # 0..4

    # Expanding shadow beneath crumbling bones.
    shadow_boxes = (
        (20, 43, 43, 48),
        (18, 43, 45, 48),
        (16, 42, 46, 49),
        (16, 42, 46, 49),
        (16, 42, 46, 49),
    )
    d.ellipse(shadow_boxes[stage], fill=(14, 18, 32, 92))

    if side:
        if pose == 7:
            # Stagger & crack: knees buckle, ribs hunch, skull tilts back with neck gap.
            _draw_crack_limb(d, 33, 38, 36, 42, 35, 46, dark=True)
            _draw_crack_limb(d, 30, 30, 27, 33, 25, 36, dark=True)
            d.rounded_rectangle((28, 29, 36, 37), radius=2, fill=BONE_MID, outline=INK)
            for ry in (31, 33, 35):
                d.line((29, ry, 34, ry), fill=SOCKET)
            d.rectangle((29, 38, 35, 41), fill=BONE_SHD, outline=INK)
            _draw_crack_limb(d, 30, 38, 27, 42, 29, 46)
            if include_skull:
                _draw_dropped_skull(d, 33, 21, "left", jaw_attached=True)
            _draw_crack_limb(d, 31, 30, 28, 34, 24, 36)
            _draw_axe(img, d, 24, 36, "idle_left")
        elif pose == 8:
            # Mid-air separation: limbs unhook outward, pelvis drops, skull splits cleanly upward.
            _draw_dropped_bone(d, 35, 41, 41, 45, dark=True)
            _draw_dropped_bone(d, 35, 34, 40, 38, dark=True)
            d.rounded_rectangle((28, 34, 36, 40), radius=2, fill=BONE_MID, outline=INK)
            for ry in (36, 38):
                d.line((29, ry, 34, ry), fill=SOCKET)
            d.rectangle((30, 41, 35, 44), fill=BONE_SHD, outline=INK)
            _draw_dropped_bone(d, 27, 42, 22, 45)
            if include_skull:
                _draw_dropped_skull(d, 32, 26, "left", jaw_attached=True)
            _draw_dropped_bone(d, 25, 35, 20, 39)
            _draw_axe(img, d, 26, 39, "drop_left")
        elif pose == 9:
            # Impact & high skull bounce: torso slaps dirt while skull & bone chip pop up.
            _draw_dropped_bone(d, 35, 42, 42, 45, dark=True)
            d.rounded_rectangle((27, 40, 36, 45), radius=2, fill=BONE_MID, outline=INK)
            for ry in (42, 43):
                d.line((28, ry, 35, ry), fill=SOCKET)
            _draw_dropped_bone(d, 24, 43, 30, 46)
            _draw_dropped_bone(d, 33, 44, 40, 46)
            _draw_axe(img, d, 24, 45, "flat_left")
            if include_skull:
                _draw_dropped_skull(d, 31, 31, "left", jaw_attached=False)
            d.rectangle((39, 35, 41, 37), fill=BONE_MID, outline=INK)
        elif pose == 10:
            # Settle: skull drops back down onto the ribs as bones settle into a tight heap.
            _draw_dropped_bone(d, 35, 43, 41, 46, dark=True)
            d.rounded_rectangle((27, 41, 36, 46), radius=2, fill=BONE_MID, outline=INK)
            for ry in (43, 44):
                d.line((28, ry, 35, ry), fill=SOCKET)
            _draw_dropped_bone(d, 24, 44, 31, 47)
            _draw_dropped_bone(d, 33, 45, 40, 47)
            _draw_axe(img, d, 23, 46, "flat_left")
            if include_skull:
                _draw_dropped_skull(d, 30, 36, "left", jaw_attached=False)
            d.rectangle((39, 41, 41, 43), fill=BONE_MID, outline=INK)
        else:
            # Pose 11: permanent floor bone pile with dropped hand-axe lying flat beside it.
            _draw_dropped_bone(d, 34, 42, 41, 45, dark=True)
            _draw_dropped_bone(d, 23, 42, 29, 45, dark=True)
            d.rounded_rectangle((27, 41, 36, 46), radius=2, fill=BONE_MID, outline=INK)
            for ry in (43, 44):
                d.line((28, ry, 35, ry), fill=SOCKET)
            _draw_dropped_bone(d, 25, 45, 32, 47)
            _draw_dropped_bone(d, 33, 45, 40, 47)
            _draw_axe(img, d, 22, 46, "flat_left")
            if include_skull:
                _draw_dropped_skull(d, 29, 39, "left", jaw_attached=False)
        return img

    if pose == 7:
        # Stagger & crack: bow-legged recoil, separated skull/collar, splayed arms.
        _draw_crack_limb(d, 28, 39, 25, 42, 26, 46)
        _draw_crack_limb(d, 35, 39, 38, 42, 37, 46)
        d.rounded_rectangle((27, 29, 36, 37), radius=2, fill=BONE_MID, outline=INK)
        for ry in (31, 33, 35):
            d.line((28, ry, 35, ry), fill=SOCKET)
        d.rectangle((28, 38, 35, 41), fill=BONE_SHD, outline=INK)
        _draw_crack_limb(d, 37, 30, 40, 33, 42, 36)
        _draw_crack_limb(d, 26, 30, 23, 33, 21, 36)
        _draw_axe(img, d, 21, 36, "idle_down")
        if include_skull:
            _draw_dropped_skull(d, 32, 21, "down", jaw_attached=True)
    elif pose == 8:
        # Mid-air separation: limbs scatter outward, ribcage falls, skull detaches mid-air.
        _draw_dropped_bone(d, 26, 41, 21, 45)
        _draw_dropped_bone(d, 37, 41, 42, 45)
        d.rounded_rectangle((27, 34, 36, 40), radius=2, fill=BONE_MID, outline=INK)
        for ry in (36, 38):
            d.line((28, ry, 35, ry), fill=SOCKET)
        d.rectangle((28, 41, 35, 44), fill=BONE_SHD, outline=INK)
        _draw_dropped_bone(d, 38, 35, 43, 39)
        _draw_dropped_bone(d, 25, 35, 20, 39)
        _draw_axe(img, d, 24, 40, "drop_down")
        if include_skull:
            _draw_dropped_skull(d, 32, 26, "down", jaw_attached=True)
    elif pose == 9:
        # Impact & high skull bounce: ribs hit ground, axe drops flat left, skull & chips pop up.
        _draw_dropped_bone(d, 22, 42, 28, 46, dark=True)
        _draw_dropped_bone(d, 35, 42, 41, 46, dark=True)
        d.rounded_rectangle((26, 40, 37, 45), radius=2, fill=BONE_MID, outline=INK)
        for ry in (42, 43):
            d.line((27, ry, 36, ry), fill=SOCKET)
        _draw_dropped_bone(d, 24, 44, 31, 46)
        _draw_dropped_bone(d, 33, 44, 40, 46)
        _draw_axe(img, d, 24, 45, "flat_ground")
        if include_skull:
            _draw_dropped_skull(d, 33, 31, "down", jaw_attached=False)
        d.rectangle((23, 36, 25, 38), fill=BONE_MID, outline=INK)
    elif pose == 10:
        # Settle: skull drops back down onto collapsed ribs and loose bones tuck inward.
        _draw_dropped_bone(d, 22, 42, 28, 46, dark=True)
        _draw_dropped_bone(d, 35, 42, 41, 46, dark=True)
        d.rounded_rectangle((26, 41, 37, 46), radius=2, fill=BONE_MID, outline=INK)
        for ry in (43, 44):
            d.line((27, ry, 36, ry), fill=SOCKET)
        _draw_dropped_bone(d, 24, 45, 31, 47)
        _draw_dropped_bone(d, 33, 45, 40, 47)
        _draw_axe(img, d, 23, 46, "flat_ground")
        if include_skull:
            _draw_dropped_skull(d, 32, 36, "down", jaw_attached=False)
        d.rectangle((39, 41, 41, 43), fill=BONE_MID, outline=INK)
    else:
        # Pose 11: resting pile of bones (dark back bones, low ribs, crossed femurs, flat axe, skull).
        _draw_dropped_bone(d, 22, 41, 28, 45, dark=True)
        _draw_dropped_bone(d, 35, 41, 41, 45, dark=True)
        d.rounded_rectangle((26, 41, 37, 46), radius=2, fill=BONE_MID, outline=INK)
        for ry in (43, 44):
            d.line((27, ry, 36, ry), fill=SOCKET)
        _draw_dropped_bone(d, 24, 45, 31, 47)
        _draw_dropped_bone(d, 32, 45, 40, 47)
        _draw_axe(img, d, 22, 46, "flat_ground")
        if include_skull:
            _draw_dropped_skull(d, 33, 39, "down", jaw_attached=False)
    return img


def skeleton_frame(view: str, pose: int) -> Image.Image:
    if view == "right":
        return skeleton_frame("left", pose).transpose(Image.Transpose.FLIP_LEFT_RIGHT)

    if pose >= 7:
        return _skeleton_death_frame(view, pose)

    img = Image.new("RGBA", (64, 64))
    d = ImageDraw.Draw(img)
    side = view == "left"
    back = view == "up"
    windup = pose == 4
    chop = pose == 5
    follow = pose == 6

    bob = (0, -1, 0, -1, -1, 1, 1)[pose]
    stride = (0, 2, 0, -2, -1, 2, 2)[pose]

    # Shadow anchored at y = 44..46 (symmetric around x = 31.5).
    d.ellipse((22, 43, 41, 48), fill=(14, 18, 32, 92))

    def bone_leg(x: int, top_y: int, foot_y: int, dark: bool = False) -> None:
        c = BONE_SHD if dark else BONE_MID
        d.line([(x, top_y), (x, foot_y)], fill=INK, width=4)
        d.line([(x, top_y), (x, foot_y - 1)], fill=c, width=2)
        d.rectangle((x - 2, foot_y - 2, x + 2, foot_y), fill=c, outline=INK)

    def bone_arm(x0: int, y0: int, x1: int, y1: int, dark: bool = False) -> None:
        c = BONE_SHD if dark else BONE_MID
        d.line([(x0, y0), (x1, y1)], fill=INK, width=4)
        d.line([(x0, y0), (x1, y1)], fill=c, width=2)

    if side:
        dx = 1 if windup else (-2 if (chop or follow) else 0)
        bone_leg(33 + stride + dx, 36 + bob, 45, dark=True)
        bone_arm(29 + dx, 29 + bob, 25 + dx, 35 + bob, dark=True)

        # Spine, ribs, and pelvis.
        d.rounded_rectangle((28 + dx, 27 + bob, 36 + dx, 36 + bob), radius=2, fill=BONE_MID, outline=INK)
        for ry in (29, 31, 33):
            d.line((29 + dx, ry + bob, 34 + dx, ry + bob), fill=SOCKET)
        d.rectangle((29 + dx, 36 + bob, 35 + dx, 39 + bob), fill=BONE_SHD, outline=INK)

        bone_leg(31 - stride + dx, 36 + bob, 46)

        # Skull.
        hx, hy = 31 + dx, 20 + bob
        d.ellipse((hx - 5, hy - 5, hx + 5, hy + 5), fill=BONE_MID, outline=INK)
        d.ellipse((hx - 3, hy - 4, hx + 3, hy - 1), fill=BONE_HI)
        d.rectangle((hx - 4, hy + 2, hx, hy + 5), fill=BONE_MID, outline=INK)
        d.rectangle((hx - 4, hy - 1, hx - 2, hy + 1), fill=SOCKET)

        # Axe arm.
        if windup:
            ax1, ay1, mode = 33 + dx, 23 + bob, "windup_left"
        elif chop:
            ax1, ay1, mode = 23 + dx, 31 + bob, "chop_left"
        elif follow:
            ax1, ay1, mode = 23 + dx, 33 + bob, "follow_left"
        else:
            ax1, ay1, mode = 27 + dx, 34 + bob, "idle_left"
        bone_arm(31 + dx, 28 + bob, ax1, ay1)
        _draw_axe(img, d, ax1, ay1, mode)
    else:
        bone_leg(28, 36 + bob, 46 - max(0, stride), dark=back)
        bone_leg(35, 36 + bob, 46 - max(0, -stride), dark=not back and stride > 0)

        # Ribcage and pelvis symmetric around x = 31.5.
        d.rounded_rectangle((27, 27 + bob, 36, 36 + bob), radius=2, fill=BONE_MID, outline=INK)
        for ry in (29, 31, 33):
            d.line((28, ry + bob, 35, ry + bob), fill=SOCKET)
        d.rectangle((28, 36 + bob, 35, 39 + bob), fill=BONE_SHD, outline=INK)

        # Off-hand arm mirrored across x = 31.5 (compensating Pillow even-width bias).
        if back:
            bone_arm(25, 28 + bob, 22, 35 + bob, dark=True)
        else:
            bone_arm(37, 28 + bob, 40, 35 + bob)

        # Axe arm + weapon.
        if back:
            if windup:
                hx_arm, hy_arm, mirror_mode, mirror_y = 39, 23 + bob, "windup_down", 23 + bob
                bone_arm(37, 28 + bob, hx_arm, hy_arm)
            elif chop:
                hx_arm, hy_arm, mirror_mode, mirror_y = 33, 25 + bob, "chop_up", None
                bone_arm(37, 28 + bob, hx_arm, hy_arm)
            elif follow:
                hx_arm, hy_arm, mirror_mode, mirror_y = 32, 23 + bob, "follow_up", None
                bone_arm(37, 28 + bob, hx_arm, hy_arm)
            else:
                hx_arm, hy_arm, mirror_mode, mirror_y = 39, 34 + bob, "idle_down", 34 + bob
                bone_arm(37, 28 + bob, hx_arm, hy_arm)

            if mirror_y is not None:
                axe_layer = Image.new("RGBA", (64, 64))
                ad = ImageDraw.Draw(axe_layer)
                _draw_axe(axe_layer, ad, 63 - hx_arm, mirror_y, mirror_mode)
                axe_layer = axe_layer.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
                img.alpha_composite(axe_layer)
            else:
                _draw_axe(img, d, hx_arm, hy_arm, mirror_mode)
        else:
            if windup:
                hx_arm, hy_arm, mode = 24, 23 + bob, "windup_down"
            elif chop:
                hx_arm, hy_arm, mode = 30, 34 + bob, "chop_down"
            elif follow:
                hx_arm, hy_arm, mode = 31, 35 + bob, "follow_down"
            else:
                hx_arm, hy_arm, mode = 24, 34 + bob, "idle_down"
            bone_arm(26, 28 + bob, hx_arm, hy_arm)
            _draw_axe(img, d, hx_arm, hy_arm, mode)

        # Skull symmetric around x = 31.5.
        d.ellipse((26, 15 + bob, 37, 26 + bob), fill=BONE_MID, outline=INK)
        d.ellipse((28, 16 + bob, 35, 20 + bob), fill=BONE_HI)
        if back:
            d.rectangle((31, 23 + bob, 32, 26 + bob), fill=BONE_SHD)
        else:
            d.rectangle((29, 23 + bob, 34, 27 + bob), fill=BONE_MID, outline=INK)
            d.rectangle((28, 20 + bob, 29, 22 + bob), fill=SOCKET)
            d.rectangle((34, 20 + bob, 35, 22 + bob), fill=SOCKET)
            d.rectangle((31, 22 + bob, 32, 22 + bob), fill=SOCKET)
            for tx in (30, 33):
                d.point((tx, 25 + bob), fill=SOCKET)

    return img


def write_sprite_frames_tres(path: Path) -> None:
    """Write Godot 4 SpriteFrames resource matching skeleton_64x64.png while preserving existing UIDs."""
    lines = [
        '[gd_resource type="SpriteFrames" format=3 uid="uid://cj1yxtx5xg80a"]',
        "",
        '[ext_resource type="Texture2D" uid="uid://b1yc2f7f5jfk1" path="res://assets/sprites/skeleton_64x64.png" id="1_atlas"]',
        "",
    ]
    for row, direction in enumerate(DIRECTIONS):
        for col in range(12):
            lines.extend([
                f'[sub_resource type="AtlasTexture" id="AtlasTexture_{direction}_{col}"]',
                'atlas = ExtResource("1_atlas")',
                f"region = Rect2({col * 64}, {row * 64}, 64, 64)",
                "",
            ])

    animations = []
    for direction in DIRECTIONS:
        animations.append(
            "{\n"
            f'"frames": [{{\n"duration": 1.0,\n"texture": SubResource("AtlasTexture_{direction}_0")\n}}],\n'
            '"loop": 1,\n'
            f'"name": &"idle_{direction}",\n'
            '"speed": 5.0\n'
            "}"
        )
        walk_frames = ", ".join(
            f'{{\n"duration": 1.0,\n"texture": SubResource("AtlasTexture_{direction}_{col}")\n}}'
            for col in range(4)
        )
        animations.append(
            "{\n"
            f'"frames": [{walk_frames}],\n'
            '"loop": 1,\n'
            f'"name": &"walk_{direction}",\n'
            '"speed": 8.0\n'
            "}"
        )
        attack_specs = ((4, 2.2), (5, 1.6), (6, 1.6), (0, 1.6))
        attack_frames = ", ".join(
            f'{{\n"duration": {dur},\n"texture": SubResource("AtlasTexture_{direction}_{col}")\n}}'
            for col, dur in attack_specs
        )
        animations.append(
            "{\n"
            f'"frames": [{attack_frames}],\n'
            '"loop": 0,\n'
            f'"name": &"attack_{direction}",\n'
            '"speed": 10.0\n'
            "}"
        )
        death_specs = ((7, 1.0), (8, 1.0), (9, 1.1), (10, 1.1), (11, 1.0))
        death_frames = ", ".join(
            f'{{\n"duration": {dur},\n"texture": SubResource("AtlasTexture_{direction}_{col}")\n}}'
            for col, dur in death_specs
        )
        animations.append(
            "{\n"
            f'"frames": [{death_frames}],\n'
            '"loop": 0,\n'
            f'"name": &"death_{direction}",\n'
            '"speed": 10.0\n'
            "}"
        )

    lines.append("[resource]")
    lines.append(f"animations = [{', '.join(animations)}]")
    lines.append("")
    path.write_text("\n".join(lines), encoding="utf-8")


if __name__ == "__main__":
    atlas = Image.new("RGBA", (12 * 64, 4 * 64))
    for row, view in enumerate(DIRECTIONS):
        for pose in range(12):
            atlas.paste(skeleton_frame(view, pose), (pose * 64, row * 64))
    validate_mirrored_poses(
        atlas,
        64,
        64,
        allow_mirrored_du_x=True,
        exact_du_y_cols=[0, 1, 2, 3, 4, 7, 8, 9, 10, 11],
    )
    atlas.save(ROOT / "assets/sprites/skeleton_64x64.png")
    write_sprite_frames_tres(ROOT / "assets/sprites/skeleton_frames.tres")
