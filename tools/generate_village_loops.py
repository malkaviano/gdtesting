"""Draw the chapel banner, wall torch and mill wheel as looping pixel atlases."""

from math import cos, sin, tau
from pathlib import Path

from PIL import Image, ImageDraw

from generate_barrel import PALETTE
from generate_well import MORTAR, PALE, SHADE, STONE


INK, BARK, OAK, CUT, LIGHT = (PALETTE[key] for key in "#swah")


def banner_frame(index):
    image = Image.new("RGBA", (24, 32))
    draw = ImageDraw.Draw(image)
    # The loops stay on the bronze rail while a fold travels down the heavy wool.
    draw.line((1, 2, 21, 2), fill=INK, width=3)
    draw.line((2, 1, 20, 1), fill=CUT)
    for x in (1, 21):
        draw.point((x, 1), fill=LIGHT)
    phase = index * tau / 8
    for y in range(3, 31):
        drop = (y - 3) / 27
        shift = round(2.8 * drop * sin(phase - 3 * drop))
        for thread in range(14):
            if y < 5 and thread not in (1, 2, 11, 12):
                continue
            if y > 25 + min(thread, 13 - thread):
                continue
            fold = cos(thread * 0.65 + 1.4 * drop * sin(phase - 3 * drop))
            color = "#96546a" if fold > 0.45 else "#773f59" if fold > -0.55 else "#5e334d"
            if thread in (0, 13):
                color = "#502e42"
            if thread in (1, 12) or y == 24 + min(thread, 13 - thread):
                color = "#c59d6b"
            # A gold lozenge follows the same weave as the border.
            if abs(thread - 6) + abs(y - 15) in (3, 4):
                color = "#e9c78c" if fold > 0 else "#c69c67"
            draw.point((4 + thread + shift, y), fill=color)
    return image


def torch_frame(index):
    image = Image.new("RGBA", (16, 24))
    draw = ImageDraw.Draw(image)
    draw.rectangle((5, 18, 10, 21), fill=PALETTE["i"], outline=INK)
    draw.line((8, 20, 7, 12), fill=BARK, width=3)
    draw.line((7, 18, 6, 12), fill=CUT)
    # The flame stretches and folds at the tip; the iron cradle stays fixed.
    tip_x, tip_y, shoulder = ((7, 2, 0), (8, 0, 1), (10, 2, 0), (9, 4, -1),
                              (6, 3, -1), (5, 1, 0))[index]
    draw.polygon([(4, 13), (3, 9), (5, 5 + shoulder), (6, 7), (tip_x, tip_y),
                  (tip_x + 1, tip_y + 4), (11, 8 + shoulder), (10, 13), (8, 15)],
                 fill="#b94e32")
    draw.polygon([(5, 12), (5, 8), (6, 9), (tip_x, tip_y + 3), (9, 9 + shoulder),
                  (9, 13), (7, 14)], fill="#f09a41")
    draw.polygon([(6, 12), (7, 8 + shoulder), (8, 10), (8, 13)], fill="#ffe4a2")
    draw.polygon([(3, 12), (11, 12), (9, 16), (5, 16)], fill=PALETTE["i"], outline=INK)
    draw.line((4, 13, 9, 13), fill=PALETTE["+"])
    return image


def millrace_frame(index):
    image = Image.new("RGBA", (64, 48))
    draw = ImageDraw.Draw(image)
    # A stone-lined millrace carries water past the bottom paddles.
    draw.polygon([(0, 33), (49, 23), (63, 25), (63, 36), (13, 47), (0, 44)],
                 fill=SHADE, outline=MORTAR)
    draw.polygon([(1, 34), (50, 24), (62, 26), (62, 32), (12, 43), (1, 41)],
                 fill="#466b70", outline="#3c5054")
    for x in range(0, 59):
        y = 36 - x // 5
        if (x - index) % 12 in (0, 1, 2, 3):
            draw.line((x + 2, y, x + 3, y), fill="#85a6a2")
        if (x - index + 5) % 12 in (0, 1, 2):
            draw.line((x + 2, y + 4, x + 3, y + 4), fill="#688e93")
    draw.line([(1, 42), (12, 44), (62, 33)], fill=PALE)
    for x in (6, 18, 31, 46, 57):
        y = 45 - max(0, x - 12) // 5
        draw.line((x, y, x + 1, y + 1), fill=MORTAR)
        draw.point((x + 2, y), fill=STONE)
    return image


