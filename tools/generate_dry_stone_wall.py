"""Draw two courses of loose fieldstone with exposed faces and an uneven crest."""

from pathlib import Path

from PIL import Image, ImageDraw

from generate_well import LIGHT, MORTAR, PALE, SHADE, STONE


def dry_stone_wall():
    image = Image.new("RGBA", (48, 16))
    draw = ImageDraw.Draw(image)

    def slab(top, face, top_color, face_color):
        draw.polygon(face, fill=face_color, outline=MORTAR)
        draw.polygon(top, fill=top_color)

    # Broad footing stones bear the load. Small wedges fill the open joints.
    slab([(0, 11), (4, 8), (11, 8), (13, 10), (10, 12), (2, 12)],
         [(0, 11), (12, 9), (13, 14), (10, 15), (1, 15)], STONE, SHADE)
    slab([(12, 10), (16, 8), (24, 9), (23, 11), (14, 12)],
         [(12, 10), (24, 9), (24, 14), (21, 15), (13, 14)], PALE, STONE)
    slab([(24, 10), (28, 8), (33, 9), (36, 11), (27, 12)],
         [(24, 10), (34, 9), (37, 12), (35, 15), (26, 15)], STONE, SHADE)
    slab([(35, 10), (38, 7), (44, 7), (47, 9), (43, 11), (37, 11)],
         [(35, 10), (45, 8), (47, 9), (46, 13), (42, 14), (36, 14)], PALE, STONE)
    draw.line([(22, 14), (25, 13)], fill=SHADE)

    # The crest follows the upper faces of the stones themselves.
    slab([(2, 7), (4, 4), (8, 3), (11, 4), (9, 6), (5, 7)],
         [(2, 7), (8, 4), (11, 4), (10, 8), (8, 9), (3, 10)], PALE, STONE)
    slab([(10, 6), (13, 3), (19, 1), (22, 3), (19, 5), (14, 6)],
         [(10, 6), (20, 2), (22, 3), (21, 7), (18, 9), (10, 9)], LIGHT, STONE)
    slab([(21, 6), (25, 3), (30, 3), (32, 5), (29, 6), (24, 7)],
         [(21, 6), (29, 3), (32, 5), (31, 8), (27, 10), (21, 9)], STONE, SHADE)
    slab([(31, 5), (35, 2), (41, 2), (44, 4), (40, 5), (34, 6)],
         [(31, 5), (40, 2), (44, 4), (42, 7), (37, 8), (32, 8)], PALE, STONE)
    # Fracture planes break up the broad faces without speckling the silhouette.
    draw.polygon([(18, 7), (21, 5), (20, 7), (18, 8), (16, 8)], fill=SHADE)
    draw.polygon([(42, 11), (46, 9), (45, 12), (42, 13), (40, 13)], fill=SHADE)
    draw.line([(4, 11), (7, 10), (9, 10)], fill=PALE)
    draw.line([(6, 5), (8, 4)], fill=LIGHT)
    draw.line([(17, 13), (19, 12)], fill=PALE)
    draw.line([(39, 3), (40, 4)], fill=STONE)
    draw.line([(3, 13), (6, 12), (8, 12)], fill="#74816a")
    draw.line([(29, 9), (31, 8), (33, 8)], fill="#63745e")
    return image


if __name__ == "__main__":
    dry_stone_wall().save(Path(__file__).resolve().parents[1] / "assets/sprites/dry_stone_wall_48x16.png")
