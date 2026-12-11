"""Draw the timber-and-daub cottage with a thatched gable and a closed plank door."""

from pathlib import Path

from PIL import Image, ImageDraw

from generate_barrel import PALETTE
from generate_well import MORTAR, PALE, SHADE


INK, TIMBER, OAK, CUT = (PALETTE[key] for key in "#swa")
PLASTER, CLAY, RECESS = "#ddc79e", "#b19a78", "#897963"
STUBBLE, REED, STRAW, SUN = "#80603c", "#ab823f", "#cfa456", "#ead08b"


def walls(draw):
    # The plaster gable faces the lane. The long shaded wall recedes to the right.
    draw.polygon([(7, 38), (24, 15), (47, 42), (47, 78), (6, 76)],
                 fill=PLASTER, outline=INK)
    draw.polygon([(47, 42), (73, 31), (72, 66), (46, 78)], fill=CLAY, outline=INK)
    draw.polygon([(8, 39), (23, 17), (43, 40), (39, 41), (23, 23), (11, 42)], fill=CLAY)
    draw.polygon([(47, 43), (72, 33), (72, 40), (48, 50)], fill=RECESS)
    draw.polygon([(6, 70), (47, 72), (72, 60), (72, 67), (46, 79), (6, 77)],
                 fill=SHADE, outline=INK)
    for x, y, width in [(8, 73, 6), (31, 74, 7), (40, 74, 5), (49, 72, 5),
                        (56, 69, 6), (65, 65, 5)]:
        rise = 0 if x < 47 else 2
        draw.line([(x, y), (x + width, y - rise)], fill=PALE, width=2)
        draw.line([(x + width, y - rise + 2), (x + width - 1, y - rise + 4)], fill=MORTAR)

    def beam(start, end, width):
        draw.line([start, end], fill=TIMBER, width=width)
        draw.line([start, end], fill=OAK, width=max(1, width - 2))

    beam((8, 40), (8, 71), 4)
    beam((44, 43), (44, 73), 5)
    beam((71, 35), (70, 62), 3)
    beam((9, 42), (44, 44), 4)
    beam((9, 69), (44, 72), 3)
    beam((46, 71), (70, 60), 3)
    beam((24, 23), (24, 42), 3)
    beam((10, 43), (17, 51), 3)
    beam((34, 55), (42, 46), 3)
    beam((47, 66), (55, 55), 3)
    draw.line([(35, 67), (36, 65), (36, 62), (38, 60)], fill=CLAY)
    draw.line([(12, 57), (13, 59), (13, 61)], fill=CLAY)

    # A recessed doorway with a broad lintel, iron strap hinges and stone sill.
    draw.polygon([(12, 46), (19, 44), (33, 45), (33, 75), (12, 74)], fill=TIMBER)
    draw.polygon([(14, 47), (30, 46), (30, 72), (14, 72)], fill=INK)
    draw.polygon([(15, 48), (29, 47), (29, 71), (15, 71)], fill=OAK)
    for x in (16, 20, 24, 28):
        draw.line([(x, 49), (x, 70)], fill=CUT)
        draw.line([(x + 1, 49), (x + 1, 70)], fill=TIMBER)
    for y in (54, 67):
        draw.line([(26, y), (29, y)], fill=PALETTE["i"])
    draw.line([(17, 60), (19, 60)], fill=PALETTE["i"])
    draw.point((17, 60), fill=PALETTE["+"])
    draw.line([(14, 46), (21, 45), (31, 46)], fill=CUT)
    draw.polygon([(13, 73), (29, 73), (31, 75), (29, 77), (12, 76)], fill=MORTAR)
    draw.line([(13, 74), (29, 75)], fill=PALE, width=2)

    # The single shutter follows the side wall's perspective.
    draw.polygon([(53, 48), (67, 42), (67, 54), (53, 61)], fill=TIMBER, outline=INK)
    draw.polygon([(55, 48), (65, 44), (65, 53), (55, 58)], fill=OAK)
    for x, y in ((56, 49), (60, 47), (64, 45)):
        draw.line([(x, y), (x, y + 6)], fill=CUT)
    draw.line([(55, 56), (64, 46)], fill=TIMBER, width=2)
    draw.line([(52, 60), (68, 53)], fill=CUT, width=2)


def thatch(draw):
    # Coordinates along the ridge and down the pitch keep the straw aligned.
    def roof_point(across, down):
        return (round(23 + across * 30 + down * 24),
                round(12 - across * 11 + down * 34))

    draw.polygon([(0, 41), (21, 11), (53, 0), (79, 33), (78, 38), (47, 51),
                  (43, 49), (22, 20), (4, 46), (0, 45)], fill=TIMBER, outline=INK)
    draw.polygon([roof_point(0, 0), roof_point(1, 0), roof_point(1, 1),
                  roof_point(0, 1)], fill=REED)
    # Three overlapping courses have broken edges and groups of sunlit reeds.
    for tier in (2, 1, 0):
        start = tier / 3
        edge = [(1, start + 0.33)]
        for bundle in range(10, 0, -1):
            u = bundle / 10
            length = (2, 1, 3, 0)[(bundle + tier) % 4] / 40
            edge.extend([(u - 0.025, start + 0.32 + length), (u - 0.10, start + 0.32)])
        outline = [(0, start), (1, start)] + edge
        draw.polygon([roof_point(u, v) for u, v in outline], fill=STRAW)
        draw.line([roof_point(u, v) for u, v in edge], fill=STUBBLE)
        for bundle in (1, 3, 4, 7, 9):
            u = (bundle + (tier % 2) * 0.35) / 10
            draw.line([roof_point(u - 0.05, start + 0.24), roof_point(u, start + 0.34)],
                      fill=REED, width=2)
            draw.line([roof_point(u - 0.09, start + 0.25), roof_point(u - 0.07, start + 0.36)],
                      fill=STRAW)
        for index in range(1, 14):
            u = (index + (tier % 2) / 2) / 15
            offset = (index * 3 + tier) % 5 / 32
            draw.line([roof_point(u, start + 0.04 + offset),
                       roof_point(u - 0.013, start + 0.17 + offset)],
                      fill=SUN if index % 3 else REED)
    # A turned ridge and a thick fringe cover the rake of the gable.
    draw.polygon([(0, 40), (19, 13), (21, 10), (24, 10), (49, 45), (47, 49),
                  (22, 18), (4, 43), (1, 45)], fill=REED)
    draw.line([(2, 41), (13, 26), (21, 14), (23, 13), (43, 41)], fill=SUN, width=2)
    draw.line([(21, 12), (22, 10), (51, 0), (54, 1)], fill=STUBBLE, width=3)
    draw.line([(22, 10), (28, 8), (39, 5), (51, 1)], fill=SUN)
    for x, y in ((28, 8), (39, 5), (49, 1)):
        draw.line([(x, y), (x + 2, y + 3)], fill=STUBBLE)


def cottage():
    image = Image.new("RGBA", (80, 80))
    draw = ImageDraw.Draw(image)
    walls(draw)
    thatch(draw)
    return image


if __name__ == "__main__":
    cottage().save(Path(__file__).resolve().parents[1] / "assets/sprites/cottage_80x80.png")
