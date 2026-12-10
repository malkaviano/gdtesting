"""Draw an empty two-wheeled oak handcart in the village three-quarter view."""

from pathlib import Path

from PIL import Image, ImageDraw

from generate_barrel import PALETTE


def handcart():
    image = Image.new("RGBA", (48, 32))
    draw = ImageDraw.Draw(image)
    ink, dark, oak, board, light = (PALETTE[key] for key in "#swah")
    iron, metal, glint = (PALETTE[key] for key in "im+")

    # The far wheel and both shafts continue behind the box.
    draw.ellipse((19, 8, 31, 23), fill=dark, outline=ink)
    draw.ellipse((21, 10, 29, 21), fill=None, outline=board)
    for x, y in ((29, 11), (24, 18)):
        draw.polygon([(x, y), (x+3, y), (x+17, y+7), (x+17, y+9),
                      (x+14, y+9), (x, y+3)], fill=dark)
        draw.line([(x+1, y), (x+16, y+7)], fill=board)
        draw.line([(x+13, y+6), (x+16, y+7)], fill=light)

    # An open box: far inside wall, bed planks, then the near outside wall.
    draw.polygon([(1, 9), (10, 1), (33, 4), (33, 13), (25, 23), (4, 20)], fill=ink)
    draw.polygon([(10, 2), (32, 5), (31, 11), (10, 8)], fill=dark)
    draw.line([(10, 2), (32, 5)], fill=light)
    draw.line([(11, 4), (30, 7)], fill=oak)
    draw.polygon([(4, 11), (10, 7), (30, 10), (24, 16)], fill=board)
    for x in (10, 16, 22, 27):
        y = 8 + (x-10)//6
        draw.line([(x, y), (x-5, y+4)], fill=oak)
    draw.polygon([(2, 9), (10, 2), (10, 7), (4, 14)], fill=oak)
    draw.line([(2, 9), (10, 2)], fill=light)
    draw.polygon([(25, 13), (32, 5), (31, 14), (25, 21)], fill=oak)
    draw.line([(25, 13), (32, 5)], fill=light)
    draw.line([(26, 17), (30, 12)], fill=dark)
    draw.polygon([(2, 10), (25, 13), (24, 22), (4, 19)], fill=oak)
    draw.line([(2, 10), (25, 13)], fill=light)
    draw.line([(3, 11), (23, 14)], fill=board)
    draw.line([(4, 15), (24, 18)], fill=dark)
    draw.line([(5, 16), (22, 18)], fill=board)
    for x, y in ((3, 10), (22, 13)):
        draw.line([(x, y), (x+1, y+8)], fill=dark, width=2)
        draw.line([(x, y), (x+1, y+7)], fill=board)
        draw.point((x, y+1), fill=glint)
    # Light through the six spokes keeps the wheel distinct from the boards.
    wheel = Image.new("RGBA", (18, 18))
    rim = ImageDraw.Draw(wheel)
    rim.ellipse((0, 0, 16, 17), fill=ink)
    rim.ellipse((1, 1, 15, 16), fill=board)
    rim.ellipse((3, 3, 13, 14), fill=(0, 0, 0, 0))
    for end in ((7, 2), (13, 5), (14, 11), (9, 15), (3, 13), (2, 6)):
        rim.line([(8, 9), end], fill=dark, width=2)
        rim.line([(8, 8), end], fill=board)
    rim.arc((1, 1, 15, 16), 182, 280, fill=light)
    rim.arc((1, 1, 15, 16), 15, 124, fill=oak)
    rim.rectangle((6, 7, 9, 10), fill=iron)
    rim.rectangle((6, 7, 8, 9), fill=metal)
    rim.point((6, 7), fill=glint)
    image.alpha_composite(wheel, (6, 14))
    return image


if __name__ == "__main__":
    handcart().save(Path(__file__).resolve().parents[1] / "assets/sprites/handcart_48x32.png")
