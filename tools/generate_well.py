"""Draw a low fieldstone well in three-quarter view."""

from math import cos, radians, sin
from pathlib import Path

from PIL import Image, ImageDraw


MORTAR = "#43444a"
SHADE = "#59616a"
STONE = "#78838a"
PALE = "#98a1a0"
LIGHT = "#bac0b5"


def arc(start, end, radius, depth, center_y):
    """Sample one stone edge on the projected circle, including both joints."""
    steps = max(1, round((end - start) / 8))
    points = []
    for step in range(steps + 1):
        angle = radians(start + (end - start) * step / steps)
        points.append((round(23.5 + radius * cos(angle)), round(center_y + depth * sin(angle))))
    return points


def wall_course(draw, joints, top, bottom, faces):
    # Bed joints rise and fall a pixel where two pieces of fieldstone meet.
    for index, (start, end) in enumerate(zip(joints, joints[1:])):
        upper = arc(start, end, 20, 8, top)
        lower = arc(start, end, 20, 8, bottom)
        upper[0] = (upper[0][0], upper[0][1] + index % 2)
        upper[-1] = (upper[-1][0], upper[-1][1] + (index + 1) % 2)
        draw.polygon(upper + lower[::-1], fill=faces[index], outline=MORTAR)
        draw.line([(x, y + 1) for x, y in upper[1:-1]], fill=STONE if faces[index] == SHADE else PALE)


def well_curb():
    image = Image.new("RGBA", (48, 48))
    draw = ImageDraw.Draw(image)

    # Two offset courses carry a projecting cap. Light falls from the upper left.
    wall_course(draw, [0, 36, 64, 101, 126, 157, 180], 31, 39,
                [SHADE, SHADE, STONE, STONE, PALE, STONE])
    wall_course(draw, [0, 20, 51, 82, 117, 144, 180], 25, 32,
                [SHADE, STONE, SHADE, STONE, PALE, STONE])

    # The shaft wall is visible above a sliver of still water at its foot.
    draw.ellipse((2, 12, 45, 31), fill=MORTAR)
    draw.ellipse((8, 15, 39, 28), fill="#27343b")
    draw.arc((9, 16, 38, 29), 192, 336, fill="#48535a", width=2)
    draw.ellipse((10, 21, 37, 29), fill="#385458")
    draw.line([(15, 24), (21, 24), (23, 23)], fill="#658385")
    draw.line([(27, 25), (30, 25)], fill="#526e72")

    # Each capstone has its own top and exposed edge. A wider stone spans the front.
    joints = [0, 29, 57, 92, 124, 153, 180, 216, 246, 280, 311, 342, 360]
    tops = [STONE, PALE, PALE, LIGHT, PALE, LIGHT, STONE, PALE, LIGHT, PALE, STONE, PALE]
    for index, (start, end) in enumerate(zip(joints, joints[1:])):
        outer = arc(start, end, 22, 10, 22)
        inner = arc(start, end, 15, 6, 22)
        if end <= 180:
            foot = [(x, y + 4) for x, y in outer]
            draw.polygon(outer + foot[::-1], fill=STONE if start >= 90 else SHADE, outline=MORTAR)
        draw.polygon(outer + inner[::-1], fill=tops[index], outline=SHADE)
        edge = inner if start >= 180 else outer
        draw.line(edge[1:-1], fill=LIGHT if tops[index] != STONE else PALE)

    # Chips and damp moss collect in a few low joints.
    draw.line([(10, 17), (12, 17), (13, 18)], fill=STONE)
    draw.line([(25, 12), (26, 13), (26, 14)], fill=STONE)
    draw.line([(9, 27), (12, 28)], fill=LIGHT)
    draw.line([(27, 31), (28, 30), (30, 30)], fill=STONE)
    draw.line([(8, 34), (11, 35), (12, 37)], fill=STONE)
    draw.line([(30, 36), (32, 35), (34, 35)], fill=PALE)
    draw.line([(9, 41), (11, 41), (13, 43), (15, 43)], fill="#646e52")
    draw.line([(5, 35), (7, 35), (8, 36)], fill="#79856c")
    draw.line([(29, 45), (32, 45), (33, 43), (36, 43)], fill="#536557")
    draw.point((10, 40), fill="#8b9569")
    return image


if __name__ == "__main__":
    well_curb().save(Path(__file__).resolve().parents[1] / "assets/sprites/well_curb_48x48.png")
