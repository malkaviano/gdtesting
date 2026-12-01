"""Reusable parameterized pixel-art character body parts (32x32 local space inside 64x64 canvas)."""

from palette import PAL


def draw_shadow(c, dx=0, dy=0, wide=0):
    """Grounded semi-transparent oval shadow anchored at local y=28..30."""
    # Shadow stays on the ground plane (y=28..30), shifting only horizontally with dx.
    c.blend_p(11 - wide + dx, 28, PAL["shd_out"])
    for x in range(11 - wide + dx, 21 + wide + dx):
        c.p(x, 28, PAL["shd_out"])
    for x in range(10 - wide + dx, 22 + wide + dx):
        c.p(x, 29, PAL["shd_out"])
    for x in range(12 - wide + dx, 20 + wide + dx):
        c.p(x, 29, PAL["shd_in"])
    for x in range(11 - wide + dx, 21 + wide + dx):
        c.p(x, 30, PAL["shd_out"])
    for x in range(13 + dx, 19 + dx):
        c.p(x, 30, PAL["shd_in"])


# =============================================================================
# HEAD RENDERERS
# =============================================================================

def draw_head_down(c, dx=0, dy=0, hair_bounce=0):
    """Front-facing 3/4 RPG head."""
    x0 = dx
    y0 = 4 + dy

    # Crown & cowlick tuft
    c.hline(x0 + 12, x0 + 19, y0, PAL["out_hair"])
    c.hline(x0 + 14 + hair_bounce, x0 + 15 + hair_bounce, y0 - 1, PAL["out_hair"])
    c.p(x0 + 15 + hair_bounce, y0, PAL["hair_mid"])

    # Row y0+1: upper hair dome
    c.hline(x0 + 10, x0 + 11, y0 + 1, PAL["out_hair"])
    c.hline(x0 + 12, x0 + 19, y0 + 1, PAL["hair_mid"])
    c.hline(x0 + 13, x0 + 17, y0 + 1, PAL["hair_hi"])
    c.hline(x0 + 20, x0 + 21, y0 + 1, PAL["out_hair"])

    # Row y0+2: specular hair band
    c.p(x0 + 9, y0 + 2, PAL["out_hair"])
    c.p(x0 + 10, y0 + 2, PAL["hair_mid"])
    c.hline(x0 + 11, x0 + 19, y0 + 2, PAL["hair_hi"])
    c.p(x0 + 15, y0 + 2, PAL["hair_mid"])
    c.p(x0 + 20, y0 + 2, PAL["hair_mid"])
    c.p(x0 + 21, y0 + 2, PAL["hair_shd"])
    c.p(x0 + 22, y0 + 2, PAL["out_hair"])

    # Row y0+3: full hair volume
    c.p(x0 + 9, y0 + 3, PAL["out_hair"])
    c.hline(x0 + 10, x0 + 21, y0 + 3, PAL["hair_mid"])
    c.hline(x0 + 11, x0 + 13, y0 + 3, PAL["hair_hi"])
    c.hline(x0 + 17, x0 + 19, y0 + 3, PAL["hair_hi"])
    c.p(x0 + 15, y0 + 3, PAL["hair_shd"])
    c.p(x0 + 21, y0 + 3, PAL["hair_shd"])
    c.p(x0 + 22, y0 + 3, PAL["out_hair"])

    # Row y0+4: parted bangs
    c.p(x0 + 9, y0 + 4, PAL["out_hair"])
    c.hline(x0 + 10, x0 + 13, y0 + 4, PAL["hair_mid"])
    c.p(x0 + 14, y0 + 4, PAL["hair_shd"])
    c.p(x0 + 15, y0 + 4, PAL["skin_hi"])
    c.p(x0 + 16, y0 + 4, PAL["hair_shd"])
    c.hline(x0 + 17, x0 + 20, y0 + 4, PAL["hair_mid"])
    c.p(x0 + 21, y0 + 4, PAL["hair_shd"])
    c.p(x0 + 22, y0 + 4, PAL["out_hair"])

    # Row y0+5: lower bangs + forehead
    c.p(x0 + 9, y0 + 5, PAL["out_hair"])
    c.p(x0 + 10, y0 + 5, PAL["hair_shd"])
    c.p(x0 + 11, y0 + 5, PAL["hair_mid"])
    c.p(x0 + 12, y0 + 5, PAL["hair_shd"])
    c.hline(x0 + 13, x0 + 18, y0 + 5, PAL["skin_hi"])
    c.p(x0 + 17, y0 + 5, PAL["hair_shd"])
    c.p(x0 + 19, y0 + 5, PAL["hair_shd"])
    c.p(x0 + 20, y0 + 5, PAL["hair_mid"])
    c.p(x0 + 21, y0 + 5, PAL["hair_deep"])
    c.p(x0 + 22, y0 + 5, PAL["out_hair"])

    # Row y0+6: soft brows + side locks
    c.p(x0 + 9, y0 + 6, PAL["out_hair"])
    c.p(x0 + 10, y0 + 6, PAL["hair_deep"])
    c.hline(x0 + 11, x0 + 20, y0 + 6, PAL["skin_hi"])
    c.hline(x0 + 12, x0 + 13, y0 + 6, PAL["skin_shd"])
    c.hline(x0 + 18, x0 + 19, y0 + 6, PAL["skin_shd"])
    c.p(x0 + 20, y0 + 6, PAL["skin_mid"])
    c.p(x0 + 21, y0 + 6, PAL["hair_deep"])
    c.p(x0 + 22, y0 + 6, PAL["out_hair"])

    # Row y0+7: upper eyes + ears
    c.p(x0 + 8, y0 + 7, PAL["out_skin"])
    c.p(x0 + 9, y0 + 7, PAL["skin_hi"])
    c.p(x0 + 10, y0 + 7, PAL["hair_deep"])
    c.p(x0 + 11, y0 + 7, PAL["skin_hi"])
    c.p(x0 + 12, y0 + 7, PAL["eye_white"])
    c.p(x0 + 13, y0 + 7, PAL["eye_dark"])
    c.hline(x0 + 14, x0 + 17, y0 + 7, PAL["skin_hi"])
    c.p(x0 + 18, y0 + 7, PAL["eye_white"])
    c.p(x0 + 19, y0 + 7, PAL["eye_dark"])
    c.p(x0 + 20, y0 + 7, PAL["skin_mid"])
    c.p(x0 + 21, y0 + 7, PAL["hair_deep"])
    c.p(x0 + 22, y0 + 7, PAL["skin_mid"])
    c.p(x0 + 23, y0 + 7, PAL["out_skin"])

    # Row y0+8: lower eyes + ears
    c.p(x0 + 8, y0 + 8, PAL["out_skin"])
    c.p(x0 + 9, y0 + 8, PAL["skin_shd"])
    c.p(x0 + 10, y0 + 8, PAL["out_skin"])
    c.p(x0 + 11, y0 + 8, PAL["skin_mid"])
    c.p(x0 + 12, y0 + 8, PAL["eye_iris"])
    c.p(x0 + 13, y0 + 8, PAL["eye_dark"])
    c.hline(x0 + 14, x0 + 17, y0 + 8, PAL["skin_mid"])
    c.hline(x0 + 15, x0 + 16, y0 + 8, PAL["skin_hi"])
    c.p(x0 + 18, y0 + 8, PAL["eye_iris"])
    c.p(x0 + 19, y0 + 8, PAL["eye_dark"])
    c.p(x0 + 20, y0 + 8, PAL["skin_mid"])
    c.p(x0 + 21, y0 + 8, PAL["out_skin"])
    c.p(x0 + 22, y0 + 8, PAL["skin_shd"])
    c.p(x0 + 23, y0 + 8, PAL["out_skin"])

    # Row y0+9: rosy cheeks
    c.p(x0 + 10, y0 + 9, PAL["out_skin"])
    c.p(x0 + 11, y0 + 9, PAL["skin_shd"])
    c.p(x0 + 12, y0 + 9, PAL["blush"])
    c.hline(x0 + 13, x0 + 18, y0 + 9, PAL["skin_mid"])
    c.p(x0 + 19, y0 + 9, PAL["blush"])
    c.p(x0 + 20, y0 + 9, PAL["skin_shd"])
    c.p(x0 + 21, y0 + 9, PAL["out_skin"])

    # Row y0+10: rounded chin
    c.p(x0 + 11, y0 + 10, PAL["out_skin"])
    c.p(x0 + 12, y0 + 10, PAL["skin_shd"])
    c.hline(x0 + 13, x0 + 18, y0 + 10, PAL["skin_mid"])
    c.hline(x0 + 15, x0 + 16, y0 + 10, PAL["skin_shd"])
    c.p(x0 + 19, y0 + 10, PAL["skin_shd"])
    c.p(x0 + 20, y0 + 10, PAL["out_skin"])

    # Row y0+11: chin base / neck connection
    c.p(x0 + 12, y0 + 11, PAL["out_skin"])
    c.p(x0 + 13, y0 + 11, PAL["skin_shd"])
    c.hline(x0 + 14, x0 + 17, y0 + 11, PAL["skin_shd"])
    c.p(x0 + 18, y0 + 11, PAL["skin_shd"])
    c.p(x0 + 19, y0 + 11, PAL["out_skin"])


