"""
pixkit - tiny hard-edged pixel-art toolkit for friend.exe art direction.

Artwork is drawn as *semantic role maps*, not colours:

    role   (uint8)  palette role index 0..15, 255 = transparent
    corder (uint8)  contamination order: 0 = first pixel to take PlayPal's colour, 255 = last
    rorder (uint8)  reveal order for geometry overlays: 0 = always shown, 1..255 = shown once
                    the "geometry" control passes that value

Exported PNG encoding (read by Assets/ArtDirection/Shaders/PaletteMap.shader):
    R = role * 16 + 8   G = corder   B = rorder   A = 0 / 255

No anti-aliasing anywhere: every edge is stair-stepped on purpose.
Deterministic: all randomness goes through seeded numpy Generators.
"""
import json
import math
import os

import numpy as np
from PIL import Image, ImageDraw

T = 255  # transparent role

# -----------------------------------------------------------------------------
# role tables (must match PaletteProfile.cs)
# -----------------------------------------------------------------------------
ENV_ROLES = ["void", "bg", "bg_light", "env_dark", "env", "env_light", "subj_dark", "subj",
             "subj_light", "human", "human_light", "pal", "pal_light", "highlight", "ink", "warn"]
CHAR_ROLES = ["ink", "skin_dark", "skin", "skin_light", "hair_dark", "hair", "a_dark", "a",
              "b_dark", "b", "accent", "eye_white", "feature", "mouth", "pal", "highlight"]
E = {n: i for i, n in enumerate(ENV_ROLES)}
C = {n: i for i, n in enumerate(CHAR_ROLES)}

BAYER4 = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]], dtype=np.float32) / 16.0


def hex2rgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


