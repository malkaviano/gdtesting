"""Draw woven willow fencing and the two poses of its oak field gate."""

from pathlib import Path

from PIL import Image, ImageDraw

from generate_barrel import PALETTE as OAK


SPRITES = Path(__file__).resolve().parents[1] / "assets" / "sprites"
BARK = "#493333"
WILLOW = "#8d6546"
PEELED = "#bd9765"
TWIG = "#69503f"


def stake(draw, x, foot, height, lean=0):
    top = foot - height + 1
    draw.polygon([(x + lean, top + 1), (x + lean + 2, top), (x + lean + 4, top + 2),
                  (x + 3, foot), (x, foot)], fill=OAK["s"], outline=BARK)
    draw.line([(x + lean + 1, top + 2), (x + 1, foot - 2)], fill=OAK["a"])
    draw.line([(x + lean + 1, top + 1), (x + lean + 2, top + 1)], fill=OAK["h"])
    if height >= 20:
        draw.line([(x, top + 6), (x + 3, top + 7)], fill=PEELED)
        draw.point((x + 2, foot - 3), fill=OAK["w"])


def weave(draw, start, end, foot):
    # Each rod bends around a stake. Neighbouring rods pass on opposite sides.
    for course, color in enumerate((WILLOW, PEELED, WILLOW, PEELED)):
        points = []
        for x in range(start, end + 1):
            phase = (x + 13 * course) % 32
            bend = int(5 <= phase < 16) - int(20 <= phase < 29)
            y = foot - 2 - course * 3 + bend
            points.append((x, y))
        draw.line([(x, y + 2) for x, y in points], fill=BARK)
        draw.line([(x, y + 1) for x, y in points], fill=TWIG)
        draw.line(points, fill=color)
        for x, y in points:
            if (x + course * 13) % 32 < 6:
                draw.point((x, y), fill=TWIG)


def panel(width, height, start, end, uprights):
    image = Image.new("RGBA", (width, height))
    draw = ImageDraw.Draw(image)
    foot = height - 1
    for index, x in enumerate(uprights):
        stake(draw, x, foot, 15 + index % 2, index % 2)
    weave(draw, start, end, foot)
    for index, x in enumerate(uprights):
        for course in range(index % 2, 4, 2):
            y = foot - 2 - course * 3
            draw.line([(x + 1, y - 1), (x + 1, y + 1)], fill=OAK["a"])
            draw.line([(x + 2, y - 1), (x + 2, y + 1)], fill=OAK["s"])
    return image


def fence_corner():
    image = Image.new("RGBA", (32, 32))
    draw = ImageDraw.Draw(image)
    stake(draw, 14, 14, 15)
    stake(draw, 8, 22, 15)
    for course in range(4):
        top = 12 - course * 3
        points = [(16, top), (13, top + 4), (10, top + 7),
                  (9 - course % 2, top + 10), (4, top + 16)]
        draw.line([(x, y + 2) for x, y in points], fill=BARK, width=2)
        draw.line(points, fill=WILLOW if course % 2 else TWIG, width=2)
    image.alpha_composite(panel(32, 16, 3, 31, [2, 22]), (0, 16))
    return image


def gate(opened):
    image = Image.new("RGBA", (32, 32))
    draw = ImageDraw.Draw(image)
    stake(draw, 0, 31, 22)
    stake(draw, 28, 31, 20, -1)
    # Project the same joinery along the hinge axis in the open pose.
    def joint(u, y):
        if opened:
            return (1 + round(u * 0.36), y - round(u * 0.50))
        return (4 + u, y)

    def timber(points, color):
        draw.polygon([joint(u, y) for u, y in points], fill=color)

    for y in (15, 24):
        timber([(0, y), (23, y), (23, y+3), (0, y+3)], OAK["s"])
        draw.line([joint(0, y), joint(23, y)], fill=OAK["h"])
        draw.line([joint(0, y+1), joint(23, y+1)], fill=OAK["a"])
    for u in (1, 20):
        timber([(u, 14), (u+2, 14), (u+2, 28), (u, 28)], OAK["w"])
        draw.line([joint(u+2, 14), joint(u+2, 28)], fill=OAK["s"], width=2)
        draw.line([joint(u, 14), joint(u, 27)], fill=OAK["a"])
    timber([(2, 24), (18, 16), (21, 16), (20, 18), (4, 26), (2, 26)], OAK["w"])
    draw.line([joint(2, 24), joint(18, 16)], fill=OAK["h"])
    for y in (16, 25):
        draw.line([joint(0, y), joint(5, y)], fill=OAK["i"])
        draw.point(joint(1, y), fill=OAK["+"])
    draw.line([joint(20, 17), joint(23, 17)], fill=OAK["m"])
    return image


if __name__ == "__main__":
    for name, image in (
        ("wattle_straight", panel(48, 16, 0, 47, [6, 22, 40])),
        ("wattle_end", panel(24, 24, 0, 19, [4, 17])),
        ("wattle_corner", fence_corner()),
        ("field_gate_closed", gate(False)),
        ("field_gate_open", gate(True)),
    ):
        image.save(SPRITES / f"{name}_{image.width}x{image.height}.png")