def draw_head_up(c, dx=0, dy=0, hair_bounce=0):
    """Back-facing head with organic layered hair locks."""
    x0 = dx
    y0 = 4 + dy

    # Crown
    c.hline(x0 + 12, x0 + 19, y0, PAL["out_hair"])
    c.hline(x0 + 15 + hair_bounce, x0 + 16 + hair_bounce, y0 - 1, PAL["out_hair"])
    c.p(x0 + 15 + hair_bounce, y0, PAL["hair_mid"])

    # Row y0+1: upper dome
    c.hline(x0 + 10, x0 + 11, y0 + 1, PAL["out_hair"])
    c.hline(x0 + 12, x0 + 19, y0 + 1, PAL["hair_mid"])
    c.hline(x0 + 13, x0 + 18, y0 + 1, PAL["hair_hi"])
    c.hline(x0 + 20, x0 + 21, y0 + 1, PAL["out_hair"])

    # Row y0+2: bright crown highlight band
    c.p(x0 + 9, y0 + 2, PAL["out_hair"])
    c.p(x0 + 10, y0 + 2, PAL["hair_mid"])
    c.hline(x0 + 11, x0 + 19, y0 + 2, PAL["hair_hi"])
    c.p(x0 + 15, y0 + 2, PAL["hair_mid"])
    c.p(x0 + 20, y0 + 2, PAL["hair_mid"])
    c.p(x0 + 21, y0 + 2, PAL["hair_shd"])
    c.p(x0 + 22, y0 + 2, PAL["out_hair"])

    # Row y0+3..6: tapered organic hair locks
    for k in range(3, 7):
        c.p(x0 + 9, y0 + k, PAL["out_hair"])
        c.hline(x0 + 10, x0 + 21, y0 + k, PAL["hair_mid"])
        if k == 3:
            c.hline(x0 + 11, x0 + 14, y0 + k, PAL["hair_hi"])
            c.hline(x0 + 16, x0 + 19, y0 + k, PAL["hair_hi"])
            c.p(x0 + 15, y0 + k, PAL["hair_mid"])
        elif k == 4:
            c.p(x0 + 10, y0 + k, PAL["hair_shd"])
            c.p(x0 + 14, y0 + k, PAL["hair_shd"])
            c.p(x0 + 21, y0 + k, PAL["hair_shd"])
        elif k == 5:
            c.p(x0 + 10, y0 + k, PAL["hair_shd"])
            c.p(x0 + 13, y0 + k, PAL["hair_shd"])
            c.p(x0 + 18, y0 + k, PAL["hair_shd"])
            c.p(x0 + 21, y0 + k, PAL["hair_shd"])
        elif k == 6:
            c.p(x0 + 10, y0 + k, PAL["hair_shd"])
            c.p(x0 + 13, y0 + k, PAL["hair_shd"])
            c.p(x0 + 17, y0 + k, PAL["hair_shd"])
            c.p(x0 + 20, y0 + k, PAL["hair_shd"])
            c.p(x0 + 21, y0 + k, PAL["hair_deep"])
        c.p(x0 + 22, y0 + k, PAL["out_hair"])

    # Row y0+7..8: ears peeking + lower layered locks
    for k in (7, 8):
        c.p(x0 + 8, y0 + k, PAL["out_skin"])
        c.p(x0 + 9, y0 + k, PAL["skin_mid"] if k == 7 else PAL["skin_shd"])
        c.p(x0 + 10, y0 + k, PAL["out_hair"])
        c.hline(x0 + 11, x0 + 20, y0 + k, PAL["hair_mid"] if k == 7 else PAL["hair_shd"])
        if k == 7:
            c.p(x0 + 11, y0 + k, PAL["hair_shd"])
            c.p(x0 + 14, y0 + k, PAL["hair_shd"])
            c.p(x0 + 17, y0 + k, PAL["hair_shd"])
            c.p(x0 + 20, y0 + k, PAL["hair_shd"])
        else:
            c.hline(x0 + 12, x0 + 13, y0 + k, PAL["hair_mid"])
            c.hline(x0 + 16, x0 + 17, y0 + k, PAL["hair_mid"])
            c.p(x0 + 14, y0 + k, PAL["hair_deep"])
            c.p(x0 + 18, y0 + k, PAL["hair_deep"])
            c.p(x0 + 20, y0 + k, PAL["hair_deep"])
        c.p(x0 + 21, y0 + k, PAL["out_hair"])
        c.p(x0 + 22, y0 + k, PAL["skin_shd"])
        c.p(x0 + 23, y0 + k, PAL["out_skin"])

    # Row y0+9: tapered nape locks
    c.p(x0 + 9, y0 + 9, PAL["out_hair"])
    c.p(x0 + 10, y0 + 9, PAL["hair_deep"])
    c.hline(x0 + 11, x0 + 20, y0 + 9, PAL["hair_shd"])
    c.p(x0 + 14, y0 + 9, PAL["hair_deep"])
    c.p(x0 + 18, y0 + 9, PAL["hair_deep"])
    c.p(x0 + 20, y0 + 9, PAL["hair_deep"])
    c.p(x0 + 21, y0 + 9, PAL["out_hair"])

    # Row y0+10: feathered hair tips
    c.p(x0 + 10, y0 + 10, PAL["out_hair"])
    c.hline(x0 + 11, x0 + 19, y0 + 10, PAL["hair_deep"])
    c.hline(x0 + 12, x0 + 13, y0 + 10, PAL["hair_shd"])
    c.hline(x0 + 16, x0 + 17, y0 + 10, PAL["hair_shd"])
    c.p(x0 + 20, y0 + 10, PAL["out_hair"])

    # Row y0+11: clean bottom hair edge resting on collar
    c.hline(x0 + 11, x0 + 19, y0 + 11, PAL["out_hair"])
    c.p(x0 + 15, y0 + 11, PAL["hair_deep"])


