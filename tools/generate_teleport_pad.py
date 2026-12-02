"""Draw a crisp 32x32 stone teleport pad with glowing arcane runes."""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
INK = "#1b1d2b"
STONE_SHD = "#40465e"
STONE_MID = "#626b8a"
STONE_HI = "#8c96b8"
CORE_DARK = "#243b5e"
CORE_MID = "#48a4e0"
CORE_HI = "#a8ecff"


def build_teleport_pad() -> Image.Image:
    img = Image.new("RGBA", (32, 32))
    d = ImageDraw.Draw(img)

    # Outer stone plinth shadow & ring.
    d.ellipse((2, 6, 30, 30), fill=(14, 18, 32, 105))
    d.ellipse((2, 4, 30, 28), fill=STONE_SHD, outline=INK)
    d.ellipse((4, 5, 28, 25), fill=STONE_MID)
    d.arc((4, 5, 28, 25), 200, 340, fill=STONE_HI, width=1)

    # Glowing inner portal basin.
    d.ellipse((7, 8, 25, 22), fill=CORE_DARK, outline=INK)
    d.ellipse((9, 10, 23, 20), fill=CORE_MID)
    d.ellipse((12, 12, 20, 18), fill=CORE_HI)

    # Four cardinal carved runes on the stone rim.
    for rx, ry in ((16, 6), (16, 24), (5, 15), (27, 15)):
        d.rectangle((rx - 1, ry - 1, rx + 1, ry + 1), fill=CORE_HI)

    return img


if __name__ == "__main__":
    out = ROOT / "assets/sprites/teleport_pad_32x32.png"
    build_teleport_pad().save(out)
