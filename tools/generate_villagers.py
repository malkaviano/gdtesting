"""Build four-direction village pawns on the unarmed character's foot pivot."""
import argparse
import sys
from pathlib import Path

from PIL import Image, ImageColor, ImageDraw

from generate_helmets import DIRECTIONS, HOOD_PAL, _build_strip, _draw_hood
from moveset_rig import SPRITES_DIR, write_png_checked
from symmetry import validate_mirrored_poses

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import generate_atlas as rig


CELL = 32
ADULT_POSES = {"down": rig.make_down_frame, "left": rig.make_left_frame, "up": rig.make_up_frame}


def stamp(image, x, y, rows, colors):
    for dy, row in enumerate(rows):
        for dx, key in enumerate(row):
            if key != ".":
                image.putpixel((x + dx, y + dy), ImageColor.getcolor(colors[key], "RGBA"))


def recolor(image, palette, **changes):
    colors = {palette[key]: ImageColor.getcolor(color, "RGBA") for key, color in changes.items()}
    pixels = image.load()
    for y in range(image.height):
        for x in range(image.width):
            pixels[x, y] = colors.get(pixels[x, y], pixels[x, y])


def farmer(image, view, bob):
    recolor(image, rig.PAL, out_cloth="#28382b", tunic_hi="#aec961", tunic_mid="#729945",
            tunic_shd="#466636", tunic_far="#30482f", hair_hi="#f5c570", hair_mid="#d69442",
            hair_shd="#965332", hair_deep="#623529", pant_hi="#ad8050", pant_mid="#876044",
            pant_shd="#57322e", cream_hi="#f39856", cream_shd="#b74431")
    # Wide woven brim, russet ribbon and a red neckerchief.
    stamp(image, 5, 1 + bob, [
        ".......xxxxxxxx.......",
        ".....xxhhlhllssxx.....",
        "....xlhhlhlhllsssx....",
        "....xhlhlhlhlssdsx....",
        "....xrrrrrrrbbbbsx....",
        "..xxdbbbbbbbbbbbbdxx..",
        ".xlhhhlhlhllsllslssdx.",
        "xhhlhlhllsllslslsdsddx",
        "xsslllllslslslsdsdddbx",
        ".xxxxxxxxxxxxxxxxxxxx.",
    ], dict(x="#57322a", h="#ffed98", l="#f6c65e", s="#d89237", d="#a4562d",
            r="#e25839", b="#8d3027"))
    scarf = {"down": ["rrrhhrrs", ".rrhhss.", "..rrss..", "...rs..."],
             "up": ["rrrhhrrs", "..rrss.."], "left": ["rrhrrs", "rs..rs"]}[view]
    stamp(image, 13 if view == "left" else 12, 16 + bob, scarf,
          dict(h="#ffad55", r="#dd4930", s="#90312a"))


def smith(image, view, bob):
    recolor(image, rig.PAL, hair_hi="#777483", hair_mid="#464155", hair_shd="#312939",
            hair_deep="#231c2d", out_hair="#1f1726", skin_hi="#df965e", skin_mid="#b66542",
            skin_shd="#914235", skin_far="#74342e", blush="#b54c35", tunic_hi="#e0c4a0",
            tunic_mid="#b79a7b", tunic_shd="#867061", tunic_far="#5c4b4c", out_cloth="#38232c")
    # The apron sits under the swinging arms in profile.
    leather = dict(x="#361e25", s="#62302a", m="#934329", h="#c56937", g="#ffcf64")
    if view == "down":
        stamp(image, 11, 16 + bob, [
            ".s......s.", ".sgmmmmgs.", ".shhmmmms.", ".shhhhmsx.", ".shhmmmsx.",
            "xssggssssx", "xhhmmmmsmx", "xhmmsmmmms", "xmmsmmmssx", "xxxxxxxxxx",
        ], leather)
    elif view == "up":
        stamp(image, 12, 16 + bob, ["s......s", ".s....s.", "..s..s..", "...ss...",
                                    "..shhs..", ".s....s."], leather)
    else:
        stamp(image, 12, 22 + bob, ["xs", "xmh", "xms", "xxx"], leather)

    # Iron-grey beard, tied copper headband and rivet.
    draw = ImageDraw.Draw(image)
    draw.line((10, 7 + bob, 21, 7 + bob), "#f3883f")
    draw.line((10, 8 + bob, 21, 8 + bob), "#963a26")
    draw.point((18, 7 + bob), "#ffe19b")
    beard = dict(x="#231b2b", s="#332d40", m="#51495a", h="#827b84")
    if view == "down":
        stamp(image, 10, 12 + bob, [
            "xs........sx", "xms.hmmh.msx", ".shmm..mmms.", ".xmhhmmmmsx.",
            "..xsmmhmss..", "...xsmmsx...", "....xxxx....",
        ], beard)
    elif view == "left":
        stamp(image, 9, 13 + bob, [".hm..ms", "xmmhmms", "xmhmmss", "xmmmssx",
                                   "xsmssx.", ".xxx..."], beard)