def draw_head_left(c, dx=0, dy=0, hair_bounce=0):
    """Left-facing profile head."""
    x0 = dx
    y0 = 4 + dy

    # Crown
    c.hline(x0 + 12, x0 + 19, y0, PAL["out_hair"])
    c.hline(x0 + 15 + hair_bounce, x0 + 16 + hair_bounce, y0 - 1, PAL["out_hair"])
    c.p(x0 + 15 + hair_bounce, y0, PAL["hair_mid"])

    # Row y0+1
    c.hline(x0 + 10, x0 + 11, y0 + 1, PAL["out_hair"])
    c.hline(x0 + 12, x0 + 19, y0 + 1, PAL["hair_mid"])
    c.hline(x0 + 13, x0 + 17, y0 + 1, PAL["hair_hi"])
    c.hline(x0 + 20, x0 + 21, y0 + 1, PAL["out_hair"])

    # Row y0+2
    c.p(x0 + 9, y0 + 2, PAL["out_hair"])
    c.p(x0 + 10, y0 + 2, PAL["hair_mid"])
    c.hline(x0 + 11, x0 + 19, y0 + 2, PAL["hair_hi"])
    c.p(x0 + 20, y0 + 2, PAL["hair_mid"])
    c.p(x0 + 21, y0 + 2, PAL["hair_shd"])
    c.p(x0 + 22, y0 + 2, PAL["out_hair"])

    # Row y0+3: swept bangs on left
    c.p(x0 + 8, y0 + 3, PAL["out_hair"])
    c.hline(x0 + 9, x0 + 20, y0 + 3, PAL["hair_mid"])
    c.hline(x0 + 11, x0 + 15, y0 + 3, PAL["hair_hi"])
    c.p(x0 + 21, y0 + 3, PAL["hair_shd"])
    c.p(x0 + 22, y0 + 3, PAL["out_hair"])

    # Row y0+4
    c.p(x0 + 8, y0 + 4, PAL["out_hair"])
    c.p(x0 + 9, y0 + 4, PAL["hair_shd"])
    c.hline(x0 + 10, x0 + 13, y0 + 4, PAL["hair_mid"])
    c.p(x0 + 14, y0 + 4, PAL["hair_shd"])
    c.hline(x0 + 15, x0 + 20, y0 + 4, PAL["hair_mid"])
    c.p(x0 + 18, y0 + 4, PAL["hair_shd"])
    c.p(x0 + 21, y0 + 4, PAL["hair_deep"])
    c.p(x0 + 22, y0 + 4, PAL["out_hair"])

    # Row y0+5: forehead + swept back hair
    c.p(x0 + 9, y0 + 5, PAL["out_hair"])
    c.p(x0 + 10, y0 + 5, PAL["hair_shd"])
    c.hline(x0 + 11, x0 + 14, y0 + 5, PAL["skin_hi"])
    c.p(x0 + 15, y0 + 5, PAL["hair_shd"])
    c.hline(x0 + 16, x0 + 20, y0 + 5, PAL["hair_mid"])
    c.p(x0 + 19, y0 + 5, PAL["hair_shd"])
    c.p(x0 + 21, y0 + 5, PAL["hair_deep"])
    c.p(x0 + 22, y0 + 5, PAL["out_hair"])

    # Row y0+6: brow + sideburn + back hair
    c.p(x0 + 10, y0 + 6, PAL["out_skin"])
    c.p(x0 + 11, y0 + 6, PAL["skin_hi"])
    c.hline(x0 + 12, x0 + 13, y0 + 6, PAL["skin_shd"])
    c.p(x0 + 14, y0 + 6, PAL["skin_hi"])
    c.p(x0 + 15, y0 + 6, PAL["hair_deep"])
    c.hline(x0 + 16, x0 + 19, y0 + 6, PAL["hair_mid"])
    c.p(x0 + 20, y0 + 6, PAL["hair_shd"])
    c.p(x0 + 21, y0 + 6, PAL["hair_deep"])
    c.p(x0 + 22, y0 + 6, PAL["out_hair"])

    # Row y0+7: upper eye + ear + back hair
    c.p(x0 + 10, y0 + 7, PAL["out_skin"])
    c.p(x0 + 11, y0 + 7, PAL["skin_hi"])
    c.p(x0 + 12, y0 + 7, PAL["eye_dark"])
    c.p(x0 + 13, y0 + 7, PAL["eye_white"])
    c.p(x0 + 14, y0 + 7, PAL["skin_mid"])
    c.p(x0 + 15, y0 + 7, PAL["hair_deep"])
    c.p(x0 + 16, y0 + 7, PAL["skin_hi"])
    c.p(x0 + 17, y0 + 7, PAL["skin_shd"])
    c.hline(x0 + 18, x0 + 20, y0 + 7, PAL["hair_shd"])
    c.p(x0 + 21, y0 + 7, PAL["hair_deep"])
    c.p(x0 + 22, y0 + 7, PAL["out_hair"])

    # Row y0+8: profile nose + lower eye + ear
    c.p(x0 + 9, y0 + 8, PAL["out_skin"])
    c.p(x0 + 10, y0 + 8, PAL["skin_hi"])
    c.p(x0 + 11, y0 + 8, PAL["skin_mid"])
    c.p(x0 + 12, y0 + 8, PAL["eye_dark"])
    c.p(x0 + 13, y0 + 8, PAL["eye_iris"])
    c.p(x0 + 14, y0 + 8, PAL["skin_mid"])
    c.p(x0 + 15, y0 + 8, PAL["skin_shd"])
    c.p(x0 + 16, y0 + 8, PAL["skin_mid"])
    c.p(x0 + 17, y0 + 8, PAL["out_hair"])
    c.hline(x0 + 18, x0 + 20, y0 + 8, PAL["hair_shd"])
    c.p(x0 + 21, y0 + 8, PAL["out_hair"])

    # Row y0+9: cheek + nape hair
    c.p(x0 + 10, y0 + 9, PAL["out_skin"])
    c.p(x0 + 11, y0 + 9, PAL["skin_mid"])
    c.p(x0 + 12, y0 + 9, PAL["blush"])
    c.hline(x0 + 13, x0 + 15, y0 + 9, PAL["skin_mid"])
    c.p(x0 + 16, y0 + 9, PAL["skin_shd"])
    c.p(x0 + 17, y0 + 9, PAL["out_hair"])
    c.hline(x0 + 18, x0 + 20, y0 + 9, PAL["hair_deep"])
    c.p(x0 + 21, y0 + 9, PAL["out_hair"])

    # Row y0+10: chin + nape tuft
    c.p(x0 + 11, y0 + 10, PAL["out_skin"])
    c.hline(x0 + 12, x0 + 15, y0 + 10, PAL["skin_mid"])
    c.p(x0 + 16, y0 + 10, PAL["skin_shd"])
    c.p(x0 + 17, y0 + 10, PAL["out_hair"])
    c.hline(x0 + 18, x0 + 19, y0 + 10, PAL["hair_deep"])
    c.p(x0 + 20, y0 + 10, PAL["out_hair"])

    # Row y0+11: jawline smoothly meeting neck
    c.p(x0 + 12, y0 + 11, PAL["out_skin"])
    c.hline(x0 + 13, x0 + 16, y0 + 11, PAL["skin_shd"])
    c.p(x0 + 17, y0 + 11, PAL["out_skin"])
    c.p(x0 + 18, y0 + 11, PAL["out_hair"])


