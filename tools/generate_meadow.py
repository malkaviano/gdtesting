"""Build the Meadow terrain atlas, Godot terrain rules and painted path scenes."""

import base64
import math
import random
import struct
from io import BytesIO
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
SPRITES = ROOT / "assets/sprites"
TERRAIN = ROOT / "scenes/terrain"
SIZE = 16
# Clockwise from east. Each corner lies between two consecutive sides.
PEERS = (
    "right_side", "bottom_right_corner", "bottom_side", "bottom_left_corner",
    "left_side", "top_left_corner", "top_side", "top_right_corner",
)
OFFSETS = ((1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1))


def connected_mask(mask):
    """Only four filled cells can share a dirt corner."""
    for i in range(1, 8, 2):
        if not (mask & (1 << (i - 1)) and mask & (1 << ((i + 1) % 8))):
            mask &= ~(1 << i)
    return mask


MASKS = [m for m in range(256) if connected_mask(m) == m]


def grass_texture():
    """Scatter low-contrast patches and blade clusters across a seamless field."""
    rng = random.Random(731)
    width = 512
    image = Image.new("RGB", (width, width), "#608445")
    draw = ImageDraw.Draw(image)
    for _ in range(350):
        x, y = rng.randrange(width), rng.randrange(width)
        color = rng.choice(("#5c8044", "#668947", "#618646", "#587d43"))
        for _ in range(12):
            cx = (x + rng.randint(-17, 17)) % width
            cy = (y + rng.randint(-7, 7)) % width
            rx, ry = rng.randint(3, 12), rng.randint(1, 4)
            for px in (cx, cx - width, cx + width):
                for py in (cy, cy - width, cy + width):
                    draw.ellipse((px - rx, py - ry, px + rx, py + ry), color)

    for _ in range(1800):
        x, y = rng.randrange(width), rng.randrange(width)
        color = rng.choice(("#4f7540", "#71934b", "#799c50"))
        draw.line((x, y, x + rng.randrange(3), y), color)
        if rng.randrange(4) == 0:
            draw.line((x, y, x - 1, y - 2), color)
            draw.point((x + 2, y - 1), color)
            draw.line((x - 2, y + 1, x + 2, y + 1), "#53783f")
    return image


