"""Draw the shambling zombie (arms-forward walk, grab & head-bob bite, dismembering death) at 48x48 resolution."""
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
EYE_DEAD = "#4f5c3e"
BLOOD = "#9e3b42"
BLOOD_DARK = "#5e2027"
BONE = "#d4ceb8"
TOOTH = "#e6e2cc"

DIRECTIONS = ("down", "left", "right", "up")


def _draw_zombie_severed_head(
    d: ImageDraw.ImageDraw, cx: int, cy: int, facing: str, jaw_open: bool = True
) -> None:
    d.ellipse((cx - 4, cy - 4, cx + 4, cy + 4), fill=SKIN_MID, outline=INK)
    d.ellipse((cx - 3, cy - 3, cx + 2, cy), fill=SKIN_HI)
    if facing == "up":
        d.ellipse((cx - 2, cy - 1, cx + 3, cy + 3), fill=SKIN_SHD)
        d.rectangle((cx - 2, cy + 2, cx + 2, cy + 3), fill=BLOOD_DARK)
    elif facing == "left":
        d.point((cx - 2, cy - 1), fill=EYE_DEAD)
        if jaw_open:
            d.rectangle((cx - 4, cy + 1, cx - 1, cy + 3), fill=BLOOD, outline=INK)
            d.point((cx - 3, cy + 1), fill=TOOTH)
        else:
            d.line((cx - 4, cy + 2, cx - 1, cy + 2), fill=INK)
    else:
        d.point((cx - 2, cy - 1), fill=EYE_DEAD)
        d.point((cx + 2, cy - 1), fill=EYE_DEAD)
        if jaw_open:
            d.rectangle((cx - 2, cy + 1, cx + 2, cy + 3), fill=BLOOD, outline=INK)
            d.point((cx - 1, cy + 1), fill=TOOTH)
            d.point((cx + 1, cy + 1), fill=TOOTH)
        else:
            d.line((cx - 2, cy + 2, cx + 2, cy + 2), fill=INK)


