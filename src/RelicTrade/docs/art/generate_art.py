# Relic Trade - first-pass art assets
# Run with the bundled Python (Pillow + numpy).
import math
import os
import random

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = r"D:\DSH Workspace\Mods\docs\art"
os.makedirs(ROOT, exist_ok=True)

# ---------------------------------------------------------------- palette
INK = (12, 10, 8, 255)
INK_2 = (20, 16, 12, 255)
PANEL_TOP = (37, 29, 21, 255)
PANEL_BOT = (18, 14, 10, 255)
BRONZE_DARK = (86, 57, 34, 255)
BRONZE = (156, 111, 62, 255)
GOLD = (206, 162, 92, 255)
GOLD_BRIGHT = (241, 209, 145, 255)
EMBER = (198, 89, 50, 255)
RED = (122, 44, 38, 255)
PARCHMENT = (231, 216, 182, 255)
MUTED = (169, 151, 124, 255)
TEAL = (72, 143, 133, 255)
STEEL = (150, 160, 163, 255)
BONE = (214, 203, 177, 255)

FONT_CN_BOLD = r"C:\Windows\Fonts\msyhbd.ttc"
FONT_CN = r"C:\Windows\Fonts\msyh.ttc"
FONT_EN = r"C:\Windows\Fonts\bahnschrift.ttf"
FONT_SERIF = r"C:\Windows\Fonts\constan.ttf"


def font(path, size, index=0):
    return ImageFont.truetype(path, size, index=index)


def vgrad(w, h, top, bottom):
    t = np.linspace(0, 1, h)[:, None, None]
    arr = np.array(top[:3], dtype=float) * (1 - t) + np.array(bottom[:3], dtype=float) * t
    arr = np.repeat(arr, w, axis=1)
    img = Image.fromarray(arr.astype(np.uint8), "RGB").convert("RGBA")
    if len(top) > 3 or len(bottom) > 3:
        a = np.linspace(top[3] if len(top) > 3 else 255,
                        bottom[3] if len(bottom) > 3 else 255, h)[:, None]
        alpha = np.repeat(a, w, axis=1).astype(np.uint8)
        img.putalpha(Image.fromarray(alpha, "L"))
    return img


def radial_glow(size, color, power=2.0):
    y, x = np.mgrid[0:size, 0:size]
    c = (size - 1) / 2
    d = np.sqrt((x - c) ** 2 + (y - c) ** 2) / (size / 2)
    a = np.clip(1 - d, 0, 1) ** power
    arr = np.zeros((size, size, 4), dtype=np.uint8)
    arr[..., 0] = color[0]
    arr[..., 1] = color[1]
    arr[..., 2] = color[2]
    arr[..., 3] = (a * (color[3] if len(color) > 3 else 255)).astype(np.uint8)
    return Image.fromarray(arr, "RGBA")


def add_noise(img, amount=7, seed=7):
    rng = np.random.default_rng(seed)
    arr = np.array(img).astype(np.int16)
    noise = rng.normal(0, amount, (arr.shape[0], arr.shape[1], 1))
    arr[..., :3] = np.clip(arr[..., :3] + noise, 0, 255)
    return Image.fromarray(arr.astype(np.uint8), "RGBA")


def vignette(img, strength=0.5):
    w, h = img.size
    y, x = np.mgrid[0:h, 0:w]
    c = ((w - 1) / 2, (h - 1) / 2)
    d = np.sqrt(((x - c[0]) / (w / 2)) ** 2 + ((y - c[1]) / (h / 2)) ** 2)
    v = np.clip(1 - strength * np.clip(d - 0.35, 0, 1) ** 1.6, 0, 1)[..., None]
    arr = np.array(img).astype(float)
    arr[..., :3] *= v
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")


class DC:
    """Coordinate helper that draws in final-image space but scales to the working canvas."""

    def __init__(self, img, s=1):
        self.img = img
        self.s = s
        self.d = ImageDraw.Draw(img)

    def p(self, xy):
        return (int(round(xy[0] * self.s)), int(round(xy[1] * self.s)))

    def box(self, b):
        return [int(round(v * self.s)) for v in b]

    def line(self, pts, fill, width=1, joint="curve"):
        self.d.line([self.p(q) for q in pts], fill=fill,
                    width=max(1, int(round(width * self.s))), joint=joint)

    def polygon(self, pts, fill=None, outline=None):
        self.d.polygon([self.p(q) for q in pts], fill=fill, outline=outline)

    def ellipse(self, box, fill=None, outline=None, width=1):
        self.d.ellipse(self.box(box), fill=fill, outline=outline,
                       width=max(1, int(round(width * self.s))))

    def rr(self, box, r, fill=None, outline=None, width=1):
        self.d.rounded_rectangle(self.box(box), radius=int(round(r * self.s)),
                                 fill=fill, outline=outline,
                                 width=max(1, int(round(width * self.s))))

    def arc(self, box, a1, a2, fill, width=1):
        self.d.arc(self.box(box), a1, a2, fill=fill,
                   width=max(1, int(round(width * self.s))))

    def text(self, xy, text, f, fill, anchor="mm"):
        self.d.text(self.p(xy), text, font=f, fill=fill, anchor=anchor)


def tracked(dc, xy, text, f, fill, tracking=0, align="center"):
    """Draw text with letter spacing. xy is (center/left, vertical center)."""
    s = dc.s
    widths = [f.getlength(ch) for ch in text]
    total = sum(widths) + tracking * s * max(0, len(text) - 1)
    x = xy[0] * s
    if align == "center":
        x -= total / 2
    elif align == "right":
        x -= total
    y = xy[1] * s
    for ch, w in zip(text, widths):
        dc.d.text((x, y), ch, font=f, fill=fill, anchor="lm")
        x += w + tracking * s


def shadowed_tracked(dc, xy, text, f, fill, tracking=0, align="center",
                     shadow=(0, 0, 0, 180), offset=2):
    tracked(dc, (xy[0] + offset, xy[1] + offset), text, f, shadow, tracking, align)
    tracked(dc, xy, text, f, fill, tracking, align)


def rounded_gradient(w, h, radius, top, bottom):
    base = vgrad(w, h, top, bottom)
    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, w - 1, h - 1],
                                           radius=radius, fill=255)
    base.putalpha(mask)
    return base


def paste_center(dst, src, center, size=None, scale=1):
    """Paste src centered at center, where center is in final-image coordinates.

    dst may be a supersampled canvas; scale tells us its working scale.
    """
    target_w = (size[0] if size else src.width) * scale
    target_h = (size[1] if size else src.height) * scale
    src = src.resize((int(target_w), int(target_h)), Image.LANCZOS)
    x = int(round(center[0] * scale - src.width / 2))
    y = int(round(center[1] * scale - src.height / 2))
    dst.alpha_composite(src, (x, y))


