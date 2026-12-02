#!/usr/bin/env python3
"""
Generates a 128x128 RGBA pixel-art character sprite sheet (4x4 grid of 32x32 frames)
for an unarmed 2D top-down RPG character with 4-direction movement animations for Godot.

Layout (rows = directions, cols = animation frames):
  Row 0: Down  (Sul / Frente)   - [Idle, StepL, Pass, StepR]
  Row 1: Left  (Oeste / Esq.)   - [Idle, Step1, Pass, Step2]
  Row 2: Right (Leste / Dir.)   - [Idle, Step1, Pass, Step2]
  Row 3: Up    (Norte / Costas) - [Idle, StepL, Pass, StepR]
"""

import sys
from pathlib import Path
from PIL import Image, ImageDraw

sys.path.insert(0, str(Path(__file__).parent / "tools"))
from symmetry import validate_mirrored_poses

T = (0, 0, 0, 0)

PAL = {
    # Ground shadow
    "shd_in":    (14, 18, 32, 95),
    "shd_out":   (14, 18, 32, 48),

    # Selective Outlines (hue-shifted darks)
    "out_hair":  (44, 22, 28, 255),
    "out_skin":  (68, 36, 36, 255),
    "out_cloth": (22, 34, 58, 255),
    "out_dark":  (22, 24, 38, 255),
    "out_boot":  (38, 22, 20, 255),

    # Hair (warm chestnut-auburn with golden specular & plum shadow)
    "hair_hi":   (220, 142, 78, 255),
    "hair_mid":  (172, 92, 50, 255),
    "hair_shd":  (122, 56, 40, 255),
    "hair_deep": (82, 36, 34, 255),

    # Skin (warm peach with rosy shadow)
    "skin_hi":   (255, 226, 198, 255),
    "skin_mid":  (242, 196, 160, 255),
    "skin_shd":  (204, 148, 118, 255),
    "skin_far":  (176, 120, 96, 255),

    # Eyes & facial details
    "eye_dark":  (26, 30, 54, 255),
    "eye_iris":  (62, 96, 156, 255),
    "eye_white": (250, 250, 255, 255),
    "blush":     (234, 156, 138, 255),

    # Collar / Cuffs (warm cream)
    "cream_hi":  (248, 240, 222, 255),
    "cream_shd": (198, 184, 162, 255),

    # Tunic (cerulean adventurer tunic)
    "tunic_hi":  (98, 184, 224, 255),
    "tunic_mid": (58, 138, 188, 255),
    "tunic_shd": (36, 92, 144, 255),
    "tunic_far": (28, 68, 112, 255),

    # Belt & Brass Buckle
    "belt_mid":  (102, 60, 40, 255),
    "belt_shd":  (66, 38, 28, 255),
    "gold_hi":   (246, 210, 96, 255),
    "gold_shd":  (188, 138, 48, 255),

    # Trousers (dark slate-indigo)
    "pant_hi":   (86, 98, 132, 255),
    "pant_mid":  (60, 68, 100, 255),
    "pant_shd":  (40, 46, 72, 255),

    # Boots (sturdy warm leather)
    "boot_hi":   (164, 104, 66, 255),
    "boot_mid":  (122, 72, 44, 255),
    "boot_shd":  (82, 46, 32, 255),
    "sole":      (48, 30, 26, 255),
}


class Canvas:
    def __init__(self, w=32, h=32):
        self.w = w
        self.h = h
        self.img = Image.new("RGBA", (w, h), T)
        self.px = self.img.load()

    def p(self, x, y, col):
        if 0 <= x < self.w and 0 <= y < self.h and col is not None:
            self.px[x, y] = col

    def hline(self, x1, x2, y, col):
        if x1 > x2:
            x1, x2 = x2, x1
        for x in range(x1, x2 + 1):
            self.p(x, y, col)

    def vline(self, x, y1, y2, col):
        if y1 > y2:
            y1, y2 = y2, y1
        for y in range(y1, y2 + 1):
            self.p(x, y, col)

    def rect(self, x1, y1, x2, y2, col):
        for y in range(y1, y2 + 1):
            self.hline(x1, x2, y, col)


def draw_shadow(c: Canvas, wide: int = 0):
    """Grounded semi-transparent oval shadow at y=28..30."""
    c.hline(11 - wide, 20 + wide, 28, PAL["shd_out"])
    c.hline(10 - wide, 21 + wide, 29, PAL["shd_out"])
    c.hline(12 - wide, 19 + wide, 29, PAL["shd_in"])
    c.hline(11 - wide, 20 + wide, 30, PAL["shd_out"])
    c.hline(13, 18, 30, PAL["shd_in"])


# =============================================================================
# HEAD RENDERERS
# =============================================================================