# =============================================================================
# LEGS & BOOTS RENDERERS (Walk 0..3 + Combat "windup" / "lunge" / "follow")
# =============================================================================

def draw_legs_down(c, stance, dx=0, dy=0):
    x0 = dx
    if stance == 0:
        for lx in (12, 17):
            c.vline(x0 + lx - 1, 23, 29, PAL["out_dark"])
            c.vline(x0 + lx + 3, 23, 29, PAL["out_dark"])
            c.rect(x0 + lx, 23, x0 + lx + 2, 26, PAL["pant_mid"])
            c.vline(x0 + lx + 1, 23, 25, PAL["pant_hi"])
            c.vline(x0 + lx + 2, 23, 26, PAL["pant_shd"])
            c.rect(x0 + lx, 27, x0 + lx + 2, 28, PAL["boot_mid"])
            c.hline(x0 + lx, x0 + lx + 1, 27, PAL["boot_hi"])
            c.hline(x0 + lx, x0 + lx + 2, 29, PAL["boot_shd"])
            c.hline(x0 + lx - 1, x0 + lx + 3, 30, PAL["out_boot"])
    elif stance == 2:
        for i, lx in enumerate((12, 17)):
            y_end = 29 if i == 0 else 28
            c.vline(x0 + lx - 1, 23, y_end, PAL["out_dark"])
            c.vline(x0 + lx + 3, 23, y_end, PAL["out_dark"])
            c.rect(x0 + lx, 23, x0 + lx + 2, 25, PAL["pant_mid"])
            c.p(x0 + lx + 1, 24, PAL["pant_hi"])
            c.rect(x0 + lx, 26, x0 + lx + 2, y_end - 1, PAL["boot_mid"])
            c.hline(x0 + lx, x0 + lx + 1, 27 if i == 0 else 26, PAL["boot_hi"])
            c.hline(x0 + lx, x0 + lx + 2, y_end, PAL["boot_shd"])
            c.hline(x0 + lx - 1, x0 + lx + 3, y_end + 1, PAL["out_boot"])
    elif stance == 1:
        c.vline(x0 + 16, 22, 26, PAL["out_dark"])
        c.vline(x0 + 20, 22, 26, PAL["out_dark"])
        c.rect(x0 + 17, 22, x0 + 19, 24, PAL["pant_shd"])
        c.rect(x0 + 17, 25, x0 + 19, 26, PAL["boot_shd"])
        c.hline(x0 + 17, x0 + 19, 27, PAL["out_boot"])

        c.vline(x0 + 11, 22, 29, PAL["out_dark"])
        c.vline(x0 + 15, 22, 29, PAL["out_dark"])
        c.rect(x0 + 12, 22, x0 + 14, 25, PAL["pant_mid"])
        c.vline(x0 + 13, 22, 25, PAL["pant_hi"])
        c.rect(x0 + 12, 26, x0 + 14, 28, PAL["boot_mid"])
        c.hline(x0 + 12, x0 + 13, 27, PAL["boot_hi"])
        c.hline(x0 + 12, x0 + 14, 29, PAL["boot_shd"])
        c.hline(x0 + 11, x0 + 15, 30, PAL["out_boot"])
    elif stance == 3:
        c.vline(x0 + 11, 22, 26, PAL["out_dark"])
        c.vline(x0 + 15, 22, 26, PAL["out_dark"])
        c.rect(x0 + 12, 22, x0 + 14, 24, PAL["pant_shd"])
        c.rect(x0 + 12, 25, x0 + 14, 26, PAL["boot_shd"])
        c.hline(x0 + 12, x0 + 14, 27, PAL["out_boot"])

        c.vline(x0 + 16, 22, 29, PAL["out_dark"])
        c.vline(x0 + 20, 22, 29, PAL["out_dark"])
        c.rect(x0 + 17, 22, x0 + 19, 25, PAL["pant_mid"])
        c.vline(x0 + 18, 22, 25, PAL["pant_hi"])
        c.rect(x0 + 17, 26, x0 + 19, 28, PAL["boot_mid"])
        c.hline(x0 + 18, x0 + 19, 27, PAL["boot_hi"])
        c.hline(x0 + 17, x0 + 19, 29, PAL["boot_shd"])
        c.hline(x0 + 16, x0 + 20, 30, PAL["out_boot"])
    elif stance == "windup":
        # Braced back slightly, legs planted wide (viewer-left back, viewer-right braced)
        for i, lx in enumerate((11, 18)):
            yb = 28 if i == 0 else 29
            c.vline(x0 + lx - 1, 22, yb, PAL["out_dark"])
            c.vline(x0 + lx + 3, 22, yb, PAL["out_dark"])
            c.rect(x0 + lx, 22, x0 + lx + 2, 25, PAL["pant_shd"] if i == 0 else PAL["pant_mid"])
            if i == 1:
                c.vline(x0 + lx + 1, 22, 25, PAL["pant_hi"])
            c.rect(x0 + lx, 26, x0 + lx + 2, yb - 1, PAL["boot_mid"])
            c.hline(x0 + lx, x0 + lx + 1, 26, PAL["boot_hi"])
            c.hline(x0 + lx, x0 + lx + 2, yb, PAL["boot_shd"])
            c.hline(x0 + lx - 1, x0 + lx + 3, yb + 1, PAL["out_boot"])
    elif stance in ("lunge", "follow"):
        # Wide combat lunge planted forward-down; front leg anchored to y=30
        # Back leg (viewer-left, braced higher at y=28)
        c.vline(x0 + 10, 23, 27, PAL["out_dark"])
        c.vline(x0 + 14, 23, 27, PAL["out_dark"])
        c.rect(x0 + 11, 23, x0 + 13, 25, PAL["pant_shd"])
        c.rect(x0 + 11, 26, x0 + 13, 27, PAL["boot_shd"])
        c.hline(x0 + 10, x0 + 14, 28, PAL["out_boot"])
        # Lead leg (viewer-right, wide forward planted at y=30)
        c.vline(x0 + 17, 23, 29, PAL["out_dark"])
        c.vline(x0 + 21, 23, 29, PAL["out_dark"])
        c.rect(x0 + 18, 23, x0 + 20, 26, PAL["pant_mid"])
        c.vline(x0 + 19, 23, 26, PAL["pant_hi"])
        c.rect(x0 + 18, 27, x0 + 20, 28, PAL["boot_mid"])
        c.hline(x0 + 18, x0 + 19, 27, PAL["boot_hi"])
        c.hline(x0 + 18, x0 + 20, 29, PAL["boot_shd"])
        c.hline(x0 + 17, x0 + 21, 30, PAL["out_boot"])