def corner_flourish(dc, x, y, sx, sy, size=46, color=BRONZE, accent=GOLD):
    """L-shaped corner ornament. sx/sy are +1/-1 directions."""
    x2 = x + sx * size
    y2 = y + sy * size
    dc.line([(x, y2), (x, y), (x2, y)], color, 2.2)
    dc.line([(x + sx * 8, y2), (x + sx * 8, y + sy * 8), (x2, y + sy * 8)],
            (max(0, color[0] - 35), max(0, color[1] - 30), max(0, color[2] - 25), 180), 1.0)
    # diamond
    cx = x + sx * 7
    cy = y + sy * 7
    dc.polygon([(cx, cy - 5), (cx + 5, cy), (cx, cy + 5), (cx - 5, cy)],
               fill=accent, outline=(40, 26, 16, 220))
    # small leaf
    dc.line([(x + sx * 16, y + sy * 2), (x + sx * 30, y + sy * 10)], color, 1.2)


def rivet(dc, x, y, r=3.2, color=GOLD, dark=(53, 35, 22, 240)):
    dc.ellipse([x - r, y - r, x + r, y + r], fill=dark)
    dc.ellipse([x - r + 0.8, y - r + 0.8, x + r - 1.2, y + r - 1.2],
               fill=color)
    dc.ellipse([x - r + 1.6, y - r + 1.6, x - r + 2.6, y - r + 2.8],
               fill=(255, 240, 205, 220))


def draw_panel(dc, box, radius=18, fill_top=PANEL_TOP, fill_bot=PANEL_BOT,
               border=BRONZE, inner=GOLD, alpha=246):
    x1, y1, x2, y2 = box
    w = max(2, int(round((x2 - x1) * dc.s)))
    h = max(2, int(round((y2 - y1) * dc.s)))
    panel = rounded_gradient(w, h, int(radius * dc.s),
                             (fill_top[0], fill_top[1], fill_top[2], alpha),
                             (fill_bot[0], fill_bot[1], fill_bot[2], alpha))
    panel = add_noise(panel, 5, seed=int(x1 * 13 + y1 * 7) & 0xffff)
    dc.img.alpha_composite(panel, (int(round(x1 * dc.s)), int(round(y1 * dc.s))))
    # borders
    dc.rr(box, radius, outline=(8, 6, 4, 255), width=5)
    dc.rr(box, radius, outline=border, width=2.6)
    dc.rr([x1 + 7, y1 + 7, x2 - 7, y2 - 7], max(1, radius - 5),
          outline=(max(0, inner[0] - 50), max(0, inner[1] - 40), max(0, inner[2] - 30), 150),
          width=1.0)
    # corner ornaments
    corner_flourish(dc, x1 + 16, y1 + 16, 1, 1, 44, border, inner)
    corner_flourish(dc, x2 - 16, y1 + 16, -1, 1, 44, border, inner)
    corner_flourish(dc, x1 + 16, y2 - 16, 1, -1, 44, border, inner)
    corner_flourish(dc, x2 - 16, y2 - 16, -1, -1, 44, border, inner)
    # rivets
    for (rx, ry) in [(x1 + 24, y1 + 24), (x2 - 24, y1 + 24),
                     (x1 + 24, y2 - 24), (x2 - 24, y2 - 24)]:
        rivet(dc, rx, ry, 3.0, inner)


# ---------------------------------------------------------------- relic symbols
def draw_symbol(dc, cx, cy, size, kind, color, accent=None):
    s = size
    accent = accent or GOLD_BRIGHT
    if kind == "flame":
        pts = [(cx, cy - s * 0.44), (cx + s * 0.18, cy - s * 0.12),
               (cx + s * 0.10, cy + s * 0.06), (cx + s * 0.24, cy + s * 0.22),
               (cx + s * 0.06, cy + s * 0.40), (cx - s * 0.12, cy + s * 0.30),
               (cx - s * 0.24, cy + s * 0.08), (cx - s * 0.12, cy - s * 0.10),
               (cx - s * 0.08, cy - s * 0.26)]
        dc.polygon(pts, fill=color, outline=(36, 20, 14, 230))
        dc.polygon([(cx, cy - s * 0.22), (cx + s * 0.10, cy + s * 0.02),
                    (cx, cy + s * 0.24), (cx - s * 0.10, cy + s * 0.02)],
                   fill=accent)
    elif kind == "gem":
        pts = [(cx, cy - s * 0.42), (cx + s * 0.34, cy - s * 0.10),
               (cx + s * 0.22, cy + s * 0.34), (cx - s * 0.22, cy + s * 0.34),
               (cx - s * 0.34, cy - s * 0.10)]
        dc.polygon(pts, fill=color, outline=(16, 30, 30, 240))
        dc.polygon([(cx, cy - s * 0.42), (cx + s * 0.08, cy + s * 0.02),
                    (cx - s * 0.08, cy + s * 0.02)], fill=accent)
        dc.polygon([(cx - s * 0.34, cy - s * 0.10), (cx - s * 0.08, cy + s * 0.02),
                    (cx - s * 0.22, cy + s * 0.34)], fill=(30, 92, 88, 220))
        dc.polygon([(cx + s * 0.34, cy - s * 0.10), (cx + s * 0.08, cy + s * 0.02),
                    (cx + s * 0.22, cy + s * 0.34)], fill=(42, 110, 104, 220))
    elif kind == "feather":
        dc.line([(cx - s * 0.26, cy + s * 0.34), (cx + s * 0.22, cy - s * 0.34)],
                color, max(2.0, s * 0.06))
        for i in range(5):
            t = i / 4
            px = cx - s * 0.20 + s * 0.40 * t
            py = cy + s * 0.26 - s * 0.52 * t
            dc.line([(px, py), (px + s * 0.18, py - s * 0.10)], color, 1.4)
            dc.line([(px, py), (px - s * 0.03, py - s * 0.16)], color, 1.2)
    elif kind == "skull":
        dc.ellipse([cx - s * 0.28, cy - s * 0.34, cx + s * 0.28, cy + s * 0.10],
                   fill=color, outline=(40, 34, 26, 230))
        dc.rr([cx - s * 0.18, cy + s * 0.02, cx + s * 0.18, cy + s * 0.30],
              s * 0.08, fill=color, outline=(40, 34, 26, 230), width=1.2)
        dc.ellipse([cx - s * 0.17, cy - s * 0.14, cx - s * 0.05, cy - s * 0.02],
                   fill=(20, 16, 12, 255))
        dc.ellipse([cx + s * 0.05, cy - s * 0.14, cx + s * 0.17, cy - s * 0.02],
                   fill=(20, 16, 12, 255))
        dc.line([(cx - s * 0.04, cy + s * 0.10), (cx, cy + s * 0.18),
                 (cx + s * 0.04, cy + s * 0.10)], (40, 34, 26, 230), 1.2)
    elif kind == "bell":
        pts = [(cx - s * 0.28, cy + s * 0.18), (cx - s * 0.18, cy - s * 0.24),
               (cx, cy - s * 0.34), (cx + s * 0.18, cy - s * 0.24),
               (cx + s * 0.28, cy + s * 0.18)]
        dc.polygon(pts, fill=color, outline=(40, 28, 16, 230))
        dc.ellipse([cx - s * 0.30, cy + s * 0.12, cx + s * 0.30, cy + s * 0.26],
                   fill=accent, outline=(40, 28, 16, 230), width=1.2)
        dc.ellipse([cx - s * 0.06, cy + s * 0.24, cx + s * 0.06, cy + s * 0.36],
                   fill=(40, 28, 16, 255))
    elif kind == "leaf":
        pts = [(cx, cy - s * 0.34), (cx + s * 0.28, cy - s * 0.02),
               (cx + s * 0.12, cy + s * 0.34), (cx - s * 0.18, cy + s * 0.22),
               (cx - s * 0.30, cy - s * 0.04)]
        dc.polygon(pts, fill=color, outline=(24, 44, 28, 230))
        dc.line([(cx - s * 0.18, cy + s * 0.30), (cx + s * 0.10, cy - s * 0.20)],
                accent, 1.8)
    elif kind == "eye":
        dc.polygon([(cx - s * 0.34, cy), (cx, cy - s * 0.26),
                    (cx + s * 0.34, cy), (cx, cy + s * 0.26)],
                   fill=color, outline=(30, 24, 34, 230))
        dc.ellipse([cx - s * 0.12, cy - s * 0.12, cx + s * 0.12, cy + s * 0.12],
                   fill=(16, 12, 18, 255))
        dc.ellipse([cx - s * 0.04, cy - s * 0.04, cx + s * 0.04, cy + s * 0.04],
                   fill=accent)
    elif kind == "axe":
        dc.line([(cx - s * 0.24, cy + s * 0.38), (cx + s * 0.14, cy - s * 0.18)],
                (92, 64, 40, 255), max(2.0, s * 0.07))
        dc.polygon([(cx - s * 0.02, cy - s * 0.34), (cx + s * 0.34, cy - s * 0.20),
                    (cx + s * 0.22, cy + s * 0.10), (cx - s * 0.06, cy - s * 0.04)],
                   fill=color, outline=(30, 32, 34, 230))
    elif kind == "key":
        dc.ellipse([cx - s * 0.28, cy - s * 0.32, cx + s * 0.02, cy - s * 0.02],
                   outline=color, width=max(2.0, s * 0.06))
        dc.line([(cx - s * 0.10, cy - s * 0.14), (cx + s * 0.30, cy + s * 0.26)],
                color, max(2.0, s * 0.06))
        dc.line([(cx + s * 0.18, cy + s * 0.14), (cx + s * 0.30, cy + s * 0.02)],
                color, max(1.6, s * 0.05))
        dc.line([(cx + s * 0.24, cy + s * 0.20), (cx + s * 0.36, cy + s * 0.08)],
                color, max(1.6, s * 0.05))
    elif kind == "hourglass":
        dc.polygon([(cx - s * 0.26, cy - s * 0.34), (cx + s * 0.26, cy - s * 0.34),
                    (cx + s * 0.06, cy), (cx + s * 0.26, cy + s * 0.34),
                    (cx - s * 0.26, cy + s * 0.34), (cx - s * 0.06, cy)],
                   fill=color, outline=(40, 30, 20, 230))
        dc.polygon([(cx - s * 0.16, cy + s * 0.10), (cx + s * 0.16, cy + s * 0.10),
                    (cx + s * 0.20, cy + s * 0.28), (cx - s * 0.20, cy + s * 0.28)],
                   fill=accent)


