"""Draw the village smithy and its freestanding iron anvil."""

from pathlib import Path

from PIL import Image, ImageDraw

from generate_barrel import PALETTE
from generate_well import LIGHT, MORTAR, PALE, SHADE, STONE


INK, TIMBER, OAK, CUT = (PALETTE[key] for key in "#swa")


def facade(draw):
    # Planked front, with the darker gable end receding to the right.
    draw.polygon([(5, 34), (76, 35), (76, 78), (5, 78)], fill=OAK, outline=INK)
    draw.polygon([(76, 35), (82, 18), (91, 29), (91, 70), (76, 79)],
                 fill=TIMBER, outline=INK)
    for y in (42, 48, 54, 60):
        draw.line((6, y, 75, y), fill=TIMBER)
        draw.line((8, y + 1, 72, y + 1), fill=CUT)
        draw.line((77, y, 90, y - 8), fill=INK)
    for x in (7, 22, 58, 73):
        draw.rectangle((x, 37, x + 3, 64), fill=TIMBER, outline=INK)
        draw.line((x + 1, 40, x + 1, 62), fill=CUT)

    draw.rectangle((5, 63, 75, 78), fill=STONE, outline=MORTAR)
    draw.polygon([(75, 63), (91, 55), (91, 70), (75, 79)], fill=SHADE, outline=MORTAR)
    for y, joints in ((64, (12, 35, 52, 69)), (71, (18, 39, 61))):
        draw.line((6, y + 6, 75, y + 6), fill=MORTAR)
        draw.line((76, y + 6, 90, y - 2), fill=MORTAR)
        for x in joints:
            draw.line([(x, y), (x - 1, y + 2), (x, y + 5)], fill=MORTAR)
            draw.line((x + 1, y + 1, x + 5, y + 1), fill=PALE)
    draw.line((83, 60, 83, 64), fill=MORTAR)
    draw.line((86, 66, 86, 71), fill=MORTAR)

    # The wide bay frames a coal hearth and a worn flagged threshold.
    draw.rectangle((21, 42, 60, 78), fill=TIMBER, outline=INK)
    draw.rectangle((25, 47, 56, 70), fill="#342f34")
    draw.polygon([(25, 47), (29, 50), (29, 68), (25, 76)], fill="#4d4042")
    draw.polygon([(56, 47), (52, 50), (52, 68), (56, 76)], fill="#514147")
    draw.rectangle((31, 59, 45, 68), fill="#52494a", outline=INK)
    draw.rectangle((31, 58, 45, 60), fill="#735746")
    for x, y in ((33, 57), (36, 56), (40, 57), (43, 56)):
        draw.line((x, y, x + 1, 58), fill="#cc7040")
        draw.point((x + 1, 58), fill="#efae62")
    draw.polygon([(29, 68), (52, 68), (57, 77), (56, 79), (24, 79), (24, 77)],
                 fill=SHADE, outline=MORTAR)
    draw.line((26, 75, 55, 75), fill=STONE)
    draw.line((40, 76, 39, 78), fill=MORTAR)
    draw.line((25, 78, 37, 78), fill=PALE)
    for x in (22, 58):
        draw.line((x, 46, x, 77), fill=CUT)
    draw.rectangle((19, 41, 62, 45), fill=TIMBER, outline=INK)
    draw.line((21, 42, 60, 42), fill=CUT)
    # Two long iron tools hang from pegs on the brighter wall.
    draw.line((62, 49, 71, 49), fill=TIMBER, width=2)
    draw.line([(64, 49), (64, 54), (62, 58)], fill=INK)
    draw.line([(64, 54), (66, 58)], fill=MORTAR)
    draw.line((70, 49, 68, 56), fill=INK)
    draw.line((66, 56, 70, 57), fill=SHADE, width=2)


