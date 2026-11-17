"""
gen_icons - pixel-art replacements for production UI-scale sprites (Resources/Art/Pixel/<name>.png).

Art.Get(name) prefers Resources/Art/Pixel/<name> over Resources/Art/<name>, so a sprite is migrated by
adding it here; the original stays in place untouched (delete the pixel file to go back).
These are plain RGBA sprites at native resolution (imported point-filtered, uncompressed); scenes show
them at integer multiples. Hand-authored glyphs, deterministic.

Usage:  .venv/bin/python Tools/graphics/gen_icons.py [name ...] [--preview DIR]
"""
import os
import sys

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "Resources", "Art", "Pixel")

# ---------------------------------------------------------------- glyph helper

def glyph(rows, colors):
    h, w = len(rows), max(len(r) for r in rows)
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = im.load()
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch in colors:
                px[x, y] = colors[ch]
    return im


def hexa(h, a=255):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (a,)


# ---------------------------------------------------------------- PlayPal's hand (Pet Biskit)

HAND = [
    ".....##.........",
    "....#ww#........",
    "....#ww#........",
    "....#ww#........",
    "....#ww###......",
    "....#ww#ww###...",
    "....#ww#ww#ww##.",
    ".##.#ww#ww#ww#w#",
    "#ww##wwwwwwwwww#",
    "#www#wwwwwwwwww#",
    ".#wwwwwwwwwwwww#",
    ".#wwwwwwwwwwwww#",
    "..#wwwwwwwwwwww#",
    "..#wwwwwwwwwww#.",
    "...#wwwwwwwwww#.",
    "...#wwwwwwwww#..",
    "....#wwwwwwww#..",
    "....#wwwwwwww#..",
    "....#pppppppp#..",
    "....##########..",
]


def hand():
    """The Windows hand cursor, PlayPal's: classic white glove, a PlayPal-purple cuff."""
    return glyph(HAND, {"#": hexa("#000000"), "w": hexa("#FFFFFF"), "p": hexa("#9639D4")})


# ---------------------------------------------------------------- physical-world colours (palettes.json "physical")

P = {k: hexa(v) for k, v in {
    "void": "#17100E", "bg": "#E3B27F", "bg_light": "#F3D6A4", "env_dark": "#62443A", "env": "#94603F",
    "env_light": "#B97A4D", "subj_dark": "#7E2F1E", "subj": "#C24A2C", "subj_light": "#E9774A",
    "highlight": "#FFF2DA", "ink": "#2E1D18"}.items()}

BAYER4 = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def _stains(px, w, h, seed, n, col, x0=0, y0=0):
    import random
    rng = random.Random(seed)
    for _ in range(n):
        cx, cy, r = rng.randint(x0, w - 1), rng.randint(y0, h - 1), rng.uniform(2.5, 6)
        for y in range(max(0, int(cy - r)), min(h, int(cy + r) + 1)):
            for x in range(max(0, int(cx - r * 1.4)), min(w, int(cx + r * 1.4) + 1)):
                if ((x - cx) / 1.4) ** 2 + (y - cy) ** 2 <= r * r and px[x, y][3]:
                    px[x, y] = col


# ---------------------------------------------------------------- Find the Candy: Bahb's rug (192x94, shown at 5x)

def carpet(day=1):
    import random
    w, h = 192, 94
    im = Image.new("RGBA", (w, h), P["subj"])
    px = im.load()
    rng = random.Random(7)
    field, fleck, edge_, gold = (P["subj"], P["subj_light"], P["subj_dark"], P["bg_light"])
    if day >= 4:                                   # old bg_carpet_d4: dark, dirty, stained
        field, fleck, gold = P["subj_dark"], P["subj"], P["env_light"]
    for y in range(h):
        for x in range(w):
            px[x, y] = field
            if day >= 4 and BAYER4[y % 4][x % 4] < 5:
                px[x, y] = P["env_dark"]
    for _ in range(160):                           # little woven flecks
        x, y = rng.randint(6, w - 7), rng.randint(6, h - 7)
        px[x, y] = fleck
    for i, col in ((0, edge_), (1, edge_), (3, gold), (5, gold)):
        for x in range(i, w - i):
            px[x, i] = col; px[x, h - 1 - i] = col
        for y in range(i, h - i):
            px[i, y] = col; px[w - 1 - i, y] = col
    if day >= 4:
        _stains(px, w, h, 41, 11, P["ink"], 8, 8)
    return im


