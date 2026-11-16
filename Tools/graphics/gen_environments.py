"""
Environment artwork for the art-direction playground.

Bahb's bedroom, four interpretations (320x180, shown at 4x on the 1280x720 stage):
    bedroom_physical      warm, organic, golden hour, seen from the computer on the desk
    bedroom_digital       symmetric one-point-perspective room as the computer models it
    bedroom_subconscious  night, floating bed, mirrored water, dream proportions
    bedroom_connection    the room and its digital twin meeting at a scanline seam

Dinner, four perspective studies (bg = behind characters, fg = in front of them):
    dinner_cam_*          320x180 elevated wide security-camera view (innocent + unsettling share it)
    dinner_pov_*          160x90  Bahb's eyes across the table (chunkier = closer, more subjective)
    dinner_shared_*       320x180 an endless table, repeated parents, a CRT at the vanishing point

Each image has an optional *_geo.png overlay: pixels with a reveal order that the playground's
"Geometry" control fades in (human shapes becoming artificial). See pixkit.py for the encoding.

Usage:  .venv/bin/python Tools/graphics/gen_environments.py [--preview DIR]
"""
import math
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pixkit import BAYER4, E, Canvas, T, edge, load_palettes, outer_edge, upscale  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "ArtDirection", "Sprites", "Environments")
HERE = os.path.dirname(os.path.abspath(__file__))

VOID, BG, BGL = E["void"], E["bg"], E["bg_light"]
ED, EN, EL = E["env_dark"], E["env"], E["env_light"]
SD, SU, SL = E["subj_dark"], E["subj"], E["subj_light"]
HU, HUL, PA, PAL_, HI, INK, WARN = E["human"], E["human_light"], E["pal"], E["pal_light"], E["highlight"], E["ink"], E["warn"]


def ol(c, mask, role=INK):
    """Paint an inner outline on a shape that is already filled."""
    c.put(edge(mask), role)


def fill_ol(c, mask, role, outline=INK):
    c.put(mask, role)
    c.put(edge(mask), outline)
    return mask


def light(c, mask, mapping):
    """Relight pixels inside mask: {from_role: to_role}."""
    for a, b in mapping.items():
        c.recolor(mask, a, b)


def dither_relight(c, mask_strength, mapping):
    """mask_strength: float array 0..1 -> ordered-dither relight."""
    yy, xx = np.mgrid[0:c.h, 0:c.w]
    m = BAYER4[yy % 4, xx % 4] < mask_strength
    light(c, m, mapping)


def bevel_box(c, x0, y0, x1, y1, face, hi=HI, lo=ED, ink=INK):
    m = c.m_rect(x0, y0, x1, y1)
    c.put(m, face)
    c.line([(x0, y0), (x1 - 1, y0)], hi)
    c.line([(x0, y0), (x0, y1 - 1)], hi)
    c.line([(x0 + 1, y1 - 1), (x1 - 1, y1 - 1)], lo)
    c.line([(x1 - 1, y0 + 1), (x1 - 1, y1 - 1)], lo)
    c.line([(x0, y1), (x1, y1)], ink)
    c.line([(x1, y0), (x1, y1)], ink)
    return m


def win95(c, x0, y0, x1, y1, title, bar=SU, face=EN, client=None, text=HI):
    bevel_box(c, x0, y0, x1, y1, face)
    c.rect(x0 + 2, y0 + 2, x1 - 2, y0 + 8, bar)
    c.text(x0 + 4, y0 + 3, title, text)
    bevel_box(c, x1 - 8, y0 + 3, x1 - 3, y0 + 7, face)
    if client is not None:
        c.rect(x0 + 3, y0 + 10, x1 - 3, y1 - 3, client)
    return (x0 + 3, y0 + 10, x1 - 3, y1 - 3)


def cursor(c, x, y, fill=HI, ink=INK):
    rows = ["#.......", "##......", "#w#.....", "#ww#....", "#www#...", "#wwww#..", "#wwwww#.",
            "#ww####.", "#w#w#...", "##.#w#..", "....##.."]
    for j, r in enumerate(rows):
        for i, ch in enumerate(r):
            if ch == "#":
                c.px(x + i, y + j, ink)
            elif ch == "w":
                c.px(x + i, y + j, fill)


def label(c, x, y, s, fg=HI, bg=INK):
    w = len(s) * 4 + 1
    c.rect(x, y, x + w, y + 6, bg)
    c.text(x + 1, y + 1, s, fg)


def crayon_dog(c, x, y, col, seed=4):
    """Kid's crayon drawing of Biskit (wobbly on purpose)."""
    rng = np.random.default_rng(seed)
    j = lambda: int(rng.integers(-1, 2)) * 0  # noqa: E731
    c.line([(x + 4, y + 10), (x + 6, y + 7), (x + 15, y + 6), (x + 21, y + 8), (x + 22, y + 12),
            (x + 18, y + 14), (x + 6, y + 14), (x + 4, y + 10)], col)
    c.line([(x + 1, y + 5), (x + 4, y + 2), (x + 8, y + 3), (x + 8 + j(), y + 7)], col)   # head
    c.line([(x + 1, y + 5), (x + 2, y + 9), (x + 5, y + 9)], col)
    c.px(x + 4, y + 4, col)
    for lx in (x + 7, x + 11, x + 15, x + 19):
        c.line([(lx, y + 14), (lx + (1 if lx % 2 else 0), y + 19)], col)
    c.line([(x + 22, y + 9), (x + 26, y + 5)], col)   # tail