HOOD = _build_strip(_draw_hood)
recolor(HOOD, HOOD_PAL, out="#261e3c", deep="#362752", shd="#533b78",
        mid="#7956a4", hi="#b58dd4", trim="#f7c166")


def hooded_clerk(image, view, bob):
    recolor(image, rig.PAL, out_cloth="#291f43", tunic_hi="#aa89cb", tunic_mid="#77579c",
            tunic_shd="#553975", tunic_far="#392751", hair_mid="#584257", hair_shd="#36253f",
            cream_hi="#ffe0a0", cream_shd="#d09552")
    x = DIRECTIONS.index(view) * CELL
    image.alpha_composite(HOOD, (0, bob), (x, 0, x + CELL, CELL))
    # A long robe, gilt edging and a small book in a red leather binding.
    hem = ["xhhmmssx", "xhmmsssx", "xggggggx", "xxxxxxxx"] if view == "left" else [
        "xhmhhmmssmmx", "xhmhmmmsmmsx", "xhmmhmmsmssx", "xggggggggggx", "xxxxxxxxxxxx"]
    stamp(image, 12 if view == "left" else 10, 22 + bob, hem,
          dict(x="#2a2142", h="#9575bb", m="#694984", s="#4a3064", g="#db9c50"))
    if view != "up":
        draw = ImageDraw.Draw(image)
        draw.line((13, 16 + bob, 17, 20 + bob), "#653345")
        stamp(image, 17 if view == "left" else 14, 18 + bob,
              ["xxxxxx", "xwwwwx", "xrrrrx", "xrggsx", "xrgrsx", "xrrrsx", "xxxxxx"],
              dict(x="#421d31", w="#fff0be", r="#b43341", s="#80243a", g="#ffd570"))


