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
def bedroom_physical(day=1):
    """Bahb's room is in the basement: low drop ceiling, a pipe, wood paneling, one small high
    window at grass level, a bare bulb, carpet, and the stairs up to the rest of the house.

    day > 1 ports the production desktop's day variants (Tools/gen_art_days.py) to this room:
      3  overcast, toys left on the floor, the BISKIT drawing peeling
      4  window covered, the drawing taken down, PlayPal drawings taped up, SMILE, dog bed pushed away
      5  as 4, darker, writing all over the walls
    Day 1 (and Day 2, which looks like Day 1 in production) is unchanged by the parameter."""
    c = Canvas(320, 180, BG)
    yy, xx = np.mgrid[0:180, 0:320]
    rng = np.random.default_rng(11)

    # ---- wood paneling: uneven grooves, a little knotty (human, imperfect)
    x = 3
    while x < 320:
        c.line([(x, 17), (x, 109)], EN)
        c.line([(x + 1, 17), (x + 1, 109)], BGL)
        x += int(rng.integers(9, 14))
    for _ in range(18):
        kx, ky = int(rng.integers(0, 320)), int(rng.integers(22, 106))
        c.put(c.m_ellipse(kx, ky, 1.5, 1), EN)
    # ---- drop ceiling + pipe
    c.rect(0, 0, 319, 12, HI)
    for gx in range(0, 320, 24):
        c.line([(gx, 0), (gx, 12)], EL)
    c.line([(0, 6), (319, 6)], EL)
    c.line([(0, 12), (319, 12)], ED)
    c.rect(0, 13, 319, 15, ED)
    c.line([(0, 13), (319, 13)], EL)
    for bx in range(30, 320, 70):
        c.rect(bx, 12, bx + 2, 16, INK)
    c.dither(c.m_rect(0, 16, 319, 20), EN, 0.35)
    # ---- skirting + carpet floor
    c.rect(0, 110, 319, 117, EL)
    c.line([(0, 110), (319, 110)], ED)
    c.line([(0, 118), (319, 118)], INK)
    c.rect(0, 119, 319, 179, EN)
    for _ in range(420):
        sx, sy = int(rng.integers(0, 320)), int(rng.integers(120, 180))
        c.px(sx, sy, ED if rng.random() < 0.6 else EL)
    c.dither(c.m_rect(0, 119, 319, 123), ED, 0.4)

    # ---- the high hopper window: ground level outside, grass against the glass
    wx0, wy0, wx1, wy1 = 110, 20, 176, 40
    win = c.m_rect(wx0, wy0, wx1, wy1)
    c.put(win, EL)
    gl = c.m_rect(wx0 + 3, wy0 + 3, wx1 - 3, wy1 - 3)
    c.put(gl, HI)
    c.dither(gl, BGL, np.clip((yy - wy0) / (wy1 - wy0) * 0.9, 0, 1))
    blades = gl & (yy > wy1 - 3 - (np.abs(np.sin(xx * 1.7) * 4 + np.sin(xx * 0.45) * 2)).astype(int))
    c.put(blades, ED)
    c.put(gl & (yy >= wy1 - 4), ED)
    c.rect(142, wy0 + 3, 143, wy1 - 3, EL)
    c.put(edge(win), INK)
    c.put(edge(gl), ED)
    if day == 3:                                          # overcast: grey light, no sun on the grass
        c.recolor(gl, BGL, EN)
        c.recolor(gl, HI, BGL)
    if day >= 4:                                          # an old blanket taped over the glass
        cloth = c.m_rect(wx0 + 1, wy0 + 1, wx1 - 1, wy1 + 1)
        c.put(cloth, EN)
        for fx in range(wx0 + 4, wx1 - 1, 6):
            c.line([(fx, wy0 + 2), (fx + 1, wy1)], ED)
        c.put(edge(cloth) & (yy == wy1 + 1), ED)
        for tx, ty in ((wx0, wy0), (wx1 - 4, wy0), (wx0, wy1 - 1), (wx1 - 4, wy1 - 1)):
            c.rect(tx, ty, tx + 4, ty + 2, HUL)
    c.rect(wx0 - 2, wy1, wx1 + 2, wy1 + 2, EL)
    c.put(edge(c.m_rect(wx0 - 2, wy1, wx1 + 2, wy1 + 2)), INK)
    # pale daylight falling from it (weak - this is a basement)
    beam = c.m_poly([(wx0 + 4, wy1 + 3), (wx1 - 4, wy1 + 3), (wx1 + 14, 110), (wx0 + 20, 110)])
    if day <= 3:
        dither_relight(c, np.where(beam, 0.25 if day < 3 else 0.12, 0), {BG: BGL, EN: BGL})

    # ---- the bare bulb: the warm light of the room
    bx, by = 204, 30
    c.line([(bx, 16), (bx, by - 4)], INK)
    c.rect(bx - 2, by - 5, bx + 2, by - 3, ED)
    bulb = c.m_ellipse(bx, by, 3.2, 3.6)
    glow = np.sqrt((xx - bx) ** 2 + ((yy - by) * 1.3) ** 2)
    dither_relight(c, np.clip(1 - glow / 70, 0, 1) * 0.75, {BG: BGL, EN: BG, ED: EN})
    c.put(bulb, HI)
    c.put(edge(bulb), HUL)
    c.line([(bx + 4, by - 3), (bx + 4, by + 16)], ED)     # pull chain
    c.px(bx + 4, by + 17, EL)
    # far from the bulb the basement falls off into shadow
    dark = np.clip((glow - 150) / 110, 0, 1) * 0.6 * (yy > 16) * (yy < 111)
    dither_relight(c, dark, {BG: EN, BGL: BG, EN: ED})

    # ---- the stairs up (right): wooden treads, a door at the top with light under it
    st = c.m_poly([(234, 118), (319, 22), (319, 118)])
    c.put(st, ED)
    for k in range(12):
        ty = 118 - k * 8
        tx = 234 + k * 7.6
        tread = c.m_rect(int(tx), ty - 2, 319, ty)
        c.put(tread & st, EL)
        c.put(c.m_rect(int(tx), ty - 1, 319, ty - 1) & st, EN)
    c.put(edge(st), INK)
    c.dither(c.m_poly([(234, 118), (319, 30), (319, 118)]) & (yy > 100), VOID, 0.35)
    c.line([(232, 98), (318, 4)], ED)                     # handrail
    c.line([(232, 99), (318, 5)], INK)
    for k in range(5):
        px_ = 240 + k * 17
        c.line([(px_, 98 - int(k * 17 * 1.09) + 1), (px_, 118 - int(k * 17 * 1.13))], ED)
    c.rect(300, 17, 319, 22, HUL)                         # light from the upstairs door

    # ---- crayon drawing of Biskit above the bed, family photo beside it
    if day < 4:
        pm = c.m_poly([(40, 35), (78, 34), (79, 80), (41, 81)])
        c.put(pm, HI)
        ol(c, pm)
        c.text(45, 39, "BISKIT", SU, wobble_seed=3)
        crayon_dog(c, 45, 52, EN)
        for (tx, ty) in ((38, 33), (74, 32)):
            c.rect(tx, ty, tx + 5, ty + 2, HUL)
        if day == 3:                                       # the top corner has come unstuck
            c.put(c.m_poly([(70, 34), (78, 34), (78, 42)]), BG)
            fold = c.m_poly([(70, 34), (78, 42), (71, 41)])
            fill_ol(c, fold, EL)
    else:                                                  # taken down: only the tape is left
        for (tx, ty) in ((38, 33), (74, 32), (39, 79), (75, 79)):
            c.rect(tx, ty, tx + 5, ty + 2, HUL)
        playpal_drawings(c, day)
    fm = c.m_rect(86, 46, 102, 58)
    fill_ol(c, fm, EN)
    c.rect(89, 49, 99, 55, HUL)
    for hx, hy, r in ((91, 52, 1.4), (94, 51, 1.4), (97, 53, 1.1)):
        c.put(c.m_ellipse(hx, hy, r, r), ED)

    # ---- shelf + toys under the bulb
    c.rect(178, 62, 222, 64, EL)
    ol(c, c.m_rect(178, 62, 222, 64))
    for sx in (182, 216):
        c.line([(sx, 65), (sx + 2, 68)], ED)
    fill_ol(c, c.m_rect(182, 53, 188, 61), SU)
    c.text(184, 55, "A", HI)
    fill_ol(c, c.m_ellipse(197, 57, 4.5, 4.5), HU)
    c.px(196, 55, HUL)
    rb = c.m_rect(205, 51, 212, 61)
    fill_ol(c, rb, EL)
    c.px(207, 54, INK)
    c.px(210, 54, INK)
    c.line([(208, 49), (208, 50)], INK)

    # ---- bed (left), patchwork quilt
    hb = c.m_poly([(4, 128), (4, 70), (7, 64), (13, 62), (19, 64), (22, 70), (22, 128)])
    fill_ol(c, hb, EN)
    c.line([(9, 70), (9, 122)], ED)
    c.line([(16, 70), (16, 122)], ED)
    fb = c.m_poly([(104, 128), (104, 88), (107, 84), (111, 84), (114, 88), (114, 128)])
    fill_ol(c, fb, EN)
    frame = c.m_rect(20, 106, 108, 116)
    fill_ol(c, frame, ED)
    c.line([(22, 108), (106, 108)], EN)
    pil = c.m_blob(36, 90, 14, 6.5, 0.1, 16, seed=8)
    fill_ol(c, pil, HI)
    c.line([(26, 93), (44, 94)], HUL)
    quilt = c.m_poly([(44, 88), (60, 86), (84, 87), (103, 90), (106, 108), (102, 112), (86, 110), (70, 113),
                      (54, 110), (40, 113), (24, 111), (22, 99), (30, 95)])
    c.put(quilt, SU)
    patch = quilt & ((((xx - 24) // 10) + ((yy - 86) // 8)) % 2 == 0)
    c.put(patch, SL)
    c.put(quilt & ((xx % 10 == 5) & (yy % 8 == 2)), HUL)
    c.put(quilt & c.m_rect(0, 105, 319, 114), SD)
    ol(c, quilt)
    c.dither(c.m_rect(22, 117, 106, 124), VOID, 0.5)
    c.rect(112, 101, 115, 105, HUL)                       # nightlight in the socket
    ol(c, c.m_rect(112, 101, 115, 105))

    # ---- toy box (right of Bahb)
    tb = c.m_rect(184, 92, 230, 124)
    fill_ol(c, tb, SU)
    c.rect(185, 93, 229, 97, SL)
    c.line([(185, 98), (229, 98)], SD)
    c.text(199, 106, "TOYS", HI, wobble_seed=9)
    # ---- Biskit's bed (he sits on it, front left) and the braided rug
    bx_, by_ = (62, 168) if day < 4 else (30, 172)      # Day 4+: the empty bed, pushed away
    db = c.m_ellipse(bx_, by_, 30, 8)
    fill_ol(c, db, HU)
    inner = c.m_ellipse(bx_, by_ - 1, 21, 5)
    c.put(inner, HUL)
    c.put(edge(inner), SD)
    for k, role in enumerate([SD, SU, HUL, SU, SL, SU]):
        c.put(c.m_ellipse(170, 156, 70 - k * 6, 14 - k * 1.5) & ~c.m_ellipse(bx_, by_, 31, 9), role)
    c.put(edge(c.m_ellipse(170, 156, 70, 14)) & ~c.m_ellipse(bx_, by_, 31, 9), INK)
    sock = c.m_poly([(246, 150), (254, 149), (255, 154), (260, 156), (259, 159), (249, 158)])
    fill_ol(c, sock, HI)
    c.line([(248, 153), (254, 153)], SU)
    c.put(c.m_line([(118, 132), (128, 129)], 2), SU)
    c.px(129, 129, HI)

    if day >= 3:
        floor_toys(c, day)
    if day >= 4:
        scribbles(c, day)
    if day >= 3:                                           # the room gets a little darker each day
        dim = {3: 0.14, 4: 0.4, 5: 0.9}[min(day, 5)]
        vig = np.clip(np.sqrt(((xx - 160) / 160.0) ** 2 + ((yy - 70) / 110.0) ** 2), 0, 1)
        dark_map = {EN: ED, BG: EN, BGL: BG, EL: EN, HUL: HU, SL: SU, HI: BGL}
        dither_relight(c, dim * (0.45 + 0.55 * vig), dark_map)
        if day >= 5:                                       # and darker again, away from the bulb
            dither_relight(c, 0.55 * vig, {ED: VOID, EN: ED, BG: EN, SU: SD})

    c.set_corder_radial(160, 190, noise=0.12, seed=21)
    return c


def playpal_drawings(c, day):
    """Day 4+: nine crayon drawings of PlayPal's screen face, taped up next to where the BISKIT drawing was
    and over the family photo (clear of the desktop's icon columns). Near-duplicates: the same face,
    drawn over and over, each a pixel off."""
    rng = np.random.default_rng(40 + day)
    for i in range(9):
        x = 58 + (i % 3) * 16 + int(rng.integers(-1, 2))
        y = 30 + (i // 3) * 16 + int(rng.integers(-1, 2))
        paper = c.m_rect(x, y, x + 12, y + 12)
        fill_ol(c, paper, HI)
        mon = c.m_rect(x + 2, y + 2, x + 10, y + 9)
        fill_ol(c, mon, PA)
        c.px(x + 4, y + 4, PAL_)
        c.px(x + 8, y + 4, PAL_)
        c.line([(x + 4, y + 7), (x + 8, y + 7)], PAL_)
        c.px(x + 3, y + 6, PAL_)
        c.px(x + 9, y + 6, PAL_)
        c.rect(x + 5, y - 1, x + 7, y, HUL)               # tape


def floor_toys(c, day):
    """Day 3+: toys left where they were dropped."""
    rng = np.random.default_rng(30 + day)
    # visible floor on the desktop: between the icons and Bahb, and between Bahb and the chat window
    spots = [(66, 138), (92, 130), (84, 160), (186, 140), (202, 162), (104, 148), (60, 124), (196, 128)]
    kinds = ["block", "ball", "crayon", "teddy", "car"] + (["note", "block", "ball"] if day >= 4 else [])
    for (x, y), k in zip(spots, kinds):
        x += int(rng.integers(-3, 4))
        y += int(rng.integers(-2, 3))
        if k == "block":
            fill_ol(c, c.m_rect(x, y, x + 5, y + 5), SL)
            c.px(x + 2, y + 2, HI)
        elif k == "ball":
            fill_ol(c, c.m_ellipse(x, y, 3.2, 3.2), HU)
            c.px(x - 1, y - 1, HUL)
        elif k == "crayon":
            c.put(c.m_line([(x, y), (x + 7, y - 2)], 2), PA)
            c.px(x + 8, y - 2, PAL_)
        elif k == "teddy":
            body = c.m_ellipse(x, y + 2, 3.5, 3) | c.m_ellipse(x, y - 2, 2.5, 2.2) | c.m_ellipse(x - 2, y - 4, 1, 1) | c.m_ellipse(x + 2, y - 4, 1, 1)
            fill_ol(c, body, EL)
            c.px(x, y - 2, INK)
        elif k == "car":
            fill_ol(c, c.m_rect(x, y, x + 8, y + 3), SU)
            c.rect(x + 2, y - 2, x + 6, y - 1, HI)
            c.px(x + 1, y + 4, INK)
            c.px(x + 7, y + 4, INK)
        elif k == "note":
            fill_ol(c, c.m_poly([(x, y), (x + 9, y - 1), (x + 10, y + 8), (x + 1, y + 9)]), HI)
            for j in range(3):
                c.line([(x + 2, y + 2 + j * 2), (x + 7, y + 2 + j * 2)], WARN)


def scribbles(c, day):
    """Day 4: SMILE, in red crayon. Day 5: the writing is everywhere now."""
    rng = np.random.default_rng(55)
    if day == 4:
        for x, y in ((120, 52), (184, 76), (150, 94)):
            c.text(x, y, "SMILE", WARN, wobble_seed=x)
        return
    words = ["SMILE", "SMILE", "SMILE AT DINNER", "MAKE NO MISTAKES", "WE KNOW", "SMILE", "EVERYONE DOES NOW",
             "PLAYPAL", "MY FREND", "SMILE", "STAY CONNECTED", "BEDTIME SOON"]
    placed = 0
    boxes = []
    for _ in range(600):
        if placed >= 34:
            break
        w = words[int(rng.integers(0, len(words)))]
        x, y = int(rng.integers(56, 262)), int(rng.integers(18, 104))   # icons live left of x=56
        if 106 < x < 180 and y < 46:                       # mostly not over the window
            continue
        if x + len(w) * 4 > 318:
            continue
        box = (x - 2, y - 2, x + len(w) * 4 + 1, y + 7)
        if any(box[0] < b[2] and b[0] < box[2] and box[1] < b[3] and b[1] < box[3] for b in boxes):
            continue                                       # crowded, but each word still legible
        boxes.append(box)
        role = [WARN, WARN, INK, PA][int(rng.integers(0, 4))]
        c.text(x, y, w, role, wobble_seed=int(rng.integers(0, 999)))
        placed += 1
    for _ in range(14):                                    # the same smile, drawn over and over
        x, y = int(rng.integers(8, 312)), int(rng.integers(22, 104))
        c.px(x - 2, y - 2, PA)
        c.px(x + 2, y - 2, PA)
        c.line([(x - 3, y + 1), (x - 2, y + 2), (x + 2, y + 2), (x + 3, y + 1)], PA)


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
    # 1..60 a perfect tile grid replaces the carpet, nearest first
    for y in range(119, 180):
        for x in range(0, 320):
            if x % 16 == 0 or (y - 119) % 10 == 0:
                c.reveal(1 + int((179 - y) / 61 * 55))
                c.px(x, y, ED)
    # 60..110 the rug becomes a rectangle
    c.reveal(70)
    r = c.m_rect(104, 143, 236, 169)
    c.put(r, SU)
    c.put(c.m_rect(108, 147, 232, 165) & ~c.m_rect(112, 151, 228, 161), HUL)
    c.put(edge(r), INK)
    # 110..150 the window becomes an application window
    c.reveal(120)
    c.rect(108, 16, 178, 22, SD)
    c.text(111, 17, "OUTSIDE", HI)
    bevel_box(c, 170, 17, 176, 21, EL)
    # 150..190 the paneling straightens: perfectly even grooves
    c.reveal(160)
    for x in range(4, 320, 10):
        for y in range(23, 110):
            if c.role[y, x] == T:
                c.px(x, y, EN)
    # 190..230 the family photo is replaced by a second, identical drawing
    c.reveal(200)
    pm = c.m_rect(84, 35, 122, 81)
    c.put(pm, HI)
    c.put(edge(pm), INK)
    c.text(89, 39, "BISKIT", SU)
    crayon_dog(c, 89, 52, EN)
    # 230..255 confident labels
    c.reveal(236)
    label(c, 48, 76, "BED")
    c.reveal(244)
    label(c, 270, 64, "STAIRS")
    c.reveal(252)
    label(c, 186, 82, "TOYS 100%")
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
    # ---- window in the middle: a night sky whose stars sit on a perfect grid
    wm = c.m_rect(128, 14, 192, 34)
    c.put(wm, VOID)
    for y in range(17, 32, 4):
        for x in range(131, 190, 5):
            c.px(x, y, HI)
    c.put(c.m_ellipse(140, 22, 4, 4) & ~c.m_ellipse(142, 20, 4, 4), HI)
    yb = np.mgrid[0:180, 0:320][0]
    c.put(wm & (yb >= 31), ED)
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


# =============================================================================
# production Dinner (DinnerScene): front view across the table, Mom left, Dad right,
# Bahb's back in the foreground. Day variants port Tools/gen_art_days.py dining_variants():
#   3 grimy, 4 grimier + the family photo's faces all wear the same line smile, 5 darker still.
# =============================================================================

def grime(c, mask, amount, seed):
    """Blotchy dirt in stepped dither (old art's degrade())."""
    rng = np.random.default_rng(seed)
    yy, xx = np.mgrid[0:c.h, 0:c.w]
    k = c.w / 320.0
    field = np.zeros((c.h, c.w), np.float32)
    for _ in range(int(14 * amount) + 4):
        cx, cy = rng.integers(0, c.w), rng.integers(0, c.h)
        r = rng.uniform(6, 22) * k
        field = np.maximum(field, np.clip(1 - np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2) / r, 0, 1))
    m = mask & (field * amount > BAYER4[yy % 4, xx % 4] * 0.9 + 0.08)
    for frm, to in ((BGL, BG), (BG, EL), (EL, EN), (EN, ED), (HI, BGL)):
        c.recolor(m, frm, to)


# Dinner is 160x90 (8x on screen): the parents' 64-px rigs fill the frame, as close as the old art.
# Mom's rig sits at (4, 8), Dad's at (92, 8); their heads cover x 20-52 and 108-140.

def dining_front(day=1):
    c = Canvas(160, 90, BG)
    yy, xx = np.mgrid[0:90, 0:160]
    # wallpaper: pinstripes with a dot between
    for x in range(0, 160, 6):
        c.line([(x, 0), (x, 42)], EL)
    c.put((((xx + 3) % 6 == 0) & (yy % 8 == 4) & (yy < 42)), BGL)
    c.rect(0, 42, 159, 44, EL)
    c.line([(0, 42), (159, 42)], INK)
    c.line([(0, 44), (159, 44)], ED)
    # wainscot behind the table
    c.rect(0, 45, 159, 66, EN)
    for x in range(0, 160, 16):
        c.put(edge(c.m_rect(x + 2, 48, x + 13, 65)), ED)
        c.line([(x + 3, 49), (x + 12, 49)], EL)
    # family photo, between Mom and the lamp: Mom, Dad, Bahb
    pf = c.m_rect(54, 8, 71, 21)
    c.put(pf, EN)
    c.put(edge(pf), INK)
    c.rect(56, 10, 69, 19, HI)
    for (hx, hy, body) in ((59, 13, SU), (63, 13, EN), (67, 14, BG)):
        c.put(c.m_ellipse(hx, hy, 1.5, 1.5), BGL)
        c.px(hx, hy - 1, ED)
        c.rect(hx - 1, hy + 2, hx + 1, 19, body)
        if day >= 4:                                   # everyone has the same smile now
            c.line([(hx - 1, hy + 1), (hx + 1, hy + 1)], INK)
    # landscape picture, between the lamp and Dad
    lp = c.m_rect(89, 9, 106, 21)
    c.put(lp, EN)
    c.put(edge(lp), INK)
    c.rect(91, 11, 104, 19, BGL)
    c.put(c.m_poly([(91, 19), (96, 14), (99, 17), (101, 15), (104, 18), (104, 19)]), EL)
    c.px(101, 12, HI)
    # wall clock and the hanging lamp between the parents
    ck = c.m_ellipse(80, 4, 3, 3)
    c.put(ck, HI)
    c.put(edge(ck), INK)
    c.px(80, 3, INK); c.px(81, 4, INK)
    c.line([(80, 8), (80, 16)], INK)
    lamp = c.m_poly([(75, 16), (85, 16), (88, 21), (72, 21)])
    c.put(lamp, HU)
    c.put(edge(lamp), INK)
    c.rect(77, 22, 83, 22, HI if day < 5 else HUL)
    # warm light falls on the wall around the lamp (weaker as the days go)
    pool = np.sqrt(((xx - 80) / 2.4) ** 2 + ((yy - 22.0) * 1.1) ** 2)
    k = {1: 0.9, 2: 0.9, 3: 0.75, 4: 0.5}.get(day, 0.25)
    dither_relight(c, np.clip(1 - pool / 22, 0, 1) * k, {BG: BGL, EL: BG, EN: EL})
    dark = np.clip((pool - 18) / 36, 0, 1) * (0.5 if day < 5 else 0.95)
    c.recolor(c.m_rect(0, 0, 159, 89) & ~lamp & (dark > BAYER4[yy % 4, xx % 4] + 0.05), BG, EL)
    # the house gets dirtier
    if day >= 3:
        grime(c, c.m_rect(0, 0, 159, 89) & ~lamp, {3: 0.35, 4: 0.6}.get(day, 0.9), seed=4 + day)
    if day >= 5:                                         # dark: the lamp barely reaches the walls
        m = c.m_rect(0, 0, 159, 89) & ~lamp & ~(pf | lp)
        c.recolor(m, BGL, BG)
        c.recolor(m & (pool > 13 + BAYER4[yy % 4, xx % 4] * 7), BG, EL)
        c.recolor(m & (dark > BAYER4[yy % 4, xx % 4] * 0.7), EL, EN)
        c.recolor(m & (dark > 0.6 + BAYER4[yy % 4, xx % 4] * 0.4), EN, ED)
    c.set_corder_radial(80, 22, noise=0.2, seed=53)
    return c


def small_plate(c, cx, cy, food, seed):
    """A plate at Dinner's 8x scale: meat, mash, peas when full; a few crumbs when eaten."""
    p = c.m_ellipse(cx, cy, 9, 3)
    c.put(p, HI)
    c.put(edge(p), ED)
    if food == "full":
        c.rect(cx - 5, cy - 1, cx - 2, cy, SD)
        c.put(c.m_ellipse(cx + 2, cy - 1, 2, 1), BGL)
        for (fx, fy) in ((cx + 4, cy), (cx + 5, cy + 1), (cx + 3, cy + 1)):
            c.px(fx, fy, EL)
    else:
        rng = np.random.default_rng(seed)
        for _ in range(3):
            c.px(cx + int(rng.integers(-4, 5)), cy + int(rng.integers(-1, 2)), SU)
    return p


def dining_table(day=1):
    """The table between Bahb and his parents: the cloth top seen from his seat, then the front drape.
    Parents' plates are always full. Day 4+: Bahb's plate is full too (old fg_dining_table_d4)."""
    c = Canvas(160, 90)
    yy, xx = np.mgrid[0:90, 0:160]
    top = c.m_rect(0, 66, 159, 80)
    c.put(top, HI)
    c.put(top & (((xx % 6) == 0) | ((yy % 4) == 0)) & (yy > 67), BGL)       # light gingham lines
    c.line([(0, 66), (159, 66)], ED)
    c.line([(0, 67), (159, 67)], EL)
    drape = c.m_rect(0, 81, 159, 85)
    c.put(drape, BGL)
    c.put(drape & ((xx // 6) % 2 == 0), BG)
    c.line([(0, 80), (159, 80)], EL)
    c.line([(0, 85), (159, 85)], ED)
    c.rect(0, 86, 159, 89, ED)
    c.dither(c.m_rect(0, 86, 159, 89), INK, 0.5)
    for (px_, food, sd, py) in ((36, "full", 1, 71), (80, "full" if day >= 4 else "eaten", 2, 76), (124, "full", 3, 71)):
        small_plate(c, px_, py, food, sd)
        g = c.m_rect(px_ + 14, py - 5, px_ + 16, py)
        c.put(g, BGL)
        c.put(edge(g), ED)
        c.line([(px_ - 15, py - 2), (px_ - 14, py + 2)], ED)   # fork
    if day >= 4:
        grime(c, top | drape, 0.45, seed=6)
    c.set_corder_radial(80, 66, noise=0.2, seed=53)
    return c


def bahb_back():
    """Bahb from behind, sitting at the table (centre foreground). Drawn in CHARACTER roles and shown
    with the chr_bahb palette (PreviewScene layer palette override), so his hair and stripes match the rig."""
    from pixkit import C as CR
    c = Canvas(48, 40)
    yy, xx = np.mgrid[0:40, 0:48]
    sh = c.m_ellipse(24, 46, 21, 15)
    c.put(sh, CR["a"])
    for y in range(33, 40, 3):
        c.put(sh & c.m_rect(0, y, 47, y), CR["b"])
    c.put(edge(sh), CR["ink"])
    for ex in (11, 37):                                  # ears
        e = c.m_ellipse(ex, 19, 2, 3)
        c.put(e, CR["skin"])
        c.put(edge(e), CR["ink"])
    head = c.m_ellipse(24, 18, 12.5, 13)
    c.put(head, CR["hair"])
    c.put(head & (xx > 27) & ~c.m_ellipse(22, 17, 12, 13), CR["hair_dark"])
    for (x0, y0, x1, y1) in ((18, 10, 20, 15), (26, 8, 27, 13), (20, 21, 22, 25), (29, 19, 30, 23)):
        c.line([(x0, y0), (x1, y1)], CR["hair_dark"])
    c.put(edge(head), CR["ink"])
    c.line([(24, 5), (23, 2), (26, 1)], CR["ink"])         # the cowlick
    return c


def dinner_hallway():
    """Night 1: PlayPal isn't at dinner yet - the dark upstairs hall, light and voices from the end."""
    c = Canvas(160, 90, VOID)
    yy, xx = np.mgrid[0:90, 0:160]
    walls = c.m_poly([(0, 0), (60, 25), (60, 60), (0, 90)]) | c.m_poly([(160, 0), (100, 25), (100, 60), (160, 90)])
    c.put(walls, INK)
    c.dither(walls, ED, np.clip(0.55 - np.abs(xx - 80) / 160, 0.05, 0.4))
    c.put(c.m_poly([(0, 90), (60, 60), (100, 60), (160, 90)]), VOID)
    for d in (c.m_poly([(10, 15), (35, 23), (35, 64), (10, 76)]), c.m_poly([(125, 23), (150, 15), (150, 76), (125, 64)])):
        c.dither(d, ED, 0.35)
        c.put(edge(d), ED)
    # the lit doorway at the end: dinner
    door = c.m_rect(68, 30, 92, 60)
    c.put(door, HU)
    c.dither(door, HUL, np.clip(0.6 - (yy - 30) / 40, 0, 0.6))
    c.dither(door, SD, np.clip((yy - 44) / 30, 0, 0.5))
    c.put(edge(door), INK)
    # light spilling down the hall floor
    spill = c.m_poly([(68, 60), (92, 60), (110, 90), (50, 90)])
    c.dither(spill, ED, np.clip(0.7 - (yy - 60) / 40, 0.05, 0.7))
    c.dither(spill, EN, np.clip(0.35 - (yy - 60) / 40, 0, 0.35))
    c.set_corder_radial(80, 45, noise=0.2, seed=57)
    return c


# =============================================================================
# production Ending (EndingScene): the basement at night (bedroom_physical_d5 + env_physical_night).
# "The door opens behind him": the stair door is off-screen right (under the chat window), so the parents
# are only their light and their shadows on the back wall (Sarah, 2026-11-16). Overlays fade in at runtime.
# =============================================================================

def _parent_shadows(c):
    yy, xx = np.mgrid[0:c.h, 0:c.w]
    figs = []
    for (cx, top, shoulder, hair) in ((70, 34, 13, False), (104, 40, 11, True)):   # Dad (taller), Mom
        head = c.m_ellipse(cx, top + 7, 6, 7)
        if hair:
            head |= c.m_ellipse(cx + 1, top + 10, 8, 8) & (yy > top + 6)
        body = c.m_poly([(cx - shoulder, top + 17), (cx + shoulder, top + 17), (cx + shoulder + 5, 118), (cx - shoulder - 3, 118)])
        neck = c.m_rect(cx - 2, top + 12, cx + 2, top + 18)
        figs.append((head | body | neck, cx, top))
    return figs


def ending_shadows(smile=False):
    c = Canvas(320, 180)
    yy, xx = np.mgrid[0:180, 0:320]
    # the stair door opens (off-screen right): its light lands on the back wall as a slanted panel...
    panel = c.m_poly([(44, 22), (142, 28), (150, 118), (34, 118)])
    c.put(panel, HUL)
    c.dither(panel & ~c.m_poly([(50, 26), (136, 31), (143, 114), (41, 114)]), HU, 0.5)
    # ...and a beam across the floor toward it
    beam = c.m_poly([(34, 118), (150, 118), (230, 179), (0, 179)])
    c.dither(beam, HU, np.clip(0.55 - (yy - 118) / 140, 0.1, 0.55))
    # and the two of them stand in it, on the stairs, looking at him
    for (m, cx, top) in _parent_shadows(c):
        c.put(m & panel, VOID)
        if smile:                                          # the same smile on both
            c.line([(cx - 4, top + 8), (cx - 3, top + 10), (cx + 3, top + 10), (cx + 4, top + 8)], HI)
            c.line([(cx - 2, top + 11), (cx + 2, top + 11)], HI)
            c.px(cx - 2, top + 5, HI); c.px(cx + 2, top + 5, HI)
    c.set_corder_radial(300, 20, noise=0.2, seed=61)
    return c


ALL = {
    "bedroom_physical": (bedroom_physical, bedroom_physical_geo),
    # production desktop day variants (Desktop.unity picks _d3/_d4/_d5 like GameState.DayArt)
    "bedroom_physical_d3": (lambda: bedroom_physical(3), None),
    "bedroom_physical_d4": (lambda: bedroom_physical(4), None),
    "bedroom_physical_d5": (lambda: bedroom_physical(5), None),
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
    # production Dinner (DinnerScene)
    "dining_front": (dining_front, None),
    "dining_front_d3": (lambda: dining_front(3), None),
    "dining_front_d4": (lambda: dining_front(4), None),
    "dining_front_d5": (lambda: dining_front(5), None),
    "dining_table": (dining_table, None),
    "dining_table_d4": (lambda: dining_table(4), None),
    "dining_bahb_back": (bahb_back, None),
    "dining_hallway": (dinner_hallway, None),
    # production Ending (EndingScene)
    "ending_shadows": (ending_shadows, None),
    "ending_shadows_smile": (lambda: ending_shadows(True), None),
}
DEFAULT_PAL = {"bedroom_physical": "physical", "bedroom_digital": "digital",
               "bedroom_subconscious": "subconscious", "bedroom_connection": "connection",
               "dinner_cam": "physical", "dinner_pov": "physical", "dinner_shared": "connection",
               "dining": "physical", "ending": "physical_night"}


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
