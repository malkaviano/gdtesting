"""Draw the 16px oak barrel with iron hoops for the prop scene."""

from pathlib import Path

from PIL import Image, ImageDraw


def build_barrel() -> Image.Image:
    palette = {
        "#": "#322636",  # Outline
        "s": "#664034",  # Oak, dark to light
        "w": "#985938",
        "a": "#c0854b",
        "h": "#e3ad6b",
        "i": "#414650",  # Iron, dark to light
        "m": "#677178",
        "+": "#a2afb0",
    }
    rows = (
        "................",
        ".....######.....",
        "...##haaaww##...",
        "..#ahhaaawaaw#..",
        "..#shaaawaaas#..",
        "..#awsswwssws#..",
        "..#mhaawswawi#..",
        ".#m++mmmmmmiii#.",
        ".#awsiimmmiiws#.",
        ".#ahwaawswawss#.",
        ".#aawaawswawss#.",
        ".#m+waawswawii#.",
        "..#m++mmmmiii#..",
        "..#awwaawswss#..",
        "...##wwaaws##...",
        ".....######.....",
    )
    image = Image.new("RGBA", (16, 16))
    draw = ImageDraw.Draw(image)
    draw.ellipse((1, 12, 15, 15), fill=(23, 20, 30, 80))
    for y, row in enumerate(rows):
        for x, pixel in enumerate(row):
            if pixel != ".":
                draw.point((x, y), fill=palette[pixel])
    return image


if __name__ == "__main__":
    build_barrel().save(Path(__file__).resolve().parents[1] / "assets/sprites/barrel_16x16.png")
