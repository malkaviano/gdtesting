"""Grid-aligned pixel-art renderers for blades, crossbows, and attack effects."""

import math
from canvas import Canvas, add_selective_outline


def _paint_blade_segment(layer, x, y, dx, dy, px_perp, py_perp, width, is_tip, skin):
    """Paint one cross-section of a steel blade with bright edge and shaded back."""
    if is_tip:
        layer.p(x, y, skin["blade_edge"])
        return

    if width >= 3:
        layer.p(x, y, skin["blade_edge"])
        layer.p(x + px_perp, y + py_perp, skin["blade_hi"])
        layer.p(x - px_perp, y - py_perp, skin["blade_shd"])
    elif width == 2:
        layer.p(x, y, skin["blade_edge"])
        layer.p(x + px_perp, y + py_perp, skin["blade_mid"])
    else:
        layer.p(x, y, skin["blade_hi"])


# Each step advances one pixel along the dominant axis of the blade.
_WEAPON_DIRECTIONS = {
    "left": (-1, 0), "right": (1, 0), "up": (0, -1), "down": (0, 1),
    "up_left": (-1, -1), "up_right": (1, -1),
    "down_left": (-1, 1), "down_right": (1, 1), "shallow_down_left": (-1, 0.5),
}


def draw_dagger(c, hand_x, hand_y, orientation, skin, draw_grip_over_hand=False):
    """Draw a short double-edged blade with a bronze guard and a leather grip."""
    dx, dy = _WEAPON_DIRECTIONS[orientation]
    # The right edge of the two-pixel grip leads when the blade points right.
    if dx > 0:
        hand_x += 1
    layer = Canvas(c.w, c.h, c.ox, c.oy)

    def point(distance, across, color):
        layer.p(hand_x + round(dx * distance - dy * across),
                hand_y + round(dy * distance + dx * across), skin[color])

    point(-2, 0, "guard_mid")
    if draw_grip_over_hand:
        point(0, 0, "grip_mid")
    for across in (-1, 0, 1):
        point(2, across, "guard_hi" if across < 1 else "guard_mid")
    # Shorten diagonals so the point stays at the same distance from the grip.
    tip = round(9 / math.hypot(dx, dy))
    for distance in range(3, tip + 1):
        point(distance, 0, "blade_edge")
        if distance < tip - 1:
            point(distance, 1, "blade_mid")
    c.composite_layer(add_selective_outline(layer.img, skin["out_metal"]))


def draw_thrown_dagger(c, cx, cy, direction, skin):
    """Draw a compact flying bronze-hilted dagger centered around (cx, cy) inside a 16x16 projectile cell."""
    dx, dy = _WEAPON_DIRECTIONS[direction]
    px, py = (-dy, dx) if dx == 0 else (0, 1)
    layer = Canvas(c.w, c.h, c.ox, c.oy)

    def plot(forward, across, color_key):
        layer.p(cx + dx * forward + px * across, cy + dy * forward + py * across, skin[color_key])

    # Pommel, grip, 3 px bronze guard, and 5 px tapered steel blade leading toward the target.
    plot(-4, 0, "guard_mid")
    plot(-3, 0, "grip_mid")
    for across in (-1, 0, 1):
        plot(-2, across, "guard_hi" if across <= 0 else "guard_mid")
    for dist in range(-1, 4):
        plot(dist, 0, "blade_edge")
        if dist < 2:
            plot(dist, 1, "blade_hi" if dist == 0 else "blade_mid")
    plot(4, 0, "blade_edge")
    c.composite_layer(add_selective_outline(layer.img, skin["out_metal"]))
    # Subtle kinetic slipstream pixel trailing cleanly behind the pommel inside the 16x16 cell.
    c.blend_p(cx - dx * 6, cy - dy * 6, skin["slash_tail"])


