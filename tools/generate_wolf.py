"""Draw the grey wolf's trot, crouch windup, pounce-bite, and sideways collapse death poses at 48x48 resolution."""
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
BLOOD_DARK = "#591822"
BLOOD_MID = "#8c2832"

DIRECTIONS = ("down", "left", "right", "up")


def _wolf_death_frame(view: str, pose: int) -> Image.Image:
    if view == "up":
        img = _wolf_death_frame("down", pose).transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        d = ImageDraw.Draw(img)
        if pose == 6:
            d.ellipse((16, 19, 31, 33), fill=FUR, outline=INK)
            d.ellipse((19, 21, 28, 29), fill=LIGHT)
            d.ellipse((18, 17, 30, 26), fill=FUR, outline=INK)
            d.polygon([(22, 27), (23, 21), (24, 21), (25, 27), (24, 33), (23, 33)], fill=DEEP, outline=INK)
        elif pose == 7:
            d.ellipse((16, 22, 32, 34), fill=FUR, outline=INK)
            d.ellipse((19, 24, 28, 31), fill=LIGHT)
            d.ellipse((20, 23, 32, 33), fill=FUR, outline=INK)
            d.polygon([(18, 26), (13, 29), (19, 30)], fill=DEEP, outline=INK)
        else:
            dy = pose - 8
            # Repaint over flipped down belly & snout so up view shows clean dorsal fur, ear, and tail.
            d.ellipse((13, 25 + dy, 35, 36 + dy), fill=FUR, outline=INK)
            d.ellipse((16, 26 + dy, 30, 33 + dy), fill=LIGHT)
            d.ellipse((24, 27 + dy, 37, 38 + dy), fill=FUR, outline=INK)
            d.polygon([(25, 27 + dy), (24, 29 + dy), (30, 29 + dy)], fill=DEEP, outline=INK)
            d.polygon([(15, 30 + dy), (8, 32 + dy), (14, 34 + dy)], fill=DEEP, outline=INK)
        return img

    image = Image.new("RGBA", (48, 48))
    d = ImageDraw.Draw(image)
    side = view == "left"

    def sprawled_leg(x0: int, y0: int, x1: int, y1: int, dark: bool = False) -> None:
        fill = DEEP if dark else FUR
        d.line([(x0, y0), (x1, y1)], fill=INK, width=4)
        d.line([(x0, y0), (x1, y1)], fill=fill, width=2)
        d.rectangle((x1 - 1, y1 - 1, x1 + 2, y1 + 1), fill=BELLY if not dark else DEEP, outline=INK)

    if side:
        if pose == 6:
            # Forelegs buckle, head dips sharply downward, tail drops.
            d.ellipse((9, 33, 39, 39), fill=(27, 23, 36, 92))
            d.ellipse((13, 35, 21, 38), fill=BLOOD_DARK)
            sprawled_leg(32, 27, 33, 36, dark=True)
            sprawled_leg(18, 29, 15, 37, dark=True)
            d.polygon([(33, 24), (42, 24), (43, 27), (35, 29)], fill=FUR, outline=INK)
            d.ellipse((14, 20, 36, 32), fill=FUR, outline=INK)
            d.polygon([(16, 25), (22, 24), (24, 30), (16, 30)], fill=BELLY)
            sprawled_leg(30, 28, 31, 37)
            sprawled_leg(20, 29, 22, 37)
            hx, hy = 13, 24
            d.polygon([(hx + 2, hy - 4), (hx + 7, hy - 8), (hx + 7, hy - 2)], fill=FUR, outline=INK)
            d.ellipse((hx - 5, hy - 5, hx + 6, hy + 5), fill=FUR, outline=INK)
            d.polygon([(hx - 9, hy + 2), (hx - 2, hy - 1), (hx - 2, hy + 4), (hx - 8, hy + 5)], fill=LIGHT, outline=INK)
            d.point((hx - 2, hy - 1), fill=EYE)
        elif pose == 7:
            # Wolf pitches nose-down & rolls sideways; snout nears dirt, pale belly rolls into view.
            d.ellipse((8, 33, 40, 39), fill=(27, 23, 36, 92))
            d.ellipse((11, 34, 24, 38), fill=BLOOD_DARK)
            sprawled_leg(33, 29, 37, 36, dark=True)
            sprawled_leg(19, 31, 14, 37, dark=True)
            d.polygon([(34, 27), (43, 28), (43, 31), (35, 31)], fill=FUR, outline=INK)
            d.ellipse((14, 23, 37, 34), fill=FUR, outline=INK)
            d.ellipse((18, 27, 30, 33), fill=BELLY)
            sprawled_leg(31, 30, 30, 38)
            sprawled_leg(22, 31, 20, 38)
            hx, hy = 12, 29
            d.polygon([(hx + 2, hy - 4), (hx + 8, hy - 6), (hx + 7, hy)], fill=FUR, outline=INK)
            d.ellipse((hx - 5, hy - 5, hx + 6, hy + 5), fill=FUR, outline=INK)
            d.polygon([(hx - 9, hy + 3), (hx - 2, hy), (hx - 2, hy + 5), (hx - 7, hy + 6)], fill=LIGHT, outline=INK)
            d.line((hx - 2, hy - 1, hx, hy - 1), fill=INK)
        else:
            # Poses 8..10: wolf lies sprawled on its side with head nose-down, limp paws, subtle blood.
            dy = pose - 8
            d.ellipse((6, 33, 43, 40), fill=(27, 23, 36, 84))
            d.ellipse((10, 34, 26, 39), fill=BLOOD_DARK)
            d.ellipse((13, 35, 22, 38), fill=BLOOD_MID)
            d.polygon([(35, 28 + dy), (44, 30 + dy), (43, 34 + dy), (34, 32 + dy)], fill=FUR, outline=INK)
            d.line((39, 31 + dy, 43, 32 + dy), fill=BELLY)
            sprawled_leg(32, 28 + dy, 38, 35 + dy, dark=True)
            sprawled_leg(21, 29 + dy, 17, 36 + dy, dark=True)
            d.ellipse((14, 24 + dy, 37, 35 + dy), fill=FUR, outline=INK)
            d.ellipse((18, 29 + dy, 32, 34 + dy), fill=BELLY)
            d.ellipse((20, 25 + dy, 31, 29 + dy), fill=LIGHT)
            sprawled_leg(31, 31 + dy, 33, 37 + dy)
            sprawled_leg(22, 32 + dy, 23, 38 + dy)
            hx, hy = 12, 31 + dy
            d.polygon([(hx + 2, hy - 4), (hx + 8, hy - 5), (hx + 7, hy)], fill=FUR, outline=INK)
            d.ellipse((hx - 5, hy - 5, hx + 6, hy + 4), fill=FUR, outline=INK)
            d.polygon([(hx - 9, hy + 2), (hx - 2, hy + 1), (hx - 2, hy + 6), (hx - 8, hy + 6)], fill=LIGHT, outline=INK)
            d.point((hx - 8, hy + 5), fill=INK)
            d.line((hx - 2, hy - 1, hx, hy - 1), fill=INK)
        return image

    # Down view: head drops down/sideways as body flops onto its side over a blood spot.
    if pose == 6:
        d.ellipse((14, 33, 34, 39), fill=(27, 23, 36, 92))
        d.ellipse((19, 35, 29, 38), fill=BLOOD_DARK)
        sprawled_leg(19, 29, 17, 37)
        sprawled_leg(28, 29, 30, 37)
        d.ellipse((16, 19, 31, 33), fill=FUR, outline=INK)
        d.ellipse((19, 22, 28, 31), fill=BELLY)
        hy = 20
        d.polygon([(18, hy - 2), (14, hy - 7), (22, hy - 4)], fill=FUR, outline=INK)
        d.polygon([(29, hy - 2), (33, hy - 7), (25, hy - 4)], fill=FUR, outline=INK)
        d.ellipse((17, hy - 5, 30, hy + 5), fill=FUR, outline=INK)
        d.point((20, hy - 1), fill=EYE)
        d.point((27, hy - 1), fill=EYE)
        d.polygon([(20, hy + 1), (27, hy + 1), (26, hy + 6), (21, hy + 6)], fill=LIGHT, outline=INK)
        d.rectangle((22, hy + 4, 25, hy + 5), fill=INK)
    elif pose == 7:
        d.ellipse((13, 33, 36, 39), fill=(27, 23, 36, 92))
        d.ellipse((16, 34, 29, 38), fill=BLOOD_DARK)
        sprawled_leg(29, 30, 33, 37, dark=True)
        sprawled_leg(21, 30, 17, 37)
        d.ellipse((15, 22, 32, 34), fill=FUR, outline=INK)
        d.ellipse((17, 25, 27, 32), fill=BELLY)
        hx, hy = 20, 26
        d.polygon([(hx - 3, hy - 2), (hx - 7, hy - 6), (hx, hy - 4)], fill=FUR, outline=INK)
        d.polygon([(hx + 4, hy - 2), (hx + 8, hy - 6), (hx + 6, hy - 1)], fill=FUR, outline=INK)
        d.ellipse((hx - 6, hy - 5, hx + 6, hy + 5), fill=FUR, outline=INK)
        d.polygon([(hx - 5, hy + 1), (hx + 2, hy + 1), (hx + 1, hy + 6), (hx - 4, hy + 6)], fill=LIGHT, outline=INK)
        d.rectangle((hx - 3, hy + 4, hx, hy + 5), fill=INK)
        d.line((hx - 3, hy - 1, hx - 1, hy - 1), fill=INK)
    else:
        dy = pose - 8
        d.ellipse((9, 33, 39, 40), fill=(27, 23, 36, 84))
        d.ellipse((12, 34, 29, 39), fill=BLOOD_DARK)
        d.ellipse((15, 35, 24, 38), fill=BLOOD_MID)
        d.polygon([(31, 29 + dy), (39, 31 + dy), (38, 34 + dy), (30, 33 + dy)], fill=DEEP, outline=INK)
        sprawled_leg(29, 30 + dy, 34, 36 + dy, dark=True)
        sprawled_leg(23, 31 + dy, 27, 37 + dy)
        sprawled_leg(19, 31 + dy, 15, 37 + dy)
        d.ellipse((13, 25 + dy, 35, 36 + dy), fill=FUR, outline=INK)
        d.ellipse((16, 29 + dy, 28, 35 + dy), fill=BELLY)
        hx, hy = 17, 31 + dy
        d.polygon([(hx + 1, hy - 4), (hx + 6, hy - 6), (hx + 6, hy - 1)], fill=FUR, outline=INK)
        d.ellipse((hx - 6, hy - 5, hx + 6, hy + 4), fill=FUR, outline=INK)
        d.polygon([(hx - 7, hy + 1), (hx, hy + 1), (hx, hy + 6), (hx - 6, hy + 6)], fill=LIGHT, outline=INK)
        d.rectangle((hx - 6, hy + 4, hx - 4, hy + 5), fill=INK)
        d.line((hx - 3, hy - 1, hx - 1, hy - 1), fill=INK)

    return image


def wolf_frame(view: str, pose: int) -> Image.Image:
    if view == "right":
        return wolf_frame("left", pose).transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    if pose >= 6:
        return _wolf_death_frame(view, pose)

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
        for col in range(11):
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
        death_specs = ((6, 1.0), (7, 1.0), (8, 1.1), (9, 1.1), (10, 1.0))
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
    atlas = Image.new("RGBA", (11 * 48, 4 * 48))
    for row, view in enumerate(DIRECTIONS):
        for pose in range(11):
            atlas.paste(wolf_frame(view, pose), (pose * 48, row * 48))
    validate_mirrored_poses(atlas.crop((0, 0, 6 * 48, 4 * 48)), 48, 48, require_uniform_y_across_all_views=True)
    validate_mirrored_poses(atlas, 48, 48, allow_mirrored_du_x=True)
    atlas.save(ROOT / "assets/sprites/wolf_48x48.png")
    write_sprite_frames_tres(ROOT / "assets/sprites/wolf_frames.tres")
