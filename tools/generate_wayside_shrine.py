"""Draw a wayside shrine with a votive figure in a carved stone niche."""

from pathlib import Path

from PIL import Image, ImageDraw

from generate_well import LIGHT, MORTAR, PALE, SHADE, STONE


def wayside_shrine():
    image = Image.new("RGBA", (24, 40))
    draw = ImageDraw.Draw(image)

    # A two-tier plinth projects beyond the narrow shaft on both sides.
    draw.polygon([(1, 33), (6, 30), (19, 30), (22, 32), (22, 36),
                  (18, 39), (5, 39), (1, 37)], fill=SHADE, outline=MORTAR)
    draw.polygon([(2, 33), (6, 31), (18, 31), (21, 32), (17, 35), (5, 35)],
                 fill=PALE)
    draw.line([(3, 35), (6, 36), (17, 36)], fill=STONE)
    draw.line((18, 35, 21, 33), fill=SHADE)
    draw.polygon([(4, 29), (8, 27), (19, 27), (20, 29), (20, 32),
                  (16, 34), (6, 34), (4, 33)], fill=STONE, outline=MORTAR)
    draw.line((5, 30, 16, 30), fill=LIGHT)

    # The pointed hood and its bevel frame a deep recess above the offering ledge.
    draw.polygon([(4, 10), (10, 3), (15, 2), (20, 9), (19, 28), (16, 30),
                  (5, 30)], fill=SHADE, outline=MORTAR)
    draw.polygon([(5, 10), (10, 4), (16, 10), (16, 29), (5, 29)], fill=PALE)
    draw.polygon([(2, 10), (9, 1), (14, 0), (21, 8), (21, 10), (16, 12),
                  (10, 5), (4, 13), (2, 13)], fill=STONE, outline=MORTAR)
    draw.line([(3, 10), (10, 2), (16, 9)], fill=LIGHT)
    draw.line((16, 9, 20, 8), fill=PALE)
    draw.polygon([(6, 14), (8, 10), (10, 8), (14, 12), (15, 14),
                  (15, 23), (6, 23)], fill=MORTAR)
    draw.line([(6, 21), (6, 14), (10, 9)], fill=SHADE)
    draw.line([(15, 22), (15, 14), (13, 11)], fill=LIGHT)

    # An ochre hood and tapered robe stand out against the cool stone.
    draw.polygon([(8, 16), (8, 14), (10, 12), (12, 14), (12, 16),
                  (11, 17), (13, 21), (7, 21), (9, 17)], fill="#be925d")
    draw.point((10, 14), fill="#f1d294")
    draw.line((9, 15, 11, 15), fill="#735645")
    draw.line((10, 18, 9, 20), fill="#ecd29a")
    draw.line((5, 23, 16, 23), fill=LIGHT)
    draw.line((6, 24, 16, 24), fill=SHADE)
    draw.line([(8, 26), (8, 28), (12, 28)], fill=STONE)
    return image


if __name__ == "__main__":
    wayside_shrine().save(Path(__file__).resolve().parents[1] / "assets/sprites/wayside_shrine_24x40.png")
