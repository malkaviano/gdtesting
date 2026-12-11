"""Draw an oak notice board with a painted proclamation."""

from pathlib import Path

from PIL import Image, ImageDraw

from generate_barrel import PALETTE


def notice_board():
    image = Image.new("RGBA", (24, 32))
    draw = ImageDraw.Draw(image)
    ink, shade, oak, cut, light = (PALETTE[key] for key in "#swah")

    for x in (1, 19):
        draw.polygon([(x, 2), (x + 2, 0), (x + 3, 2), (x + 3, 31), (x, 31)],
                     fill=shade, outline=ink)
        draw.line((x + 1, 3, x + 1, 29), fill=cut)
        draw.point((x + 2, 2), fill=light)
    draw.rectangle((0, 3, 23, 6), fill=oak, outline=ink)
    draw.line((1, 3, 21, 3), fill=light)

    # Iron loops suspend a plank panel below the cap rail.
    for x in (6, 17):
        draw.line((x, 5, x, 9), fill=PALETTE["i"])
        draw.point((x, 6), fill=PALETTE["+"])
    draw.rectangle((3, 9, 20, 23), fill=oak, outline=ink)
    for y in (13, 18):
        draw.line((4, y, 19, y), fill=shade)
    draw.line((4, 22, 18, 22), fill=cut)

    # One bold mark on pale parchment stays legible at native resolution.
    draw.polygon([(6, 8), (17, 8), (17, 18), (15, 21), (6, 21)],
                 fill="#efda9d", outline="#9c774e")
    draw.line((7, 9, 15, 9), fill="#ffedbd")
    draw.point((7, 10), fill=shade)
    draw.point((15, 10), fill=shade)
    draw.rectangle((10, 11, 12, 14), fill="#853d38")
    draw.line((11, 15, 12, 15), fill="#853d38")
    draw.rectangle((11, 17, 12, 18), fill="#853d38")
    draw.line([(15, 20), (15, 18), (17, 18)], fill="#bd9c65")
    return image


if __name__ == "__main__":
    notice_board().save(Path(__file__).resolve().parents[1] / "assets/sprites/notice_board_24x32.png")