def draw_head_down(c: Canvas, bob: int = 0, hair_bounce: int = 0):
    """Front-facing 3/4 RPG head (sits snugly onto collar at y0+11)."""
    y0 = 4 + bob

    # Crown & cowlick tuft
    c.hline(12, 19, y0, PAL["out_hair"])
    c.hline(14 + hair_bounce, 15 + hair_bounce, y0 - 1, PAL["out_hair"])
    c.p(15 + hair_bounce, y0, PAL["hair_mid"])

    # Row y0+1: upper hair dome
    c.hline(10, 11, y0 + 1, PAL["out_hair"])
    c.hline(12, 19, y0 + 1, PAL["hair_mid"])
    c.hline(13, 17, y0 + 1, PAL["hair_hi"])
    c.hline(20, 21, y0 + 1, PAL["out_hair"])

    # Row y0+2: specular hair band
    c.p(9, y0 + 2, PAL["out_hair"])
    c.p(10, y0 + 2, PAL["hair_mid"])
    c.hline(11, 19, y0 + 2, PAL["hair_hi"])
    c.p(15, y0 + 2, PAL["hair_mid"])
    c.p(20, y0 + 2, PAL["hair_mid"])
    c.p(21, y0 + 2, PAL["hair_shd"])
    c.p(22, y0 + 2, PAL["out_hair"])

    # Row y0+3: full hair volume
    c.p(9, y0 + 3, PAL["out_hair"])
    c.hline(10, 21, y0 + 3, PAL["hair_mid"])
    c.hline(11, 13, y0 + 3, PAL["hair_hi"])
    c.hline(17, 19, y0 + 3, PAL["hair_hi"])
    c.p(15, y0 + 3, PAL["hair_shd"])
    c.p(21, y0 + 3, PAL["hair_shd"])
    c.p(22, y0 + 3, PAL["out_hair"])

    # Row y0+4: parted bangs
    c.p(9, y0 + 4, PAL["out_hair"])
    c.hline(10, 13, y0 + 4, PAL["hair_mid"])
    c.p(14, y0 + 4, PAL["hair_shd"])
    c.p(15, y0 + 4, PAL["skin_hi"])
    c.p(16, y0 + 4, PAL["hair_shd"])
    c.hline(17, 20, y0 + 4, PAL["hair_mid"])
    c.p(21, y0 + 4, PAL["hair_shd"])
    c.p(22, y0 + 4, PAL["out_hair"])

    # Row y0+5: lower bangs + forehead
    c.p(9, y0 + 5, PAL["out_hair"])
    c.p(10, y0 + 5, PAL["hair_shd"])
    c.p(11, y0 + 5, PAL["hair_mid"])
    c.p(12, y0 + 5, PAL["hair_shd"])
    c.hline(13, 18, y0 + 5, PAL["skin_hi"])
    c.p(17, y0 + 5, PAL["hair_shd"])
    c.p(19, y0 + 5, PAL["hair_shd"])
    c.p(20, y0 + 5, PAL["hair_mid"])
    c.p(21, y0 + 5, PAL["hair_deep"])
    c.p(22, y0 + 5, PAL["out_hair"])

    # Row y0+6: soft brows + side locks
    c.p(9, y0 + 6, PAL["out_hair"])
    c.p(10, y0 + 6, PAL["hair_deep"])
    c.hline(11, 20, y0 + 6, PAL["skin_hi"])
    c.hline(12, 13, y0 + 6, PAL["skin_shd"])
    c.hline(18, 19, y0 + 6, PAL["skin_shd"])
    c.p(20, y0 + 6, PAL["skin_mid"])
    c.p(21, y0 + 6, PAL["hair_deep"])
    c.p(22, y0 + 6, PAL["out_hair"])

    # Row y0+7: upper eyes (consistent top-left catchlight on BOTH eyes!) + ears
    c.p(8, y0 + 7, PAL["out_skin"])
    c.p(9, y0 + 7, PAL["skin_hi"])     # ear L
    c.p(10, y0 + 7, PAL["hair_deep"])  # sideburn L
    c.p(11, y0 + 7, PAL["skin_hi"])
    c.p(12, y0 + 7, PAL["eye_white"])  # L catchlight
    c.p(13, y0 + 7, PAL["eye_dark"])   # L pupil
    c.hline(14, 17, y0 + 7, PAL["skin_hi"])
    c.p(18, y0 + 7, PAL["eye_white"])  # R catchlight (same upper-left angle!)
    c.p(19, y0 + 7, PAL["eye_dark"])   # R pupil
    c.p(20, y0 + 7, PAL["skin_mid"])
    c.p(21, y0 + 7, PAL["hair_deep"])  # sideburn R
    c.p(22, y0 + 7, PAL["skin_mid"])   # ear R
    c.p(23, y0 + 7, PAL["out_skin"])

    # Row y0+8: lower eyes + ears
    c.p(8, y0 + 8, PAL["out_skin"])
    c.p(9, y0 + 8, PAL["skin_shd"])
    c.p(10, y0 + 8, PAL["out_skin"])
    c.p(11, y0 + 8, PAL["skin_mid"])
    c.p(12, y0 + 8, PAL["eye_iris"])
    c.p(13, y0 + 8, PAL["eye_dark"])
    c.hline(14, 17, y0 + 8, PAL["skin_mid"])
    c.hline(15, 16, y0 + 8, PAL["skin_hi"])
    c.p(18, y0 + 8, PAL["eye_iris"])
    c.p(19, y0 + 8, PAL["eye_dark"])
    c.p(20, y0 + 8, PAL["skin_mid"])
    c.p(21, y0 + 8, PAL["out_skin"])
    c.p(22, y0 + 8, PAL["skin_shd"])
    c.p(23, y0 + 8, PAL["out_skin"])

    # Row y0+9: rosy cheeks
    c.p(10, y0 + 9, PAL["out_skin"])
    c.p(11, y0 + 9, PAL["skin_shd"])
    c.p(12, y0 + 9, PAL["blush"])
    c.hline(13, 18, y0 + 9, PAL["skin_mid"])
    c.p(19, y0 + 9, PAL["blush"])
    c.p(20, y0 + 9, PAL["skin_shd"])
    c.p(21, y0 + 9, PAL["out_skin"])

    # Row y0+10: rounded chin (softly shaded jaw, blends smoothly onto neck)
    c.p(11, y0 + 10, PAL["out_skin"])
    c.p(12, y0 + 10, PAL["skin_shd"])
    c.hline(13, 18, y0 + 10, PAL["skin_mid"])
    c.hline(15, 16, y0 + 10, PAL["skin_shd"])
    c.p(19, y0 + 10, PAL["skin_shd"])
    c.p(20, y0 + 10, PAL["out_skin"])

    # Row y0+11: chin base / neck connection (no double thick black bar!)
    c.p(12, y0 + 11, PAL["out_skin"])
    c.p(13, y0 + 11, PAL["skin_shd"])
    c.hline(14, 17, y0 + 11, PAL["skin_shd"])
    c.p(18, y0 + 11, PAL["skin_shd"])
    c.p(19, y0 + 11, PAL["out_skin"])


