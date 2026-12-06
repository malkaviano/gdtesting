"""Draw the top-down spider (trot, venom-charge, spit, squashed death) and venom glob projectile."""
from pathlib import Path
from PIL import Image, ImageDraw
from symmetry import validate_mirrored_poses

ROOT = Path(__file__).resolve().parents[1]
INK = "#1b1724"
DEEP = "#2e273d"
BODY = "#463c59"
HIGHLIGHT = "#675980"
MARKING = "#7fe048"
EYE = "#b8ff5c"
EYE_DEAD = "#4f7535"
VENOM = "#6be344"
VENOM_BRIGHT = "#dcff80"
ICHOR_DARK = "#264d24"
ICHOR_MID = "#449c36"

DIRECTIONS = ("down", "left", "right", "up")


def _draw_spider_down_body(pose: int) -> Image.Image:
    """Draw the spider body facing down (+Y), bilaterally symmetric around x = 15.5."""
    img = Image.new("RGBA", (32, 32))
    d = ImageDraw.Draw(img)

    crouch = pose == 4
    spit = pose == 5
    shift_y = -2 if crouch else (2 if spit else 0)

    # Tetrapod alternating gait offsets for poses 0..3.
    gait_a = (0, 2, 0, -2, 0, 0)[pose]
    gait_b = (0, -2, 0, 2, 0, 0)[pose]

    # Four pairs of jointed legs mirrored cleanly around x = 15.5 (rx = 31 - lx).
    leg_specs = [
        (12, 11, 6, 6, 3, 4),
        (12, 14, 5, 12, 2, 11),
        (12, 17, 5, 19, 2, 21),
        (12, 20, 7, 24, 5, 28),
    ]
    for idx, (ox, oy, kx, ky, fx, fy) in enumerate(leg_specs):
        left_phase = gait_a if idx % 2 == 0 else gait_b
        right_phase = gait_b if idx % 2 == 0 else gait_a
        ky_eff = ky - 1 if crouch else ky
        lfy = fy + left_phase + (-1 if crouch else (1 if spit and idx == 3 else 0))
        rfy = fy + right_phase + (-1 if crouch else (1 if spit and idx == 3 else 0))

        # Left leg (knee then tip).
        lx0, ly0 = ox, oy + shift_y
        lkx, lky = kx, ky_eff + shift_y
        lfx, lfy_p = fx, lfy + shift_y
        d.line([(lx0, ly0), (lkx, lky), (lfx, lfy_p)], fill=INK, width=3)
        d.line([(lx0, ly0), (lkx, lky), (lfx, lfy_p)], fill=DEEP if idx < 2 else BODY, width=1)
        d.point((lfx, lfy_p), fill=HIGHLIGHT)

        # Right leg (exact mirror X across 15.5).
        rx0 = 31 - ox
        rkx = 31 - kx
        rfx_p = 31 - fx
        d.line([(rx0, ly0), (rkx, lky), (rfx_p, rfy + shift_y)], fill=INK, width=3)
        d.line([(rx0, ly0), (rkx, lky), (rfx_p, rfy + shift_y)], fill=DEEP if idx < 2 else BODY, width=1)
        d.point((rfx_p, rfy + shift_y), fill=HIGHLIGHT)

    # Bulbous patterned abdomen (rear, toward -Y), symmetric around 15.5.
    ab_y0, ab_y1 = 5 + shift_y, 16 + shift_y
    d.ellipse((10, ab_y0, 21, ab_y1), fill=BODY, outline=INK)
    d.ellipse((12, ab_y0 + 2, 19, ab_y1 - 4), fill=HIGHLIGHT)
    # Toxic green hourglass marking on abdomen.
    d.polygon([(14, ab_y0 + 3), (17, ab_y0 + 3), (16, ab_y0 + 6), (15, ab_y0 + 6)], fill=MARKING)
    d.polygon([(15, ab_y0 + 6), (16, ab_y0 + 6), (17, ab_y0 + 9), (14, ab_y0 + 9)], fill=MARKING)

    # Compact cephalothorax (head, toward +Y).
    hx0, hy0, hx1, hy1 = 12, 15 + shift_y, 19, 22 + shift_y
    d.ellipse((hx0, hy0, hx1, hy1), fill=DEEP, outline=INK)
    d.ellipse((hx0 + 2, hy0 + 1, hx1 - 2, hy1 - 3), fill=BODY)

    # Glowing emerald eye cluster.
    d.point((13, hy1 - 2), fill=EYE)
    d.point((18, hy1 - 2), fill=EYE)
    d.point((14, hy1 - 3), fill=VENOM)
    d.point((17, hy1 - 3), fill=VENOM)

    # Chelicerae / fangs in front (+Y).
    fang_spread = 1 if spit else 0
    d.line([(13, hy1 - 1), (12 - fang_spread, hy1 + 2)], fill=INK, width=2)
    d.line([(18, hy1 - 1), (19 + fang_spread, hy1 + 2)], fill=INK, width=2)
    d.point((12 - fang_spread, hy1 + 2), fill=VENOM_BRIGHT if (crouch or spit) else HIGHLIGHT)
    d.point((19 + fang_spread, hy1 + 2), fill=VENOM_BRIGHT if (crouch or spit) else HIGHLIGHT)

    if crouch:
        # Venom orb swelling between fangs.
        d.ellipse((14, hy1, 17, hy1 + 3), fill=VENOM, outline=INK)
        d.point((15, hy1 + 1), fill=VENOM_BRIGHT)
        d.point((16, hy1 + 1), fill=VENOM_BRIGHT)
    elif spit:
        # Forward venom spray droplets.
        d.rectangle((15, hy1 + 1, 16, hy1 + 5), fill=VENOM)
        d.point((15, hy1 + 3), fill=VENOM_BRIGHT)
        d.point((16, hy1 + 3), fill=VENOM_BRIGHT)
        d.point((13, hy1 + 5), fill=VENOM)
        d.point((18, hy1 + 5), fill=VENOM_BRIGHT)

    return img


