"""Draw the grey wolf's trot, crouch windup, and pounce-bite poses at 48x48 resolution."""
from pathlib import Path
from PIL import Image, ImageDraw
from symmetry import validate_mirrored_poses

ROOT = Path(__file__).resolve().parents[1]
INK = "#26232c"
DEEP = "#484d59"
FUR = "#6f7785"
LIGHT = "#9ca5b3"
BELLY = "#cdd2db"
EAR_INNER = "#8a686d"
EYE = "#e9b949"
FANG = "#f5f1e6"

DIRECTIONS = ("down", "left", "right", "up")


def wolf_frame(view: str, pose: int) -> Image.Image:
    if view == "right":
        return wolf_frame("left", pose).transpose(Image.Transpose.FLIP_LEFT_RIGHT)

    image = Image.new("RGBA", (48, 48))
    d = ImageDraw.Draw(image)
    side = view == "left"
    back = view == "up"
    crouch = pose == 4
    pounce = pose == 5

    bob = (0, -1, 0, -1, 2, -2)[pose]
    stride = (0, 2, 0, -2, 0, 0)[pose]
    lunge_x = 2 if (side and crouch) else (-3 if (side and pounce) else 0)

    # Ground shadow anchored around foot baseline y = 37 (symmetric around x = 23.5).
    if side:
        d.ellipse((9 + lunge_x, 33, 38 + lunge_x, 39), fill=(27, 23, 36, 92))
    else:
        d.ellipse((15, 33, 32, 39), fill=(27, 23, 36, 92))

    def leg(x: int, top_y: int, foot_y: int, dark: bool = False) -> None:
        fill = DEEP if dark else FUR
        d.rectangle((x - 1, top_y, x + 1, foot_y - 1), fill=fill, outline=INK)
        d.rectangle((x - 2, foot_y - 2, x + 2, foot_y), fill=BELLY if not dark else DEEP, outline=INK)

    if side:
        # Far-side legs behind body.
        hind_x = 32 + lunge_x + (3 if pounce else 0)
        front_x = 17 + lunge_x - (3 if pounce else 0)
        leg(hind_x - stride, 26 + bob, 35 if not pounce else 32, dark=True)
        leg(front_x + stride, 25 + bob, 35 if not pounce else 31, dark=True)

        # Bushy tail.
        tail_y = 22 + bob + (1 if crouch else (-1 if pounce else 0))
        d.polygon(
            [
                (33 + lunge_x, tail_y),
                (42 + lunge_x, tail_y - 3),
                (44 + lunge_x, tail_y),
                (40 + lunge_x, tail_y + 3),
                (34 + lunge_x, tail_y + 3),
            ],
            fill=FUR,
            outline=INK,
        )
        d.line((39 + lunge_x, tail_y - 1, 42 + lunge_x, tail_y), fill=BELLY)

        # Lean wolf torso and pale chest ruff.
        d.ellipse((14 + lunge_x, 18 + bob, 36 + lunge_x, 30 + bob), fill=FUR, outline=INK)
        d.polygon(
            [
                (17 + lunge_x, 19 + bob),
                (25 + lunge_x, 18 + bob),
                (32 + lunge_x, 20 + bob),
                (27 + lunge_x, 22 + bob),
                (20 + lunge_x, 22 + bob),
            ],
            fill=LIGHT,
        )
        d.polygon(
            [
                (15 + lunge_x, 23 + bob),
                (20 + lunge_x, 22 + bob),
                (22 + lunge_x, 28 + bob),
                (16 + lunge_x, 29 + bob),
            ],
            fill=BELLY,
        )

        # Near-side legs.
        leg(31 + lunge_x + stride + (3 if pounce else 0), 27 + bob, 37 if not pounce else 34)
        leg(18 + lunge_x - stride - (4 if pounce else 0), 26 + bob, 37 if not pounce else 32)

        # Head, pointed ears, snout, and bite jaws.
        hx = 13 + lunge_x
        hy = 18 + bob + (2 if crouch else 0)
        d.polygon([(hx + 1, hy - 6), (hx + 4, hy - 12), (hx + 6, hy - 4)], fill=FUR, outline=INK)
        d.polygon([(hx - 2, hy - 5), (hx + 1, hy - 11), (hx + 3, hy - 4)], fill=LIGHT, outline=INK)
        d.point((hx + 1, hy - 8), fill=EAR_INNER)
        d.ellipse((hx - 5, hy - 5, hx + 6, hy + 5), fill=FUR, outline=INK)

        if pounce:
            # Open upper & lower jaws with exposed white fangs.
            d.polygon([(hx - 10, hy - 3), (hx - 3, hy - 3), (hx - 3, hy), (hx - 9, hy - 1)], fill=LIGHT, outline=INK)
            d.polygon([(hx - 9, hy + 2), (hx - 3, hy + 1), (hx - 3, hy + 4), (hx - 8, hy + 4)], fill=DEEP, outline=INK)
            d.point((hx - 8, hy), fill=FANG)
            d.point((hx - 6, hy), fill=FANG)
            d.point((hx - 7, hy + 2), fill=FANG)
            # Crisp bite snap arcs ahead of the snout.
            d.line([(hx - 12, hy - 4), (hx - 10, hy - 1)], fill=FANG)
            d.line([(hx - 12, hy + 5), (hx - 10, hy + 2)], fill=FANG)
        else:
            d.polygon([(hx - 10, hy - 1), (hx - 3, hy - 2), (hx - 3, hy + 3), (hx - 9, hy + 3)], fill=LIGHT, outline=INK)
            d.point((hx - 10, hy), fill=INK)

        d.point((hx - 2, hy - 2), fill=EYE)
        d.point((hx - 1, hy - 2), fill=INK)
    else:
        # Lean torso for front (down) and back (up) views, symmetric around x = 23.5.
        tx0, tx1 = 16, 31
        ty0, ty1 = 16 + bob, 31 + bob
        d.ellipse((tx0, ty0, tx1, ty1), fill=FUR, outline=INK)
        d.ellipse((19, ty0 + 2, 28, ty1 - 3), fill=LIGHT if back else BELLY)

        # Hind/front paws matching side-view grounded and airborne baselines.
        if back:
            leg(20, 27 + bob, 34 if pounce else 37 - max(0, stride))
            leg(27, 27 + bob, 34 if pounce else 37 - max(0, -stride))
        else:
            leg(19, 26 + bob, 32 if pounce else 35 - max(0, -stride), dark=True)
            leg(28, 26 + bob, 32 if pounce else 35 - max(0, stride), dark=True)
            leg(20, 27 + bob, 34 if pounce else 37 - max(0, stride))
            leg(27, 27 + bob, 34 if pounce else 37 - max(0, -stride))

        # Unified head height across front and back so ear tips align vertically across all views.
        hy = 15 + bob + (2 if crouch else 0)
        # Symmetric pointed wolf ears around x = 23.5.
        d.polygon([(18, hy - 2), (16, hy - 9), (22, hy - 4)], fill=FUR, outline=INK)
        d.polygon([(29, hy - 2), (31, hy - 9), (25, hy - 4)], fill=FUR, outline=INK)
        if not back:
            d.point((18, hy - 6), fill=EAR_INNER)
            d.point((29, hy - 6), fill=EAR_INNER)

        # Head.
        d.ellipse((17, hy - 5, 30, hy + 5), fill=FUR, outline=INK)

        if back:
            # Prominent bushy tail centered on x = 23.5 over the haunches.
            d.polygon(
                [
                    (22, 25 + bob),
                    (23, 19 + bob),
                    (24, 19 + bob),
                    (25, 25 + bob),
                    (24, 31 + bob),
                    (23, 31 + bob),
                ],
                fill=DEEP,
                outline=INK,
            )
            d.point((23, 21 + bob), fill=BELLY)
            d.point((24, 21 + bob), fill=BELLY)
            if pounce:
                d.line([(19, hy - 8), (21, hy - 6)], fill=FANG)
                d.line([(28, hy - 8), (26, hy - 6)], fill=FANG)
        else:
            # Cheek tufts and amber eyes.
            d.line((18, hy + 1, 20, hy + 3), fill=BELLY)
            d.line((29, hy + 1, 27, hy + 3), fill=BELLY)
            d.point((20, hy - 1), fill=EYE)
            d.point((27, hy - 1), fill=EYE)
            # Tapered snout.
            d.polygon([(20, hy + 1), (27, hy + 1), (26, hy + 6), (21, hy + 6)], fill=LIGHT, outline=INK)
            d.rectangle((22, hy + 4, 25, hy + 5), fill=INK)
            if pounce:
                d.point((21, hy + 6), fill=FANG)
                d.point((26, hy + 6), fill=FANG)
                d.line([(19, hy + 7), (21, hy + 10)], fill=FANG)
                d.line([(28, hy + 7), (26, hy + 10)], fill=FANG)

    return image