class Canvas:
    def __init__(self, w, h, fill=T):
        self.w, self.h = w, h
        self.role = np.full((h, w), fill, np.uint8)
        self.corder = np.full((h, w), 255, np.uint8)
        self.rorder = np.zeros((h, w), np.uint8)
        self._reveal = 0          # current reveal order applied to drawn pixels

    # ------------------------------------------------------------ masks
    def blank(self):
        return np.zeros((self.h, self.w), bool)

    def _mask_from(self, draw_fn):
        im = Image.new("1", (self.w, self.h), 0)
        draw_fn(ImageDraw.Draw(im))
        return np.array(im, dtype=bool)

    def m_rect(self, x0, y0, x1, y1):
        m = self.blank()
        m[max(0, y0):max(0, y1 + 1), max(0, x0):max(0, x1 + 1)] = True
        return m

    def m_poly(self, pts):
        pts = [(int(round(x)), int(round(y))) for x, y in pts]
        return self._mask_from(lambda d: d.polygon(pts, fill=1, outline=1))

    def m_ellipse(self, cx, cy, rx, ry):
        """Pixel-centred ellipse test - symmetric, chunky, no AA."""
        yy, xx = np.mgrid[0:self.h, 0:self.w]
        return ((xx - cx) / max(rx, 0.01)) ** 2 + ((yy - cy) / max(ry, 0.01)) ** 2 <= 1.0

    def m_line(self, pts, width=1):
        pts = [(int(round(x)), int(round(y))) for x, y in pts]
        return self._mask_from(lambda d: d.line(pts, fill=1, width=width))

    def m_blob(self, cx, cy, rx, ry, wobble=0.12, n=18, seed=0):
        """Organic, slightly lumpy closed shape."""
        rng = np.random.default_rng(seed)
        pts = []
        for i in range(n):
            a = 2 * math.pi * i / n
            k = 1 + rng.uniform(-wobble, wobble)
            pts.append((cx + math.cos(a) * rx * k, cy + math.sin(a) * ry * k))
        return self.m_poly(pts)

    # ------------------------------------------------------------ painting
    def put(self, mask, role):
        mask = mask & np.ones_like(mask)
        self.role[mask] = role
        self.rorder[mask] = self._reveal
        return mask

    def rect(self, x0, y0, x1, y1, role, outline=None):
        return self.shape(self.m_rect(x0, y0, x1, y1), role, outline)

    def poly(self, pts, role, outline=None):
        return self.shape(self.m_poly(pts), role, outline)

    def ellipse(self, cx, cy, rx, ry, role, outline=None):
        return self.shape(self.m_ellipse(cx, cy, rx, ry), role, outline)

    def line(self, pts, role, width=1):
        return self.put(self.m_line(pts, width), role)

    def px(self, x, y, role):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.role[y, x] = role
            self.rorder[y, x] = self._reveal

    def shape(self, mask, role, outline=None, inner=False):
        """Fill mask; optional 1px outline drawn *inside* the mask edge (keeps silhouettes exact)."""
        self.put(mask, role)
        if outline is not None:
            self.put(edge(mask), outline)
        return mask

    def dither(self, mask, role, level, offset=(0, 0)):
        """Ordered (Bayer 4x4) dither of `role` over mask at coverage level 0..1."""
        yy, xx = np.mgrid[0:self.h, 0:self.w]
        th = BAYER4[(yy + offset[1]) % 4, (xx + offset[0]) % 4]
        lv = level if np.ndim(level) else np.full((self.h, self.w), level, np.float32)
        self.put(mask & (th < lv), role)

    def recolor(self, mask, frm, to):
        m = mask & (self.role == frm)
        self.role[m] = to

    def stamp(self, other, x, y):
        """Paste another canvas (transparent pixels skipped)."""
        h, w = other.h, other.w
        for j in range(h):
            yy = y + j
            if not 0 <= yy < self.h:
                continue
            for i in range(w):
                xx = x + i
                if 0 <= xx < self.w and other.role[j, i] != T:
                    self.role[yy, xx] = other.role[j, i]
                    self.rorder[yy, xx] = self._reveal

    def reveal(self, order):
        """Pixels drawn after this call appear when the geometry control passes `order` (0 = always)."""
        self._reveal = int(order)
        return self

    # ------------------------------------------------------------ text (3x5 pixel font)
    def text(self, x, y, s, role, wobble_seed=None):
        rng = np.random.default_rng(wobble_seed) if wobble_seed is not None else None
        cx = x
        for ch in s.upper():
            g = FONT.get(ch)
            if g is None:
                cx += 4
                continue
            dy = int(rng.integers(-1, 2)) if rng is not None else 0
            for j, row in enumerate(g):
                for i, c in enumerate(row):
                    if c == "#":
                        self.px(cx + i, y + j + dy, role)
            cx += len(g[0]) + 1
        return cx

    # ------------------------------------------------------------ orders
    def set_corder_radial(self, ox, oy, noise=0.18, seed=1, scale=None, mask=None):
        """Contamination spreads outward from (ox, oy) with a little organic noise."""
        yy, xx = np.mgrid[0:self.h, 0:self.w].astype(np.float32)
        d = np.sqrt((xx - ox) ** 2 + ((yy - oy) * 1.15) ** 2)
        scale = scale or d.max()
        rng = np.random.default_rng(seed)
        n = _value_noise(self.w, self.h, 6, rng) * noise
        v = np.clip(d / scale * (1 - noise) + n, 0, 1)
        v = (v * 254).astype(np.uint8)
        if mask is None:
            self.corder[:] = v
        else:
            self.corder[mask] = v[mask]

    def export(self, path):
        a = np.zeros((self.h, self.w, 4), np.uint8)
        vis = self.role != T
        a[..., 0] = np.where(vis, self.role.astype(np.int32) * 16 + 8, 0)
        a[..., 1] = np.where(vis, self.corder, 0)
        a[..., 2] = np.where(vis, self.rorder, 0)
        a[..., 3] = np.where(vis, 255, 0)
        os.makedirs(os.path.dirname(path), exist_ok=True)
        Image.fromarray(a, "RGBA").save(path)

    def render(self, palette, geometry=1.0, contamination=0.0, contam_palette=None):
        """Preview with real colours (palette = list of 16 hex)."""
        pal = np.array([hex2rgb(c) for c in palette], np.uint8)
        cp = np.array([hex2rgb(c) for c in contam_palette], np.uint8) if contam_palette else pal
        out = np.zeros((self.h, self.w, 4), np.uint8)
        vis = (self.role != T) & (self.rorder <= int(geometry * 255))
        r = np.where(vis, self.role, 0)
        yy, xx = np.mgrid[0:self.h, 0:self.w]
        band = (BAYER4[yy % 4, xx % 4] - 0.5) * 16.0       # dithered frontier (matches PaletteMap.shader)
        use_c = vis & (self.corder.astype(np.float32) + band < contamination * 263 - 4)
        out[..., :3] = np.where(use_c[..., None], cp[r], pal[r])
        out[..., 3] = np.where(vis, 255, 0)
        return Image.fromarray(out, "RGBA")


