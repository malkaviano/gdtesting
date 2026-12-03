"""Draw the intact oak barrel and its scattered staves and hoops."""

from pathlib import Path

from PIL import Image, ImageDraw


PALETTE = {
    "#": "#322636",  # Outline
    "s": "#664034",  # Oak, dark to light
    "w": "#985938",
    "a": "#c0854b",
    "h": "#e3ad6b",
    "i": "#414650",  # Iron, dark to light
    "m": "#677178",
    "+": "#a2afb0",
}


def paint_pixels(draw, rows, x=0, y=0):
    for dy, row in enumerate(rows):
        for dx, pixel in enumerate(row):
            if pixel != ".":
                draw.point((x + dx, y + dy), fill=PALETTE[pixel])


def build_barrel() -> Image.Image:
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
    paint_pixels(draw, rows)
    return image


def build_destroyed_barrel() -> Image.Image:
    image = Image.new("RGBA", (24, 16))
    draw = ImageDraw.Draw(image)
    draw.ellipse((4, 10, 19, 15), fill=(23, 20, 30, 80))

    # Jagged staves above the dark hollow, still held together by the lower hoop.
    paint_pixels(draw, (
        "...h.........",
        "..#a......h..",
        "..#aw...a#a..",
        ".h#aw#.#s#w#.",
        ".#was###s#ws.",
        ".#awsssssaws.",
        "#hwahwssawws#",
        ".m++mmmmiiis.",
        ".#waaawwsss#.",
        "...#######...",
    ), 5, 5)

    # Two fallen pieces of oak and the bent upper hoop lying on its side.
    paint_pixels(draw, (
        "ha#.....",
        "#haw#...",
        ".#haaw#.",
        "...#wws#",
        ".....#s#",
    ), 0, 8)
    paint_pixels(draw, (
        ".....ah#",
        "...#ahw#",
        "..#aaws.",
        ".#aws#..",
        "#ws#....",
    ), 16, 5)
    paint_pixels(draw, (
        "..+++mi..",
        ".m.....i.",
        "..immmii.",
    ), 15, 12)
    return image


def build_large_barrel() -> Image.Image:
    image = Image.new("RGBA", (24, 24))
    draw = ImageDraw.Draw(image)
    draw.ellipse((2, 18, 23, 23), fill=(23, 20, 30, 80))
    # Curved stave ends and two bands follow the bulge of the larger cask.
    rows = (
        ".......########.......",
        "....###hhaaawww###....",
        "...#hhaaawaaawswww#...",
        "..#ahaaawaaawswwwss#..",
        "..#whhaaawaaawswwss#..",
        "..#shhhhaaaawwwwsss#..",
        ".#wwsahhhhhhaaaawssw#.",
        ".#iiissaaaawwwwssiii#.",
        ".#m++mmmmmmmiiimmiii#.",
        "#ammmm++++mmmmmiimiiw#",
        "#awshiimmmmmiiiiiwsws#",
        "#awshhaaawwaaswwawsws#",
        "#hwshhaaawwaaswwawsws#",
        "#hwshhaaawwaaswwawsws#",
        "#awshhaaawwaaswwawsws#",
        "#awshaaaawwaaswwawsws#",
        ".#mmshaaawwaaswwasii#.",
        ".#m+mmmmmmmmmmmiiiii#.",
        ".#ammm++++mmmmmmiiii#.",
        "..#wsiiimmmmmiiisss#..",
        "..#wsahaaawwaswwsss#..",
        "...#sahaaawwaswwss#...",
        "....###wwwwssss###....",
        ".......########.......",
    )
    paint_pixels(draw, rows, 1)
    return image


def build_large_destroyed_barrel() -> Image.Image:
    image = Image.new("RGBA", (32, 24))
    draw = ImageDraw.Draw(image)
    draw.ellipse((3, 17, 29, 23), fill=(23, 20, 30, 80))
    # The broken lower hoop holds a few upright staves at the foot pivot.
    paint_pixels(draw, (
        "....h............",
        "....ha...........",
        "...#ha.......h...",
        "...#hw......#a...",
        ".h.#hw.....#aw.h.",
        ".a##hw..h..#aw#a.",
        "#aw#aw.#a.#sawsw#",
        "#awssw#aw#ssawss#",
        "#sww##sswss##wss#",
        "#saawwwsswwwwsss#",
        ".m++mmmmmmmmiii#.",
        ".#mmm++++mmmiii#.",
        "..#waawwswwsss#..",
        "...##wwwssss##...",
        ".....#######.....",
    ), 8, 9)
    paint_pixels(draw, ("ha#.....", "#haw#...", ".#haww#.", "...#aws#", ".....##."), 0, 16)
    paint_pixels(draw, (".....ah#", "...#ahw#", "..#awws.", ".#aws#..", "#ws#...."), 24, 13)
    paint_pixels(draw, ("..++++mi..", ".m.....ii.", "i.......m.", ".immmmmii."), 20, 20)
    return image


if __name__ == "__main__":
    sprites = Path(__file__).resolve().parents[1] / "assets/sprites"
    build_barrel().save(sprites / "barrel_16x16.png")
    build_destroyed_barrel().save(sprites / "barrel_destroyed_24x16.png")
    build_large_barrel().save(sprites / "barrel_24x24.png")
    build_large_destroyed_barrel().save(sprites / "barrel_destroyed_32x24.png")
