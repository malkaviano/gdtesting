"""Draw 4-direction 32x32 pixel-art helmet overlay strips for Cloth Hood, Leather Cap, and Full Helm."""
from pathlib import Path
from PIL import Image

from canvas import Canvas

ROOT = Path(__file__).resolve().parents[1]
SPRITES_DIR = ROOT / "assets" / "sprites"
DIRECTIONS = ("down", "left", "right", "up")

def _rgba(value: str | tuple[int, int, int, int]) -> tuple[int, int, int, int]:
    if isinstance(value, tuple):
        return value
    s = value.lstrip("#")
    return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), 255)


def _pal(raw: dict[str, str | tuple[int, int, int, int]]) -> dict[str, tuple[int, int, int, int]]:
    return {k: _rgba(v) for k, v in raw.items()}


# Color palettes harmonized with palette.py (outlines hue-shifted, crisp 3-stop shading).
HOOD_PAL = _pal({
    "out": "#1c2b22",
    "deep": "#273f30",
    "shd": "#355842",
    "mid": "#4a7859",
    "hi": "#689e75",
    "trim": "#94784d",
    "shade": (20, 24, 32, 165),
})

CAP_PAL = _pal({
    "out": "#210c14",
    "deep": "#451727",
    "shd": "#6e243b",
    "mid": "#9c3852",
    "hi": "#c95d74",
    "band": "#33121e",
    "stud": "#e6bc67",
})

FULL_PAL = _pal({
    "out": "#212633",
    "deep": "#434c61",
    "shd": "#63708a",
    "mid": "#8c9bb8",
    "hi": "#c5d2e8",
    "trim": "#d6a64f",
    "trim_shd": "#8e6627",
    "slit": "#131620",
})


def _build_strip(drawer) -> Image.Image:
    strip = Image.new("RGBA", (128, 32))
    cells: dict[str, Image.Image] = {}
    for view in ("down", "left", "up"):
        c = Canvas(32, 32, ox=0, oy=0)
        drawer(c, view)
        cells[view] = c.img
    cells["right"] = cells["left"].transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    for col, view in enumerate(DIRECTIONS):
        strip.paste(cells[view], (col * 32, 0))
    return strip


