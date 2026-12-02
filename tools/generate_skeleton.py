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


def skeleton_frame(view: str, pose: int) -> Image.Image:
    if view == "right":
        return skeleton_frame("left", pose).transpose(Image.Transpose.FLIP_LEFT_RIGHT)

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
        for col in range(7):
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

    lines.append("[resource]")
    lines.append(f"animations = [{', '.join(animations)}]")
    lines.append("")
    path.write_text("\n".join(lines), encoding="utf-8")


if __name__ == "__main__":
    atlas = Image.new("RGBA", (7 * 64, 4 * 64))
    for row, view in enumerate(DIRECTIONS):
        for pose in range(7):
            atlas.paste(skeleton_frame(view, pose), (pose * 64, row * 64))
    validate_mirrored_poses(atlas, 64, 64, allow_mirrored_du_x=True, exact_du_y_cols=range(5))
    atlas.save(ROOT / "assets/sprites/skeleton_64x64.png")
    write_sprite_frames_tres(ROOT / "assets/sprites/skeleton_frames.tres")
