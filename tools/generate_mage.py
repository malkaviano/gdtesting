"""Draw the mage's idle, walking, and staff-casting poses and pack their Godot animations."""

import argparse
from pathlib import Path

from PIL import Image, ImageDraw

from moveset_rig import SPRITES_DIR, write_png_checked
from palette import PAL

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


POSES = [(pose, 0) for pose in range(len(SIDE))] + [(0, -1), (0, 1)]


def write_frames(path, atlas_name):
    header = '[gd_resource type="SpriteFrames" format=3]'
    if path.exists():
        header = path.read_text().splitlines()[0]
    lines = [header, "", f'[ext_resource type="Texture2D" path="res://assets/sprites/{atlas_name}" id="atlas"]', ""]
    animations = []
    for row, view in enumerate(DIRECTIONS):
        for col in range(len(POSES)):
            lines.extend([f'[sub_resource type="AtlasTexture" id="{view}_{col}"]',
                          'atlas = ExtResource("atlas")',
                          f'region = Rect2({col * CELL}, {row * CELL}, {CELL}, {CELL})', ""])
        for name, poses, loop, fps in (
            ("idle", [(0, 1.0)], "true", 5),
            ("walk", [(6, 1.0), (0, 1.0), (7, 1.0), (0, 1.0)], "true", 8),
            ("cast", [(1, 1.0), (2, 1.8), (3, 1.4), (4, 1.0), (5, 1.0)], "false", 9),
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
    atlas = Image.new("RGBA", (CELL * len(POSES), CELL * len(DIRECTIONS)))
    for row, view in enumerate(DIRECTIONS):
        for col, (pose, stride) in enumerate(POSES):
            atlas.paste(draw_pose(view, pose, stride), (CELL * col, CELL * row))
    path = write_png_checked(atlas, args.out_dir / "mage_64x64.png", replace=args.replace)
    write_frames(args.out_dir / "mage_frames.tres", path.name)


if __name__ == "__main__":
    main()
