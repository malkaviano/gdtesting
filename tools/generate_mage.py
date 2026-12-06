"""Draw the mage's idle, walking, staff-casting, and humanoid collapse death poses and pack their Godot animations."""

import argparse
from pathlib import Path

from PIL import Image, ImageDraw

from moveset_rig import SPRITES_DIR, write_png_checked
from palette import PAL
from symmetry import validate_mirrored_poses

DIRECTIONS = ("down", "left", "right", "up")
CELL = 64
# Each pose places the grip and crystal independently in side, front, and back views.
# The staff shortens on screen as it tips toward the viewer.
SIDE = (
    ((40, 32), (44, 15)), ((37, 29), (35, 12)), ((35, 23), (29, 7)),
    ((44, 30), (60, 22)), ((42, 32), (56, 22)), ((40, 32), (49, 17)),
)
FRONT = (
    ((41, 32), (44, 15)), ((40, 29), (44, 12)), ((38, 24), (40, 7)),
    ((38, 35), (40, 42)), ((39, 34), (42, 35)), ((40, 32), (44, 21)),
)
BACK = (
    ((23, 32), (20, 15)), ((24, 29), (20, 12)), ((25, 24), (23, 7)),
    ((25, 28), (22, 16)), ((25, 29), (22, 15)), ((24, 31), (20, 15)),
)

COLORS = {
    "x": PAL["out_dark"], "k": "#30304e", "p": "#514770", "v": "#776899",
    "l": "#a29ac4", "t": "#226466", "a": "#3e9b94", "j": "#86d8bf",
    "g": "#d39b50", "y": "#ffe29a", "b": "#76515b", "s": PAL["skin_mid"],
    "h": PAL["skin_hi"], "d": PAL["skin_far"], "w": "#e5dcc9", "e": "#9ea6ab",
    "r": "#8c2832", "m": "#591822",
}

# A mantled robe, a broad folded hat, and a different head silhouette for each view.
ROBE = (
    ".....xxxxx.....", "...xvvvpppkx...", "..xllvvvpppkx..", ".xavvvvpppppkx.",
    ".xtaaagggggtkx.", "..xttjtttaatk..", "..xppatppktkx..", "..xvpjatpktkx..",
    "..xvpjatpkppx..", ".xvvpatppkkpkx.", ".xvppatppkkpkx.", ".xvppgtppkppkx.",
    "xvvppatppkpppkx", "xppppatppkpppkx", "xggggytgggggbbx", ".xxxxxxxxxxxxx.",
)
ROBE_SIDE = (
    ".....xxxxxx....", "....xvvvpppx...", "...xllvvvppkx..", "..xvvvpppvpkx..",
    "..xgggggggbkx..", "..xvvvvpppatx..", "..xvvvppppatx..", "..xvvvpppjatx..",
    "..xvvpppvpatx..", ".xvvvppvppatk..", ".xvvppvpppatkx.", "xvvvppvpppgpkx.",
    "xvvppvppppatkx.", "xvppvpppkpatkx.", "xgggggbbggygbx.", ".xxxxxxxxxxxx..",
)
CLOAK_BACK = (
    ".....xxxxx.....", "...xvvvpppkx...", "..xllvvvpppkx..", ".xvvvvvvppppkx.",
    ".xgvvvvppppgkx.", "..xgggggggbkx..", "..xvvppvpppkx..", "..xvvppvpppkx..",
    "..xvvpplpppkx..", ".xvvvppvppppkx.", ".xvvvppjppppkx.", ".xvvppjgappkkx.",
    "xvvppppjpppkkkx", "xvppppppppkkpkx", "xgggggggggggbbx", ".xxxxxxxxxxxxx.",
)
FACE = (
    "...xxxxxxx...", "..xeeeedddx..", "..xedssssdex.", ".xeesxssxssex",
    "..xesdshsdex.", "...xewwwweex.", "....xewwweex.", ".....xewwex..", "......xwex...",
)
PROFILE = (
    "..xxxxxxx...", ".xeeeedssx..", "xewweedsssx.", "xewweedsxsx.", ".xeeeddshhsx",
    "..xeeeswwex.", "...xewwwex..", "....xewwex..", ".....xewx...",
)
HAIR_BACK = (
    "..xxxxxxxxx..", ".xeeewwweeeex", ".xewwewweeeex", "xewwwewweeeex",
    ".xweewweeeex.", "..xeeeweeex..", "...xeexeex...", "....xx.xx....",
)
HAT = (
    ".....xxxx..........", "...xvvvppxx........", "..xvxxlvvppx.......",
    "..xx..xvvvppx......", "......xvvvvppx.....", ".....xvvvvvpppx....",
    ".....xvvvpppppkx...", "....xgggggggggbx...", "..xxvvpppygppppkxx.",
    "xllvvvvvvppppppppkx", ".xxvvvvppppppkkkxx.", "...xxxxxxxxxxxxx...",
)


