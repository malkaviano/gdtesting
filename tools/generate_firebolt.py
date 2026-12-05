"""Draw the flickering firebolt and pack its four directional flight animations."""

import argparse
from pathlib import Path

from PIL import Image, ImageDraw

CELL = 16
DIRECTIONS = {"down": Image.Transpose.ROTATE_270, "left": Image.Transpose.ROTATE_180,
              "right": None, "up": Image.Transpose.ROTATE_90}


def draw_flame(phase):
    image = Image.new("RGBA", (CELL, CELL))
    draw = ImageDraw.Draw(image)
    tail_x, tail_y = [(1, 4), (2, 7), (1, 6)][phase]
    draw.polygon([(tail_x, tail_y), (8, 6), (6, 4), (11, 5), (14, 7), (14, 9),
                  (11, 11), (7, 11), (3, 12 - phase), (5, 9), (1, 8)],
                 fill="#c03926")
    draw.polygon([(tail_x + 1, tail_y + 1), (9, 7), (8, 5), (12, 6), (14, 8),
                  (12, 10), (7, 10), (5, 11), (7, 8)], fill="#ff8731")
    draw.ellipse((8, 6, 13, 10), fill="#ffd35b")
    draw.line((7 - phase, 7 + phase % 2, 11, 8), fill="#ffd35b")
    draw.line((10, 8, 13, 8), fill="#fff2bb")
    draw.point((11, 7), fill="#fff9dc")
    return image


def generate(out_dir):
    flames = [draw_flame(phase) for phase in range(3)]
    atlas = Image.new("RGBA", (CELL * len(flames), CELL * len(DIRECTIONS)))
    path = out_dir / "firebolt_frames.tres"
    header = path.read_text().splitlines()[0] if path.exists() else '[gd_resource type="SpriteFrames" format=3]'
    lines = [header, "", '[ext_resource type="Texture2D" path="res://assets/sprites/firebolt_16x16.png" id="atlas"]', ""]
    animations = []
    for row, (direction, rotation) in enumerate(DIRECTIONS.items()):
        frames = []
        for phase, flame in enumerate(flames):
            x, y = phase * CELL, row * CELL
            atlas.paste(flame if rotation is None else flame.transpose(rotation), (x, y))
            key = f"{direction}_{phase}"
            lines.extend([f'[sub_resource type="AtlasTexture" id="{key}"]', 'atlas = ExtResource("atlas")',
                          f'region = Rect2({x}, {y}, {CELL}, {CELL})', ""])
            frames.append(f'{{"duration": 1.0, "texture": SubResource("{key}")}}')
        animations.append(f'{{"name": &"firebolt_{direction}", "speed": 13.0, "loop": true, "frames": [{", ".join(frames)}]}}')
    out_dir.mkdir(parents=True, exist_ok=True)
    atlas.save(out_dir / "firebolt_16x16.png")
    path.write_text("\n".join([*lines, "[resource]", "animations = [" + ",\n".join(animations) + "]", ""]))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out-dir", type=Path, default=Path(__file__).resolve().parents[1] / "assets/sprites")
    generate(parser.parse_args().out_dir)
