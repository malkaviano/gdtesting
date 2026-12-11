"""Draw a clay bread oven on a fieldstone base."""

from pathlib import Path

from PIL import Image, ImageDraw

from generate_water_jug import CLAY
from generate_well import LIGHT, MORTAR, PALE, SHADE, STONE


def bread_oven():
    image = Image.new("RGBA", (32, 40))
    draw = ImageDraw.Draw(image)
    outline, shadow, fired, clay, sun = (CLAY[key] for key in "#srah")

    # The fieldstone courses follow the turn from the broad front to the shaded side.
    draw.polygon([(2, 24), (28, 21), (29, 34), (22, 39), (5, 39), (2, 36)],
                 fill=MORTAR)
    draw.polygon([(3, 27), (21, 28), (21, 38), (6, 38), (3, 36)], fill=STONE)
    draw.polygon([(22, 28), (28, 24), (28, 33), (22, 37)], fill=SHADE)
    for joint in ([(3, 32), (8, 33), (20, 33), (28, 29)],
                  [(9, 28), (8, 32)], [(16, 34), (15, 38)],
                  [(23, 27), (24, 31)], [(26, 31), (26, 35)]):
        draw.line(joint, fill=MORTAR)
    draw.line([(5, 33), (8, 34), (13, 34)], fill=PALE)
    draw.line([(10, 29), (15, 29)], fill=LIGHT)

    # A squat flue rises behind the hand-shaped dome.
    draw.rectangle((19, 1, 24, 7), fill=fired, outline=outline)
    draw.rectangle((18, 0, 25, 2), fill=shadow, outline=outline)
    draw.line((19, 1, 23, 1), fill=clay)
    draw.polygon([(1, 22), (2, 15), (5, 10), (10, 6), (15, 4), (21, 5),
                  (26, 8), (29, 13), (31, 19), (30, 23), (23, 27), (5, 27)],
                 fill=shadow, outline=outline)
    draw.polygon([(2, 21), (3, 15), (6, 10), (11, 7), (16, 5), (21, 6),
                  (25, 9), (27, 14), (27, 19), (24, 23), (18, 25), (4, 25)],
                 fill=fired)
    draw.polygon([(3, 18), (5, 13), (8, 10), (13, 7), (18, 6), (22, 8),
                  (23, 11), (22, 15), (18, 19), (10, 21), (4, 21)], fill=clay)
    draw.line([(6, 13), (8, 11), (13, 8), (16, 8)], fill=sun)

    # A soot-black arch and projecting hearth slab face the approach.
    draw.polygon([(4, 25), (4, 20), (6, 16), (10, 13), (14, 13),
                  (18, 15), (20, 19), (20, 25)], fill=clay, outline=shadow)
    draw.line([(5, 20), (7, 16), (10, 14), (13, 14)], fill=sun)
    draw.polygon([(7, 25), (7, 20), (9, 17), (12, 16), (15, 17),
                  (17, 20), (17, 25)], fill="#2e272c")
    draw.line([(9, 23), (11, 23), (12, 24), (15, 23)], fill=shadow)
    draw.polygon([(0, 25), (5, 24), (21, 25), (23, 27), (20, 29), (2, 28)],
                 fill=SHADE, outline=MORTAR)
    draw.line([(2, 26), (7, 25), (20, 26)], fill=PALE)
    return image


if __name__ == "__main__":
    bread_oven().save(Path(__file__).resolve().parents[1] / "assets/sprites/bread_oven_32x40.png")
