"""Draw the brown bear's four walking, raised-paw, swiping, and sideways collapse death poses at native resolution."""
from pathlib import Path
from PIL import Image, ImageDraw
from symmetry import validate_mirrored_poses

ROOT = Path(__file__).resolve().parents[1]
INK = "#36252c"
DEEP = "#533538"
FUR = "#81503d"
LIGHT = "#ad704d"
GOLD = "#d29666"
SNOUT = "#c99268"
CLAW = "#e9d4a1"
BLOOD_DARK = "#591822"
BLOOD_MID = "#8c2832"


def _bear_death_frame(view, pose):
    if view == "up":
        img = _bear_death_frame("down", pose).transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        d = ImageDraw.Draw(img)
        if pose == 6:
            d.ellipse((15, 19, 48, 45), fill=FUR, outline=INK)
            d.ellipse((20, 21, 42, 36), fill=LIGHT)
            d.ellipse((20, 22, 43, 37), fill=FUR, outline=INK)
            d.ellipse((19, 27, 45, 44), fill=FUR, outline=INK)
            d.ellipse((29, 36, 35, 42), fill=DEEP, outline=INK)
        elif pose == 7:
            d.ellipse((14, 24, 50, 46), fill=FUR, outline=INK)
            d.ellipse((20, 26, 44, 39), fill=LIGHT)
            d.ellipse((32, 31, 50, 46), fill=FUR, outline=INK)
            d.ellipse((36, 39, 47, 46), fill=DEEP, outline=INK)
            d.ellipse((17, 36, 23, 42), fill=DEEP, outline=INK)
        else:
            dy = pose - 8
            d.ellipse((12, 28 + dy, 51, 47 + dy), fill=FUR, outline=INK)
            d.ellipse((18, 30 + dy, 43, 41 + dy), fill=LIGHT)
            # Cleanly paint back of fallen bear head + dark ear over flipped snout area.
            d.ellipse((37, 34 + dy, 54, 49 + dy), fill=FUR, outline=INK)
            d.ellipse((39, 32 + dy, 46, 39 + dy), fill=DEEP, outline=INK)
            d.ellipse((14, 34 + dy, 20, 40 + dy), fill=DEEP, outline=INK)
        return img

    image = Image.new("RGBA", (64, 64))
    d = ImageDraw.Draw(image)
    side = view == "left"

    def oval(box, color, outline=None):
        d.ellipse(box, fill=color, outline=outline)

    def limp_paw(x, y, dark=False):
        oval((x - 4, y - 4, x + 4, y + 3), DEEP if dark else FUR, INK)
        for toe in (-2, 1):
            d.point((x + toe, y + 2), fill=CLAW if not dark else DEEP)

    if side:
        if pose == 6:
            # Front weight gives way, broad head dips downward.
            oval((9, 44, 56, 51), (27, 23, 36, 92))
            oval((14, 46, 26, 50), BLOOD_DARK)
            limp_paw(42, 45, True)
            limp_paw(20, 46, True)
            oval((14, 21, 54, 45), FUR, INK)
            oval((12, 18, 39, 43), FUR, INK)
            d.polygon([(16, 24), (24, 19), (35, 22), (28, 24)], fill=LIGHT)
            oval((48, 26, 55, 33), FUR, INK)
            limp_paw(45, 48)
            limp_paw(22, 49)
            hx, hy = 15, 34
            oval((hx - 9, hy - 7, hx + 8, hy + 7), FUR, INK)
            oval((hx - 1, hy - 10, hx + 5, hy - 5), LIGHT, INK)
            oval((hx - 12, hy + 2, hx - 2, hy + 8), SNOUT, INK)
            d.rectangle((hx - 12, hy + 4, hx - 10, hy + 5), fill=INK)
            d.line((hx - 7, hy - 2, hx - 4, hy - 2), fill=INK)
        elif pose == 7:
            # Bear tips forward & sideways; snout dips near dirt, rear paws lift off floor.
            oval((8, 44, 57, 52), (27, 23, 36, 90))
            oval((11, 45, 29, 51), BLOOD_DARK)
            limp_paw(44, 42, True)
            oval((13, 25, 53, 47), FUR, INK)
            oval((14, 27, 41, 45), LIGHT)
            d.polygon([(29, 37), (38, 41), (48, 36), (45, 44), (33, 45)], fill=DEEP)
            oval((48, 30, 55, 37), FUR, INK)
            limp_paw(41, 49)
            limp_paw(24, 49)
            hx, hy = 14, 39
            oval((hx - 9, hy - 7, hx + 8, hy + 6), FUR, INK)
            oval((hx, hy - 9, hx + 5, hy - 4), LIGHT, INK)
            oval((hx - 12, hy + 2, hx - 2, hy + 8), SNOUT, INK)
            d.rectangle((hx - 12, hy + 5, hx - 10, hy + 6), fill=INK)
            d.line((hx - 6, hy - 2, hx - 4, hy - 2), fill=INK)
        else:
            # Poses 8..10: heavy bear sprawled on its side/belly with snout nose-down & blood pool.
            dy = pose - 8
            oval((6, 44, 58, 54), (27, 23, 36, 84))
            oval((10, 45, 33, 52 + (1 if pose >= 9 else 0)), BLOOD_DARK)
            oval((14, 47, 26, 51), BLOOD_MID)
            limp_paw(46, 44 + dy, True)
            limp_paw(22, 46 + dy, True)
            oval((49, 33 + dy, 56, 40 + dy), FUR, INK)
            oval((14, 28 + dy, 54, 48 + dy), FUR, INK)
            oval((20, 30 + dy, 43, 38 + dy), LIGHT)
            d.polygon([(26, 39 + dy), (37, 42 + dy), (48, 39 + dy), (44, 46 + dy), (29, 46 + dy)], fill=DEEP)
            limp_paw(41, 48 + dy)
            limp_paw(25, 49 + dy)
            hx, hy = 14, 41 + dy
            oval((hx - 9, hy - 7, hx + 8, hy + 6), FUR, INK)
            oval((hx + 1, hy - 8, hx + 6, hy - 3), LIGHT, INK)
            oval((hx - 12, hy + 2, hx - 2, hy + 8), SNOUT, INK)
            d.rectangle((hx - 12, hy + 5, hx - 10, hy + 6), fill=INK)
            d.line((hx - 6, hy - 2, hx - 3, hy - 2), fill=INK)
        return image

    # Down view: head drops down/sideways as broad torso collapses sideways.
    if pose == 6:
        oval((14, 44, 50, 51), (27, 23, 36, 92))
        oval((24, 46, 40, 50), BLOOD_DARK)
        d.rectangle((18, 39, 25, 49), fill=FUR, outline=INK)
        d.rectangle((38, 39, 45, 49), fill=FUR, outline=INK)
        oval((15, 19, 48, 45), FUR, INK)
        oval((20, 21, 43, 37), LIGHT)
        limp_paw(22, 49)
        limp_paw(41, 49)
        hy = 32
        for x in (23, 40):
            oval((x - 4, hy - 9, x + 3, hy - 2), LIGHT, INK)
        oval((19, hy - 6, 44, hy + 10), FUR, INK)
        oval((25, hy + 3, 38, hy + 11), SNOUT, INK)
        d.polygon([(28, hy + 5), (35, hy + 5), (32, hy + 8), (30, hy + 8)], fill=INK)
        d.line((24, hy, 26, hy + 1), fill=INK)
        d.line((37, hy + 1, 39, hy), fill=INK)
    elif pose == 7:
        oval((12, 44, 52, 52), (27, 23, 36, 90))
        oval((16, 45, 36, 51), BLOOD_DARK)
        oval((13, 24, 49, 46), FUR, INK)
        oval((17, 27, 36, 42), LIGHT)
        limp_paw(29, 49, True)
        limp_paw(43, 48, True)
        limp_paw(20, 49)
        hx, hy = 22, 37
        oval((hx - 3, hy - 9, hx + 3, hy - 3), LIGHT, INK)
        oval((hx + 7, hy - 8, hx + 13, hy - 2), LIGHT, INK)
        oval((hx - 9, hy - 6, hx + 10, hy + 8), FUR, INK)
        oval((hx - 6, hy + 2, hx + 5, hy + 9), SNOUT, INK)
        d.polygon([(hx - 3, hy + 4), (hx + 2, hy + 4), (hx, hy + 7), (hx - 2, hy + 7)], fill=INK)
        d.line((hx - 5, hy, hx - 3, hy), fill=INK)
    else:
        dy = pose - 8
        oval((10, 44, 54, 54), (27, 23, 36, 84))
        oval((14, 45, 39, 52 + (1 if pose >= 9 else 0)), BLOOD_DARK)
        oval((18, 47, 31, 51), BLOOD_MID)
        limp_paw(46, 45 + dy, True)
        oval((12, 28 + dy, 51, 47 + dy), FUR, INK)
        oval((17, 32 + dy, 38, 43 + dy), LIGHT)
        d.polygon([(26, 41 + dy), (36, 43 + dy), (47, 40 + dy), (44, 46 + dy), (29, 46 + dy)], fill=DEEP)
        limp_paw(38, 48 + dy)
        limp_paw(25, 49 + dy)
        hx, hy = 18, 40 + dy
        oval((hx + 2, hy - 8, hx + 8, hy - 2), LIGHT, INK)
        oval((hx - 9, hy - 6, hx + 8, hy + 7), FUR, INK)
        oval((hx - 9, hy + 2, hx + 1, hy + 9), SNOUT, INK)
        d.polygon([(hx - 7, hy + 4), (hx - 2, hy + 4), (hx - 4, hy + 7), (hx - 6, hy + 7)], fill=INK)
        d.line((hx - 5, hy - 1, hx - 2, hy - 1), fill=INK)

    return image


