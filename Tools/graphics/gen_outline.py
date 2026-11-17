"""
Outline Horror / Hidden Details artwork for the art-direction playground (experimental, nothing here is canon).

    Sprites/Environments/outline_dinner_cam_bg.png   silhouette layer behind the characters  (320x180)
    Sprites/Environments/outline_dinner_cam_fg.png   table + plates in front of them           (320x180)
    Sprites/Environments/outline_board_floor.png     floor line for the mirror study         (320x180)
    Sprites/Environments/hidden_panel_a.png / _b.png crops of the security-camera dinner room (160x90), for the
                                                     "visible vs nearly invisible" board
    Sprites/Hidden/egg_*.png                         environmental Easter eggs
    Sprites/Environments/dinner_high_bg/_fg.png      refinement: a higher, wider security camera (427x240, 3x), expressive
    Sprites/Environments/outline_dinner_high_*.png   ... and its silhouette layers

Outline art is a plain *silhouette map*: every drawn pixel is solid (role SU); PaletteMap.shader's outline mode keeps only
the inner edge in a thin colour and fills the inside near-black. Role INK pixels are deliberate interior lines
(window mullions, clock hands) and are drawn in the outline colour.

Easter eggs are white sprites whose *alpha* is the tone (1.0 / 0.65 / 0.35). The game tints them black or white at a few
percent opacity (HiddenDetail.cs), so they stay a faint shift on whatever surface they sit on - any wall, any palette.

Usage:  .venv/bin/python Tools/graphics/gen_outline.py [--preview DIR]
"""
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gen_environments as GE  # noqa: E402
from pixkit import Canvas, E, T, edge, load_palettes, upscale  # noqa: E402

HERE = os.path.dirname(os.path.abspath(__file__))
SPR = os.path.join(os.path.dirname(os.path.dirname(HERE)), "Assets", "ArtDirection", "Sprites")
ENV_OUT = os.path.join(SPR, "Environments")
HID_OUT = os.path.join(SPR, "Hidden")

SOLID, INK = E["subj"], E["ink"]


# =============================================================================
# silhouette helpers
# =============================================================================
def solid(c, mask, gap=True):
    """Fill a silhouette. `gap` clears a 1px ring around it first so overlapping objects keep their own outline."""
    if gap:
        pad = np.pad(mask, 1, constant_values=False)
        ring = (pad[:-2, 1:-1] | pad[2:, 1:-1] | pad[1:-1, :-2] | pad[1:-1, 2:]) & ~mask
        c.role[ring] = T
    c.role[mask] = SOLID
    return mask


def hole(c, mask):
    """Cut a window through whatever is there (the outline then also traces the hole)."""
    c.role[mask] = T


# =============================================================================
# the dinner, as a silhouette study of GE.dinner_room (same coordinates)
# =============================================================================
def outline_dinner_bg():
    c = Canvas(320, 180)
    # wainscot rail + floor line: two thin shapes, not a wall (no fill, just structure)
    c.line([(0, 66), (319, 66)], SOLID)
    c.line([(0, 70), (319, 70)], SOLID)
    c.line([(0, 96), (319, 96)], SOLID)
    # doorway to the hall (left): a frame with the dark inside
    solid(c, c.m_rect(14, 16, 54, 96))
    hole(c, c.m_rect(17, 19, 51, 96))
    c.line([(60, 110), (10, 110)], SOLID)                     # the threshold, in perspective
    # picture frame (the family photo) + the three small heads inside it
    solid(c, c.m_rect(96, 20, 124, 42))
    hole(c, c.m_rect(98, 22, 122, 40))
    for hx, hy in ((105, 30), (111, 29), (116, 32)):
        solid(c, c.m_ellipse(hx, hy, 2.5, 2.5), gap=False)
    # window with a cross and a moon-less night
    solid(c, c.m_rect(232, 14, 292, 58))
    hole(c, c.m_rect(235, 17, 289, 55))
    c.rect(261, 17, 262, 55, INK)
    c.rect(235, 35, 289, 36, INK)
    # pendant lamp, clock
    c.line([(160, 22), (160, 28)], INK)
    solid(c, c.m_poly([(150, 28), (170, 28), (176, 38), (144, 38)]))
    solid(c, c.m_ellipse(160, 14, 7, 7))
    hole(c, c.m_ellipse(160, 14, 5, 5))
    c.line([(160, 14), (160, 10)], INK)
    c.line([(160, 14), (163, 15)], INK)
    # sideboard (right)
    solid(c, c.m_rect(276, 64, 318, 100))
    hole(c, c.m_rect(278, 66, 316, 98))
    c.line([(297, 66), (297, 98)], INK)
    # three chair backs (the people sit in front of these)
    for (x0, x1, y0) in ((60, 98, 54), (222, 260, 54), (140, 180, 64)):
        solid(c, c.m_rect(x0, y0, x1, y0 + 46))
        hole(c, c.m_rect(x0 + 3, y0 + 3, x1 - 3, y0 + 46))
    return c