def draw_head_up(c: Canvas, bob: int = 0, hair_bounce: int = 0):
    """Back-facing head with clean vertical layered hair locks (no polka dots!)."""
    y0 = 4 + bob

    # Crown
    c.hline(12, 19, y0, PAL["out_hair"])
    c.hline(15 + hair_bounce, 16 + hair_bounce, y0 - 1, PAL["out_hair"])
    c.p(15 + hair_bounce, y0, PAL["hair_mid"])

    # Row y0+1: upper dome
    c.hline(10, 11, y0 + 1, PAL["out_hair"])
    c.hline(12, 19, y0 + 1, PAL["hair_mid"])
    c.hline(13, 18, y0 + 1, PAL["hair_hi"])
    c.hline(20, 21, y0 + 1, PAL["out_hair"])

    # Row y0+2: bright crown highlight band
    c.p(9, y0 + 2, PAL["out_hair"])
    c.p(10, y0 + 2, PAL["hair_mid"])
    c.hline(11, 19, y0 + 2, PAL["hair_hi"])
    c.p(15, y0 + 2, PAL["hair_mid"])
    c.p(20, y0 + 2, PAL["hair_mid"])
    c.p(21, y0 + 2, PAL["hair_shd"])
    c.p(22, y0 + 2, PAL["out_hair"])

    # Row y0+3..6: tapered organic hair locks (gently curving, not straight vertical bars)
    for dy in range(3, 7):
        c.p(9, y0 + dy, PAL["out_hair"])
        c.hline(10, 21, y0 + dy, PAL["hair_mid"])
        if dy == 3:
            c.hline(11, 14, y0 + dy, PAL["hair_hi"])
            c.hline(16, 19, y0 + dy, PAL["hair_hi"])
            c.p(15, y0 + dy, PAL["hair_mid"])
        elif dy == 4:
            c.p(10, y0 + dy, PAL["hair_shd"])
            c.p(14, y0 + dy, PAL["hair_shd"])
            c.p(21, y0 + dy, PAL["hair_shd"])
        elif dy == 5:
            c.p(10, y0 + dy, PAL["hair_shd"])
            c.p(13, y0 + dy, PAL["hair_shd"])
            c.p(18, y0 + dy, PAL["hair_shd"])
            c.p(21, y0 + dy, PAL["hair_shd"])
        elif dy == 6:
            c.p(10, y0 + dy, PAL["hair_shd"])
            c.p(13, y0 + dy, PAL["hair_shd"])
            c.p(17, y0 + dy, PAL["hair_shd"])
            c.p(20, y0 + dy, PAL["hair_shd"])
            c.p(21, y0 + dy, PAL["hair_deep"])
        c.p(22, y0 + dy, PAL["out_hair"])

    # Row y0+7..8: ears peeking + lower layered locks
    for dy in (7, 8):
        c.p(8, y0 + dy, PAL["out_skin"])
        c.p(9, y0 + dy, PAL["skin_mid"] if dy == 7 else PAL["skin_shd"])
        c.p(10, y0 + dy, PAL["out_hair"])
        c.hline(11, 20, y0 + dy, PAL["hair_mid"] if dy == 7 else PAL["hair_shd"])
        if dy == 7:
            c.p(11, y0 + dy, PAL["hair_shd"])
            c.p(14, y0 + dy, PAL["hair_shd"])
            c.p(17, y0 + dy, PAL["hair_shd"])
            c.p(20, y0 + dy, PAL["hair_shd"])
        else:
            c.hline(12, 13, y0 + dy, PAL["hair_mid"])
            c.hline(16, 17, y0 + dy, PAL["hair_mid"])
            c.p(14, y0 + dy, PAL["hair_deep"])
            c.p(18, y0 + dy, PAL["hair_deep"])
            c.p(20, y0 + dy, PAL["hair_deep"])
        c.p(21, y0 + dy, PAL["out_hair"])
        c.p(22, y0 + dy, PAL["skin_shd"])
        c.p(23, y0 + dy, PAL["out_skin"])

    # Row y0+9: tapered nape locks
    c.p(9, y0 + 9, PAL["out_hair"])
    c.p(10, y0 + 9, PAL["hair_deep"])
    c.hline(11, 20, y0 + 9, PAL["hair_shd"])
    c.p(14, y0 + 9, PAL["hair_deep"])
    c.p(18, y0 + 9, PAL["hair_deep"])
    c.p(20, y0 + 9, PAL["hair_deep"])
    c.p(21, y0 + 9, PAL["out_hair"])

    # Row y0+10: feathered hair tips
    c.p(10, y0 + 10, PAL["out_hair"])
    c.hline(11, 19, y0 + 10, PAL["hair_deep"])
    c.hline(12, 13, y0 + 10, PAL["hair_shd"])
    c.hline(16, 17, y0 + 10, PAL["hair_shd"])
    c.p(20, y0 + 10, PAL["out_hair"])

    # Row y0+11: clean bottom hair edge resting directly on collar
    c.hline(11, 19, y0 + 11, PAL["out_hair"])
    c.p(15, y0 + 11, PAL["hair_deep"])