def relic_medallion(size, kind, color, rim=BRONZE, bg=(22, 17, 13, 255)):
    s = 4
    img = Image.new("RGBA", (size * s, size * s), (0, 0, 0, 0))
    dc = DC(img, s)
    c = size / 2
    dc.ellipse([2, 2, size - 2, size - 2], fill=(0, 0, 0, 80))
    dc.ellipse([6, 6, size - 6, size - 6], fill=bg, outline=(8, 6, 4, 255), width=4)
    dc.ellipse([7, 7, size - 7, size - 7], outline=rim, width=2.2)
    dc.ellipse([12, 12, size - 12, size - 12],
               outline=(max(0, rim[0] - 55), max(0, rim[1] - 45), max(0, rim[2] - 35), 120),
               width=1.0)
    draw_symbol(dc, c, c + 1, size * 0.52, kind, color)
    rivet(dc, c, 12, 2.2, GOLD)
    rivet(dc, c, size - 12, 2.2, GOLD)
    rivet(dc, 12, c, 2.2, GOLD)
    rivet(dc, size - 12, c, 2.2, GOLD)
    img = add_noise(img, 4, seed=hash(kind) & 0xffff)
    return img.resize((size, size), Image.LANCZOS)


# ---------------------------------------------------------------- option icon
def make_option_icon():
    S = 4
    size = 256
    img = Image.new("RGBA", (size * S, size * S), (0, 0, 0, 0))
    dc = DC(img, S)
    c = size / 2

    # glow + shadow
    glow = radial_glow(size * S, (222, 172, 92, 80), 2.0)
    img.alpha_composite(glow, (0, 0))
    dc.ellipse([16, 22, size - 16, size - 10], fill=(0, 0, 0, 95))

    # plate
    plate = radial_glow(size * S, (48, 36, 25, 255), 0.75)
    mask = Image.new("L", (size * S, size * S), 0)
    ImageDraw.Draw(mask).ellipse([12 * S, 12 * S, (size - 12) * S, (size - 12) * S], fill=255)
    plate.putalpha(mask)
    img.alpha_composite(plate, (0, 0))

    # rims
    dc.ellipse([11, 11, size - 11, size - 11], outline=(6, 5, 3, 255), width=9)
    dc.ellipse([11, 11, size - 11, size - 11], outline=BRONZE_DARK, width=6)
    dc.ellipse([15, 15, size - 15, size - 15], outline=GOLD, width=2.2)
    dc.ellipse([21, 21, size - 21, size - 21], outline=(44, 30, 19, 220), width=1.2)
    dc.ellipse([30, 30, size - 30, size - 30], outline=(120, 84, 48, 90), width=1.0)

    # circular arrows
    def arc_pts(r, a1, a2, steps=90):
        pts = []
        for i in range(steps + 1):
            a = math.radians(a1 + (a2 - a1) * i / steps)
            pts.append((c + r * math.cos(a), c + r * math.sin(a)))
        return pts

    for a1, a2 in [(198, 342), (18, 162)]:
        pts = arc_pts(86, a1, a2)
        dc.line(pts, (5, 4, 3, 255), 13)
        dc.line(pts, GOLD, 8.5)
        dc.line(pts, (255, 230, 175, 95), 2.0)
        # arrowhead at end
        p0, p1 = pts[-6], pts[-1]
        ang = math.atan2(p1[1] - p0[1], p1[0] - p0[0])
        L = 19
        left = (p1[0] - L * math.cos(ang - 0.55), p1[1] - L * math.sin(ang - 0.55))
        right = (p1[0] - L * math.cos(ang + 0.55), p1[1] - L * math.sin(ang + 0.55))
        dc.polygon([p1, left, right], fill=GOLD_BRIGHT, outline=(30, 19, 10, 240))

    # central relic: gem
    draw_symbol(dc, c, c + 2, 92, "gem", TEAL, GOLD_BRIGHT)
    # small ember sparks
    for i, (sx, sy, r) in enumerate([(74, 78, 2.4), (182, 92, 1.8),
                                     (86, 178, 1.6), (176, 170, 2.2)]):
        dc.ellipse([sx - r, sy - r, sx + r, sy + r], fill=(255, 210, 140, 150))

    # rivets
    for ang in (45, 135, 225, 315):
        a = math.radians(ang)
        rivet(dc, c + 101 * math.cos(a), c + 101 * math.sin(a), 3.0, GOLD)

    img = add_noise(img, 5, seed=11)
    img = vignette(img, 0.35)
    return img.resize((size, size), Image.LANCZOS)