def outline_dinner_fg():
    c = Canvas(320, 180)
    top = c.m_poly([(70, 98), (250, 98), (282, 150), (38, 150)])
    solid(c, top)
    solid(c, c.m_poly([(38, 150), (282, 150), (284, 160), (36, 160)]))
    for lx in (56, 262):
        solid(c, c.m_rect(lx, 161, lx + 3, 178))
    # place settings: three plates, glasses, the bowl
    for (cx, cy, rx) in ((92, 112, 13), (160, 122, 14), (228, 112, 13)):
        solid(c, c.m_ellipse(cx, cy, rx, 5))
    for (gx, gy) in ((112, 108), (184, 118), (206, 110)):
        solid(c, c.m_rect(gx, gy, gx + 4, gy + 7))
    solid(c, c.m_ellipse(160, 104, 10, 4))
    return c


def outline_board_floor():
    """The floor of the mirror study: one hard line; the reflection hangs below it."""
    c = Canvas(320, 180)
    c.line([(24, 78), (296, 78)], SOLID)
    for x in range(24, 297, 12):
        c.px(x, 80, INK)
        c.px(x + 6, 82, INK)
    return c


# =============================================================================
# hidden-detail panels: crops of the real dinner room, composited bg + chairs + table (no people)
# =============================================================================
def cam_composite():
    bg = GE.dinner_cam_bg()
    fg = GE.dinner_cam_fg()
    out = Canvas(320, 180, E["bg"])
    out.role[:] = bg.role
    out.corder[:] = bg.corder
    m = fg.role != T
    out.role[m] = fg.role[m]
    out.corder[m] = fg.corder[m]
    return out


def crop(c, x0, y0, w, h):
    o = Canvas(w, h)
    o.role[:] = c.role[y0:y0 + h, x0:x0 + w]
    o.corder[:] = c.corder[y0:y0 + h, x0:x0 + w]
    return o


# =============================================================================
# Easter eggs. Anchors/placements live in ArtDirectionSetup; these are the shapes.
# Tones: 1 = main, 2 = 0.65, 3 = 0.35
# =============================================================================
class Egg:
    """A tiny canvas whose roles 1..3 are tones; exported as white + tone alpha."""
    def __init__(self, w, h):
        self.c = Canvas(w, h)

    def export(self, path):
        a = np.zeros((self.c.h, self.c.w, 4), np.uint8)
        a[..., :3] = 255
        tone = {1: 255, 2: 166, 3: 89}
        for r, v in tone.items():
            a[self.c.role == r, 3] = v
        os.makedirs(os.path.dirname(path), exist_ok=True)
        Image.fromarray(a, "RGBA").save(path)
        return a


def egg_digits():
    """78920819 - the number from notes.txt, in the 3x5 font. One row, 31x5."""
    e = Egg(31, 5)
    e.c.text(0, 0, "78920819", 1)
    return e


def egg_portrait():
    """The family photo has a fourth person: Bahb's shoulder line is repeated a little to the right,
    and a head sits behind Mom. Painted in the photo's own tones (cam photo interior is 22x16)."""
    e = Egg(22, 16)
    e.c.put(e.c.m_ellipse(11, 7, 2.5, 2.5), 2)
    e.c.line([(8, 13), (14, 13)], 3)
    e.c.line([(8, 11), (8, 13)], 3)
    e.c.line([(14, 11), (14, 13)], 3)
    return e