def _draw_spider_death_down(pose: int) -> Image.Image:
    """Draw the spider facing down (+Y) squashed and split apart across death poses 6..10."""
    img = Image.new("RGBA", (32, 32))
    d = ImageDraw.Draw(img)

    def leg_seg(x0: int, y0: int, x1: int, y1: int, dark: bool = False) -> None:
        d.line([(x0, y0), (x1, y1)], fill=INK, width=3)
        d.line([(x0, y0), (x1, y1)], fill=DEEP if dark else BODY, width=1)
        d.point((x1, y1), fill=HIGHLIGHT)

    if pose == 6:
        # Impact jolt: rigid splayed legs, green fracture seam opening on abdomen, venom burst.
        d.ellipse((6, 10, 26, 26), fill=(27, 23, 36, 92))
        splayed = [
            (11, 12, 5, 6, 2, 5),
            (11, 15, 4, 13, 2, 12),
            (11, 18, 4, 21, 2, 23),
            (11, 21, 6, 25, 5, 29),
        ]
        for idx, (ox, oy, kx, ky, fx, fy) in enumerate(splayed):
            leg_seg(ox, oy, kx, ky, idx < 2)
            leg_seg(kx, ky, fx, fy, idx < 2)
            leg_seg(31 - ox, oy, 31 - kx, ky, idx < 2)
            leg_seg(31 - kx, ky, 31 - fx, fy, idx < 2)
        d.ellipse((9, 6, 22, 17), fill=BODY, outline=INK)
        d.ellipse((11, 8, 20, 14), fill=HIGHLIGHT)
        # Green crack down center of hourglass.
        d.line([(15, 7), (16, 11), (15, 16)], fill=VENOM_BRIGHT, width=1)
        d.line([(16, 8), (15, 12), (16, 15)], fill=MARKING, width=1)
        d.ellipse((11, 16, 20, 23), fill=DEEP, outline=INK)
        d.point((13, 21), fill=EYE)
        d.point((18, 21), fill=EYE)
        d.line([(14, 22), (13, 25)], fill=INK, width=2)
        d.line([(17, 22), (18, 25)], fill=INK, width=2)
        d.ellipse((14, 23, 17, 26), fill=VENOM, outline=INK)
        return img

    if pose == 7:
        # Squash & crack: flattened wider carapace, legs buckling, two tips snapping outward.
        d.ellipse((5, 9, 27, 26), fill=(27, 23, 36, 96))
        d.ellipse((7, 10, 24, 22), fill=ICHOR_DARK)
        attached = [
            (11, 13, 6, 9, 4, 7),
            (11, 16, 5, 16, 3, 17),
            (11, 19, 6, 23, 4, 25),
        ]
        for idx, (ox, oy, kx, ky, fx, fy) in enumerate(attached):
            leg_seg(ox, oy, kx, ky, idx == 0)
            leg_seg(kx, ky, fx, fy, idx == 0)
        for ox, oy, kx, ky, fx, fy in [(20, 12, 25, 8, 27, 6), (20, 19, 24, 24, 26, 26)]:
            leg_seg(ox, oy, kx, ky, True)
            leg_seg(kx, ky, fx, fy, True)
        # Snapping severed bent leg fragments flying right/down.
        leg_seg(25, 15, 28, 13)
        leg_seg(28, 13, 30, 15)
        leg_seg(21, 25, 24, 27)
        leg_seg(24, 27, 26, 29)
        # Split irregular cracked shell halves drifting over green ooze.
        d.polygon([(8, 11), (10, 7), (15, 7), (14, 12), (15, 16), (10, 17), (8, 14)], fill=BODY, outline=INK)
        d.polygon([(23, 11), (21, 7), (16, 7), (17, 12), (16, 16), (21, 17), (23, 14)], fill=BODY, outline=INK)
        d.line([(10, 9), (12, 13), (11, 15)], fill=HIGHLIGHT)
        d.line([(21, 9), (19, 13), (20, 15)], fill=HIGHLIGHT)
        d.line([(13, 9), (13, 13)], fill=MARKING)
        d.line([(18, 9), (18, 13)], fill=MARKING)
        d.rectangle((14, 8, 17, 16), fill=VENOM)
        d.point((15, 11), fill=VENOM_BRIGHT)
        d.ellipse((11, 16, 20, 23), fill=DEEP, outline=INK)
        d.point((13, 21), fill=EYE_DEAD)
        d.point((18, 21), fill=EYE_DEAD)
        d.line([(13, 22), (12, 25)], fill=INK, width=2)
        d.line([(18, 22), (19, 25)], fill=INK, width=2)
        return img

    if pose == 8:
        # Split & shatter: two irregular cracked chitin halves + bent severed leg fragments in green ichor.
        d.ellipse((4, 8, 28, 26), fill=(27, 23, 36, 86))
        d.ellipse((6, 7, 25, 23), fill=ICHOR_DARK)
        d.ellipse((9, 9, 22, 20), fill=ICHOR_MID)
        d.ellipse((12, 11, 19, 17), fill=VENOM)
        # Curled attached leg stubs.
        leg_seg(10, 14, 5, 12, True)
        leg_seg(10, 18, 5, 21)
        leg_seg(21, 14, 26, 11, True)
        # 3 scattered crooked severed spider legs.
        leg_seg(3, 7, 6, 4)
        leg_seg(6, 4, 9, 5)
        leg_seg(25, 19, 28, 19)
        leg_seg(28, 19, 29, 23)
        leg_seg(19, 25, 22, 28)
        leg_seg(22, 28, 25, 28)
        # Jagged cracked chitin halves with torn hourglass halves (no pupil-like dots!).
        d.polygon([(6, 11), (8, 7), (13, 7), (14, 12), (12, 16), (7, 16)], fill=BODY, outline=INK)
        d.polygon([(25, 11), (23, 7), (18, 7), (17, 12), (19, 16), (24, 16)], fill=BODY, outline=INK)
        d.line([(8, 9), (11, 10), (12, 13)], fill=HIGHLIGHT)
        d.line([(23, 9), (20, 10), (19, 13)], fill=HIGHLIGHT)
        d.line([(12, 9), (13, 12), (11, 14)], fill=MARKING)
        d.line([(19, 9), (18, 12), (20, 14)], fill=MARKING)
        # Flattened cephalothorax with crushed fangs.
        d.ellipse((11, 17, 20, 24), fill=DEEP, outline=INK)
        d.line([(13, 19), (18, 19)], fill=BODY)
        d.point((13, 22), fill=EYE_DEAD)
        d.point((18, 22), fill=EYE_DEAD)
        d.point((13, 25), fill=HIGHLIGHT)
        d.point((18, 25), fill=HIGHLIGHT)
        return img

    # Poses 9..10: Settle -> permanent squashed spider corpse with shattered chitin shells & severed legs.
    spread = 1 if pose == 10 else 0
    d.ellipse((5, 8, 27, 26), fill=(27, 23, 36, 72))
    d.ellipse((6, 8, 26, 24), fill=ICHOR_DARK)
    d.ellipse((9, 10, 23, 21), fill=ICHOR_MID)
    d.ellipse((12, 12, 19, 18), fill=VENOM if pose == 9 else ICHOR_MID)
    if pose == 10:
        d.point((15, 14), fill=VENOM)
        d.point((20, 15), fill=VENOM)

    # Curled short leg stubs attached to crushed body.
    leg_seg(10, 15, 6, 13, True)
    leg_seg(10, 19, 6, 22)
    leg_seg(21, 15, 26, 13, True)
    # 3 jointed severed legs resting on floor around carapace.
    leg_seg(3, 7 + spread, 6, 4 + spread)
    leg_seg(6, 4 + spread, 9, 6 + spread)
    leg_seg(25, 19, 28, 20)
    leg_seg(28, 20, 29, 23)
    leg_seg(19, 25, 22, 28)
    leg_seg(22, 28, 25, 28)

    # Flat split cracked abdomen chitin shards.
    d.polygon([(6 - spread, 12), (8 - spread, 8), (13 - spread, 9), (14 - spread, 13), (11 - spread, 16), (7 - spread, 15)], fill=DEEP, outline=INK)
    d.polygon([(25 + spread, 12), (23 + spread, 8), (18 + spread, 9), (17 + spread, 13), (20 + spread, 16), (24 + spread, 15)], fill=DEEP, outline=INK)
    d.line([(8 - spread, 10), (11 - spread, 11), (12 - spread, 14)], fill=BODY)
    d.line([(23 + spread, 10), (20 + spread, 11), (19 + spread, 14)], fill=BODY)
    d.line([(11 - spread, 10), (12 - spread, 13)], fill=MARKING)
    d.line([(20 + spread, 10), (19 + spread, 13)], fill=MARKING)

    # Flattened crushed cephalothorax with dimmed eyes.
    d.ellipse((11, 18, 20, 24), fill=DEEP, outline=INK)
    d.line([(13, 20), (18, 20)], fill=BODY)
    d.point((13, 22), fill=EYE_DEAD)
    d.point((18, 22), fill=EYE_DEAD)
    d.line([(13, 24), (12, 25)], fill=INK)
    d.line([(18, 24), (19, 25)], fill=INK)
    return img


