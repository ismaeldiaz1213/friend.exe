"""
Character rigs for the art-direction playground (64x64 art pixels each).

Every character is split into layers so faces can change without regenerating sprites:
    body.png                 head/hair/clothes, no face
    eyes_<v>.png             both eyes (Bahb's are hand-imperfect: highlights on the same side)
    brows_<v>.png
    mouth_<v>.png
    extra_<v>.png            blush, tears, glasses, bandage ...
    rig.json                 layer list, named expressions, the five exploration states,
                             abstraction rules - read by the Unity CharacterDesign importer.

All layers share one 64x64 frame, so "symmetry" is just mirroring the left half of the
face layers in the shader (x=31 <-> x=32 axis). Faces are centred on that axis.

Usage:  .venv/bin/python Tools/graphics/gen_characters.py [--preview DIR]
"""
import json
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pixkit import C, Canvas, T, edge, load_palettes, upscale  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "ArtDirection", "Sprites", "Characters")
HERE = os.path.dirname(os.path.abspath(__file__))
W = H = 64

INK, SKD, SK, SKL = C["ink"], C["skin_dark"], C["skin"], C["skin_light"]
HRD, HR, AD, A, BD, B = C["hair_dark"], C["hair"], C["a_dark"], C["a"], C["b_dark"], C["b"]
ACC, EW, FEA, MTH, PAL, HL = C["accent"], C["eye_white"], C["feature"], C["mouth"], C["pal"], C["highlight"]

# glyph alphabet: one char -> role
G = {"#": INK, "w": EW, "p": FEA, "h": HL, "s": SK, "S": SKD, "L": SKL, "k": HRD, "K": HR,
     "m": MTH, "a": ACC, "P": PAL, "A": A, "d": AD, "B": B, "b": BD}


def glyph(c, x, y, rows, mirror=False):
    for j, row in enumerate(rows):
        r = row[::-1] if mirror else row
        for i, ch in enumerate(r):
            if ch in G:
                c.px(x + i, y + j, G[ch])


def pair(c, xl, y, rows_l, rows_r=None):
    """Draw a left feature at xl and its partner mirrored around the face axis (31.5).
    rows_r: explicit right-hand glyph (already oriented) for natural imperfection."""
    w = len(rows_l[0])
    xr = 63 - xl - (w - 1)
    glyph(c, xl, y, rows_l)
    if rows_r is None:
        glyph(c, xr, y, rows_l, mirror=True)
    else:
        glyph(c, xr, y, rows_r)


def new():
    return Canvas(W, H)


def finish(c, origin=(31.5, 30)):
    return c


def edge_order(body, layers, seed=7):
    """Contamination creeps in from the silhouette like a rim light; the face goes last."""
    from pixkit import _value_noise
    solid = body.role != T
    dist = np.zeros(solid.shape, np.float32)
    m = solid.copy()
    k = 0
    while m.any():
        e = edge(m)
        dist[e] = k
        m &= ~e
        k += 1
    rng = np.random.default_rng(seed)
    n = _value_noise(W, H, 5, rng)
    v = np.clip(dist / max(1, k - 1) * 0.8 + n * 0.2, 0, 1)
    body.corder[:] = (v * 230).astype(np.uint8)
    for lay in layers.values():
        lay.corder[:] = np.maximum(body.corder, 215)


def flip(rows):
    return [r[::-1] for r in rows]


# =============================================================================
# shared human eye glyphs (6 x 7) - left eye, highlight top-right of pupil
# =============================================================================
EYE = {
    # the highlight notch sits top-left in BOTH eyes (one light source). The symmetry
    # control mirrors the left eye, so the right highlight flips: subtly wrong.
    "open": [".####.", "#wwww#", "#whpw#", "#wppw#", "#wppw#", "#wwww#", ".####."],
    "look_l": [".####.", "#wwww#", "#ppww#", "#ppww#", "#ppww#", "#wwww#", ".####."],
    "look_r": [".####.", "#wwww#", "#wwpp#", "#wwpp#", "#wwpp#", "#wwww#", ".####."],
    "look_down": [".####.", "#wwww#", "#wwww#", "#whpw#", "#wppw#", "#wppw#", ".####."],
    "wide": [".####.", "#wwww#", "#wwww#", "#wwpw#", "#wwww#", "#wwww#", ".####."],
    "vacant": [".####.", "#wwww#", "#wppw#", "#wppw#", "#wppw#", "#wwww#", ".####."],
    "happy": ["......", "......", "..##..", ".#..#.", "#....#", "......", "......"],
    "half": ["......", ".####.", "#ssss#", "######", "#whpw#", "#wppw#", ".####."],
    "closed": ["......", "......", "......", "#....#", ".####.", "......", "......"],
    "dot": ["......", "......", "..pp..", "..pp..", "..pp..", "......", "......"],
    "pal": ["......", "..PP..", ".PPPP.", ".PPPP.", ".PPPP.", "..PP..", "......"],
}
GAZE = {"open", "look_down", "half"}   # glyphs drawn un-mirrored on the right (same gaze direction)