def draw_head_left(c: Canvas, bob: int = 0, hair_bounce: int = 0):
    """Left-facing profile head: crisp nose, forward eye, ear, swept hair (zero stray pixels)."""
    y0 = 4 + bob

    # Crown
    c.hline(12, 19, y0, PAL["out_hair"])
    c.hline(15 + hair_bounce, 16 + hair_bounce, y0 - 1, PAL["out_hair"])
    c.p(15 + hair_bounce, y0, PAL["hair_mid"])

    # Row y0+1
    c.hline(10, 11, y0 + 1, PAL["out_hair"])
    c.hline(12, 19, y0 + 1, PAL["hair_mid"])
    c.hline(13, 17, y0 + 1, PAL["hair_hi"])
    c.hline(20, 21, y0 + 1, PAL["out_hair"])

    # Row y0+2
    c.p(9, y0 + 2, PAL["out_hair"])
    c.p(10, y0 + 2, PAL["hair_mid"])
    c.hline(11, 19, y0 + 2, PAL["hair_hi"])
    c.p(20, y0 + 2, PAL["hair_mid"])
    c.p(21, y0 + 2, PAL["hair_shd"])
    c.p(22, y0 + 2, PAL["out_hair"])

    # Row y0+3: swept bangs on left
    c.p(8, y0 + 3, PAL["out_hair"])
    c.hline(9, 20, y0 + 3, PAL["hair_mid"])
    c.hline(11, 15, y0 + 3, PAL["hair_hi"])
    c.p(21, y0 + 3, PAL["hair_shd"])
    c.p(22, y0 + 3, PAL["out_hair"])

    # Row y0+4
    c.p(8, y0 + 4, PAL["out_hair"])
    c.p(9, y0 + 4, PAL["hair_shd"])
    c.hline(10, 13, y0 + 4, PAL["hair_mid"])
    c.p(14, y0 + 4, PAL["hair_shd"])
    c.hline(15, 20, y0 + 4, PAL["hair_mid"])
    c.p(18, y0 + 4, PAL["hair_shd"])
    c.p(21, y0 + 4, PAL["hair_deep"])
    c.p(22, y0 + 4, PAL["out_hair"])

    # Row y0+5: forehead + swept back hair
    c.p(9, y0 + 5, PAL["out_hair"])
    c.p(10, y0 + 5, PAL["hair_shd"])
    c.hline(11, 14, y0 + 5, PAL["skin_hi"])
    c.p(15, y0 + 5, PAL["hair_shd"])
    c.hline(16, 20, y0 + 5, PAL["hair_mid"])
    c.p(19, y0 + 5, PAL["hair_shd"])
    c.p(21, y0 + 5, PAL["hair_deep"])
    c.p(22, y0 + 5, PAL["out_hair"])

    # Row y0+6: brow + sideburn + back hair
    c.p(10, y0 + 6, PAL["out_skin"])
    c.p(11, y0 + 6, PAL["skin_hi"])
    c.hline(12, 13, y0 + 6, PAL["skin_shd"])  # brow
    c.p(14, y0 + 6, PAL["skin_hi"])
    c.p(15, y0 + 6, PAL["hair_deep"])
    c.hline(16, 19, y0 + 6, PAL["hair_mid"])
    c.p(20, y0 + 6, PAL["hair_shd"])
    c.p(21, y0 + 6, PAL["hair_deep"])
    c.p(22, y0 + 6, PAL["out_hair"])

    # Row y0+7: upper eye + ear + back hair
    c.p(10, y0 + 7, PAL["out_skin"])
    c.p(11, y0 + 7, PAL["skin_hi"])
    c.p(12, y0 + 7, PAL["eye_dark"])
    c.p(13, y0 + 7, PAL["eye_white"])
    c.p(14, y0 + 7, PAL["skin_mid"])
    c.p(15, y0 + 7, PAL["hair_deep"])
    c.p(16, y0 + 7, PAL["skin_hi"])   # ear upper
    c.p(17, y0 + 7, PAL["skin_shd"])
    c.hline(18, 20, y0 + 7, PAL["hair_shd"])
    c.p(21, y0 + 7, PAL["hair_deep"])
    c.p(22, y0 + 7, PAL["out_hair"])

    # Row y0+8: cute 1px profile nose + lower eye + ear
    c.p(9, y0 + 8, PAL["out_skin"])
    c.p(10, y0 + 8, PAL["skin_hi"])
    c.p(11, y0 + 8, PAL["skin_mid"])
    c.p(12, y0 + 8, PAL["eye_dark"])
    c.p(13, y0 + 8, PAL["eye_iris"])
    c.p(14, y0 + 8, PAL["skin_mid"])
    c.p(15, y0 + 8, PAL["skin_shd"])
    c.p(16, y0 + 8, PAL["skin_mid"])  # ear lower
    c.p(17, y0 + 8, PAL["out_hair"])
    c.hline(18, 20, y0 + 8, PAL["hair_shd"])
    c.p(21, y0 + 8, PAL["out_hair"])

    # Row y0+9: cheek + nape hair
    c.p(10, y0 + 9, PAL["out_skin"])
    c.p(11, y0 + 9, PAL["skin_mid"])
    c.p(12, y0 + 9, PAL["blush"])
    c.hline(13, 15, y0 + 9, PAL["skin_mid"])
    c.p(16, y0 + 9, PAL["skin_shd"])
    c.p(17, y0 + 9, PAL["out_hair"])
    c.hline(18, 20, y0 + 9, PAL["hair_deep"])
    c.p(21, y0 + 9, PAL["out_hair"])

    # Row y0+10: chin + nape tuft
    c.p(11, y0 + 10, PAL["out_skin"])
    c.hline(12, 15, y0 + 10, PAL["skin_mid"])
    c.p(16, y0 + 10, PAL["skin_shd"])
    c.p(17, y0 + 10, PAL["out_hair"])
    c.hline(18, 19, y0 + 10, PAL["hair_deep"])
    c.p(20, y0 + 10, PAL["out_hair"])

    # Row y0+11: jawline smoothly meeting neck
    c.p(12, y0 + 11, PAL["out_skin"])
    c.hline(13, 16, y0 + 11, PAL["skin_shd"])
    c.p(17, y0 + 11, PAL["out_skin"])
    c.p(18, y0 + 11, PAL["out_hair"])


# =============================================================================
# FULL BODY DIRECTION FRAMES
# =============================================================================

