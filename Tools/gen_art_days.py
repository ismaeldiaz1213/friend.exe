"""
friend.exe -- art for Days 2-5 (the same world, a little worse each day).

Day mapping (GameState.DayArt picks name_dN, falling back to lower days, then the Day 1 file):
  Day 2  looks like Day 1         Day 3  messy, overcast (bg_bedroom_d3, bg_dining_d3, playpal_d3)
  Day 4  curtains shut, PlayPal drawings on the walls (..._d4, mom/dad_d4, carpet/shelf_d4)
  Day 5  dark, writing all over the walls (bg_bedroom_d5, bg_bedroom_night_d5, bg_dining_d5)
The later days lean on "AI-made" wrongness: repetition, near-duplicates, things that are
almost right (two-headed duck, too many eyes, fake candies, "smile smile smile").

Reuses the drawing kit from gen_art.py (same outline style), and adds:
  * Bahb's later faces   bahb_tired / sad / scared / cry / still
  * Biskit hurt          dog_sad / dog_flinch / dog_hurt / dog_hurt_flinch / dog_dead
  * PlayPal              playpal_d2 / playpal_d3
  * Mom & Dad, Night 3   mom_d3 / dad_d3
  * new items            item_teddy_torn, item_collar, item_photo, ... (see ITEMS2)
  * day variants of the backgrounds, built from the Day 1 PNGs:
      bg_bedroom_d2/_d3, bg_bedroom_night_d3, fg_doorway, bg_dining_d2/_d3,
      fg_dining_table_d3, bg_carpet_d3, shelf_d3
The game picks a variant with GameState.DayArt("name") (falls back to the Day 1 file).

Usage:  python Tools/gen_art_days.py      (run gen_art.py first if Art/ is empty)
The Win95 interface art is never touched: only the room, the people and the things change.
"""
import math
import os
import random

from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter

import gen_art as G
from gen_art import INK, OW, SKIN, SKIN_TIRED, HAIR_BAHB, Pic, eye

OUT = G.OUT_DIR


def load(name):
    return Image.open(os.path.join(OUT, name + ".png")).convert("RGBA")


def save_img(im, name):
    im.save(os.path.join(OUT, name + ".png"))
    print("  art:", name)


def flat(pic):
    """Pic (supersampled) -> output-size RGBA image."""
    return pic.im.resize((pic.w, pic.h), Image.LANCZOS)