def _zombie_death_frame(view: str, pose: int, *, include_head: bool = True) -> Image.Image:
    if view == "up":
        flipped = _zombie_death_frame("down", pose, include_head=False).transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        d = ImageDraw.Draw(flipped)
        head_positions = {6: (23, 17), 7: (20, 18), 8: (15, 29), 9: (13, 35), 10: (13, 36)}
        hx, hy = head_positions[pose]
        _draw_zombie_severed_head(d, 47 - hx, hy, "up", jaw_open=False)
        return flipped

    img = Image.new("RGBA", (48, 48))
    d = ImageDraw.Draw(img)
    side = view == "left"

    def part_arm(x0: int, y0: int, x1: int, y1: int, dark: bool = False) -> None:
        skin = SKIN_SHD if dark else SKIN_MID
        d.line([(x0, y0), (x1, y1)], fill=INK, width=5)
        d.line([(x0, y0), ((x0 + x1) // 2, (y0 + y1) // 2)], fill=CLOTH_SHD if dark else CLOTH_MID, width=3)
        d.line([((x0 + x1) // 2, (y0 + y1) // 2), (x1, y1)], fill=skin, width=3)
        d.point((x1, y1), fill=SKIN_HI if not dark else SKIN_SHD)

    def part_leg(x0: int, y0: int, x1: int, y1: int, boot_right: bool = True) -> None:
        d.line([(x0, y0), (x1, y1)], fill=INK, width=5)
        d.line([(x0, y0), (x1, y1)], fill=PANT, width=3)
        bx = x1 if boot_right else x0
        d.rectangle((bx - 2, y1 - 2, bx + 2, y1 + 1), fill=BOOT, outline=INK)

    if side:
        if pose == 6:
            d.ellipse((15, 34, 33, 39), fill=(20, 24, 32, 92))
            part_leg(27, 30, 28, 36)
            part_leg(22, 30, 20, 37)
            d.rounded_rectangle((19, 22, 29, 32), radius=2, fill=CLOTH_MID, outline=INK)
            d.rectangle((21, 21, 25, 23), fill=BLOOD)
            part_arm(21, 25, 14, 30, dark=True)
            part_arm(24, 26, 20, 33)
            if include_head:
                _draw_zombie_severed_head(d, 22, 18, "left", jaw_open=True)
        elif pose == 7:
            d.ellipse((13, 34, 35, 39), fill=(20, 24, 32, 90))
            part_leg(28, 33, 33, 37)
            part_leg(22, 33, 19, 38)
            d.rounded_rectangle((19, 27, 30, 35), radius=2, fill=CLOTH_MID, outline=INK)
            d.rectangle((20, 26, 23, 28), fill=BLOOD_DARK)
            d.point((21, 27), fill=BONE)
            part_arm(18, 25, 11, 24)
            part_arm(27, 30, 34, 34, dark=True)
            if include_head:
                _draw_zombie_severed_head(d, 16, 20, "left", jaw_open=True)
        elif pose == 8:
            d.ellipse((8, 34, 39, 41), fill=(20, 24, 32, 86))
            d.ellipse((15, 33, 31, 39), fill=BLOOD_DARK)
            # Detached leg & arm scattering outward.
            part_leg(30, 36, 36, 39)
            d.rounded_rectangle((18, 30, 28, 37), radius=2, fill=CLOTH_MID, outline=INK)
            d.rectangle((18, 31, 21, 34), fill=BLOOD)
            d.point((19, 32), fill=BONE)
            part_arm(29, 31, 37, 30)
            d.point((28, 32), fill=BLOOD)
            if include_head:
                _draw_zombie_severed_head(d, 13, 29, "left", jaw_open=False)
        else:
            settle = 1 if pose == 10 else 0
            d.ellipse((7, 34, 40, 42), fill=(20, 24, 32, 82))
            d.ellipse((14, 33, 33, 41), fill=BLOOD_DARK)
            d.ellipse((17, 34, 27, 39), fill=BLOOD)
            # Severed trouser leg + boot resting low.
            part_leg(22, 38, 29, 40)
            d.point((22, 38), fill=BONE)
            # Torn coat torso lying flat with bloodied neck & arm stumps.
            d.rounded_rectangle((17, 31 + settle, 27, 37 + settle), radius=2, fill=CLOTH_MID, outline=INK)
            d.rectangle((18, 34 + settle, 26, 37 + settle), fill=CLOTH_DEEP)
            d.rectangle((17, 32 + settle, 19, 35 + settle), fill=BLOOD)
            d.point((18, 33 + settle), fill=BONE)
            d.point((26, 33 + settle), fill=BLOOD)
            # Detached green arm resting to the right.
            part_arm(29, 35 + settle, 37, 37 + settle)
            d.point((29, 35 + settle), fill=BLOOD_DARK)
            # Severed head resting on ground to the left.
            if include_head:
                _draw_zombie_severed_head(d, 11, 35 + settle, "left", jaw_open=True)
        return img

    # Down view (front parts dismembering symmetrically outward; up mirrors non-head layer).
    if pose == 6:
        d.ellipse((14, 34, 33, 39), fill=(20, 24, 32, 92))
        part_leg(19, 30, 17, 37, boot_right=False)
        part_leg(28, 30, 30, 37, boot_right=True)
        d.rounded_rectangle((18, 22, 29, 32), radius=2, fill=CLOTH_MID, outline=INK)
        d.rectangle((21, 21, 26, 23), fill=BLOOD)
        part_arm(17, 25, 13, 31)
        part_arm(30, 25, 34, 31)
        if include_head:
            _draw_zombie_severed_head(d, 23, 17, "down", jaw_open=True)
    elif pose == 7:
        d.ellipse((12, 34, 35, 39), fill=(20, 24, 32, 90))
        part_leg(18, 33, 15, 38, boot_right=False)
        part_leg(29, 33, 33, 38, boot_right=True)
        d.rounded_rectangle((19, 27, 29, 35), radius=2, fill=CLOTH_MID, outline=INK)
        d.rectangle((21, 26, 26, 28), fill=BLOOD_DARK)
        d.point((23, 27), fill=BONE)
        part_arm(16, 26, 11, 29)
        part_arm(31, 29, 36, 33)
        if include_head:
            _draw_zombie_severed_head(d, 20, 18, "down", jaw_open=True)
    elif pose == 8:
        d.ellipse((8, 33, 39, 41), fill=(20, 24, 32, 86))
        d.ellipse((15, 33, 32, 40), fill=BLOOD_DARK)
        part_leg(28, 36, 35, 39)
        d.rounded_rectangle((18, 31, 28, 37), radius=2, fill=CLOTH_MID, outline=INK)
        d.rectangle((21, 30, 25, 32), fill=BLOOD)
        d.point((23, 31), fill=BONE)
        part_arm(30, 32, 37, 30)
        d.point((30, 32), fill=BLOOD)
        if include_head:
            _draw_zombie_severed_head(d, 15, 29, "down", jaw_open=False)
    else:
        settle = 1 if pose == 10 else 0
        d.ellipse((7, 34, 40, 42), fill=(20, 24, 32, 82))
        d.ellipse((14, 33, 33, 41), fill=BLOOD_DARK)
        d.ellipse((18, 34, 28, 39), fill=BLOOD)
        # Detached dark leg + boot.
        part_leg(24, 38, 31, 40)
        d.point((24, 38), fill=BONE)
        # Torn shirt torso lying on floor with bloodied stumps.
        d.rounded_rectangle((19, 31 + settle, 28, 37 + settle), radius=2, fill=CLOTH_MID, outline=INK)
        d.rectangle((20, 34 + settle, 27, 37 + settle), fill=CLOTH_DEEP)
        d.rectangle((21, 31 + settle, 26, 33 + settle), fill=BLOOD)
        d.point((23, 31 + settle), fill=BONE)
        d.point((19, 33 + settle), fill=BLOOD)
        d.point((28, 33 + settle), fill=BLOOD)
        # Detached green arm resting right.
        part_arm(30, 35 + settle, 38, 37 + settle)
        d.point((30, 35 + settle), fill=BLOOD_DARK)
        # Severed head resting left.
        if include_head:
            _draw_zombie_severed_head(d, 13, 35 + settle, "down", jaw_open=True)

    return img


def zombie_frame(view: str, pose: int) -> Image.Image:
    if view == "right":
        return zombie_frame("left", pose).transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    if pose >= 6:
        return _zombie_death_frame(view, pose)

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
            atlas.paste(zombie_frame(view, pose), (pose * 48, row * 48))
    validate_mirrored_poses(atlas, 48, 48, allow_mirrored_du_x=True)
    atlas.save(ROOT / "assets/sprites/zombie_48x48.png")
    write_sprite_frames_tres(ROOT / "assets/sprites/zombie_frames.tres")
