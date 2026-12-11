"""Draw a looping pixel-art plume rising from the smithy's chimney."""

from math import sin, tau
from pathlib import Path

from PIL import Image, ImageDraw


CELL = (24, 32)
FRAME_COUNT = 8


def smoke_frame(frame):
    image = Image.new("RGBA", CELL)
    draw = ImageDraw.Draw(image)
    for height in range(31):
        t = height / 30
        # The curl travels upwards. Its movement and width grow away from the flue.
        wave = tau * (frame / FRAME_COUNT - height / 15)
        center = 6 + 10 * t ** 1.6 + (0.35 + 2.5 * t) * sin(wave)
        width = 2 + t * (2.5 + 2 * sin(wave + 0.9))
        left, right = round(center - width), round(center + width)
        y = 31 - height
        opacity = round(170 * (1 - t) ** 0.8)
        draw.line((left, y, right, y), fill=(158, 153, 149, opacity))
        draw.line((left, y, round(center), y), fill=(196, 189, 176, opacity))
        if height > 16:
            # The middle thins out, leaving a pair of fading wisps.
            gap = round((height - 16) / 7)
            draw.line((round(center) - gap, y, round(center), y), fill=(0, 0, 0, 0))
    return image


def main():
    sprites = Path(__file__).resolve().parents[1] / "assets/sprites"
    width, height = CELL
    strip = Image.new("RGBA", (width * FRAME_COUNT, height))
    for index in range(FRAME_COUNT):
        strip.paste(smoke_frame(index), (index * width, 0))
    strip.save(sprites / "hearth_smoke_24x32.png")


if __name__ == "__main__":
    main()
