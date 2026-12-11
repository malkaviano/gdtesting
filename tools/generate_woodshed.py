"""Draw the woodshed in two layers so a pawn can stand under its roof."""

from pathlib import Path

from PIL import Image, ImageDraw

from generate_barrel import PALETTE


INK, BARK, OAK, CUT, LIGHT = (PALETTE[key] for key in "#swah")


def back_wall():
    image = Image.new("RGBA", (48, 32))
    draw = ImageDraw.Draw(image)
    draw.rectangle((7, 3, 44, 18), fill=BARK, outline=INK)
    for x in (9, 15, 22, 29, 35, 41):
        draw.line((x, 5, x, 17), fill="#4d3831")
        draw.line((x + 1, 9, x + 1, 16), fill="#83563c")
    draw.line((8, 18, 43, 18), fill=INK)
    draw.line((24, 15, 40, 6), fill="#4d3831", width=3)

    # Billets stored against the left end leave the middle of the bay clear.
    for x, y in ((10, 16), (15, 16), (20, 16), (12, 13), (17, 13), (15, 10)):
        draw.polygon([(x - 2, y - 1), (x + 2, y - 3), (x + 5, y - 3),
                      (x + 5, y), (x + 1, y + 2)], fill=BARK, outline=INK)
        draw.polygon([(x - 2, y - 1), (x, y - 2), (x + 2, y - 1),
                      (x + 2, y + 1), (x, y + 2), (x - 2, y + 1)], fill=CUT, outline=BARK)
        draw.line((x - 1, y, x, y - 1), fill=LIGHT)
    return image


def roof_and_posts():
    image = Image.new("RGBA", (48, 32))
    draw = ImageDraw.Draw(image)
    for x, brace in ((2, 1), (40, -1)):
        draw.rectangle((x, 6, x + 3, 31), fill=BARK, outline=INK)
        draw.line((x + 1, 10, x + 1, 30), fill=CUT)
        draw.line((x + 2, 16, x + 2 + 7 * brace, 9), fill=BARK, width=3)
        draw.line((x + 2, 15, x + 2 + 6 * brace, 9), fill=CUT)

    # Unequal plank ends project past the header at the low, open eave.
    draw.rectangle((1, 7, 44, 10), fill=BARK, outline=INK)
    draw.polygon([(0, 8), (5, 0), (47, 0), (47, 2), (44, 9), (0, 9)],
                 fill="#705546", outline=INK)
    for x, width, end, color in ((5, 7, 8, "#9a7759"), (12, 6, 7, "#ae8964"),
                                 (18, 9, 8, "#93765f"), (27, 7, 8, "#a48061"),
                                 (34, 6, 7, "#98765b"), (40, 7, 8, "#b08b69")):
        draw.polygon([(x, 1), (x + width - 1, 1), (x + width - 5, end),
                      (x - 4, end)], fill=color)
        draw.line((x + 1, 2, x - 2, 7), fill="#c2a07b")
        draw.point((x + 2, 3), fill=BARK)
    return image


if __name__ == "__main__":
    sprites = Path(__file__).resolve().parents[1] / "assets/sprites"
    back_wall().save(sprites / "woodshed_back_48x32.png")
    roof_and_posts().save(sprites / "woodshed_front_48x32.png")