def spider_frame(view: str, pose: int) -> Image.Image:
    if view == "right":
        return spider_frame("left", pose).transpose(Image.Transpose.FLIP_LEFT_RIGHT)

    if pose >= 6:
        body = _draw_spider_death_down(pose)
        if view == "left":
            return body.transpose(Image.Transpose.ROTATE_270)
        if view == "up":
            return body.transpose(Image.Transpose.ROTATE_180)
        return body

    base = Image.new("RGBA", (32, 32))
    d = ImageDraw.Draw(base)
    # Soft top-down ground shadow slightly offset downward (symmetric around x = 15.5).
    d.ellipse((6, 11, 25, 26), fill=(27, 23, 36, 86))

    body = _draw_spider_down_body(pose)
    if view == "left":
        body = body.transpose(Image.Transpose.ROTATE_270)
    elif view == "up":
        body = body.transpose(Image.Transpose.ROTATE_180)

    base.alpha_composite(body)
    return base


def venom_glob_frame(view: str) -> Image.Image:
    img = Image.new("RGBA", (16, 16))
    d = ImageDraw.Draw(img)
    # Trailing toxic droplets behind (-Y) and bright glob leading (+Y).
    d.ellipse((7, 2, 9, 4), fill=VENOM, outline=INK)
    d.ellipse((6, 5, 10, 8), fill=VENOM, outline=INK)
    d.ellipse((4, 7, 12, 14), fill=VENOM, outline=INK)
    d.ellipse((6, 8, 10, 12), fill=VENOM_BRIGHT)
    d.point((7, 10), fill="#ffffff")

    if view == "left":
        return img.transpose(Image.Transpose.ROTATE_270)
    if view == "right":
        return img.transpose(Image.Transpose.ROTATE_90)
    if view == "up":
        return img.transpose(Image.Transpose.ROTATE_180)
    return img


