"""Generate grayscale pixel art for tintable Godot particles."""

import argparse
from pathlib import Path

from PIL import Image, ImageDraw


def draw_droplet() -> Image.Image:
    image = Image.new("RGBA", (5, 5))
    draw = ImageDraw.Draw(image)
    draw.polygon([(2, 0), (4, 2), (4, 3), (3, 4), (1, 4), (0, 3), (0, 2)], fill="#858585")
    draw.ellipse((1, 1, 3, 3), fill="#dddddd")
    draw.point((1, 2), fill="white")
    return image


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out-dir", type=Path, default=Path(__file__).resolve().parents[1] / "assets/sprites")
    out_dir = parser.parse_args().out_dir
    out_dir.mkdir(parents=True, exist_ok=True)
    draw_droplet().save(out_dir / "particle_droplet.png")