def human_eyes(variant, xl, y, natural=True, lash=False):
    """Both eyes. Natural = light from the same side on both eyes (real); the shader's
    symmetry mirror flips the right highlight, which reads as subtly 'wrong'."""
    c = new()
    rows = EYE[variant]
    right = rows if (natural and variant in GAZE) else None
    if variant in ("look_l", "look_r"):
        # both eyes look the same direction, so never mirror the pupils
        glyph(c, xl, y, rows)
        glyph(c, 63 - xl - 5, y, rows)
    else:
        pair(c, xl, y, rows, right)
    if lash and variant not in ("closed", "happy", "dot", "pal"):
        c.px(xl - 1, y, INK)
        c.px(63 - xl + 1, y, INK)
    return c


BROW = {
    "neutral": ["......", "kkkkkk", "......"],
    "raised": [".kkkk.", "k....k", "......"],
    "worried": ["....kk", "..kk..", "kk...."],
    "angry": ["kk....", "..kk..", "....kk"],
    "sad": ["......", "....kk", "kkkk.."],
}


def brows(variant, xl, y):
    c = new()
    pair(c, xl, y, BROW[variant])
    return c


def mouth_canvas(rows, cx=31.5, y=38):
    c = new()
    w = len(rows[0])
    glyph(c, int(round(cx - (w - 1) / 2)), y, rows)
    return c


HUMAN_MOUTH = {
    # Bahb's natural smile is a hair lopsided (right corner higher)
    "smile": ["........#.", "#......#..", ".######..."],
    "grin": ["#########.", "#mmmmmmm#.", ".#mmaam#..", "..####...."],
    "flat": ["..####....", "..........", ".........."],
    "frown": ["..........", ".######...", "#......#.."],
    "o": ["...##.....", "..#mm#....", "..#mm#....", "...##....."],
    "wobble": ["..........", "#.##.##.#.", ".#..#..#.."],
    "wide": ["#............#", ".#wwwwwwwwww#.", "..##########.."],
    "line": ["...##....", ".........", "........."],
    "pal": ["P..........P", ".P........P.", "..PPPPPPPP.."],
}