def draw_legs_up(c, stance, dx=0, dy=0):
    x0 = dx
    if stance in (0, 2):
        for i, lx in enumerate((12, 17)):
            y_end = 28 if (stance == 2 and i == 0) else 29
            c.vline(x0 + lx - 1, 23, y_end, PAL["out_dark"])
            c.vline(x0 + lx + 3, 23, y_end, PAL["out_dark"])
            c.rect(x0 + lx, 23, x0 + lx + 2, 26, PAL["pant_shd"])
            c.vline(x0 + lx + 1, 23, 25, PAL["pant_mid"])
            c.rect(x0 + lx, 27, x0 + lx + 2, y_end - 1, PAL["boot_mid"])
            c.hline(x0 + lx, x0 + lx + 2, y_end, PAL["boot_shd"])
            c.hline(x0 + lx - 1, x0 + lx + 3, y_end + 1, PAL["out_boot"])
    elif stance == 1:
        c.vline(x0 + 11, 22, 26, PAL["out_dark"])
        c.vline(x0 + 15, 22, 26, PAL["out_dark"])
        c.rect(x0 + 12, 22, x0 + 14, 24, PAL["pant_shd"])
        c.rect(x0 + 12, 25, x0 + 14, 26, PAL["boot_shd"])
        c.hline(x0 + 12, x0 + 14, 27, PAL["out_boot"])

        c.vline(x0 + 16, 22, 29, PAL["out_dark"])
        c.vline(x0 + 20, 22, 29, PAL["out_dark"])
        c.rect(x0 + 17, 22, x0 + 19, 25, PAL["pant_mid"])
        c.rect(x0 + 17, 26, x0 + 19, 27, PAL["boot_mid"])
        c.rect(x0 + 17, 28, x0 + 19, 29, PAL["sole"])
        c.p(x0 + 18, 28, PAL["boot_shd"])
        c.hline(x0 + 16, x0 + 20, 30, PAL["out_boot"])
    elif stance == 3:
        c.vline(x0 + 16, 22, 26, PAL["out_dark"])
        c.vline(x0 + 20, 22, 26, PAL["out_dark"])
        c.rect(x0 + 17, 22, x0 + 19, 24, PAL["pant_shd"])
        c.rect(x0 + 17, 25, x0 + 19, 26, PAL["boot_shd"])
        c.hline(x0 + 17, x0 + 19, 27, PAL["out_boot"])

        c.vline(x0 + 11, 22, 29, PAL["out_dark"])
        c.vline(x0 + 15, 22, 29, PAL["out_dark"])
        c.rect(x0 + 12, 22, x0 + 14, 25, PAL["pant_mid"])
        c.rect(x0 + 12, 26, x0 + 14, 27, PAL["boot_mid"])
        c.rect(x0 + 12, 28, x0 + 14, 29, PAL["sole"])
        c.p(x0 + 13, 28, PAL["boot_shd"])
        c.hline(x0 + 11, x0 + 15, 30, PAL["out_boot"])
    elif stance == "windup":
        # Wide braced back stance
        for i, lx in enumerate((11, 18)):
            y_end = 29 if i == 1 else 28
            c.vline(x0 + lx - 1, 22, y_end, PAL["out_dark"])
            c.vline(x0 + lx + 3, 22, y_end, PAL["out_dark"])
            c.rect(x0 + lx, 22, x0 + lx + 2, 25, PAL["pant_shd"])
            c.rect(x0 + lx, 26, x0 + lx + 2, y_end - 1, PAL["boot_mid"])
            c.hline(x0 + lx, x0 + lx + 2, y_end, PAL["boot_shd"])
            c.hline(x0 + lx - 1, x0 + lx + 3, y_end + 1, PAL["out_boot"])
    elif stance in ("lunge", "follow"):
        # Left foot stepping forward-up (shortened), right foot trailing showing sole at y=29..30
        c.vline(x0 + 10, 21, 26, PAL["out_dark"])
        c.vline(x0 + 14, 21, 26, PAL["out_dark"])
        c.rect(x0 + 11, 21, x0 + 13, 24, PAL["pant_shd"])
        c.rect(x0 + 11, 25, x0 + 13, 26, PAL["boot_shd"])
        c.hline(x0 + 10, x0 + 14, 27, PAL["out_boot"])

        c.vline(x0 + 17, 21, 29, PAL["out_dark"])
        c.vline(x0 + 21, 21, 29, PAL["out_dark"])
        c.rect(x0 + 18, 21, x0 + 20, 25, PAL["pant_mid"])
        c.rect(x0 + 18, 26, x0 + 20, 27, PAL["boot_mid"])
        c.rect(x0 + 18, 28, x0 + 20, 29, PAL["sole"])
        c.p(x0 + 19, 28, PAL["boot_shd"])
        c.hline(x0 + 17, x0 + 21, 30, PAL["out_boot"])