def _draw_hood(c: Canvas, view: str) -> None:
    p = HOOD_PAL
    if view == "down":
        # Rounded adventurer cowl covering crown + cowlick (y=3..4), bangs & ears, open face.
        c.hline(12, 19, 3, p["out"])
        c.hline(10, 11, 4, p["out"])
        c.hline(12, 19, 4, p["mid"])
        c.hline(13, 17, 4, p["hi"])
        c.hline(20, 21, 4, p["out"])

        c.p(9, 5, p["out"])
        c.hline(10, 21, 5, p["mid"])
        c.hline(11, 18, 5, p["hi"])
        c.p(21, 5, p["shd"])
        c.p(22, 5, p["out"])

        # Front hood arch framing forehead cleanly above eyes (eyes at y=11..12).
        for y in (6, 7):
            c.p(9, y, p["out"])
            c.hline(10, 21, y, p["mid"] if y == 6 else p["shd"])
            c.hline(11, 14, y, p["hi"] if y == 6 else p["mid"])
            c.p(21, y, p["deep"])
            c.p(22, y, p["out"])
        c.p(8, 8, p["out"])
        c.hline(9, 22, 8, p["shd"])
        c.hline(11, 19, 8, p["mid"])
        c.p(22, 8, p["deep"])
        c.p(23, 8, p["out"])

        # Side cowl folds & brow shadow at y=9, opening onto face from x=11..20 on y=10..14.
        c.p(8, 9, p["out"])
        c.hline(9, 10, 9, p["mid"])
        c.hline(11, 20, 9, p["out"])
        c.hline(21, 22, 9, p["shd"])
        c.p(23, 9, p["out"])

        # Recessed shadow under cowl brow (semi-transparent dark over upper skin/brow row y=10).
        for x in range(11, 21):
            c.blend_p(x, 10, p["shade"])

        for y in (10, 11, 12, 13):
            outer_l = 8 if y <= 12 else 9
            outer_r = 23 if y <= 12 else 22
            c.p(outer_l, y, p["out"])
            for x in range(outer_l + 1, 11):
                c.p(x, y, p["mid"] if y <= 11 else p["shd"])
            c.p(10, y, p["out"])
            c.p(21, y, p["out"])
            for x in range(22, outer_r):
                c.p(x, y, p["shd"] if y <= 11 else p["deep"])
            c.p(outer_r, y, p["out"])

        # Neck cowl wrap framing chin (chin ends y=15, cowl collar meets tunic at y=15..16).
        c.p(9, 14, p["out"])
        c.p(10, 14, p["shd"])
        c.p(11, 14, p["out"])
        c.p(20, 14, p["out"])
        c.p(21, 14, p["deep"])
        c.p(22, 14, p["out"])

        c.hline(10, 13, 15, p["out"])
        c.hline(11, 13, 15, p["shd"])
        c.p(14, 15, p["trim"])
        c.hline(15, 16, 15, p["deep"])
        c.p(17, 15, p["trim"])
        c.hline(18, 21, 15, p["deep"])
        c.p(10, 15, p["out"])
        c.p(21, 15, p["out"])
        c.hline(11, 20, 16, p["out"])
    elif view == "left":
        # Left profile hood with pointed rear drape at back (x=22..24, y=8..14).
        c.hline(12, 19, 3, p["out"])
        c.hline(10, 21, 4, p["out"])
        c.hline(11, 20, 4, p["mid"])
        c.hline(12, 17, 4, p["hi"])

        c.p(9, 5, p["out"])
        c.hline(10, 21, 5, p["mid"])
        c.hline(11, 17, 5, p["hi"])
        c.p(22, 5, p["out"])

        for y in (6, 7):
            c.p(8, y, p["out"])
            c.hline(9, 21, y, p["mid"] if y == 6 else p["shd"])
            c.hline(10, 15, y, p["hi"] if y == 6 else p["mid"])
            c.p(22, y, p["shd"])
            c.p(23, y, p["out"])

        c.p(8, 8, p["out"])
        c.hline(9, 14, 8, p["out"])
        c.hline(15, 22, 8, p["mid"])
        c.p(23, 8, p["deep"])
        c.p(24, 8, p["out"])

        c.p(9, 9, p["out"])
        for x in range(10, 15):
            c.blend_p(x, 9, p["shade"])
        c.p(15, 9, p["out"])
        c.hline(16, 22, 9, p["mid"])
        c.p(23, 9, p["deep"])
        c.p(24, 9, p["out"])

        for y in (10, 11, 12, 13):
            c.p(14, y, p["out"])
            c.hline(15, 21, y, p["mid"] if y <= 11 else p["shd"])
            c.p(22, y, p["deep"])
            c.p(23 if y <= 12 else 22, y, p["out"])
        # Pointed rear hood tail crease.
        c.p(22, 10, p["out"])
        c.p(23, 10, p["deep"])
        c.p(24, 10, p["out"])
        c.p(23, 11, p["deep"])
        c.p(24, 11, p["out"])

        # Lower neck cowl meeting shoulder collar.
        c.hline(13, 21, 14, p["deep"])
        c.p(12, 14, p["out"])
        c.p(15, 14, p["shd"])
        c.p(22, 14, p["out"])

        c.hline(11, 21, 15, p["shd"])
        c.p(11, 15, p["out"])
        c.p(13, 15, p["trim"])
        c.p(21, 15, p["out"])
        c.hline(12, 20, 16, p["out"])
    else:
        # Up view: full back hood enclosing back head and hair down to collar (y=15).
        c.hline(12, 19, 3, p["out"])
        c.hline(10, 21, 4, p["out"])
        c.hline(11, 20, 4, p["mid"])
        c.hline(12, 18, 4, p["hi"])

        c.p(9, 5, p["out"])
        c.hline(10, 21, 5, p["mid"])
        c.hline(12, 19, 5, p["hi"])
        c.p(22, 5, p["out"])

        for y in range(6, 13):
            xl = 8 if 7 <= y <= 11 else 9
            xr = 23 if 7 <= y <= 11 else 22
            c.p(xl, y, p["out"])
            fill = p["mid"] if y <= 9 else p["shd"]
            c.hline(xl + 1, xr - 1, y, fill)
            if y <= 8:
                c.hline(11, 18, y, p["hi"] if y == 6 else p["mid"])
            if y >= 9:
                c.hline(14, 17, y, p["deep"])
            c.p(xr - 1, y, p["deep"])
            c.p(xr, y, p["out"])

        # Draped V-seam down back of hood toward collar.
        for y in (13, 14):
            c.p(9, y, p["out"])
            c.hline(10, 21, y, p["shd"])
            c.hline(13, 18, y, p["deep"])
            c.p(15, y, p["out"])
            c.p(16, y, p["out"])
            c.p(22, y, p["out"])

        c.p(10, 15, p["out"])
        c.hline(11, 20, 15, p["deep"])
        c.p(14, 15, p["trim"])
        c.p(17, 15, p["trim"])
        c.p(21, 15, p["out"])
        c.hline(11, 20, 16, p["out"])