def stamp(draw, x, y, rows):
    for dy, row in enumerate(rows):
        for dx, pixel in enumerate(row):
            if pixel != ".":
                draw.point((x + dx, y + dy), fill=COLORS[pixel])


def draw_staff(draw, grip, tip):
    gx, gy = grip
    tx, ty = tip
    tail = (gx - round((tx - gx) * 0.65), gy - round((ty - gy) * 0.65))
    draw.line([tail, grip, tip], fill="#402c37", width=3)
    draw.line([tail, tip], fill="#bd8758")
    draw.line([(tx - 2, ty), (tx, ty + 3), (tx + 2, ty)], fill="#e7b567")
    draw.polygon([(tx, ty - 3), (tx + 2, ty), (tx, ty + 2), (tx - 2, ty)], fill="#257776")
    draw.line([(tx, ty - 2), (tx - 1, ty)], fill="#baf8dc")


def draw_arm(draw, shoulder, grip):
    gx, gy = grip
    draw.line([shoulder, grip], fill=COLORS["x"], width=5)
    draw.line([shoulder, grip], fill=COLORS["v"], width=3)
    draw.rectangle((gx - 2, gy - 1, gx, gy + 1), fill=COLORS["g"])
    draw.rectangle((gx, gy - 1, gx + 1, gy + 1), fill=COLORS["d"])
    draw.point((gx, gy - 1), fill=COLORS["h"])


def draw_pose(view, pose, stride=0):
    if view == "left":
        return draw_pose("right", pose, stride).transpose(Image.Transpose.FLIP_LEFT_RIGHT)

    image = Image.new("RGBA", (CELL, CELL))
    draw = ImageDraw.Draw(image)
    draw.ellipse((23, 42, 41, 46), fill=PAL["shd_out"])
    draw.ellipse((26, 43, 39, 45), fill=PAL["shd_in"])
    dx = stride if view == "right" else 0
    dy = stride if view != "right" else 0
    draw.rectangle((27 - dx, 43 - dy, 30 - dx, 45 - dy), fill=PAL["out_boot"])
    draw.rectangle((34 + dx, 43 + dy, 37 + dx, 45 + dy), fill=PAL["out_boot"])
    draw.line((27 - dx, 44 - dy, 29 - dx, 44 - dy), fill="#876052")
    draw.line((35 + dx, 44 + dy, 37 + dx, 44 + dy), fill="#876052")

    grip, tip = {"right": SIDE, "down": FRONT, "up": BACK}[view][pose]
    lean = (0, -1, -2, 2, 1, 0)[pose] if view == "right" else 0
    bob = (0, 1, -1, 1, 0, 0)[pose]
    bob -= abs(stride)
    grip = (grip[0] + stride, grip[1] - abs(stride))
    tip = (tip[0] + stride, tip[1] - abs(stride))
    shoulder = (33 + lean, 30 + bob)
    if view == "up":
        draw_staff(draw, grip, tip)
        draw_arm(draw, (28, 30 + bob), grip)

    robe = {"down": ROBE, "right": ROBE_SIDE, "up": CLOAK_BACK}[view]
    stamp(draw, 25, 29, robe)
    if view == "down":
        draw.line([(27, 31), (25, 35), (28, 36)], fill=COLORS["k"], width=3)
        draw.point((28, 35), fill=COLORS["s"])
    face = {"down": FACE, "right": PROFILE, "up": HAIR_BACK}[view]
    stamp(draw, 26 + lean, 22 + bob, face)
    stamp(draw, 21 + lean, 13 + bob, HAT)
    if view != "up":
        draw_staff(draw, grip, tip)
        draw_arm(draw, shoulder, grip)
    return image


def draw_fallen_hat(draw, x, y):
    # Compact sideways knocked-off pointed wizard hat lying flat on the floor.
    draw.polygon([(x + 9, y + 4), (x + 1, y + 3), (x + 8, y + 7)], fill=COLORS["x"])
    draw.polygon([(x + 8, y + 5), (x + 2, y + 3), (x + 8, y + 6)], fill=COLORS["p"])
    draw.line([(x + 9, y + 2), (x + 7, y + 8)], fill=COLORS["x"], width=3)
    draw.line([(x + 9, y + 3), (x + 8, y + 7)], fill=COLORS["v"], width=2)
    draw.line([(x + 8, y + 3), (x + 8, y + 7)], fill=COLORS["g"])