def make_swap_icon():
    S = 4
    size = 256
    img = Image.new("RGBA", (size * S, size * S), (0, 0, 0, 0))
    dc = DC(img, S)
    c = size / 2

    def arc_pts(r, a1, a2, steps=100):
        return [(c + r * math.cos(math.radians(a1 + (a2 - a1) * i / steps)),
                 c + r * math.sin(math.radians(a1 + (a2 - a1) * i / steps)))
                for i in range(steps + 1)]

    for a1, a2 in [(200, 340), (20, 160)]:
        pts = arc_pts(84, a1, a2)
        dc.line(pts, (5, 4, 3, 230), 20)
        dc.line(pts, GOLD, 12)
        dc.line(pts, (255, 235, 190, 120), 3)
        p0, p1 = pts[-8], pts[-1]
        ang = math.atan2(p1[1] - p0[1], p1[0] - p0[0])
        L = 28
        left = (p1[0] - L * math.cos(ang - 0.55), p1[1] - L * math.sin(ang - 0.55))
        right = (p1[0] - L * math.cos(ang + 0.55), p1[1] - L * math.sin(ang + 0.55))
        dc.polygon([p1, left, right], fill=GOLD_BRIGHT, outline=(30, 19, 10, 240))

    img = add_noise(img, 4, seed=12)
    return img.resize((size, size), Image.LANCZOS)


# ---------------------------------------------------------------- slot frame
def make_slot(size=160, selected=False):
    S = 4
    img = Image.new("RGBA", (size * S, size * S), (0, 0, 0, 0))
    dc = DC(img, S)

    if selected:
        glow = radial_glow(size * S, (230, 180, 95, 120), 2.2)
        img.alpha_composite(glow, (0, 0))

    # outer shadow
    dc.rr([4, 6, size - 4, size - 2], 20, fill=(0, 0, 0, 90))
    # body
    body = rounded_gradient((size - 10) * S, (size - 10) * S, 17 * S,
                            (33, 26, 19, 252), (14, 11, 8, 252))
    body = add_noise(body, 5, seed=21 + (1 if selected else 0))
    dc.img.alpha_composite(body, (5 * S, 5 * S))
    # borders
    dc.rr([5, 5, size - 5, size - 5], 18, outline=(7, 5, 4, 255), width=6)
    if selected:
        dc.rr([5, 5, size - 5, size - 5], 18, outline=GOLD_BRIGHT, width=3.4)
        dc.rr([10, 10, size - 10, size - 10], 14, outline=(255, 225, 160, 140), width=1.2)
    else:
        dc.rr([5, 5, size - 5, size - 5], 18, outline=BRONZE, width=3)
        dc.rr([10, 10, size - 10, size - 10], 14, outline=(90, 63, 39, 180), width=1.0)
    # corner rivets
    for x, y in [(18, 18), (size - 18, 18), (18, size - 18), (size - 18, size - 18)]:
        rivet(dc, x, y, 3.0, GOLD_BRIGHT if selected else GOLD)
    # inner crosshair
    dc.line([(size / 2, 14), (size / 2, 26)], (90, 64, 40, 120), 1.2)
    dc.line([(size / 2, size - 26), (size / 2, size - 14)], (90, 64, 40, 120), 1.2)
    dc.line([(14, size / 2), (26, size / 2)], (90, 64, 40, 120), 1.2)
    dc.line([(size - 26, size / 2), (size - 14, size / 2)], (90, 64, 40, 120), 1.2)
    img = vignette(img, 0.35)
    return img.resize((size, size), Image.LANCZOS)


# ---------------------------------------------------------------- button
def make_button(size=(320, 88), kind="confirm"):
    S = 4
    w, h = size
    img = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
    dc = DC(img, S)
    if kind == "confirm":
        top, bot, rim, glow = (112, 79, 44, 255), (56, 39, 24, 255), GOLD_BRIGHT, (238, 188, 102, 105)
    else:
        top, bot, rim, glow = (83, 36, 31, 255), (42, 18, 16, 255), (168, 92, 70, 255), (180, 70, 50, 60)

    g = radial_glow(max(w, h) * S, glow, 2.0).resize((w * S, h * S), Image.LANCZOS)
    img.alpha_composite(g, (0, 0))

    body = rounded_gradient((w - 8) * S, (h - 8) * S, 14 * S, top, bot)
    body = add_noise(body, 5, seed=31 + (1 if kind == "confirm" else 0))
    dc.img.alpha_composite(body, (4 * S, 4 * S))
    dc.rr([4, 4, w - 4, h - 4], 14, outline=(6, 5, 3, 255), width=5)
    dc.rr([4, 4, w - 4, h - 4], 14, outline=rim, width=2.4)
    dc.rr([10, 10, w - 10, h - 10], 10, outline=(255, 230, 175, 70), width=1.0)
    # top highlight
    dc.line([(18, 12), (w - 18, 12)], (255, 235, 190, 115), 1.6)
    # rivets
    for x, y in [(18, h / 2), (w - 18, h / 2)]:
        rivet(dc, x, y, 3.0, rim)
    img = vignette(img, 0.3)
    return img.resize((w, h), Image.LANCZOS)


# ---------------------------------------------------------------- panel 9-patch
def make_panel_asset(size=512):
    S = 2
    img = Image.new("RGBA", (size * S, size * S), (0, 0, 0, 0))
    dc = DC(img, S)
    draw_panel(dc, (4, 4, size - 4, size - 4), 20, PANEL_TOP, PANEL_BOT,
               BRONZE, GOLD, 250)
    # inner texture lines
    for i in range(7):
        y = 42 + i * 62
        dc.line([(34, y), (size - 34, y)], (120, 86, 50, 18), 0.8)
    img = add_noise(img, 5, seed=41)
    img = vignette(img, 0.35)
    return img.resize((size, size), Image.LANCZOS)


# ---------------------------------------------------------------- divider
def make_divider(size=(640, 64)):
    S = 4
    w, h = size
    img = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
    dc = DC(img, S)
    cy = h / 2
    dc.line([(10, cy), (w / 2 - 26, cy)], (150, 107, 61, 180), 1.4)
    dc.line([(w / 2 + 26, cy), (w - 10, cy)], (150, 107, 61, 180), 1.4)
    # center diamond
    dc.polygon([(w / 2, cy - 10), (w / 2 + 12, cy), (w / 2, cy + 10), (w / 2 - 12, cy)],
               fill=GOLD, outline=(40, 26, 16, 240))
    dc.polygon([(w / 2, cy - 4), (w / 2 + 5, cy), (w / 2, cy + 4), (w / 2 - 5, cy)],
               fill=GOLD_BRIGHT)
    return img.resize((w, h), Image.LANCZOS)