def degrade(im, amount, seed=1, tint=(70, 90, 80)):
    """Make an image look older, dimmer and dirtier. amount 0..1."""
    rgb = im.convert("RGB")
    a = im.split()[3]
    rgb = ImageEnhance.Color(rgb).enhance(1 - 0.55 * amount)
    rgb = ImageEnhance.Brightness(rgb).enhance(1 - 0.45 * amount)
    rgb = ImageEnhance.Contrast(rgb).enhance(1 - 0.15 * amount)
    rgb = Image.blend(rgb, Image.new("RGB", rgb.size, tint), 0.18 * amount)
    w, h = rgb.size
    rnd = random.Random(seed)
    # grime: soft dark blotches
    grime = Image.new("L", (w // 4, h // 4), 0)
    gd = ImageDraw.Draw(grime)
    for _ in range(int(30 * amount)):
        x, y = rnd.uniform(0, w / 4), rnd.uniform(0, h / 4)
        r = rnd.uniform(4, 22)
        gd.ellipse([x - r, y - r, x + r, y + r], fill=int(rnd.uniform(30, 90) * amount))
    grime = grime.resize((w, h), Image.BILINEAR).filter(ImageFilter.GaussianBlur(8))
    rgb = Image.composite(Image.new("RGB", (w, h), (30, 26, 24)), rgb, grime)
    # vignette
    vig = Image.new("L", (w, h), 0)
    ImageDraw.Draw(vig).ellipse([-w * 0.15, -h * 0.25, w * 1.15, h * 1.25], fill=255)
    vig = vig.filter(ImageFilter.GaussianBlur(min(w, h) * 0.12))
    dark = Image.new("RGB", (w, h), (8, 6, 10))
    rgb = Image.composite(rgb, dark, ImageChops.lighter(vig, Image.new("L", (w, h), int(255 * (1 - 0.7 * amount)))))
    # fine grain
    noise = Image.effect_noise((w, h), 22 * amount).convert("RGB")
    rgb = ImageChops.add(ImageChops.multiply(rgb, Image.new("RGB", (w, h), (235, 235, 235))),
                         ImageChops.multiply(noise, Image.new("RGB", (w, h), (20, 20, 20))))
    out = rgb.convert("RGBA")
    out.putalpha(a)
    return out


def paste_item(base, name, cx, cy, size, angle=0, dim=1.0):
    it = load("item_" + name).resize((size, size), Image.LANCZOS).rotate(angle, expand=True, resample=Image.BICUBIC)
    if dim < 1:
        it = Image.merge("RGBA", [*ImageEnhance.Brightness(it.convert("RGB")).enhance(dim).split(), it.split()[3]])
    base.alpha_composite(it, (int(cx - it.width / 2), int(cy - it.height / 2)))


# =============================================================================
# BAHB
# =============================================================================
def bahb2(expr):
    """Later Bahb faces. Body/hair are the same as gen_art.bahb()."""
    p = Pic(400, 480)
    skin = SKIN if expr != "still" else SKIN_TIRED

    def body(m):
        m.ellipse(200, 500, 150, 120, (255, 220, 90), ow=0)

    def stripes(m):
        for y in range(380, 640, 36):
            m.rect(0, y, 400, y + 16, (90, 140, 210), ow=0)
    p.ellipse(200, 500, 150, 120, (255, 220, 90))
    p.masked(body, stripes)
    p.ellipse(200, 500, 150, 120, None)
    p.rect(176, 330, 224, 392, skin, ow=OW)
    p.ellipse(68, 222, 26, 34, skin)
    p.ellipse(332, 222, 26, 34, skin)
    p.ellipse(200, 205, 135, 128, skin)
    hair = [(70, 190), (78, 120), (120, 82), (170, 70), (196, 40), (214, 72), (250, 52), (262, 84),
            (300, 100), (330, 150), (334, 196), (300, 150), (250, 128), (205, 140), (150, 122), (105, 150)]
    p.poly(hair, HAIR_BAHB)

    # brows
    if expr in ("sad", "cry"):
        p.line([(118, 170), (170, 160)], INK, 7)       # inner ends up
        p.line([(230, 160), (282, 170)], INK, 7)
    elif expr == "scared":
        p.arc(145, 160, 30, 14, 200, 340, INK, 7)
        p.arc(255, 160, 30, 14, 200, 340, INK, 7)
    elif expr == "tired":
        p.line([(120, 172), (172, 172)], INK, 7)
        p.line([(228, 172), (280, 172)], INK, 7)
    # "still" has no brows to speak of: just like Mom and Dad
    elif expr == "still":
        p.line([(120, 176), (168, 174)], INK, 5)
        p.line([(232, 174), (280, 176)], INK, 5)

    # eyes
    if expr == "tired":
        eye(p, 148, 220, pupil=8, lid=0.35, bags=True)
        eye(p, 252, 220, pupil=8, lid=0.35, bags=True)
    elif expr == "sad":
        eye(p, 148, 222, pupil=8, look=(0, 10), lid=0.2, bags=True)
        eye(p, 252, 222, pupil=8, look=(0, 10), lid=0.2, bags=True)
    elif expr == "scared":
        eye(p, 148, 218, rx=33, ry=40, pupil=5)
        eye(p, 252, 218, rx=33, ry=40, pupil=5)
    elif expr == "cry":
        p.arc(148, 222, 26, 14, 200, 340, INK, 7)      # squeezed shut
        p.arc(252, 222, 26, 14, 200, 340, INK, 7)
    else:  # still
        eye(p, 148, 214, rx=28, ry=26, pupil=8, lid=0.48, skin=skin, bags=True)
        eye(p, 252, 214, rx=28, ry=26, pupil=8, lid=0.48, skin=skin, bags=True)

    # cheeks + freckles (fading on "still")
    for cx in (110, 290):
        if expr != "still":
            p.ellipse(cx, 268, 22, 13, (255, 160, 160, 160 if expr != "tired" else 90), ow=0)
        for dx, dy in ((-8, -4), (6, -6), (0, 6)):
            p.circle(cx + dx, 262 + dy, 2.5, (190, 120, 90), ow=0)
    p.arc(200, 252, 12, 10, 20, 160, INK, 5)           # nose

    # mouth
    if expr == "tired":
        p.line([(176, 300), (224, 300)], INK, 6)
    elif expr == "sad":
        p.arc(200, 316, 28, 16, 200, 340, INK, 6)
    elif expr == "scared":
        p.ellipse(200, 306, 16, 20, (120, 30, 50))
    elif expr == "cry":
        p.poly([(166, 318), (184, 296), (216, 296), (234, 318), (200, 312)], (120, 30, 50))
        for x in (126, 274):                           # tears
            p.poly([(x - 6, 236), (x + 6, 236), (x + 9, 300), (x, 314), (x - 9, 300)], (140, 190, 255), ow=4)
    else:  # still: the family smile
        p.line([(170, 296), (230, 296)], INK, 6)
        p.arc(166, 291, 6, 6, 60, 120, INK, 4)
        p.arc(234, 291, 6, 6, 60, 120, INK, 4)
    p.save("bahb_" + expr)


# =============================================================================
# BISKIT
# =============================================================================
TAN, BROWN, CREAM = (214, 160, 98), (130, 82, 46), (246, 226, 196)


def dog_dead():
    """Lying flat on the floor, head down, eyes closed. Very still."""
    p = Pic(420, 360)
    tan = (186, 146, 104)
    brown = (116, 80, 52)
    p.line([(320, 300), (380, 316), (408, 318)], INK, 20)          # tail flat on the floor
    p.line([(320, 300), (380, 316), (408, 318)], tan, 10)
    for x0 in (150, 300):                                           # legs stretched out
        p.rect(x0 - 70, 312, x0 + 10, 336, tan, r=12)
    p.ellipse(250, 292, 128, 46, tan)
    p.blob(280, 280, 50, 22, brown, ow=0, seed=4)
    hx, hy = 112, 278
    p.ellipse(hx, hy, 86, 64, tan)                                  # head resting on the floor
    p.blob(hx - 6, hy - 26, 38, 22, brown, ow=0, seed=7)
    p.ellipse(hx - 30, hy + 26, 46, 26, (230, 214, 192))
    p.poly([(hx + 30, hy - 50), (hx + 88, hy - 34), (hx + 96, hy + 20), (hx + 60, hy + 10)], brown)
    p.rect(hx + 40, hy - 20, hx + 70, hy + 48, (150, 50, 55), r=8)  # collar
    p.line([(hx - 46, hy - 6), (hx - 22, hy - 4)], INK, 6)          # eyes closed
    p.line([(hx + 2, hy - 8), (hx + 24, hy - 6)], INK, 6)
    p.ellipse(hx - 62, hy + 18, 14, 10, INK, ow=0)
    p.ellipse(hx - 44, hy + 44, 8, 11, (220, 120, 130))             # tongue
    p.poly([(hx - 70, hy - 40), (hx + 60, hy - 66), (hx + 64, hy - 44), (hx - 66, hy - 18)], (240, 238, 228))   # bandage
    p.poly([(hx + 4, hy - 56), (hx + 18, hy - 58), (hx + 14, hy - 46)], (180, 60, 70, 200), ow=0)
    p.save("dog_dead")


def dog2(state):
    """sad / flinch / hurt / hurt_flinch (dead is dog_dead())."""
    if state == "dead":
        return dog_dead()
    hurt = state.startswith("hurt") or state == "dead"
    flinch = state.endswith("flinch")
    p = Pic(420, 360)
    tan = TAN if not hurt else (196, 150, 98)
    dy = 10 if flinch else 0
    # tail: down between the legs
    p.line([(330, 236), (360, 280), (350, 320)], INK, 22)
    p.line([(330, 236), (360, 280), (350, 320)], tan, 12)
    for x in (150, 200, 280, 320):
        p.rect(x - 20, 250 + dy * 0.5, x + 20, 340, tan, r=14)
    p.ellipse(240, 244 + dy, 120, 66 - dy * 0.4, tan)
    p.blob(270, 230 + dy, 50, 33, BROWN, ow=0, seed=4)
    hx, hy = 130, 138 + dy
    p.ellipse(hx, hy, 92, 86, tan)
    p.blob(hx - 10, hy - 30, 40, 30, BROWN, ow=0, seed=7)
    p.ellipse(hx, hy + 40, 54, 38, CREAM)
    # ears pinned back / down
    p.poly([(hx - 70, hy - 40), (hx - 104, hy - 4), (hx - 100, hy + 80), (hx - 76, hy + 96), (hx - 52, hy + 20)], BROWN)
    p.poly([(hx + 70, hy - 40), (hx + 104, hy - 4), (hx + 100, hy + 80), (hx + 76, hy + 96), (hx + 52, hy + 20)], BROWN)
    p.rect(hx - 64, hy + 75, hx + 64, hy + 96, (200, 50, 60) if not hurt else (150, 50, 55), r=8)
    p.circle(hx, hy + 106, 13, (240, 200, 70))
    p.text(hx, hy + 106, "B", 14, INK)
    if hurt:
        p.blob(hx + 44, hy - 18, 22, 16, (150, 110, 170, 170), ow=0, seed=11)     # bruise
    # eyes
    ex1, ex2, ey = hx - 30, hx + 30, hy - 8
    if state == "dead":
        p.line([(ex1 - 12, ey), (ex1 + 12, ey)], INK, 6)
        p.line([(ex2 - 12, ey), (ex2 + 12, ey)], INK, 6)
    elif flinch:
        p.line([(ex1 - 14, ey - 8), (ex1 + 10, ey), (ex1 - 14, ey + 8)], INK, 6)    # > <
        p.line([(ex2 + 14, ey - 8), (ex2 - 10, ey), (ex2 + 14, ey + 8)], INK, 6)
        for sx, sy in ((hx + 92, hy - 70), (hx + 110, hy - 40)):
            p.poly([(sx, sy - 14), (sx + 8, sy + 2), (sx, sy + 10), (sx - 8, sy + 2)], (170, 220, 255), ow=3)
    else:
        p.circle(ex1, ey + 6, 10, INK, ow=0)                                     # looking down
        p.circle(ex2, ey + 6, 10, INK, ow=0)
        p.line([(ex1 - 16, ey - 16), (ex1 + 10, ey - 10)], INK, 5)               # worried brows
        p.line([(ex2 + 16, ey - 16), (ex2 - 10, ey - 10)], INK, 5)
    if hurt and state != "dead" and not flinch:
        p.line([(ex2 - 14, ey + 4), (ex2 + 14, ey + 4)], INK, 6)                 # swollen shut
        p.ellipse(ex2, ey + 6, 18, 12, (170, 120, 170, 140), ow=0)
    p.ellipse(hx, hy + 28, 18, 12, INK, ow=0)
    p.line([(hx, hy + 38), (hx, hy + 48)], INK, 5)
    if state == "dead":
        p.ellipse(hx + 8, hy + 62, 9, 12, (230, 120, 130))
    p.arc(hx - 12, hy + 52, 12, 8, 200, 340, INK, 5)
    p.arc(hx + 12, hy + 52, 12, 8, 200, 340, INK, 5)
    if hurt:
        # bandage wrapped over the head
        p.poly([(hx - 88, hy - 44), (hx + 80, hy - 76), (hx + 86, hy - 50), (hx - 84, hy - 18)], (250, 248, 240))
        p.line([(hx - 40, hy - 46), (hx + 40, hy - 62)], (220, 210, 200), 3)
        p.poly([(hx + 10, hy - 64), (hx + 24, hy - 66), (hx + 22, hy - 56)], (200, 60, 70, 200), ow=0)
    im = flat(p)
    if state == "dead":
        # on his back, legs up, still
        im = im.transpose(Image.FLIP_TOP_BOTTOM)
        canvas = Image.new("RGBA", im.size, (0, 0, 0, 0))
        canvas.alpha_composite(im, (0, 40))
        im = canvas
    save_img(im, "dog_" + state)


# =============================================================================
# PLAYPAL, MOM, DAD
# =============================================================================
def playpal2(day, name):
    p = Pic(300, 300)
    beige = (226, 216, 190) if day == 2 else (205, 196, 172)
    screen = (40, 120, 120) if day == 2 else (24, 74, 74)
    p.rect(110, 230, 190, 262, beige)
    p.rect(70, 255, 230, 285, beige, r=10)
    p.rect(30, 30, 270, 236, beige, r=22)
    p.rect(54, 52, 246, 200, screen, r=14)
    p.circle(244, 220, 6, (110, 220, 110) if day == 2 else (230, 80, 70), ow=2)
    p.rect(60, 210, 110, 220, (190, 180, 155), ow=0, r=4)
    g = (180, 255, 210)
    if day == 2:
        p.ellipse(115, 108, 12, 20, g, ow=0)
        p.ellipse(185, 108, 12, 20, g, ow=0)
        p.arc(150, 132, 62, 40, 15, 165, g, 9)                 # a bigger smile
    else:
        p.circle(115, 104, 6, g, ow=0)                         # small fixed eyes
        p.circle(185, 104, 6, g, ow=0)
        p.arc(150, 112, 84, 60, 12, 168, g, 8)                 # smile wider than the screen
        for x in range(82, 222, 18):
            p.line([(x, 150 + abs(x - 150) * -0.35 + 18), (x, 150 + abs(x - 150) * -0.35 + 30)], g, 4)   # teeth
        p.line([(200, 52), (186, 98), (204, 126)], (16, 40, 40), 3)                                     # crack
    p.line([(66, 70), (66, 100)], (90, 170, 170), 6)
    p.save(name)


def parent_d3(kind):
    """Night 3: same people, more tired, smiling more."""
    p = Pic(380, 470)
    skin = (214, 196, 186)
    if kind == "mom":
        p.ellipse(190, 220, 160, 175, (80, 56, 62))
        p.ellipse(190, 470, 165, 125, (130, 146, 124))
        p.poly([(150, 360), (190, 440), (230, 360)], (226, 222, 208))
    else:
        p.ellipse(190, 470, 165, 125, (96, 104, 124))
        p.poly([(160, 360), (190, 400), (220, 360)], (226, 226, 226))
        p.poly([(180, 380), (200, 380), (210, 470), (190, 480), (170, 470)], (130, 52, 52))
    p.rect(166, 320, 214, 370, skin)
    p.ellipse(62, 210, 22, 30, skin)
    p.ellipse(318, 210, 22, 30, skin)
    p.ellipse(190, 200, 128, 140, skin)
    if kind == "mom":
        p.poly([(62, 170), (90, 90), (150, 62), (230, 62), (290, 90), (318, 170), (290, 120), (230, 100), (190, 120), (150, 100), (95, 125)], (80, 56, 62))
    else:
        p.poly([(64, 180), (70, 120), (110, 90), (100, 140), (78, 190)], (100, 92, 88))
        p.poly([(316, 180), (310, 120), (270, 90), (280, 140), (302, 190)], (100, 92, 88))
        p.arc(190, 110, 70, 30, 200, 340, (100, 92, 88), 8)
    eye(p, 140, 205, rx=28, ry=26, pupil=8, lid=0.6, skin=skin, bags=True)
    eye(p, 240, 205, rx=28, ry=26, pupil=8, lid=0.6, skin=skin, bags=True)
    if kind == "dad":
        p.rect(104, 174, 176, 236, None, ow=5, r=12)
        p.rect(204, 174, 276, 236, None, ow=5, r=12)
        p.line([(176, 200), (204, 200)], INK, 5)
        p.line([(140, 160), (176, 158)], INK, 6)
        p.line([(204, 158), (240, 160)], INK, 6)
    else:
        p.line([(116, 166), (162, 164)], INK, 5)
        p.line([(218, 164), (264, 166)], INK, 5)
    p.arc(190, 245, 10, 8, 20, 160, INK, 5)
    # the smile, wider than it was
    p.line([(140, 285), (240, 285)], INK, 6)
    p.arc(136, 279, 7, 7, 60, 120, INK, 4)
    p.arc(244, 279, 7, 7, 60, 120, INK, 4)
    p.save(kind + "_d4")


# =============================================================================
# ITEMS (256 x 256)
# =============================================================================
ITEMS2 = []


def item(fn):
    def wrap():
        p = Pic(256, 256)
        fn(p)
        p.save("item_" + fn.__name__)
    ITEMS2.append(wrap)
    return fn


@item
def teddy_torn(p):
    brown = (150, 100, 66)
    p.circle(70, 64, 30, brown)
    p.ellipse(128, 190, 76, 60, brown)
    p.circle(128, 100, 64, brown)
    p.ellipse(128, 120, 30, 22, (220, 192, 156))
    p.line([(96, 86), (112, 98)], INK, 5)              # one button eye gone: stitches
    p.line([(112, 86), (96, 98)], INK, 5)
    p.circle(152, 92, 8, INK, ow=0)
    p.ellipse(128, 112, 10, 7, INK, ow=0)
    p.line([(128, 118), (128, 128)], INK, 4)
    # ear missing, stuffing coming out
    for x, y in ((186, 60), (196, 74), (176, 72)):
        p.blob(x, y, 14, 11, (250, 248, 240), ow=3, seed=x)
    p.blob(128, 192, 30, 22, (250, 248, 240), ow=3, seed=5)
    p.line([(92, 180), (110, 176)], INK, 3)


@item
def collar(p):
    p.ellipse(128, 132, 92, 62, None, ow=26, oc=INK)
    p.ellipse(128, 132, 92, 62, None, ow=16, oc=(200, 50, 60, 255))
    p.circle(128, 204, 24, (240, 200, 70))
    p.text(128, 204, "B", 24, INK)


@item
def bowl(p):
    p.ellipse(128, 160, 104, 40, (90, 130, 200))
    p.poly([(26, 160), (230, 160), (204, 214), (52, 214)], (90, 130, 200))
    p.ellipse(128, 160, 84, 28, (60, 90, 150), ow=4)
    p.text(128, 190, "BISKIT", 22, (255, 255, 255), stroke=2)


@item
def photo(p):
    """The family photo. Four smiles. One of them is a little different."""
    p.rect(30, 40, 226, 216, (250, 248, 240))
    p.rect(44, 54, 212, 180, (180, 196, 214), ow=4)
    for x, c, r in ((78, (92, 64, 70), 18), (122, (110, 100, 95), 18), (162, (128, 78, 44), 14)):
        p.rect(x - 14, 120, x + 14, 180, (150, 160, 190), ow=3)
        p.circle(x, 104, r, SKIN_TIRED, ow=3)
        p.line([(x - 7, 110), (x + 7, 110)], INK, 3)
    p.circle(196, 160, 12, (214, 160, 98), ow=3)
    p.line([(150, 96), (176, 118)], INK, 4)            # scratched over
    p.line([(176, 96), (150, 118)], INK, 4)


@item
def bahb_photo(p):
    """A school photo of Bahb."""
    p.rect(40, 24, 216, 232, (250, 248, 240))
    p.rect(54, 38, 202, 196, (150, 200, 230), ow=4)
    p.ellipse(128, 212, 60, 30, (255, 220, 90), ow=4)
    p.circle(128, 122, 50, SKIN, ow=4)
    p.poly([(80, 112), (90, 80), (128, 66), (166, 80), (176, 112), (150, 92), (106, 92)], HAIR_BAHB, ow=4)
    p.circle(110, 122, 7, INK, ow=0)
    p.circle(146, 122, 7, INK, ow=0)
    p.arc(128, 142, 16, 10, 20, 160, INK, 4)


@item
def note(p):
    p.poly([(56, 30), (200, 40), (206, 222), (50, 214)], (255, 252, 210))
    for i, y in enumerate((80, 120, 160)):
        p.text(128, y, "smile", 30, (60, 60, 140), font="comic.ttf")


@item
def drawing2(p):
    """Bahb's drawing, again. The computer is bigger. He's smaller."""
    p.rect(20, 30, 236, 226, (246, 244, 232), ow=4)
    p.circle(30, 34, 6, (230, 230, 120), ow=2)
    p.circle(226, 34, 6, (230, 230, 120), ow=2)
    p.circle(56, 160, 12, None, ow=4, oc=(240, 170, 60, 255))
    p.line([(56, 172), (56, 200), (48, 214)], (90, 140, 210), 4)
    p.line([(56, 200), (64, 214)], (90, 140, 210), 4)
    p.rect(96, 60, 226, 180, None, ow=5, oc=(60, 160, 160, 255))
    p.circle(136, 106, 5, (60, 160, 160), ow=0)
    p.circle(186, 106, 5, (60, 160, 160), ow=0)
    p.arc(161, 128, 34, 22, 20, 160, (60, 160, 160), 5)
    p.line([(68, 182), (96, 160)], (90, 140, 210), 4)
    p.text(128, 210, "my frend", 16, (230, 90, 90), font="comic.ttf")


@item
def drawing3(p):
    """Scribbled over. The smile is the only part he couldn't cover."""
    p.rect(20, 30, 236, 226, (240, 238, 226), ow=4)
    rnd = random.Random(9)
    for _ in range(26):
        pts = [(rnd.uniform(30, 226), rnd.uniform(40, 216)) for _ in range(3)]
        p.line(pts, (30, 30, 40), rnd.uniform(5, 9))
    p.arc(128, 120, 50, 30, 20, 160, (60, 160, 160), 7)


@item
def bandage(p):
    p.rect(30, 100, 226, 156, (240, 200, 170), r=26)
    p.rect(98, 100, 158, 156, (250, 236, 220), ow=0)
    for x in (110, 128, 146):
        for y in (114, 128, 142):
            p.circle(x, y, 2.5, (210, 170, 140), ow=0)
    p.blob(128, 128, 14, 10, (190, 60, 70, 180), ow=0, seed=3)


@item
def door(p):
    p.rect(64, 20, 192, 236, (170, 110, 70), r=4)
    p.rect(80, 38, 176, 120, None, ow=4, oc=(130, 80, 50, 255))
    p.rect(80, 136, 176, 220, None, ow=4, oc=(130, 80, 50, 255))
    p.circle(168, 132, 9, (240, 200, 70))
    for i in range(3):                                   # slam lines
        p.arc(40, 128, 16 + i * 12, 40 + i * 14, 100, 260, INK, 4)


@item
def glass(p):
    p.poly([(70, 220), (186, 220), (200, 140), (150, 120), (164, 90), (120, 70), (96, 130), (56, 150)], (200, 230, 245, 200))
    for (a, b) in (((96, 130), (130, 170)), ((150, 120), (130, 170)), ((130, 170), (110, 220))):
        p.line([a, b], (120, 150, 170), 4)
    for x, y, a in ((40, 80, 10), (210, 70, -20), (220, 200, 30)):
        p.poly([(x, y - 14), (x + 12, y + 10), (x - 10, y + 8)], (200, 230, 245, 200), ow=4)


@item
def crash(p):
    p.rect(30, 130, 210, 186, (80, 160, 230), r=16)
    p.poly([(60, 130), (90, 90), (150, 92), (176, 130)], (80, 160, 230))
    p.poly([(176, 130), (210, 130), (226, 112), (214, 150), (230, 170), (210, 186)], (200, 200, 210))   # crumpled front
    p.circle(70, 190, 24, (60, 60, 70))
    p.circle(170, 196, 22, (60, 60, 70))
    for i, (x, y) in enumerate(((200, 70), (226, 44), (180, 40))):
        p.blob(x, y, 20 - i * 3, 15 - i * 2, (170, 170, 175), ow=4, seed=i)
    p.poly([(214, 96), (244, 100), (230, 120)], (255, 210, 80), ow=4)


@item
def yell(p):
    p.circle(128, 128, 100, (240, 140, 120))
    p.line([(70, 84), (116, 104)], INK, 9)
    p.line([(186, 84), (140, 104)], INK, 9)
    p.circle(98, 118, 9, INK, ow=0)
    p.circle(158, 118, 9, INK, ow=0)
    p.ellipse(128, 182, 40, 30, (120, 30, 50))
    p.rect(98, 160, 158, 172, (255, 255, 255), ow=0)


@item
def hurt(p):
    p.circle(128, 128, 100, (210, 200, 190))
    p.line([(76, 100), (114, 112), (76, 124)], INK, 8)
    p.line([(180, 100), (142, 112), (180, 124)], INK, 8)
    p.line([(84, 186), (104, 170), (128, 186), (152, 170), (172, 186)], INK, 8)
    p.poly([(196, 60), (206, 84), (196, 96), (186, 84)], (170, 220, 255), ow=4)


@item
def heart(p):
    pts = []
    for i in range(60):
        t = 2 * math.pi * i / 60
        x = 16 * math.sin(t) ** 3
        y = 13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)
        pts.append((128 + x * 6, 120 - y * 6))
    p.poly(pts, (220, 60, 80))
    p.line([(20, 128), (70, 128), (88, 92), (108, 168), (128, 110), (144, 128), (236, 128)], (255, 255, 255), 6)


@item
def clock(p):
    p.circle(128, 132, 92, (250, 248, 236))
    for i in range(12):
        a = math.radians(i * 30)
        p.line([(128 + 72 * math.cos(a), 132 + 72 * math.sin(a)), (128 + 82 * math.cos(a), 132 + 82 * math.sin(a))], INK, 5)
    p.line([(128, 132), (128, 182)], INK, 8)
    p.line([(128, 132), (128, 72)], INK, 5)
    p.circle(70, 44, 20, (240, 200, 70))
    p.circle(186, 44, 20, (240, 200, 70))


@item
def burger_moldy(p):
    p.ellipse(128, 104, 96, 58, (190, 160, 100))
    p.rect(30, 104, 226, 118, (190, 160, 100), ow=0)
    for x, y, r in ((90, 84, 16), (150, 74, 20), (176, 100, 12), (60, 104, 10)):
        p.blob(x, y, r, r * 0.7, (120, 170, 110), ow=0, seed=x)
    p.poly([(28, 130), (228, 130), (210, 150), (180, 136), (150, 154), (118, 136), (86, 154), (52, 136)], (120, 140, 80))
    p.rect(34, 146, 222, 176, (90, 70, 60), r=14)
    p.rect(36, 176, 220, 204, (190, 160, 100), r=16)
    p.blob(160, 190, 18, 9, (120, 170, 110), ow=0, seed=2)
    for i in range(3):
        p.arc(70 + i * 56, 40 - (i % 2) * 12, 10, 16, 200, 340, (120, 150, 90), 4)


@item
def milk(p):
    p.poly([(80, 60), (176, 60), (176, 226), (80, 226)], (250, 250, 250))
    p.poly([(80, 60), (128, 24), (176, 60)], (230, 230, 236))
    p.rect(80, 110, 176, 170, (100, 150, 220), ow=4)
    p.text(128, 140, "MILK", 26, (255, 255, 255), stroke=2)
    p.blob(200, 214, 34, 12, (230, 230, 190), ow=4, seed=4)       # lumpy puddle
    for i in range(3):
        p.arc(196 + i * 14, 70 + i * 26, 10, 14, 200, 340, (150, 160, 100), 4)


@item
def apple_rotten(p):
    p.blob(128, 148, 84, 76, (150, 80, 50), wobble=0.09, seed=1)
    p.blob(100, 130, 30, 24, (100, 60, 40), ow=0, seed=3)
    p.blob(160, 176, 22, 18, (100, 60, 40), ow=0, seed=5)
    p.line([(128, 76), (132, 44)], (90, 60, 40), 8)
    p.arc(160, 128, 14, 12, 0, 300, (240, 220, 200), 7)           # worm
    p.circle(166, 116, 4, INK, ow=0)


@item
def flower_dead(p):
    p.line([(128, 240), (128, 160), (150, 120), (170, 110)], (120, 130, 70), 12)
    p.ellipse(104, 210, 24, 10, (130, 130, 80))
    for i in range(5):
        a = math.radians(40 + i * 25)
        p.ellipse(176 + 40 * math.cos(a) * 0.6, 120 + 46 * math.sin(a), 18, 26, (170, 120, 130))
    p.circle(176, 118, 22, (170, 140, 70))
    p.ellipse(110, 236, 18, 8, (170, 120, 130))                    # fallen petal


@item
def gas(p):
    p.rect(64, 70, 192, 226, (200, 50, 50), r=12)
    p.rect(150, 40, 180, 72, (60, 60, 60), r=4)
    p.rect(76, 92, 120, 200, (230, 80, 80), ow=0, r=6)
    p.poly([(100, 120), (128, 160), (156, 120)], (255, 220, 80), ow=4)
    for i in range(4):
        p.blob(196 + i * 6, 40 - i * 4 + i * 16, 18 + i * 3, 12 + i * 2, (170, 200, 120, 150), ow=0, seed=i)


@item
def duck2(p):
    """A duck with one head too many."""
    p.ellipse(136, 176, 92, 52, (255, 220, 60))
    for hx, hy, rot in ((84, 104, 0), (150, 92, 1)):
        p.circle(hx, hy, 40, (255, 220, 60))
        p.poly([(hx - 50, hy + 2), (hx - 30, hy - 8), (hx - 26, hy + 14)], (250, 140, 40))
        p.circle(hx - 6, hy - 8, 6, INK, ow=0)
    p.arc(156, 170, 34, 20, 200, 320, (220, 180, 40), 5)


@item
def teddy_eyes(p):
    """The teddy, but it has a few more eyes than it should."""
    brown = (170, 110, 70)
    p.circle(70, 64, 30, brown)
    p.circle(186, 64, 30, brown)
    p.ellipse(128, 190, 76, 60, brown)
    p.circle(128, 100, 64, brown)
    p.ellipse(128, 126, 30, 20, (230, 200, 160))
    for x, y, r in ((100, 84, 8), (156, 84, 8), (128, 70, 7), (88, 108, 5), (168, 106, 6), (128, 96, 4)):
        p.circle(x, y, r, INK, ow=0)
        p.circle(x - r * 0.3, y - r * 0.3, max(1.5, r * 0.3), (255, 255, 255), ow=0)
    p.ellipse(128, 120, 10, 7, INK, ow=0)


def fake_candy(p, cols, wrap_l, wrap_r, stripes=True, melt=False):
    p.poly(wrap_l, cols[1])
    p.poly(wrap_r, cols[1])
    if melt:
        p.blob(128, 132, 80, 50, cols[0], wobble=0.18, seed=6)
        p.poly([(110, 170), (120, 214), (132, 172)], cols[0])
    else:
        p.ellipse(128, 128, 76, 52, cols[0])
    if stripes:
        for x in range(40, 230, 34):
            p.line([(x, 92), (x - 30, 166)], (255, 250, 250), 7)


@item
def candy_fake1(p):
    """Almost the candy: the stripes go the wrong way and there are three ends."""
    fake_candy(p, ((255, 120, 180), (255, 120, 180)),
               [(56, 128), (14, 90), (24, 128), (14, 166)], [(200, 128), (242, 90), (232, 128), (242, 166)])
    p.poly([(128, 76), (108, 36), (128, 46), (148, 36)], (255, 120, 180))


@item
def candy_fake2(p):
    """Almost the candy: melted, the wrapper the wrong colour."""
    fake_candy(p, ((240, 110, 170), (200, 120, 230)),
               [(56, 128), (18, 96), (28, 128), (18, 160)], [(200, 128), (238, 96), (228, 128), (238, 160)], melt=True)


def head_item(src, name, box):
    im = load(src).crop(box)
    im.thumbnail((236, 236), Image.LANCZOS)
    out = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    out.alpha_composite(im, ((256 - im.width) // 2, (256 - im.height) // 2))
    save_img(out, "item_" + name)


@item
def biskit_hurt(p):
    p.circle(128, 132, 92, (196, 150, 98))
    p.blob(110, 94, 42, 30, BROWN, ow=0, seed=7)
    p.ellipse(128, 172, 54, 38, CREAM)
    p.poly([(54, 84), (22, 120), (26, 200), (50, 214), (76, 150)], BROWN)
    p.poly([(202, 84), (234, 120), (230, 200), (206, 214), (180, 150)], BROWN)
    p.circle(98, 130, 10, INK, ow=0)
    p.line([(146, 128), (172, 128)], INK, 6)
    p.ellipse(128, 158, 18, 12, INK, ow=0)
    p.arc(128, 188, 16, 10, 200, 340, INK, 5)
    p.poly([(40, 80), (210, 52), (214, 78), (44, 108)], (250, 248, 240))
    p.poly([(150, 62), (164, 60), (160, 72)], (200, 60, 70, 200), ow=0)


@item
def biskit_dead(p):
    p.circle(128, 132, 92, (180, 150, 110))
    p.blob(110, 94, 42, 30, (120, 84, 56), ow=0, seed=7)
    p.ellipse(128, 172, 54, 38, (230, 216, 196))
    p.poly([(54, 84), (22, 120), (26, 200), (50, 214), (76, 150)], (120, 84, 56))
    p.poly([(202, 84), (234, 120), (230, 200), (206, 214), (180, 150)], (120, 84, 56))
    p.line([(84, 128), (112, 128)], INK, 6)
    p.line([(146, 128), (172, 128)], INK, 6)
    p.ellipse(128, 158, 18, 12, INK, ow=0)
    p.ellipse(138, 196, 10, 14, (220, 120, 130))
    p.line([(108, 184), (148, 184)], INK, 5)


# =============================================================================
# BACKGROUNDS
# =============================================================================
def overlay(w, h, fn):
    p = Pic(w, h)
    fn(p)
    return flat(p)


def bedroom_extra(day, night=False):
    """Things that changed in Bahb's room (drawn over the Day 1 room)."""
    def fn(p):
        rnd = random.Random(20 + day)
        wall = (150, 170, 220) if not night else (60, 66, 112)
        if day == 2:
            # overcast, curtains half shut
            p.rect(916, 86, 1144, 314, (170, 178, 190), ow=0)
            p.blob(990, 160, 70, 26, (200, 204, 212), ow=0, seed=2)
            p.blob(1080, 240, 60, 22, (196, 200, 210), ow=0, seed=3)
            p.rect(1024, 86, 1036, 314, (255, 255, 255), ow=0)
            p.rect(916, 194, 1144, 206, (255, 255, 255), ow=0)
            p.poly([(880, 50), (990, 50), (970, 200), (990, 360), (870, 360)], (250, 200, 90))
            p.poly([(1180, 50), (1070, 50), (1090, 200), (1070, 360), (1190, 360)], (250, 200, 90))
            # poster corner peeling
            p.poly([(600, 90), (640, 90), (640, 130)], wall, ow=0)
            p.poly([(600, 90), (640, 130), (606, 124)], (230, 228, 214), ow=4)
        else:
            # curtains closed, drawings of PlayPal taped everywhere
            curtain = (190, 150, 70) if not night else (70, 60, 44)
            p.poly([(870, 50), (1040, 50), (1030, 200), (1040, 362), (866, 362)], curtain)
            p.poly([(1190, 50), (1024, 50), (1034, 200), (1024, 362), (1194, 362)], curtain)
            p.line([(1030, 60), (1032, 356)], INK, 4)
            # BISKIT poster pulled down (only tape left)
            p.rect(466, 86, 644, 274, wall, ow=0)
            for x, y in ((476, 96), (634, 96)):
                p.rect(x - 10, y - 6, x + 10, y + 6, (240, 240, 180, 200), ow=0)
            screen = (60, 160, 160)
            for i in range(9):
                x = 470 + (i % 3) * 64 + rnd.uniform(-8, 8)
                y = 100 + (i // 3) * 58 + rnd.uniform(-6, 6)
                p.rect(x, y, x + 52, y + 44, (252, 250, 240), ow=3)
                p.rect(x + 8, y + 8, x + 44, y + 34, None, ow=3, oc=screen + (255,))
                p.arc(x + 26, y + 20, 10, 6, 20, 160, screen, 3)
            for i, (x, y) in enumerate(((300, 140), (700, 260), (380, 90))):
                p.text(x, y, "smile", 22, (200, 70, 70, 200), font="comic.ttf")
            # the dog bed is empty and pushed away
            p.ellipse(820, 520, 90, 30, (90, 70, 120) if not night else (50, 42, 70))
            p.ellipse(820, 512, 66, 18, (150, 136, 170) if not night else (70, 62, 90), ow=4)
    return overlay(1280, 720, fn)


def bedroom_variant(day, night=False):
    base = load("bg_bedroom" + ("_night" if night else ""))
    base.alpha_composite(bedroom_extra(day, night))
    rnd = random.Random(day)
    # toys on the floor
    toys = ["ball", "block", "crayon", "teddy", "car"] if day == 2 else ["teddy_torn", "block", "crayon", "drawing3", "car", "ball", "note", "photo"]
    for i, t in enumerate(toys):
        paste_item(base, t, rnd.uniform(470, 880) if i % 2 else rnd.uniform(90, 420), rnd.uniform(560, 690),
                   int(rnd.uniform(60, 90)), rnd.uniform(-60, 60), 0.9 if day == 2 else 0.75)
    return degrade(base, 0.3 if day == 2 else 0.65 + (0.15 if night else 0), seed=day)


def doorway(smile=False):
    """For the last scene: the door behind Bahb is open, and someone is standing in it."""
    def fn(p):
        p.rect(470, 120, 690, 500, (240, 210, 150))          # hall light
        p.rect(470, 120, 690, 500, None, ow=10, oc=(60, 40, 40, 255))
        p.poly([(470, 120), (430, 140), (430, 500), (470, 500)], (90, 60, 50))   # the door, open
        for cx, top, w in ((535, 168, 40), (622, 150, 44)):
            p.ellipse(cx, top + 36, w * 0.8, w * 0.95, (40, 34, 40), ow=0)                 # head
            p.rect(cx - w, top + 70, cx + w, 500, (40, 34, 40), ow=0, r=30)                # body
            if smile:
                # eyes wide, and a smile far too big for the face
                p.circle(cx - 12, top + 28, 6, (250, 250, 240), ow=0)
                p.circle(cx + 12, top + 28, 6, (250, 250, 240), ow=0)
                p.circle(cx - 12, top + 28, 2, INK, ow=0)
                p.circle(cx + 12, top + 28, 2, INK, ow=0)
                p.poly([(cx - w * 0.78, top + 40), (cx + w * 0.78, top + 40), (cx + w * 0.5, top + 58), (cx, top + 64), (cx - w * 0.5, top + 58)], (250, 250, 240), ow=0)
                for k in range(-3, 4):
                    p.line([(cx + k * 8, top + 42), (cx + k * 8, top + 56)], (40, 34, 40), 2)
            else:
                p.line([(cx - 14, top + 50), (cx + 14, top + 50)], (200, 190, 170), 3)          # the smile
    im = overlay(1280, 720, fn)
    glow = Image.new("RGBA", im.size, (0, 0, 0, 0))
    ImageDraw.Draw(glow).polygon([(470, 500), (690, 500), (820, 720), (380, 720)], fill=(240, 210, 150, 70))
    glow = glow.filter(ImageFilter.GaussianBlur(20))
    glow.alpha_composite(im)
    save_img(glow, "fg_doorway_smile" if smile else "fg_doorway")


def door_closed():
    """The same door, shut."""
    def fn(p):
        p.rect(470, 120, 690, 500, (90, 60, 50))
        p.rect(470, 120, 690, 500, None, ow=10, oc=(60, 40, 40, 255))
        p.rect(500, 150, 660, 300, None, ow=5, oc=(70, 46, 40, 255))
        p.rect(500, 320, 660, 470, None, ow=5, oc=(70, 46, 40, 255))
        p.circle(660, 316, 10, (150, 130, 70))
    save_img(overlay(1280, 720, fn), "fg_door_closed")


def hallway():
    """Night 1: PlayPal can't see dinner yet. Just the dark hall outside Bahb's room and the light downstairs."""
    W, H = 1280, 720
    p = Pic(W, H, (26, 26, 40, 255))
    p.rect(-10, 520, W + 10, H + 10, (44, 36, 40), ow=OW)                          # carpet
    p.rect(-10, 508, W + 10, 524, (60, 58, 70), ow=OW)
    for x in (90, 1010):
        p.rect(x, 140, x + 180, 510, (40, 36, 46), ow=OW)                           # closed doors
        p.circle(x + 156, 330, 8, (90, 80, 60))
    p.rect(150, 60, 330, 130, (36, 36, 52), ow=4)                                   # a family photo, too dark to see
    p.rect(880, 60, 1060, 130, (36, 36, 52), ow=4)
    # the stairwell, with the kitchen light coming up it
    p.poly([(470, 520), (810, 520), (760, 360), (520, 360)], (90, 74, 60), ow=OW)
    for i in range(6):
        y = 520 - i * 27
        p.line([(470 + i * 8.3, y), (810 - i * 8.3, y)], (60, 48, 40), 4)
    p.rect(500, 120, 780, 362, (70, 60, 52), ow=OW)
    im = flat(p)
    glow = Image.new("RGBA", im.size, (0, 0, 0, 0))
    ImageDraw.Draw(glow).polygon([(520, 362), (760, 362), (860, 720), (420, 720)], fill=(255, 220, 150, 70))
    glow = glow.filter(ImageFilter.GaussianBlur(28))
    im.alpha_composite(glow)
    save_img(degrade(im, 0.25, seed=12), "bg_hallway")


def writing(day_base, name, night=False):
    """Day 5: the writing is everywhere now."""
    base = load(day_base)
    words = ["smile", "smile", "smile at dinner", "make no mistakes", "we know", "smile", "everyone does now",
             "playpal", "my frend", "smile", "stay connected", "bedtime soon"]

    def fn(p):
        rnd = random.Random(55)
        for i in range(70):
            x, y = rnd.uniform(20, 1260), rnd.uniform(20, 480)
            if 860 < x < 1200 and 40 < y < 370 and rnd.random() < 0.6:
                continue
            col = rnd.choice([(170, 40, 40, 230), (30, 30, 40, 230), (60, 140, 140, 230)])
            p.text(x, y, rnd.choice(words), rnd.uniform(14, 30), col, font="comic.ttf")
        for _ in range(16):      # the same smile, drawn over and over
            x, y = rnd.uniform(40, 1240), rnd.uniform(40, 470)
            r = rnd.uniform(14, 26)
            p.arc(x, y, r, r * 0.6, 20, 160, (60, 150, 150), 5)
            p.circle(x - r * 0.5, y - r * 0.7, 3, (60, 150, 150), ow=0)
            p.circle(x + r * 0.5, y - r * 0.7, 3, (60, 150, 150), ow=0)
    base.alpha_composite(overlay(1280, 720, fn))
    save_img(degrade(base, 0.85 if not night else 0.95, seed=50, tint=(70, 50, 60)), name)


def bahb_grin():
    """Bahb, after. Almost him. The eyes are holes, and the smile goes from ear to ear."""
    p = Pic(400, 480)
    pale = (222, 214, 206)

    def body(m):
        m.ellipse(200, 500, 150, 120, (255, 220, 90), ow=0)

    def stripes(m):
        for y in range(380, 640, 36):
            m.rect(0, y, 400, y + 16, (90, 140, 210), ow=0)
    p.ellipse(200, 500, 150, 120, (240, 214, 120))
    p.masked(body, stripes)
    p.ellipse(200, 500, 150, 120, None)
    p.rect(176, 330, 224, 392, pale, ow=OW)
    p.ellipse(62, 222, 24, 34, pale)
    p.ellipse(338, 222, 24, 34, pale)
    p.ellipse(200, 205, 140, 126, pale)                       # a little too wide
    hair = [(70, 190), (78, 120), (120, 82), (170, 70), (196, 40), (214, 72), (250, 52), (262, 84),
            (300, 100), (330, 150), (334, 196), (300, 150), (250, 128), (205, 140), (150, 122), (105, 150)]
    p.poly(hair, HAIR_BAHB)
    # eyes: black holes, not quite level, with a pinprick of light far too small
    for cx, cy, rx, ry in ((146, 200, 34, 30), (256, 208, 30, 34)):
        p.ellipse(cx, cy, rx + 8, ry + 8, (190, 170, 170), ow=0)     # sunken
        p.ellipse(cx, cy, rx, ry, (14, 10, 16))
        p.circle(cx + 6, cy - 4, 3, (255, 255, 255), ow=0)
    p.arc(200, 246, 9, 7, 20, 160, INK, 4)                         # a small nose
    # the smile: ear to ear, too many teeth, curving up into the cheeks
    top = [(54, 238), (90, 262), (140, 276), (200, 280), (260, 276), (310, 262), (346, 238)]
    bot = [(346, 238), (318, 290), (270, 322), (200, 334), (130, 322), (82, 290), (54, 238)]
    p.poly(top + bot[1:-1], (120, 20, 40))
    p.poly([(62, 244), (92, 264), (140, 278), (200, 282), (260, 278), (308, 264), (338, 244),
            (318, 276), (270, 300), (200, 308), (130, 300), (82, 276)], (250, 248, 236), ow=0)
    for i in range(23):                                            # far too many teeth
        x = 70 + i * 11.8
        yt = 250 + 30 * math.sin(math.pi * (x - 54) / 292) * 0.95
        p.line([(x, yt - 8), (x + (200 - x) * 0.02, yt + 18)], (120, 100, 100), 2)
    p.poly(top + bot[1:-1], None, ow=5)
    for cx in (60, 340):                                           # where the smile pulls the face
        p.arc(cx, 232, 14, 18, 200 if cx < 200 else -20, 340 if cx < 200 else 120, INK, 3)
    p.save("bahb_grin")




def dining_variants():
    base = load("bg_dining")
    save_img(degrade(base, 0.3, seed=4), "bg_dining_d3")
    d3 = base.copy()

    def fn(p):
        # the family photo: everyone has the same smile now
        for x in (220, 270, 320):
            y = 190
            p.circle(x, y, 18 if x < 320 else 14, None, ow=0)
            p.line([(x - 8, y + 6), (x + 8, y + 6)], INK, 3)
    d3.alpha_composite(overlay(1280, 720, fn))
    d4 = degrade(d3, 0.65, seed=5, tint=(60, 70, 90))
    save_img(d4, "bg_dining_d4")
    save_img(degrade(d4, 0.6, seed=7, tint=(60, 40, 50)), "bg_dining_d5")

    t = load("fg_dining_table")

    def full_plate(p):
        cx = 640
        p.ellipse(cx, 120, 120, 40, (255, 255, 255))
        p.ellipse(cx, 120, 88, 26, None, ow=3, oc=(200, 200, 210, 255))
        p.rect(cx - 64, 96, cx - 4, 128, (150, 90, 60), r=6, ow=4)
        p.blob(cx + 40, 108, 30, 16, (250, 240, 200), ow=4, seed=cx)
        for i in range(9):
            p.circle(cx + 12 + (i % 5) * 11, 126 + (i // 5) * 9, 6, (110, 180, 80), ow=2)
    t.alpha_composite(overlay(1280, 300, full_plate))
    save_img(degrade(t, 0.45, seed=6), "fg_dining_table_d4")


def misc_variants():
    c = load("bg_carpet")

    def stains(p):
        rnd = random.Random(8)
        for _ in range(9):
            p.blob(rnd.uniform(80, 880), rnd.uniform(60, 410), rnd.uniform(26, 60), rnd.uniform(16, 36), (70, 30, 30, 140), ow=0, seed=_)
    c.alpha_composite(overlay(960, 470, stains))
    save_img(degrade(c, 0.6, seed=9), "bg_carpet_d4")

    s = load("shelf")

    def cracks(p):
        p.line([(300, 252), (330, 266), (318, 280)], INK, 4)
        p.line([(640, 254), (610, 270)], INK, 4)
        p.rect(10, 0, 30, 300, (130, 86, 52, 120), ow=0)
    s.alpha_composite(overlay(900, 300, cracks))
    save_img(degrade(s, 0.55, seed=10), "shelf_d4")


def main():
    print("Generating Day 2/3 art ->", OUT)
    for e in ("tired", "sad", "scared", "cry", "still"):
        bahb2(e)
    for s in ("sad", "flinch", "hurt", "hurt_flinch", "dead"):
        dog2(s)
    playpal2(2, "playpal_d3")
    playpal2(3, "playpal_d4")
    parent_d3("mom")
    parent_d3("dad")
    for f in ITEMS2:
        f()
    head_item("mom", "mom", (30, 40, 350, 360))
    head_item("dad", "dad", (30, 40, 350, 360))
    save_img(bedroom_variant(2), "bg_bedroom_d3")
    save_img(bedroom_variant(3), "bg_bedroom_d4")
    writing("bg_bedroom_d4", "bg_bedroom_d5")
    save_img(bedroom_variant(3, night=True), "bg_bedroom_night_d4")
    writing("bg_bedroom_night_d4", "bg_bedroom_night_d5", night=True)
    doorway()
    doorway(smile=True)
    door_closed()
    hallway()
    bahb_grin()
    dining_variants()
    misc_variants()
    # remove the old Day 2/3-era names
    for old in ("bg_bedroom_d2", "bg_bedroom_night_d3", "bg_dining_d2", "fg_dining_table_d3", "mom_d3", "dad_d3",
                "bg_carpet_d3", "shelf_d3", "playpal_d2", "bg_bedroom_night_d4"):
        for ext in (".png", ".png.meta"):
            f = os.path.join(OUT, old + ext)
            if os.path.exists(f):
                os.remove(f)
    print("done.")


if __name__ == "__main__":
    main()
