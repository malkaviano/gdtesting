"""Draw the towering bipedal werewolf (prowl, slash, rend, pounce) at 64x64 resolution."""
from pathlib import Path
from PIL import Image, ImageDraw
from symmetry import validate_mirrored_poses

ROOT = Path(__file__).resolve().parents[1]
INK = "#1b1724"
DEEP = "#2d2a38"
FUR = "#454254"
LIGHT = "#67637a"
CHEST = "#7d7a91"
EYE = "#ff5e4d"
CLAW = "#f4efe0"
SLASH = "#e6ebff"

DIRECTIONS = ("down", "left", "right", "up")


def werewolf_frame(view: str, pose: int) -> Image.Image:
    if view == "right":
        return werewolf_frame("left", pose).transpose(Image.Transpose.FLIP_LEFT_RIGHT)

    img = Image.new("RGBA", (64, 64))
    d = ImageDraw.Draw(img)
    side = view == "left"
    back = view == "up"

    # Poses: 0..3 prowl, 4..5 lateral slash, 6..7 overhead rend, 8..9 crouch + pounce.
    bob = (0, -1, 0, -1, -1, 1, -2, 2, 2, -2)[pose]
    stride = (0, 3, 0, -3, 0, 2, 0, 3, 0, 3)[pose]
    windup = pose in (4, 6, 8)
    strike = pose in (5, 7, 9)

    # Wide beast shadow anchored at y = 48..52 (foot baseline y = 50 -> offset (0, -18)).
    d.ellipse((18, 46, 46, 53), fill=(14, 18, 32, 98))

    def leg(x: int, top_y: int, foot_y: int, dark: bool = False) -> None:
        c = DEEP if dark else FUR
        d.polygon([(x - 3, top_y), (x + 3, top_y), (x + 2, foot_y - 2), (x - 2, foot_y - 2)], fill=c, outline=INK)
        d.rectangle((x - 3, foot_y - 2, x + 3, foot_y), fill=DEEP, outline=INK)
        d.point((x - 2, foot_y), fill=CLAW)
        d.point((x + 2, foot_y), fill=CLAW)

    def claw_arm(x0: int, y0: int, x1: int, y1: int, dark: bool = False) -> None:
        c = DEEP if dark else FUR
        d.line([(x0, y0), (x1, y1)], fill=INK, width=6)
        d.line([(x0, y0), (x1, y1)], fill=c, width=4)
        for ox in (-2, 0, 2):
            d.point((x1 + ox, y1 + 1), fill=CLAW)

    if side:
        dx = 2 if windup else (-4 if strike else 0)
        # Bushy tail.
        d.polygon(
            [(38 + dx, 31 + bob), (48 + dx, 25 + bob), (50 + dx, 28 + bob), (43 + dx, 35 + bob)],
            fill=FUR,
            outline=INK,
        )
        # Far leg & far arm.
        leg(35 + stride + dx, 37 + bob, 49, dark=True)
        claw_arm(27 + dx, 28 + bob, 20 + dx, 34 + bob, dark=True)

        # Towering broad torso (~20 px wide, muscular shoulders).
        d.ellipse((23 + dx, 21 + bob, 41 + dx, 39 + bob), fill=FUR, outline=INK)
        d.ellipse((24 + dx, 24 + bob, 33 + dx, 35 + bob), fill=CHEST)

        # Near leg.
        leg(31 - stride + dx, 37 + bob, 50)

        # Wolf head with tall ears & elongated snout.
        hx, hy = 26 + dx, 18 + bob
        d.polygon([(hx + 1, hy - 5), (hx + 4, hy - 12), (hx + 7, hy - 4)], fill=FUR, outline=INK)
        d.polygon([(hx - 2, hy - 5), (hx + 1, hy - 11), (hx + 4, hy - 4)], fill=LIGHT, outline=INK)
        d.ellipse((hx - 6, hy - 5, hx + 6, hy + 5), fill=FUR, outline=INK)
        d.polygon([(hx - 12, hy - 1), (hx - 4, hy - 2), (hx - 4, hy + 4), (hx - 11, hy + 4)], fill=LIGHT, outline=INK)
        d.point((hx - 12, hy), fill=INK)
        d.point((hx - 2, hy - 2), fill=EYE)

        # Attacking arm & slash arcs.
        if pose == 4:
            claw_arm(31 + dx, 26 + bob, 37 + dx, 22 + bob)
        elif pose == 5:
            claw_arm(29 + dx, 26 + bob, 13 + dx, 29 + bob)
            for i in range(3):
                d.arc((6 + dx, 21 + i * 3 + bob, 22 + dx, 33 + i * 3 + bob), 120, 250, fill=SLASH, width=1)
        elif pose == 6:
            claw_arm(29 + dx, 24 + bob, 25 + dx, 10 + bob)
        elif pose == 7:
            claw_arm(28 + dx, 26 + bob, 11 + dx, 35 + bob)
            for i in range(3):
                d.line([(13 + dx, 17 + i * 3), (7 + dx, 37 + i * 3)], fill=SLASH, width=1)
        elif pose == 8:
            claw_arm(29 + dx, 27 + bob, 23 + dx, 37 + bob)
        elif pose == 9:
            claw_arm(27 + dx, 26 + bob, 12 + dx, 26 + bob)
            for i in range(3):
                d.line([(12 + dx, 23 + i * 2 + bob), (5 + dx, 25 + i * 2 + bob)], fill=CLAW, width=1)
        else:
            claw_arm(30 + dx, 27 + bob, 23 + dx, 36 + bob)
    else:
        # Both legs grounded symmetrically in back view (up) during attacks.
        if back:
            leg(26, 37 + bob, 50 - max(0, stride))
            leg(38, 37 + bob, 50 - max(0, -stride))
        else:
            leg(26, 37 + bob, 50 - max(0, stride), dark=stride > 0)
            leg(38, 37 + bob, 50 - max(0, -stride), dark=stride < 0)

        # Towering broad shoulders and chest (~22 px wide vs player's 14 px).
        d.ellipse((21, 21 + bob, 43, 40 + bob), fill=FUR, outline=INK)
        d.ellipse((26, 23 + bob, 38, 36 + bob), fill=LIGHT if back else CHEST)

        # Arms & claw attacks.
        if pose in (4, 5):
            # Lateral swipe.
            claw_arm(42, 26 + bob, 47, 34 + bob, dark=back)
            if pose == 4:
                claw_arm(22, 26 + bob, 17, 22 + bob, dark=back)
            else:
                claw_arm(22, 26 + bob, 33, 35 + bob, dark=back)
                y_arc = 13 + bob if back else 34 + bob
                for i in range(3):
                    d.arc((20, y_arc + i * 2, 44, y_arc + 10 + i * 2), 190 if back else 10, 350 if back else 170, fill=SLASH, width=1)
        elif pose in (6, 7):
            # Heavy overhead double-claw rend.
            if pose == 6:
                claw_arm(22, 24 + bob, 20, 10 + bob)
                claw_arm(42, 24 + bob, 44, 10 + bob)
            else:
                claw_arm(22, 26 + bob, 25, 38 + bob)
                claw_arm(42, 26 + bob, 39, 38 + bob)
                y_sl = 11 + bob if back else 34 + bob
                for ox in (26, 32, 38):
                    d.line([(ox, y_sl), (ox, y_sl + 12)], fill=SLASH, width=1)
        elif pose in (8, 9):
            # Pounce crouch & forward lunge.
            y_arm = 38 + bob if pose == 8 else (12 + bob if back else 41 + bob)
            left_x1 = 19 if (back and pose == 9) else 18
            right_x1 = 47 if (back and pose == 9) else 46
            claw_arm(22, 26 + bob, left_x1, y_arm)
            claw_arm(42, 26 + bob, right_x1, y_arm)
        else:
            claw_arm(22, 26 + bob, 18, 37 + bob, dark=back)
            claw_arm(42, 26 + bob, 46, 37 + bob, dark=back)

        # Head + tall pointed wolf ears.
        hy = 17 + bob
        d.polygon([(24, hy - 2), (22, hy - 11), (29, hy - 5)], fill=FUR, outline=INK)
        d.polygon([(40, hy - 2), (42, hy - 11), (35, hy - 5)], fill=FUR, outline=INK)
        d.ellipse((24, hy - 6, 40, hy + 6), fill=FUR, outline=INK)

        if back:
            # Bushy tail at back waist.
            d.polygon([(29, 36 + bob), (32, 44 + bob), (35, 36 + bob)], fill=DEEP, outline=INK)
        else:
            d.point((28, hy - 1), fill=EYE)
            d.point((36, hy - 1), fill=EYE)
            d.polygon([(28, hy + 1), (36, hy + 1), (34, hy + 6), (30, hy + 6)], fill=LIGHT, outline=INK)
            d.rectangle((31, hy + 4, 33, hy + 5), fill=INK)
            d.point((30, hy + 6), fill=CLAW)
            d.point((34, hy + 6), fill=CLAW)

    return img