# ---------------------------------------------------------------- mockup helpers
def draw_rich_background(w, h, s=2):
    img = vgrad(w * s, h * s, (25, 20, 15, 255), (8, 7, 6, 255))
    # ember wash
    g1 = radial_glow(w * s, (120, 64, 32, 65), 2.0)
    img.alpha_composite(g1, (0, 0))
    # faint concentric rings
    dc = DC(img, s)
    cx, cy = w / 2, h / 2
    for r in (160, 260, 370, 500, 650):
        dc.ellipse([cx - r, cy - r, cx + r, cy + r], outline=(120, 84, 50, 9), width=1.0)
    # scratches
    rng = random.Random(5)
    for _ in range(24):
        x = rng.uniform(0, w)
        y = rng.uniform(0, h)
        ln = rng.uniform(20, 100)
        ang = rng.uniform(-0.4, 0.4)
        dc.line([(x, y), (x + ln * math.cos(ang), y + ln * math.sin(ang))],
                (200, 170, 130, 4), 0.8)
    img = add_noise(img, 5, seed=51)
    img = vignette(img, 0.62)
    return img


def draw_relic_grid(dc, box, kinds, cols=3, rows=2, slot=110, gap=18,
                    dim=(), selected=None):
    x1, y1, x2, y2 = box
    total_w = cols * slot + (cols - 1) * gap
    total_h = rows * slot + (rows - 1) * gap
    ox = x1 + (x2 - x1 - total_w) / 2
    oy = y1 + (y2 - y1 - total_h) / 2
    for idx, kind in enumerate(kinds):
        if idx >= cols * rows:
            break
        r, c = divmod(idx, cols)
        cx = ox + c * (slot + gap) + slot / 2
        cy = oy + r * (slot + gap) + slot / 2
        # slot frame is drawn as vector for clean mockup scaling
        draw_slot_frame_vector(dc, cx, cy, slot, selected=(selected == idx))
        color = {
            "flame": EMBER, "gem": TEAL, "feather": PARCHMENT, "skull": BONE,
            "bell": GOLD, "leaf": (98, 134, 82, 255), "eye": (126, 86, 130, 255),
            "axe": STEEL, "key": GOLD,
        }.get(kind, GOLD)
        draw_symbol(dc, cx, cy, slot * 0.46, kind, color)
        if idx in dim:
            dc.rr([cx - slot / 2 + 3, cy - slot / 2 + 3, cx + slot / 2 - 3, cy + slot / 2 - 3],
                  14, fill=(10, 9, 7, 255))
            dc.line([(cx - 12, cy - 12), (cx + 12, cy + 12)], (120, 88, 58, 150), 2)
            dc.line([(cx + 12, cy - 12), (cx - 12, cy + 12)], (120, 88, 58, 150), 2)


def draw_slot_frame_vector(dc, cx, cy, slot, selected=False):
    x1, y1 = cx - slot / 2, cy - slot / 2
    x2, y2 = cx + slot / 2, cy + slot / 2
    if selected:
        g = radial_glow(int(slot * dc.s * 1.1), (230, 180, 95, 120), 2.0)
        dc.img.alpha_composite(g, (int((cx - slot * 0.55) * dc.s), int((cy - slot * 0.55) * dc.s)))
    dc.rr([x1 + 3, y1 + 5, x2 - 3, y2 - 1], 16, fill=(0, 0, 0, 80))
    body = rounded_gradient(int((slot - 8) * dc.s), int((slot - 8) * dc.s),
                            int(14 * dc.s), (35, 27, 20, 252), (14, 11, 8, 252))
    body = add_noise(body, 5, seed=int(cx * 3 + cy))
    dc.img.alpha_composite(body, (int((x1 + 4) * dc.s), int((y1 + 4) * dc.s)))
    dc.rr([x1 + 4, y1 + 4, x2 - 4, y2 - 4], 16, outline=(6, 5, 3, 255), width=6)
    if selected:
        dc.rr([x1 + 4, y1 + 4, x2 - 4, y2 - 4], 16, outline=GOLD_BRIGHT, width=3.2)
    else:
        dc.rr([x1 + 4, y1 + 4, x2 - 4, y2 - 4], 16, outline=BRONZE, width=2.6)
    for rx, ry in [(x1 + 15, y1 + 15), (x2 - 15, y1 + 15),
                   (x1 + 15, y2 - 15), (x2 - 15, y2 - 15)]:
        rivet(dc, rx, ry, 2.8, GOLD_BRIGHT if selected else GOLD)