def edge(mask):
    """Inner 1px edge of a boolean mask (4-neighbour)."""
    m = mask
    pad = np.pad(m, 1, constant_values=False)
    inner = pad[:-2, 1:-1] & pad[2:, 1:-1] & pad[1:-1, :-2] & pad[1:-1, 2:]
    return m & ~inner


def outer_edge(mask):
    pad = np.pad(mask, 1, constant_values=False)
    grown = pad[:-2, 1:-1] | pad[2:, 1:-1] | pad[1:-1, :-2] | pad[1:-1, 2:] | mask
    return grown & ~mask


def _value_noise(w, h, cell, rng):
    gw, gh = w // cell + 2, h // cell + 2
    g = rng.random((gh, gw)).astype(np.float32)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    fx, fy = xx / cell, yy / cell
    x0, y0 = fx.astype(int), fy.astype(int)
    tx, ty = fx - x0, fy - y0
    tx, ty = tx * tx * (3 - 2 * tx), ty * ty * (3 - 2 * ty)
    a = g[y0, x0] * (1 - tx) + g[y0, x0 + 1] * tx
    b = g[y0 + 1, x0] * (1 - tx) + g[y0 + 1, x0 + 1] * tx
    return a * (1 - ty) + b * ty


def upscale(img, k):
    return img.resize((img.width * k, img.height * k), Image.NEAREST)


def load_palettes(path):
    with open(path) as f:
        return json.load(f)


# -----------------------------------------------------------------------------
# 3x5 pixel font (original)
# -----------------------------------------------------------------------------
_F = """
A .#. #.# ### #.# #.#
B ##. #.# ##. #.# ##.
C .## #.. #.. #.. .##
D ##. #.# #.# #.# ##.
E ### #.. ##. #.. ###
F ### #.. ##. #.. #..
G .## #.. #.# #.# .##
H #.# #.# ### #.# #.#
I ### .#. .#. .#. ###
J ..# ..# ..# #.# .#.
K #.# #.# ##. #.# #.#
L #.. #.. #.. #.. ###
M #.# ### ### #.# #.#
N ##. #.# #.# #.# #.#
O .#. #.# #.# #.# .#.
P ##. #.# ##. #.. #..
Q .#. #.# #.# ##. .##
R ##. #.# ##. #.# #.#
S .## #.. .#. ..# ##.
T ### .#. .#. .#. .#.
U #.# #.# #.# #.# ###
V #.# #.# #.# #.# .#.
W #.# #.# ### ### #.#
X #.# #.# .#. #.# #.#
Y #.# #.# .#. .#. .#.
Z ### ..# .#. #.. ###
0 ### #.# #.# #.# ###
1 .#. ##. .#. .#. ###
2 ##. ..# .#. #.. ###
3 ##. ..# .#. ..# ##.
4 #.# #.# ### ..# ..#
5 ### #.. ##. ..# ##.
6 .## #.. ### #.# ###
7 ### ..# .#. .#. .#.
8 ### #.# ### #.# ###
9 ### #.# ### ..# ##.
. ... ... ... ... .#.
% #.. ..# .#. #.. ..#
_ ... ... ... ... ###
- ... ... ### ... ...
: ... .#. ... .#. ...
"""
FONT = {}
for _line in _F.strip().splitlines():
    _k, *_rows = _line.split()
    FONT[_k] = _rows
