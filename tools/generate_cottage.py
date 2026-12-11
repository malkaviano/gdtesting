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
    draw.polygon([(10, 38), (34, 15), (66, 42), (66, 78), (8, 76)],
                 fill=PLASTER, outline=INK)
    draw.polygon([(66, 42), (103, 31), (101, 66), (65, 78)], fill=CLAY, outline=INK)
    draw.polygon([(11, 39), (32, 17), (60, 40), (55, 41), (32, 23), (15, 42)], fill=CLAY)
    draw.polygon([(66, 43), (101, 33), (101, 40), (67, 50)], fill=RECESS)
    draw.polygon([(8, 70), (66, 72), (101, 60), (101, 67), (65, 79), (8, 77)],
                 fill=SHADE, outline=INK)
    for x, y, width in [(11, 73, 7), (43, 74, 7), (55, 74, 7), (69, 72, 7),
                        (80, 68, 8), (93, 64, 6)]:
        rise = 0 if x < 66 else 2
        draw.line([(x, y), (x + width, y - rise)], fill=PALE, width=2)
        draw.line([(x + width, y - rise + 2), (x + width - 1, y - rise + 4)], fill=MORTAR)

    def beam(start, end, width):
        draw.line([start, end], fill=TIMBER, width=width)
        draw.line([start, end], fill=OAK, width=max(1, width - 2))

    beam((11, 40), (11, 71), 4)
    beam((62, 43), (62, 73), 5)
    beam((100, 35), (98, 62), 3)
    beam((13, 42), (62, 44), 4)
    beam((13, 69), (62, 72), 3)
    beam((65, 71), (98, 60), 3)
    beam((34, 23), (34, 42), 3)
    beam((14, 43), (24, 51), 3)
    beam((48, 55), (59, 46), 3)
    beam((66, 66), (77, 55), 3)
    draw.line([(49, 67), (51, 65), (51, 62), (53, 60)], fill=CLAY)
    draw.line([(17, 57), (18, 59), (18, 61)], fill=CLAY)

    # A recessed doorway with a broad lintel, iron strap hinges and stone sill.
    draw.polygon([(21, 46), (28, 44), (42, 45), (42, 75), (21, 74)], fill=TIMBER)
    draw.polygon([(23, 47), (39, 46), (39, 72), (23, 72)], fill=INK)
    draw.polygon([(24, 48), (38, 47), (38, 71), (24, 71)], fill=OAK)
    for x in (25, 29, 33, 37):
        draw.line([(x, 49), (x, 70)], fill=CUT)
        draw.line([(x + 1, 49), (x + 1, 70)], fill=TIMBER)
    for y in (54, 67):
        draw.line([(35, y), (38, y)], fill=PALETTE["i"])
    draw.line([(26, 60), (28, 60)], fill=PALETTE["i"])
    draw.point((26, 60), fill=PALETTE["+"])
    draw.line([(23, 46), (30, 45), (40, 46)], fill=CUT)
    draw.polygon([(22, 73), (38, 73), (40, 75), (38, 77), (21, 76)], fill=MORTAR)
    draw.line([(22, 74), (38, 75)], fill=PALE, width=2)

    # The single shutter follows the side wall's perspective.
    draw.polygon([(77, 48), (91, 42), (91, 54), (77, 61)], fill=TIMBER, outline=INK)
    draw.polygon([(79, 48), (89, 44), (89, 53), (79, 58)], fill=OAK)
    for x, y in ((80, 49), (84, 47), (88, 45)):
        draw.line([(x, y), (x, y + 6)], fill=CUT)
    draw.line([(79, 56), (88, 46)], fill=TIMBER, width=2)
    draw.line([(76, 60), (92, 53)], fill=CUT, width=2)


def thatch(draw):
    # Coordinates along the ridge and down the pitch keep the straw aligned.
    def roof_point(across, down):
        return (round(32 + across * 42 + down * 34),
                round(12 - across * 11 + down * 34))

    draw.polygon([(0, 41), (30, 11), (74, 0), (111, 33), (110, 38), (66, 51),
                  (60, 49), (31, 20), (6, 46), (0, 45)], fill=TIMBER, outline=INK)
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
        for index in range(1, 19):
            u = (index + (tier % 2) / 2) / 20
            offset = (index * 3 + tier) % 5 / 32
            draw.line([roof_point(u, start + 0.04 + offset),
                       roof_point(u - 0.013, start + 0.17 + offset)],
                      fill=SUN if index % 3 else REED)
    # A turned ridge and a thick fringe cover the rake of the gable.
    draw.polygon([(0, 40), (27, 13), (30, 10), (34, 10), (69, 45), (66, 49),
                  (31, 18), (6, 43), (1, 45)], fill=REED)
    draw.line([(3, 41), (18, 26), (30, 14), (32, 13), (60, 41)], fill=SUN, width=2)
    draw.line([(30, 12), (31, 10), (72, 0), (76, 1)], fill=STUBBLE, width=3)
    draw.line([(31, 10), (39, 8), (55, 5), (72, 1)], fill=SUN)
    for x, y in ((39, 8), (55, 5), (69, 1)):
        draw.line([(x, y), (x + 2, y + 3)], fill=STUBBLE)


def cottage():
    image = Image.new("RGBA", (112, 80))
    draw = ImageDraw.Draw(image)
    walls(draw)
    thatch(draw)
    return image


if __name__ == "__main__":
    cottage().save(Path(__file__).resolve().parents[1] / "assets/sprites/cottage_112x80.png")