def make_trade_mockup():
    w, h = 1600, 900
    S = 2
    img = draw_rich_background(w, h, S)
    dc = DC(img, S)

    # main panel
    draw_panel(dc, (56, 44, w - 56, h - 44), 24, PANEL_TOP, PANEL_BOT, BRONZE, GOLD, 248)

    # header
    tracked(dc, (100, 82), "REST SITE  ·  MULTIPLAYER", font(FONT_EN, 13 * S), MUTED, 4.5, "left")
    shadowed_tracked(dc, (100, 120), "遗物交换", font(FONT_CN_BOLD, 44 * S), GOLD_BRIGHT, 6, "left")
    tracked(dc, (100, 158), "RELIC  TRADE", font(FONT_EN, 13 * S), (170, 138, 92, 220), 6, "left")

    # partner chip
    dc.rr([1210, 82, 1490, 146], 18, fill=(28, 21, 15, 235), outline=(110, 76, 45, 200), width=1.4)
    dc.ellipse([1224, 94, 1268, 138], fill=(44, 34, 24, 255), outline=BRONZE, width=2)
    draw_symbol(dc, 1246, 116, 24, "skull", BONE)
    tracked(dc, (1284, 103), "正在与", font(FONT_CN, 13 * S), MUTED, 1, "left")
    tracked(dc, (1284, 126), "队友 B", font(FONT_CN_BOLD, 18 * S), PARCHMENT, 1, "left")
    dc.line([(1290, 140), (1460, 140)], (120, 84, 50, 90), 1)

    # separator
    dc.line([(100, 180), (w - 100, 180)], (120, 84, 50, 120), 1.2)
    dc.polygon([(w / 2, 175), (w / 2 + 8, 180), (w / 2, 185), (w / 2 - 8, 180)],
               fill=GOLD)

    # three columns
    left_box = (96, 206, 516, 700)
    right_box = (1084, 206, 1504, 700)
    center_box = (552, 206, 1048, 700)

    for box, title in [(left_box, "队友遗物"), (right_box, "我的遗物")]:
        dc.rr([box[0], box[1], box[2], box[1] + 46], 12,
              fill=(31, 24, 18, 255), outline=(110, 78, 46, 160), width=1.2)
        tracked(dc, ((box[0] + box[2]) / 2, box[1] + 23), title,
                font(FONT_CN_BOLD, 18 * S), GOLD, 2.5, "center")

    # grids
    draw_relic_grid(dc, (110, 262, 502, 688),
                    ["flame", "gem", "bell", "feather", "skull", "leaf"],
                    cols=3, rows=2, slot=112, gap=18, dim=(5,))
    draw_relic_grid(dc, (1098, 262, 1490, 688),
                    ["gem", "axe", "key", "eye", "feather", "hourglass"],
                    cols=3, rows=2, slot=112, gap=18, dim=(3,))

    # center panel
    dc.rr([center_box[0] + 18, center_box[1] + 8, center_box[2] - 18, center_box[3] - 8],
          18, fill=(24, 19, 14, 255), outline=(110, 78, 46, 110), width=1.2)

    # selected slots
    sx = (center_box[0] + center_box[2]) / 2
    top_cy, bot_cy = 345, 555
    draw_slot_frame_vector(dc, sx, top_cy, 178, selected=True)
    draw_symbol(dc, sx, top_cy, 78, "gem", TEAL, GOLD_BRIGHT)
    draw_slot_frame_vector(dc, sx, bot_cy, 178, selected=True)
    draw_symbol(dc, sx, bot_cy, 78, "flame", EMBER, GOLD_BRIGHT)

    tracked(dc, (sx, 238), "我的选择", font(FONT_CN, 12 * S), MUTED, 1.5, "center")
    tracked(dc, (sx, 664), "对方选择", font(FONT_CN, 12 * S), MUTED, 1.5, "center")

    # arrows between
    dc.line([(sx, 438), (sx, 458)], (180, 132, 76, 150), 1.2)
    dc.polygon([(sx - 8, 452), (sx, 464), (sx + 8, 452)], fill=GOLD)
    dc.line([(sx - 58, 446), (sx - 14, 446)], (180, 132, 76, 90), 1)
    dc.line([(sx + 14, 446), (sx + 58, 446)], (180, 132, 76, 90), 1)

    # bottom bar
    dc.line([(100, 724), (w - 100, 724)], (120, 84, 50, 100), 1.2)
    tracked(dc, (112, 752), "预计价格", font(FONT_CN, 14 * S), MUTED, 1.5, "left")
    tracked(dc, (112, 780), "50", font(FONT_SERIF, 30 * S), GOLD_BRIGHT, 0, "left")
    tracked(dc, (154, 783), "金币", font(FONT_CN, 14 * S), PARCHMENT, 1, "left")
    tracked(dc, (112, 810), "每人 25", font(FONT_CN, 12 * S), (170, 150, 120, 210), 1, "left")

    # status
    dc.rr([560, 746, 1040, 812], 14, fill=(27, 21, 16, 255), outline=(110, 78, 46, 130), width=1.2)
    dc.ellipse([584, 770, 596, 782], fill=EMBER)
    tracked(dc, (612, 772), "等待对方确认…", font(FONT_CN, 16 * S), PARCHMENT, 1.5, "left")
    tracked(dc, (612, 796), "双方确认后按交易后的遗物列表校验重复与价格", font(FONT_CN, 10 * S),
            (150, 132, 108, 190), 0.5, "left")

    # buttons
    paste_center(img, make_button((220, 64), "cancel"), (1178, 776), scale=S)
    paste_center(img, make_button((220, 64), "confirm"), (1404, 776), scale=S)
    tracked(dc, (1178, 776), "取消", font(FONT_CN_BOLD, 19 * S), PARCHMENT, 2, "center")
    tracked(dc, (1404, 776), "确认", font(FONT_CN_BOLD, 19 * S), GOLD_BRIGHT, 2, "center")

    # footer hint
    tracked(dc, (100, 830), "同稀有度 · 每笔交易消耗双方各一次休息行动 · 价格按全队成交次数上跳",
            font(FONT_CN, 11 * S), (150, 132, 108, 180), 0.5, "left")

    img = add_noise(img, 3, seed=61)
    img = vignette(img, 0.35)
    return img.resize((w, h), Image.LANCZOS)


def make_invite_mockup():
    w, h = 900, 520
    S = 2
    img = vgrad(w * S, h * S, (14, 11, 9, 255), (6, 5, 4, 255))
    dc = DC(img, S)
    draw_panel(dc, (36, 30, w - 36, h - 30), 22, PANEL_TOP, PANEL_BOT, BRONZE, GOLD, 252)

    # icon
    paste_center(img, make_option_icon(), (w / 2, 112), (104, 104), scale=S)
    shadowed_tracked(dc, (w / 2, 186), "交换请求", font(FONT_CN_BOLD, 30 * S), GOLD_BRIGHT, 4, "center")
    tracked(dc, (w / 2, 218), "队友 B 想和你交换遗物", font(FONT_CN, 16 * S), PARCHMENT, 1, "center")
    tracked(dc, (w / 2, 252), "预计价格  50 金币  ·  每人 25", font(FONT_CN, 14 * S), MUTED, 1, "center")
    tracked(dc, (w / 2, 282), "30 秒后自动拒绝", font(FONT_CN, 12 * S), (170, 120, 80, 210), 1, "center")

    # divider
    dc.line([(120, 318), (w - 120, 318)], (120, 84, 50, 100), 1)
    dc.polygon([(w / 2, 313), (w / 2 + 7, 318), (w / 2, 323), (w / 2 - 7, 318)], fill=GOLD)

    # buttons
    paste_center(img, make_button((240, 64), "cancel"), (310, 404), scale=S)
    paste_center(img, make_button((240, 64), "confirm"), (590, 404), scale=S)
    tracked(dc, (310, 404), "拒绝", font(FONT_CN_BOLD, 19 * S), PARCHMENT, 2, "center")
    tracked(dc, (590, 404), "接受", font(FONT_CN_BOLD, 19 * S), GOLD_BRIGHT, 2, "center")

    img = add_noise(img, 3, seed=71)
    return img.resize((w, h), Image.LANCZOS)


def make_relic_icon_sheet():
    kinds = ["flame", "gem", "feather", "skull", "bell", "leaf", "eye", "axe"]
    colors = {
        "flame": EMBER, "gem": TEAL, "feather": PARCHMENT, "skull": BONE,
        "bell": GOLD, "leaf": (98, 134, 82, 255), "eye": (126, 86, 130, 255),
        "axe": STEEL,
    }
    size = 128
    img = Image.new("RGBA", (size * len(kinds), size), (0, 0, 0, 0))
    for i, kind in enumerate(kinds):
        med = relic_medallion(size, kind, colors[kind])
        img.alpha_composite(med, (i * size, 0))
    return img


