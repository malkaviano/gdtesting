"""Draw the shambling zombie (arms-forward walk, grab & head-bob bite) at 48x48 resolution."""
from pathlib import Path
from PIL import Image, ImageDraw
from symmetry import validate_mirrored_poses

ROOT = Path(__file__).resolve().parents[1]
INK = "#1d221c"
SKIN_SHD = "#5e7255"
SKIN_MID = "#7f9670"
SKIN_HI = "#9eb58a"
CLOTH_DEEP = "#2b2f3d"
CLOTH_MID = "#3f4659"
CLOTH_SHD = "#2f3545"
PANT = "#282c38"
BOOT = "#231e24"
EYE = "#d8e87c"
BLOOD = "#9e3b42"
TOOTH = "#e6e2cc"

DIRECTIONS = ("down", "left", "right", "up")


def zombie_frame(view: str, pose: int) -> Image.Image:
    if view == "right":
        return zombie_frame("left", pose).transpose(Image.Transpose.FLIP_LEFT_RIGHT)

    img = Image.new("RGBA", (48, 48))
    d = ImageDraw.Draw(img)
    side = view == "left"
    back = view == "up"
    grab_back = pose == 4
    bite_fwd = pose == 5

    bob = (0, -1, 0, -1, 0, 1)[pose]
    stride = (0, 2, 0, -2, 1, 1)[pose]
    head_shift_x = (2 if grab_back else (-3 if bite_fwd else 0)) if side else 0
    head_shift_y = (-1 if grab_back else (2 if bite_fwd else 0))

    # Ground shadow anchored around foot baseline y = 37 (symmetric around x = 23.5).
    d.ellipse((15, 34, 32, 39), fill=(20, 24, 32, 92))

    def leg(x: int, top_y: int, foot_y: int, dark: bool = False) -> None:
        c = CLOTH_DEEP if dark else PANT
        d.rectangle((x - 1, top_y, x + 1, foot_y - 2), fill=c, outline=INK)
        d.rectangle((x - 2, foot_y - 2, x + 2, foot_y), fill=BOOT, outline=INK)

    def arm(x0: int, y0: int, x1: int, y1: int, sleeve: bool = True, dark: bool = False) -> None:
        skin = SKIN_SHD if dark else SKIN_MID
        d.line([(x0, y0), (x1, y1)], fill=INK, width=5)
        d.line([(x0, y0), ((x0 + x1) // 2, (y0 + y1) // 2)], fill=CLOTH_SHD if sleeve else skin, width=3)
        d.line([((x0 + x1) // 2, (y0 + y1) // 2), (x1, y1)], fill=skin, width=3)
        d.point((x1, y1), fill=SKIN_HI if not dark else SKIN_SHD)

    if side:
        # Far leg and far arm reaching forward (-X).
        leg(25 + stride, 28 + bob, 36, dark=True)
        arm(21, 22 + bob, 11 if not (grab_back or bite_fwd) else 10, 22 + bob, dark=True)

        # Slouched torso.
        d.rounded_rectangle((19, 19 + bob, 29, 30 + bob), radius=2, fill=CLOTH_MID, outline=INK)
        d.line((20, 26 + bob, 27, 29 + bob), fill=CLOTH_DEEP, width=2)

        # Near leg.
        leg(23 - stride, 28 + bob, 37)

        # Head leans back (pose 4) or lunges forward biting (pose 5).
        hx = 21 + head_shift_x
        hy = 14 + bob + head_shift_y
        d.ellipse((hx - 5, hy - 5, hx + 5, hy + 5), fill=SKIN_MID, outline=INK)
        d.ellipse((hx - 4, hy - 4, hx + 2, hy), fill=SKIN_HI)
        d.point((hx - 3, hy - 1), fill=EYE)
        if grab_back or bite_fwd:
            # Open mouth biting forward.
            d.rectangle((hx - 6, hy + 1, hx - 2, hy + 4), fill=BLOOD, outline=INK)
            d.point((hx - 5, hy + 1), fill=TOOTH)
            d.point((hx - 4, hy + 3), fill=TOOTH)
        else:
            d.line((hx - 5, hy + 2, hx - 2, hy + 2), fill=INK)

        # Near arm always extended forward (-X) in zombie shamble/grab.
        arm(23, 23 + bob, 12 if not (grab_back or bite_fwd) else 10, 23 + bob)
    else:
        # Legs symmetric around x = 23.5.
        leg(20, 28 + bob, 37 - max(0, stride), dark=back)
        leg(27, 28 + bob, 37 - max(0, -stride), dark=not back and stride > 0)

        # Back arms reach forward (-Y -> upward in up view, subtly behind shoulders).
        if back:
            arm(17, 22 + bob, 17, 14 + bob, dark=True)
            arm(30, 22 + bob, 30, 14 + bob, dark=True)

        # Tattered shirt torso symmetric around x = 23.5.
        d.rounded_rectangle((18, 19 + bob, 29, 30 + bob), radius=2, fill=CLOTH_MID, outline=INK)
        d.rectangle((19, 27 + bob, 28, 30 + bob), fill=CLOTH_DEEP)

        # Head with forward/back lean in pose 4/5.
        hy = 13 + bob + head_shift_y
        d.ellipse((18, hy - 5, 29, hy + 5), fill=SKIN_MID, outline=INK)
        d.ellipse((20, hy - 4, 27, hy - 1), fill=SKIN_HI)

        if back:
            d.rectangle((20, hy + 1, 27, hy + 4), fill=SKIN_SHD)
        else:
            d.point((21, hy), fill=EYE)
            d.point((26, hy), fill=EYE)
            if grab_back or bite_fwd:
                d.rectangle((21, hy + 2, 26, hy + 5), fill=BLOOD, outline=INK)
                d.point((22, hy + 2), fill=TOOTH)
                d.point((25, hy + 2), fill=TOOTH)
                d.point((23, hy + 4), fill=TOOTH)
                d.point((24, hy + 4), fill=TOOTH)
            else:
                d.line((21, hy + 3, 26, hy + 3), fill=INK)

            # Front arms extended forward toward viewer (+Y) to grab/shamble.
            arm_y1 = 27 + bob if not (grab_back or bite_fwd) else 28 + bob
            arm(17, 21 + bob, 19, arm_y1)
            arm(30, 21 + bob, 28, arm_y1)

    return img


def write_sprite_frames_tres(path: Path) -> None:
    """Write Godot 4 SpriteFrames resource matching zombie_48x48.png."""
    lines = [
        '[gd_resource type="SpriteFrames" format=3 uid="uid://bi7famaurhtng"]',
        "",
        '[ext_resource type="Texture2D" uid="uid://btsbprn7nvn62" path="res://assets/sprites/zombie_48x48.png" id="1_atlas"]',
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
            '"speed": 5.0\n'
            "}"
        )
        # Grab immediately (pose 5) and bite/lean head across the 2.00 s hold window.
        attack_specs = ((5, 3.0), (4, 3.5), (5, 3.5), (4, 3.5), (5, 3.5), (0, 3.0))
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
            atlas.paste(zombie_frame(view, pose), (pose * 48, row * 48))
    validate_mirrored_poses(atlas, 48, 48)
    atlas.save(ROOT / "assets/sprites/zombie_48x48.png")
    write_sprite_frames_tres(ROOT / "assets/sprites/zombie_frames.tres")
