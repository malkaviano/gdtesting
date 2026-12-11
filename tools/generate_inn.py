"""Draw the timber-framed inn, its hanging tankard sign and its oak bench."""

from pathlib import Path

from PIL import Image, ImageDraw

from generate_barrel import PALETTE
from generate_cottage import CLAY, PLASTER
from generate_well import MORTAR, PALE, SHADE, STONE


INK, TIMBER, OAK, CUT, LIGHT = (PALETTE[key] for key in "#swah")


def tiled_roof(draw):
    # Each course overlaps the tiles below, with a half tile at alternate edges.
    draw.polygon([(0, 30), (15, 2), (111, 2), (127, 20), (127, 24),
                  (106, 36), (0, 35)], fill=TIMBER, outline=INK)
    colors = ("#a85442", "#b8654c", "#a95949", "#bd7054", "#aa5e4e")
    for row in range(5):
        left = 15 - row * 3
        right = 112 - row
        y = 3 + row * 6
        x = left
        tile = 0
        while x < right:
            end = min(x + (5 if row % 2 and tile == 0 else 10), right)
            draw.polygon([(x, y), (end, y), (end - 2, y + 5),
                          (end - 4, y + 6), (x - 3, y + 6)],
                         fill=colors[(tile + 2 * row) % 5], outline="#784638")
            draw.line((x, y + 4, end - 4, y + 4), fill="#cd8864")
            tile += 1
            x = end
    draw.line([(1, 33), (106, 34), (111, 3), (126, 21)], fill=INK, width=2)
    draw.line((16, 2, 110, 2), fill="#d19b7b")
    draw.line((2, 34, 105, 35), fill=CUT)


