"""Draw the striped market awning and its oak trestle counter."""

from pathlib import Path

from PIL import Image, ImageDraw

from generate_barrel import PALETTE


INK, SHADE, OAK, CUT, LIGHT = (PALETTE[key] for key in "#swah")


def market_frame():
    image = Image.new("RGBA", (48, 40))
    draw = ImageDraw.Draw(image)
    for x, brace in ((4, 1), (40, -1)):
        draw.rectangle((x, 5, x + 3, 24), fill=SHADE, outline=INK)
        draw.line((x + 1, 8, x + 1, 23), fill=CUT)
        draw.line((x + 2, 18, x + 2 + 7 * brace, 11), fill=SHADE, width=2)

    # Each strip of canvas sags towards the front rail and ends in a short scallop.
    terracotta = ("#ba5846", "#da7960", "#883f3c")
    linen = ("#e7cf9a", "#f6e4b9", "#b69b72")
    for strip in range(6):
        x = strip * 8
        ridge = 3 + strip * 6
        cloth, highlight, hem = (terracotta, linen)[strip % 2]
        draw.polygon([(ridge, 1), (ridge + 6, 1), (x + 7, 11), (x, 11)], fill=cloth)
        draw.line((ridge, 2, x + 1, 10), fill=highlight)
        draw.polygon([(x, 11), (x + 7, 11), (x + 7, 13), (x + 5, 15),
                      (x + 2, 15), (x, 13)], fill=INK)
        draw.polygon([(x, 11), (x + 7, 11), (x + 6, 13), (x + 4, 14),
                      (x + 2, 14), (x, 12)], fill=hem)
        draw.line((x + 1, 11, x + 6, 11), fill=highlight)
    draw.line((3, 0, 39, 0), fill=INK)
    draw.line((3, 1, 0, 10), fill=INK)
    draw.line((39, 1, 47, 10), fill=INK)
    return image


def trestle_table():
    image = Image.new("RGBA", (40, 24))
    draw = ImageDraw.Draw(image)

    for x in (7, 30):
        for start, end, bottom in ((x - 2, x + 4, 20), (x + 3, x - 3, 23)):
            draw.line((start, 11, end, bottom), fill=INK, width=4)
            draw.line((start, 11, end, bottom - 1), fill=OAK, width=2)
    draw.rectangle((7, 16, 31, 18), fill=SHADE, outline=INK)
    draw.line((8, 16, 30, 16), fill=CUT)
    draw.polygon([(0, 9), (4, 4), (38, 4), (39, 9), (38, 13), (1, 13)],
                 fill=OAK, outline=INK)
    draw.polygon([(1, 9), (5, 5), (37, 5), (38, 9)], fill=CUT)
    draw.line((2, 10, 37, 10), fill=LIGHT)
    for x in (5, 33):
        draw.point((x, 12), fill=INK)

    # Loaves on the left and a shallow tray of red apples on the right.
    for x, y in ((6, 2), (13, 1), (9, 4)):
        draw.ellipse((x, y, x + 7, y + 4), fill="#d59955", outline=SHADE)
        draw.line((x + 2, y + 2, x + 3, y + 1), fill="#f0ce88")
    draw.rectangle((23, 4, 35, 8), fill=SHADE, outline=INK)
    for x, y in ((25, 2), (30, 1), (28, 3), (32, 3)):
        draw.ellipse((x, y, x + 3, y + 3), fill="#ae4940", outline="#803b37")
        draw.point((x + 1, y + 1), fill="#de7960")
        draw.point((x + 2, y - 1), fill="#656341")
    draw.line((24, 7, 34, 7), fill=LIGHT)
    return image


if __name__ == "__main__":
    sprites = Path(__file__).resolve().parents[1] / "assets/sprites"
    market_frame().save(sprites / "market_stall_48x40.png")
    trestle_table().save(sprites / "trestle_table_40x24.png")
