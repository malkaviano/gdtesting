"""Draw 4-direction 32x32 cuirass strips, sleeve LUTs, 4x5 pants LUTs, and 5x6 boots LUTs."""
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


LEATHER_PAL = _pal({
    "out": "#261712",
    "deep": "#45291d",
    "shd": "#6b412c",
    "mid": "#945c3c",
    "hi": "#ba8159",
    "strap": "#361f17",
    "brass": "#e8bf66",
    "brass_shd": "#9c7330",
    "collar": "#5a694e",
})

PLATE_PAL = _pal({
    "out": "#212633",
    "deep": "#434c61",
    "shd": "#63708a",
    "mid": "#8c9bb8",
    "hi": "#c5d2e8",
    "spec": "#e6eefc",
    "trim": "#d6a64f",
    "trim_shd": "#8e6627",
})

LEATHER_SLEEVE_LUT = (
    _rgba("#171f17"),  # 0: out_cloth
    _rgba("#263326"),  # 1: tunic_far
    _rgba("#374a35"),  # 2: tunic_shd
    _rgba("#4e6649"),  # 3: tunic_mid
    _rgba("#6d8a64"),  # 4: tunic_hi
    _rgba("#7a593d"),  # 5: cream_shd
    _rgba("#ad825b"),  # 6: cream_hi (cuff)
)

PLATE_SLEEVE_LUT = (
    _rgba("#212633"),  # 0: out_cloth
    _rgba("#363e52"),  # 1: tunic_far
    _rgba("#525e78"),  # 2: tunic_shd
    _rgba("#7685a3"),  # 3: tunic_mid
    _rgba("#a8b7d4"),  # 4: tunic_hi
    _rgba("#8e6627"),  # 5: cream_shd
    _rgba("#d6a64f"),  # 6: cream_hi (cuff)
)

# Rows correspond to local_y = 22..26; cols correspond to [out_dark, pant_shd, pant_mid, pant_hi].
LEATHER_PANTS_LUT = (
    (_rgba("#2b1e15"), _rgba("#694e38"), _rgba("#947452"), _rgba("#bfa078")),  # y=22
    (_rgba("#2b1e15"), _rgba("#6e533c"), _rgba("#9c7b57"), _rgba("#c7a981")),  # y=23
    (_rgba("#261712"), _rgba("#4a2f20"), _rgba("#6e4832"), _rgba("#946345")),  # y=24 knee pad
    (_rgba("#2b1e15"), _rgba("#634a34"), _rgba("#8f6f4e"), _rgba("#b89872")),  # y=25
    (_rgba("#2b1e15"), _rgba("#70553d"), _rgba("#a1805b"), _rgba("#ccae87")),  # y=26
)

PLATE_PANTS_LUT = (
    (_rgba("#212633"), _rgba("#4c566e"), _rgba("#7684a3"), _rgba("#d6a64f")),  # y=22 cuisse trim
    (_rgba("#212633"), _rgba("#63708a"), _rgba("#8c9bb8"), _rgba("#c5d2e8")),  # y=23 thigh plate
    (_rgba("#212633"), _rgba("#7483a1"), _rgba("#a8b7d4"), _rgba("#e6eefc")),  # y=24 knee-cop
    (_rgba("#212633"), _rgba("#434c61"), _rgba("#63708a"), _rgba("#94a3c2")),  # y=25 knee crease
    (_rgba("#212633"), _rgba("#63708a"), _rgba("#8c9bb8"), _rgba("#c5d2e8")),  # y=26 lower greave
)

# Rows correspond to local_y = 25..30; cols correspond to [out_boot, sole, boot_shd, boot_mid, boot_hi].
IRON_BOOTS_LUT = (
    (_rgba("#212633"), _rgba("#2d3345"), _rgba("#58647d"), _rgba("#8c9bb8"), _rgba("#d6a64f")),  # y=25
    (_rgba("#212633"), _rgba("#2d3345"), _rgba("#58647d"), _rgba("#8c9bb8"), _rgba("#d6a64f")),  # y=26
    (_rgba("#212633"), _rgba("#2d3345"), _rgba("#63708a"), _rgba("#9aa8c4"), _rgba("#d6a64f")),  # y=27 ankle trim
    (_rgba("#212633"), _rgba("#2d3345"), _rgba("#58647d"), _rgba("#8c9bb8"), _rgba("#e6eefc")),  # y=28 steel toe
    (_rgba("#212633"), _rgba("#282e3d"), _rgba("#434c61"), _rgba("#63708a"), _rgba("#8c9bb8")),  # y=29 iron sole
    (_rgba("#212633"), _rgba("#212633"), _rgba("#212633"), _rgba("#212633"), _rgba("#212633")),  # y=30
)

