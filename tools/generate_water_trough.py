"""Draw a split oak log hewn into a water trough."""

from pathlib import Path

from PIL import Image, ImageDraw

from generate_barrel import PALETTE


def water_trough():
    image = Image.new("RGBA", (48, 16))
    draw = ImageDraw.Draw(image)
    ink, bark, oak, cut, light = (PALETTE[key] for key in "#swah")

    # Two short chocks hold the rounded trunk level.
    draw.polygon([(7, 11), (13, 11), (12, 15), (6, 15)], fill=bark)
    draw.line([(7, 14), (9, 14)], fill=cut)
    draw.polygon([(36, 9), (41, 9), (40, 13), (35, 13)], fill=bark)
    draw.line([(36, 12), (38, 12)], fill=oak)

    draw.polygon([(1, 7), (3, 4), (9, 3), (32, 2), (42, 0), (45, 1),
                  (47, 4), (46, 8), (43, 10), (14, 13), (5, 14), (2, 12)],
                 fill=bark, outline=ink)
    draw.polygon([(2, 6), (7, 3), (27, 3), (41, 1), (44, 1), (46, 3),
                  (45, 6), (39, 7), (10, 11), (5, 11)], fill=cut)
    draw.line([(5, 4), (10, 3), (27, 3), (41, 1)], fill=light)
    # The far wall stays visible above the water. The near cut lip overlaps it.
    draw.polygon([(6, 6), (12, 4), (29, 4), (40, 2), (43, 3), (42, 5),
                  (35, 7), (12, 9), (6, 9)], fill="#393c38")
    draw.polygon([(8, 7), (16, 6), (27, 6), (39, 4), (42, 4), (39, 6),
                  (27, 7), (13, 9), (8, 9)], fill="#44686a")
    draw.line([(14, 7), (20, 7), (23, 6)], fill="#95aca0")
    draw.line([(29, 6), (33, 5)], fill="#658585")
    draw.line([(5, 10), (12, 10), (24, 8), (32, 8), (43, 6)], fill=light)
    draw.line([(10, 12), (17, 11), (22, 11), (26, 10), (34, 10)], fill=oak)
    draw.line([(35, 8), (40, 8), (44, 7)], fill=oak)

    # The left end shows the U-shaped cut and two bands of end grain.
    draw.polygon([(1, 6), (3, 5), (4, 7), (6, 9), (8, 10), (7, 13),
                  (4, 13), (2, 11)], fill=cut)
    draw.line([(2, 6), (3, 8), (5, 10), (7, 10)], fill=light)
    draw.line([(2, 9), (4, 11), (6, 12)], fill=oak)
    return image


if __name__ == "__main__":
    water_trough().save(Path(__file__).resolve().parents[1] / "assets/sprites/water_trough_48x16.png")