def wheel_frame(index):
    image = Image.new("RGBA", (64, 48))
    draw = ImageDraw.Draw(image)

    def point(angle, radius, back=0):
        return (round(30 + back * 6 + radius * 0.82 * cos(angle)),
                round(22 - back * 3 + radius * sin(angle)))

    turn = tau * index / (8 * 12)
    angles = [turn + spoke * tau / 8 for spoke in range(8)]
    draw.line((36, 19, 40, 34), fill=BARK, width=4)
    for back in (1, 0):
        ring = [point(i * tau / 32, 15, back) for i in range(32)]
        draw.line(ring + ring[:1], fill=INK, width=3)
        draw.line(ring + ring[:1], fill=BARK if back else CUT)
        for angle in angles:
            draw.line([point(angle, 2, back), point(angle, 15, back)], fill=BARK, width=3)
            draw.line([point(angle, 2, back), point(angle, 14, back)], fill=OAK if back else CUT)
        if back:
            # The wide blades bridge the two rims, exposing their cut ends as they turn.
            for angle in sorted(angles, key=sin):
                blade = [point(angle, 14), point(angle, 18), point(angle, 18, 1), point(angle, 14, 1)]
                draw.polygon(blade, fill=OAK, outline=BARK)
                draw.line([point(angle, 18), point(angle, 18, 1)], fill=LIGHT)
    draw.polygon([(26, 41), (28, 23), (32, 23), (35, 39)], fill=OAK, outline=BARK)
    draw.line((29, 26, 28, 38), fill=CUT)
    draw.ellipse((26, 18, 34, 26), fill=BARK, outline=INK)
    draw.ellipse((28, 20, 32, 24), fill=PALETTE["m"], outline=INK)
    draw.point((29, 21), fill=PALETTE["+"])
    return image


def write_loop(folder, name, animation, fps, frames):
    width, height = frames[0].size
    texture = f"{name}_{width}x{height}.png"
    strip = Image.new("RGBA", (width * len(frames), height))
    lines = ['[gd_resource type="SpriteFrames" format=3]', '',
             f'[ext_resource type="Texture2D" path="res://assets/sprites/{texture}" id="atlas"]', '']
    entries = []
    for index, frame in enumerate(frames):
        x = index * width
        strip.paste(frame, (x, 0))
        lines.extend([f'[sub_resource type="AtlasTexture" id="frame_{index}"]',
                      'atlas = ExtResource("atlas")', f'region = Rect2({x}, 0, {width}, {height})', ''])
        entries.append(f'{{"duration": 1.0, "texture": SubResource("frame_{index}")}}')
    lines.extend(['[resource]', 'animations = [{', '"frames": [' + ',\n'.join(entries) + '],',
                  '"loop": true,', f'"name": &"{animation}",', f'"speed": {fps}.0', '}]', ''])
    strip.save(folder / texture)
    (folder / f"{name}_frames.tres").write_text('\n'.join(lines))


if __name__ == "__main__":
    sprites = Path(__file__).resolve().parents[1] / "assets/sprites"
    write_loop(sprites, "wool_banner", "billow", 6, [banner_frame(i) for i in range(8)])
    write_loop(sprites, "wall_torch", "flicker", 9, [torch_frame(i) for i in range(6)])
    write_loop(sprites, "millrace", "flow", 8, [millrace_frame(i) for i in range(12)])
    write_loop(sprites, "mill_wheel", "turn", 8, [wheel_frame(i) for i in range(12)])