def write_sprite_frames_tres(path: Path) -> None:
    """Write Godot 4 SpriteFrames resource matching wolf_48x48.png."""
    lines = [
        '[gd_resource type="SpriteFrames" format=3 uid="uid://bb00hh0sy3yjh"]',
        "",
        '[ext_resource type="Texture2D" uid="uid://df5uc7b6mo37m" path="res://assets/sprites/wolf_48x48.png" id="1_atlas"]',
        "",
    ]
    for row, direction in enumerate(DIRECTIONS):
        for col in range(6):
            lines.extend([
                f'[sub_resource type="AtlasTexture" id="AtlasTexture_{direction}_{col}"]',
                'atlas = ExtResource("1_atlas")',
                f"region = Rect2({col * 48}, {row * 48}, 48, 48)",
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
            '"speed": 10.0\n'
            "}"
        )
        attack_specs = ((4, 2.4), (5, 1.8), (0, 3.8))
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
    atlas = Image.new("RGBA", (6 * 48, 4 * 48))
    for row, view in enumerate(DIRECTIONS):
        for pose in range(6):
            atlas.paste(wolf_frame(view, pose), (pose * 48, row * 48))
    validate_mirrored_poses(atlas, 48, 48, require_uniform_y_across_all_views=True)
    atlas.save(ROOT / "assets/sprites/wolf_48x48.png")
    write_sprite_frames_tres(ROOT / "assets/sprites/wolf_frames.tres")