# ---------------------------------------------------------------- Memory Flash: Bahb's shelf (150x50, shown at 6x)

def shelf(day=1):
    w, h = 150, 50
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = im.load()
    wood, light, ink = (P["env_light"], P["bg"], P["ink"]) if day < 4 else (P["env"], P["env_light"], P["ink"])

    def box(x0, y0, x1, y1, top_light=True):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                edge = x in (x0, x1) or y in (y0, y1)
                px[x, y] = ink if edge else (light if (top_light and y == y0 + 1) else wood)

    box(1, 3, 4, 49, False)            # uprights (with feet)
    box(145, 3, 148, 49, False)
    box(0, 0, 149, 3)                  # top board
    box(0, 41, 149, 45)                # bottom board
    if day >= 4:                       # cracked, grimy
        for (x, y) in ((44, 43), (45, 42), (46, 43), (47, 44), (110, 42), (111, 43), (112, 43)):
            px[x, y] = ink
        for y in range(h):
            for x in range(w):
                if px[x, y][3] and px[x, y] != ink and BAYER4[y % 4][x % 4] < 4:
                    px[x, y] = P["env_dark"]
    return im


# ---------------------------------------------------------------- minigame items (57 x item_*, 40x40)
#
# Converted from the original item art (Resources/Art/item_*.png stays the editable source): box-sampled to
# 40 px, dark linework snapped to one ink colour, flat colour areas reduced to <= 8 colours per item, alpha
# made hard, and a 1-px ink outline. Faces stay legible at 40 px; shown at whole multiples by MinigameScene.PixelFit.

ITEM_N, ITEM_COLORS, INK = 40, 8, (46, 29, 24)
SRC = os.path.join(ROOT, "Assets", "Resources", "Art")


def pixel_item(name):
    import numpy as np
    im = Image.open(os.path.join(SRC, name + ".png")).convert("RGBA")
    a = np.asarray(im).astype(np.float32) / 255
    n = ITEM_N
    s = im.width // n
    sub = a[:n * s, :n * s]
    al = sub[..., 3].reshape(n, s, n, s).mean((1, 3))
    lum = sub[..., 0] * 0.299 + sub[..., 1] * 0.587 + sub[..., 2] * 0.114
    dark = ((lum < 0.22) & (sub[..., 3] > 0.5)).reshape(n, s, n, s).mean((1, 3))
    w = ((sub[..., 3] > 0.5) & (lum >= 0.22)).astype(np.float32)
    rgb = (sub[..., :3] * w[..., None]).reshape(n, s, n, s, 3).sum((1, 3))
    col = rgb / np.maximum(w.reshape(n, s, n, s).sum((1, 3))[..., None], 1e-6)
    mask = al > 0.45
    small = Image.fromarray((col * 255).clip(0, 255).astype(np.uint8), "RGB")
    q = np.asarray(small.quantize(colors=ITEM_COLORS, method=Image.Quantize.MEDIANCUT).convert("RGB")).copy()
    res = np.zeros((n, n, 4), np.uint8)
    res[mask, :3] = q[mask]
    res[mask, 3] = 255
    res[mask & (dark > 0.28), :3] = INK
    p = np.pad(mask, 1)
    res[mask & ~(p[2:, 1:-1] & p[:-2, 1:-1] & p[1:-1, 2:] & p[1:-1, :-2]), :3] = INK
    return Image.fromarray(res, "RGBA")


def _items():
    out = {}
    for f in sorted(os.listdir(SRC)):
        if f.startswith("item_") and f.endswith(".png"):
            n = f[:-4]
            out[n] = (lambda n=n: pixel_item(n))
    return out


ALL = {
    "hand": hand,
    "bg_carpet": carpet,
    "bg_carpet_d4": lambda: carpet(4),
    "shelf": shelf,
    "shelf_d4": lambda: shelf(4),
    **_items(),
}


def main():
    only = [a for a in sys.argv[1:] if not a.startswith("--") and "/" not in a]
    preview = sys.argv[sys.argv.index("--preview") + 1] if "--preview" in sys.argv else None
    os.makedirs(OUT, exist_ok=True)
    for name, fn in ALL.items():
        if only and not any(name.startswith(o) for o in only):
            continue
        im = fn()
        im.save(os.path.join(OUT, name + ".png"))
        print("  ", name, im.size)
        if preview:
            os.makedirs(preview, exist_ok=True)
            im.resize((im.width * 8, im.height * 8), Image.NEAREST).save(os.path.join(preview, name + ".png"))


if __name__ == "__main__":
    main()