def make_down_frame(frame_idx: int) -> Image.Image:
    c = Canvas()
    bob = -1 if frame_idx in (1, 3) else 0
    hair_bounce = 1 if frame_idx == 2 else (-1 if frame_idx == 1 else (1 if frame_idx == 3 else 0))
    hip_shift = -1 if frame_idx == 1 else (1 if frame_idx == 3 else 0)

    draw_shadow(c, wide=1 if frame_idx in (1, 3) else 0)

    # --- LEGS & BOOTS ---
    if frame_idx == 0:
        for lx in (12, 17):
            c.vline(lx - 1, 23, 29, PAL["out_dark"])
            c.vline(lx + 3, 23, 29, PAL["out_dark"])
            c.rect(lx, 23, lx + 2, 26, PAL["pant_mid"])
            c.vline(lx + 1, 23, 25, PAL["pant_hi"])
            c.vline(lx + 2, 23, 26, PAL["pant_shd"])
            c.rect(lx, 27, lx + 2, 28, PAL["boot_mid"])
            c.hline(lx, lx + 1, 27, PAL["boot_hi"])
            c.hline(lx, lx + 2, 29, PAL["boot_shd"])
            c.hline(lx - 1, lx + 3, 30, PAL["out_boot"])
    elif frame_idx == 2:
        # Passing stance: slight knee lift on viewer's right leg
        for i, lx in enumerate((12, 17)):
            y_end = 29 if i == 0 else 28
            c.vline(lx - 1, 23, y_end, PAL["out_dark"])
            c.vline(lx + 3, 23, y_end, PAL["out_dark"])
            c.rect(lx, 23, lx + 2, 25, PAL["pant_mid"])
            c.p(lx + 1, 24, PAL["pant_hi"])
            c.rect(lx, 26, lx + 2, y_end - 1, PAL["boot_mid"])
            c.hline(lx, lx + 1, 27 if i == 0 else 26, PAL["boot_hi"])
            c.hline(lx, lx + 2, y_end, PAL["boot_shd"])
            c.hline(lx - 1, lx + 3, y_end + 1, PAL["out_boot"])
    elif frame_idx == 1:
        # Left leg forward (down to y=29), Right leg tucked back (y=26)
        c.vline(16, 22, 26, PAL["out_dark"])
        c.vline(20, 22, 26, PAL["out_dark"])
        c.rect(17, 22, 19, 24, PAL["pant_shd"])
        c.rect(17, 25, 19, 26, PAL["boot_shd"])
        c.hline(17, 19, 27, PAL["out_boot"])

        c.vline(11, 22, 29, PAL["out_dark"])
        c.vline(15, 22, 29, PAL["out_dark"])
        c.rect(12, 22, 14, 25, PAL["pant_mid"])
        c.vline(13, 22, 25, PAL["pant_hi"])
        c.rect(12, 26, 14, 28, PAL["boot_mid"])
        c.hline(12, 13, 27, PAL["boot_hi"])
        c.hline(12, 14, 29, PAL["boot_shd"])
        c.hline(11, 15, 30, PAL["out_boot"])
    elif frame_idx == 3:
        # Right leg forward (y=29), Left leg tucked back (y=26)
        c.vline(11, 22, 26, PAL["out_dark"])
        c.vline(15, 22, 26, PAL["out_dark"])
        c.rect(12, 22, 14, 24, PAL["pant_shd"])
        c.rect(12, 25, 14, 26, PAL["boot_shd"])
        c.hline(12, 14, 27, PAL["out_boot"])

        c.vline(16, 22, 29, PAL["out_dark"])
        c.vline(20, 22, 29, PAL["out_dark"])
        c.rect(17, 22, 19, 25, PAL["pant_mid"])
        c.vline(18, 22, 25, PAL["pant_hi"])
        c.rect(17, 26, 19, 28, PAL["boot_mid"])
        c.hline(18, 19, 27, PAL["boot_hi"])
        c.hline(17, 19, 29, PAL["boot_shd"])
        c.hline(16, 20, 30, PAL["out_boot"])

    # --- TORSO & SLOPED SHOULDERS + UNARMED ARMS ---
    yt = 15 + bob
    l_swing = -1 if frame_idx == 1 else (1 if frame_idx == 3 else 0)
    r_swing = 1 if frame_idx == 1 else (-1 if frame_idx == 3 else 0)

    # Sloped shoulder outline (connects smoothly to sleeves at x=8..9 and x=22..23)
    c.hline(9, 22, yt + 1, PAL["out_cloth"])
    c.hline(11, 20, yt, PAL["out_cloth"])
    c.p(8, yt + 2, PAL["out_cloth"])
    c.p(23, yt + 2, PAL["out_cloth"])

    # Main tunic body (x=11..20, y=yt+1..yt+7)
    c.rect(11, yt + 1, 20, yt + 7, PAL["tunic_mid"])
    c.rect(12, yt + 1, 15, yt + 5, PAL["tunic_hi"])
    c.vline(20, yt + 1, yt + 7, PAL["tunic_shd"])
    c.vline(10, yt + 4, yt + 7, PAL["out_cloth"])
    c.vline(21, yt + 4, yt + 7, PAL["out_cloth"])

    # Cream V-collar
    c.p(13, yt + 1, PAL["cream_hi"])
    c.hline(14, 17, yt + 1, PAL["skin_mid"])
    c.p(18, yt + 1, PAL["cream_shd"])
    c.hline(14, 16, yt + 2, PAL["cream_hi"])
    c.p(17, yt + 2, PAL["cream_shd"])
    c.hline(15, 16, yt + 3, PAL["cream_shd"])

    # Belt & Brass Buckle (subtle 1px hip twist on stride!)
    c.hline(11, 20, yt + 6, PAL["belt_mid"])
    c.p(11, yt + 6, PAL["belt_shd"])
    c.p(20, yt + 6, PAL["belt_shd"])
    c.p(15 + hip_shift, yt + 6, PAL["gold_hi"])
    c.p(16 + hip_shift, yt + 6, PAL["gold_shd"])

    # Tunic skirt hem
    c.hline(11, 20, yt + 7, PAL["tunic_shd"])
    c.hline(12, 14, yt + 7, PAL["tunic_mid"])
    c.hline(17, 19, yt + 7, PAL["tunic_mid"])
    c.hline(11, 20, yt + 8, PAL["out_cloth"])

    # Left-side unarmed arm (seamless shoulder blend at yt+2..yt+3!)
    ly_hand = yt + 6 + l_swing
    c.vline(7, yt + 2, ly_hand, PAL["out_cloth"])
    sleeve_l = PAL["tunic_hi"] if l_swing >= 0 else PAL["tunic_shd"]
    c.rect(8, yt + 2, 9, ly_hand - 2, sleeve_l)
    c.p(10, yt + 2, PAL["tunic_hi"] if l_swing >= 0 else PAL["tunic_mid"])
    c.p(10, yt + 3, PAL["tunic_shd"])  # soft armpit crease instead of harsh black wall!
    c.hline(8, 9, ly_hand - 2, PAL["cream_hi"] if l_swing >= 0 else PAL["cream_shd"])
    hand_l = PAL["skin_hi"] if l_swing > 0 else (PAL["skin_mid"] if l_swing == 0 else PAL["skin_shd"])
    c.rect(8, ly_hand - 1, 9, ly_hand, hand_l)
    c.vline(7, ly_hand - 1, ly_hand, PAL["out_skin"])
    c.vline(10, ly_hand - 1, ly_hand, PAL["out_skin"])
    c.hline(8, 9, ly_hand + 1, PAL["out_skin"])

    # Right-side unarmed arm
    ry_hand = yt + 6 + r_swing
    c.vline(24, yt + 2, ry_hand, PAL["out_cloth"])
    sleeve_r = PAL["tunic_hi"] if r_swing > 0 else (PAL["tunic_mid"] if r_swing == 0 else PAL["tunic_far"])
    c.rect(22, yt + 2, 23, ry_hand - 2, sleeve_r)
    c.p(21, yt + 2, PAL["tunic_mid"] if r_swing >= 0 else PAL["tunic_shd"])
    c.p(21, yt + 3, PAL["tunic_shd"])
    c.hline(22, 23, ry_hand - 2, PAL["cream_hi"] if r_swing >= 0 else PAL["cream_shd"])
    hand_r = PAL["skin_hi"] if r_swing > 0 else (PAL["skin_mid"] if r_swing == 0 else PAL["skin_shd"])
    c.rect(22, ry_hand - 1, 23, ry_hand, hand_r)
    c.vline(21, ry_hand - 1, ry_hand, PAL["out_skin"])
    c.vline(24, ry_hand - 1, ry_hand, PAL["out_skin"])
    c.hline(22, 23, ry_hand + 1, PAL["out_skin"])

    draw_head_down(c, bob=bob, hair_bounce=hair_bounce)
    return c.img


