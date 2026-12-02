"""Draw the skeleton warrior with a small hand-axe (walk and chop) at 64x64 resolution."""
from pathlib import Path
from PIL import Image, ImageDraw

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


def _draw_axe(d: ImageDraw.ImageDraw, hx: int, hy: int, mode: str) -> None:
    """Draw a compact hand-axe anchored at hand coordinates (hx, hy)."""
    if mode == "idle_down":
        d.line([(hx, hy), (hx, hy + 8)], fill=WOOD_MID, width=2)
        d.polygon([(hx - 4, hy + 6), (hx + 1, hy + 5), (hx + 1, hy + 9), (hx - 4, hy + 10)], fill=STEEL_MID, outline=INK)
        d.line((hx - 4, hy + 6, hx - 4, hy + 9), fill=STEEL_HI)
    elif mode == "windup_down":
        d.line([(hx, hy), (hx - 3, hy - 8)], fill=WOOD_MID, width=2)
        d.polygon([(hx - 7, hy - 10), (hx - 2, hy - 9), (hx - 2, hy - 5), (hx - 7, hy - 6)], fill=STEEL_MID, outline=INK)
        d.line((hx - 7, hy - 10, hx - 7, hy - 6), fill=STEEL_HI)
    elif mode == "chop_down":
        d.line([(hx, hy), (hx + 7, hy + 6)], fill=WOOD_MID, width=2)
        d.polygon([(hx + 6, hy + 2), (hx + 11, hy + 6), (hx + 7, hy + 10), (hx + 4, hy + 6)], fill=STEEL_MID, outline=INK)
        d.arc((hx - 8, hy - 4, hx + 14, hy + 14), 10, 120, fill=STEEL_HI, width=2)
    elif mode == "idle_left":
        d.line([(hx, hy), (hx - 7, hy + 3)], fill=WOOD_MID, width=2)
        d.polygon([(hx - 9, hy), (hx - 5, hy + 1), (hx - 6, hy + 6), (hx - 10, hy + 5)], fill=STEEL_MID, outline=INK)
        d.line((hx - 10, hy + 1, hx - 10, hy + 5), fill=STEEL_HI)
    elif mode == "windup_left":
        d.line([(hx, hy), (hx + 3, hy - 9)], fill=WOOD_MID, width=2)
        d.polygon([(hx - 1, hy - 11), (hx + 4, hy - 10), (hx + 4, hy - 6), (hx - 1, hy - 7)], fill=STEEL_MID, outline=INK)
        d.line((hx - 1, hy - 11, hx - 1, hy - 7), fill=STEEL_HI)
    elif mode == "chop_left":
        d.line([(hx, hy), (hx - 10, hy + 2)], fill=WOOD_MID, width=2)
        d.polygon([(hx - 13, hy - 2), (hx - 8, hy), (hx - 9, hy + 6), (hx - 14, hy + 4)], fill=STEEL_MID, outline=INK)
        d.arc((hx - 16, hy - 9, hx - 1, hy + 10), 115, 245, fill=STEEL_HI, width=2)
    elif mode == "idle_up":
        d.line([(hx, hy), (hx + 2, hy - 7)], fill=WOOD_SHD, width=2)
        d.polygon([(hx + 1, hy - 9), (hx + 6, hy - 8), (hx + 6, hy - 4), (hx + 1, hy - 5)], fill=STEEL_SHD, outline=INK)
    elif mode == "windup_up":
        d.line([(hx, hy), (hx + 4, hy - 10)], fill=WOOD_MID, width=2)
        d.polygon([(hx + 2, hy - 12), (hx + 7, hy - 11), (hx + 7, hy - 7), (hx + 2, hy - 8)], fill=STEEL_MID, outline=INK)
    elif mode == "chop_up":
        d.line([(hx, hy), (hx - 3, hy - 11)], fill=WOOD_MID, width=2)
        d.polygon([(hx - 6, hy - 13), (hx - 1, hy - 12), (hx - 2, hy - 8), (hx - 7, hy - 9)], fill=STEEL_HI, outline=INK)
        d.arc((hx - 10, hy - 16, hx + 10, hy - 2), 205, 335, fill=STEEL_HI, width=2)


