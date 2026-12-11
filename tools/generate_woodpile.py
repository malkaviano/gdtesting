"""Draw stacked split logs with their cut ends facing the lane."""

from pathlib import Path

from PIL import Image, ImageDraw

from generate_barrel import PALETTE


def woodpile():
    image = Image.new("RGBA", (40, 32))
    draw = ImageDraw.Draw(image)
    ink, bark, oak, cut, light = (PALETTE[key] for key in "#swah")

    def billet(x, y, length, rise, split):
        # Draw the bark first, then the end grain over the near end of each log.
        draw.polygon([(x - 4, y - 2), (x - 1, y - 5), (x + length, y - rise - 4),
                      (x + length + 4, y - rise - 1), (x + length + 4, y - rise + 2),
                      (x + 3, y + 4), (x - 3, y + 3)], fill=bark, outline=ink)
        draw.line([(x, y - 4), (x + length - 1, y - rise - 3)], fill=cut if split else oak, width=2)
        draw.line([(x + 4, y), (x + 8, y - 1), (x + length + 2, y - rise)], fill=oak)
        crown = [(x - 4, y - 1), (x + 1, y - 4)] if split else [(x - 3, y - 3), (x, y - 4)]
        draw.polygon(crown + [(x + 3, y - 2), (x + 4, y + 1), (x + 2, y + 4),
                              (x - 2, y + 4), (x - 4, y + 2)], fill=cut, outline=bark)
        draw.line([(x - 2, y - 1), (x, y - 2), (x + 1, y - 2)], fill=light)
        if split:
            draw.line([(x + 1, y - 3), (x, y), (x + 1, y + 1)], fill=oak)
        else:
            draw.line([(x - 2, y + 1), (x, y + 2), (x + 2, y + 1)], fill=oak)

    billet(25, 25, 10, 6, False)
    billet(16, 27, 12, 7, True)
    billet(6, 26, 12, 7, False)
    billet(20, 20, 13, 7, False)
    billet(10, 19, 12, 7, True)
    billet(15, 12, 12, 6, True)
    return image


if __name__ == "__main__":
    woodpile().save(Path(__file__).resolve().parents[1] / "assets/sprites/woodpile_40x32.png")
