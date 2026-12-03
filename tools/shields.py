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

# A tall knightly steel kite shield with a bright rim, brass crest, and pointed base.
# Side views are authored facing left, before the right-facing pose is flipped.
KITE_SHIELD = ShieldModel(
    name="kite_shield",
    palette={
        "#": (26, 32, 50, 255),
        "E": (238, 244, 255, 255),
        "H": (192, 206, 224, 255),
        "M": (138, 154, 180, 255),
        "S": (88, 102, 130, 255),
        "D": (56, 66, 92, 255),
        "G": (246, 210, 96, 255),
        "g": (188, 138, 48, 255),
        "L": (112, 64, 42, 255),
        "l": (72, 40, 28, 255),
    },
    front=ShieldView((6, 6), (
        "...#######...",
        ".##EEEEEMM##.",
        "#EEHHHMMMSSS#",
        "#EHHHGGgSSSD#",
        "#EHHGGGGgSSD#",
        "#EHHMMGMSSSD#",
        "#EHHMMgMSSSD#",
        ".#EHMMGMSSD#.",
        ".#EHMMgMSDD#.",
        "..#EHMMSSD#..",
        "..#EMMSSDD#..",
        "...#EMMSD#...",
        "....#EMD#....",
        ".....#D#.....",
        "......#......",
    )),
    back=ShieldView((5, 6), (
        "..#######..",
        ".#MMMMMMM#.",
        "#MMMMMMMMD#",
        "#MMLLLLLlD#",
        "#MMlllllSD#",
        "#MMSMSSSSD#",
        "#MMLLLLLlD#",
        ".#MlllllD#.",
        ".#MMSSSSD#.",
        "..#MSSSD#..",
        "..#MSSDD#..",
        "...#MSD#...",
        "...#SSD#...",
        "....#D#....",
        ".....#.....",
    )),
    near_side=ShieldView((5, 5), (
        "..#####..",
        ".#EEEMM#.",
        "#EEHMMSD#",
        "#EHMGGSD#",
        "#EHMMgSD#",
        "#EHMMSSD#",
        "#EHMMSSD#",
        ".#EHMSDD#",
        ".#EHMSSD#",
        "..#EMSD#.",
        "..#MSDD#.",
        "...#SD#..",
        "...#SD#..",
        "...#D#...",
        "....#....",
    )),
    far_side=ShieldView((4, 5), (
        "..####..",
        ".#EMMM#.",
        "#EHMMMD#",
        "#EMLLlD#",
        "#EMMSSD#",
        "#EMSSSD#",
        "#EMLLlD#",
        ".#MSSDD#",
        ".#MSSDD.",
        "..#SDD#.",
        "..#SDD#.",
        "...#SD#.",
        "...#D#..",
        "....##..",
        "....#...",
    )),
)

SHIELDS = {OAK_ROUND.name: OAK_ROUND, KITE_SHIELD.name: KITE_SHIELD}