def dirt_tile(mask, variant):
    """Round each quadrant according to its two sides and shared corner."""
    rng = random.Random(mask * 100 + variant)
    tile = Image.new("RGBA", (SIZE, SIZE))
    draw = ImageDraw.Draw(tile)
    draw.rectangle((0, 0, 15, 15), "#987653")
    for _ in range(13):
        x, y = rng.randrange(SIZE), rng.randrange(SIZE)
        color = rng.choice(("#91704f", "#a58159", "#876749", "#ae8c62"))
        draw.line((x, y, x + rng.randrange(4), y), color)
    if rng.randrange(3) == 0:
        x, y = rng.randint(3, 12), rng.randint(3, 12)
        draw.line((x - 1, y, x + 1, y), "#795d48")
        draw.line((x, y - 1, x + 1, y - 1), "#c29e70")

    # Vary the width along straight runs, tapering the offset to zero at seams.
    offsets = [rng.uniform(-1.4, 0.95) for _ in range(4)]
    for y in range(SIZE):
        for x in range(SIZE):
            dx, dy = min(x, 15 - x), min(y, 15 - y)
            horizontal = mask & (1 if x >= 8 else 16)
            vertical = mask & (4 if y >= 8 else 64)
            corner = (2 if x >= 8 else 8) if y >= 8 else (128 if x >= 8 else 32)
            if mask & corner:
                continue
            if horizontal and vertical:
                # The inside of a turn arcs into both straight edges.
                depth = math.hypot(dx, dy) - 2
            elif horizontal or vertical:
                if horizontal:
                    depth = dy - 2 + offsets[y // 8] * dx / 7
                else:
                    depth = dx - 2 + offsets[2 + x // 8] * dy / 7
            else:
                depth = 5.6 - math.hypot(7.5 - dx, 7.5 - dy)
            # Keep the outermost samples aligned across neighboring cells.
            if dx and dy:
                depth += rng.uniform(-1.5, 1.5)
            if depth < -1:
                tile.putpixel((x, y), (0, 0, 0, 0))
            elif depth < 0:
                draw.point((x, y), "#83643e90")
            elif depth < 1.3:
                draw.point((x, y), rng.choice(("#856345", "#896c51", "#93704e")))
    # A few bent blades break up the boundary where grass meets soil.
    for x in range(2, 14):
        for y in range(2, 14):
            if tile.getpixel((x, y))[3] == 144 and rng.randrange(8) == 0:
                draw.line((x - 1, y, x + 1, y), "#4f7138")
                draw.line((x, y, x - 1, y - 2), "#789947")
                draw.point((x + 1, y - 1), "#87a54a")
    # Check the center of each side and every corner against Godot's peering bits.
    samples = {-1: 0, 0: SIZE // 2, 1: SIZE - 1}
    for bit, (dx, dy) in enumerate(OFFSETS):
        alpha = tile.getpixel((samples[dx], samples[dy]))[3]
        if alpha != (255 if mask & (1 << bit) else 0):
            raise ValueError(f"Invalid {PEERS[bit]} edge on mask {mask}, variant {variant}")
    return tile


def build_tileset():
    """Share the same mask order between the atlas, native Terrains and map baker."""
    # Extra art for straight stretches, wide shoulders and open ground.
    repeated = {17, 68, 31, 124, 241, 199, 255}
    masks = [m for m in MASKS for _ in range(3 if m in repeated else 1)]
    atlas = Image.new("RGBA", (16 * SIZE, math.ceil(len(masks) / 16) * SIZE))
    lines = [
        '[gd_resource type="TileSet" format=3]', '',
        '[ext_resource type="Texture2D" path="res://assets/sprites/meadow_dirt_16x16.png" id="dirt"]', '',
        '[sub_resource type="TileSetAtlasSource" id="atlas"]',
        'texture = ExtResource("dirt")',
    ]
    variants = {m: [] for m in MASKS}
    for index, mask in enumerate(masks):
        x, y = index % 16, index // 16
        variant = len(variants[mask])
        variants[mask].append((x, y))
        atlas.paste(dirt_tile(mask, variant), (x * SIZE, y * SIZE))
        key = f"{x}:{y}/0"
        lines.extend((f"{key} = 0", f"{key}/terrain_set = 0", f"{key}/terrain = 0"))
        for bit, name in enumerate(PEERS):
            if mask & (1 << bit):
                lines.append(f"{key}/terrains_peering_bit/{name} = 0")
    lines.extend((
        '', '[resource]', 'terrain_set_0/mode = 0',
        'terrain_set_0/terrain_0/name = "Dirt"',
        'terrain_set_0/terrain_0/color = Color(0.65, 0.44, 0.26, 1)',
        'sources/0 = SubResource("atlas")', '',
    ))
    return atlas, "\n".join(lines), variants


def bake_paths(rows, variants):
    if not rows or not rows[0] or any(len(row) != len(rows[0]) or set(row) - {".", "#"} for row in rows):
        raise ValueError("Expected a rectangular meadow map using '.' and '#'")
    dirt = {(x, y) for y, row in enumerate(rows) for x, char in enumerate(row) if char == "#"}
    # Godot 4 TileMapLayer format 0. Cell fields are x, y, source, atlas x/y, alternative.
    data = bytearray(struct.pack("<H", 0))
    for x, y in sorted(dirt):
        neighbors = sum(1 << i for i, (dx, dy) in enumerate(OFFSETS) if (x + dx, y + dy) in dirt)
        choices = variants[connected_mask(neighbors)]
        u, v = random.Random((x << 16) + y).choice(choices)
        data.extend(struct.pack("<hhHHHH", x, y, 0, u, v, 0))
    encoded = base64.b64encode(data).decode("ascii")
    return f'''[gd_scene format=3]

[ext_resource type="PackedScene" path="res://scenes/terrain/meadow.tscn" id="meadow"]

[node name="Meadow" instance=ExtResource("meadow")]
tile_map_data = PackedByteArray("{encoded}")
'''


def save_if_changed(path, content):
    """Avoid reimporting unchanged textures and scenes in an open editor."""
    if isinstance(content, Image.Image):
        buffer = BytesIO()
        content.save(buffer, format="PNG")
        data = buffer.getvalue()
    else:
        data = content.encode("utf-8")
    if not path.exists() or path.read_bytes() != data:
        path.write_bytes(data)


def main():
    atlas, tileset, variants = build_tileset()
    save_if_changed(SPRITES / "meadow_grass.png", grass_texture())
    save_if_changed(SPRITES / "meadow_dirt_16x16.png", atlas)
    save_if_changed(TERRAIN / "meadow.tres", tileset)
    for path in sorted((ROOT / "tools/maps").glob("*.txt")):
        scene = bake_paths(path.read_text().splitlines(), variants)
        save_if_changed(TERRAIN / f"{path.stem}_meadow.tscn", scene)


if __name__ == "__main__":
    main()