RANGER_BOOTS_LUT = (
    (_rgba("#1c2b22"), _rgba("#2e2018"), _rgba("#355842"), _rgba("#4a7859"), _rgba("#c9a267")),  # y=25
    (_rgba("#1c2b22"), _rgba("#2e2018"), _rgba("#355842"), _rgba("#4a7859"), _rgba("#c9a267")),  # y=26
    (_rgba("#1c2b22"), _rgba("#2e2018"), _rgba("#355842"), _rgba("#4a7859"), _rgba("#c9a267")),  # y=27 tan cuff
    (_rgba("#1c2b22"), _rgba("#2e2018"), _rgba("#355842"), _rgba("#4a7859"), _rgba("#689e75")),  # y=28 green leather
    (_rgba("#1c2b22"), _rgba("#261913"), _rgba("#3d2a1f"), _rgba("#573d2d"), _rgba("#75553e")),  # y=29 dark trail sole
    (_rgba("#1c2b22"), _rgba("#1c2b22"), _rgba("#1c2b22"), _rgba("#1c2b22"), _rgba("#1c2b22")),  # y=30
)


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


def _draw_leather_cuirass(c: Canvas, view: str) -> None:
    p = LEATHER_PAL
    yt = 15
    if view == "down":
        # Top outline & collar opening
        c.hline(11, 20, yt, p["out"])
        c.hline(9, 22, yt + 1, p["out"])
        c.hline(11, 20, yt + 1, p["mid"])
        c.hline(12, 14, yt + 1, p["hi"])
        c.hline(14, 17, yt + 1, p["collar"])
        c.hline(18, 19, yt + 1, p["mid"])
        c.p(20, yt + 1, p["shd"])

        # Main brigandine body (y=17..20)
        c.rect(11, yt + 2, 20, yt + 5, p["mid"])
        c.rect(12, yt + 2, 15, yt + 5, p["hi"])
        c.vline(20, yt + 2, yt + 5, p["shd"])
        c.vline(10, yt + 2, yt + 7, p["out"])
        c.vline(21, yt + 2, yt + 7, p["out"])

        # Layered leather shoulder pads (x=7..10 & 21..24, y=16..18)
        for sx, flip in ((8, False), (22, True)):
            c.hline(sx - 1 if not flip else sx, sx + 1 if not flip else sx + 2, yt + 1, p["out"])
            c.p(sx - 1 if not flip else sx + 2, yt + 2, p["out"])
            c.hline(sx, sx + 1, yt + 2, p["hi"] if not flip else p["mid"])
            c.hline(sx, sx + 1, yt + 3, p["mid"] if not flip else p["shd"])
            c.p(sx - 1 if not flip else sx + 2, yt + 3, p["out"])
            c.hline(sx, sx + 1, yt + 4, p["out"])
        c.p(8, yt + 3, p["strap"])
        c.p(23, yt + 3, p["deep"])

        # Central stitched lacing & diagonal cross-strap with brass clasp
        c.p(15, yt + 2, p["collar"])
        c.p(16, yt + 2, p["collar"])
        c.p(11, yt + 2, p["strap"])
        c.p(12, yt + 3, p["strap"])
        c.p(13, yt + 3, p["brass"])
        c.p(14, yt + 4, p["strap"])
        c.p(15, yt + 4, p["brass_shd"])
        c.p(16, yt + 5, p["strap"])
        c.p(17, yt + 5, p["strap"])
        c.p(18, yt + 3, p["deep"])
        c.p(18, yt + 5, p["deep"])

        # Heavy leather belt & brass buckle (y=21)
        c.hline(11, 20, yt + 6, p["strap"])
        c.p(11, yt + 6, p["deep"])
        c.p(20, yt + 6, p["out"])
        c.p(15, yt + 6, p["brass"])
        c.p(16, yt + 6, p["brass_shd"])

        # Split leather tasset hem (y=22..23)
        c.hline(11, 20, yt + 7, p["shd"])
        c.hline(12, 14, yt + 7, p["mid"])
        c.hline(17, 19, yt + 7, p["mid"])
        c.p(15, yt + 7, p["deep"])
        c.p(16, yt + 7, p["deep"])
        c.hline(11, 20, yt + 8, p["out"])
    elif view == "left":
        # Profile leather jerkin (x=12..19)
        c.hline(12, 19, yt, p["out"])
        c.vline(12, yt + 1, yt + 7, p["out"])
        c.vline(19, yt + 1, yt + 7, p["out"])
        c.rect(13, yt + 1, 18, yt + 5, p["mid"])
        c.vline(13, yt + 1, yt + 5, p["hi"])
        c.vline(14, yt + 1, yt + 4, p["hi"])
        c.vline(18, yt + 1, yt + 5, p["shd"])

        # Neckline & shoulder pad cap (x=14..17, y=16..18)
        c.p(13, yt + 1, p["collar"])
        c.p(14, yt + 1, p["collar"])
        c.hline(14, 17, yt + 1, p["out"])
        c.hline(14, 17, yt + 2, p["hi"])
        c.p(17, yt + 2, p["mid"])
        c.hline(14, 17, yt + 3, p["mid"])
        c.p(17, yt + 3, p["shd"])
        c.hline(14, 17, yt + 4, p["strap"])

        # Diagonal chest strap & brass rivet
        c.p(13, yt + 3, p["strap"])
        c.p(15, yt + 5, p["strap"])
        c.p(14, yt + 4, p["brass"])
        c.p(18, yt + 2, p["deep"])

        # Waist belt & side buckle (y=21)
        c.hline(13, 18, yt + 6, p["strap"])
        c.p(18, yt + 6, p["deep"])
        c.p(12, yt + 6, p["brass_shd"])
        c.p(13, yt + 6, p["brass"])

        # Split leather hem (y=22..23)
        c.hline(13, 18, yt + 7, p["shd"])
        c.hline(13, 15, yt + 7, p["mid"])
        c.p(16, yt + 7, p["deep"])
        c.hline(12, 19, yt + 8, p["out"])
    else:
        # Up view: back leather jerkin with crossed straps & belt
        c.hline(11, 20, yt, p["out"])
        c.hline(9, 22, yt + 1, p["out"])
        c.hline(11, 20, yt + 1, p["mid"])
        c.hline(12, 19, yt + 1, p["collar"])
        c.p(20, yt + 1, p["shd"])

        c.rect(11, yt + 2, 20, yt + 5, p["mid"])
        c.rect(12, yt + 2, 15, yt + 5, p["hi"])
        c.vline(20, yt + 2, yt + 5, p["shd"])
        c.vline(10, yt + 2, yt + 7, p["out"])
        c.vline(21, yt + 2, yt + 7, p["out"])

        for sx, flip in ((8, False), (22, True)):
            c.hline(sx - 1 if not flip else sx, sx + 1 if not flip else sx + 2, yt + 1, p["out"])
            c.p(sx - 1 if not flip else sx + 2, yt + 2, p["out"])
            c.hline(sx, sx + 1, yt + 2, p["mid"] if not flip else p["shd"])
            c.hline(sx, sx + 1, yt + 3, p["shd"] if not flip else p["deep"])
            c.p(sx - 1 if not flip else sx + 2, yt + 3, p["out"])
            c.hline(sx, sx + 1, yt + 4, p["out"])

        # Back seam & diagonal quiver/armor strap
        c.vline(15, yt + 2, yt + 5, p["deep"])
        c.p(19, yt + 2, p["strap"])
        c.p(18, yt + 3, p["strap"])
        c.p(17, yt + 4, p["brass"])
        c.p(16, yt + 5, p["strap"])

        c.hline(11, 20, yt + 6, p["strap"])
        c.p(11, yt + 6, p["deep"])
        c.p(20, yt + 6, p["out"])
        c.p(15, yt + 6, p["brass_shd"])

        c.hline(11, 20, yt + 7, p["shd"])
        c.hline(12, 14, yt + 7, p["mid"])
        c.hline(17, 19, yt + 7, p["mid"])
        c.hline(11, 20, yt + 8, p["out"])