def make_up_frame(frame_idx: int) -> Image.Image:
    c = Canvas()
    bob = -1 if frame_idx in (1, 3) else 0
    hair_bounce = 1 if frame_idx == 2 else (-1 if frame_idx == 1 else (1 if frame_idx == 3 else 0))

    draw_shadow(c, wide=1 if frame_idx in (1, 3) else 0)

    # --- LEGS & BOOTS ---
    if frame_idx in (0, 2):
        for i, lx in enumerate((12, 17)):
            y_end = 28 if (frame_idx == 2 and i == 0) else 29
            c.vline(lx - 1, 23, y_end, PAL["out_dark"])
            c.vline(lx + 3, 23, y_end, PAL["out_dark"])
            c.rect(lx, 23, lx + 2, 26, PAL["pant_shd"])
            c.vline(lx + 1, 23, 25, PAL["pant_mid"])
            c.rect(lx, 27, lx + 2, y_end - 1, PAL["boot_mid"])
            c.hline(lx, lx + 2, y_end, PAL["boot_shd"])
            c.hline(lx - 1, lx + 3, y_end + 1, PAL["out_boot"])
    elif frame_idx == 1:
        # Left leg away (y=26), Right leg kicking back showing sole (y=29)
        c.vline(11, 22, 26, PAL["out_dark"])
        c.vline(15, 22, 26, PAL["out_dark"])
        c.rect(12, 22, 14, 24, PAL["pant_shd"])
        c.rect(12, 25, 14, 26, PAL["boot_shd"])
        c.hline(12, 14, 27, PAL["out_boot"])

        c.vline(16, 22, 29, PAL["out_dark"])
        c.vline(20, 22, 29, PAL["out_dark"])
        c.rect(17, 22, 19, 25, PAL["pant_mid"])
        c.rect(17, 26, 19, 27, PAL["boot_mid"])
        c.rect(17, 28, 19, 29, PAL["sole"])
        c.p(18, 28, PAL["boot_shd"])
        c.hline(16, 20, 30, PAL["out_boot"])
    elif frame_idx == 3:
        # Right leg away (y=26), Left leg kicking back showing sole (y=29)
        c.vline(16, 22, 26, PAL["out_dark"])
        c.vline(20, 22, 26, PAL["out_dark"])
        c.rect(17, 22, 19, 24, PAL["pant_shd"])
        c.rect(17, 25, 19, 26, PAL["boot_shd"])
        c.hline(17, 19, 27, PAL["out_boot"])

        c.vline(11, 22, 29, PAL["out_dark"])
        c.vline(15, 22, 29, PAL["out_dark"])
        c.rect(12, 22, 14, 25, PAL["pant_mid"])
        c.rect(12, 26, 14, 27, PAL["boot_mid"])
        c.rect(12, 28, 14, 29, PAL["sole"])
        c.p(13, 28, PAL["boot_shd"])
        c.hline(11, 15, 30, PAL["out_boot"])

    # --- TORSO & SLOPED SHOULDERS + UNARMED ARMS ---
    yt = 15 + bob
    l_swing = 1 if frame_idx == 1 else (-1 if frame_idx == 3 else 0)
    r_swing = -1 if frame_idx == 1 else (1 if frame_idx == 3 else 0)

    c.hline(9, 22, yt + 1, PAL["out_cloth"])
    c.hline(11, 20, yt, PAL["out_cloth"])
    c.rect(11, yt + 1, 20, yt + 7, PAL["tunic_mid"])
    c.rect(12, yt + 1, 15, yt + 4, PAL["tunic_hi"])
    c.vline(16, yt + 2, yt + 5, PAL["tunic_shd"])
    c.vline(20, yt + 1, yt + 7, PAL["tunic_shd"])
    c.vline(10, yt + 4, yt + 7, PAL["out_cloth"])
    c.vline(21, yt + 4, yt + 7, PAL["out_cloth"])

    # Back collar band
    c.hline(12, 19, yt + 1, PAL["cream_shd"])
    c.hline(13, 16, yt + 1, PAL["cream_hi"])

    # Belt & hem
    c.hline(11, 20, yt + 6, PAL["belt_mid"])
    c.p(11, yt + 6, PAL["belt_shd"])
    c.p(20, yt + 6, PAL["belt_shd"])
    c.hline(11, 20, yt + 7, PAL["tunic_shd"])
    c.hline(11, 20, yt + 8, PAL["out_cloth"])

    # Left arm
    ly_hand = yt + 6 + l_swing
    c.vline(7, yt + 2, ly_hand, PAL["out_cloth"])
    c.rect(8, yt + 2, 9, ly_hand - 2, PAL["tunic_mid"] if l_swing >= 0 else PAL["tunic_shd"])
    c.p(10, yt + 2, PAL["tunic_mid"])
    c.p(10, yt + 3, PAL["tunic_shd"])
    c.hline(8, 9, ly_hand - 2, PAL["cream_shd"])
    c.rect(8, ly_hand - 1, 9, ly_hand, PAL["skin_mid"] if l_swing >= 0 else PAL["skin_shd"])
    c.vline(7, ly_hand - 1, ly_hand, PAL["out_skin"])
    c.vline(10, ly_hand - 1, ly_hand, PAL["out_skin"])
    c.hline(8, 9, ly_hand + 1, PAL["out_skin"])

    # Right arm
    ry_hand = yt + 6 + r_swing
    c.vline(24, yt + 2, ry_hand, PAL["out_cloth"])
    c.rect(22, yt + 2, 23, ry_hand - 2, PAL["tunic_mid"] if r_swing > 0 else PAL["tunic_shd"])
    c.p(21, yt + 2, PAL["tunic_shd"])
    c.p(21, yt + 3, PAL["tunic_far"])
    c.hline(22, 23, ry_hand - 2, PAL["cream_shd"])
    c.rect(22, ry_hand - 1, 23, ry_hand, PAL["skin_mid"] if r_swing >= 0 else PAL["skin_shd"])
    c.vline(21, ry_hand - 1, ry_hand, PAL["out_skin"])
    c.vline(24, ry_hand - 1, ry_hand, PAL["out_skin"])
    c.hline(22, 23, ry_hand + 1, PAL["out_skin"])

    draw_head_up(c, bob=bob, hair_bounce=hair_bounce)
    return c.img