def draw_legs_left(c, stance, dx=0, dy=0):
    x0 = dx
    if stance == 0:
        c.vline(x0 + 13, 23, 26, PAL["out_dark"])
        c.vline(x0 + 19, 23, 29, PAL["out_dark"])
        c.rect(x0 + 14, 23, x0 + 18, 26, PAL["pant_mid"])
        c.vline(x0 + 14, 23, 26, PAL["pant_hi"])
        c.vline(x0 + 18, 23, 26, PAL["pant_shd"])
        c.p(x0 + 12, 27, PAL["out_boot"])
        c.vline(x0 + 11, 28, 29, PAL["out_boot"])
        c.rect(x0 + 13, 27, x0 + 18, 28, PAL["boot_mid"])
        c.hline(x0 + 12, x0 + 15, 28, PAL["boot_hi"])
        c.hline(x0 + 12, x0 + 18, 29, PAL["boot_shd"])
        c.hline(x0 + 12, x0 + 19, 30, PAL["out_boot"])
    elif stance == 2:
        c.vline(x0 + 13, 23, 26, PAL["out_dark"])
        c.vline(x0 + 19, 23, 27, PAL["out_dark"])
        c.rect(x0 + 14, 23, x0 + 18, 26, PAL["pant_mid"])
        c.vline(x0 + 15, 23, 26, PAL["pant_hi"])
        c.p(x0 + 19, 26, PAL["boot_shd"])
        c.p(x0 + 20, 26, PAL["out_boot"])
        c.p(x0 + 19, 27, PAL["boot_shd"])
        c.p(x0 + 20, 27, PAL["out_boot"])
        c.p(x0 + 19, 28, PAL["out_boot"])
        c.p(x0 + 12, 27, PAL["out_boot"])
        c.vline(x0 + 11, 28, 29, PAL["out_boot"])
        c.rect(x0 + 13, 27, x0 + 18, 28, PAL["boot_mid"])
        c.hline(x0 + 12, x0 + 14, 28, PAL["boot_hi"])
        c.hline(x0 + 12, x0 + 18, 29, PAL["boot_shd"])
        c.hline(x0 + 12, x0 + 18, 30, PAL["out_boot"])
    elif stance == 1:
        c.vline(x0 + 11, 23, 25, PAL["out_dark"])
        c.rect(x0 + 12, 22, x0 + 15, 25, PAL["pant_shd"])
        c.p(x0 + 10, 26, PAL["out_boot"])
        c.p(x0 + 9, 26, PAL["out_boot"])
        c.vline(x0 + 8, 27, 28, PAL["out_boot"])
        c.rect(x0 + 10, 26, x0 + 14, 28, PAL["boot_shd"])
        c.hline(x0 + 9, x0 + 11, 27, PAL["boot_mid"])
        c.hline(x0 + 9, x0 + 14, 29, PAL["out_boot"])
        c.p(x0 + 15, 27, PAL["out_boot"])
        c.p(x0 + 15, 28, PAL["out_boot"])

        c.vline(x0 + 15, 23, 26, PAL["out_dark"])
        c.rect(x0 + 16, 22, x0 + 19, 25, PAL["pant_mid"])
        c.vline(x0 + 16, 23, 25, PAL["pant_hi"])
        c.p(x0 + 20, 23, PAL["out_dark"])
        c.p(x0 + 20, 24, PAL["out_dark"])
        c.rect(x0 + 17, 25, x0 + 20, 28, PAL["boot_mid"])
        c.hline(x0 + 17, x0 + 18, 26, PAL["boot_hi"])
        c.p(x0 + 16, 27, PAL["out_boot"])
        c.p(x0 + 16, 28, PAL["boot_mid"])
        c.p(x0 + 15, 28, PAL["out_boot"])
        c.vline(x0 + 21, 25, 28, PAL["sole"])
        c.vline(x0 + 22, 25, 28, PAL["out_boot"])
        c.p(x0 + 20, 24, PAL["out_boot"])
        c.p(x0 + 21, 24, PAL["out_boot"])
        c.hline(x0 + 16, x0 + 21, 29, PAL["out_boot"])
    elif stance == 3:
        c.rect(x0 + 16, 22, x0 + 19, 25, PAL["pant_shd"])
        c.rect(x0 + 17, 25, x0 + 20, 28, PAL["boot_shd"])
        c.vline(x0 + 21, 25, 28, PAL["out_boot"])
        c.hline(x0 + 17, x0 + 20, 29, PAL["out_boot"])

        c.vline(x0 + 12, 23, 25, PAL["out_dark"])
        c.vline(x0 + 16, 23, 28, PAL["out_dark"])
        c.rect(x0 + 13, 22, x0 + 15, 25, PAL["pant_mid"])
        c.vline(x0 + 13, 23, 25, PAL["pant_hi"])
        c.p(x0 + 11, 26, PAL["out_boot"])
        c.p(x0 + 10, 26, PAL["out_boot"])
        c.vline(x0 + 9, 27, 28, PAL["out_boot"])
        c.rect(x0 + 11, 26, x0 + 15, 28, PAL["boot_mid"])
        c.hline(x0 + 10, x0 + 13, 27, PAL["boot_hi"])
        c.hline(x0 + 10, x0 + 15, 28, PAL["boot_mid"])
        c.hline(x0 + 10, x0 + 15, 29, PAL["boot_shd"])
        c.hline(x0 + 10, x0 + 15, 30, PAL["out_boot"])
    elif stance == "windup":
        # Coiled back-right: planted near leg back, far leg ready forward-left
        c.vline(x0 + 10, 23, 26, PAL["out_dark"])
        c.rect(x0 + 11, 23, x0 + 14, 26, PAL["pant_shd"])
        c.p(x0 + 9, 27, PAL["out_boot"])
        c.rect(x0 + 10, 27, x0 + 14, 28, PAL["boot_shd"])
        c.hline(x0 + 10, x0 + 14, 29, PAL["out_boot"])

        c.vline(x0 + 15, 23, 26, PAL["out_dark"])
        c.vline(x0 + 20, 23, 29, PAL["out_dark"])
        c.rect(x0 + 16, 23, x0 + 19, 26, PAL["pant_mid"])
        c.vline(x0 + 16, 23, 26, PAL["pant_hi"])
        c.rect(x0 + 15, 27, x0 + 19, 28, PAL["boot_mid"])
        c.hline(x0 + 15, x0 + 17, 27, PAL["boot_hi"])
        c.hline(x0 + 15, x0 + 19, 29, PAL["boot_shd"])
        c.hline(x0 + 14, x0 + 20, 30, PAL["out_boot"])
    elif stance in ("lunge", "follow"):
        # Dynamic wide forward-left lunge stride (anchored at y=30)
        # Back leg (near leg anchored back-right)
        c.vline(x0 + 16, 23, 26, PAL["out_dark"])
        c.rect(x0 + 17, 22, x0 + 20, 25, PAL["pant_shd"])
        c.rect(x0 + 18, 25, x0 + 21, 28, PAL["boot_shd"])
        c.vline(x0 + 22, 25, 28, PAL["out_boot"])
        c.hline(x0 + 18, x0 + 21, 29, PAL["out_boot"])

        # Lead leg (far/front planted forward-left, anchored at y=30)
        c.vline(x0 + 10, 23, 26, PAL["out_dark"])
        c.vline(x0 + 15, 23, 28, PAL["out_dark"])
        c.rect(x0 + 11, 22, x0 + 14, 26, PAL["pant_mid"])
        c.vline(x0 + 11, 23, 25, PAL["pant_hi"])
        c.p(x0 + 9, 27, PAL["out_boot"])
        c.vline(x0 + 8, 28, 29, PAL["out_boot"])
        c.rect(x0 + 9, 27, x0 + 14, 28, PAL["boot_mid"])
        c.hline(x0 + 9, x0 + 12, 27, PAL["boot_hi"])
        c.hline(x0 + 9, x0 + 14, 29, PAL["boot_shd"])
        c.hline(x0 + 9, x0 + 14, 30, PAL["out_boot"])


# =============================================================================
# TORSO RENDERERS
# =============================================================================

def draw_torso_down(c, dx=0, dy=0, hip_shift=0):
    x0 = dx
    yt = 15 + dy

    # Sloped shoulder outline
    c.hline(x0 + 9, x0 + 22, yt + 1, PAL["out_cloth"])
    c.hline(x0 + 11, x0 + 20, yt, PAL["out_cloth"])
    c.p(x0 + 8, yt + 2, PAL["out_cloth"])
    c.p(x0 + 23, yt + 2, PAL["out_cloth"])

    # Main tunic body
    c.rect(x0 + 11, yt + 1, x0 + 20, yt + 7, PAL["tunic_mid"])
    c.rect(x0 + 12, yt + 1, x0 + 15, yt + 5, PAL["tunic_hi"])
    c.vline(x0 + 20, yt + 1, yt + 7, PAL["tunic_shd"])
    c.vline(x0 + 10, yt + 4, yt + 7, PAL["out_cloth"])
    c.vline(x0 + 21, yt + 4, yt + 7, PAL["out_cloth"])

    # Cream V-collar
    c.p(x0 + 13, yt + 1, PAL["cream_hi"])
    c.hline(x0 + 14, x0 + 17, yt + 1, PAL["skin_mid"])
    c.p(x0 + 18, yt + 1, PAL["cream_shd"])
    c.hline(x0 + 14, x0 + 16, yt + 2, PAL["cream_hi"])
    c.p(x0 + 17, yt + 2, PAL["cream_shd"])
    c.hline(x0 + 15, x0 + 16, yt + 3, PAL["cream_shd"])

    # Belt & Brass Buckle
    c.hline(x0 + 11, x0 + 20, yt + 6, PAL["belt_mid"])
    c.p(x0 + 11, yt + 6, PAL["belt_shd"])
    c.p(x0 + 20, yt + 6, PAL["belt_shd"])
    c.p(x0 + 15 + hip_shift, yt + 6, PAL["gold_hi"])
    c.p(x0 + 16 + hip_shift, yt + 6, PAL["gold_shd"])

    # Tunic skirt hem
    c.hline(x0 + 11, x0 + 20, yt + 7, PAL["tunic_shd"])
    c.hline(x0 + 12, x0 + 14, yt + 7, PAL["tunic_mid"])
    c.hline(x0 + 17, x0 + 19, yt + 7, PAL["tunic_mid"])
    c.hline(x0 + 11, x0 + 20, yt + 8, PAL["out_cloth"])