def _draw_plate_cuirass(c: Canvas, view: str) -> None:
    p = PLATE_PAL
    yt = 15
    if view == "down":
        # Gorget & shoulder rim
        c.hline(11, 20, yt, p["out"])
        c.hline(9, 22, yt + 1, p["out"])
        c.hline(11, 20, yt + 1, p["mid"])
        c.hline(13, 18, yt + 1, p["trim"])
        c.hline(15, 16, yt + 1, p["trim_shd"])

        # Sculpted steel breastplate (y=17..20)
        c.rect(11, yt + 2, 20, yt + 5, p["mid"])
        c.rect(11, yt + 2, 14, yt + 5, p["hi"])
        c.hline(12, 14, yt + 2, p["spec"])
        c.p(12, yt + 3, p["spec"])
        c.vline(19, yt + 2, yt + 5, p["shd"])
        c.vline(20, yt + 2, yt + 5, p["deep"])
        c.vline(10, yt + 2, yt + 7, p["out"])
        c.vline(21, yt + 2, yt + 7, p["out"])

        # Vertical center keel + brass chest emblem
        c.vline(15, yt + 2, yt + 5, p["hi"])
        c.vline(16, yt + 2, yt + 5, p["shd"])
        c.p(15, yt + 3, p["trim"])
        c.p(16, yt + 3, p["trim"])

        # Rounded steel pauldrons with brass trim (x=7..10 & 21..24, y=16..18)
        for sx, flip in ((8, False), (22, True)):
            c.hline(sx - 1 if not flip else sx, sx + 1 if not flip else sx + 2, yt + 1, p["out"])
            c.p(sx - 1 if not flip else sx + 2, yt + 2, p["out"])
            c.hline(sx, sx + 1, yt + 2, p["spec"] if not flip else p["hi"])
            c.hline(sx, sx + 1, yt + 3, p["hi"] if not flip else p["mid"])
            c.p(sx - 1 if not flip else sx + 2, yt + 3, p["out"])
            c.hline(sx, sx + 1, yt + 4, p["trim"] if not flip else p["trim_shd"])
            c.hline(sx - 1 if not flip else sx, sx + 1 if not flip else sx + 2, yt + 5, p["out"])

        # Gold-trimmed waist belt (y=21)
        c.hline(11, 20, yt + 6, p["deep"])
        c.hline(12, 19, yt + 6, p["trim_shd"])
        c.p(15, yt + 6, p["trim"])
        c.p(16, yt + 6, p["trim"])

        # Articulated steel fauld / tassets (y=22..23)
        c.hline(11, 20, yt + 7, p["shd"])
        c.hline(11, 14, yt + 7, p["hi"])
        c.hline(15, 16, yt + 7, p["deep"])
        c.hline(17, 19, yt + 7, p["mid"])
        c.p(20, yt + 7, p["deep"])
        c.hline(11, 20, yt + 8, p["out"])
    elif view == "left":
        # Profile steel cuirass (x=12..19)
        c.hline(12, 19, yt, p["out"])
        c.vline(12, yt + 1, yt + 7, p["out"])
        c.vline(19, yt + 1, yt + 7, p["out"])
        c.rect(13, yt + 1, 18, yt + 5, p["mid"])
        c.vline(13, yt + 1, yt + 5, p["hi"])
        c.vline(14, yt + 1, yt + 4, p["spec"])
        c.vline(18, yt + 1, yt + 5, p["deep"])

        # Gorget trim
        c.p(13, yt + 1, p["trim"])
        c.p(14, yt + 1, p["trim"])

        # Profile steel pauldron (x=14..17, y=16..18)
        c.hline(14, 17, yt + 1, p["out"])
        c.hline(14, 17, yt + 2, p["spec"])
        c.p(17, yt + 2, p["mid"])
        c.hline(14, 17, yt + 3, p["hi"])
        c.p(17, yt + 3, p["shd"])
        c.hline(14, 16, yt + 4, p["trim"])
        c.p(17, yt + 4, p["trim_shd"])
        c.hline(14, 17, yt + 5, p["out"])

        # Gold-trimmed waist belt & clasp (y=21)
        c.hline(13, 18, yt + 6, p["trim_shd"])
        c.p(18, yt + 6, p["deep"])
        c.p(12, yt + 6, p["trim_shd"])
        c.p(13, yt + 6, p["trim"])

        # Steel tasset hem (y=22..23)
        c.hline(13, 18, yt + 7, p["shd"])
        c.hline(13, 15, yt + 7, p["hi"])
        c.p(18, yt + 7, p["deep"])
        c.hline(12, 19, yt + 8, p["out"])
    else:
        # Up view: back steel plate, spine ridge & pauldrons
        c.hline(11, 20, yt, p["out"])
        c.hline(9, 22, yt + 1, p["out"])
        c.hline(11, 20, yt + 1, p["mid"])
        c.hline(12, 19, yt + 1, p["trim_shd"])
        c.hline(14, 17, yt + 1, p["trim"])

        c.rect(11, yt + 2, 20, yt + 5, p["mid"])
        c.rect(11, yt + 2, 14, yt + 5, p["hi"])
        c.vline(19, yt + 2, yt + 5, p["shd"])
        c.vline(20, yt + 2, yt + 5, p["deep"])
        c.vline(10, yt + 2, yt + 7, p["out"])
        c.vline(21, yt + 2, yt + 7, p["out"])

        for sx, flip in ((8, False), (22, True)):
            c.hline(sx - 1 if not flip else sx, sx + 1 if not flip else sx + 2, yt + 1, p["out"])
            c.p(sx - 1 if not flip else sx + 2, yt + 2, p["out"])
            c.hline(sx, sx + 1, yt + 2, p["hi"] if not flip else p["mid"])
            c.hline(sx, sx + 1, yt + 3, p["mid"] if not flip else p["shd"])
            c.p(sx - 1 if not flip else sx + 2, yt + 3, p["out"])
            c.hline(sx, sx + 1, yt + 4, p["trim_shd"])
            c.hline(sx - 1 if not flip else sx, sx + 1 if not flip else sx + 2, yt + 5, p["out"])

        # Backplate spine & horizontal plate seam
        c.vline(15, yt + 2, yt + 5, p["hi"])
        c.vline(16, yt + 2, yt + 5, p["deep"])
        c.hline(12, 19, yt + 4, p["shd"])

        c.hline(11, 20, yt + 6, p["trim_shd"])
        c.p(11, yt + 6, p["deep"])
        c.p(20, yt + 6, p["deep"])
        c.p(15, yt + 6, p["trim"])

        c.hline(11, 20, yt + 7, p["shd"])
        c.hline(12, 14, yt + 7, p["mid"])
        c.hline(17, 19, yt + 7, p["mid"])
        c.hline(11, 20, yt + 8, p["out"])