def make_asset_sheet():
    w, h = 1600, 1080
    img = draw_rich_background(w, h, 1)
    dc = DC(img, 1)
    tracked(dc, (60, 62), "RELIC TRADE  ·  ART ASSETS v0.1", font(FONT_EN, 12), MUTED, 4, "left")
    shadowed_tracked(dc, (60, 100), "遗物交换 · 美术资产预览", font(FONT_CN_BOLD, 34), GOLD_BRIGHT, 3, "left")
    dc.line([(60, 132), (w - 60, 132)], (120, 84, 50, 100), 1)

    # icons
    paste_center(img, make_option_icon(), (160, 260), (220, 220))
    tracked(dc, (160, 382), "option_relic_trade.png", font(FONT_EN, 11), MUTED, 0.5, "center")
    tracked(dc, (160, 400), "256 × 256  ·  休息处选项", font(FONT_CN, 11), (150, 132, 108, 200), 0, "center")

    paste_center(img, make_swap_icon(), (430, 260), (200, 200))
    tracked(dc, (430, 382), "icon_swap.png", font(FONT_EN, 11), MUTED, 0.5, "center")
    tracked(dc, (430, 400), "256 × 256  ·  交换/箭头", font(FONT_CN, 11), (150, 132, 108, 200), 0, "center")

    paste_center(img, make_slot(160, False), (650, 260), (150, 150))
    tracked(dc, (650, 382), "slot_relic.png", font(FONT_EN, 11), MUTED, 0.5, "center")
    tracked(dc, (650, 400), "160 × 160  ·  遗物格", font(FONT_CN, 11), (150, 132, 108, 200), 0, "center")

    paste_center(img, make_slot(160, True), (830, 260), (150, 150))
    tracked(dc, (830, 382), "slot_relic_selected.png", font(FONT_EN, 11), MUTED, 0.5, "center")
    tracked(dc, (830, 400), "160 × 160  ·  选中态", font(FONT_CN, 11), (150, 132, 108, 200), 0, "center")

    paste_center(img, make_divider((640, 64)), (1220, 250), (560, 56))
    tracked(dc, (1220, 310), "divider.png", font(FONT_EN, 11), MUTED, 0.5, "center")
    tracked(dc, (1220, 328), "640 × 64  ·  分隔线", font(FONT_CN, 11), (150, 132, 108, 200), 0, "center")

    # buttons
    paste_center(img, make_button((300, 82), "confirm"), (150, 500), (300, 82))
    tracked(dc, (150, 556), "button_confirm.png", font(FONT_EN, 11), MUTED, 0.5, "center")
    paste_center(img, make_button((300, 82), "cancel"), (480, 500), (300, 82))
    tracked(dc, (480, 556), "button_cancel.png", font(FONT_EN, 11), MUTED, 0.5, "center")

    # panel
    paste_center(img, make_panel_asset(512), (220, 760), (360, 360))
    tracked(dc, (220, 956), "panel_trade_9patch.png", font(FONT_EN, 11), MUTED, 0.5, "center")
    tracked(dc, (220, 974), "512 × 512  ·  9-patch 面板", font(FONT_CN, 11), (150, 132, 108, 200), 0, "center")

    # relic icons strip
    strip = make_relic_icon_sheet()
    paste_center(img, strip, (980, 560), (1024, 128))
    tracked(dc, (980, 640), "relic_icons.png  ·  8 × 128 × 128 占位遗物图标", font(FONT_CN, 11), (150, 132, 108, 200), 0, "center")

    # mockups
    trade = make_trade_mockup()
    invite = make_invite_mockup()
    paste_center(img, trade, (1130, 820), (640, 360))
    tracked(dc, (1130, 1010), "trade_window_mockup.png  ·  1600 × 900", font(FONT_EN, 10), MUTED, 0.5, "center")
    # invite small at left bottom
    paste_center(img, invite, (500, 760), (360, 208))
    tracked(dc, (500, 880), "invite_popup_mockup.png", font(FONT_EN, 10), MUTED, 0.5, "center")

    img = add_noise(img, 4, seed=81)
    return img


def make_rest_site_mockup():
    w, h = 1200, 460
    S = 2
    img = vgrad(w * S, h * S, (22, 17, 13, 255), (7, 6, 5, 255))
    # fire glow at the bottom
    glow = radial_glow(w * S, (190, 92, 42, 70), 2.0)
    img.alpha_composite(glow, (0, int(h * 0.15 * S)))
    dc = DC(img, S)

    tracked(dc, (60, 52), "REST SITE  ·  OPTIONS", font(FONT_EN, 12 * S), MUTED, 4, "left")
    shadowed_tracked(dc, (60, 88), "休息处选项", font(FONT_CN_BOLD, 30 * S), GOLD_BRIGHT, 4, "left")
    tracked(dc, (60, 122), "交换选项与休息 / 锻造 / 愈合并列，占用一次休息行动", font(FONT_CN, 11 * S),
            (160, 142, 116, 210), 0.5, "left")

    cards = [
        ("rest", "休息", "恢复生命"),
        ("smith", "锻造", "升级卡牌"),
        ("mend", "愈合", "治疗队友"),
        ("trade", "交换", "与队友换遗物"),
    ]
    size = 190
    gap = 36
    total = len(cards) * size + (len(cards) - 1) * gap
    x0 = (w - total) / 2
    cy = 240

    for i, (kind, label, sub) in enumerate(cards):
        cx = x0 + i * (size + gap) + size / 2
        selected = kind == "trade"
        if selected:
            g = radial_glow(int(size * S * 1.35), (235, 180, 92, 115), 2.0)
            img.alpha_composite(g, (int((cx - size * 0.675) * S), int((cy - size * 0.675) * S)))
        # card body
        body = rounded_gradient(int((size - 8) * S), int((size - 8) * S), int(18 * S),
                                (41, 32, 23, 252) if selected else (32, 25, 19, 252),
                                (16, 12, 9, 252))
        body = add_noise(body, 5, seed=101 + i)
        dc.img.alpha_composite(body, (int((cx - size / 2 + 4) * S), int((cy - size / 2 + 4) * S)))
        dc.rr([cx - size / 2 + 4, cy - size / 2 + 4, cx + size / 2 - 4, cy + size / 2 - 4],
              18, outline=(6, 5, 3, 255), width=6)
        if selected:
            dc.rr([cx - size / 2 + 4, cy - size / 2 + 4, cx + size / 2 - 4, cy + size / 2 - 4],
                  18, outline=GOLD_BRIGHT, width=3.2)
        else:
            dc.rr([cx - size / 2 + 4, cy - size / 2 + 4, cx + size / 2 - 4, cy + size / 2 - 4],
                  18, outline=BRONZE, width=2.6)
        for rx, ry in [(cx - size / 2 + 20, cy - size / 2 + 20),
                       (cx + size / 2 - 20, cy - size / 2 + 20),
                       (cx - size / 2 + 20, cy + size / 2 - 20),
                       (cx + size / 2 - 20, cy + size / 2 - 20)]:
            rivet(dc, rx, ry, 3.0, GOLD_BRIGHT if selected else GOLD)

        icon_cy = cy - 12
        if kind == "rest":
            # logs
            dc.line([(cx - 34, icon_cy + 34), (cx + 30, icon_cy + 16)], (92, 62, 38, 255), 9)
            dc.line([(cx - 30, icon_cy + 16), (cx + 34, icon_cy + 34)], (72, 48, 30, 255), 9)
            draw_symbol(dc, cx, icon_cy - 8, 78, "flame", EMBER, GOLD_BRIGHT)
        elif kind == "smith":
            dc.line([(cx - 26, icon_cy + 38), (cx + 14, icon_cy - 22)], (104, 70, 42, 255), 10)
            dc.polygon([(cx + 4, icon_cy - 38), (cx + 42, icon_cy - 20),
                        (cx + 30, icon_cy + 8), (cx - 2, icon_cy - 12)],
                       fill=STEEL, outline=(30, 32, 34, 230))
            dc.line([(cx + 10, icon_cy - 30), (cx + 28, icon_cy - 16)], (230, 238, 240, 120), 2)
        elif kind == "mend":
            # heart
            dc.ellipse([cx - 34, icon_cy - 28, cx - 2, icon_cy + 4], fill=(170, 62, 54, 255))
            dc.ellipse([cx + 2, icon_cy - 28, cx + 34, icon_cy + 4], fill=(170, 62, 54, 255))
            dc.polygon([(cx - 34, icon_cy - 6), (cx + 34, icon_cy - 6), (cx, icon_cy + 40)],
                       fill=(170, 62, 54, 255), outline=(60, 20, 18, 200))
            dc.line([(cx, icon_cy - 18), (cx, icon_cy + 18)], (255, 214, 170, 220), 4)
            dc.line([(cx - 18, icon_cy), (cx + 18, icon_cy)], (255, 214, 170, 220), 4)
        else:
            paste_center(img, make_option_icon(), (cx, icon_cy), (116, 116), scale=S)

        tracked(dc, (cx, cy + size / 2 + 30), label, font(FONT_CN_BOLD, 19 * S),
                GOLD_BRIGHT if selected else PARCHMENT, 2, "center")
        tracked(dc, (cx, cy + size / 2 + 52), sub, font(FONT_CN, 11 * S),
                (160, 142, 116, 200), 0.5, "center")

    # footer
    tracked(dc, (w / 2, h - 28), "交换成功会消耗双方各自的休息行动；没有帐篷的玩家本次休息处只能行动一次",
            font(FONT_CN, 10 * S), (150, 132, 108, 170), 0.2, "center")

    img = add_noise(img, 3, seed=111)
    img = vignette(img, 0.45)
    return img.resize((w, h), Image.LANCZOS)