def draw_death_pose(view, step):
    if view == "left":
        return draw_death_pose("right", step).transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    if view == "up":
        img = draw_death_pose("down", step).transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        draw = ImageDraw.Draw(img)
        if step == 0:
            # Repaint back cloak & silver back hair over flipped down stagger.
            stamp(draw, 25, 32, CLOAK_BACK)
            stamp(draw, 25, 25, HAIR_BACK)
            stamp(draw, 21, 15, HAT)
        elif step == 1:
            draw.ellipse((23, 30, 39, 43), fill=COLORS["p"], outline=COLORS["x"])
            draw.ellipse((26, 32, 35, 39), fill=COLORS["v"])
            draw.ellipse((35, 29, 44, 38), fill=COLORS["e"], outline=COLORS["x"])
            draw.ellipse((36, 30, 42, 35), fill=COLORS["w"])
        else:
            dy = 1 if step == 4 else 0
            # Sprawled back robe + silver back hair covering entire head region cleanly.
            draw.ellipse((20, 35 + dy, 37, 44 + dy), fill=COLORS["p"], outline=COLORS["x"])
            draw.line([(24, 36 + dy), (32, 43 + dy)], fill=COLORS["g"], width=2)
            draw.ellipse((34, 35 + dy, 45, 44 + dy), fill=COLORS["e"], outline=COLORS["x"])
            draw.ellipse((36, 36 + dy, 42, 41 + dy), fill=COLORS["w"])
        return img

    image = Image.new("RGBA", (CELL, CELL))
    draw = ImageDraw.Draw(image)
    side = view == "right"

    if step == 0:
        # Step 0 (col 8): stagger & knees buckle, hat lifts slightly, staff tilts loose.
        draw.ellipse((22, 42, 42, 47), fill=PAL["shd_out"])
        draw.ellipse((25, 43, 39, 45), fill=PAL["shd_in"])
        draw.rectangle((26, 43, 30, 46), fill=PAL["out_boot"])
        draw.rectangle((34, 43, 38, 46), fill=PAL["out_boot"])
        draw.line((26, 44, 29, 44), fill="#876052")
        draw.line((35, 44, 37, 44), fill="#876052")
        lean = -2 if side else 0
        draw_staff(draw, (38 if side else 40, 35), (49 if side else 48, 20))
        stamp(draw, 25, 32, ROBE_SIDE if side else ROBE)
        draw.rectangle((29, 36, 33, 38), fill=COLORS["r"])
        stamp(draw, 26 + lean, 25, PROFILE if side else FACE)
        stamp(draw, 21 + lean, 15, HAT)
        draw_arm(draw, (32 + lean, 33), (38 if side else 40, 35))
        return image

    if step == 1:
        # Step 1 (col 9): toppling sideways/backward ~45 deg; hat slips, staff drops in front.
        draw.ellipse((19, 42, 46, 47), fill=PAL["shd_out"])
        draw.ellipse((20, 44, 32, 47), fill=COLORS["m"])
        draw.rectangle((36, 42, 40, 45), fill=PAL["out_boot"])
        draw.rectangle((40, 43, 44, 46), fill=PAL["out_boot"])
        # Leaning robed torso.
        draw.ellipse((25, 30, 41, 43), fill=COLORS["p"], outline=COLORS["x"])
        draw.ellipse((27, 32, 37, 40), fill=COLORS["v"])
        draw.line([(29, 36), (36, 34)], fill=COLORS["g"])
        draw.point((32, 37), fill=COLORS["r"])
        # Tilting head + beard.
        draw.ellipse((19, 29, 28, 38), fill=COLORS["e"], outline=COLORS["x"])
        draw.rectangle((20, 33, 24, 37), fill=COLORS["s"])
        draw.rectangle((21, 35, 25, 38), fill=COLORS["w"])
        draw_fallen_hat(draw, 11, 25)
        draw_arm(draw, (30, 35), (34, 39))
        # Dropped tilted staff in front of torso so wooden shaft & crystal stay readable.
        draw.line([(20, 46), (45, 39)], fill="#402c37", width=3)
        draw.line([(20, 46), (45, 39)], fill="#bd8758")
        draw.polygon([(46, 37), (48, 39), (46, 41), (44, 39)], fill="#257776")
        return image

    # Steps 2..4 (cols 10..12): floor impact -> settle -> permanent fallen mage corpse.
    dy = 1 if step == 4 else 0
    hat_x = 10 if step == 2 else (9 if step == 3 else 8)
    hat_y = 30 if step == 2 else (35 if step == 3 else 36)
    draw.ellipse((11, 42, 51, 49), fill=PAL["shd_out"])
    if step >= 3:
        draw.ellipse((23, 43, 39, 47), fill=COLORS["m"])
        draw.ellipse((26, 44, 35, 46), fill=COLORS["r"])

    # Separated boots sticking out at the right end of the fallen robe.
    draw.rectangle((42, 37 + dy, 46, 40 + dy), fill=PAL["out_boot"])
    draw.rectangle((42, 41 + dy, 46, 44 + dy), fill=PAL["out_boot"])
    draw.point((44, 38 + dy), fill="#876052")
    draw.point((44, 42 + dy), fill="#876052")

    # Full-width horizontal robed torso lying on dirt.
    draw.ellipse((27, 35 + dy, 44, 44 + dy), fill=COLORS["p"], outline=COLORS["x"])
    draw.ellipse((30, 36 + dy, 41, 41 + dy), fill=COLORS["v"])
    draw.line([(36, 36 + dy), (36, 43 + dy)], fill=COLORS["g"], width=2)
    draw.point((33, 38 + dy), fill=COLORS["a"])
    if step >= 3:
        draw.point((31, 40 + dy), fill=COLORS["r"])
    draw_arm(draw, (32, 39 + dy), (33, 43 + dy))

    # Fallen grey-bearded head resting on dirt.
    draw.ellipse((19, 35 + dy, 29, 44 + dy), fill=COLORS["e"], outline=COLORS["x"])
    draw.rectangle((21, 39 + dy, 25, 42 + dy), fill=COLORS["s"])
    draw.rectangle((22, 41 + dy, 26, 44 + dy), fill=COLORS["w"])
    draw.point((23, 39 + dy), fill=COLORS["x"])

    # Pointed wizard hat knocked onto the dirt beside the head.
    draw_fallen_hat(draw, hat_x, hat_y)

    # Dropped arcane staff lying clearly in front on the dirt (shaft + glowing teal crystal visible).
    sy = 46 + dy
    draw.line([(20, sy), (46, sy - 2)], fill="#402c37", width=3)
    draw.line([(20, sy), (46, sy - 2)], fill="#bd8758")
    draw.polygon([(47, sy - 4), (49, sy - 2), (47, sy), (45, sy - 2)], fill="#257776")
    draw.point((47, sy - 3), fill="#86d8bf")
    return image