def bear_frame(view, pose):
    if view == "right":
        return bear_frame("left", pose).transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    if pose >= 6:
        return _bear_death_frame(view, pose)
    image = Image.new("RGBA", (64, 64))
    d = ImageDraw.Draw(image)
    side = view == "left"
    back = view == "up"
    lifted = pose == 4
    strike = pose == 5
    bob = (0, -1, 0, -1, -3, 1)[pose]
    stride = (0, 2, 0, -2, 0, 0)[pose]
    d.ellipse((9 if side else 15, 44, 56 if side else 48, 51), fill=(27, 23, 36, 92))

    def oval(box, color, outline=None):
        d.ellipse(box, fill=color, outline=outline)

    def paw(x, y, dark=False):
        oval((x-4, y-8, x+4, y), DEEP if dark else FUR, INK)
        d.line((x-3, y-1, x+2, y-1), fill=INK)
        if not dark:
            for toe in (-2, 1):
                d.point((x+toe, y-1), fill=CLAW)

    # Hind legs sit behind the belly. Alternating planted feet carry the weight.
    paw(42 if side else 22, 46 - (stride if side else max(0, -stride)), True)
    if not (back and (lifted or strike)):
        paw(21 if side else 41, (45 + stride) if side else (45 - max(0, stride)), True)
    if side:
        oval((14, 17+bob, 54, 43+bob), FUR, INK)
        oval((12, 13+bob, 39, 41+bob), FUR, INK)
        d.polygon([(15, 23+bob), (20, 17+bob), (30, 15+bob), (37, 20+bob),
                   (29, 19+bob), (25, 22+bob), (25, 20+bob)], fill=LIGHT)
        d.polygon([(32, 34+bob), (39, 37+bob), (49, 32+bob), (46, 39+bob),
                   (36, 41+bob), (28, 37+bob)], fill=DEEP)
        d.line([(34, 22+bob), (38, 21+bob), (42, 23+bob)], fill=LIGHT)
        d.line([(31, 25+bob), (34, 24+bob)], fill=LIGHT)
        oval((48, 22+bob, 55, 29+bob), FUR, INK)
        paw(45+stride, 49)
        if not (lifted or strike):
            paw(22-stride, 49)
        hx, hy = (16 if not strike else 13), 29+bob
        oval((hx-9, hy-8, hx+9, hy+7), FUR, INK)
        oval((hx-1, hy-12, hx+5, hy-6), LIGHT, INK)
        oval((hx+1, hy-10, hx+4, hy-7), DEEP)
        d.line((hx-7, hy-4, hx-3, hy-5), fill=LIGHT)
        d.line((hx-7, hy-2, hx-5, hy-2), fill=GOLD)
        d.point((hx-6, hy-2), fill=INK)
        oval((hx-13, hy, hx-3, hy+6), SNOUT, INK)
        d.rectangle((hx-13, hy+1, hx-11, hy+2), fill=INK)
        if lifted or strike:
            paw(14 if lifted else 7, 32 if lifted else 42)
    else:
        if back and (lifted or strike):
            paw(46 if lifted else 39, 26 if lifted else 18)
        oval((15, 13+bob, 48, 44+bob), FUR, INK)
        oval((20, 15+bob, 43, 35+bob), LIGHT)
        paw(22, 49 - max(0, stride))
        if back or not (lifted or strike):
            paw(41, 49 - max(0, -stride))
        hy = (23 if back else 27) + bob
        for x in (24, 40):
            oval((x-4, hy-10, x+3, hy-3), LIGHT, INK)
            oval((x-2, hy-8, x+1, hy-4), DEEP)
        oval((19, hy-6, 44, hy+10), FUR, INK)
        if back:
            oval((17, 20+bob, 47, 43+bob), FUR, INK)
            d.arc((20, 22+bob, 42, 39+bob), 200, 305, fill=LIGHT, width=2)
            oval((29, 35+bob, 35, 41+bob), DEEP, INK)
        else:
            d.polygon([(17, 33+bob), (22, 38+bob), (26, 37+bob), (29, 41+bob),
                       (32, 39+bob), (34, 42+bob), (42, 37+bob), (39, 43+bob),
                       (26, 44+bob), (20, 40+bob)], fill=DEEP)
            for x in (24, 37):
                d.line((x, hy, x+2, hy+1), fill=GOLD)
                d.line((x, hy+2, x+2, hy+2), fill=INK)
                d.point((x, hy+2), fill=CLAW)
            oval((25, hy+3, 38, hy+11), SNOUT, INK)
            d.polygon([(28, hy+4), (35, hy+4), (32, hy+7), (30, hy+7)], fill=INK)
            d.point((31, hy+9), fill=DEEP)
        if not back and (lifted or strike):
            paw(46 if lifted else 39, 32 if lifted else 52)
    if strike:
        # Three tapered ivory claw marks extend the paw silhouette for the contact pose.
        for i in range(3):
            if side:
                points = [(10+i*2, 34), (3+i*2, 40), (2+i*2, 44)]
            elif back:
                points = [(40+i*2, 18), (37+i*2, 11), (34+i*2, 9)]
            else:
                points = [(44+i*2, 42), (40+i*2, 50), (36+i*2, 54)]
            d.line(points, fill=CLAW)
    return image