def make_left_frame(frame_idx: int) -> Image.Image:
    c = Canvas()
    bob = -1 if frame_idx in (1, 3) else 0
    hair_bounce = 1 if frame_idx == 2 else (-1 if frame_idx in (1, 3) else 0)
    yt = 15 + bob

    draw_shadow(c, wide=1 if frame_idx in (1, 3) else 0)

    # --- 1. FAR ARM (drawn cleanly behind torso) ---
    if frame_idx == 1:
        # Far arm swings forward-left (x=8..12, y=yt+3..yt+6)
        c.hline(10, 12, yt + 2, PAL["out_cloth"])
        c.rect(10, yt + 3, 12, yt + 4, PAL["tunic_far"])
        c.p(9, yt + 3, PAL["out_cloth"])
        c.p(10, yt + 4, PAL["cream_shd"])
        c.rect(8, yt + 4, 9, yt + 5, PAL["skin_far"])
        c.p(8, yt + 3, PAL["out_skin"])
        c.vline(7, yt + 4, yt + 5, PAL["out_skin"])
        c.hline(8, 10, yt + 6, PAL["out_skin"])
        c.p(10, yt + 5, PAL["out_skin"])
    elif frame_idx == 3:
        # Far arm peeks slightly behind back-right (x=19..20)
        c.p(20, yt + 3, PAL["out_cloth"])
        c.p(20, yt + 4, PAL["tunic_far"])
        c.p(21, yt + 4, PAL["out_cloth"])
        c.p(20, yt + 5, PAL["skin_far"])
        c.p(21, yt + 5, PAL["out_skin"])
        c.p(20, yt + 6, PAL["out_skin"])

    # --- 2. LEGS & SHAPED BOOTS (Profile facing left) ---
    if frame_idx == 0:
        c.vline(13, 23, 26, PAL["out_dark"])
        c.vline(19, 23, 29, PAL["out_dark"])
        c.rect(14, 23, 18, 26, PAL["pant_mid"])
        c.vline(14, 23, 26, PAL["pant_hi"])
        c.vline(18, 23, 26, PAL["pant_shd"])
        # Rounded leather boot pointing left
        c.p(12, 27, PAL["out_boot"])
        c.vline(11, 28, 29, PAL["out_boot"])
        c.rect(13, 27, 18, 28, PAL["boot_mid"])
        c.hline(12, 15, 28, PAL["boot_hi"])
        c.hline(12, 18, 29, PAL["boot_shd"])
        c.hline(12, 19, 30, PAL["out_boot"])
    elif frame_idx == 2:
        # Smooth passing crossover: planted foot + lifted heel behind
        c.vline(13, 23, 26, PAL["out_dark"])
        c.vline(19, 23, 27, PAL["out_dark"])
        c.rect(14, 23, 18, 26, PAL["pant_mid"])
        c.vline(15, 23, 26, PAL["pant_hi"])
        # Lifted heel behind
        c.p(19, 26, PAL["boot_shd"])
        c.p(20, 26, PAL["out_boot"])
        c.p(19, 27, PAL["boot_shd"])
        c.p(20, 27, PAL["out_boot"])
        c.p(19, 28, PAL["out_boot"])
        # Planted boot
        c.p(12, 27, PAL["out_boot"])
        c.vline(11, 28, 29, PAL["out_boot"])
        c.rect(13, 27, 18, 28, PAL["boot_mid"])
        c.hline(12, 14, 28, PAL["boot_hi"])
        c.hline(12, 18, 29, PAL["boot_shd"])
        c.hline(12, 18, 30, PAL["out_boot"])
    elif frame_idx == 1:
        # Stride A: Far leg forward-left (angled contact), Near leg kicking back-right
        # Far leg (behind, shaded)
        c.vline(11, 23, 25, PAL["out_dark"])
        c.rect(12, 22, 15, 25, PAL["pant_shd"])
        c.p(10, 26, PAL["out_boot"])
        c.p(9, 26, PAL["out_boot"])
        c.vline(8, 27, 28, PAL["out_boot"])
        c.rect(10, 26, 14, 28, PAL["boot_shd"])
        c.hline(9, 11, 27, PAL["boot_mid"])
        c.hline(9, 14, 29, PAL["out_boot"])
        c.p(15, 27, PAL["out_boot"])
        c.p(15, 28, PAL["out_boot"])
        # Near leg (foreground, angled push-off back-right)
        c.vline(15, 23, 26, PAL["out_dark"])
        c.rect(16, 22, 19, 25, PAL["pant_mid"])
        c.vline(16, 23, 25, PAL["pant_hi"])
        c.p(20, 23, PAL["out_dark"])
        c.p(20, 24, PAL["out_dark"])
        c.rect(17, 25, 20, 28, PAL["boot_mid"])
        c.hline(17, 18, 26, PAL["boot_hi"])
        c.p(16, 27, PAL["out_boot"])
        c.p(16, 28, PAL[" boot_mid".strip()])
        c.p(15, 28, PAL["out_boot"])
        c.vline(21, 25, 28, PAL["sole"])
        c.vline(22, 25, 28, PAL["out_boot"])
        c.p(20, 24, PAL["out_boot"])
        c.p(21, 24, PAL["out_boot"])
        c.hline(16, 21, 29, PAL["out_boot"])
    elif frame_idx == 3:
        # Stride B: Far leg back-right (shaded), Near leg forward-left (bright angled boot)
        # Far leg (behind)
        c.rect(16, 22, 19, 25, PAL["pant_shd"])
        c.rect(17, 25, 20, 28, PAL["boot_shd"])
        c.vline(21, 25, 28, PAL["out_boot"])
        c.hline(17, 20, 29, PAL["out_boot"])
        # Near leg (foreground, stepping forward-left)
        c.vline(12, 23, 25, PAL["out_dark"])
        c.vline(16, 23, 28, PAL["out_dark"])
        c.rect(13, 22, 15, 25, PAL["pant_mid"])
        c.vline(13, 23, 25, PAL["pant_hi"])
        c.p(11, 26, PAL["out_boot"])
        c.p(10, 26, PAL["out_boot"])
        c.vline(9, 27, 28, PAL["out_boot"])
        c.rect(11, 26, 15, 28, PAL["boot_mid"])
        c.hline(10, 13, 27, PAL["boot_hi"])
        c.hline(10, 15, 28, PAL["boot_mid"])
        c.hline(10, 15, 29, PAL["boot_shd"])
        c.hline(10, 15, 30, PAL["out_boot"])

    # --- 3. TORSO (Profile tunic, collar, belt) ---
    c.hline(12, 19, yt, PAL["out_cloth"])
    c.vline(12, yt + 1, yt + 7, PAL["out_cloth"])
    c.vline(19, yt + 1, yt + 7, PAL["out_cloth"])
    c.rect(13, yt + 1, 18, yt + 7, PAL["tunic_mid"])
    c.vline(13, yt + 1, yt + 5, PAL["tunic_hi"])
    c.vline(14, yt + 1, yt + 4, PAL["tunic_hi"])
    c.vline(18, yt + 1, yt + 7, PAL["tunic_shd"])

    # Profile cream collar hint
    c.p(13, yt + 1, PAL["cream_hi"])
    c.p(14, yt + 1, PAL["skin_mid"])
    c.p(13, yt + 2, PAL["cream_shd"])

    # Belt & brass buckle on left waist
    c.hline(13, 18, yt + 6, PAL["belt_mid"])
    c.p(18, yt + 6, PAL["belt_shd"])
    c.p(12, yt + 6, PAL["gold_shd"])
    c.p(13, yt + 6, PAL["gold_hi"])

    # Tunic skirt hem
    c.hline(13, 18, yt + 7, PAL["tunic_shd"])
    c.hline(13, 15, yt + 7, PAL["tunic_mid"])
    c.hline(12, 19, yt + 8, PAL["out_cloth"])

    # --- 4. NEAR ARM (Clean tunic shading instead of noisy black dots on chest!) ---
    if frame_idx in (0, 2):
        ax = 15 if frame_idx == 0 else 14
        # Soft sleeve crease using tunic_shd inside torso, out_cloth only outside
        c.vline(ax - 1, yt + 2, yt + 5, PAL["tunic_shd"])
        c.vline(ax + 2, yt + 2, yt + 5, PAL["tunic_shd"])
        c.rect(ax, yt + 2, ax + 1, yt + 4, PAL["tunic_hi"])
        c.hline(ax, ax + 1, yt + 5, PAL["cream_hi"])
        # Unarmed bare hand
        c.rect(ax, yt + 6, ax + 1, yt + 7, PAL["skin_hi"])
        c.p(ax + 1, yt + 7, PAL["skin_mid"])
        c.vline(ax - 1, yt + 6, yt + 7, PAL["out_skin"])
        c.vline(ax + 2, yt + 6, yt + 7, PAL["out_skin"])
        c.hline(ax, ax + 1, yt + 8, PAL["out_skin"])
    elif frame_idx == 1:
        # Near arm swings BACK-RIGHT (seamless shoulder -> cuff -> bare hand behind hip)
        c.rect(15, yt + 2, 17, yt + 3, PAL["tunic_hi"])
        c.p(14, yt + 3, PAL["tunic_shd"])
        c.p(15, yt + 4, PAL["tunic_shd"])
        c.rect(16, yt + 3, 18, yt + 4, PAL["tunic_mid"])
        c.p(16, yt + 3, PAL["tunic_hi"])
        c.p(19, yt + 3, PAL["out_cloth"])
        c.p(19, yt + 4, PAL["out_cloth"])
        c.hline(17, 18, yt + 4, PAL["cream_hi"])  # cuff
        c.p(16, yt + 4, PAL["tunic_shd"])
        # Bare hand swung back
        c.rect(18, yt + 5, 19, yt + 6, PAL["skin_hi"])
        c.p(19, yt + 6, PAL["skin_mid"])
        c.vline(17, yt + 5, yt + 6, PAL["out_skin"])
        c.vline(20, yt + 5, yt + 6, PAL["out_skin"])
        c.hline(18, 19, yt + 7, PAL["out_skin"])
    elif frame_idx == 3:
        # Near arm swings FORWARD-LEFT across torso (clean soft cast shadow, no black dots!)
        c.rect(14, yt + 2, 16, yt + 3, PAL["tunic_hi"])
        c.p(17, yt + 2, PAL["tunic_shd"])
        c.p(17, yt + 3, PAL["tunic_shd"])
        c.p(16, yt + 4, PAL["tunic_shd"])
        c.p(15, yt + 4, PAL["tunic_shd"])
        c.rect(12, yt + 3, 15, yt + 4, PAL["tunic_hi"])
        c.p(11, yt + 3, PAL["out_cloth"])
        c.hline(12, 13, yt + 4, PAL["cream_hi"])  # cuff
        c.p(14, yt + 5, PAL["tunic_shd"])
        # Bare hand swung forward
        c.rect(10, yt + 4, 11, yt + 5, PAL["skin_hi"])
        c.p(11, yt + 5, PAL["skin_mid"])
        c.p(10, yt + 3, PAL["out_skin"])
        c.p(11, yt + 3, PAL["out_skin"])
        c.vline(9, yt + 4, yt + 5, PAL["out_skin"])
        c.hline(10, 11, yt + 6, PAL["out_skin"])
        c.p(12, yt + 5, PAL["out_skin"])

    draw_head_left(c, bob=bob, hair_bounce=hair_bounce)
    return c.img


def make_right_frame(frame_idx: int) -> Image.Image:
    return make_left_frame(frame_idx).transpose(Image.Transpose.FLIP_LEFT_RIGHT)


def build_atlas(out_dir: Path):
    out_dir.mkdir(parents=True, exist_ok=True)
    atlas = Image.new("RGBA", (128, 128), T)

    builders = [
        make_down_frame,   # Row 0: Down
        make_left_frame,   # Row 1: Left
        make_right_frame,  # Row 2: Right
        make_up_frame,     # Row 3: Up
    ]

    for row, fn in enumerate(builders):
        for col in range(4):
            atlas.paste(fn(col), (col * 32, row * 32))

    validate_mirrored_poses(atlas, 32, 32)
    atlas_path = out_dir / "character_unarmed_32x32.png"
    atlas.save(atlas_path)
    print(f"Saved {atlas_path} ({atlas.size})")


if __name__ == "__main__":
    build_atlas(Path(__file__).parent / "assets" / "sprites")