def make_icon_sizes_preview():
    w, h = 640, 220
    S = 2
    img = vgrad(w * S, h * S, (16, 13, 10, 255), (7, 6, 5, 255))
    dc = DC(img, S)
    tracked(dc, (40, 38), "OPTION ICON  ·  64 / 96 / 128", font(FONT_EN, 11 * S), MUTED, 3, "left")
    icon = make_option_icon()
    for i, size in enumerate((64, 96, 128)):
        cx = 120 + i * 190
        paste_center(img, icon, (cx, 110), (size, size), scale=S)
        tracked(dc, (cx, 182), f"{size}px", font(FONT_EN, 10 * S), (160, 142, 116, 210), 0.5, "center")
    img = add_noise(img, 3, seed=121)
    return img.resize((w, h), Image.LANCZOS)


def make_asset_sheet_clean():
    w, h = 1600, 1200
    img = draw_rich_background(w, h, 1)
    dc = DC(img, 1)
    tracked(dc, (60, 56), "RELIC TRADE  ·  ART ASSETS v0.1", font(FONT_EN, 12), MUTED, 4, "left")
    shadowed_tracked(dc, (60, 96), "遗物交换 · 美术资产预览", font(FONT_CN_BOLD, 34), GOLD_BRIGHT, 3, "left")
    dc.line([(60, 128), (w - 60, 128)], (120, 84, 50, 100), 1)

    # Row 1: icons / slots / divider
    paste_center(img, make_option_icon(), (150, 270), (200, 200))
    tracked(dc, (150, 398), "option_relic_trade.png", font(FONT_EN, 11), MUTED, 0.5, "center")
    tracked(dc, (150, 416), "256 × 256 · 休息处选项", font(FONT_CN, 10), (150, 132, 108, 200), 0, "center")

    paste_center(img, make_swap_icon(), (400, 270), (190, 190))
    tracked(dc, (400, 398), "icon_swap.png", font(FONT_EN, 11), MUTED, 0.5, "center")
    tracked(dc, (400, 416), "256 × 256 · 交换箭头", font(FONT_CN, 10), (150, 132, 108, 200), 0, "center")

    paste_center(img, make_slot(160, False), (630, 280), (150, 150))
    tracked(dc, (630, 398), "slot_relic.png", font(FONT_EN, 11), MUTED, 0.5, "center")
    tracked(dc, (630, 416), "160 × 160 · 遗物格", font(FONT_CN, 10), (150, 132, 108, 200), 0, "center")

    paste_center(img, make_slot(160, True), (810, 280), (150, 150))
    tracked(dc, (810, 398), "slot_relic_selected.png", font(FONT_EN, 11), MUTED, 0.5, "center")
    tracked(dc, (810, 416), "160 × 160 · 选中态", font(FONT_CN, 10), (150, 132, 108, 200), 0, "center")

    paste_center(img, make_divider((640, 64)), (1210, 260), (560, 56))
    tracked(dc, (1210, 322), "divider.png", font(FONT_EN, 11), MUTED, 0.5, "center")
    tracked(dc, (1210, 340), "640 × 64 · 分隔线", font(FONT_CN, 10), (150, 132, 108, 200), 0, "center")

    # Row 2: buttons / panel / invite mockup
    paste_center(img, make_button((300, 82), "confirm"), (150, 520), (300, 82))
    tracked(dc, (150, 584), "button_confirm.png", font(FONT_EN, 11), MUTED, 0.5, "center")
    tracked(dc, (150, 602), "320 × 88 · 确认", font(FONT_CN, 10), (150, 132, 108, 200), 0, "center")

    paste_center(img, make_button((300, 82), "cancel"), (480, 520), (300, 82))
    tracked(dc, (480, 584), "button_cancel.png", font(FONT_EN, 11), MUTED, 0.5, "center")
    tracked(dc, (480, 602), "320 × 88 · 取消", font(FONT_CN, 10), (150, 132, 108, 200), 0, "center")

    paste_center(img, make_panel_asset(512), (840, 600), (300, 300))
    tracked(dc, (840, 770), "panel_trade_9patch.png", font(FONT_EN, 11), MUTED, 0.5, "center")
    tracked(dc, (840, 788), "512 × 512 · 9-patch 面板", font(FONT_CN, 10), (150, 132, 108, 200), 0, "center")

    invite = make_invite_mockup()
    paste_center(img, invite, (1260, 585), (360, 208))
    tracked(dc, (1260, 708), "invite_popup_mockup.png", font(FONT_EN, 11), MUTED, 0.5, "center")
    tracked(dc, (1260, 726), "900 × 520 · 邀请弹窗", font(FONT_CN, 10), (150, 132, 108, 200), 0, "center")

    # Row 3: relic icon strip / trade mockup
    strip = make_relic_icon_sheet()
    paste_center(img, strip, (390, 870), (620, 78))
    tracked(dc, (390, 930), "relic_icons.png", font(FONT_EN, 11), MUTED, 0.5, "center")
    tracked(dc, (390, 948), "1024 × 128 · 8 个占位遗物图标", font(FONT_CN, 10), (150, 132, 108, 200), 0, "center")

    trade = make_trade_mockup()
    paste_center(img, trade, (1080, 1000), (640, 360))
    tracked(dc, (1080, 1190), "trade_window_mockup.png  ·  1600 × 900", font(FONT_EN, 11), MUTED, 0.5, "center")

    img = add_noise(img, 3, seed=91)
    return img


def main():
    out = {}
    out["option_relic_trade"] = make_option_icon()
    out["icon_swap"] = make_swap_icon()
    out["slot_relic"] = make_slot(160, False)
    out["slot_relic_selected"] = make_slot(160, True)
    out["button_confirm"] = make_button((320, 88), "confirm")
    out["button_cancel"] = make_button((320, 88), "cancel")
    out["panel_trade_9patch"] = make_panel_asset(512)
    out["divider"] = make_divider((640, 64))

    for name, image in out.items():
        path = os.path.join(ROOT, f"{name}.png")
        image.save(path)
        print(f"wrote {path} {image.size}")


if __name__ == "__main__":
    main()