# =============================================================================
# BEDROOM - PHYSICAL
# =============================================================================
def bedroom_physical():
    c = Canvas(320, 180, BG)
    # wallpaper: tiny warm flowers on a staggered grid
    for j, y in enumerate(range(6, 112, 12)):
        for x in range(4 + (j % 2) * 8, 320, 16):
            c.px(x, y, BGL)
            c.px(x - 1, y, BGL)
            c.px(x + 1, y, BGL)
            c.px(x, y - 1, BGL)
            c.px(x, y + 1, BGL)
    # skirting + floor
    c.rect(0, 110, 319, 117, EL)
    c.line([(0, 110), (319, 110)], ED)
    c.line([(0, 118), (319, 118)], INK)
    c.rect(0, 119, 319, 179, EN)
    rng = np.random.default_rng(11)
    ys = [119, 123, 128, 134, 141, 149, 158, 168, 179]
    for i in range(len(ys) - 1):
        c.line([(0, ys[i + 1]), (319, ys[i + 1])], ED)
        x = int(rng.integers(0, 40))
        while x < 320:
            c.line([(x, ys[i] + 1), (x, ys[i + 1] - 1)], ED)
            x += int(rng.integers(38, 70))
        # grain flecks
        for _ in range(14):
            gx, gy = int(rng.integers(0, 320)), int(rng.integers(ys[i] + 1, ys[i + 1]))
            c.px(gx, gy, EL)
    c.dither(c.m_rect(0, 119, 319, 124), ED, 0.35)

    # window + sunset sky
    wx0, wy0, wx1, wy1 = 232, 16, 286, 84
    c.rect(wx0, wy0, wx1, wy1, EL)
    gx0, gy0, gx1, gy1 = wx0 + 4, wy0 + 4, wx1 - 4, wy1 - 4
    yy = np.mgrid[0:180, 0:320][0]
    sky = c.m_rect(gx0, gy0, gx1, gy1)
    c.put(sky, HUL)
    lvl = np.clip((yy - gy0) / (gy1 - gy0) * 1.25 - 0.1, 0, 1)
    c.dither(sky, HI, lvl)
    c.put(c.m_ellipse(248, 70, 9, 9) & sky, HI)
    c.put(edge(c.m_ellipse(248, 70, 11, 11)) & sky & ~c.m_ellipse(248, 70, 9, 9), HUL)
    roofs = c.m_poly([(gx0, 80), (gx0, 72), (242, 66), (250, 72), (256, 72), (256, 68), (266, 61), (276, 68), (gx1, 68), (gx1, 80)])
    c.put(roofs & sky, ED)
    for wx in (262, 268):
        c.px(wx, 71, HUL)
    c.rect(258, gy0, 259, gy1, EL)
    c.rect(gx0, 48, gx1, 49, EL)
    c.put(edge(c.m_rect(wx0, wy0, wx1, wy1)), INK)
    c.put(edge(sky), ED)
    c.rect(wx0 - 4, wy1, wx1 + 4, wy1 + 4, EL)
    c.put(edge(c.m_rect(wx0 - 4, wy1, wx1 + 4, wy1 + 4)), INK)
    # curtains (organic folds, tied back)
    for side in (0, 1):
        if side == 0:
            pts = [(222, 10), (238, 10), (240, 30), (235, 58), (239, 62), (233, 70), (231, 100), (219, 100), (221, 64), (217, 40)]
        else:
            pts = [(280, 10), (296, 10), (301, 40), (297, 64), (299, 100), (287, 100), (285, 70), (279, 62), (283, 58), (278, 30)]
        m = c.m_poly(pts)
        c.put(m, HU)
        cx = 228 if side == 0 else 290
        for k in (-4, 1, 5):
            c.put(m & c.m_line([(cx + k, 12), (cx + k + (2 if side else -2), 58), (cx + k, 98)]), SL)
        c.put(m & c.m_line([(cx - 1, 14), (cx - 1, 56)]), HUL)
        ol(c, m)
        c.rect(cx - 5, 60, cx + 5, 62, SD)
    c.line([(214, 9), (306, 9)], ED)
    c.line([(214, 10), (306, 10)], INK)
    c.rect(212, 8, 214, 11, ED)
    c.rect(306, 8, 308, 11, ED)

    # sunbeam through the window onto wall and floor
    beam = c.m_poly([(238, 88), (284, 88), (176, 178), (70, 178)]) & ~c.m_rect(216, 0, 305, 100)
    yb = np.mgrid[0:180, 0:320][0]
    strength = np.where(beam, 0.55 - (yb / 180) * 0.15, 0)
    dither_relight(c, strength, {BG: BGL, EN: EL, ED: EN, EL: HI})

    # poster: Bahb's crayon drawing of Biskit (slightly crooked)
    pm = c.m_poly([(128, 25), (166, 24), (167, 70), (129, 71)])
    c.put(pm, HI)
    ol(c, pm)
    c.text(133, 29, "BISKIT", SU, wobble_seed=3)
    crayon_dog(c, 133, 42, EN)
    for (tx, ty) in ((126, 23), (162, 22)):
        c.rect(tx, ty, tx + 5, ty + 2, HUL)
    # family photo
    fm = c.m_rect(98, 40, 116, 54)
    fill_ol(c, fm, EN)
    c.rect(101, 43, 113, 51, HUL)
    for hx, hy, r in ((104, 47, 1.6), (108, 46, 1.6), (111, 48, 1.2)):
        c.put(c.m_ellipse(hx, hy, r, r), ED)
    c.line([(102, 51), (112, 51)], ED)
    # shelf + toys
    c.rect(176, 52, 216, 54, EL)
    ol(c, c.m_rect(176, 52, 216, 54))
    for bx in (180, 210):
        c.line([(bx, 55), (bx + 2, 58)], ED)
    fill_ol(c, c.m_rect(179, 43, 185, 51), SU)
    c.text(181, 45, "A", HI)
    bm = c.m_ellipse(194, 47, 4.5, 4.5)
    fill_ol(c, bm, HU)
    c.px(193, 45, HUL)
    rb = c.m_rect(202, 41, 209, 51)
    fill_ol(c, rb, EL)
    c.px(204, 44, INK)
    c.px(207, 44, INK)
    c.line([(205, 39), (205, 40)], INK)

    # bed (headboard left, patchwork quilt)
    hb = c.m_poly([(4, 128), (4, 64), (7, 58), (13, 56), (19, 58), (22, 64), (22, 128)])
    fill_ol(c, hb, EN)
    c.line([(9, 64), (9, 122)], ED)
    c.line([(16, 64), (16, 122)], ED)
    fb = c.m_poly([(114, 128), (114, 82), (117, 78), (121, 78), (124, 82), (124, 128)])
    fill_ol(c, fb, EN)
    frame = c.m_rect(20, 104, 118, 114)
    fill_ol(c, frame, ED)
    c.line([(22, 106), (116, 106)], EN)
    pil = c.m_blob(36, 86, 15, 7, 0.1, 16, seed=8)
    fill_ol(c, pil, HI)
    c.line([(26, 89), (44, 90)], HUL)
    quilt = c.m_poly([(44, 84), (60, 82), (90, 83), (113, 86), (116, 106), (112, 110), (96, 108), (80, 111),
                      (62, 108), (46, 111), (24, 109), (22, 96), (30, 92)])
    c.put(quilt, SU)
    yy, xx = np.mgrid[0:180, 0:320]
    patch = quilt & ((((xx - 24) // 10) + ((yy - 82) // 8)) % 2 == 0)
    c.put(patch, SL)
    dots = quilt & ((xx % 10 == 5) & (yy % 8 == 2))
    c.put(dots, HUL)
    c.put(quilt & c.m_rect(0, 103, 319, 112), SD)
    ol(c, quilt)
    c.dither(c.m_rect(22, 115, 116, 122), VOID, 0.5)
    # nightlight in the wall socket by the bed
    c.rect(128, 100, 131, 105, HUL)
    ol(c, c.m_rect(128, 100, 131, 105))

    # toy box
    tb = c.m_rect(236, 100, 294, 138)
    fill_ol(c, tb, SU)
    c.rect(237, 101, 293, 106, SL)
    c.line([(237, 107), (293, 107)], SD)
    c.text(254, 116, "TOYS", HI, wobble_seed=9)
    c.line([(237, 137), (293, 137)], SD)
    # dog bed
    db = c.m_ellipse(205, 133, 22, 7)
    fill_ol(c, db, HU)
    inner = c.m_ellipse(205, 132, 15, 4)
    c.put(inner, HUL)
    c.put(edge(inner), SD)
    c.put(c.m_rect(200, 128, 204, 130), HI)    # bone
    c.px(199, 128, HI); c.px(205, 130, HI)
    # rug (braided rings)
    for k, role in enumerate([SD, SU, HUL, SU, SL, SU]):
        c.put(c.m_ellipse(160, 160, 80 - k * 7, 15 - k * 1.6), role)
    c.put(edge(c.m_ellipse(160, 160, 80, 15)), INK)
    # floor clutter
    sock = c.m_poly([(64, 146), (72, 145), (73, 150), (78, 152), (77, 155), (67, 154)])
    fill_ol(c, sock, HI)
    c.line([(66, 149), (72, 149)], SU)
    cr = c.m_line([(246, 158), (256, 155)], 2)
    c.put(cr, SU)
    c.px(257, 155, HI)

    chair(c, EN, EL, ED)
    c.set_corder_radial(160, 190, noise=0.12, seed=21)
    return c


def chair(c, face, light_, dark, digital=False):
    """Back of Bahb's desk chair - he sits facing the computer (the viewer)."""
    if digital:
        bevel_box(c, 114, 146, 206, 154, face, hi=light_, lo=dark)
        for x0 in (114, 198):
            bevel_box(c, x0, 154, x0 + 8, 179, face, hi=light_, lo=dark)
        return
    rail = c.m_poly([(114, 150), (118, 146), (202, 146), (206, 150), (206, 155), (114, 155)])
    c.put(rail, face)
    c.line([(118, 147), (202, 147)], light_)
    c.put(edge(rail), INK)
    for x0 in (116, 198):
        m = c.m_rect(x0, 155, x0 + 6, 179)
        c.put(m, face)
        c.line([(x0 + 1, 156), (x0 + 1, 178)], light_)
        c.put(edge(m), INK)


def desk(name, top, front, key, keyhi, ink=INK, wobble=True):
    """Foreground: the desk edge and keyboard in front of the monitor (PlayPal's point of view)."""
    c = Canvas(320, 180)
    d = c.m_rect(0, 171, 319, 179)
    c.put(d, front)
    c.line([(0, 171), (319, 171)], top)
    c.line([(0, 170), (319, 170)], ink)
    kb = c.m_poly([(96, 179), (102, 163), (218, 163), (224, 179)])
    c.put(kb, key)
    c.put(edge(kb), ink)
    for row, y in enumerate((166, 170, 174)):
        x = 104 - row * 2
        while x < 214 + row * 2:
            w = 4 if not (row == 2 and 140 < x < 176) else 34
            c.rect(x, y, x + w - 1, y + 2, keyhi)
            x += w + 2
            if w == 34:
                x += 0
    m = c.m_rect(244, 164, 254, 178) & ~c.m_rect(244, 164, 244, 164) & ~c.m_rect(254, 164, 254, 164)
    c.put(m, key)
    c.line([(245, 169), (253, 169)], ink)
    c.line([(249, 165), (249, 169)], ink)
    c.put(edge(m), ink)
    c.line([(249, 164), (249, 160), (240, 158), (226, 166)], ink)
    return c


def bedroom_physical_geo():
    """Digital intrusions, revealed in order as the Geometry control rises."""
    c = Canvas(320, 180)
    # 1..60 perfect tile grid on the floor, nearest first
    for y in range(119, 180):
        for x in range(0, 320):
            if x % 16 == 0 or (y - 119) % 10 == 0:
                c.reveal(1 + int((179 - y) / 61 * 55))
                c.px(x, y, ED)
    # 60..110 rug becomes a rectangle
    c.reveal(70)
    r = c.m_rect(80, 145, 240, 175)
    c.put(r, SU)
    c.put(c.m_rect(84, 149, 236, 171) & ~c.m_rect(88, 153, 232, 167), HUL)
    c.put(edge(r), INK)
    # 110..150 window becomes a Windows 95 window
    c.reveal(120)
    c.rect(229, 12, 289, 20, SD)
    c.text(232, 14, "SKY.BMP", HI)
    bevel_box(c, 280, 13, 286, 18, EL)
    c.put(edge(c.m_rect(228, 5, 290, 88)), INK)
    # 150..190 curtains straighten into stepped blocks
    c.reveal(160)
    for x0 in (218, 280):
        m = c.m_rect(x0, 10, x0 + 18, 100)
        c.put(m, HU)
        for k in range(x0 + 3, x0 + 18, 5):
            c.line([(k, 11), (k, 99)], SL)
        c.put(edge(m), INK)
    # 190..230 the family photo is replaced by a second, identical drawing
    c.reveal(200)
    pm = c.m_rect(84, 25, 122, 71)
    c.put(pm, HI)
    c.put(edge(pm), INK)
    c.text(89, 29, "BISKIT", SU)
    crayon_dog(c, 89, 42, EN)
    c.rect(97, 61, 100, 64, SU)
    # 230..255 confident labels
    c.reveal(236)
    label(c, 52, 74, "BED")
    c.reveal(244)
    label(c, 193, 118, "DOG")
    c.reveal(252)
    label(c, 238, 92, "TOYS 100%")
    c.set_corder_radial(160, 190, noise=0.12, seed=21)
    return c


# =============================================================================
# BEDROOM - DIGITAL
# =============================================================================
VP = (160, 70)


def persp_room(c, back=(100, 30, 220, 110), floor_a=EN, floor_b=EL, wall=BG, grid=BGL, ceil=VOID):
    bx0, by0, bx1, by1 = back
    W_, H_ = c.w, c.h
    c.put(c.m_poly([(0, 0), (W_ - 1, 0), (bx1, by0), (bx0, by0)]), ceil)
    c.put(c.m_poly([(0, 0), (bx0, by0), (bx0, by1), (0, H_ - 1)]), wall)
    c.put(c.m_poly([(W_ - 1, 0), (bx1, by0), (bx1, by1), (W_ - 1, H_ - 1)]), wall)
    c.put(c.m_rect(bx0, by0, bx1, by1), wall)
    floor = c.m_poly([(0, H_ - 1), (W_ - 1, H_ - 1), (bx1, by1), (bx0, by1)])
    yy, xx = np.mgrid[0:H_, 0:W_].astype(np.float32)
    vx, vy = (bx0 + bx1) / 2, by0 + (by1 - by0) * 0.5
    dy = np.maximum(yy - vy, 0.5)
    u = (xx - vx) / dy * 2.2
    v = 60.0 / dy
    chk = ((np.floor(u) + np.floor(v * 1.4)).astype(int) % 2) == 0
    c.put(floor, floor_a)
    c.put(floor & chk, floor_b)
    # wall grid in perspective
    for k in range(1, 6):
        t = k / 6
        x = int(bx0 * t)
        c.line([(x, int(by0 * t)), (x, int(H_ - 1 - (H_ - 1 - by1) * t))], grid)
        x2 = int(W_ - 1 - (W_ - 1 - bx1) * t)
        c.line([(x2, int(by0 * t)), (x2, int(H_ - 1 - (H_ - 1 - by1) * t))], grid)
    for y in range(by0 + 10, by1, 10):
        c.line([(0, int(y + (y - vy) * (bx0 / (vx - bx0)) * 0)), (bx0, y)], grid)
    for y in range(by0 + 10, by1, 10):
        c.line([(bx0, y), (bx1, y)], grid)
    for y in range(by0 + 10, by1, 10):
        sy = int(vy + (y - vy) * (vx / (vx - bx0)))
        c.line([(0, sy), (bx0, y)], grid)
        c.line([(W_ - 1, sy), (bx1, y)], grid)
    c.line([(0, 0), (bx0, by0)], INK)
    c.line([(W_ - 1, 0), (bx1, by0)], INK)
    c.line([(0, H_ - 1), (bx0, by1)], INK)
    c.line([(W_ - 1, H_ - 1), (bx1, by1)], INK)
    c.put(edge(c.m_rect(bx0, by0, bx1, by1)), INK)
    return floor


def extrude_box(c, x0, y0, x1, y1, depth, face, top, side, toward=VP):
    """Front face rectangle + top/side faces receding toward the vanishing point."""
    def recede(x, y):
        return (x + (toward[0] - x) * depth, y + (toward[1] - y) * depth)
    tl, tr = recede(x0, y0), recede(x1, y0)
    top_m = c.m_poly([(x0, y0), (x1, y0), tr, tl])
    c.put(top_m, top)
    c.put(edge(top_m), INK)
    if x1 < toward[0]:
        br = recede(x1, y1)
        s = c.m_poly([(x1, y0), tr, br, (x1, y1)])
    else:
        bl = recede(x0, y1)
        s = c.m_poly([(x0, y0), tl, bl, (x0, y1)])
    c.put(s, side)
    c.put(edge(s), INK)
    return bevel_box(c, x0, y0, x1, y1, face)


def bedroom_digital():
    c = Canvas(320, 180, BG)
    persp_room(c)
    # back wall: the window as an application window
    cx0, cy0, cx1, cy1 = win95(c, 130, 38, 190, 88, "WINDOW", client=SL)
    sky = c.m_rect(cx0, cy0, cx1, cy1)
    yy = np.mgrid[0:180, 0:320][0]
    c.dither(sky, HI, np.clip((yy - cy0) / (cy1 - cy0) * 0.9, 0, 1))
    c.put(c.m_ellipse(170, 56, 6, 6), HUL)
    c.put(edge(c.m_ellipse(170, 56, 6, 6)), HU)
    c.rect(cx0, cy1 - 5, cx1, cy1, BGL)
    for x in range(cx0, cx1, 6):
        c.rect(x, cy1 - 8, x + 3, cy1 - 5, BG)
    # symmetric icons on the back wall
    for ix, name in ((104, "BISKIT.BMP"), (196, "PHOTO.BMP")):
        ic = c.m_rect(ix + 4, 46, ix + 19, 61)
        c.put(ic, HI)
        c.put(edge(ic), INK)
        if name.startswith("B"):
            crayon_dog(c, ix + 5, 48, INK, seed=1) if False else None
            c.put(c.m_rect(ix + 7, 53, ix + 16, 57), HU)
            c.put(c.m_rect(ix + 6, 50, ix + 9, 53), HU)
            c.px(ix + 7, 51, INK)
            for lx in (ix + 8, ix + 15):
                c.line([(lx, 58), (lx, 59)], INK)
        else:
            for k, hx in enumerate((ix + 8, ix + 12, ix + 15)):
                c.put(c.m_ellipse(hx, 52 + (k == 2), 1.5, 1.5), SU)
                c.line([(hx, 55), (hx, 58)], SU)
        c.text(ix + 1 + (0 if len(name) > 9 else 2), 64, name[:6], HI)
    # identical shelves on both side walls
    for x0, x1, y in ((44, 84, 58), (236, 276, 58)):
        bevel_box(c, x0, y, x1, y + 3, EN)
        for k, role in enumerate((SU, HU, PA)):
            bevel_box(c, x0 + 4 + k * 12, y - 9, x0 + 12 + k * 12, y - 1, role, hi=HI, lo=ED)
    # bed: an extruded block on the left, pillow + blanket as bevelled panels
    extrude_box(c, 6, 116, 104, 150, 0.12, SU, SL, SD)
    bevel_box(c, 10, 120, 34, 132, HI, hi=HI, lo=EN)
    bc = c.m_rect(38, 120, 100, 146)
    c.put(bc, SL)
    yy, xx = np.mgrid[0:180, 0:320]
    c.put(bc & (((xx // 4) + (yy // 4)) % 2 == 0), SU)
    c.put(edge(bc), INK)
    # selection marquee around the bed (PlayPal has 'selected' it)
    sel = edge(c.m_rect(3, 98, 108, 153))
    c.put(sel & (((xx + yy) // 2) % 2 == 0), PA)
    # toy box: extruded cube on the right
    extrude_box(c, 228, 116, 304, 150, 0.12, SU, SL, SD)
    c.text(253, 130, "TOYS", HI)
    # rug: perspective trapezoid
    rug = c.m_poly([(112, 128), (208, 128), (236, 172), (84, 172)])
    c.put(rug, SD)
    c.put(edge(rug), PAL_)
    c.put(edge(c.m_poly([(118, 132), (202, 132), (226, 168), (94, 168)])), SL)
    # dog bed as a flat bevelled tray
    bevel_box(c, 150, 104, 170, 110, HU, hi=HUL, lo=ED)
    c.text(152, 98, "DOG", INK)
    cursor(c, 176, 66)
    chair(c, EN, HI, ED, digital=True)
    c.set_corder_radial(160, 70, noise=0.18, seed=22)
    return c


def bedroom_digital_geo():
    c = Canvas(320, 180)
    # recursion: the room appears again inside the window, deeper each step
    steps = [(30, (142, 52, 178, 82)), (90, (151, 60, 169, 76)), (150, (156, 64, 164, 72))]
    for order, (x0, y0, x1, y1) in steps:
        c.reveal(order)
        sub = Canvas(x1 - x0 + 1, y1 - y0 + 1, BG)
        bw, bh = sub.w, sub.h
        persp_room(sub, back=(int(bw * 0.31), int(bh * 0.17), int(bw * 0.69), int(bh * 0.61)))
        c.stamp(sub, x0, y0)
        c.put(edge(c.m_rect(x0, y0, x1, y1)), INK)
    # mirror: a second bed replaces the toy box
    c.reveal(210)
    extrude_box(c, 216, 116, 314, 150, 0.12, SU, SL, SD)
    bevel_box(c, 286, 120, 310, 132, HI, hi=HI, lo=EN)
    yy, xx = np.mgrid[0:180, 0:320]
    bc = c.m_rect(220, 120, 282, 146)
    c.put(bc, SL)
    c.put(bc & (((xx // 4) + (yy // 4)) % 2 == 0), SU)
    c.put(edge(bc), INK)
    c.set_corder_radial(160, 70, noise=0.18, seed=22)
    return c


# =============================================================================
# BEDROOM - SUBCONSCIOUS
# =============================================================================
def bedroom_subconscious():
    c = Canvas(320, 180, VOID)
    yy, xx = np.mgrid[0:180, 0:320].astype(np.float32)
    d = np.sqrt((xx - 160) ** 2 + ((yy - 96) * 1.6) ** 2)
    for r, role in ((150, BG), (104, BGL), (64, EN)):
        m = d < r
        c.put(m, role)
    # dithered halo edges
    for r, role in ((150, BG), (104, BGL), (64, EN)):
        band = (d >= r) & (d < r + 10)
        c.dither(band, role, np.clip(1 - (d - r) / 10, 0, 1))
    rng = np.random.default_rng(31)
    for _ in range(70):
        x, y = int(rng.integers(0, 320)), int(rng.integers(0, 118))
        if d[y, x] > 70:
            c.px(x, y, HI if rng.random() < 0.5 else PAL_)
    for (x, y) in ((40, 20), (286, 44), (74, 70), (300, 96), (20, 98)):
        for dx, dy in ((0, 0), (-1, 0), (1, 0), (0, -1), (0, 1)):
            c.px(x + dx, y + dy, PAL_)
    # a far door with hall light under it (tiny, impossible distance)
    dm = c.m_rect(46, 100, 56, 119)
    c.put(dm, ED)
    c.put(edge(dm), INK)
    c.rect(47, 117, 55, 118, HUL)
    # the window, floating, with a moon too big for it
    wm = c.m_rect(226, 16, 270, 60)
    c.put(wm, SD)
    moon = c.m_ellipse(252, 40, 22, 22)
    c.put(moon & ~c.m_ellipse(262, 34, 20, 20), HI)
    c.put(edge(c.m_rect(226, 16, 270, 60)), SL)
    c.rect(247, 17, 248, 59, SL)
    c.rect(227, 37, 269, 38, SL)
    # the crayon drawing, enlarged and drifting
    pm = c.m_poly([(28, 26), (88, 20), (93, 74), (33, 81)])
    c.put(pm, BGL)
    c.put(edge(pm), SL)
    crayon_dog(c, 40, 38, HUL, seed=6)
    for k in range(3):
        crayon_dog(c, 40 + k, 38 + 1, HUL, seed=6)
    c.text(44, 30, "BISKIT", SL)
    # floating toys at the wrong scale
    ball = c.m_ellipse(276, 92, 15, 15)
    c.put(ball, SU)
    c.put(ball & c.m_ellipse(270, 86, 7, 6), SL)
    c.put(edge(ball), INK)
    # the bed, small and floating at the centre; Bahb asleep under the quilt
    hb = c.m_rect(112, 80, 117, 112)
    c.put(hb, ED)
    c.put(edge(hb), INK)
    pil = c.m_blob(126, 92, 9, 4.5, 0.1, 14, seed=4)
    c.put(pil, BGL)
    c.put(edge(pil), INK)
    face = c.m_ellipse(126.5, 90, 5, 4.5)
    c.put(face, HUL)
    c.put(edge(face), INK)
    hair = c.m_poly([(121, 89), (122, 84), (124, 86), (126, 81), (128, 85), (131, 83), (132, 89), (129, 87), (124, 87)])
    c.put(hair, HU)
    c.put(edge(hair), INK)
    for ex in (124, 129):
        c.px(ex, 91, INK)
        c.px(ex + 1, 91, INK)
    c.px(126, 93, SU)
    q = c.m_poly([(130, 90), (150, 86), (178, 88), (204, 92), (206, 108), (118, 108), (118, 98)])
    c.put(q, SU)
    c.put(q & ((((xx.astype(int) - 118) // 8) + ((yy.astype(int) - 86) // 6)) % 2 == 0), SL)
    c.put(edge(q), INK)
    fr = c.m_rect(116, 106, 208, 112)
    c.put(fr, ED)
    c.put(edge(fr), INK)
    # nightlight: the one warm light
    glow = np.sqrt((xx - 214) ** 2 + (yy - 104) ** 2)
    dither_relight(c, np.clip(1 - glow / 22, 0, 1) * 0.7, {EN: EL, BGL: EN, BG: BGL, SU: SL, ED: EN})
    c.rect(212, 101, 216, 106, HUL)
    c.put(edge(c.m_rect(212, 101, 216, 106)), INK)
    # still water: everything above the horizon, mirrored, darker, rippling
    hz = 120
    c.line([(0, hz), (319, hz)], SL)
    darker = {VOID: VOID, BG: VOID, BGL: BG, EN: BGL, EL: EN, ED: BG, SD: BG, SU: SD, SL: SU,
              HU: SD, HUL: HU, PA: SD, PAL_: SU, HI: SL, INK: VOID, WARN: SD}
    lut = np.array([darker.get(i, i) for i in range(16)] + [0] * 240, np.uint8)
    for y in range(hz + 1, 180):
        src = hz - (y - hz)
        if src < 0:
            break
        shift = int(round(math.sin(y * 0.7) * (1 + (y - hz) / 30)))
        row = np.roll(c.role[src], shift)
        c.role[y] = np.where(row != T, lut[np.minimum(row, 255)], VOID)
        if (y - hz) in (3, 9, 18, 31, 47):
            xs = np.arange(320)
            dash = ((xs + (y * 13)) % 40) < 14
            c.role[y][dash & (c.role[y] == VOID)] = BG
    c.set_corder_radial(160, 96, noise=0.25, seed=23)
    return c


def bedroom_subconscious_geo():
    c = Canvas(320, 180)
    c.reveal(40)
    for x0, y0 in ((60, 120), (240, 126)):
        c.put(edge(c.m_rect(x0, y0, x0 + 30, y0 + 18)), PAL_)
        c.rect(x0 + 1, y0 + 1, x0 + 29, y0 + 3, PA)
    c.reveal(100)
    for k in range(6):
        c.put(edge(c.m_rect(140 - k * 10, 150 - k * 4, 150 - k * 10, 154 - k * 4)), SL)
    c.reveal(150)
    cursor(c, 200, 96, fill=HI)
    c.reveal(200)
    m = c.m_ellipse(60, 40, 12, 12)
    c.put(m & ~c.m_ellipse(68, 35, 11, 11), HI)       # a second moon
    c.reveal(240)
    yy, xx = np.mgrid[0:180, 0:320]
    grid = (yy > 120) & ((xx % 12 == 0) | (yy % 6 == 0))
    c.put(grid, SD)
    c.set_corder_radial(160, 96, noise=0.25, seed=23)
    return c


# =============================================================================
# BEDROOM - CONNECTION (the room and its digital twin, meeting at a seam)
# =============================================================================
def bedroom_connection():
    c = Canvas(320, 180, BG)
    yy, xx = np.mgrid[0:180, 0:320]
    L_, R_ = xx < 160, xx >= 160
    # wall: human wallpaper on the left, a grid on the right
    for j, y in enumerate(range(6, 112, 12)):
        for x in range(4 + (j % 2) * 8, 156, 16):
            for dx, dy in ((0, 0), (-1, 0), (1, 0), (0, -1), (0, 1)):
                c.px(x + dx, y + dy, BGL)
    for y in range(8, 116, 8):
        c.line([(164, y), (319, y)], BGL)
    for x in range(168, 320, 12):
        c.line([(x, 0), (x, 115)], BGL)
    # floor
    c.rect(0, 116, 319, 179, VOID)
    c.line([(0, 116), (319, 116)], ED)
    rng = np.random.default_rng(5)
    for y in (121, 128, 137, 149, 164):
        c.line([(0, y), (158, y)], BG)
        x = int(rng.integers(0, 30))
        while x < 158:
            c.px(x, y - 2, BG)
            x += int(rng.integers(30, 60))
    for y in (121, 128, 137, 149, 164):
        c.line([(162, y), (319, y)], SD)
    for k in range(0, 12):
        c.line([(168 + k * 14, 117), (168 + k * 26, 179)], SD)

    # ---- left: Bahb's bed, organic, amber
    hb = c.m_poly([(8, 128), (8, 66), (12, 60), (18, 58), (24, 62), (26, 128)])
    c.put(hb, ED)
    c.put(edge(hb), EN)
    fr = c.m_rect(24, 104, 120, 112)
    c.put(fr, ED)
    c.put(edge(fr), EN)
    for lx in (28, 114):
        c.rect(lx, 112, lx + 3, 124, ED)
    pil = c.m_blob(40, 88, 13, 6, 0.12, 14, seed=12)
    c.put(pil, HI)
    c.put(edge(pil), EN)
    q = c.m_poly([(48, 86), (80, 84), (112, 88), (118, 104), (98, 108), (70, 106), (40, 108), (26, 104), (26, 96)])
    c.put(q, EN)
    for k in range(4):
        c.put(q & c.m_line([(46 + k * 18, 86), (42 + k * 18, 106)]), EL)
    c.put(edge(q), INK)
    pm = c.m_poly([(70, 26), (104, 24), (106, 66), (72, 68)])
    c.put(pm, HUL)
    c.put(edge(pm), EN)
    crayon_dog(c, 76, 40, ED)
    c.text(76, 29, "BISKIT", ED, wobble_seed=3)
    cm = c.m_poly([(124, 10), (138, 10), (140, 30), (136, 56), (140, 60), (134, 68), (133, 98), (122, 98), (124, 62), (120, 36)])
    c.put(cm, EN)
    c.put(cm & c.m_line([(129, 12), (127, 58), (128, 96)]), EL)
    c.put(edge(cm), INK)

    # ---- right: its twin, rectilinear, purple
    bevel_box(c, 294, 66, 312, 128, SU, hi=SL, lo=SD)
    bevel_box(c, 200, 104, 296, 112, SD, hi=SU, lo=VOID)
    for lx in (204, 288):
        c.rect(lx, 112, lx + 3, 124, SD)
    bevel_box(c, 268, 82, 292, 94, HI, hi=HI, lo=SL)
    tb = c.m_rect(200, 86, 268, 104)
    c.put(tb, SL)
    c.put(tb & (((xx // 4) + (yy // 4)) % 2 == 0), SU)
    c.put(edge(tb), SD)
    ic = c.m_rect(216, 24, 250, 66)
    c.put(ic, HI)
    c.put(edge(ic), SD)
    c.put(c.m_rect(224, 40, 242, 48), SU)
    c.put(c.m_rect(220, 34, 227, 40), SU)
    c.px(222, 36, INK)
    for lx in (226, 230, 236, 240):
        c.rect(lx, 49, lx + 1, 54, SU)
    c.text(222, 28, "BISKIT", SL)
    cm2 = c.m_rect(182, 10, 196, 98)
    c.put(cm2, SU)
    for k in range(185, 196, 4):
        c.line([(k, 11), (k, 97)], SL)
    c.put(edge(cm2), INK)

    # ---- window in the middle: a night sky whose stars sit on a perfect grid
    wm = c.m_rect(141, 14, 179, 72)
    c.put(wm, VOID)
    for y in range(18, 70, 6):
        for x in range(145, 178, 6):
            c.px(x, y, HI)
    c.put(c.m_ellipse(151, 28, 5, 5) & ~c.m_ellipse(154, 26, 5, 5), HI)
    c.put(edge(wm) & L_, EN)
    c.put(edge(wm) & R_, SU)

    # ---- the seam: a column of alternating scanlines, then rows swap sides
    for y in range(0, 100):
        role = EN if (y // 2) % 2 == 0 else SU
        w = 1 + int(abs(math.sin(y * 0.21)) * 2.2)
        c.role[y, 160 - w:160 + w] = np.where(c.role[y, 160 - w:160 + w] == VOID, c.role[y, 160 - w:160 + w], role) if y >= 116 else role
    left = c.role[:, 130:160].copy()
    right = c.role[:, 160:190].copy()
    for y in range(180):
        off = int(rng.integers(0, 10))
        if y % 3 == 0:
            c.role[y, 160 - off - 4:156] = right[y, 4:8 + off][::-1][:max(0, off)] if off > 0 else c.role[y, 160 - off - 4:156]
        elif y % 3 == 1 and off > 0:
            c.role[y, 164:164 + off] = left[y, 30 - off:][::-1]

    # ---- chair: wood on the left, bevelled on the right
    chair(c, ED, EN, BG)
    m = R_ & (yy > 140)
    c.recolor(m, ED, SD)
    c.recolor(m, EN, SU)

    # ---- light from the screen (the viewer): stepped rings on the floor
    d = np.sqrt((xx - 160) ** 2 + ((yy - 196) * 2.4) ** 2)
    for r, role in ((150, BGL), (110, SD), (74, SU), (44, PAL_)):
        ring = (d < r) & (yy > 116) & (c.role == VOID)
        c.dither(ring, role, np.clip((r - d) / 18, 0, 1))

    # ---- roots/cables growing from the screen across the floor, flowering at the tips
    def branch(x, y, ang, length, depth, seed):
        r2 = np.random.default_rng(seed)
        pts = [(x, y)]
        for _ in range(length):
            ang += r2.uniform(-0.35, 0.35)
            x += math.cos(ang) * 3
            y += math.sin(ang) * 1.4
            pts.append((x, y))
        c.line(pts, SL)
        c.line([(px_ + 1, py_) for px_, py_ in pts], SU)
        tx, ty = int(pts[-1][0]), int(pts[-1][1])
        for dx, dy in ((0, -1), (-1, 0), (1, 0), (0, 1)):
            c.px(tx + dx, ty + dy, HI)
        c.px(tx, ty, WARN)
        if depth > 0:
            mx, my = pts[len(pts) // 2]
            branch(mx, my, ang + r2.choice([-0.8, 0.8]), length // 2, depth - 1, seed + 7)
    for k, ang in enumerate((-2.95, -3.1, -0.2, -0.05, -2.75, -0.4)):
        branch(160 + (-30 if ang < -1.5 else 30), 178, ang, 20 + (k % 3) * 6, 2, 100 + k)
    c.set_corder_radial(160, 182, noise=0.2, seed=24)
    return c


def bedroom_connection_geo():
    """Digital takes over the left half: rows of the twin sweep leftward from the seam."""
    c = Canvas(320, 180)
    yy, xx = np.mgrid[0:180, 0:320]
    for y in range(0, 116):
        for x in range(0, 150):
            if (y % 8 == 0) or (x % 12 == 8):
                c.reveal(1 + int((150 - x) / 150 * 250))
                c.px(x, y, BGL)
    for y in range(117, 180, 3):
        for x in range(0, 150):
            c.reveal(1 + int((150 - x) / 150 * 250))
            c.px(x, y, SD)
    return c


# =============================================================================
# DINNER - SECURITY CAMERA (320 x 180)
# =============================================================================
def dinner_room(c, dark=False):
    yy, xx = np.mgrid[0:180, 0:320]
    c.rect(0, 0, 319, 96, BG)
    for x in range(6, 320, 10):
        c.line([(x, 0), (x, 66)], BGL)
    c.rect(0, 66, 319, 70, EL)
    c.line([(0, 66), (319, 66)], INK)
    c.rect(0, 71, 319, 96, EN)
    for x in range(0, 320, 20):
        c.put(edge(c.m_rect(x + 3, 74, x + 17, 92)), ED)
    c.line([(0, 96), (319, 96)], INK)
    # floor, wide-angle: boards fan out from the camera
    fl = c.m_rect(0, 97, 319, 179)
    c.put(fl, EL)
    for k in range(-14, 15):
        c.line([(160 + k * 7, 97), (160 + k * 30, 179)], EN)
    c.dither(c.m_rect(0, 97, 319, 102), EN, 0.5)
    # doorway to the hall (left)
    dm = c.m_rect(16, 18, 52, 96)
    c.put(dm, VOID)
    c.put(edge(c.m_rect(14, 16, 54, 96)), INK)
    c.put(edge(c.m_rect(15, 17, 53, 96)), EL)
    c.dither(c.m_poly([(16, 96), (52, 96), (60, 110), (10, 110)]), VOID, 0.25)
    # wall clock
    ck = c.m_ellipse(160, 14, 7, 7)
    c.put(ck, HI)
    c.put(edge(ck), INK)
    c.line([(160, 14), (160, 9)], INK)
    c.line([(160, 14), (163, 15)], INK)
    # family photo and a window with evening outside
    pf = c.m_rect(96, 20, 124, 42)
    c.put(pf, EN)
    c.put(edge(pf), INK)
    c.rect(99, 23, 121, 39, HUL)
    for hx, hy, r in ((105, 30, 2.5), (111, 29, 2.5), (116, 32, 2)):
        c.put(c.m_ellipse(hx, hy, r, r), ED)
        c.line([(hx - 2, hy + 4), (hx + 2, hy + 4)], ED)
    wm = c.m_rect(232, 14, 292, 58)
    c.put(wm, EL)
    gl = c.m_rect(236, 18, 288, 54)
    c.put(gl, SD)
    c.dither(gl, SU, np.clip((yy - 18) / 36, 0, 1))
    c.rect(261, 18, 262, 54, EL)
    c.rect(236, 35, 288, 36, EL)
    c.put(edge(wm), INK)
    # hanging lamp + warm light cone onto the table
    c.line([(160, 22), (160, 28)], INK)
    lamp = c.m_poly([(150, 28), (170, 28), (176, 38), (144, 38)])
    c.put(lamp, HU)
    c.put(edge(lamp), INK)
    c.rect(156, 39, 164, 40, HI)
    pool = np.sqrt(((xx - 160) / 2.2) ** 2 + (yy - 40.0) ** 2)
    dither_relight(c, np.clip(1 - pool / 26, 0, 1) * 0.8, {BG: BGL})
    # sideboard (right)
    sb = c.m_rect(276, 64, 318, 100)
    c.put(sb, ED)
    c.put(edge(sb), INK)
    c.line([(297, 66), (297, 98)], INK)
    c.px(294, 82, HUL)
    c.px(300, 82, HUL)
    return c


def chair_backs(c):
    for (x0, x1, y0) in ((60, 98, 54), (222, 260, 54), (140, 180, 64)):
        m = c.m_rect(x0, y0, x1, y0 + 46)
        c.put(m, ED)
        c.put(m & c.m_rect(x0 + 4, y0 + 4, x1 - 4, y0 + 12), EN)
        c.put(edge(m), INK)


def dinner_cam_bg():
    c = Canvas(320, 180, BG)
    dinner_room(c)
    chair_backs(c)
    c.set_corder_radial(160, 100, noise=0.2, seed=51)
    return c


def plate(c, cx, cy, rx=13, ry=5, food="eaten", seed=0):
    p = c.m_ellipse(cx, cy, rx, ry)
    c.put(p, HI)
    c.put(edge(p), ED)
    c.put(edge(c.m_ellipse(cx, cy, rx - 3, ry - 1.5)), EL)
    rng = np.random.default_rng(seed)
    if food == "full":
        c.put(c.m_ellipse(cx - 4, cy - 2, 5, 3), HU)
        c.put(edge(c.m_ellipse(cx - 4, cy - 2, 5, 3)), SD)
        c.put(c.m_ellipse(cx + 5, cy - 1, 4.5, 2.5), SU)
        c.put(edge(c.m_ellipse(cx + 5, cy - 1, 4.5, 2.5)), SD)
        c.put(c.m_ellipse(cx, cy + 2, 4, 1.5), EN)
    elif food == "eaten":
        for _ in range(5):
            fx, fy = cx + int(rng.integers(-6, 7)), cy + int(rng.integers(-2, 3))
            c.px(fx, fy, HU if rng.random() < 0.5 else SU)
    return p


def dinner_cam_fg():
    c = Canvas(320, 180)
    top = c.m_poly([(70, 98), (250, 98), (282, 150), (38, 150)])
    c.put(top, HI)
    yy, xx = np.mgrid[0:180, 0:320]
    ging = top & ((((xx - 38) // 6) % 2 == 0) ^ (((yy - 98) // 4) % 2 == 0))
    c.put(ging, HUL)
    c.put(top & ((((xx - 38) // 6) % 2 == 0) & (((yy - 98) // 4) % 2 == 0)), SL)
    c.put(edge(top), INK)
    drape = c.m_poly([(38, 150), (282, 150), (284, 160), (36, 160)])
    c.put(drape, HUL)
    c.put(drape & ((xx // 6) % 2 == 0), SL)
    c.put(edge(drape), INK)
    for lx in (56, 262):
        c.rect(lx, 161, lx + 3, 178, ED)
        c.put(edge(c.m_rect(lx, 161, lx + 3, 178)), INK)
    # place settings: Dad (left), Bahb (centre), Mom (right) - partly eaten, a little messy
    plate(c, 92, 112, food="eaten", seed=1)
    plate(c, 160, 122, 14, 5, food="eaten", seed=2)
    plate(c, 228, 112, food="eaten", seed=3)
    for (gx, gy) in ((112, 108), (184, 118), (206, 110)):
        g = c.m_rect(gx, gy, gx + 4, gy + 7)
        c.put(g, BGL)
        c.put(edge(g), ED)
    c.line([(74, 110), (78, 118)], ED)
    c.line([(140, 120), (143, 128)], ED)
    c.line([(246, 109), (249, 117)], ED)
    bowl = c.m_ellipse(160, 104, 10, 4)
    c.put(bowl, SU)
    c.put(c.m_ellipse(160, 103, 7, 2), HU)
    c.put(edge(bowl), INK)
    c.set_corder_radial(160, 100, noise=0.2, seed=51)
    return c


def dinner_cam_fg_geo():
    """Escalation as geometry: plates refill, identical and perfectly aligned."""
    c = Canvas(320, 180)
    c.reveal(60)
    plate(c, 92, 112, food="full")
    c.reveal(110)
    plate(c, 228, 112, food="full")
    c.reveal(170)
    for (gx, gy) in ((108, 108), (176, 118), (244, 108)):
        c.put(c.m_rect(gx, gy, gx + 4, gy + 7), BGL)
        c.put(edge(c.m_rect(gx, gy, gx + 4, gy + 7)), ED)
    c.reveal(230)
    plate(c, 160, 122, 14, 5, food="full")
    return c


# =============================================================================
# DINNER - BAHB'S EYES (160 x 90)
# =============================================================================
def dinner_pov_bg():
    c = Canvas(160, 90, BG)
    for x in range(3, 160, 6):
        c.line([(x, 0), (x, 44)], BGL)
    c.rect(0, 44, 159, 47, EL)
    c.line([(0, 44), (159, 44)], INK)
    c.rect(0, 48, 159, 89, EN)
    # lamp between the parents
    c.line([(80, 0), (80, 4)], INK)
    lamp = c.m_poly([(72, 4), (88, 4), (93, 12), (67, 12)])
    c.put(lamp, HU)
    c.put(edge(lamp), INK)
    c.rect(77, 13, 83, 13, HI)
    yy, xx = np.mgrid[0:90, 0:160]
    glow = np.sqrt((xx - 80) ** 2 + ((yy - 14) * 1.4) ** 2)
    dither_relight(c, np.clip(1 - glow / 60, 0, 1) * 0.5, {BG: BGL, EN: EL})
    pf = c.m_rect(70, 22, 90, 38)
    c.put(pf, EN)
    c.put(edge(pf), INK)
    c.rect(72, 24, 88, 36, HUL)
    for hx in (76, 80, 84):
        c.put(c.m_ellipse(hx, 29, 1.5, 1.5), ED)
    # chair backs behind the parents
    for x0 in (14, 98):
        m = c.m_rect(x0, 18, x0 + 48, 66)
        c.put(m, ED)
        c.put(edge(m), INK)
    c.set_corder_radial(80, 95, noise=0.12, seed=61)
    return c


def dinner_pov_fg():
    c = Canvas(160, 90)
    yy, xx = np.mgrid[0:90, 0:160]
    top = c.m_poly([(0, 58), (159, 58), (159, 89), (0, 89)])
    c.put(top, HI)
    ging = top & ((((xx) // 8) % 2 == 0) ^ (((yy - 58) // 6) % 2 == 0))
    c.put(ging, HUL)
    c.put(top & (((xx // 8) % 2 == 0) & (((yy - 58) // 6) % 2 == 0)), SL)
    c.line([(0, 58), (159, 58)], INK)
    # the parents' plates across the table (small, far)
    for cx in (38, 122):
        p = c.m_ellipse(cx, 62, 11, 3)
        c.put(p, HI)
        c.put(edge(p), ED)
        c.put(c.m_ellipse(cx - 3, 61, 3, 1), HU)
        c.put(c.m_ellipse(cx + 3, 61, 3, 1), SU)
    # Bahb's plate, close and large
    p = c.m_ellipse(80, 80, 30, 9)
    c.put(p, HI)
    c.put(edge(p), ED)
    c.put(edge(c.m_ellipse(80, 80, 23, 6)), EL)
    c.put(c.m_blob(72, 79, 6, 3, 0.2, 10, seed=3), HU)
    c.put(c.m_blob(88, 80, 5, 3, 0.2, 10, seed=5), SU)
    for k in range(4):
        c.px(78 + k * 2, 83, EN)
    # Bahb's hands (small) holding a fork and a spoon upright beside the plate
    for hx, tool in ((40, "fork"), (120, "spoon")):
        c.rect(hx, 64, hx + 1, 80, EL)
        c.line([(hx + 2, 65), (hx + 2, 80)], ED)
        if tool == "fork":
            for tx in (hx - 2, hx, hx + 2):
                c.line([(tx, 59), (tx, 63)], EL)
            c.line([(hx - 2, 63), (hx + 3, 63)], EL)
        else:
            c.put(c.m_ellipse(hx + 0.5, 60, 2.5, 3.5), EL)
            c.put(edge(c.m_ellipse(hx + 0.5, 60, 2.5, 3.5)), ED)
        h = c.m_blob(hx + 1, 82, 6, 5, 0.1, 12, seed=hx)
        c.put(h, HUL)
        c.put(edge(h), ED)
        for k in range(3):
            c.px(hx - 2 + k * 2, 80, ED)
    c.set_corder_radial(80, 95, noise=0.12, seed=61)
    return c


# =============================================================================
# DINNER - SHARED CONSCIOUSNESS (320 x 180)
# =============================================================================
def dinner_shared_bg():
    c = Canvas(320, 180, VOID)
    yy, xx = np.mgrid[0:180, 0:320].astype(np.float32)
    vx, vy = 160, 58
    d = np.sqrt((xx - vx) ** 2 + ((yy - vy) * 1.3) ** 2)
    for r, role in ((150, BG), (96, BGL), (52, SD), (26, SU)):
        c.dither(d < r + 12, role, np.clip((r + 12 - d) / 12, 0, 1))
    # an endless table converging to a CRT at the vanishing point
    tab = c.m_poly([(vx - 4, vy + 6), (vx + 4, vy + 6), (300, 179), (20, 179)])
    c.put(tab, EN)
    rows = [vy + 6 + int(((k / 10) ** 2) * (179 - vy - 6)) for k in range(11)]
    for y in rows:
        c.line([(0, y), (319, y)], VOID) if False else None
    for y in rows[1:]:
        hw = (y - vy - 6) / (179 - vy - 6) * 140 + 4
        c.line([(int(vx - hw), y), (int(vx + hw), y)], ED)
    c.put(edge(tab), INK)
    # repeated parents: identical silhouettes receding on both sides
    for k, y in enumerate(rows[2:9]):
        t = (y - vy - 6) / (179 - vy - 6)
        hw = t * 140 + 4
        s = 3 + t * 30
        for side, role in ((-1, EL), (1, SL)):
            cx = vx + side * (hw + s * 0.6)
            head = c.m_ellipse(cx, y - s * 1.3, s * 0.42, s * 0.48)
            body = c.m_ellipse(cx, y - s * 0.2, s * 0.75, s * 0.7) & c.m_rect(0, 0, 319, int(y))
            c.put(body | head, role)
            c.put(edge(body | head), INK)
        # plates repeat too
        pm = c.m_ellipse(vx - hw * 0.45, y - 1, max(1, hw * 0.12), max(1, hw * 0.035))
        c.put(pm, HI)
        pm = c.m_ellipse(vx + hw * 0.45, y - 1, max(1, hw * 0.12), max(1, hw * 0.035))
        c.put(pm, HI)
    # hanging lamps receding overhead (near = big and high, far = small and low)
    for t in (0.12, 0.32, 0.72):
        ly = int(vy - 8 - t * 62)
        w = int(3 + t * 16)
        c.line([(vx, 0), (vx, ly)], ED)
        lm = c.m_poly([(vx - w, ly), (vx + w, ly), (vx + w + 2 + w // 3, ly + w // 2 + 2), (vx - w - 2 - w // 3, ly + w // 2 + 2)])
        c.put(lm, HU)
        c.put(edge(lm), INK)
        c.rect(vx - w // 2, ly + w // 2 + 3, vx + w // 2, ly + w // 2 + 3, HUL)
    # the CRT at the vanishing point, showing the security-camera view (tiny)
    m = c.m_rect(vx - 9, vy - 8, vx + 9, vy + 6)
    c.put(m, EL)
    c.put(edge(m), INK)
    c.rect(vx - 7, vy - 6, vx + 7, vy + 3, VOID)
    c.rect(vx - 5, vy - 1, vx + 5, vy + 2, HUL)
    for hx in (vx - 4, vx, vx + 4):
        c.px(hx, vy - 3, EL)
    c.px(vx + 6, vy - 5, WARN)
    c.set_corder_radial(vx, vy, noise=0.22, seed=71)
    return c


def dinner_shared_fg():
    c = Canvas(320, 180)
    yy, xx = np.mgrid[0:180, 0:320]
    # Bahb's place, foreground: plate, hands - half amber, half purple
    p = c.m_ellipse(160, 166, 46, 11)
    c.put(p, HI)
    c.put(edge(p), ED)
    c.put(edge(c.m_ellipse(160, 166, 36, 8)), EL)
    c.put(c.m_blob(150, 165, 8, 3, 0.2, 10, seed=8), HU)
    c.put(c.m_blob(172, 166, 7, 3, 0.2, 10, seed=9), SU)
    for (hx, role, out) in ((104, HUL, EN), (216, PAL_, SU)):
        h = c.m_blob(hx, 176, 11, 7, 0.12, 12, seed=hx)
        c.put(h, role)
        c.put(edge(h), out)
    c.set_corder_radial(160, 58, noise=0.22, seed=71)
    return c


def dinner_shared_geo():
    c = Canvas(320, 180)
    yy, xx = np.mgrid[0:180, 0:320]
    c.reveal(80)
    c.put(((xx - 160) % 16 == 0) & (yy < 50), SD)
    c.reveal(160)
    c.put((yy % 8 == 0) & (yy < 50), SD)
    return c


ALL = {
    "bedroom_physical": (bedroom_physical, bedroom_physical_geo),
    "bedroom_physical_fg": (lambda: desk("p", EL, EN, HI, HUL), None),
    "bedroom_digital_fg": (lambda: desk("d", HI, EN, EN, HI), None),
    "bedroom_connection_fg": (lambda: desk("c", SU, BG, SD, PAL_), None),
    "bedroom_digital": (bedroom_digital, bedroom_digital_geo),
    "bedroom_subconscious": (bedroom_subconscious, bedroom_subconscious_geo),
    "bedroom_connection": (bedroom_connection, bedroom_connection_geo),
    "dinner_cam_bg": (dinner_cam_bg, None),
    "dinner_cam_fg": (dinner_cam_fg, dinner_cam_fg_geo),
    "dinner_pov_bg": (dinner_pov_bg, None),
    "dinner_pov_fg": (dinner_pov_fg, None),
    "dinner_shared_bg": (dinner_shared_bg, dinner_shared_geo),
    "dinner_shared_fg": (dinner_shared_fg, None),
}
DEFAULT_PAL = {"bedroom_physical": "physical", "bedroom_digital": "digital",
               "bedroom_subconscious": "subconscious", "bedroom_connection": "connection",
               "dinner_cam": "physical", "dinner_pov": "physical", "dinner_shared": "connection"}


def main():
    only = [a for a in sys.argv[1:] if not a.startswith("--") and "/" not in a]
    preview = sys.argv[sys.argv.index("--preview") + 1] if "--preview" in sys.argv else None
    pals = load_palettes(os.path.join(HERE, "palettes.json"))
    os.makedirs(OUT, exist_ok=True)
    built = {}
    for name, (fn, geo) in ALL.items():
        if only and not any(name.startswith(o) for o in only):
            continue
        c = fn()
        c.export(os.path.join(OUT, name + ".png"))
        g = geo() if geo else None
        if g is not None:
            g.export(os.path.join(OUT, name + "_geo.png"))
        built[name] = (c, g)
        print("  ", name, "+geo" if g is not None else "")
    if preview:
        from PIL import Image
        os.makedirs(preview, exist_ok=True)
        for name, (c, g) in built.items():
            key = next(k for k in DEFAULT_PAL if name.startswith(k))
            pal = pals["environment"][DEFAULT_PAL[key]]["colors"]
            im = c.render(pal)
            k = 4 if c.w == 320 else 8
            upscale(im, k).save(os.path.join(preview, name + ".png"))
            if g is not None:
                im2 = im.copy()
                im2.alpha_composite(g.render(pal, geometry=1.0))
                upscale(im2, k).save(os.path.join(preview, name + "_geo1.png"))


if __name__ == "__main__":
    main()