DIRECTIONS = ("down", "left", "right", "up")


def write_sprite_frames_tres(path: Path) -> None:
    """Write Godot 4 SpriteFrames resource matching brown_bear_64x64.png."""
    lines = [
        '[gd_resource type="SpriteFrames" format=3 uid="uid://cchl5cshouhob"]',
        "",
        '[ext_resource type="Texture2D" uid="uid://busjf6jkxbjo2" path="res://assets/sprites/brown_bear_64x64.png" id="1_atlas"]',
        "",
    ]
    for row, direction in enumerate(DIRECTIONS):
        for col in range(11):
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
            '"speed": 7.0\n'
            "}"
        )
        attack_specs = ((4, 4.0), (5, 1.7), (0, 5.3))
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
        death_specs = ((6, 1.1), (7, 1.1), (8, 1.2), (9, 1.2), (10, 1.0))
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
    atlas = Image.new("RGBA", (11 * 64, 4 * 64))
    for row, view in enumerate(DIRECTIONS):
        for pose in range(11):
            atlas.paste(bear_frame(view, pose), (pose * 64, row * 64))
    validate_mirrored_poses(atlas, 64, 64, allow_mirrored_du_x=True, exact_du_y_cols=[0, 1, 2, 3, 4, 6, 7, 8, 9, 10])
    atlas.save(ROOT / "assets/sprites/brown_bear_64x64.png")
    write_sprite_frames_tres(ROOT / "assets/sprites/brown_bear_frames.tres")