def _save_lut_1d(filename: str, colors: tuple[tuple[int, int, int, int], ...]) -> None:
    img = Image.new("RGBA", (len(colors), 1))
    px = img.load()
    for x, col in enumerate(colors):
        px[x, 0] = col
    out_path = SPRITES_DIR / filename
    img.save(out_path)
    print(f"Saved {out_path} ({img.size}, {img.mode})")


def _save_lut_2d(filename: str, rows: tuple[tuple[tuple[int, int, int, int], ...], ...]) -> None:
    w = len(rows[0])
    h = len(rows)
    img = Image.new("RGBA", (w, h))
    px = img.load()
    for y, row in enumerate(rows):
        for x, col in enumerate(row):
            px[x, y] = col
    out_path = SPRITES_DIR / filename
    img.save(out_path)
    print(f"Saved {out_path} ({img.size}, {img.mode})")


CUIRASSES = (
    ("cuirass_leather_32x32.png", _draw_leather_cuirass),
    ("cuirass_plate_32x32.png", _draw_plate_cuirass),
)


def main() -> None:
    SPRITES_DIR.mkdir(parents=True, exist_ok=True)
    for filename, drawer in CUIRASSES:
        strip = _build_strip(drawer)
        left_cell = strip.crop((32, 0, 64, 32))
        right_cell = strip.crop((64, 0, 96, 32))
        if left_cell.transpose(Image.Transpose.FLIP_LEFT_RIGHT).tobytes() != right_cell.tobytes():
            raise ValueError(f"{filename}: right cell does not mirror left cell.")
        out_path = SPRITES_DIR / filename
        strip.save(out_path)
        print(f"Saved {out_path} ({strip.size}, {strip.mode})")

    _save_lut_1d("cuirass_leather_sleeves.png", LEATHER_SLEEVE_LUT)
    _save_lut_1d("cuirass_plate_sleeves.png", PLATE_SLEEVE_LUT)
    _save_lut_2d("pants_leather_lut.png", LEATHER_PANTS_LUT)
    _save_lut_2d("pants_plate_lut.png", PLATE_PANTS_LUT)
    _save_lut_2d("boots_iron_lut.png", IRON_BOOTS_LUT)
    _save_lut_2d("boots_ranger_lut.png", RANGER_BOOTS_LUT)


if __name__ == "__main__":
    main()