def draw_torso_up(c, dx=0, dy=0):
    x0 = dx
    yt = 15 + dy

    c.hline(x0 + 9, x0 + 22, yt + 1, PAL["out_cloth"])
    c.hline(x0 + 11, x0 + 20, yt, PAL["out_cloth"])
    c.rect(x0 + 11, yt + 1, x0 + 20, yt + 7, PAL["tunic_mid"])
    c.rect(x0 + 12, yt + 1, x0 + 15, yt + 4, PAL["tunic_hi"])
    c.vline(x0 + 16, yt + 2, yt + 5, PAL["tunic_shd"])
    c.vline(x0 + 20, yt + 1, yt + 7, PAL["tunic_shd"])
    c.vline(x0 + 10, yt + 4, yt + 7, PAL["out_cloth"])
    c.vline(x0 + 21, yt + 4, yt + 7, PAL["out_cloth"])

    # Back collar band
    c.hline(x0 + 12, x0 + 19, yt + 1, PAL["cream_shd"])
    c.hline(x0 + 13, x0 + 16, yt + 1, PAL["cream_hi"])

    # Belt & hem
    c.hline(x0 + 11, x0 + 20, yt + 6, PAL["belt_mid"])
    c.p(x0 + 11, yt + 6, PAL["belt_shd"])
    c.p(x0 + 20, yt + 6, PAL["belt_shd"])
    c.hline(x0 + 11, x0 + 20, yt + 7, PAL["tunic_shd"])
    c.hline(x0 + 11, x0 + 20, yt + 8, PAL["out_cloth"])


def draw_up_right_shoulder_raised(c, dx=0, dy=0):
    """Draw the viewer-right shoulder cap raised up behind the head during overhead Up attacks."""
    x0 = dx
    yt = 15 + dy
    c.p(x0 + 22, yt + 1, PAL["out_cloth"])
    c.p(x0 + 23, yt + 1, PAL["out_cloth"])
    c.p(x0 + 21, yt + 2, PAL["tunic_mid"])
    c.p(x0 + 22, yt + 2, PAL["tunic_shd"])
    c.p(x0 + 23, yt + 2, PAL["out_cloth"])
    c.p(x0 + 21, yt + 3, PAL["tunic_shd"])
    c.p(x0 + 22, yt + 3, PAL["out_cloth"])


def draw_torso_left(c, dx=0, dy=0):
    x0 = dx
    yt = 15 + dy

    c.hline(x0 + 12, x0 + 19, yt, PAL["out_cloth"])
    c.vline(x0 + 12, yt + 1, yt + 7, PAL["out_cloth"])
    c.vline(x0 + 19, yt + 1, yt + 7, PAL["out_cloth"])
    c.rect(x0 + 13, yt + 1, x0 + 18, yt + 7, PAL["tunic_mid"])
    c.vline(x0 + 13, yt + 1, yt + 5, PAL["tunic_hi"])
    c.vline(x0 + 14, yt + 1, yt + 4, PAL["tunic_hi"])
    c.vline(x0 + 18, yt + 1, yt + 7, PAL["tunic_shd"])

    # Profile cream collar hint
    c.p(x0 + 13, yt + 1, PAL["cream_hi"])
    c.p(x0 + 14, yt + 1, PAL["skin_mid"])
    c.p(x0 + 13, yt + 2, PAL["cream_shd"])

    # Belt & brass buckle on left waist
    c.hline(x0 + 13, x0 + 18, yt + 6, PAL["belt_mid"])
    c.p(x0 + 18, yt + 6, PAL["belt_shd"])
    c.p(x0 + 12, yt + 6, PAL["gold_shd"])
    c.p(x0 + 13, yt + 6, PAL["gold_hi"])

    # Tunic skirt hem
    c.hline(x0 + 13, x0 + 18, yt + 7, PAL["tunic_shd"])
    c.hline(x0 + 13, x0 + 15, yt + 7, PAL["tunic_mid"])
    c.hline(x0 + 12, x0 + 19, yt + 8, PAL["out_cloth"])


# =============================================================================
# ARM RENDERERS (Standard Idle/Walk + Flexible Attack Arm-to-Hand)
# =============================================================================

def draw_down_viewer_left_arm(c, dx=0, dy=0, swing=0):
    """Character's RIGHT arm in Front (Down) view (viewer-left, x=8..9)."""
    x0 = dx
    yt = 15 + dy
    ly_hand = yt + 6 + swing
    c.vline(x0 + 7, yt + 2, ly_hand, PAL["out_cloth"])
    sleeve_l = PAL["tunic_hi"] if swing >= 0 else PAL["tunic_shd"]
    c.rect(x0 + 8, yt + 2, x0 + 9, ly_hand - 2, sleeve_l)
    c.p(x0 + 10, yt + 2, PAL["tunic_hi"] if swing >= 0 else PAL["tunic_mid"])
    c.p(x0 + 10, yt + 3, PAL["tunic_shd"])
    c.hline(x0 + 8, x0 + 9, ly_hand - 2, PAL["cream_hi"] if swing >= 0 else PAL["cream_shd"])
    hand_l = PAL["skin_hi"] if swing > 0 else (PAL["skin_mid"] if swing == 0 else PAL["skin_shd"])
    c.rect(x0 + 8, ly_hand - 1, x0 + 9, ly_hand, hand_l)
    c.vline(x0 + 7, ly_hand - 1, ly_hand, PAL["out_skin"])
    c.vline(x0 + 10, ly_hand - 1, ly_hand, PAL["out_skin"])
    c.hline(x0 + 8, x0 + 9, ly_hand + 1, PAL["out_skin"])
    return (x0 + 8, ly_hand)


def draw_down_viewer_right_arm(c, dx=0, dy=0, swing=0):
    """Character's LEFT arm in Front (Down) view (viewer-right, x=22..23)."""
    x0 = dx
    yt = 15 + dy
    ry_hand = yt + 6 + swing
    c.vline(x0 + 24, yt + 2, ry_hand, PAL["out_cloth"])
    sleeve_r = PAL["tunic_hi"] if swing > 0 else (PAL["tunic_mid"] if swing == 0 else PAL["tunic_far"])
    c.rect(x0 + 22, yt + 2, x0 + 23, ry_hand - 2, sleeve_r)
    c.p(x0 + 21, yt + 2, PAL["tunic_mid"] if swing >= 0 else PAL["tunic_shd"])
    c.p(x0 + 21, yt + 3, PAL["tunic_shd"])
    c.hline(x0 + 22, x0 + 23, ry_hand - 2, PAL["cream_hi"] if swing >= 0 else PAL["cream_shd"])
    hand_r = PAL["skin_hi"] if swing > 0 else (PAL["skin_mid"] if swing == 0 else PAL["skin_shd"])
    c.rect(x0 + 22, ry_hand - 1, x0 + 23, ry_hand, hand_r)
    c.vline(x0 + 21, ry_hand - 1, ry_hand, PAL["out_skin"])
    c.vline(x0 + 24, ry_hand - 1, ry_hand, PAL["out_skin"])
    c.hline(x0 + 22, x0 + 23, ry_hand + 1, PAL["out_skin"])
    return (x0 + 22, ry_hand)


