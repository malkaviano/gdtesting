"""Draw the well keeper's earthenware jug on a 16 px grid."""

from pathlib import Path

from PIL import Image, ImageDraw


CLAY = {"#": "#50353a", "s": "#834a3d", "r": "#ac6145", "a": "#ce8056", "h": "#e8ab77"}


def water_jug():
    rows = (
        ".....####.......",
        "....shssa#......",
        "....#aarr#......",
        ".....sars..ss...",
        ".....sars#ahrs..",
        "....saaars#..ar#",
        "...sahhaars..ar#",
        "..sahaaaars..rs#",
        "..sahaaaarssrs#.",
        ".sahaaaaarrs#...",
        ".saaaaaarrrs#...",
        ".sraaaaarrrs#...",
        "..sraaarrrss#...",
        "...srrrrrss#....",
        "....srrrss#.....",
        "....#sssss#.....",
    )
    image = Image.new("RGBA", (16, 16))
    draw = ImageDraw.Draw(image)
    for y, row in enumerate(rows):
        for x, key in enumerate(row):
            if key != ".":
                draw.point((x, y), fill=CLAY[key])
    return image


if __name__ == "__main__":
    water_jug().save(Path(__file__).resolve().parents[1] / "assets/sprites/water_jug_16x16.png")