def egg_smile_arc():
    """A smile in the wallpaper: a shallow arc of 'stripe' pixels, 15x4."""
    e = Egg(15, 4)
    pts = [(0, 0), (1, 1), (2, 2), (3, 2), (4, 3), (5, 3), (6, 3), (7, 3), (8, 3), (9, 3), (10, 3), (11, 2), (12, 2), (13, 1), (14, 0)]
    for x, y in pts:
        e.c.px(x, y, 1)
    return e


def egg_notes():
    """A folded napkin with three lines of 'writing': smile at dinner (just the shape of it). 13x9."""
    e = Egg(13, 9)
    e.c.rect(0, 0, 12, 8, 3)
    e.c.line([(2, 2), (10, 2)], 1)
    e.c.line([(2, 4), (8, 4)], 1)
    e.c.line([(2, 6), (10, 6)], 1)
    return e


def egg_calendar():
    """Wall calendar. Header 'FAMILY D:' then five days, each marked the same. 26x20."""
    e = Egg(26, 20)
    e.c.rect(0, 0, 25, 19, 3)
    e.c.text(1, 1, "FAMILY D:", 1)
    for i in range(5):
        x = 2 + i * 4
        e.c.rect(x, 9, x + 2, 11, 2)
        e.c.rect(x, 14, x + 2, 16, 2)
        e.c.px(x + 1, 10, 1)
    return e


def egg_drawing(day):
    """Bahb's crayon drawing of the family. Proportions get artificial: wobbly -> tidy -> ruled. 18x14."""
    e = Egg(18, 14)
    c = e.c
    c.rect(0, 0, 17, 13, 3)                       # the paper
    xs = {1: (3, 7, 11, 15), 3: (3, 7, 11, 15), 5: (3, 7, 11, 15)}[day]
    for i, x in enumerate(xs):
        if day == 1:                              # four different people, a little crooked
            top = (4, 3, 6, 4)[i]
            x += (0, 1, 0, -1)[i]
            c.put(c.m_ellipse(x, top, 1.6, 1.6), 1)
            c.line([(x, top + 2), (x, 10 + (i % 2))], 1)
            c.line([(x - 2, top + 4 + (i % 2)), (x + 2, top + 3)], 1)
        elif day == 3:                            # tidier, still a little off
            c.put(c.m_ellipse(x, 4, 1.6, 1.6), 1)
            c.line([(x, 6), (x, 10)], 1)
            c.line([(x - 2, 8), (x + 2, 8 + (i == 2))], 1)
        else:                                     # identical, ruled, equally spaced
            c.put(c.m_ellipse(x, 4, 1.6, 1.6), 1)
            c.line([(x, 6), (x, 10)], 1)
            c.line([(x - 2, 8), (x + 2, 8)], 1)
        c.line([(x, 10), (x - 1, 12)], 1)
        c.line([(x, 10), (x + 1, 12)], 1)
    if day == 1:                                  # Biskit squeezed in at the bottom
        c.line([(1, 12), (4, 12)], 2)
    return e


def egg_glass():
    """A fourth glass on a table laid for three. 5x8."""
    e = Egg(5, 8)
    e.c.rect(0, 0, 4, 7, 1)
    e.c.rect(1, 1, 3, 5, 3)
    return e


def egg_window_figure():
    """Someone standing outside in the dark, only a little lighter than the glass. 10x30."""
    e = Egg(10, 30)
    c = e.c
    c.put(c.m_ellipse(5, 4, 3, 3.4), 1)
    c.rect(1, 8, 8, 21, 1)
    c.rect(2, 22, 3, 29, 2)
    c.rect(6, 22, 7, 29, 2)
    return e


def egg_vase():
    """An ordinary vase. Its *position* is the detail (it sits a little further right each day). 6x9."""
    e = Egg(6, 9)
    c = e.c
    c.rect(2, 0, 3, 1, 1)
    c.put(c.m_ellipse(2.5, 5, 2.6, 3.4), 1)
    c.line([(1, 8), (4, 8)], 1)
    return e