POSES = [(pose, 0) for pose in range(len(SIDE))] + [(0, -1), (0, 1)]
DEATH_COLUMNS = 5
TOTAL_COLUMNS = len(POSES) + DEATH_COLUMNS


def write_frames(path, atlas_name):
    header = '[gd_resource type="SpriteFrames" format=3]'
    ext_line = f'[ext_resource type="Texture2D" path="res://assets/sprites/{atlas_name}" id="atlas"]'
    if path.exists():
        existing = path.read_text().splitlines()
        header = existing[0]
        for line in existing[1:6]:
            if line.startswith('[ext_resource '):
                ext_line = line
                break
    lines = [header, "", ext_line, ""]
    animations = []
    for row, view in enumerate(DIRECTIONS):
        for col in range(TOTAL_COLUMNS):
            lines.extend([f'[sub_resource type="AtlasTexture" id="{view}_{col}"]',
                          'atlas = ExtResource("atlas")',
                          f'region = Rect2({col * CELL}, {row * CELL}, {CELL}, {CELL})', ""])
        for name, poses, loop, fps in (
            ("idle", [(0, 1.0)], "true", 5),
            ("walk", [(6, 1.0), (0, 1.0), (7, 1.0), (0, 1.0)], "true", 8),
            ("cast", [(1, 1.0), (2, 1.8), (3, 1.4), (4, 1.0), (5, 1.0)], "false", 9),
            ("death", [(8, 1.0), (9, 1.0), (10, 1.1), (11, 1.1), (12, 1.0)], "false", 10),
        ):
            frames = ", ".join(f'{{"duration": {duration}, "texture": SubResource("{view}_{col}")}}'
                               for col, duration in poses)
            animations.append(f'{{"name": &"{name}_{view}", "speed": {fps}.0, "loop": {loop}, "frames": [{frames}]}}')
    lines.extend(["[resource]", "animations = [" + ",\n".join(animations) + "]", ""])
    path.write_text("\n".join(lines))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out-dir", type=Path, default=SPRITES_DIR)
    parser.add_argument("--replace", action="store_true")
    args = parser.parse_args()
    atlas = Image.new("RGBA", (CELL * TOTAL_COLUMNS, CELL * len(DIRECTIONS)))
    for row, view in enumerate(DIRECTIONS):
        for col, (pose, stride) in enumerate(POSES):
            atlas.paste(draw_pose(view, pose, stride), (CELL * col, CELL * row))
        for step in range(DEATH_COLUMNS):
            col = len(POSES) + step
            atlas.paste(draw_death_pose(view, step), (CELL * col, CELL * row))
    validate_mirrored_poses(atlas, CELL, CELL, allow_mirrored_du_x=True, du_cols=range(len(POSES), TOTAL_COLUMNS))
    path = write_png_checked(atlas, args.out_dir / "mage_64x64.png", replace=args.replace)
    write_frames(args.out_dir / "mage_frames.tres", path.name)


if __name__ == "__main__":
    main()