# =============================================================================
# BAHB
# =============================================================================
def bahb():
    body = new()
    # shirt (yellow / blue stripes, like the current game)
    sh = body.m_poly([(8, 64), (10, 57), (16, 52), (25, 50), (38, 50), (47, 52), (53, 57), (55, 64)])
    body.put(sh, A)
    for y in range(51, 64):
        if ((y - 51) // 3) % 2 == 1:
            body.put(sh & body.m_rect(0, y, 63, y), B)
    shade = sh & body.m_rect(46, 0, 63, 63)
    body.recolor(shade, A, AD)
    body.recolor(shade, B, BD)
    body.put(edge(sh), INK)
    # neck
    body.rect(28, 42, 35, 51, SK)
    body.rect(28, 42, 35, 44, SKD)
    body.line([(27, 44), (27, 50)], INK)
    body.line([(36, 44), (36, 50)], INK)
    # ears
    for ex in (15.5, 47.5):
        m = body.m_ellipse(ex, 31, 2.6, 3.8)
        body.shape(m, SK, INK)
        body.px(int(ex), 31, SKD)
    # head
    head = body.m_ellipse(31.5, 29, 15.6, 15.6)
    body.put(head, SK)
    body.put(head & body.m_ellipse(37, 37, 13, 11) & ~body.m_ellipse(33, 32, 13, 12), SKD)  # soft jaw shade
    body.put(edge(head), INK)
    body.px(31, 35, SKD)
    body.px(32, 35, SKD)
    # spiky hair (asymmetric on purpose)
    hair = body.m_poly([(16, 31), (15, 22), (17, 16), (20, 12), (21, 6), (25, 10), (29, 3), (32, 8), (36, 4),
                        (38, 9), (43, 10), (46, 14), (48, 20), (48, 30), (46, 27), (45, 22), (42, 23), (40, 18),
                        (37, 22), (34, 17), (31, 22), (28, 18), (25, 22), (22, 18), (19, 24), (18, 31)])
    body.put(hair, HR)
    body.put(hair & body.m_rect(40, 0, 63, 63) & ~edge(hair), HRD)
    body.line([(24, 12), (27, 9)], HRD)
    body.line([(33, 11), (35, 9)], HRD)
    body.px(22, 14, HRD)
    body.put(edge(hair), INK)
    finish(body)

    L = {}
    ex, ey = 22, 26
    for v in EYE:
        L["eyes_" + v] = finish(human_eyes(v, ex, ey))
    for v in BROW:
        L["brows_" + v] = finish(brows(v, 22, 21))
    for v, rows in HUMAN_MOUTH.items():
        L["mouth_" + v] = finish(mouth_canvas(rows, 31.5, 38))
    # extras
    b = new()
    for x in (19, 41):
        b.rect(x, 35, x + 3, 35, ACC)
        b.px(x + 1, 36, ACC)
        b.px(x + 2, 36, ACC)
    L["extra_blush"] = finish(b)
    t = new()
    for x in (24, 40):
        t.line([(x, 33), (x, 36)], HL)
        t.px(x, 37, EW)
    t.line([(25, 38), (25, 40)], HL)
    L["extra_tears"] = finish(t)
    f = new()
    for (x, y) in ((20, 34), (22, 35), (21, 36), (42, 34), (44, 35), (43, 36)):
        f.px(x, y, SKD)
    L["extra_freckles"] = finish(f)

    rig = {
        "id": "bahb", "label": "Bahb", "palette": "bahb",
        "rules": "Human, imperfect, expressive. Highlights fall on the same side of both eyes; "
                 "symmetry mirrors them (subtly wrong). Later states should worry you FOR him.",
        "expressions": {
            "happy": {"eyes": "open", "brows": "raised", "mouth": "grin", "extras": ["blush"]},
            "neutral": {"eyes": "open", "brows": "neutral", "mouth": "smile", "extras": ["blush"]},
            "unsure": {"eyes": "look_down", "brows": "worried", "mouth": "flat", "extras": ["blush"]},
            "sad": {"eyes": "look_down", "brows": "sad", "mouth": "frown", "extras": []},
            "scared": {"eyes": "wide", "brows": "raised", "mouth": "o", "extras": []},
            "cry": {"eyes": "closed", "brows": "sad", "mouth": "wobble", "extras": ["tears"]},
            "tired": {"eyes": "half", "brows": "neutral", "mouth": "flat", "extras": []},
            "still": {"eyes": "vacant", "brows": "none", "mouth": "line", "extras": []},
            "too_wide": {"eyes": "vacant", "brows": "neutral", "mouth": "wide", "extras": ["blush"]},
            "look_away": {"eyes": "look_l", "brows": "neutral", "mouth": "smile", "extras": ["blush"]},
            "smiling_tears": {"eyes": "open", "brows": "sad", "mouth": "smile", "extras": ["tears", "blush"]},
        },
    }
    return body, L, rig


# =============================================================================
# MOM
# =============================================================================
def mom():
    body = new()
    back = body.m_poly([(14, 20), (18, 11), (26, 7), (38, 7), (46, 11), (50, 20), (51, 40), (54, 56), (46, 58),
                        (44, 46), (20, 46), (18, 58), (9, 56), (12, 40)])
    body.shape(back, HRD, INK)
    sw = body.m_poly([(7, 64), (9, 58), (16, 53), (25, 51), (38, 51), (47, 53), (54, 58), (56, 64)])
    body.put(sw, A)
    body.recolor(sw & body.m_rect(46, 0, 63, 63), A, AD)
    body.put(edge(sw), INK)
    col = body.m_poly([(24, 51), (39, 51), (31.5, 60)])
    body.put(col, B)
    body.put(body.m_poly([(27, 51), (36, 51), (31.5, 57)]), SK)
    body.put(edge(col), BD)
    body.rect(28, 43, 35, 51, SK)
    body.rect(28, 43, 35, 45, SKD)
    head = body.m_ellipse(31.5, 29, 14.6, 16.2)
    body.put(head, SK)
    body.put(head & body.m_ellipse(37, 38, 12, 11) & ~body.m_ellipse(33, 33, 12, 12), SKD)
    body.put(edge(head), INK)
    body.px(31, 35, SKD)
    body.px(32, 35, SKD)
    fr = body.m_poly([(17, 30), (17, 20), (21, 13), (28, 10), (31, 12), (32, 12), (35, 10), (42, 13), (46, 20),
                      (46, 30), (44, 25), (41, 18), (34, 15), (32, 18), (31, 18), (29, 15), (22, 18), (19, 25)])
    body.put(fr, HR)
    body.line([(25, 13), (21, 18)], HRD)
    body.line([(38, 13), (42, 18)], HRD)
    body.put(edge(fr), INK)
    body.px(17, 37, ACC)   # earrings
    body.px(46, 37, ACC)
    finish(body)

    L = {}
    for v in EYE:
        L["eyes_" + v] = finish(human_eyes(v, 22, 26, lash=True))
    for v in BROW:
        L["brows_" + v] = finish(brows(v, 22, 21))
    mm = dict(HUMAN_MOUTH)
    mm["smile"] = ["#........#", ".#mmmmmm#.", "..######.."]       # warm closed-lip smile, lipstick
    mm["flat"] = ["..######..", "..........", ".........."]
    for v, rows in mm.items():
        L["mouth_" + v] = finish(mouth_canvas(rows, 31.5, 39))
    b = new()
    for x in (20, 41):
        b.rect(x, 35, x + 2, 35, ACC)
    L["extra_blush"] = finish(b)
    t = new()
    for x in (24, 39):
        t.line([(x, 33), (x, 37)], HL)
    L["extra_tears"] = finish(t)

    rig = {
        "id": "mom", "label": "Mom", "palette": "mom",
        "rules": "Warm and human at first (lashes, lipstick smile). Unease comes from consistency: "
                 "symmetry, synchronised blinking, the same smile as Dad, smiling when nothing is funny.",
        "expressions": {
            "smile": {"eyes": "open", "brows": "neutral", "mouth": "smile", "extras": ["blush"]},
            "warm": {"eyes": "happy", "brows": "raised", "mouth": "smile", "extras": ["blush"]},
            "listening": {"eyes": "look_l", "brows": "neutral", "mouth": "smile", "extras": []},
            "flat": {"eyes": "half", "brows": "none", "mouth": "flat", "extras": []},
            "worried": {"eyes": "look_down", "brows": "worried", "mouth": "frown", "extras": []},
            "too_wide": {"eyes": "open", "brows": "neutral", "mouth": "wide", "extras": []},
            "lens": {"eyes": "wide", "brows": "neutral", "mouth": "wide", "extras": []},
            "stare": {"eyes": "vacant", "brows": "none", "mouth": "smile", "extras": []},
        },
    }
    return body, L, rig


# =============================================================================
# DAD
# =============================================================================
def dad():
    body = new()
    su = body.m_poly([(5, 64), (7, 57), (15, 52), (25, 49), (38, 49), (48, 52), (56, 57), (58, 64)])
    body.put(su, A)
    body.recolor(su & body.m_rect(47, 0, 63, 63), A, AD)
    body.put(edge(su), INK)
    sh = body.m_poly([(25, 49), (38, 49), (31.5, 61)])
    body.put(sh, B)
    body.put(body.m_poly([(30, 51), (33, 51), (34, 58), (31.5, 61), (29, 58)]), ACC)
    body.line([(25, 50), (30, 60)], AD)
    body.line([(38, 50), (33, 60)], AD)
    body.rect(28, 43, 35, 50, SK)
    body.rect(28, 43, 35, 45, SKD)
    for ex in (15.5, 47.5):
        body.shape(body.m_ellipse(ex, 31, 2.6, 3.6), SK, INK)
    head = body.m_ellipse(31.5, 29, 15.6, 15.8)
    body.put(head, SK)
    body.put(head & body.m_ellipse(37, 38, 13, 11) & ~body.m_ellipse(33, 33, 13, 12), SKD)
    body.put(head & body.m_ellipse(28, 18, 6, 2.2), SKL)   # forehead shine
    body.put(edge(head), INK)
    body.px(31, 35, SKD)
    body.px(32, 35, SKD)
    for pts in ([(16, 33), (16, 23), (19, 17), (23, 15), (21, 21), (19, 27), (18, 33)],
                [(47, 33), (47, 23), (44, 17), (40, 15), (42, 21), (44, 27), (45, 33)]):
        m = body.m_poly(pts)
        body.put(m, HR)
        body.put(edge(m), INK)
    body.line([(25, 14), (32, 13), (38, 14)], HRD)   # comb-over
    body.line([(27, 15), (35, 15)], HRD)
    finish(body)

    L = {}
    small = {k: v for k, v in EYE.items()}
    small["open"] = ["......", ".####.", "#whpw#", "#wppw#", "#wwww#", ".####.", "......"]
    small["wide"] = [".####.", "#wwww#", "#wwww#", "#wwpw#", "#wwww#", ".####.", "......"]
    small["vacant"] = ["......", ".####.", "#wppw#", "#wppw#", "#wwww#", ".####.", "......"]
    small["look_l"] = ["......", ".####.", "#ppww#", "#ppww#", "#wwww#", ".####.", "......"]
    small["look_r"] = ["......", ".####.", "#wwpp#", "#wwpp#", "#wwww#", ".####.", "......"]
    small["look_down"] = ["......", ".####.", "#wwww#", "#whpw#", "#wppw#", ".####.", "......"]
    for v, rows in small.items():
        c = new()
        if v in ("look_l", "look_r"):
            glyph(c, 22, 26, rows)
            glyph(c, 36, 26, rows)
        else:
            pair(c, 22, 26, rows, rows if v in GAZE else None)
        L["eyes_" + v] = finish(c)
    for v in BROW:
        L["brows_" + v] = finish(brows(v, 22, 21))
    md = dict(HUMAN_MOUTH)
    md["smile"] = ["#........#", ".########."]
    for v, rows in md.items():
        L["mouth_" + v] = finish(mouth_canvas(rows, 31.5, 39))
    g = new()
    for xl in (20, 34):
        m = g.m_rect(xl, 25, xl + 9, 33)
        g.put(edge(m), INK)
    g.line([(30, 28), (33, 28)], INK)
    g.px(21, 26, HL)
    g.px(35, 26, HL)
    L["extra_glasses"] = finish(g)

    rig = {
        "id": "dad", "label": "Dad", "palette": "dad",
        "rules": "Glasses are part of his identity and persist through every abstraction level - "
                 "a blank face behind familiar glasses. Unease: mirrored Mom expressions, synced blinks.",
        "persistent_extras": ["glasses"],
        "expressions": {
            "smile": {"eyes": "open", "brows": "neutral", "mouth": "smile", "extras": ["glasses"]},
            "warm": {"eyes": "happy", "brows": "raised", "mouth": "smile", "extras": ["glasses"]},
            "listening": {"eyes": "look_r", "brows": "neutral", "mouth": "smile", "extras": ["glasses"]},
            "flat": {"eyes": "half", "brows": "none", "mouth": "flat", "extras": ["glasses"]},
            "stern": {"eyes": "open", "brows": "angry", "mouth": "frown", "extras": ["glasses"]},
            "too_wide": {"eyes": "open", "brows": "neutral", "mouth": "wide", "extras": ["glasses"]},
            "lens": {"eyes": "wide", "brows": "neutral", "mouth": "wide", "extras": ["glasses"]},
            "stare": {"eyes": "vacant", "brows": "none", "mouth": "smile", "extras": ["glasses"]},
        },
    }
    return body, L, rig


# =============================================================================
# BISKIT (sitting, front view)
# =============================================================================
def biskit():
    body = new()
    # tail
    tail = body.m_poly([(45, 54), (51, 47), (54, 44), (55, 46), (52, 51), (47, 57)])
    body.shape(tail, SK, INK)
    # body
    torso = body.m_ellipse(31.5, 51, 15, 12)
    body.put(torso, SK)
    body.put(torso & body.m_ellipse(31.5, 52, 7, 9), SKL)
    body.put(torso & body.m_rect(41, 0, 63, 63) & ~body.m_ellipse(31.5, 52, 7, 9), SKD)
    body.put(edge(torso), INK)
    for x0 in (23, 36):
        leg = body.m_rect(x0, 53, x0 + 4, 62)
        body.put(leg, SK)
        body.put(edge(leg), INK)
        body.line([(x0 + 2, 61), (x0 + 2, 62)], INK)
    # ears behind head
    for pts in ([(20, 14), (13, 15), (8, 24), (9, 35), (14, 37), (19, 27)],
                [(43, 14), (50, 15), (55, 24), (54, 35), (49, 37), (44, 27)]):
        m = body.m_poly(pts)
        body.put(m, HR)
        body.put(m & body.m_rect(0, 30, 63, 63), HRD)
        body.put(edge(m), INK)
    head = body.m_ellipse(31.5, 26, 15.6, 13.6)
    body.put(head, SK)
    patch = body.m_blob(24, 20, 7.5, 6.5, wobble=0.15, n=14, seed=3) & head
    body.put(patch, HR)
    muz = body.m_ellipse(31.5, 33.5, 8.5, 5.6) & head
    body.put(muz, SKL)
    body.put(edge(head), INK)
    # nose
    glyph(body, 29, 29, ["####", "#hp#", ".##."])
    body.line([(31, 32), (32, 32)], INK)
    # collar + tag
    col = body.m_rect(19, 39, 44, 41) & ~body.m_rect(0, 0, 63, 38)
    body.put(col, A)
    body.put(edge(col) & body.m_rect(0, 41, 63, 41), AD)
    glyph(body, 30, 41, [".##.", "#BB#", "#Bb#", ".##."])
    finish(body, origin=(31.5, 25))

    L = {}
    E = {
        "open": [".ppp.", "phppp", "ppppp", "ppppp", ".ppp."],
        "look_l": [".ppp.", "hpppp", "ppppp", "ppppp", ".ppp."],
        "look_r": [".ppp.", "pphpp", "ppppp", "ppppp", ".ppp."],
        "happy": [".....", ".ppp.", "p...p", ".....", "....."],
        "sad": [".....", "pppp.", "phppp", "ppppp", ".ppp."],
        "wide": [".ppp.", "pwwwp", "pwpwp", "pwwwp", ".ppp."],
        "closed": [".....", ".....", "p...p", ".ppp.", "....."],
        "vacant": [".ppp.", "ppppp", "ppppp", "ppppp", ".ppp."],
        "dot": [".....", ".pp..", ".pp..", ".....", "....."],
        "pal": ["..P..", ".PPP.", ".PPP.", ".PPP.", "..P.."],
    }
    for v, rows in E.items():
        c = new()
        if v in ("look_l", "look_r"):
            glyph(c, 23, 22, rows)
            glyph(c, 36, 22, rows)
        else:
            pair(c, 23, 22, rows, rows if any("h" in r for r in rows) else None)
        L["eyes_" + v] = finish(c, (31.5, 25))
    BR = {"neutral": [".....", "....."], "worried": ["...kk", "kk..."], "raised": [".kkk.", "....."]}
    for v, rows in BR.items():
        c = new()
        if v != "neutral":
            pair(c, 23, 19, rows)
        L["brows_" + v] = finish(c, (31.5, 25))
    M = {
        "smile": ["#..##..#", ".##..##."],
        "tongue": ["#..##..#", ".##aa##.", "..#aa#..", "...##..."],
        "flat": ["........", "..####.."],
        "frown": ["...##...", ".##..##."],
        "o": ["..#..#..", "...##..."],
        "pal": ["P......P", ".PPPPPP."],
        "line": ["........", "...##..."],
        "wide": ["#......#", ".#wwww#.", "..####.."],
    }
    for v, rows in M.items():
        L["mouth_" + v] = finish(mouth_canvas(rows, 31.5, 33), (31.5, 25))
    bd = new()
    glyph(bd, 36, 12, ["..###..", ".#hhh#.", "#hhahh#", "#hahah#", "#hhahh#", ".#hhh#.", "..###.."])
    L["extra_bandage"] = finish(bd, (31.5, 25))
    tt = new()
    for x in (24, 39):
        tt.line([(x, 27), (x, 30)], HL)
    L["extra_tears"] = finish(tt, (31.5, 25))

    rig = {
        "id": "biskit", "label": "Biskit", "palette": "biskit",
        "rules": "Lovable, readable from silhouette alone (ears, patch, collar). Never faceless by default - "
                 "abstraction stops at dot eyes so the attachment survives.",
        "max_abstraction": 0.75,
        "expressions": {
            "happy": {"eyes": "open", "brows": "none", "mouth": "tongue", "extras": []},
            "joy": {"eyes": "happy", "brows": "none", "mouth": "tongue", "extras": []},
            "alert": {"eyes": "open", "brows": "raised", "mouth": "smile", "extras": []},
            "sad": {"eyes": "sad", "brows": "worried", "mouth": "frown", "extras": []},
            "flinch": {"eyes": "wide", "brows": "worried", "mouth": "o", "extras": []},
            "sleepy": {"eyes": "closed", "brows": "none", "mouth": "smile", "extras": []},
            "still": {"eyes": "vacant", "brows": "none", "mouth": "flat", "extras": []},
            "hurt_happy": {"eyes": "open", "brows": "none", "mouth": "tongue", "extras": ["bandage"]},
        },
    }
    return body, L, rig


# =============================================================================
# PLAYPAL (beige CRT, face on the screen)
# =============================================================================
def playpal():
    body = new()
    case = body.m_rect(5, 3, 58, 48) & ~body.m_rect(5, 3, 6, 4) & ~body.m_rect(57, 3, 58, 4) \
        & ~body.m_rect(5, 47, 6, 48) & ~body.m_rect(57, 47, 58, 48)
    body.put(case, SK)
    body.put(case & body.m_rect(5, 44, 63, 63), SKD)
    body.put(case & body.m_rect(55, 0, 63, 63), SKD)
    body.line([(7, 5), (54, 5)], SKL)
    body.line([(7, 5), (7, 42)], SKL)
    body.put(edge(case), INK)
    bez = body.m_rect(10, 8, 53, 41)
    body.put(bez, B)
    body.put(bez & body.m_rect(10, 40, 53, 41), BD)
    body.put(bez & body.m_rect(52, 8, 53, 41), BD)
    scr = body.m_rect(12, 10, 51, 39) & ~body.m_rect(12, 10, 12, 10) & ~body.m_rect(51, 10, 51, 10) \
        & ~body.m_rect(12, 39, 12, 39) & ~body.m_rect(51, 39, 51, 39)
    body.put(scr, A)
    body.put(edge(scr), AD)
    body.line([(14, 13), (17, 12)], EW)   # glass glare
    body.line([(14, 14), (14, 16)], EW)
    for x in range(12, 22, 2):
        body.px(x, 45, HRD)               # vents
    body.rect(50, 45, 51, 45, ACC)        # power LED
    nk = body.m_rect(25, 49, 38, 53)
    body.shape(nk, HR, INK)
    base = body.m_poly([(14, 62), (17, 56), (46, 56), (49, 62)])
    body.put(base, SK)
    body.put(base & body.m_rect(0, 61, 63, 62), SKD)
    body.put(edge(base), INK)
    finish(body, origin=(31.5, 24))

    L = {}
    E = {
        "oval": [".pp.", "pppp", "pppp", "pppp", "pppp", "pppp", ".pp."],
        "happy": ["....", "....", ".pp.", "p..p", "p..p", "....", "...."],
        "wait": ["....", "....", "....", "pppp", "....", "....", "...."],
        "wide": [".pp.", "pppp", "p..p", "p..p", "p..p", "pppp", ".pp."],
        "closed": ["....", "....", "....", "p..p", ".pp.", "....", "...."],
        "dot": ["....", "....", ".pp.", ".pp.", "....", "....", "...."],
        # "human": Bahb-like eyes drawn on the screen - PlayPal becoming more human is the unsettling inverse
        "human": [".pppp.", "phhhhp", "phhmmp", "phhmmp", "phhhhp", ".pppp.", "......"],
    }
    for v, rows in E.items():
        c = new()
        xl = 20 if v != "human" else 18
        pair(c, xl, 15, rows)
        L["eyes_" + v] = finish(c, (31.5, 24))
    c = new()
    pair(c, 18, 12, ["pppppp", "......"])
    L["brows_human"] = finish(c, (31.5, 24))
    L["brows_none"] = finish(new(), (31.5, 24))
    M = {
        "smile": ["pp..................pp", ".pp................pp.", "..ppp............ppp..", ".....pppppppppppp....."],
        "big": ["pppppppppppppppppppppp", ".pmmmmmmmmmmmmmmmmmmp.", "..pmmmmmmmmmmmmmmmmp..", "....pppppppppppppp...."],
        "flat": ["......................", "......................", "...pppppppppppppppp...", "......................"],
        "wide_smile": ["p..........................p", ".p........................p.", "..pp....................pp..", "....pppppppppppppppppppp...."],
        "wave": ["......................", "..pp...pp...pp...pp...", ".p..p.p..p.p..p.p..p..", "......................"],
        "human": ["......................", "........p......pp.....", ".........pppppp.......", "......................"],
    }
    for v, rows in M.items():
        L["mouth_" + v] = finish(mouth_canvas(rows, 31.5, 28), (31.5, 24))
    rep = new()
    for yy in (12, 33):
        for xx in range(14, 50, 6):
            glyph(rep, xx, yy, ["p.p", "...", "ppp"])
    L["extra_tiled"] = finish(rep, (31.5, 24))
    sc = new()
    for y in range(11, 39, 2):
        sc.line([(13, y), (50, y)], AD)
    L["extra_scanlines"] = finish(sc, (31.5, 24))

    rig = {
        "id": "playpal", "label": "PlayPal", "palette": "playpal",
        "rules": "Cute, simple, predictable. The smile stays reassuring no matter what happens. "
                 "Its 'artificial' direction is inverted: it becomes more HUMAN (eyes with pupils, brows, a lopsided mouth).",
        "expressions": {
            "smile": {"eyes": "oval", "brows": "none", "mouth": "smile", "extras": []},
            "happy": {"eyes": "happy", "brows": "none", "mouth": "big", "extras": []},
            "wait": {"eyes": "wait", "brows": "none", "mouth": "flat", "extras": []},
            "wow": {"eyes": "wide", "brows": "none", "mouth": "big", "extras": []},
            "human": {"eyes": "human", "brows": "human", "mouth": "human", "extras": []},
            "smile_wide": {"eyes": "oval", "brows": "none", "mouth": "wide_smile", "extras": []},
            "smile_tiled": {"eyes": "oval", "brows": "none", "mouth": "smile", "extras": ["tiled"]},
        },
    }
    return body, L, rig


# =============================================================================
# five exploration states per character (NOT tied to days or story events)
# =============================================================================
STATES = {
    "bahb": [
        {"name": "Innocent", "expression": "happy", "blink": "natural"},
        {"name": "Subtly unnatural", "expression": "neutral", "symmetry": True, "blink": "never"},
        {"name": "Inconsistent", "expression": "smiling_tears", "blink": "natural"},
        {"name": "Artificial", "expression": "neutral", "borrow": 1.0, "symmetry": True, "blink": "never", "contamination": 0.35},
        {"name": "Abstracted", "expression": "still", "abstraction": 0.6, "blink": "never", "contamination": 0.45},
    ],
    "playpal": [
        {"name": "Innocent", "expression": "smile", "blink": "natural"},
        {"name": "Subtly unnatural", "expression": "smile_wide", "blink": "never"},
        {"name": "Repetitive", "expression": "smile_tiled", "blink": "metronome"},
        {"name": "Too human", "expression": "human", "blink": "natural"},
        {"name": "Abstracted", "expression": "smile", "abstraction": 0.7, "blink": "never"},
    ],
    "mom": [
        {"name": "Innocent", "expression": "warm", "blink": "natural"},
        {"name": "Subtly unnatural", "expression": "smile", "symmetry": True, "blink": "never"},
        {"name": "Repetitive", "expression": "too_wide", "symmetry": True, "blink": "metronome"},
        {"name": "Artificial", "expression": "smile", "borrow": 1.0, "symmetry": True, "blink": "metronome", "contamination": 0.4},
        {"name": "Faceless", "expression": "smile", "abstraction": 1.0, "blink": "never"},
    ],
    "dad": [
        {"name": "Innocent", "expression": "smile", "blink": "natural"},
        {"name": "Subtly unnatural", "expression": "smile", "symmetry": True, "blink": "never"},
        {"name": "Repetitive", "expression": "too_wide", "symmetry": True, "blink": "metronome"},
        {"name": "Artificial", "expression": "smile", "borrow": 1.0, "symmetry": True, "blink": "metronome", "contamination": 0.4},
        {"name": "Faceless", "expression": "smile", "abstraction": 1.0, "blink": "never"},
    ],
    "biskit": [
        {"name": "Innocent", "expression": "happy", "blink": "natural"},
        {"name": "Subtly unnatural", "expression": "still", "symmetry": True, "blink": "never"},
        {"name": "Inconsistent", "expression": "hurt_happy", "blink": "natural"},
        {"name": "Artificial", "expression": "alert", "borrow": 1.0, "blink": "metronome", "contamination": 0.35},
        {"name": "Abstracted", "expression": "alert", "abstraction": 0.75, "blink": "never", "contamination": 0.5},
    ],
}

# abstraction ladder (applied in PixelCharacter.cs; listed here for reference + preview)
ABSTRACTION = {"extras": 0.2, "brows": 0.4, "eyes_dot": 0.55, "mouth_line": 0.7, "mouth_none": 0.85, "eyes_none": 0.95}


def resolve(rig, layers, expr, abstraction=0.0, borrow=0.0, extras_add=()):
    """Python mirror of PixelCharacter.Resolve() - used for previews."""
    e = dict(rig["expressions"][expr])
    extras = list(e.get("extras", [])) + list(extras_add)
    eyes, brows_, mouth = e["eyes"], e["brows"], e["mouth"]
    if borrow >= 0.34 and "mouth_pal" in layers:
        mouth = "pal"
    if borrow >= 0.67 and "eyes_pal" in layers:
        eyes = "pal"
    persist = rig.get("persistent_extras", [])
    if abstraction >= ABSTRACTION["extras"]:
        extras = [x for x in extras if x in persist]
    if abstraction >= ABSTRACTION["brows"]:
        brows_ = "none"
    if abstraction >= ABSTRACTION["eyes_dot"] and "eyes_dot" in layers:
        eyes = "dot"
    if abstraction >= ABSTRACTION["mouth_line"]:
        mouth = "line" if "mouth_line" in layers else mouth
    if abstraction >= ABSTRACTION["mouth_none"]:
        mouth = "none"
    if abstraction >= ABSTRACTION["eyes_none"]:
        eyes = "none"
    out = []
    for k in ("eyes_" + eyes, "brows_" + brows_, "mouth_" + mouth):
        if k in layers:
            out.append(k)
    out += ["extra_" + x for x in extras if "extra_" + x in layers]
    return out


def composite(body, layers, names, symmetry=False):
    c = Canvas(W, H)
    c.role[:] = body.role
    c.corder[:] = body.corder
    for n in names:
        lay = layers[n]
        role = lay.role.copy()
        if symmetry and not n.startswith("extra_"):
            role[:, 32:] = role[:, :32][:, ::-1]
        m = role != T
        c.role[m] = role[m]
        c.corder[m] = lay.corder[m]
    return c


BUILDERS = {"bahb": bahb, "playpal": playpal, "mom": mom, "dad": dad, "biskit": biskit}


def main():
    pals = load_palettes(os.path.join(HERE, "palettes.json"))
    preview = None
    if "--preview" in sys.argv:
        preview = sys.argv[sys.argv.index("--preview") + 1]
    sheet_rows = []
    for cid, fn in BUILDERS.items():
        body, layers, rig = fn()
        edge_order(body, layers)
        d = os.path.join(OUT, cid)
        os.makedirs(d, exist_ok=True)
        body.export(os.path.join(d, "body.png"))
        for n, lay in layers.items():
            lay.export(os.path.join(d, n + ".png"))
        rig["layers"] = sorted(layers.keys())
        rig["states"] = STATES[cid]
        rig["abstraction"] = ABSTRACTION
        with open(os.path.join(d, "rig.json"), "w") as f:
            json.dump(rig, f, indent=2)
        if preview:
            pal = pals["character"][rig["palette"]]["colors"]
            sig = pals["signatures"]
            row = []
            for st in STATES[cid]:
                names = resolve(rig, layers, st["expression"], st.get("abstraction", 0), st.get("borrow", 0),
                                st.get("extras_add", ()))
                comp = composite(body, layers, names, st.get("symmetry", False))
                cp = _tint(pal, sig["human" if st.get("signature") == "human" else "playpal"])
                row.append(comp.render(pal, contamination=st.get("contamination", 0), contam_palette=cp))
            sheet_rows.append(row)
    if preview:
        from PIL import Image
        os.makedirs(preview, exist_ok=True)
        sheet = Image.new("RGBA", (5 * 70, len(sheet_rows) * 70), (90, 90, 96, 255))
        for j, row in enumerate(sheet_rows):
            for i, im in enumerate(row):
                sheet.alpha_composite(im, (i * 70 + 3, j * 70 + 3))
        upscale(sheet, 3).save(os.path.join(preview, "characters_sheet.png"))
        print("preview ->", os.path.join(preview, "characters_sheet.png"))
    print("characters ->", OUT)


def _tint(pal, ramp, strength=1.0):
    """Python mirror of PaletteProfile.Tinted(): map each colour by luminance onto a signature ramp."""
    from pixkit import hex2rgb
    rr = [hex2rgb(c) for c in ramp]
    out = []
    for c in pal:
        r, g, b = hex2rgb(c)
        lum = (0.299 * r + 0.587 * g + 0.114 * b) / 255
        t = lum * (len(rr) - 1)
        i = min(int(t), len(rr) - 2)
        f = t - i
        rc = [rr[i][k] * (1 - f) + rr[i + 1][k] * f for k in range(3)]
        mix = [int(round((r, g, b)[k] * (1 - strength) + rc[k] * strength)) for k in range(3)]
        out.append("#%02X%02X%02X" % tuple(mix))
    return out


if __name__ == "__main__":
    main()