# =============================================================================
# refinement: a slightly higher, wider security camera (427x240, shown at 3x).
# Same room, same props as dinner_cam_*; the camera sits higher in the corner, so more table and floor,
# less wall, the people a little smaller in frame. 64-px rigs: Dad (86,36), Bahb (181,42), Mom (276,36).
# =============================================================================
HW, HH = 427, 240
CX = 213                     # the lamp, the table's centre line


def _high_room(c):
    yy, xx = np.mgrid[0:HH, 0:HW]
    c.rect(0, 0, HW - 1, 86, GE.BG)
    for x in range(6, HW, 10):
        c.line([(x, 0), (x, 57)], GE.BGL)
    c.rect(0, 58, HW - 1, 62, GE.EL)
    c.line([(0, 58), (HW - 1, 58)], GE.INK)
    c.rect(0, 63, HW - 1, 86, GE.EN)
    for x in range(0, HW, 20):
        c.put(edge(c.m_rect(x + 3, 66, x + 17, 83)), GE.ED)
    c.line([(0, 86), (HW - 1, 86)], GE.INK)
    # floor: a higher camera looks down, so the boards converge on a point far above the frame
    c.put(c.m_rect(0, 87, HW - 1, HH - 1), GE.EL)
    for k in range(-22, 23):
        c.line([(CX + k * 10, 87), (CX + k * 21, HH - 1)], GE.EN)
    c.dither(c.m_rect(0, 87, HW - 1, 91), GE.EN, 0.5)
    # doorway (left)
    c.put(c.m_rect(18, 8, 56, 86), GE.VOID)
    c.put(edge(c.m_rect(16, 6, 58, 86)), GE.INK)
    c.put(edge(c.m_rect(17, 7, 57, 86)), GE.EL)
    c.dither(c.m_poly([(18, 86), (56, 86), (66, 100), (10, 100)]), GE.VOID, 0.25)
    # family photo
    pf = c.m_rect(124, 12, 154, 34)
    c.put(pf, GE.EN)
    c.put(edge(pf), GE.INK)
    c.rect(127, 15, 151, 31, GE.HUL)
    for hx, hy, r in ((133, 22, 2.5), (139, 21, 2.5), (145, 24, 2)):
        c.put(c.m_ellipse(hx, hy, r, r), GE.ED)
        c.line([(hx - 2, hy + 4), (hx + 2, hy + 4)], GE.ED)
    # clock, lamp, light on the wall
    ck = c.m_ellipse(CX, 7, 6, 6)
    c.put(ck, GE.HI)
    c.put(edge(ck), GE.INK)
    c.line([(CX, 7), (CX, 3)], GE.INK)
    c.line([(CX, 7), (CX + 3, 8)], GE.INK)
    c.line([(CX, 14), (CX, 18)], GE.INK)
    lamp = c.m_poly([(CX - 12, 18), (CX + 12, 18), (CX + 18, 27), (CX - 18, 27)])
    c.put(lamp, GE.HU)
    c.put(edge(lamp), GE.INK)
    c.rect(CX - 4, 28, CX + 4, 29, GE.HI)
    pool = np.sqrt(((xx - CX) / 2.4) ** 2 + (yy - 30.0) ** 2)
    GE.dither_relight(c, np.clip(1 - pool / 26, 0, 1) * 0.8, {GE.BG: GE.BGL})
    # window with the evening outside
    wm = c.m_rect(300, 8, 364, 50)
    c.put(wm, GE.EL)
    gl = c.m_rect(304, 12, 360, 46)
    c.put(gl, GE.SD)
    c.dither(gl, GE.SU, np.clip((yy - 12) / 34, 0, 1))
    c.rect(331, 12, 332, 46, GE.EL)
    c.rect(304, 28, 360, 29, GE.EL)
    c.put(edge(wm), GE.INK)
    # sideboard
    sb = c.m_rect(372, 46, 424, 92)
    c.put(sb, GE.ED)
    c.put(edge(sb), GE.INK)
    c.line([(398, 48), (398, 90)], GE.INK)
    c.px(395, 68, GE.HUL)
    c.px(401, 68, GE.HUL)
    # chair backs behind the three places
    for (x0, x1, y0) in ((98, 138, 58), (288, 328, 58), (194, 232, 64)):
        m = c.m_rect(x0, y0, x1, y0 + 46)
        c.put(m, GE.ED)
        c.put(m & c.m_rect(x0 + 4, y0 + 4, x1 - 4, y0 + 12), GE.EN)
        c.put(edge(m), GE.INK)


