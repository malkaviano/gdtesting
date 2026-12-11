"""Draw a fieldstone chapel with a steep slate roof and an open bellcote."""

from pathlib import Path

from PIL import Image, ImageDraw

from generate_barrel import PALETTE
from generate_well import LIGHT, MORTAR, PALE, SHADE, STONE


INK, TIMBER, OAK = (PALETTE[key] for key in "#sw")
SIZE = (112, 104)


def stone_wall(image, outline, shaded=False):
    # Offset courses of rough stones are clipped to the wall, including the gable.
    stones = Image.new("RGBA", SIZE, MORTAR)
    draw = ImageDraw.Draw(stones)
    colors = (STONE, "#8e9590", PALE, "#929794") if not shaded else (SHADE, "#676f73", "#737b7d", "#656d71")
    for row in range(15):
        x = -8 if row % 2 else -3
        block = 0
        while x < SIZE[0]:
            width = (9, 7, 12, 8, 10)[(row + block * 3) % 5]
            y = 20 + row * 6
            rise = 1 if block % 4 == 1 else 0
            # The side-wall joints recede towards the back of the nave.
            slope = (x - 70) // 2 if shaded else 0
            far = width // 2 if shaded else 0
            top = y - slope + rise
            draw.polygon([(x, top + 1), (x + 2, top), (x + width - 2, top - far),
                          (x + width - 1, top + 3 - far), (x + width - 3, top + 5 - far),
                          (x + 1, top + 5)], fill=colors[(row * 3 + block) % 4])
            if (row + block) % 3 == 0:
                draw.line((x + 2, top + 1, x + 5, top + 1 - far // 2), fill=STONE if shaded else LIGHT)
            block += 1
            x += width
    mask = Image.new("L", SIZE)
    ImageDraw.Draw(mask).polygon(outline, fill=255)
    image.paste(stones, mask=mask)
    ImageDraw.Draw(image).line(outline + [outline[0]], fill=MORTAR)


def slate_roof(draw):
    def point(u, v):
        return (round(36 + 39 * u + 35 * v), round(28 - 18 * u + 40 * v))

    slates = ("#4c6567", "#597374", "#526c6b", "#607876", "#546c70")
    for row in range(8):
        u = 0
        tile = 0
        while u < 1:
            end = min(1, u + (0.1 if row % 2 and tile == 0 else 0.2))
            top, lip = row / 8, (row + 1) / 8
            draw.polygon([point(u, top), point(end, top), point(end, lip), point(u, lip)],
                         fill=slates[(row * 2 + tile) % 5], outline="#384d54")
            draw.line([point(u + 0.025, lip - 0.025), point(end - 0.025, lip - 0.025)],
                      fill="#78908b")
            tile += 1
            u = end
    draw.line([point(0, 1), point(1, 1)], fill=INK, width=3)
    draw.line([point(0, 0), point(1, 0)], fill="#9ba8a0", width=2)
    draw.line([(1, 68), (36, 26), (72, 67)], fill=MORTAR, width=5)
    draw.line([(1, 66), (36, 25), (71, 65)], fill=LIGHT, width=2)


def chapel():
    image = Image.new("RGBA", SIZE)
    draw = ImageDraw.Draw(image)
    stone_wall(image, [(5, 65), (36, 30), (70, 67), (70, 101), (5, 101)])
    stone_wall(image, [(70, 66), (107, 47), (107, 82), (70, 101)], shaded=True)
    for x, y in ((78, 71), (95, 62)):
        draw.polygon([(x, y), (x + 2, y - 6), (x + 4, y - 4), (x + 4, y + 6),
                      (x, y + 8)], fill="#35424a", outline=MORTAR)
        draw.line((x + 2, y - 2, x + 2, y + 4), fill="#a39878")
    slate_roof(draw)

    # Low buttresses frame the broad front wall on either side of the doorway.
    for x in (9, 58):
        draw.polygon([(x + 2, 69), (x + 6, 68), (x + 7, 85), (x + 9, 90),
                      (x + 9, 99), (x + 6, 101), (x, 101), (x, 88), (x + 2, 84)],
                     fill=STONE, outline=MORTAR)
        draw.line([(x + 2, 70), (x + 5, 69), (x + 6, 70)], fill=LIGHT)
        draw.line([(x + 1, 89), (x + 4, 86), (x + 7, 87)], fill=PALE)
        draw.line((x + 6, 90, x + 6, 100), fill=SHADE)

    # A pierced stone belfry carries a single bronze bell at the front ridge.
    draw.polygon([(29, 32), (29, 16), (36, 8), (43, 16), (43, 32)], fill=STONE, outline=MORTAR)
    draw.polygon([(32, 28), (32, 19), (36, 15), (39, 19), (39, 28)], fill="#3a4145")
    draw.line([(33, 25), (34, 23), (34, 20), (37, 20), (37, 23), (39, 25)],
              fill="#bd9662", width=2)
    draw.point((36, 27), fill="#dfbb76")
    draw.line([(27, 17), (36, 7), (45, 17)], fill=MORTAR, width=3)
    draw.line([(28, 16), (36, 7), (44, 16)], fill=LIGHT)
    draw.rectangle((35, 0, 37, 9), fill=MORTAR)
    draw.rectangle((32, 3, 40, 5), fill=MORTAR)
    draw.line((36, 1, 36, 7), fill=PALE)
    draw.line((33, 4, 39, 4), fill=PALE)

    # The oculus and narrow arched plank door share the gable's centreline.
    draw.ellipse((29, 48, 43, 62), fill=PALE, outline=MORTAR)
    draw.ellipse((31, 50, 41, 60), fill="#394855", outline=SHADE)
    draw.polygon([(36, 51), (39, 55), (36, 58), (33, 55)], fill="#9baea5")
    draw.rectangle((35, 54, 37, 56), fill="#e4c58a")
    arch = [(27, 100), (27, 79), (29, 74), (33, 70), (36, 68),
            (41, 71), (44, 76), (45, 80), (45, 100)]
    draw.polygon(arch, fill=PALE, outline=MORTAR)
    draw.polygon([(31, 99), (31, 80), (33, 76), (36, 73), (40, 77),
                  (41, 81), (41, 99)], fill=OAK, outline=INK)
    for x, top in ((33, 78), (36, 75), (39, 78)):
        draw.line((x, top, x, 98), fill=TIMBER)
    draw.line((38, 88, 41, 88), fill=INK)
    draw.point((33, 90), fill=LIGHT)
    for x, y in ((29, 80), (30, 75), (41, 73), (43, 81), (29, 90), (43, 91)):
        draw.line((x - 1, y, x + 1, y + 1), fill=SHADE)
    draw.polygon([(28, 99), (44, 99), (46, 101), (45, 103), (26, 103), (26, 101)],
                 fill=STONE, outline=MORTAR)
    draw.line((28, 100, 43, 100), fill=LIGHT)
    return image


if __name__ == "__main__":
    chapel().save(Path(__file__).resolve().parents[1] / "assets/sprites/chapel_112x104.png")