def _draw_cap(c: Canvas, view: str) -> None:
    p = CAP_PAL
    if view == "down":
        # Raised stitched burgundy leather cap with central crown seam and short temple tabs.
        c.hline(13, 18, 2, p["out"])
        c.hline(11, 20, 3, p["out"])
        c.hline(13, 18, 3, p["mid"])
        c.hline(13, 14, 3, p["hi"])
        c.p(15, 3, p["deep"])
        c.hline(16, 17, 3, p["hi"])

        c.hline(10, 21, 4, p["out"])
        c.hline(11, 20, 4, p["mid"])
        c.hline(12, 14, 4, p["hi"])
        c.p(15, 4, p["deep"])
        c.hline(16, 18, 4, p["hi"])

        c.p(9, 5, p["out"])
        c.hline(10, 21, 5, p["mid"])
        c.hline(11, 14, 5, p["hi"])
        c.p(15, 5, p["deep"])
        c.hline(16, 18, 5, p["hi"])
        c.p(21, 5, p["shd"])
        c.p(22, 5, p["out"])

        for y in (6, 7):
            c.p(9, y, p["out"])
            c.hline(10, 21, y, p["mid"] if y == 6 else p["shd"])
            c.hline(11, 14, y, p["hi"] if y == 6 else p["mid"])
            c.p(15, y, p["band"] if y == 7 else p["deep"])
            if y == 6:
                c.hline(16, 18, y, p["mid"])
            c.p(21, y, p["deep"])
            c.p(22, y, p["out"])

        # Stitched dark rim band & brass rivets above brows (y=8).
        c.p(9, 8, p["out"])
        c.hline(10, 21, 8, p["band"])
        c.p(11, 8, p["stud"])
        c.p(15, 8, p["stud"])
        c.p(20, 8, p["stud"])
        c.p(22, 8, p["out"])

        # Short temple tabs flanking the open forehead (y=9..10).
        c.p(9, 9, p["out"])
        c.p(10, 9, p["shd"])
        c.hline(11, 20, 9, p["out"])
        c.p(21, 9, p["deep"])
        c.p(22, 9, p["out"])
        c.hline(9, 10, 10, p["out"])
        c.hline(21, 22, 10, p["out"])
    elif view == "left":
        c.hline(13, 18, 2, p["out"])
        c.hline(11, 20, 3, p["out"])
        c.hline(13, 18, 3, p["mid"])
        c.hline(13, 14, 3, p["hi"])
        c.p(15, 3, p["deep"])

        c.hline(10, 21, 4, p["out"])
        c.hline(11, 20, 4, p["mid"])
        c.hline(12, 14, 4, p["hi"])
        c.p(15, 4, p["deep"])
        c.hline(16, 18, 4, p["hi"])

        c.p(9, 5, p["out"])
        c.hline(10, 21, 5, p["mid"])
        c.hline(11, 15, 5, p["hi"])
        c.p(16, 5, p["deep"])
        c.p(21, 5, p["shd"])
        c.p(22, 5, p["out"])

        for y in (6, 7):
            c.p(8, y, p["out"])
            c.hline(9, 21, y, p["mid"] if y == 6 else p["shd"])
            c.hline(10, 14, y, p["hi"] if y == 6 else p["mid"])
            c.p(16, y, p["band"] if y == 7 else p["deep"])
            c.p(21, y, p["deep"])
            c.p(22, y, p["out"])

        c.p(8, 8, p["out"])
        c.hline(9, 21, 8, p["band"])
        c.p(10, 8, p["stud"])
        c.p(16, 8, p["stud"])
        c.p(20, 8, p["stud"])
        c.p(22, 8, p["out"])

        # Clean brow edge (x=9..15) and rear nape curve dipping cleanly above the ear (y=9..10).
        c.hline(9, 15, 9, p["out"])
        c.hline(16, 19, 9, p["shd"])
        c.hline(20, 21, 9, p["deep"])
        c.p(22, 9, p["out"])
        c.hline(16, 21, 10, p["out"])
    else:
        # Up view: back skullcap dome with central seam and fitted rear rim leaving lower hair visible.
        c.hline(13, 18, 2, p["out"])
        c.hline(11, 20, 3, p["out"])
        c.hline(13, 18, 3, p["mid"])
        c.p(15, 3, p["deep"])

        c.hline(10, 21, 4, p["out"])
        c.hline(11, 20, 4, p["mid"])
        c.hline(12, 14, 4, p["hi"])
        c.p(15, 4, p["deep"])
        c.hline(16, 18, 4, p["hi"])

        c.p(9, 5, p["out"])
        c.hline(10, 21, 5, p["mid"])
        c.hline(12, 14, 5, p["hi"])
        c.p(15, 5, p["deep"])
        c.hline(16, 19, 5, p["hi"])
        c.p(22, 5, p["out"])

        for y in (6, 7):
            c.p(9, y, p["out"])
            c.hline(10, 21, y, p["mid"] if y == 6 else p["shd"])
            c.hline(11, 14, y, p["hi"] if y == 6 else p["mid"])
            c.p(15, y, p["band"] if y == 7 else p["deep"])
            c.hline(16, 18, y, p["hi"] if y == 6 else p["mid"])
            c.p(21, y, p["deep"])
            c.p(22, y, p["out"])

        c.p(9, 8, p["out"])
        c.hline(10, 21, 8, p["band"])
        c.p(12, 8, p["stud"])
        c.p(15, 8, p["stud"])
        c.p(19, 8, p["stud"])
        c.p(22, 8, p["out"])

        c.p(9, 9, p["out"])
        c.hline(10, 14, 9, p["shd"])
        c.hline(15, 21, 9, p["deep"])
        c.p(22, 9, p["out"])
        c.hline(10, 21, 10, p["out"])