def draw_up_viewer_left_arm(c, dx=0, dy=0, swing=0):
    """Character's LEFT arm in Back (Up) view (viewer-left, x=8..9)."""
    x0 = dx
    yt = 15 + dy
    ly_hand = yt + 6 + swing
    c.vline(x0 + 7, yt + 2, ly_hand, PAL["out_cloth"])
    c.rect(x0 + 8, yt + 2, x0 + 9, ly_hand - 2, PAL["tunic_mid"] if swing >= 0 else PAL["tunic_shd"])
    c.p(x0 + 10, yt + 2, PAL["tunic_mid"])
    c.p(x0 + 10, yt + 3, PAL["tunic_shd"])
    c.hline(x0 + 8, x0 + 9, ly_hand - 2, PAL["cream_shd"])
    c.rect(x0 + 8, ly_hand - 1, x0 + 9, ly_hand, PAL["skin_mid"] if swing >= 0 else PAL["skin_shd"])
    c.vline(x0 + 7, ly_hand - 1, ly_hand, PAL["out_skin"])
    c.vline(x0 + 10, ly_hand - 1, ly_hand, PAL["out_skin"])
    c.hline(x0 + 8, x0 + 9, ly_hand + 1, PAL["out_skin"])
    return (x0 + 8, ly_hand)


def draw_up_viewer_right_arm(c, dx=0, dy=0, swing=0):
    """Character's RIGHT arm in Back (Up) view (viewer-right, x=22..23)."""
    x0 = dx
    yt = 15 + dy
    ry_hand = yt + 6 + swing
    c.vline(x0 + 24, yt + 2, ry_hand, PAL["out_cloth"])
    c.rect(x0 + 22, yt + 2, x0 + 23, ry_hand - 2, PAL["tunic_mid"] if swing > 0 else PAL["tunic_shd"])
    c.p(x0 + 21, yt + 2, PAL["tunic_shd"])
    c.p(x0 + 21, yt + 3, PAL["tunic_far"])
    c.hline(x0 + 22, x0 + 23, ry_hand - 2, PAL["cream_shd"])
    c.rect(x0 + 22, ry_hand - 1, x0 + 23, ry_hand, PAL["skin_mid"] if swing >= 0 else PAL["skin_shd"])
    c.vline(x0 + 21, ry_hand - 1, ry_hand, PAL["out_skin"])
    c.vline(x0 + 24, ry_hand - 1, ry_hand, PAL["out_skin"])
    c.hline(x0 + 22, x0 + 23, ry_hand + 1, PAL["out_skin"])
    return (x0 + 22, ry_hand)


def draw_left_far_arm(c, stance, dx=0, dy=0):
    """Off-hand (far) arm behind torso in Left profile view."""
    x0 = dx
    yt = 15 + dy
    if stance in (1, "windup"):
        c.hline(x0 + 10, x0 + 12, yt + 2, PAL["out_cloth"])
        c.rect(x0 + 10, yt + 3, x0 + 12, yt + 4, PAL["tunic_far"])
        c.p(x0 + 9, yt + 3, PAL["out_cloth"])
        c.p(x0 + 10, yt + 4, PAL["cream_shd"])
        c.rect(x0 + 8, yt + 4, x0 + 9, yt + 5, PAL["skin_far"])
        c.p(x0 + 8, yt + 3, PAL["out_skin"])
        c.vline(x0 + 7, yt + 4, yt + 5, PAL["out_skin"])
        c.hline(x0 + 8, x0 + 10, yt + 6, PAL["out_skin"])
        c.p(x0 + 10, yt + 5, PAL["out_skin"])
    elif stance in (3, "lunge", "follow"):
        c.p(x0 + 20, yt + 3, PAL["out_cloth"])
        c.p(x0 + 20, yt + 4, PAL["tunic_far"])
        c.p(x0 + 21, yt + 4, PAL["out_cloth"])
        c.p(x0 + 20, yt + 5, PAL["skin_far"])
        c.p(x0 + 21, yt + 5, PAL["out_skin"])
        c.p(x0 + 20, yt + 6, PAL["out_skin"])


def draw_arm_to_hand(c, shoulder_xy, hand_xy, is_front=True, skin_tone="hi", outline_sleeve=True, draw_hand=True):
    """Draw a clean 2px-thick sleeve + cuff + 2x2 outlined hand connecting shoulder to hand_xy.

    draw_hand=False stops at the cuff, for a grip hidden under a weapon.
    """
    sx, sy = shoulder_xy
    hx, hy = hand_xy

    # Sample path from shoulder to hand center
    steps = max(abs(hx - sx), abs(hy - sy), 1)
    pts = []
    for i in range(steps + 1):
        t = i / steps
        px = round(sx + (hx - sx) * t)
        py = round(sy + (hy - sy) * t)
        if not pts or pts[-1] != (px, py):
            pts.append((px, py))

    sleeve_pts = (pts[:-1] if len(pts) > 1 else pts) if draw_hand else pts
    cuff_pt = sleeve_pts[-1] if sleeve_pts else (sx, sy)

    # First pass: soft dark sleeve outline around sleeve segments
    if outline_sleeve:
        for px, py in sleeve_pts:
            for ox, oy in ((-1, 0), (2, 0), (0, -1), (1, -1), (0, 2), (1, 2)):
                c.p(px + ox, py + oy, PAL["out_cloth"])

    # Second pass: sleeve fill (2x2 brush along path)
    sleeve_col = PAL["tunic_hi"] if is_front else PAL["tunic_mid"]
    sleeve_shd = PAL["tunic_mid"] if is_front else PAL["tunic_shd"]
    for idx, (px, py) in enumerate(sleeve_pts):
        c.p(px, py, sleeve_col)
        c.p(px + 1, py, sleeve_col)
        c.p(px, py + 1, sleeve_shd)
        c.p(px + 1, py + 1, sleeve_shd)

    # Cuff highlight near wrist
    cx, cy = cuff_pt
    cuff_col = PAL["cream_hi"] if is_front else PAL["cream_shd"]
    c.p(cx, cy, cuff_col)
    c.p(cx + 1, cy, cuff_col)
    c.p(cx, cy + 1, PAL["cream_shd"])

    if not draw_hand:
        return

    # Hand outline + 2x2 palm/fist at (hx, hy)..(hx+1, hy+1)
    c.hline(hx, hx + 1, hy - 1, PAL["out_skin"])
    c.hline(hx, hx + 1, hy + 2, PAL["out_skin"])
    c.vline(hx - 1, hy, hy + 1, PAL["out_skin"])
    c.vline(hx + 2, hy, hy + 1, PAL["out_skin"])

    h_hi = PAL["skin_hi"] if skin_tone == "hi" else PAL["skin_mid"]
    h_shd = PAL["skin_mid"] if skin_tone == "hi" else PAL["skin_shd"]
    c.p(hx, hy, h_hi)
    c.p(hx + 1, hy, h_hi)
    c.p(hx, hy + 1, h_shd)
    c.p(hx + 1, hy + 1, h_shd)
