"""Hand-anchored pixel art for the player's off-hand shield."""

from dataclasses import dataclass

from canvas import Canvas


@dataclass(frozen=True)
class ShieldView:
    grip: tuple[int, int]
    rows: tuple[str, ...]


@dataclass(frozen=True)
class ShieldModel:
    name: str
    palette: dict[str, tuple[int, int, int, int]]
    front: ShieldView
    back: ShieldView
    near_side: ShieldView
    far_side: ShieldView

    def draw(self, canvas: Canvas, view: ShieldView, hand: tuple[int, int]):
        x = hand[0] - view.grip[0]
        y = hand[1] - view.grip[1]
        for row, pixels in enumerate(view.rows):
            for col, ink in enumerate(pixels):
                if ink != ".":
                    canvas.p(x + col, y + row, self.palette[ink])


# A shallow oak round shield with an iron rim and a small domed boss.
# Side views are authored facing left, before the right-facing pose is flipped.
OAK_ROUND = ShieldModel(
    name="oak_shield",
    palette={
        "#": (46, 38, 39, 255),
        "r": (99, 105, 112, 255),
        "R": (161, 162, 155, 255),
        "h": (179, 127, 77, 255),
        "w": (143, 94, 57, 255),
        "s": (105, 66, 45, 255),
        "d": (78, 50, 38, 255),
    },
    front=ShieldView((5, 5), (
        "...####....",
        ".##RRRr##..",
        ".#Rhwhwsr#.",
        "#Rhwhwwswr#",
        "#RhwwRrwsr#",
        "#RwwRrrwsr#",
        "#rwwrr#wsr#",
        "#rwswsswsr#",
        ".#rwwswsr#.",
        ".##rrsrr##.",
        "...#####...",
    )),
    back=ShieldView((4, 5), (
        "..####...",
        ".#rrsr##.",
        ".rswswsr#",
        "#rswswsd#",
        "#rssddsdr",
        "#rddssddr",
        "#rswswsdr",
        "#rswswsd#",
        ".rswswsr#",
        ".#rsssr#.",
        "..#####..",
    )),
    near_side=ShieldView((3, 5), (
        "..####..",
        ".#RRrr#.",
        ".Rhhwsr#",
        "#Rhwwsr#",
        "#RRrwsr#",
        "#Rrrwsr#",
        "#rr#wsr#",
        "#rwwssr#",
        ".rwwsr#.",
        ".#rrr#..",
        "..###...",
    )),
    far_side=ShieldView((3, 5), (
        "..###..",
        ".#rrr#.",
        ".rswsr#",
        "#rswsd#",
        "#rsssd#",
        "#rdddd#",
        "#rswsd#",
        "#rswsd#",
        ".rswsr#",
        ".#rrr#.",
        "..###..",
    )),
)

SHIELDS = {OAK_ROUND.name: OAK_ROUND}