def _draw_full_helm(c: Canvas, view: str) -> None:
    p = FULL_PAL
    if view == "down":
        # Knightly steel great/barbute helm enclosing crown, ears, face, chin, and neck gorget.
        c.hline(13, 18, 2, p["out"])
        c.hline(11, 20, 3, p["out"])
        c.hline(13, 18, 3, p["trim"])
        c.p(15, 3, p["hi"])

        c.p(10, 4, p["out"])
        c.hline(11, 20, 4, p["mid"])
        c.hline(12, 15, 4, p["hi"])
        c.hline(15, 16, 4, p["trim"])
        c.p(20, 4, p["shd"])
        c.p(21, 4, p["out"])

        for y in (5, 6, 7, 8, 9):
            c.p(9, y, p["out"])
            c.hline(10, 21, y, p["mid"] if y <= 7 else p["shd"])
            if y <= 7:
                c.hline(11, 14, y, p["hi"])
            c.p(15, y, p["trim"] if y <= 8 else p["trim_shd"])
            c.p(16, y, p["trim"] if y <= 8 else p["trim_shd"])
            c.p(20, y, p["deep"])
            c.p(21, y, p["deep"])
            c.p(22, y, p["out"])

        # Cheek guards & crisp T-visor eye slit across y=10..13.
        for y in (10, 11, 12, 13):
            xl = 8 if y <= 12 else 9
            xr = 23 if y <= 12 else 22
            c.p(xl, y, p["out"])
            c.hline(xl + 1, xr - 1, y, p["mid"] if y <= 11 else p["shd"])
            if y <= 11:
                c.hline(xl + 2, xl + 3, y, p["hi"])
            c.p(xr - 1, y, p["deep"])
            c.p(xr, y, p["out"])

        # Crisp T-visor horizontal eye slit (y=11), brass noseguard, vertical breath slit (y=12..14), cheek vents.
        c.hline(11, 20, 10, p["trim_shd"])
        c.hline(11, 14, 11, p["slit"])
        c.hline(17, 20, 11, p["slit"])
        c.hline(15, 16, 11, p["trim"])
        c.hline(15, 16, 12, p["trim"])
        c.hline(15, 16, 13, p["slit"])
        c.p(12, 13, p["slit"])
        c.p(19, 13, p["slit"])

        # Lower bevor & neck gorget covering chin (y=14..16).
        c.p(9, 14, p["out"])
        c.hline(10, 21, 14, p["shd"])
        c.hline(11, 13, 14, p["mid"])
        c.hline(15, 16, 14, p["slit"])
        c.p(13, 14, p["slit"])
        c.p(18, 14, p["slit"])
        c.p(21, 14, p["deep"])
        c.p(22, 14, p["out"])

        c.p(10, 15, p["out"])
        c.hline(11, 20, 15, p["deep"])
        c.hline(13, 18, 15, p["trim_shd"])
        c.p(15, 15, p["trim"])
        c.p(16, 15, p["trim"])
        c.p(21, 15, p["out"])
        c.hline(11, 20, 16, p["out"])
    elif view == "left":
        # Left profile great helm with crest, sharp visor slit, breathing holes, and neck guard.
        c.hline(13, 18, 2, p["out"])
        c.hline(11, 20, 3, p["out"])
        c.hline(12, 18, 3, p["trim"])

        c.p(10, 4, p["out"])
        c.hline(11, 20, 4, p["mid"])
        c.hline(11, 15, 4, p["hi"])
        c.hline(16, 19, 4, p["trim"])
        c.p(21, 4, p["out"])

        for y in (5, 6, 7, 8, 9):
            c.p(8 if y >= 7 else 9, y, p["out"])
            c.hline((9 if y >= 7 else 10), 21, y, p["mid"] if y <= 7 else p["shd"])
            c.hline((9 if y >= 7 else 10), 14, y, p["hi"] if y <= 7 else p["mid"])
            c.p(21, y, p["deep"])
            c.p(22, y, p["out"])

        # Profile visor ridge extending over nose (x=8..9) + eye slit (y=11..12).
        c.hline(9, 14, 10, p["trim"])
        for y in (10, 11, 12, 13):
            c.p(8 if y <= 12 else 9, y, p["out"])
            c.hline(9 if y <= 12 else 10, 21, y, p["mid"] if y <= 11 else p["shd"])
            c.p(21, y, p["deep"])
            c.p(22, y, p["out"])

        c.hline(9, 14, 11, p["slit"])
        c.p(10, 13, p["slit"])
        c.p(12, 13, p["slit"])

        c.p(10, 14, p["out"])
        c.hline(11, 20, 14, p["shd"])
        c.p(11, 14, p["slit"])
        c.p(13, 14, p["slit"])
        c.p(21, 14, p["out"])

        c.p(11, 15, p["out"])
        c.hline(12, 20, 15, p["deep"])
        c.hline(13, 18, 15, p["trim_shd"])
        c.p(21, 15, p["out"])
        c.hline(12, 20, 16, p["out"])
    else:
        # Up view: back steel dome + brass crest spine + overlapping neck plates covering all hair.
        c.hline(13, 18, 2, p["out"])
        c.hline(11, 20, 3, p["out"])
        c.hline(13, 18, 3, p["trim"])

        c.p(10, 4, p["out"])
        c.hline(11, 20, 4, p["mid"])
        c.hline(12, 15, 4, p["hi"])
        c.hline(15, 16, 4, p["trim"])
        c.p(21, 4, p["out"])

        for y in range(5, 15):
            xl = 8 if 10 <= y <= 12 else 9
            xr = 23 if 10 <= y <= 12 else 22
            c.p(xl, y, p["out"])
            c.hline(xl + 1, xr - 1, y, p["mid"] if y <= 8 else p["shd"])
            if y <= 8:
                c.hline(11, 14, y, p["hi"])
            c.p(15, y, p["trim"] if y <= 10 else p["trim_shd"])
            c.p(16, y, p["trim"] if y <= 10 else p["trim_shd"])
            c.p(xr - 1, y, p["deep"])
            c.p(xr, y, p["out"])

        # Horizontal plate seams across back neck.
        c.hline(10, 21, 12, p["out"])
        c.hline(10, 21, 13, p["shd"])
        c.p(15, 13, p["trim_shd"])
        c.p(16, 13, p["trim_shd"])

        c.p(10, 15, p["out"])
        c.hline(11, 20, 15, p["deep"])
        c.hline(12, 19, 15, p["trim_shd"])
        c.p(21, 15, p["out"])
        c.hline(11, 20, 16, p["out"])


HELMETS = (
    ("helmet_hood_32x32.png", _draw_hood),
    ("helmet_cap_32x32.png", _draw_cap),
    ("helmet_full_32x32.png", _draw_full_helm),
)


def main() -> None:
    SPRITES_DIR.mkdir(parents=True, exist_ok=True)
    for filename, drawer in HELMETS:
        strip = _build_strip(drawer)
        # Verify exact horizontal mirroring between left (col 1) and right (col 2).
        left_cell = strip.crop((32, 0, 64, 32))
        right_cell = strip.crop((64, 0, 96, 32))
        if left_cell.transpose(Image.Transpose.FLIP_LEFT_RIGHT).tobytes() != right_cell.tobytes():
            raise ValueError(f"{filename}: right cell does not mirror left cell.")
        out_path = SPRITES_DIR / filename
        strip.save(out_path)
        print(f"Saved {out_path} ({strip.size}, {strip.mode})")


if __name__ == "__main__":
    main()