def write_spider_frames_tres(path: Path) -> None:
    """Write Godot 4 SpriteFrames resource matching spider_32x32.png."""
    lines = [
        '[gd_resource type="SpriteFrames" format=3 uid="uid://wf70jo6tgcev"]',
        "",
        '[ext_resource type="Texture2D" uid="uid://175adoxcluh3" path="res://assets/sprites/spider_32x32.png" id="1_atlas"]',
        "",
    ]
    for row, direction in enumerate(DIRECTIONS):
        for col in range(11):
            lines.extend([
                f'[sub_resource type="AtlasTexture" id="AtlasTexture_{direction}_{col}"]',
                'atlas = ExtResource("1_atlas")',
                f"region = Rect2({col * 32}, {row * 32}, 32, 32)",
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
        attack_specs = ((4, 3.5), (5, 2.5), (0, 6.0))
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


def write_venom_frames_tres(path: Path) -> None:
    """Write Godot 4 SpriteFrames resource matching venom_glob_16x16.png."""
    lines = [
        '[gd_resource type="SpriteFrames" format=3 uid="uid://b2gkfq5cd8alk"]',
        "",
        '[ext_resource type="Texture2D" uid="uid://clom2qad4i7jy" path="res://assets/sprites/venom_glob_16x16.png" id="1_atlas"]',
        "",
    ]
    for col, direction in enumerate(DIRECTIONS):
        lines.extend([
            f'[sub_resource type="AtlasTexture" id="AtlasTexture_{direction}"]',
            'atlas = ExtResource("1_atlas")',
            f"region = Rect2({col * 16}, 0, 16, 16)",
            "",
        ])

    animations = [
        "{\n"
        f'"frames": [{{\n"duration": 1.0,\n"texture": SubResource("AtlasTexture_{direction}")\n}}],\n'
        '"loop": 1,\n'
        f'"name": &"venom_{direction}",\n'
        '"speed": 5.0\n'
        "}"
        for direction in DIRECTIONS
    ]
    lines.append("[resource]")
    lines.append(f"animations = [{', '.join(animations)}]")
    lines.append("")
    path.write_text("\n".join(lines), encoding="utf-8")


if __name__ == "__main__":
    atlas = Image.new("RGBA", (11 * 32, 4 * 32))
    for row, view in enumerate(DIRECTIONS):
        for pose in range(11):
            atlas.paste(spider_frame(view, pose), (pose * 32, row * 32))
    validate_mirrored_poses(atlas, 32, 32, allow_mirrored_du_x=True, exact_du_y_cols=range(4))
    atlas.save(ROOT / "assets/sprites/spider_32x32.png")
    write_spider_frames_tres(ROOT / "assets/sprites/spider_frames.tres")

    venom_strip = Image.new("RGBA", (4 * 16, 16))
    for col, view in enumerate(DIRECTIONS):
        venom_strip.paste(venom_glob_frame(view), (col * 16, 0))
    venom_strip.save(ROOT / "assets/sprites/venom_glob_16x16.png")
    write_venom_frames_tres(ROOT / "assets/sprites/venom_glob_frames.tres")