def draw_shortsword(c, hand_x, hand_y, orientation, skin, draw_grip_over_hand=False):
    """
    Draw a pixel-crisp 1H Shortsword anchored cleanly at (hand_x, hand_y).
    Longer and broader than the dagger, yet compact compared to the 1H Longsword.
    """
    layer = Canvas(c.w, c.h, c.ox, c.oy)
    hx = hand_x
    hy = hand_y

    if orientation == "down_left":
        if draw_grip_over_hand:
            layer.p(hx + 1, hy, skin["grip_mid"])
            layer.p(hx, hy + 1, skin["grip_shd"])
        layer.p(hx + 2, hy - 1, skin["guard_mid"])
        gx, gy = hx - 1, hy + 2
        for k in (-1, 0, 1):
            layer.p(gx + k, gy + k, skin["guard_hi"] if k <= 0 else skin["guard_mid"])
        for i in range(1, 11):
            bx, by = gx - i, gy + i
            if i <= 7:
                layer.p(bx, by, skin["blade_hi"])
                layer.p(bx - 1, by, skin["blade_edge"])
                layer.p(bx, by + 1, skin["blade_mid"])
            elif i <= 9:
                layer.p(bx, by, skin["blade_edge"])
                layer.p(bx, by + 1, skin["blade_mid"])
            else:
                layer.p(bx, by, skin["blade_edge"])

    elif orientation == "down_right":
        if draw_grip_over_hand:
            layer.p(hx, hy, skin["grip_mid"])
            layer.p(hx + 1, hy + 1, skin["grip_shd"])
        layer.p(hx - 1, hy - 1, skin["guard_mid"])
        gx, gy = hx + 2, hy + 2
        for k in (-1, 0, 1):
            layer.p(gx + k, gy - k, skin["guard_hi"] if k <= 0 else skin["guard_mid"])
        for i in range(1, 11):
            bx, by = gx + i, gy + i
            if i <= 7:
                layer.p(bx, by, skin["blade_hi"])
                layer.p(bx + 1, by, skin["blade_edge"])
                layer.p(bx, by + 1, skin["blade_mid"])
            elif i <= 9:
                layer.p(bx, by, skin["blade_edge"])
                layer.p(bx, by + 1, skin["blade_mid"])
            else:
                layer.p(bx, by, skin["blade_edge"])

    elif orientation == "shallow_down_left":
        if draw_grip_over_hand:
            layer.p(hx, hy, skin["grip_mid"])
            layer.p(hx + 1, hy, skin["grip_shd"])
        layer.p(hx + 2, hy, skin["guard_mid"])
        gx, gy = hx - 1, hy + 1
        for k in (-1, 0, 1):
            layer.p(gx, gy + k, skin["guard_hi"] if k <= 0 else skin["guard_mid"])
        for i in range(1, 12):
            bx = gx - i
            by = gy + (i // 2)
            if i <= 8:
                layer.p(bx, by, skin["blade_edge"])
                layer.p(bx, by + 1, skin["blade_mid"])
            elif i <= 10:
                layer.p(bx, by, skin["blade_edge"])
                layer.p(bx, by + 1, skin["blade_hi"])
            else:
                layer.p(bx, by, skin["blade_edge"])

    elif orientation == "up_left":
        if draw_grip_over_hand:
            layer.p(hx + 1, hy + 1, skin["grip_mid"])
            layer.p(hx, hy, skin["grip_shd"])
        layer.p(hx + 2, hy + 2, skin["guard_mid"])
        gx, gy = hx - 1, hy - 1
        for k in (-1, 0, 1):
            layer.p(gx + k, gy - k, skin["guard_hi"] if k <= 0 else skin["guard_mid"])
        for i in range(1, 11):
            bx, by = gx - i, gy - i
            if i <= 7:
                layer.p(bx, by, skin["blade_hi"])
                layer.p(bx, by - 1, skin["blade_edge"])
                layer.p(bx - 1, by, skin["blade_mid"])
            elif i <= 9:
                layer.p(bx, by, skin["blade_edge"])
                layer.p(bx - 1, by, skin["blade_mid"])
            else:
                layer.p(bx, by, skin["blade_edge"])

    elif orientation == "up_right":
        if draw_grip_over_hand:
            layer.p(hx, hy + 1, skin["grip_mid"])
            layer.p(hx + 1, hy, skin["grip_shd"])
        layer.p(hx - 1, hy + 2, skin["guard_mid"])
        gx, gy = hx + 2, hy - 1
        for k in (-1, 0, 1):
            layer.p(gx + k, gy + k, skin["guard_hi"] if k <= 0 else skin["guard_mid"])
        for i in range(1, 11):
            bx, by = gx + i, gy - i
            if i <= 7:
                layer.p(bx, by, skin["blade_hi"])
                layer.p(bx, by - 1, skin["blade_edge"])
                layer.p(bx + 1, by, skin["blade_mid"])
            elif i <= 9:
                layer.p(bx, by, skin["blade_edge"])
                layer.p(bx + 1, by, skin["blade_mid"])
            else:
                layer.p(bx, by, skin["blade_edge"])

    elif orientation in ("down", "up"):
        step = 1 if orientation == "down" else -1
        if draw_grip_over_hand:
            layer.p(hx, hy, skin["grip_mid"])
            layer.p(hx, hy + step, skin["grip_shd"])
        layer.p(hx, hy - step, skin["guard_hi"])
        gx, gy = hx, hy + 2 * step
        for k in (-1, 0, 1):
            layer.p(gx + k, gy, skin["guard_hi"] if k <= 0 else skin["guard_mid"])
        for i in range(1, 12):
            by = gy + i * step
            if i <= 8:
                layer.p(gx, by, skin["blade_edge"])
                layer.p(gx + 1, by, skin["blade_mid"])
            elif i <= 10:
                layer.p(gx, by, skin["blade_edge"])
                layer.p(gx + 1, by, skin["blade_hi"])
            else:
                layer.p(gx, by, skin["blade_edge"])

    elif orientation in ("left", "right"):
        step = -1 if orientation == "left" else 1
        if draw_grip_over_hand:
            layer.p(hx, hy, skin["grip_mid"])
            layer.p(hx + 1, hy, skin["grip_shd"])
        layer.p(hx + (2 if step == -1 else -1), hy, skin["guard_hi"])
        gx, gy = hx + (-1 if step == -1 else 2), hy
        for k in (-1, 0, 1):
            layer.p(gx, gy + k, skin["guard_hi"] if k <= 0 else skin["guard_mid"])
        for i in range(1, 13):
            bx = gx + i * step
            if i <= 9:
                layer.p(bx, gy, skin["blade_edge"])
                layer.p(bx, gy + 1, skin["blade_mid"])
            elif i <= 11:
                layer.p(bx, gy, skin["blade_edge"])
                layer.p(bx, gy + 1, skin["blade_hi"])
            else:
                layer.p(bx, gy, skin["blade_edge"])

    else:
        raise ValueError(f"Unsupported shortsword orientation {orientation!r}")

    c.composite_layer(add_selective_outline(layer.img, skin["out_metal"]))


def draw_1h_axe(c, hand_x, hand_y, orientation, skin, draw_grip_over_hand=False, *, back_view=False):
    """Rotate a single-edged axe about the grip, mirroring around the two-pixel hand."""
    # Rows run from the head to the butt. The socket sits in column two.
    pattern = (
        "......he.",
        "..mhhmhee",
        "smhhmmhhe",
        "ssmsmmhhe",
        "..wd.sshe",
        "..wd..sse",
        "..wd...se",
        "..wd....e",
        "..wd.....",
        "..wd.....",
        "..wd.....",
        "..wd.....",
        "..gg.....",
        "..gg.....",
        "..wd.....",
    )
    colors = {
        "e": skin["head_edge"], "h": skin["head_hi"], "m": skin["head_mid"],
        "s": skin["head_shd"], "w": skin["haft_hi"], "d": skin["haft_shd"], "g": skin["grip_mid"],
    }
    dx, dy = _WEAPON_DIRECTIONS[orientation]
    length = math.hypot(dx, dy)
    ux, uy = -abs(dx) / length, dy / length
    layer = _layer(c)
    # Sample the mask at pixel centers so diagonal blades retain a solid edge.
    for y in range(-15, 16):
        for x in range(-15, 16):
            row = 12 - round(x * ux + y * uy)
            across = round(x * uy - y * ux)
            # In the back view the swing runs counterclockwise. Compensate for
            # the rightward grip mirror so the edge leads on both sides of the arc.
            col = 3 - across if back_view and dx > 0 else 2 + across
            if 0 <= row < len(pattern) and 0 <= col < len(pattern[row]):
                pixel = pattern[row][col]
                if pixel == "." or (pixel == "g" and not draw_grip_over_hand):
                    continue
                offset_x = 1 - x if dx > 0 else x
                layer.p(hand_x + offset_x, hand_y + y, colors[pixel])
    _outlined(c, layer, skin["out_metal"])


def draw_1h_mace(c, hand_x, hand_y, orientation, skin, draw_grip_over_hand=False):
    """
    Draw a pixel-crisp 1H flanged iron mace anchored cleanly at (hand_x, hand_y).
    Horizontal mirror pairs share exact relative masks around the 2px hand box so
    base-sheet idle/walk down-vs-up symmetry remains pixel-exact.
    """
    layer = Canvas(c.w, c.h, c.ox, c.oy)
    hx = int(hand_x)
    hy = int(hand_y)
    mirror_x = orientation in ("down_right", "up_right", "right")

    def plot(dx, dy, color_key):
        px = (hx + 1 - dx) if mirror_x else (hx + dx)
        layer.p(px, hy + dy, skin[color_key])

    if orientation in ("down_left", "down_right"):
        # Brass pommel behind the hand
        plot(2, -1, "guard_hi")
        plot(2, 0, "guard_shd")
        if draw_grip_over_hand:
            plot(1, 0, "grip_mid")
            plot(0, 1, "grip_shd")
        # 2px hardwood haft
        for i in range(5):
            plot(-1 - i, 2 + i, "haft_hi")
            plot(-i, 2 + i, "haft_shd")
        # 3px brass collar
        plot(-7, 6, "guard_hi")
        plot(-6, 7, "guard_mid")
        plot(-5, 8, "guard_shd")
        # Solid flanged iron mace head centered at (-8, 9)
        plot(-10, 7, "head_edge")
        plot(-8, 7, "head_edge")
        plot(-9, 8, "head_hi")
        plot(-8, 8, "head_mid")
        plot(-7, 8, "head_hi")
        plot(-10, 9, "head_edge")
        plot(-9, 9, "head_hi")
        plot(-8, 9, "head_mid")
        plot(-7, 9, "head_mid")
        plot(-6, 9, "head_shd")
        plot(-10, 10, "head_hi")
        plot(-9, 10, "head_mid")
        plot(-8, 10, "head_shd")
        plot(-7, 10, "head_shd")
        plot(-9, 11, "head_hi")
        plot(-8, 11, "head_shd")
        plot(-6, 11, "head_shd")
        plot(-10, 11, "head_edge")

    elif orientation in ("up_left", "up_right"):
        plot(2, 2, "guard_hi")
        plot(2, 1, "guard_shd")
        if draw_grip_over_hand:
            plot(1, 1, "grip_mid")
            plot(0, 0, "grip_shd")
        for i in range(5):
            plot(-1 - i, -1 - i, "haft_hi")
            plot(-i, -1 - i, "haft_shd")
        plot(-7, -5, "guard_hi")
        plot(-6, -6, "guard_mid")
        plot(-5, -7, "guard_shd")
        # Solid flanged iron head centered at (-8, -8)
        plot(-10, -6, "head_edge")
        plot(-8, -6, "head_hi")
        plot(-9, -7, "head_edge")
        plot(-8, -7, "head_mid")
        plot(-7, -7, "head_hi")
        plot(-10, -8, "head_edge")
        plot(-9, -8, "head_hi")
        plot(-8, -8, "head_mid")
        plot(-7, -8, "head_shd")
        plot(-6, -8, "head_shd")
        plot(-10, -9, "head_hi")
        plot(-9, -9, "head_mid")
        plot(-8, -9, "head_shd")
        plot(-7, -9, "head_shd")
        plot(-9, -10, "head_edge")
        plot(-8, -10, "head_mid")
        plot(-6, -10, "head_hi")
        plot(-10, -10, "head_edge")

    elif orientation == "shallow_down_left":
        layer.p(hx + 2, hy, skin["guard_hi"])
        layer.p(hx + 2, hy + 1, skin["guard_shd"])
        if draw_grip_over_hand:
            layer.p(hx, hy, skin["grip_mid"])
            layer.p(hx + 1, hy, skin["grip_shd"])
        for i in range(1, 7):
            bx = hx - i
            by = hy + 1 + (i // 2)
            layer.p(bx, by, skin["haft_hi"])
            layer.p(bx, by + 1, skin["haft_shd"])
        cx, cy = hx - 7, hy + 4
        layer.p(cx, cy - 1, skin["guard_hi"])
        layer.p(cx, cy, skin["guard_mid"])
        layer.p(cx, cy + 1, skin["guard_shd"])
        # 5px tall flanged iron head across hx - 8 .. hx - 12 centered at hy + 5
        head_y = hy + 5
        for dy, key in ((-1, "head_hi"), (0, "head_mid"), (1, "head_shd")):
            layer.p(hx - 8, head_y + dy, skin[key])
            layer.p(hx - 11, head_y + dy, skin["head_edge" if dy < 0 else key])
        for fx in (hx - 9, hx - 10):
            layer.p(fx, head_y - 2, skin["head_edge"])
            layer.p(fx, head_y - 1, skin["head_hi"])
            layer.p(fx, head_y, skin["head_mid"])
            layer.p(fx, head_y + 1, skin["head_shd"])
            layer.p(fx, head_y + 2, skin["head_shd"])
        layer.p(hx - 12, head_y, skin["head_edge"])

    elif orientation in ("left", "right"):
        plot(2, 0, "guard_hi")
        plot(2, 1, "guard_shd")
        if draw_grip_over_hand:
            plot(0, 0, "grip_mid")
            plot(1, 0, "grip_shd")
        for dx in range(-6, 0):
            plot(dx, 0, "haft_hi")
            plot(dx, 1, "haft_shd")
        plot(-7, -1, "guard_hi")
        plot(-7, 0, "guard_mid")
        plot(-7, 1, "guard_shd")
        for dy, key in ((-1, "head_hi"), (0, "head_mid"), (1, "head_shd")):
            plot(-8, dy, key)
            plot(-11, dy, "head_edge" if dy < 0 else key)
        for dx in (-9, -10):
            plot(dx, -2, "head_edge")
            plot(dx, -1, "head_hi")
            plot(dx, 0, "head_mid")
            plot(dx, 1, "head_shd")
            plot(dx, 2, "head_shd")
        plot(-12, 0, "head_edge")

    elif orientation in ("down", "up"):
        step = 1 if orientation == "down" else -1
        layer.p(hx, hy - step, skin["guard_hi"])
        layer.p(hx + 1, hy - step, skin["guard_shd"])
        if draw_grip_over_hand:
            layer.p(hx, hy, skin["grip_mid"])
            layer.p(hx, hy + step, skin["grip_shd"])
        for i in range(2, 8):
            by = hy + i * step
            layer.p(hx, by, skin["haft_hi"])
            layer.p(hx + 1, by, skin["haft_shd"])
        cy = hy + 8 * step
        layer.p(hx - 1, cy, skin["guard_hi"])
        layer.p(hx, cy, skin["guard_mid"])
        layer.p(hx + 1, cy, skin["guard_shd"])
        for nx, key in ((-1, "head_hi"), (0, "head_mid"), (1, "head_shd")):
            layer.p(hx + nx, hy + 9 * step, skin[key])
            layer.p(hx + nx, hy + 12 * step, skin["head_edge" if nx < 0 else key])
        for dist in (10, 11):
            fy = hy + dist * step
            layer.p(hx - 2, fy, skin["head_edge"])
            layer.p(hx - 1, fy, skin["head_hi"])
            layer.p(hx, fy, skin["head_mid"])
            layer.p(hx + 1, fy, skin["head_shd"])
            layer.p(hx + 2, fy, skin["head_shd"])
        layer.p(hx, hy + 13 * step, skin["head_edge"])

    else:
        raise ValueError(f"Unsupported mace orientation {orientation!r}")

    c.composite_layer(add_selective_outline(layer.img, skin["out_metal"]))


def draw_1h_longsword(c, hand_x, hand_y, orientation, skin, draw_grip_over_hand=False):
    """
    Draw a pixel-crisp 1H Longsword anchored cleanly in the character's hand at (hand_x, hand_y).
    The hand occupies roughly (hand_x..hand_x+1, hand_y..hand_y+1).
    Uses a temporary layer + add_selective_outline() so there are zero rotated mixels.
    """
    layer = Canvas(c.w, c.h, c.ox, c.oy)

    # Hand center reference
    hx = hand_x
    hy = hand_y

    # Discrete crisp pixel-art orientations:
    # Each defines unit step (ux, uy), perpendicular (px, py), blade pixels, crossguard, pommel.
    if orientation == "down_left":
        # Blade points down-left (-x, +y) at 45 deg
        # Grip inside hand
        if draw_grip_over_hand:
            layer.p(hx + 1, hy, skin["grip_mid"])
            layer.p(hx, hy + 1, skin["grip_shd"])
        # Pommel behind hand (top-right)
        layer.p(hx + 2, hy - 1, skin["guard_hi"])
        layer.p(hx + 2, hy, skin["guard_shd"])
        # Crossguard just ahead of hand (down-left)
        gx, gy = hx - 1, hy + 2
        for k in (-2, -1, 0, 1, 2):
            col = skin["guard_hi"] if k <= 0 else skin["guard_mid"]
            layer.p(gx + k, gy + k, col)
        # Blade length 13 diagonal steps (thick -> tapered tip)
        for i in range(1, 14):
            bx = gx - i
            by = gy + i
            if i <= 9:
                # 2-pixel crisp bevel + 1px mid ridge
                layer.p(bx, by, skin["blade_hi"])
                layer.p(bx - 1, by, skin["blade_edge"])
                layer.p(bx, by + 1, skin["blade_mid"])
                if i <= 6:
                    layer.p(bx + 1, by, skin["blade_shd"])
            elif i <= 12:
                layer.p(bx, by, skin["blade_edge"])
                layer.p(bx, by + 1, skin["blade_mid"])
            else:
                layer.p(bx, by, skin["blade_edge"])

    elif orientation == "down_right":
        # Blade points down-right (+x, +y) at 45 deg
        if draw_grip_over_hand:
            layer.p(hx, hy, skin["grip_mid"])
            layer.p(hx + 1, hy + 1, skin["grip_shd"])
        # Pommel behind hand (top-left)
        layer.p(hx - 1, hy - 1, skin["guard_hi"])
        layer.p(hx - 1, hy, skin["guard_shd"])
        # Crossguard ahead of hand (down-right)
        gx, gy = hx + 2, hy + 2
        for k in (-2, -1, 0, 1, 2):
            col = skin["guard_hi"] if k <= 0 else skin["guard_mid"]
            layer.p(gx + k, gy - k, col)
        for i in range(1, 14):
            bx = gx + i
            by = gy + i
            if i <= 9:
                layer.p(bx, by, skin["blade_hi"])
                layer.p(bx + 1, by, skin["blade_edge"])
                layer.p(bx, by + 1, skin["blade_mid"])
                if i <= 6:
                    layer.p(bx - 1, by, skin["blade_shd"])
            elif i <= 12:
                layer.p(bx, by, skin["blade_edge"])
                layer.p(bx, by + 1, skin["blade_mid"])
            else:
                layer.p(bx, by, skin["blade_edge"])

    elif orientation == "shallow_down_left":
        # ~27 deg shallow down-left (2px left per 1px down) - great for profile carry clear of boots & face
        if draw_grip_over_hand:
            layer.p(hx, hy, skin["grip_mid"])
            layer.p(hx + 1, hy, skin["grip_shd"])
        # Pommel behind hand (right)
        layer.p(hx + 2, hy, skin["guard_hi"])
        layer.p(hx + 2, hy + 1, skin["guard_shd"])
        # Crossguard ahead of hand (left)
        gx, gy = hx - 1, hy + 1
        for k in (-2, -1, 0, 1, 2):
            col = skin["guard_hi"] if k <= 0 else skin["guard_mid"]
            layer.p(gx, gy + k, col)
        # 14px horizontal reach, dropping 1px every 2px
        for i in range(1, 15):
            bx = gx - i
            by = gy + (i // 2)
            if i <= 10:
                layer.p(bx, by, skin["blade_edge"])
                layer.p(bx, by + 1, skin["blade_mid"])
                if i <= 6:
                    layer.p(bx, by + 2, skin["blade_shd"])
            elif i <= 13:
                layer.p(bx, by, skin["blade_edge"])
                layer.p(bx, by + 1, skin["blade_hi"])
            else:
                layer.p(bx, by, skin["blade_edge"])

    elif orientation == "up_left":
        # Blade points up-left (-x, -y) at 45 deg
        if draw_grip_over_hand:
            layer.p(hx + 1, hy + 1, skin["grip_mid"])
            layer.p(hx, hy, skin["grip_shd"])
        # Pommel behind hand (bottom-right)
        layer.p(hx + 2, hy + 2, skin["guard_mid"])
        # Crossguard ahead of hand (up-left)
        gx, gy = hx - 1, hy - 1
        for k in (-2, -1, 0, 1, 2):
            col = skin["guard_hi"] if k <= 0 else skin["guard_mid"]
            layer.p(gx + k, gy - k, col)
        for i in range(1, 14):
            bx = gx - i
            by = gy - i
            if i <= 9:
                layer.p(bx, by, skin["blade_hi"])
                layer.p(bx, by - 1, skin["blade_edge"])
                layer.p(bx - 1, by, skin["blade_mid"])
                if i <= 6:
                    layer.p(bx, by + 1, skin["blade_shd"])
            elif i <= 12:
                layer.p(bx, by, skin["blade_edge"])
                layer.p(bx - 1, by, skin["blade_mid"])
            else:
                layer.p(bx, by, skin["blade_edge"])

    elif orientation == "up_right":
        # Blade points up-right (+x, -y) at 45 deg
        if draw_grip_over_hand:
            layer.p(hx, hy + 1, skin["grip_mid"])
            layer.p(hx + 1, hy, skin["grip_shd"])
        # Pommel behind hand (bottom-left)
        layer.p(hx - 1, hy + 2, skin["guard_mid"])
        # Crossguard ahead of hand (up-right)
        gx, gy = hx + 2, hy - 1
        for k in (-2, -1, 0, 1, 2):
            col = skin["guard_hi"] if k <= 0 else skin["guard_mid"]
            layer.p(gx + k, gy + k, col)
        for i in range(1, 14):
            bx = gx + i
            by = gy - i
            if i <= 9:
                layer.p(bx, by, skin["blade_hi"])
                layer.p(bx, by - 1, skin["blade_edge"])
                layer.p(bx + 1, by, skin["blade_mid"])
                if i <= 6:
                    layer.p(bx, by + 1, skin["blade_shd"])
            elif i <= 12:
                layer.p(bx, by, skin["blade_edge"])
                layer.p(bx + 1, by, skin["blade_mid"])
            else:
                layer.p(bx, by, skin["blade_edge"])

    elif orientation in ("down", "up"):
        step = 1 if orientation == "down" else -1
        # Vertical blade
        if draw_grip_over_hand:
            layer.p(hx, hy, skin["grip_mid"])
            layer.p(hx, hy + step, skin["grip_shd"])
        layer.p(hx, hy - step, skin["guard_hi"])
        gx, gy = hx, hy + 2 * step
        for k in (-2, -1, 0, 1, 2):
            col = skin["guard_hi"] if k <= 0 else skin["guard_mid"]
            layer.p(gx + k, gy, col)
        for i in range(1, 15):
            by = gy + i * step
            if i <= 10:
                layer.p(gx, by, skin["blade_edge"])
                layer.p(gx + 1, by, skin["blade_mid"])
            elif i <= 13:
                layer.p(gx, by, skin["blade_edge"])
                layer.p(gx + 1, by, skin["blade_hi"])
            else:
                layer.p(gx, by, skin["blade_edge"])

    elif orientation == "left":
        # Horizontal left blade
        if draw_grip_over_hand:
            layer.p(hx, hy, skin["grip_mid"])
            layer.p(hx + 1, hy, skin["grip_shd"])
        layer.p(hx + 2, hy, skin["guard_hi"])
        gx, gy = hx - 1, hy
        for k in (-2, -1, 0, 1, 2):
            col = skin["guard_hi"] if k <= 0 else skin["guard_mid"]
            layer.p(gx, gy + k, col)
        for i in range(1, 16):
            bx = gx - i
            if i <= 11:
                layer.p(bx, gy, skin["blade_edge"])
                layer.p(bx, gy + 1, skin["blade_mid"])
            elif i <= 14:
                layer.p(bx, gy, skin["blade_edge"])
                layer.p(bx, gy + 1, skin["blade_hi"])
            else:
                layer.p(bx, gy, skin["blade_edge"])

    elif orientation == "right":
        # Horizontal right blade
        if draw_grip_over_hand:
            layer.p(hx, hy, skin["grip_mid"])
            layer.p(hx + 1, hy, skin["grip_shd"])
        layer.p(hx - 1, hy, skin["guard_hi"])
        gx, gy = hx + 2, hy
        for k in (-2, -1, 0, 1, 2):
            col = skin["guard_hi"] if k <= 0 else skin["guard_mid"]
            layer.p(gx, gy + k, col)
        for i in range(1, 16):
            bx = gx + i
            if i <= 11:
                layer.p(bx, gy, skin["blade_edge"])
                layer.p(bx, gy + 1, skin["blade_mid"])
            elif i <= 14:
                layer.p(bx, gy, skin["blade_edge"])
                layer.p(bx, gy + 1, skin["blade_hi"])
            else:
                layer.p(bx, gy, skin["blade_edge"])

    outlined = add_selective_outline(layer.img, skin["out_metal"])
    c.composite_layer(outlined)


def greatsword_rear_hand(lead_x, lead_y, orientation):
    """Return the (rear_x, rear_y) 2x2 hand anchor along the extended 2H hilt."""
    offsets = {
        "down_left": (3, -2),
        "down_right": (-3, -2),
        "up_left": (3, 2),
        "up_right": (-3, 2),
        "shallow_down_left": (4, -1),
        "left": (4, 0),
        "right": (-4, 0),
        "down": (0, -3),
        "up": (0, 3),
    }
    dx, dy = offsets[orientation]
    return (int(lead_x) + dx, int(lead_y) + dy)


def draw_2h_greatsword(c, lead_x, lead_y, orientation, skin, draw_grip=True):
    """
    Draw a pixel-crisp 2H Greatsword anchored at lead hand (lead_x, lead_y).
    Features a longer 2-handed crimson grip, wider brass crossguard (7px), weighted pommel,
    and ~28-35% longer, broader tapered steel blade than the 1H Longsword.
    """
    layer = Canvas(c.w, c.h, c.ox, c.oy)
    hx = int(lead_x)
    hy = int(lead_y)

    if orientation == "down_left":
        if draw_grip:
            for k in range(0, 5):
                layer.p(hx + k, hy - max(0, k - 1), skin["grip_hi"] if k % 2 == 0 else skin["grip_mid"])
                layer.p(hx + k + 1, hy - max(0, k - 1), skin["grip_shd"])
        # Weighted brass pommel behind rear hand
        layer.p(hx + 5, hy - 4, skin["guard_hi"])
        layer.p(hx + 5, hy - 3, skin["guard_mid"])
        layer.p(hx + 4, hy - 4, skin["guard_shd"])
        # Stout 7px brass crossguard
        gx, gy = hx - 1, hy + 2
        for k in range(-3, 4):
            col = skin["guard_hi"] if k <= 0 else (skin["guard_mid"] if k <= 2 else skin["guard_shd"])
            layer.p(gx + k, gy + k, col)
        layer.p(gx - 3, gy - 2, skin["guard_hi"])
        layer.p(gx + 3, gy + 2, skin["guard_shd"])
        # Broad 17-step tapered steel blade
        for i in range(1, 18):
            bx, by = gx - i, gy + i
            if i <= 12:
                layer.p(bx - 1, by - 1, skin["blade_edge"])
                layer.p(bx - 1, by, skin["blade_edge"])
                layer.p(bx, by, skin["blade_hi"])
                layer.p(bx, by + 1, skin["blade_mid"])
                layer.p(bx + 1, by + 1, skin["blade_shd"])
            elif i <= 15:
                layer.p(bx - 1, by, skin["blade_edge"])
                layer.p(bx, by, skin["blade_hi"])
                layer.p(bx, by + 1, skin["blade_mid"])
            elif i == 16:
                layer.p(bx, by, skin["blade_edge"])
                layer.p(bx, by + 1, skin["blade_hi"])
            else:
                layer.p(bx, by, skin["blade_edge"])

    elif orientation == "down_right":
        if draw_grip:
            for k in range(0, 5):
                layer.p(hx + 1 - k, hy - max(0, k - 1), skin["grip_hi"] if k % 2 == 0 else skin["grip_mid"])
                layer.p(hx - k, hy - max(0, k - 1), skin["grip_shd"])
        layer.p(hx - 4, hy - 4, skin["guard_hi"])
        layer.p(hx - 4, hy - 3, skin["guard_mid"])
        layer.p(hx - 3, hy - 4, skin["guard_shd"])
        gx, gy = hx + 2, hy + 2
        for k in range(-3, 4):
            col = skin["guard_hi"] if k <= 0 else (skin["guard_mid"] if k <= 2 else skin["guard_shd"])
            layer.p(gx + k, gy - k, col)
        layer.p(gx - 3, gy + 2, skin["guard_hi"])
        layer.p(gx + 3, gy - 2, skin["guard_shd"])
        for i in range(1, 18):
            bx, by = gx + i, gy + i
            if i <= 12:
                layer.p(bx + 1, by - 1, skin["blade_edge"])
                layer.p(bx + 1, by, skin["blade_edge"])
                layer.p(bx, by, skin["blade_hi"])
                layer.p(bx, by + 1, skin["blade_mid"])
                layer.p(bx - 1, by + 1, skin["blade_shd"])
            elif i <= 15:
                layer.p(bx + 1, by, skin["blade_edge"])
                layer.p(bx, by, skin["blade_hi"])
                layer.p(bx, by + 1, skin["blade_mid"])
            elif i == 16:
                layer.p(bx, by, skin["blade_edge"])
                layer.p(bx, by + 1, skin["blade_hi"])
            else:
                layer.p(bx, by, skin["blade_edge"])

    elif orientation == "up_left":
        if draw_grip:
            for k in range(0, 5):
                layer.p(hx + k, hy + k, skin["grip_hi"] if k % 2 == 0 else skin["grip_mid"])
                layer.p(hx + k + 1, hy + k, skin["grip_shd"])
        layer.p(hx + 5, hy + 4, skin["guard_hi"])
        layer.p(hx + 5, hy + 3, skin["guard_mid"])
        layer.p(hx + 4, hy + 4, skin["guard_shd"])
        gx, gy = hx - 1, hy - 1
        for k in range(-3, 4):
            col = skin["guard_hi"] if k <= 0 else (skin["guard_mid"] if k <= 2 else skin["guard_shd"])
            layer.p(gx + k, gy - k, col)
        for i in range(1, 18):
            bx, by = gx - i, gy - i
            if i <= 12:
                layer.p(bx, by - 1, skin["blade_edge"])
                layer.p(bx - 1, by - 1, skin["blade_edge"])
                layer.p(bx, by, skin["blade_hi"])
                layer.p(bx - 1, by, skin["blade_mid"])
                layer.p(bx, by + 1, skin["blade_shd"])
            elif i <= 15:
                layer.p(bx, by - 1, skin["blade_edge"])
                layer.p(bx, by, skin["blade_hi"])
                layer.p(bx - 1, by, skin["blade_mid"])
            elif i == 16:
                layer.p(bx, by, skin["blade_edge"])
                layer.p(bx - 1, by, skin["blade_hi"])
            else:
                layer.p(bx, by, skin["blade_edge"])

    elif orientation == "up_right":
        if draw_grip:
            for k in range(0, 5):
                layer.p(hx + 1 - k, hy + k, skin["grip_hi"] if k % 2 == 0 else skin["grip_mid"])
                layer.p(hx - k, hy + k, skin["grip_shd"])
        layer.p(hx - 4, hy + 4, skin["guard_hi"])
        layer.p(hx - 4, hy + 3, skin["guard_mid"])
        layer.p(hx - 3, hy + 4, skin["guard_shd"])
        gx, gy = hx + 2, hy - 1
        for k in range(-3, 4):
            col = skin["guard_hi"] if k <= 0 else (skin["guard_mid"] if k <= 2 else skin["guard_shd"])
            layer.p(gx + k, gy + k, col)
        for i in range(1, 18):
            bx, by = gx + i, gy - i
            if i <= 12:
                layer.p(bx, by - 1, skin["blade_edge"])
                layer.p(bx + 1, by - 1, skin["blade_edge"])
                layer.p(bx, by, skin["blade_hi"])
                layer.p(bx + 1, by, skin["blade_mid"])
                layer.p(bx, by + 1, skin["blade_shd"])
            elif i <= 15:
                layer.p(bx, by - 1, skin["blade_edge"])
                layer.p(bx, by, skin["blade_hi"])
                layer.p(bx + 1, by, skin["blade_mid"])
            elif i == 16:
                layer.p(bx, by, skin["blade_edge"])
                layer.p(bx + 1, by, skin["blade_hi"])
            else:
                layer.p(bx, by, skin["blade_edge"])

    elif orientation == "shallow_down_left":
        if draw_grip:
            for k in range(0, 6):
                gy_off = -(k // 3)
                layer.p(hx + k, hy + gy_off, skin["grip_hi"] if k % 2 == 0 else skin["grip_mid"])
                layer.p(hx + k, hy + gy_off + 1, skin["grip_shd"])
        layer.p(hx + 6, hy - 2, skin["guard_hi"])
        layer.p(hx + 6, hy - 1, skin["guard_shd"])
        gx, gy = hx - 1, hy + 1
        for k in range(-3, 4):
            col = skin["guard_hi"] if k <= 0 else (skin["guard_mid"] if k <= 2 else skin["guard_shd"])
            layer.p(gx, gy + k, col)
        for i in range(1, 20):
            bx = gx - i
            by = gy + (i // 2)
            if i <= 14:
                layer.p(bx, by - 1, skin["blade_edge"])
                layer.p(bx, by, skin["blade_hi"])
                layer.p(bx, by + 1, skin["blade_mid"])
                if i <= 9:
                    layer.p(bx, by + 2, skin["blade_shd"])
            elif i <= 17:
                layer.p(bx, by - 1, skin["blade_edge"])
                layer.p(bx, by, skin["blade_hi"])
            else:
                layer.p(bx, by, skin["blade_edge"])

    elif orientation == "left":
        if draw_grip:
            for k in range(0, 6):
                layer.p(hx + k, hy, skin["grip_hi"] if k % 2 == 0 else skin["grip_mid"])
                layer.p(hx + k, hy + 1, skin["grip_shd"])
        layer.p(hx + 6, hy, skin["guard_hi"])
        layer.p(hx + 6, hy + 1, skin["guard_shd"])
        gx, gy = hx - 1, hy
        for k in range(-3, 4):
            col = skin["guard_hi"] if k <= 0 else (skin["guard_mid"] if k <= 2 else skin["guard_shd"])
            layer.p(gx, gy + k, col)
        for i in range(1, 21):
            bx = gx - i
            if i <= 15:
                layer.p(bx, gy - 1, skin["blade_edge"])
                layer.p(bx, gy, skin["blade_hi"])
                layer.p(bx, gy + 1, skin["blade_shd"])
            elif i <= 18:
                layer.p(bx, gy, skin["blade_edge"])
                layer.p(bx, gy + 1, skin["blade_mid"])
            else:
                layer.p(bx, gy, skin["blade_edge"])

    elif orientation == "right":
        if draw_grip:
            for k in range(0, 6):
                layer.p(hx + 1 - k, hy, skin["grip_hi"] if k % 2 == 0 else skin["grip_mid"])
                layer.p(hx + 1 - k, hy + 1, skin["grip_shd"])
        layer.p(hx - 5, hy, skin["guard_hi"])
        layer.p(hx - 5, hy + 1, skin["guard_shd"])
        gx, gy = hx + 2, hy
        for k in range(-3, 4):
            col = skin["guard_hi"] if k <= 0 else (skin["guard_mid"] if k <= 2 else skin["guard_shd"])
            layer.p(gx, gy + k, col)
        for i in range(1, 21):
            bx = gx + i
            if i <= 15:
                layer.p(bx, gy - 1, skin["blade_edge"])
                layer.p(bx, gy, skin["blade_hi"])
                layer.p(bx, gy + 1, skin["blade_shd"])
            elif i <= 18:
                layer.p(bx, gy, skin["blade_edge"])
                layer.p(bx, gy + 1, skin["blade_mid"])
            else:
                layer.p(bx, gy, skin["blade_edge"])

    elif orientation in ("down", "up"):
        step = 1 if orientation == "down" else -1
        if draw_grip:
            for k in range(0, 5):
                layer.p(hx, hy - k * step, skin["grip_hi"] if k % 2 == 0 else skin["grip_mid"])
                layer.p(hx + 1, hy - k * step, skin["grip_shd"])
        layer.p(hx, hy - 5 * step, skin["guard_hi"])
        layer.p(hx + 1, hy - 5 * step, skin["guard_shd"])
        gx, gy = hx, hy + 2 * step
        for k in range(-3, 4):
            col = skin["guard_hi"] if k <= 0 else (skin["guard_mid"] if k <= 2 else skin["guard_shd"])
            layer.p(gx + k, gy, col)
        for i in range(1, 20):
            by = gy + i * step
            if i <= 14:
                layer.p(gx - 1, by, skin["blade_edge"])
                layer.p(gx, by, skin["blade_hi"])
                layer.p(gx + 1, by, skin["blade_shd"])
            elif i <= 17:
                layer.p(gx, by, skin["blade_edge"])
                layer.p(gx + 1, by, skin["blade_mid"])
            else:
                layer.p(gx, by, skin["blade_edge"])

    outlined = add_selective_outline(layer.img, skin["out_metal"])
    c.composite_layer(outlined)


def draw_2h_warhammer(c, lead_x, lead_y, orientation, skin, draw_grip=True):
    """
    Draw a pixel-crisp 2H double-faced warhammer anchored at lead hand (lead_x, lead_y).
    Horizontal mirror pairs share exact relative masks around the 2px hand box so 2H
    idle/walk down-vs-up symmetry remains pixel-exact.
    """
    layer = Canvas(c.w, c.h, c.ox, c.oy)
    hx = int(lead_x)
    hy = int(lead_y)
    mirror_x = orientation in ("down_right", "up_right", "right")

    def plot(dx, dy, color_key):
        px = (hx + 1 - dx) if mirror_x else (hx + dx)
        layer.p(px, hy + dy, skin[color_key])

    def paint_diag_maul(cx: int, cy: int, y_dir: int):
        for rx in range(-5, 6):
            for ry in range(-5, 6):
                u = (-rx) + (ry * y_dir)
                v = rx + (ry * y_dir)
                if not ((-1 <= u <= 2 and abs(v) <= 7) or (u in (-2, 3) and abs(v) <= 5)):
                    continue
                if u in (0, 1) and abs(v) <= 1:
                    key = "guard_hi" if v <= 0 else "guard_mid"
                elif v <= -5:
                    key = "head_edge"
                elif v >= 5:
                    key = "head_shd"
                elif u >= 2:
                    key = "head_hi" if v <= 0 else "head_mid"
                else:
                    key = "head_hi" if v < 0 else "head_mid"
                plot(cx + rx, cy + ry, key)
        # Crown finial spike ahead of the maul head
        plot(cx - 3, cy + 3 * y_dir, "head_edge")
        plot(cx - 4, cy + 4 * y_dir, "head_hi")

    if orientation in ("down_left", "down_right"):
        if draw_grip:
            for k in range(0, 5):
                plot(k, -max(0, k - 1), "grip_hi" if k % 2 == 0 else "grip_mid")
                plot(k + 1, -max(0, k - 1), "grip_shd")
        plot(5, -4, "guard_hi")
        plot(5, -3, "guard_mid")
        plot(4, -4, "guard_shd")
        for i in range(1, 11):
            plot(-i, 1 + i, "haft_hi")
            plot(-i + 1, 1 + i, "haft_shd")
        plot(-11, 11, "guard_hi")
        plot(-10, 12, "guard_mid")
        plot(-12, 10, "guard_shd")
        paint_diag_maul(-13, 13, 1)

    elif orientation in ("up_left", "up_right"):
        if draw_grip:
            for k in range(0, 5):
                plot(k, k, "grip_hi" if k % 2 == 0 else "grip_mid")
                plot(k + 1, k, "grip_shd")
        plot(5, 4, "guard_hi")
        plot(5, 3, "guard_mid")
        plot(4, 4, "guard_shd")
        for i in range(1, 11):
            plot(-i, -i, "haft_hi")
            plot(-i + 1, -i, "haft_shd")
        plot(-11, -10, "guard_hi")
        plot(-10, -11, "guard_mid")
        plot(-12, -9, "guard_shd")
        paint_diag_maul(-13, -12, -1)

    elif orientation == "shallow_down_left":
        if draw_grip:
            for k in range(0, 6):
                layer.p(hx + k, hy - (k // 3), skin["grip_hi"] if k % 2 == 0 else skin["grip_mid"])
                layer.p(hx + k, hy - (k // 3) + 1, skin["grip_shd"])
        layer.p(hx + 6, hy - 2, skin["guard_hi"])
        layer.p(hx + 6, hy - 1, skin["guard_shd"])
        for i in range(1, 14):
            bx = hx - i
            by = hy + 1 + (i // 2)
            layer.p(bx, by, skin["haft_hi"])
            layer.p(bx, by + 1, skin["haft_shd"])
        cx, cy = hx - 14, hy + 8
        for dy, key in ((-1, "guard_hi"), (0, "guard_mid"), (1, "guard_shd")):
            layer.p(cx, cy + dy, skin[key])
        for ox, col_depth in (
            (-1, "head_mid"),
            (-2, "guard_hi"),
            (-3, "guard_hi"),
            (-4, "head_hi"),
            (-5, "head_mid"),
        ):
            for dy in range(-5, 6):
                if abs(dy) == 5 and ox in (-1, -5):
                    continue
                if ox in (-2, -3) and abs(dy) <= 1:
                    key = "guard_hi" if dy <= 0 else "guard_mid"
                elif dy <= -4:
                    key = "head_edge"
                elif dy >= 4:
                    key = "head_shd"
                else:
                    key = col_depth
                layer.p(cx + ox, cy + dy, skin[key])
        layer.p(cx - 6, cy, skin["head_edge"])
        layer.p(cx - 7, cy, skin["head_hi"])

    elif orientation in ("left", "right"):
        if draw_grip:
            for k in range(0, 6):
                plot(k, 0, "grip_hi" if k % 2 == 0 else "grip_mid")
                plot(k, 1, "grip_shd")
        plot(6, 0, "guard_hi")
        plot(6, 1, "guard_shd")
        for dx in range(-13, 0):
            plot(dx, 0, "haft_hi")
            plot(dx, 1, "haft_shd")
        plot(-14, -1, "guard_hi")
        plot(-14, 0, "guard_mid")
        plot(-14, 1, "guard_shd")
        for ox, base_key in (
            (-15, "head_mid"),
            (-16, "head_hi"),
            (-17, "head_hi"),
            (-18, "head_hi"),
            (-19, "head_mid"),
        ):
            for dy in range(-5, 6):
                if abs(dy) == 5 and ox in (-15, -19):
                    continue
                if ox in (-16, -17) and dy in (0, 1):
                    key = "guard_hi" if dy == 0 else "guard_mid"
                elif dy <= -4:
                    key = "head_edge"
                elif dy >= 4:
                    key = "head_shd"
                else:
                    key = base_key
                plot(ox, dy, key)
        plot(-20, 0, "head_edge")
        plot(-21, 0, "head_hi")

    elif orientation in ("down", "up"):
        step = 1 if orientation == "down" else -1
        if draw_grip:
            for k in range(0, 5):
                layer.p(hx, hy - k * step, skin["grip_hi"] if k % 2 == 0 else skin["grip_mid"])
                layer.p(hx + 1, hy - k * step, skin["grip_shd"])
        layer.p(hx, hy - 5 * step, skin["guard_hi"])
        layer.p(hx + 1, hy - 5 * step, skin["guard_shd"])
        for i in range(1, 14):
            by = hy + i * step
            layer.p(hx, by, skin["haft_hi"])
            layer.p(hx + 1, by, skin["haft_shd"])
        cy = hy + 14 * step
        for ox, key in ((-1, "guard_hi"), (0, "guard_mid"), (1, "guard_shd")):
            layer.p(hx + ox, cy, skin[key])
        for dist, base_key in (
            (15, "head_mid"),
            (16, "head_hi"),
            (17, "head_hi"),
            (18, "head_hi"),
            (19, "head_mid"),
        ):
            by = hy + dist * step
            for ox in range(-5, 6):
                if abs(ox) == 5 and dist in (15, 19):
                    continue
                if dist in (16, 17) and ox in (0, 1):
                    key = "guard_hi" if ox == 0 else "guard_mid"
                elif ox <= -4:
                    key = "head_edge"
                elif ox >= 4:
                    key = "head_shd"
                else:
                    key = base_key
                layer.p(hx + ox, by, skin[key])
        layer.p(hx, hy + 20 * step, skin["head_edge"])
        layer.p(hx, hy + 21 * step, skin["head_hi"])

    else:
        raise ValueError(f"Unsupported warhammer orientation {orientation!r}")

    c.composite_layer(add_selective_outline(layer.img, skin["out_metal"]))


def _norm_angle_diff(a, start_deg, sweep_deg):
    """Return normalized progress t in [0, 1] along directed arc from start_deg by sweep_deg, or None."""
    if sweep_deg > 0:
        d = (a - start_deg) % 360.0
        if d <= sweep_deg:
            return d / sweep_deg
    else:
        d = (start_deg - a) % 360.0
        if d <= -sweep_deg:
            return d / (-sweep_deg)
    return None


def draw_slash_smear(
    c,
    center_xy,
    rx,
    ry,
    start_deg,
    sweep_deg,
    max_thickness,
    skin,
    mode="active",
):
    """
    Draw a crisp pixel-art tapered crescent smear arc on an integer grid.
    Angle convention: 0 deg = +X (right), 90 deg = +Y (down), 180 deg = -X (left), 270 deg = -Y (up).
    sweep_deg > 0 sweeps clockwise; sweep_deg < 0 sweeps counter-clockwise.
    t=0 is trailing tip, t=1 is leading weapon edge.
    """
    cx, cy = center_xy
    min_x = int(math.floor(cx - rx - 2))
    max_x = int(math.ceil(cx + rx + 2))
    min_y = int(math.floor(cy - ry - 2))
    max_y = int(math.ceil(cy + ry + 2))

    for y in range(min_y, max_y + 1):
        for x in range(min_x, max_x + 1):
            nx = (x - cx) / rx
            ny = (y - cy) / ry
            r_norm = math.hypot(nx, ny)
            if r_norm > 1.03 or r_norm < 0.25:
                continue

            ang = math.degrees(math.atan2(ny, nx)) % 360.0
            t = _norm_angle_diff(ang, start_deg % 360.0, sweep_deg)
            if t is None:
                continue

            # Tapered crescent thickness: razor tail at t=0 -> peak around t=0.82 -> crisp edge at t=1.0
            if t < 0.85:
                thick_factor = (t / 0.85) ** 0.85
            else:
                thick_factor = 1.0 - 0.35 * ((t - 0.85) / 0.15)
            local_thick = max(1.0, max_thickness * thick_factor)

            # Convert radial distance from outer edge into pixel units
            dist_from_outer = (1.0 - r_norm) * ((rx + ry) * 0.5)
            if dist_from_outer < -0.35 or dist_from_outer > local_thick:
                continue

            if mode == "active":
                if t >= 0.88 and dist_from_outer <= 2.2:
                    col = skin["slash_hi"]
                elif dist_from_outer <= 1.3 and t >= 0.30:
                    col = skin["slash_hi"]
                elif t >= 0.42 and dist_from_outer <= local_thick * 0.68:
                    col = skin["slash_mid"]
                else:
                    col = skin["slash_tail"]
                c.blend_p(x, y, col)
            else:
                # Subtle ghost trail on Col 6 extension
                if t >= 0.20 and dist_from_outer <= local_thick * 0.85:
                    c.blend_p(x, y, skin["slash_ghost"])


# Nut-to-prod distance for the front/back crossbow. Deep enough that a cocked
# string reads as a V, and the quarrel sticks out past the lath.
_PROD_REACH = 6


def _line(layer, x0, y0, x1, y1, col):
    """Bresenham line on a canvas-like object with a .p(x, y, col) method."""
    x0, y0, x1, y1 = int(x0), int(y0), int(x1), int(y1)
    dx = abs(x1 - x0)
    dy = abs(y1 - y0)
    sx = 1 if x0 < x1 else -1
    sy = 1 if y0 < y1 else -1
    err = dx - dy
    while True:
        layer.p(x0, y0, col)
        if x0 == x1 and y0 == y1:
            break
        e2 = 2 * err
        if e2 > -dy:
            err -= dy
            x0 += sx
        if e2 < dx:
            err += dx
            y0 += sy


def _outlined(c, layer, outline_col):
    c.composite_layer(add_selective_outline(layer.img, outline_col))


def _layer(c):
    return Canvas(c.w, c.h, c.ox, c.oy)


def draw_crossbow(
    c, ax, ay, orientation, skin, state="cocked", bolt="nocked", parts="all", stock_len=6
):
    """
    Draw a light hunting crossbow anchored at the nut (ax, ay).

    orientation: "left", "right", "down" (toward the viewer), "up" (away).
    state: "cocked" (string back at the nut), "fired" (string at the prod), "vibrate".
    bolt: "nocked" or "none".
    parts: "all", "stock" (tiller only, for drawing behind the body), or "front"
    (prod, string, bolt — drawn in front of the body).
    stock_len: tiller length in pixels for the front and back views.
    """
    ax, ay = int(ax), int(ay)
    draw_stock = parts in ("all", "stock")
    draw_front = parts in ("all", "front")

    wood = _layer(c)
    metal = _layer(c)
    quarrel = _layer(c)

    if orientation == "right":
        # Mirror the left geometry around the nut. Both layers share the pivot.
        wood_d, metal_d, quarrel_d = _XMirror(wood, ax), _XMirror(metal, ax), _XMirror(quarrel, ax)
        _xbow_side(wood_d, metal_d, quarrel_d, ax, ay, skin, state, bolt, draw_stock, draw_front)
        string_pts = _xbow_side_string(ax, ay, state, draw_front)
        string_pts = [(2 * ax - x, y) for x, y in string_pts]
        spark_at = _xbow_side_spark(ax, ay)
        spark_at = (2 * ax - spark_at[0], spark_at[1]) if spark_at else None
    elif orientation == "left":
        _xbow_side(wood, metal, quarrel, ax, ay, skin, state, bolt, draw_stock, draw_front)
        string_pts = _xbow_side_string(ax, ay, state, draw_front)
        spark_at = _xbow_side_spark(ax, ay)
    elif orientation == "down":
        _xbow_facing(
            wood, metal, quarrel, ax, ay, skin, state, bolt, draw_stock, draw_front, face=1, stock_len=stock_len
        )
        string_pts = _xbow_facing_string(ax, ay, state, draw_front, face=1)
        spark_at = _xbow_facing_spark(ax, ay, face=1)
    elif orientation == "up":
        _xbow_facing(
            wood, metal, quarrel, ax, ay, skin, state, bolt, draw_stock, draw_front, face=-1, stock_len=stock_len
        )
        string_pts = _xbow_facing_string(ax, ay, state, draw_front, face=-1)
        spark_at = _xbow_facing_spark(ax, ay, face=-1)
    else:
        raise ValueError(f"unknown crossbow orientation {orientation!r}")

    if draw_stock:
        _outlined(c, wood, skin["out_wood"])
    if draw_stock or draw_front:
        _outlined(c, metal, skin["out_metal"])

    if draw_front:
        string_col = skin["string_hi"] if state in ("fired", "vibrate") else skin["string"]
        for x, y in string_pts:
            c.p(x, y, string_col)
        if state == "cocked":
            # Keep the brass nut visible where the two string limbs meet.
            c.p(ax, ay, skin["brass_hi"])
        if bolt == "nocked":
            _outlined(c, quarrel, skin["out_wood"])
        if state == "fired":
            _draw_xbow_muzzle_burst(c, ax, ay, orientation, skin, mode="fired")
        elif state == "vibrate":
            _draw_xbow_muzzle_burst(c, ax, ay, orientation, skin, mode="vibrate")


def _draw_xbow_muzzle_burst(c, ax, ay, orientation, skin, mode="fired"):
    """Draw a directional kinetic release snap + air streak (or fading wisp) at the crossbow muzzle."""
    px = ax - 12
    if orientation in ("left", "right"):
        sign = -1 if orientation == "left" else 1
        mx = (px - 3) if orientation == "left" else (2 * ax - (px - 3))
        my = ay - 1
        if mode == "fired":
            c.p(mx, my, skin["spark"])
            c.p(mx + sign, my, skin["spark"])
            c.p(mx, my - 1, skin["spark"])
            c.p(mx, my + 1, skin["spark"])
            c.blend_p(mx + 2 * sign, my, skin["spark_mid"])
            c.blend_p(mx + 3 * sign, my, skin["spark_mid"])
            c.blend_p(mx + 4 * sign, my, skin["streak"])
            c.blend_p(mx + 5 * sign, my, skin["streak"])
            c.blend_p(mx + sign, my - 2, skin["streak"])
            c.blend_p(mx + sign, my + 2, skin["streak"])
        else:
            c.blend_p(mx + 2 * sign, my, skin["streak"])
            c.blend_p(mx + 3 * sign, my, skin["streak"])
    else:
        face = 1 if orientation == "down" else -1
        my = ay + (_PROD_REACH + 2) * face
        if mode == "fired":
            c.p(ax, my + face, skin["spark"])
            c.p(ax, my + 2 * face, skin["spark"])
            c.p(ax - 1, my + face, skin["spark"])
            c.p(ax + 1, my + face, skin["spark"])
            c.blend_p(ax, my + 3 * face, skin["spark_mid"])
            c.blend_p(ax, my + 4 * face, skin["spark_mid"])
            c.blend_p(ax, my + 5 * face, skin["streak"])
            c.blend_p(ax - 2, my + 2 * face, skin["streak"])
            c.blend_p(ax + 2, my + 2 * face, skin["streak"])
        else:
            c.blend_p(ax, my + 3 * face, skin["streak"])
            c.blend_p(ax, my + 4 * face, skin["streak"])


class _XMirror:
    """Flip x around a pivot so the left-facing crossbow becomes right-facing."""

    def __init__(self, canvas, pivot):
        self.canvas = canvas
        self.pivot = pivot

    def p(self, x, y, col):
        self.canvas.p(2 * self.pivot - int(x), y, col)


def _xbow_side(wood, metal, quarrel, ax, ay, skin, state, bolt, draw_stock, draw_front):
    """Left-facing crossbow. +x is behind the shooter, -x is the muzzle.

    The prod is a short vertical lath in front of the chest. The quarrel sits
    one pixel above the tiller so the two outlines do not fuse into a blob.
    """
    px = ax - 12

    if draw_stock:
        for x in range(px + 2, ax + 6):
            wood.p(x, ay, skin["wood_hi"])
            wood.p(x, ay + 1, skin["wood_mid"])
        wood.p(ax + 5, ay - 1, skin["wood_shd"])
        wood.p(ax + 4, ay - 1, skin["wood_mid"])
        wood.p(ax + 6, ay, skin["wood_shd"])
        wood.p(ax + 6, ay + 1, skin["wood_deep"])
        # Brass nut and trigger, under the tiller.
        metal.p(ax, ay, skin["brass_hi"])
        metal.p(ax, ay + 2, skin["brass_hi"])
        metal.p(ax + 1, ay + 2, skin["brass_shd"])

    if not draw_front:
        return

    # Straight steel prod. Tips kick back toward the shoulder one pixel.
    for y in range(ay - 4, ay + 5):
        metal.p(px, y, skin["prod_edge"] if y in (ay, ay + 1) else skin["prod_hi"])
        metal.p(px + 1, y, skin["prod_shd"])
    metal.p(px + 2, ay - 5, skin["prod_edge"])
    metal.p(px + 1, ay - 5, skin["prod_hi"])
    metal.p(px + 2, ay + 5, skin["prod_edge"])
    metal.p(px + 1, ay + 5, skin["prod_hi"])

    # Stirrup past the muzzle.
    metal.p(px - 2, ay, skin["brass_hi"])
    metal.p(px - 2, ay + 1, skin["brass_shd"])

    if bolt == "nocked":
        by = ay - 2
        quarrel.p(px - 4, by, skin["prod_edge"])
        quarrel.p(px - 3, by, skin["prod_hi"])
        for x in range(px - 2, ax - 1):
            quarrel.p(x, by, skin["bolt_shaft"])
        quarrel.p(ax - 2, by - 1, skin["fletch"])
        quarrel.p(ax - 1, by - 1, skin["fletch_shd"])
        quarrel.p(ax - 1, by, skin["fletch"])


def _xbow_side_string(ax, ay, state, draw_front):
    if not draw_front:
        return []
    px = ax - 12
    pts = []
    if state == "cocked":
        _collect_line(pts, px, ay - 4, ax, ay)
        _collect_line(pts, px, ay + 4, ax, ay)
    else:
        # String home against the prod. A vibrate is the middle of each limb
        # kicked one pixel back, not a sawtooth.
        for y in range(ay - 4, ay + 5):
            if y in (ay, ay + 1):
                continue
            kick = 1 if state == "vibrate" and abs(y - ay) in (2, 3) else 0
            pts.append((px + 1 + kick, y))
    return pts


def _xbow_side_spark(ax, ay):
    return (ax - 17, ay - 2)


def _xbow_facing(wood, metal, quarrel, ax, ay, skin, state, bolt, draw_stock, draw_front, face, stock_len):
    """
    Front (face=+1, bolt flies +y) or back (face=-1, bolt flies -y).
    The prod is a horizontal lath. The tiller runs from the nut toward the shooter.
    """
    # Shooter is opposite the muzzle: -y when firing down, +y when firing up.
    back = -face
    prod_y = ay + _PROD_REACH * face

    if draw_stock:
        for i in range(0, stock_len):
            y = ay + i * back
            wood.p(ax - 1, y, skin["wood_hi"])
            wood.p(ax, y, skin["wood_mid"])
            wood.p(ax + 1, y, skin["wood_shd"])
        butt_y = ay + stock_len * back
        wood.p(ax - 1, butt_y, skin["wood_shd"])
        wood.p(ax, butt_y, skin["wood_mid"])
        wood.p(ax + 1, butt_y, skin["wood_deep"])
        metal.p(ax, ay + face, skin["brass_hi"])
        # Trigger sits on the viewer's right, one pixel toward the shooter.
        metal.p(ax + 2, ay + back, skin["brass_shd"])

    if not draw_front:
        return

    # Horizontal prod. Steel, not white — the string is the bright part.
    # Tips hook back toward the shooter.
    for x in range(ax - 7, ax + 8):
        metal.p(x, prod_y, skin["prod_hi"])
        metal.p(x, prod_y + face, skin["prod_shd"])
    metal.p(ax, prod_y, skin["prod_edge"])
    metal.p(ax - 8, prod_y - face, skin["prod_edge"])
    metal.p(ax - 9, prod_y - 2 * face, skin["prod_hi"])
    metal.p(ax + 8, prod_y - face, skin["prod_edge"])
    metal.p(ax + 9, prod_y - 2 * face, skin["prod_hi"])
    # Stirrup split around the bolt's path.
    muzzle_y = prod_y + 2 * face
    metal.p(ax - 1, muzzle_y, skin["brass_hi"])
    metal.p(ax + 1, muzzle_y, skin["brass_shd"])

    if bolt == "nocked":
        quarrel.p(ax - 1, ay + 2 * face, skin["fletch"])
        quarrel.p(ax + 1, ay + 2 * face, skin["fletch_shd"])
        # Shaft runs through the prod and hangs past it so the point reads.
        for i in range(3, _PROD_REACH + 5):
            quarrel.p(ax, ay + i * face, skin["bolt_shaft"])
        quarrel.p(ax, ay + (_PROD_REACH + 5) * face, skin["prod_hi"])
        quarrel.p(ax, ay + (_PROD_REACH + 6) * face, skin["prod_edge"])


def _xbow_facing_string(ax, ay, state, draw_front, face):
    if not draw_front:
        return []
    prod_y = ay + _PROD_REACH * face
    pts = []
    if state == "cocked":
        _collect_line(pts, ax - 9, prod_y, ax, ay)
        _collect_line(pts, ax + 9, prod_y, ax, ay)
    else:
        # Straight string on the shooter side of the lath. Vibrate bows the
        # center back toward the nut so the oscillation reads clearly.
        string_y = prod_y - face
        for x in range(ax - 8, ax + 9):
            dist = abs(x - ax)
            if state == "vibrate" and dist <= 2:
                pull = -2 * face
            elif state == "vibrate" and dist <= 5:
                pull = -face
            else:
                pull = 0
            pts.append((x, string_y + pull))
    return pts


def _xbow_facing_spark(ax, ay, face):
    return (ax, ay + (_PROD_REACH + 4) * face)


def _collect_line(pts, x0, y0, x1, y1):
    x0, y0, x1, y1 = int(x0), int(y0), int(x1), int(y1)
    dx = abs(x1 - x0)
    dy = abs(y1 - y0)
    sx = 1 if x0 < x1 else -1
    sy = 1 if y0 < y1 else -1
    err = dx - dy
    while True:
        pts.append((x0, y0))
        if x0 == x1 and y0 == y1:
            break
        e2 = 2 * err
        if e2 > -dy:
            err -= dy
            x0 += sx
        if e2 < dx:
            err += dx
            y0 += sy


# Quarrel drawn as (distance behind the tip, offset from the center line, ink).
# Offset 0 is the lit side. A broadhead, a 2px shaft, and two vanes.
_QUARREL = (
    (0, 0, "tip"),
    (1, -1, "edge"),
    (1, 0, "tip"),
    (1, 1, "steel"),
    (2, -1, "edge"),
    (2, 0, "edge"),
    (2, 1, "steel"),
    (3, -1, "steel"),
    (3, 0, "steel"),
    (3, 1, "steel_shd"),
    (4, -1, "brass"),
    (4, 0, "brass"),
    (4, 1, "brass_shd"),
    (5, 0, "wood_hi"),
    (5, 1, "wood"),
    (6, 0, "wood_hi"),
    (6, 1, "wood_shd"),
    (7, 0, "wood"),
    (7, 1, "wood_shd"),
    (8, 0, "wood_hi"),
    (8, 1, "wood"),
    (9, 0, "wood"),
    (9, 1, "wood_shd"),
    (10, 0, "wood_deep"),
    (10, 1, "wood_deep"),
    (8, -2, "fletch"),
    (9, -2, "fletch"),
    (9, -1, "fletch"),
    (10, -2, "fletch_shd"),
    (10, -1, "fletch"),
    (11, -1, "fletch_shd"),
    (8, 2, "fletch"),
    (9, 2, "fletch"),
    (10, 2, "fletch_shd"),
    (10, 3, "fletch"),
    (11, 2, "fletch_shd"),
)


def draw_quarrel(c, tip_x, tip_y, direction, skin):
    """A short crossbow bolt. (tip_x, tip_y) is the steel point."""
    ink = {
        "tip": skin["prod_edge"],
        "edge": skin["prod_hi"],
        "steel": skin["prod_mid"],
        "steel_shd": skin["prod_shd"],
        "brass": skin["brass_hi"],
        "brass_shd": skin["brass_shd"],
        "wood_hi": skin["bolt_shaft"],
        "wood": skin["wood_mid"],
        "wood_shd": skin["bolt_shd"],
        "wood_deep": skin["wood_deep"],
        "fletch": skin["fletch"],
        "fletch_shd": skin["fletch_shd"],
    }
    tip_x, tip_y = int(tip_x), int(tip_y)
    layer = _layer(c)
    for back, off, key in _QUARREL:
        if direction == "right":
            x, y = tip_x - back, tip_y + off
        elif direction == "left":
            x, y = tip_x + back, tip_y + off
        elif direction == "down":
            x, y = tip_x + off, tip_y - back
        elif direction == "up":
            x, y = tip_x + off, tip_y + back
        else:
            raise ValueError(direction)
        layer.p(x, y, ink[key])
    _outlined(c, layer, skin["out_wood"])