def window(draw, x, y, width, height):
    draw.rectangle((x, y, x + width, y + height), fill=TIMBER, outline=INK)
    draw.rectangle((x + 2, y + 2, x + width - 2, y + height - 2), fill="#ad8156")
    draw.polygon([(x + 2, y + 2), (x + width - 2, y + 2), (x + 3, y + height - 2)],
                 fill="#d7b97d")
    draw.line((x + width // 2, y + 2, x + width // 2, y + height - 2), fill=TIMBER)
    draw.line((x + 2, y + height // 2, x + width - 2, y + height // 2), fill=TIMBER)
    draw.line((x - 1, y + height + 1, x + width + 1, y + height + 1), fill=CUT)


def inn_frontage():
    image = Image.new("RGBA", (128, 96))
    draw = ImageDraw.Draw(image)
    # A jettied upper floor shades the lower facade and the recessed doorway.
    draw.rectangle((7, 29, 104, 93), fill=PLASTER, outline=INK)
    draw.polygon([(104, 30), (111, 8), (121, 22), (121, 83), (104, 94)],
                 fill=CLAY, outline=INK)
    draw.rectangle((7, 57, 104, 62), fill=CLAY)
    draw.rectangle((6, 87, 104, 94), fill=STONE, outline=MORTAR)
    draw.polygon([(104, 87), (121, 77), (121, 84), (104, 95)], fill=SHADE, outline=MORTAR)
    for x in (9, 22, 41, 56, 68, 98):
        draw.line((x, 89, x + 4, 89), fill=PALE)
        draw.line((x + 6, 90, x + 5, 93), fill=MORTAR)
    for x in (8, 48, 66, 101):
        draw.rectangle((x, 56, x + 3, 87), fill=TIMBER, outline=INK)
        draw.line((x + 1, 61, x + 1, 86), fill=OAK)
    draw.rectangle((3, 32, 106, 55), fill=PLASTER, outline=TIMBER)
    for x in (4, 30, 55, 79, 103):
        draw.rectangle((x, 33, x + 2, 55), fill=TIMBER)
    for x, lean in ((8, 15), (54, -12), (59, 12), (102, -13)):
        draw.line((x, 35, x + lean, 53), fill=OAK, width=3)
    draw.rectangle((2, 55, 106, 59), fill=TIMBER, outline=INK)
    draw.line((4, 56, 104, 56), fill=CUT)
    draw.line((105, 58, 121, 48), fill=TIMBER, width=3)
    draw.line((119, 28, 119, 78), fill=TIMBER, width=3)
    window(draw, 17, 37, 9, 12)
    window(draw, 34, 37, 9, 12)
    window(draw, 17, 67, 19, 13)
    draw.polygon([(111, 60), (117, 56), (117, 68), (111, 72)], fill=TIMBER, outline=INK)
    draw.line((114, 60, 114, 67), fill=CUT)
    tiled_roof(draw)

    draw.polygon([(72, 93), (72, 67), (75, 62), (81, 59), (87, 59),
                  (93, 63), (96, 68), (96, 93)], fill=TIMBER, outline=INK)
    draw.polygon([(75, 92), (75, 69), (77, 65), (82, 62), (87, 62),
                  (92, 66), (93, 69), (93, 92)], fill=OAK, outline=INK)
    for x, top in ((78, 67), (82, 64), (86, 64), (90, 66)):
        draw.line((x, top, x, 91), fill=TIMBER)
    for y in (73, 86):
        draw.line((89, y, 92, y), fill=PALETTE["i"])
    draw.point((78, 80), fill=LIGHT)
    draw.polygon([(74, 91), (94, 91), (97, 93), (96, 95), (71, 95), (71, 93)],
                 fill=STONE, outline=MORTAR)
    draw.line((73, 93, 94, 93), fill=PALE)
    # The projecting iron bracket holds the sign above the arched lintel.
    draw.line([(73, 42), (79, 37), (94, 37)], fill=INK, width=2)
    draw.line((73, 44, 73, 36), fill=TIMBER, width=2)
    return image


def mug_sign():
    image = Image.new("RGBA", (20, 22))
    draw = ImageDraw.Draw(image)
    for x in (3, 16):
        draw.line((x, 0, x, 5), fill=INK)
        draw.point((x, 2), fill=PALETTE["+"])
    draw.polygon([(2, 4), (17, 4), (19, 7), (19, 17), (15, 21),
                  (4, 21), (0, 18), (0, 7)], fill=TIMBER, outline=INK)
    draw.polygon([(2, 7), (4, 6), (16, 6), (17, 8), (17, 16), (14, 19),
                  (5, 19), (2, 17)], fill="#43645c", outline=CUT)
    draw.rectangle((11, 10, 15, 14), outline="#edd19b")
    draw.polygon([(5, 9), (12, 9), (12, 16), (11, 17), (6, 17)], fill="#e0ad61")
    draw.line((7, 11, 7, 15), fill="#f8d58b")
    draw.line([(5, 9), (6, 8), (8, 9), (10, 8), (12, 9)], fill="#f7e6c7", width=2)
    return image


def bench():
    image = Image.new("RGBA", (40, 16))
    draw = ImageDraw.Draw(image)
    for x in (5, 30):
        draw.polygon([(x + 2, 7), (x + 6, 7), (x + 6, 13), (x + 3, 14)],
                     fill=TIMBER, outline=INK)
        draw.polygon([(x, 7), (x + 3, 7), (x + 2, 15), (x - 2, 15)],
                     fill=OAK, outline=INK)
    draw.rectangle((5, 9, 32, 11), fill=TIMBER)
    draw.polygon([(0, 5), (4, 1), (38, 1), (39, 4), (36, 8), (0, 8)],
                 fill=OAK, outline=INK)
    draw.polygon([(2, 5), (5, 2), (37, 2), (35, 5)], fill=CUT)
    draw.line((4, 3, 36, 3), fill=OAK)
    draw.line((2, 6, 35, 6), fill=LIGHT)
    for x in (6, 31):
        draw.point((x, 5), fill=TIMBER)
    return image


if __name__ == "__main__":
    sprites = Path(__file__).resolve().parents[1] / "assets/sprites"
    inn_frontage().save(sprites / "inn_frontage_128x96.png")
    mug_sign().save(sprites / "inn_mug_sign_20x22.png")
    bench().save(sprites / "bench_40x16.png")