def child(view, pose, bob):
    """Short steps and an oversized head on a native 21-pixel silhouette."""
    image = Image.new("RGBA", (CELL, CELL))
    ink = dict(x="#342031", d="#662e30", m="#a54b32", h="#e78643", f="#ffce99",
               s="#da865f", e="#201f3a", w="#fff7d8", r="#de3943", b="#89243a",
               y="#ffd35c", p="#3b435d", t="#309ea6", a="#81e3cd", k="#185064")
    draw = ImageDraw.Draw(image)
    draw.ellipse((11, 28, 20, 30), rig.PAL["shd_in"])
    side = view == "left"
    stride = (0, 1, 0, -1)[pose]
    for sign in (-1, 1):
        dx = sign * (3 * stride if side else 2)
        lift = int((sign == stride) or (pose == 2 and sign == 1))
        boot = "xddx" if side and sign < 0 else "xhdx"
        stamp(image, 14 + dx, 26 - lift, ["xppx", "xppx", "xmmx", boot, "xxxx"], ink)
    stamp(image, 11, 20 + bob, [
        "..xxxxxx..", ".xaaaaatx.", ".xattattx.", ".xtttttkx.", ".xattktkx.",
        ".xtttktkx.", ".xxxxxxxx.",
    ], ink)
    for sign in ([1] if side else [-1, 1]):
        dx = 2 * stride if side else sign * 4
        stamp(image, 14 + dx, 21 + bob + (0 if side else sign * stride),
              [".xx.", "xatx", "xtkx", "xfsx", ".xx."], ink)
    stamp(image, 11, 20 + bob, [".rrrrrrbb.", "..yyrrbb..", "....rb...."], ink)
    head = [
        "....xxxx....", "..xxhhhhxx..", ".xhhhmhhmmx.", "xhhmhhmmmmdx",
        "xmmmhmmdmmdx", "xmdmmmdmdddx",
    ] + {
        "down": ["xdffsffsffdx", "xffweffewffx", "xsfseffesfsx", ".xssffffssx.",
                 "..xsfssfsx..", "...xxxxxx..."],
        "left": ["xfssffmmdddx", "xfewffsdmmdx", "xfefsssdmdx.", "xssffsdmdx..",
                 ".xsfssddx...", "..xxxxxx...."],
        "up": ["xmmhmmdmmdmx", "xmdmmmdmmddx", "xdmmdmddmddx", ".xddmddmddx.",
               "..xddddddx..", "...xxxxxx..."],
    }[view]
    stamp(image, 10, 10 + bob, head, ink)
    stamp(image, 18, 10 + bob, [".xx.xx.", "xrrxrrx", "xrryrrx", ".bb.bb."], ink)
    return image


COSTUMES = {"farmer": farmer, "smith": smith, "hooded_clerk": hooded_clerk}


def frame(role, view, column):
    if view == "right":
        return frame(role, "left", column).transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    pose = column if column < 4 else 0
    bob = -(pose % 2)
    if role == "child":
        image = child(view, pose, bob)
    else:
        image = ADULT_POSES[view](pose)
        COSTUMES[role](image, view, bob)
    if column == 4:
        # Settle the shoulders by one pixel while keeping the feet planted.
        image.paste(image.crop((0, 0, CELL, 26)), (0, 1))
    return image


def write_frames(path, atlas, fps):
    lines = ['[gd_resource type="SpriteFrames" format=3]', "",
             f'[ext_resource type="Texture2D" path="res://assets/sprites/{atlas}" id="atlas"]', ""]
    animations = []
    for row, view in enumerate(DIRECTIONS):
        for col in range(5):
            lines.extend([f'[sub_resource type="AtlasTexture" id="{view}_{col}"]',
                          'atlas = ExtResource("atlas")',
                          f'region = Rect2({col * CELL}, {row * CELL}, {CELL}, {CELL})', ""])
        for name, poses, speed in (("idle", (0, 4), 2), ("walk", (1, 2, 3, 0), fps)):
            frames = ", ".join(f'{{"duration": 1.0, "texture": SubResource("{view}_{i}")}}' for i in poses)
            animations.append(f'{{"name": &"{name}_{view}", "speed": {speed}.0, "loop": true, "frames": [{frames}]}}')
    lines.extend(["[resource]", "animations = [" + ",\n".join(animations) + "]", ""])
    path.write_text("\n".join(lines))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out-dir", type=Path, default=SPRITES_DIR)
    parser.add_argument("--replace", action="store_true")
    args = parser.parse_args()
    for role in (*COSTUMES, "child"):
        atlas = Image.new("RGBA", (5 * CELL, 4 * CELL))
        for row, view in enumerate(DIRECTIONS):
            for col in range(5):
                atlas.paste(frame(role, view, col), (col * CELL, row * CELL))
        validate_mirrored_poses(atlas, CELL, CELL)
        path = write_png_checked(atlas, args.out_dir / f"{role}_32x32.png", replace=args.replace)
        write_frames(args.out_dir / f"{role}_frames.tres", path.name, 10 if role == "child" else 7)


if __name__ == "__main__":
    main()