def roof(draw):
    draw.polygon([(0, 37), (15, 12), (80, 10), (94, 28), (94, 32),
                  (78, 41), (1, 41)], fill=TIMBER, outline=INK)
    # Staggered slate courses follow the shallow pitch down to the long front eave.
    slates = ("#485461", "#546170", "#5c6871", "#525e68", "#647078")
    for row in range(4):
        left = 15 - row * 3
        right = 81 - row
        top = 13 + row * 6
        x = left
        tile = 0
        while x < right:
            end = min(right, x + (5 if row % 2 and tile == 0 else 11))
            draw.polygon([(x, top), (end, top), (end - 2, top + 6),
                          (x - 3, top + 6)], fill=slates[(tile + 2 * row) % len(slates)],
                         outline="#3a424c")
            draw.line((x, top + 5, end - 3, top + 5), fill="#788083")
            x = end
            tile += 1
    draw.line([(2, 38), (77, 38), (80, 13), (93, 29)], fill=INK, width=2)
    draw.line((3, 39, 76, 39), fill=CUT)
    draw.line((16, 12, 79, 12), fill=PALE)
    draw.line((80, 12, 92, 27), fill=CUT, width=2)


def chimney(draw):
    draw.polygon([(57, 5), (67, 5), (67, 23), (57, 23)], fill=STONE, outline=MORTAR)
    draw.polygon([(67, 5), (72, 3), (72, 20), (67, 23)], fill=SHADE, outline=MORTAR)
    for y, x in ((9, 61), (14, 64), (19, 60)):
        draw.line((58, y, 66, y), fill=MORTAR)
        draw.line((67, y, 71, y - 2), fill=MORTAR)
        draw.line((x, y + 1, x, y + 3), fill=MORTAR)
        draw.point((x + 1, y + 1), fill=PALE)
    draw.polygon([(55, 3), (60, 0), (72, 0), (74, 2), (74, 5),
                  (67, 8), (55, 7)], fill=SHADE, outline=INK)
    draw.polygon([(56, 3), (61, 1), (71, 1), (73, 2), (67, 5)], fill=PALE)
    draw.line((60, 3, 68, 2), fill=INK)


def blacksmith_shop():
    image = Image.new("RGBA", (96, 80))
    draw = ImageDraw.Draw(image)
    facade(draw)
    roof(draw)
    chimney(draw)
    return image


def anvil():
    image = Image.new("RGBA", (24, 24))
    draw = ImageDraw.Draw(image)
    # A single dressed stone has a pale bevel and a darker, receding right face.
    draw.polygon([(2, 15), (6, 12), (19, 12), (22, 14), (22, 20),
                  (18, 23), (4, 23), (2, 21)], fill="#938e80", outline=MORTAR)
    draw.polygon([(18, 17), (21, 15), (21, 20), (18, 22)], fill="#666969")
    draw.polygon([(3, 15), (7, 13), (18, 13), (21, 14), (17, 17), (4, 17)],
                 fill="#c0b6a1")
    draw.line((4, 17, 16, 17), fill="#d1c8b4")
    draw.line([(6, 22), (7, 20), (9, 19)], fill="#716f68")
    # The bright working face runs into a tapered horn above a narrow waist.
    draw.polygon([(0, 5), (7, 5), (8, 3), (22, 3), (22, 7), (17, 8),
                  (15, 10), (15, 12), (19, 13), (18, 15), (7, 15), (6, 13),
                  (10, 12), (11, 9), (8, 8), (5, 8)], fill=SHADE, outline=INK)
    draw.line((9, 4, 21, 4), fill=LIGHT)
    draw.line((1, 5, 7, 6), fill=PALE)
    draw.line((8, 14, 15, 13), fill=STONE)
    return image


if __name__ == "__main__":
    sprites = Path(__file__).resolve().parents[1] / "assets/sprites"
    blacksmith_shop().save(sprites / "blacksmith_shop_96x80.png")
    anvil().save(sprites / "anvil_24x24.png")
