"""Draw a raised plank henhouse with a shingled roof and a pop-hole ramp."""

from pathlib import Path

from PIL import Image, ImageDraw

from generate_barrel import PALETTE


def chicken_coop():
    image = Image.new("RGBA", (40, 32))
    draw = ImageDraw.Draw(image)
    ink, shade, oak, cut, light = (PALETTE[key] for key in "#swah")
    eave, shingle, sun = "#47514c", "#708075", "#a5ab92"

    # Short feet carry the sill above the ground.
    for x, y in ((4, 28), (25, 28), (33, 23)):
        draw.rectangle((x, y - 4, x + 2, y), fill=shade, outline=ink)
    draw.rectangle((3, 11, 28, 25), fill=cut, outline=ink)
    for y in (17, 21):
        draw.line((4, y, 27, y), fill=oak)
        draw.line((5, y + 1, 24, y + 1), fill=light)
    draw.line((4, 24, 26, 24), fill=shade)
    draw.polygon([(27, 11), (35, 6), (35, 21), (27, 26)], fill=oak, outline=ink)

    # A projecting nest box with a sloping lid hangs from the shaded side.
    draw.polygon([(29, 16), (35, 13), (38, 15), (38, 20), (31, 24), (29, 22)],
                 fill=cut, outline=ink)
    draw.polygon([(28, 16), (35, 12), (39, 15), (32, 19)], fill=eave, outline=ink)
    draw.line((30, 16, 35, 13), fill=sun)
    draw.line((32, 20, 32, 22), fill=shade)

    # Stagger the joints in the two courses of weathered shingles.
    draw.polygon([(0, 12), (9, 1), (35, 1), (38, 6), (29, 14), (1, 14)],
                 fill=eave, outline=ink)
    draw.polygon([(2, 12), (10, 2), (34, 2), (27, 12)], fill=shingle)
    draw.line((5, 8, 29, 8), fill=eave)
    draw.line((6, 7, 30, 7), fill=sun)
    for x in (12, 18, 24, 30):
        draw.line((x, 2, x - 3, 6), fill=eave)
    for x in (9, 16, 22, 28):
        draw.line((x, 8, x - 3, 12), fill=eave)
    draw.line((1, 13, 27, 13), fill=shade)

    # A hen-sized dark opening, pale timber jambs and a short cleated ramp.
    draw.rectangle((11, 16, 19, 25), fill=shade, outline=ink)
    draw.rectangle((13, 18, 17, 24), fill=ink)
    draw.line((11, 16, 19, 16), fill=light)
    draw.line((12, 18, 12, 24), fill=cut)
    draw.polygon([(12, 24), (19, 24), (16, 31), (7, 31)], fill=oak, outline=ink)
    draw.line((11, 26, 17, 26), fill=light)
    draw.line((9, 29, 15, 29), fill=cut)
    return image


if __name__ == "__main__":
    chicken_coop().save(Path(__file__).resolve().parents[1] / "assets/sprites/chicken_coop_40x32.png")