def dinner_high_bg():
    c = Canvas(HW, HH, GE.BG)
    _high_room(c)
    c.set_corder_radial(CX, 120, noise=0.2, seed=51)
    return c


HIGH_TOP = [(92, 100), (334, 100), (366, 176), (60, 176)]
HIGH_DRAPE = [(60, 176), (366, 176), (368, 186), (58, 186)]
HIGH_PLATES = ((130, 114, 13, 5), (CX, 120, 14, 6), (296, 114, 13, 5))
HIGH_GLASSES = ((152, 108), (236, 114), (274, 108))


def dinner_high_fg():
    c = Canvas(HW, HH)
    yy, xx = np.mgrid[0:HH, 0:HW]
    top = c.m_poly(HIGH_TOP)
    c.put(top, GE.HI)
    ging = top & ((((xx - 60) // 7) % 2 == 0) ^ (((yy - 100) // 5) % 2 == 0))
    c.put(ging, GE.HUL)
    c.put(top & ((((xx - 60) // 7) % 2 == 0) & (((yy - 100) // 5) % 2 == 0)), GE.SL)
    c.put(edge(top), GE.INK)
    drape = c.m_poly(HIGH_DRAPE)
    c.put(drape, GE.HUL)
    c.put(drape & ((xx // 7) % 2 == 0), GE.SL)
    c.put(edge(drape), GE.INK)
    for lx in (74, 350):
        c.rect(lx, 187, lx + 3, 236, GE.ED)
        c.put(edge(c.m_rect(lx, 187, lx + 3, 236)), GE.INK)
    for i, (px_, py, rx, ry) in enumerate(HIGH_PLATES):
        GE.plate(c, px_, py, rx, ry, food="eaten", seed=i + 1)
    for (gx, gy) in HIGH_GLASSES:
        g = c.m_rect(gx, gy, gx + 4, gy + 7)
        c.put(g, GE.BGL)
        c.put(edge(g), GE.ED)
    for (x0, y0) in ((110, 112), (192, 122), (316, 112)):
        c.line([(x0, y0), (x0 + 4, y0 + 8)], GE.ED)
    bowl = c.m_ellipse(CX, 142, 11, 5)
    c.put(bowl, GE.SU)
    c.put(c.m_ellipse(CX, 141, 8, 3), GE.HU)
    c.put(edge(bowl), GE.INK)
    c.set_corder_radial(CX, 120, noise=0.2, seed=51)
    return c


def outline_dinner_high_bg():
    c = Canvas(HW, HH)
    for y in (58, 62, 86):
        c.line([(0, y), (HW - 1, y)], SOLID)
    solid(c, c.m_rect(16, 6, 58, 86))
    hole(c, c.m_rect(19, 9, 55, 86))
    c.line([(66, 100), (10, 100)], SOLID)
    solid(c, c.m_rect(124, 12, 154, 34))
    hole(c, c.m_rect(126, 14, 152, 32))
    for hx, hy in ((133, 22), (139, 21), (145, 24)):
        solid(c, c.m_ellipse(hx, hy, 2.5, 2.5), gap=False)
    solid(c, c.m_rect(300, 8, 364, 50))
    hole(c, c.m_rect(303, 11, 361, 47))
    c.rect(331, 11, 332, 47, INK)
    c.rect(303, 28, 361, 29, INK)
    c.line([(CX, 13), (CX, 18)], INK)
    solid(c, c.m_poly([(CX - 12, 18), (CX + 12, 18), (CX + 18, 27), (CX - 18, 27)]))
    solid(c, c.m_ellipse(CX, 7, 6, 6))
    hole(c, c.m_ellipse(CX, 7, 4, 4))
    c.line([(CX, 7), (CX, 4)], INK)
    solid(c, c.m_rect(372, 46, 424, 92))
    hole(c, c.m_rect(374, 48, 422, 90))
    c.line([(398, 48), (398, 90)], INK)
    for (x0, x1, y0) in ((98, 138, 58), (288, 328, 58), (194, 232, 64)):
        solid(c, c.m_rect(x0, y0, x1, y0 + 46))
        hole(c, c.m_rect(x0 + 3, y0 + 3, x1 - 3, y0 + 46))
    return c


def outline_dinner_high_fg():
    c = Canvas(HW, HH)
    solid(c, c.m_poly(HIGH_TOP))
    solid(c, c.m_poly(HIGH_DRAPE))
    for lx in (74, 350):
        solid(c, c.m_rect(lx, 187, lx + 3, 236))
    for (px_, py, rx, ry) in HIGH_PLATES:
        solid(c, c.m_ellipse(px_, py, rx, ry))
    for (gx, gy) in HIGH_GLASSES:
        solid(c, c.m_rect(gx, gy, gx + 4, gy + 7))
    solid(c, c.m_ellipse(CX, 142, 11, 5))
    return c


def egg_window_reflection():
    """The night window reflects the family - mirrored, as it should be - but the middle place shows a small monitor. 44x18."""
    e = Egg(44, 18)
    c = e.c
    for i, x in enumerate((6, 22, 38)):
        if i == 1:
            c.rect(x - 5, 3, x + 5, 11, 1)          # a screen where Bahb's head should be
            c.rect(x - 1, 12, x + 1, 13, 2)
            c.rect(x - 4, 14, x + 4, 17, 2)
        else:
            c.put(c.m_ellipse(x, 6, 3.5, 4), 1)
            c.rect(x - 6, 12, x + 6, 17, 2)
    return e


EGGS = {
    "egg_digits": egg_digits,
    "egg_portrait": egg_portrait,
    "egg_smile_arc": egg_smile_arc,
    "egg_notes": egg_notes,
    "egg_calendar": egg_calendar,
    "egg_drawing_d1": lambda: egg_drawing(1),
    "egg_drawing_d3": lambda: egg_drawing(3),
    "egg_drawing_d5": lambda: egg_drawing(5),
    "egg_glass": egg_glass,
    "egg_window_figure": egg_window_figure,
    "egg_vase": egg_vase,
    "egg_window_reflection": egg_window_reflection,
}

# panel crops (x0, y0) in security-camera coordinates; ArtDirectionSetup shifts the egg anchors by the same amounts
PANELS = {"hidden_panel_a": (90, 4), "hidden_panel_b": (80, 90)}


def main():
    preview = sys.argv[sys.argv.index("--preview") + 1] if "--preview" in sys.argv else None
    os.makedirs(ENV_OUT, exist_ok=True)
    layers = {
        "outline_dinner_cam_bg": outline_dinner_bg(),
        "outline_dinner_cam_fg": outline_dinner_fg(),
        "outline_board_floor": outline_board_floor(),
        "dinner_high_bg": dinner_high_bg(),
        "dinner_high_fg": dinner_high_fg(),
        "outline_dinner_high_bg": outline_dinner_high_bg(),
        "outline_dinner_high_fg": outline_dinner_high_fg(),
    }
    comp = cam_composite()
    for name, (x0, y0) in PANELS.items():
        layers[name] = crop(comp, x0, y0, 160, 90)
    for n, c in layers.items():
        c.export(os.path.join(ENV_OUT, n + ".png"))
        print("  ", n)
    eggs = {}
    for n, fn in EGGS.items():
        eggs[n] = fn().export(os.path.join(HID_OUT, n + ".png"))
        print("  ", n)
    if preview:
        os.makedirs(preview, exist_ok=True)
        pals = load_palettes(os.path.join(HERE, "palettes.json"))
        pal = pals["environment"]["physical"]["colors"]
        for n, c in layers.items():
            upscale(c.render(pal), 4 if c.w == 320 else 3 if c.w == HW else 8).save(os.path.join(preview, n + ".png"))
        sheet = Image.new("RGBA", (31 * 8 + 20, 6 * 8 * 14), (30, 30, 30, 255))
        y = 4
        for n, a in eggs.items():
            im = Image.fromarray(a, "RGBA")
            sheet.alpha_composite(upscale(im, 8), (4, y))
            y += im.height * 8 + 4
        sheet.save(os.path.join(preview, "eggs.png"))


if __name__ == "__main__":
    main()
