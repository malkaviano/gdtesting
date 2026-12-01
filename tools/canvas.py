"""Pixel-art canvas with local coordinate origin offset, alpha blending, and selective outlining."""

from PIL import Image
from palette import T


def _alpha_over(dst, src):
    """Composite RGBA tuple src over RGBA tuple dst."""
    sa = src[3]
    if sa == 0:
        return dst
    if sa == 255 or dst[3] == 0:
        return src
    da = dst[3]
    inv_sa = 255 - sa
    out_a = sa + (da * inv_sa + 127) // 255
    if out_a == 0:
        return T
    r = (src[0] * sa * 255 + dst[0] * da * inv_sa) // (out_a * 255)
    g = (src[1] * sa * 255 + dst[1] * da * inv_sa) // (out_a * 255)
    b = (src[2] * sa * 255 + dst[2] * da * inv_sa) // (out_a * 255)
    return (r, g, b, out_a)


class Canvas:
    """RGBA pixel canvas translating local 32x32 character coordinates by (ox, oy)."""

    def __init__(self, w=64, h=64, ox=16, oy=16):
        self.w = w
        self.h = h
        self.ox = ox
        self.oy = oy
        self.img = Image.new("RGBA", (w, h), T)
        self.px = self.img.load()

    def p(self, x, y, col):
        if col is None:
            return
        cx = int(x) + self.ox
        cy = int(y) + self.oy
        if 0 <= cx < self.w and 0 <= cy < self.h:
            self.px[cx, cy] = col

    def blend_p(self, x, y, col):
        if col is None or col[3] == 0:
            return
        cx = int(x) + self.ox
        cy = int(y) + self.oy
        if 0 <= cx < self.w and 0 <= cy < self.h:
            self.px[cx, cy] = _alpha_over(self.px[cx, cy], col)

    def hline(self, x1, x2, y, col):
        if x1 > x2:
            x1, x2 = x2, x1
        for x in range(int(x1), int(x2) + 1):
            self.p(x, y, col)

    def vline(self, x, y1, y2, col):
        if y1 > y2:
            y1, y2 = y2, y1
        for y in range(int(y1), int(y2) + 1):
            self.p(x, y, col)

    def rect(self, x1, y1, x2, y2, col):
        if y1 > y2:
            y1, y2 = y2, y1
        for y in range(int(y1), int(y2) + 1):
            self.hline(x1, x2, y, col)

    def composite_layer(self, layer_img):
        self.img.alpha_composite(layer_img)
        self.px = self.img.load()


def add_selective_outline(img, outline_col):
    """Paint a 1px 4-connected outline around opaque pixels (alpha >= 200) on a copy of img."""
    w, h = img.size
    src = img.copy()
    spx = src.load()
    out = img.copy()
    opx = out.load()

    for y in range(h):
        for x in range(w):
            if spx[x, y][3] != 0:
                continue
            for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                if 0 <= nx < w and 0 <= ny < h and spx[nx, ny][3] >= 200:
                    opx[x, y] = outline_col
                    break
    return out