def skeleton_frame(view: str, pose: int) -> Image.Image:
    if view == "right":
        return skeleton_frame("left", pose).transpose(Image.Transpose.FLIP_LEFT_RIGHT)

    img = Image.new("RGBA", (64, 64))
    d = ImageDraw.Draw(img)
    side = view == "left"
    back = view == "up"
    windup = pose == 4
    chop = pose == 5

    bob = (0, -1, 0, -1, -1, 1)[pose]
    stride = (0, 2, 0, -2, -1, 2)[pose]

    # Shadow anchored at y = 44..46.
    d.ellipse((22, 43, 42, 48), fill=(14, 18, 32, 92))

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
        dx = 1 if windup else (-2 if chop else 0)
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
        ax1, ay1 = (33 + dx, 23 + bob) if windup else ((23 + dx, 31 + bob) if chop else (27 + dx, 34 + bob))
        bone_arm(31 + dx, 28 + bob, ax1, ay1)
        _draw_axe(d, ax1, ay1, "windup_left" if windup else ("chop_left" if chop else "idle_left"))
    else:
        bone_leg(28, 36 + bob, 46 - max(0, stride), dark=back)
        bone_leg(36, 36 + bob, 46 - max(0, -stride), dark=not back and stride > 0)

        # Ribcage and pelvis.
        d.rounded_rectangle((27, 27 + bob, 37, 36 + bob), radius=2, fill=BONE_MID, outline=INK)
        for ry in (29, 31, 33):
            d.line((28, ry + bob, 36, ry + bob), fill=SOCKET)
        d.rectangle((28, 36 + bob, 36, 39 + bob), fill=BONE_SHD, outline=INK)

        # Off-hand arm.
        if back:
            bone_arm(26, 28 + bob, 24, 34 + bob, dark=True)
        else:
            bone_arm(38, 28 + bob, 40, 35 + bob)

        # Axe arm + weapon.
        if back:
            hx_arm, hy_arm = (39, 23 + bob) if windup else ((35, 22 + bob) if chop else (39, 31 + bob))
            bone_arm(37, 28 + bob, hx_arm, hy_arm)
            _draw_axe(d, hx_arm, hy_arm, "windup_up" if windup else ("chop_up" if chop else "idle_up"))
        else:
            hx_arm, hy_arm = (24, 23 + bob) if windup else ((30, 34 + bob) if chop else (24, 34 + bob))
            bone_arm(26, 28 + bob, hx_arm, hy_arm)
            _draw_axe(d, hx_arm, hy_arm, "windup_down" if windup else ("chop_down" if chop else "idle_down"))

        # Skull.
        d.ellipse((26, 15 + bob, 38, 26 + bob), fill=BONE_MID, outline=INK)
        d.ellipse((28, 16 + bob, 36, 20 + bob), fill=BONE_HI)
        if back:
            d.line((32, 23 + bob, 32, 26 + bob), fill=BONE_SHD)
        else:
            d.rectangle((29, 23 + bob, 35, 27 + bob), fill=BONE_MID, outline=INK)
            d.rectangle((28, 20 + bob, 30, 22 + bob), fill=SOCKET)
            d.rectangle((34, 20 + bob, 36, 22 + bob), fill=SOCKET)
            d.point((32, 22 + bob), fill=SOCKET)
            for tx in (30, 32, 34):
                d.point((tx, 25 + bob), fill=SOCKET)

    return img


def write_sprite_frames_tres(path: Path) -> None:
    """Write Godot 4 SpriteFrames resource matching skeleton_64x64.png."""
    lines = [
        '[gd_resource type="SpriteFrames" format=3]',
        "",
        '[ext_resource type="Texture2D" path="res://assets/sprites/skeleton_64x64.png" id="1_atlas"]',
        "",
    ]
    for row, direction in enumerate(DIRECTIONS):
        for col in range(6):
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
        attack_specs = ((4, 2.5), (5, 2.0), (0, 2.5))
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
    atlas = Image.new("RGBA", (6 * 64, 4 * 64))
    for row, view in enumerate(DIRECTIONS):
        for pose in range(6):
            atlas.paste(skeleton_frame(view, pose), (pose * 64, row * 64))
    atlas.save(ROOT / "assets/sprites/skeleton_64x64.png")
    write_sprite_frames_tres(ROOT / "assets/sprites/skeleton_frames.tres")