def write_sprite_frames_tres(path: Path) -> None:
    """Write Godot 4 SpriteFrames resource matching werewolf_64x64.png."""
    lines = [
        '[gd_resource type="SpriteFrames" format=3 uid="uid://dc1ddh1hagkaw"]',
        "",
        '[ext_resource type="Texture2D" uid="uid://dcbleor24wj60" path="res://assets/sprites/werewolf_64x64.png" id="1_atlas"]',
        "",
    ]
    for row, direction in enumerate(DIRECTIONS):
        for col in range(10):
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
            '"speed": 11.0\n'
            "}"
        )
        for anim_prefix, specs in (
            ("attack", ((4, 2.0), (5, 2.0), (0, 2.5))),
            ("rend", ((6, 3.4), (7, 2.4), (0, 2.7))),
            ("pounce", ((8, 1.8), (9, 2.4), (0, 3.3))),
        ):
            frames = ", ".join(
                f'{{\n"duration": {dur},\n"texture": SubResource("AtlasTexture_{direction}_{col}")\n}}'
                for col, dur in specs
            )
            animations.append(
                "{\n"
                f'"frames": [{frames}],\n'
                '"loop": 0,\n'
                f'"name": &"{anim_prefix}_{direction}",\n'
                '"speed": 10.0\n'
                "}"
            )

    lines.append("[resource]")
    lines.append(f"animations = [{', '.join(animations)}]")
    lines.append("")
    path.write_text("\n".join(lines), encoding="utf-8")


if __name__ == "__main__":
    atlas = Image.new("RGBA", (10 * 64, 4 * 64))
    for row, view in enumerate(DIRECTIONS):
        for pose in range(10):
            atlas.paste(werewolf_frame(view, pose), (pose * 64, row * 64))
    validate_mirrored_poses(atlas, 64, 64)
    atlas.save(ROOT / "assets/sprites/werewolf_64x64.png")
    write_sprite_frames_tres(ROOT / "assets/sprites/werewolf_frames.tres")
