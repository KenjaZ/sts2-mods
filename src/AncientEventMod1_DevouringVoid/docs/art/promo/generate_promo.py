#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Generate the Devouring Void promo poster / cover (preview only).

Sources:
  - images/bg_devouring_void.png (2K warm pink/orange version)
  - cards/*.png  (in-game captured card faces; see ../promo/README.md)
  - images/relics/*.png (+ *_outline.png)
  - images/packed/map/ancients/ancient_node_devouring_void*.png
  - images/enchantments/devour.png

Outputs (docs/art/promo/):
  promo_devouring_void_3200x1800.png
  cover_devouring_void_1024.png
  cover_devouring_void_512.png
"""
from __future__ import annotations

import io
import json
import math
import random
import re
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter, ImageFont

PROMO_DIR = Path(__file__).resolve().parent
PROJECT = PROMO_DIR.parents[2]
W, H = 3200, 1800

FONT_DIR = Path(r"C:\Windows\Fonts")


def F(name: str, size: int) -> ImageFont.FreeTypeFont:
    return ImageFont.truetype(str(FONT_DIR / name), size)


# ---- fonts -----------------------------------------------------------------
FONT_TITLE_CN = "STZHONGS.TTF"
FONT_TITLE_EN = "georgiab.ttf"
FONT_UI = "bahnschrift.ttf"
FONT_UI_B = "bahnschrift.ttf"
FONT_ZH = "msyh.ttc"
FONT_ZH_B = "msyhbd.ttc"
FONT_EN = "segoeui.ttf"
FONT_EN_B = "segoeuib.ttf"
FONT_EN_IT = "segoeuii.ttf"

CREAM = (247, 233, 210)
CREAM_SOFT = (233, 221, 204)
GOLD = (242, 198, 128)
GOLD_BRIGHT = (255, 222, 166)
BLUE = (136, 208, 255)
PURPLE = (204, 164, 255)
GREEN = (160, 230, 160)
MUTED = (204, 194, 198)
DARK = (14, 11, 24)
VOID = (18, 15, 34)

# ---- data ------------------------------------------------------------------
RELICS = [
    # order: row 1 / row 2 / row 3
    ("accretion_energy", "极聚化能量", "Accretion Energy"),
    ("supergravity_core", "超引力核心", "Supergravity Core"),
    ("blind_seed", "盲目之种", "Blind Seed"),
    ("elder_afterbirth", "旧日胞衣", "Elder Afterbirth"),
    ("aberrant_construct", "异形构造体", "Aberrant Construct"),
    ("maddening_echo", "癫狂回响", "Maddening Echo"),
    ("crawling_umbilical", "诡异脐带", "Crawling Umbilical"),
    ("devouring_tentacle", "噬灭之触", "Devouring Tentacle"),
    ("mystery_debris", "疑团碎屑", "Mystery Debris"),
]

# Poster rows are grouped by theme: Cthulhu / celestial / influence.
POSTER_RELICS = [
    # row 1 — 克苏鲁 / 触须
    ("devouring_tentacle", "噬灭之触", "Devouring Tentacle"),
    ("crawling_umbilical", "诡异脐带", "Crawling Umbilical"),
    ("elder_afterbirth", "旧日胞衣", "Elder Afterbirth"),
    # row 2 — 天体
    ("aberrant_construct", "异形构造体", "Aberrant Construct"),
    ("accretion_energy", "极聚化能量", "Accretion Energy"),
    ("supergravity_core", "超引力核心", "Supergravity Core"),
    # row 3 — 影响
    ("mystery_debris", "疑团碎屑", "Mystery Debris"),
    ("maddening_echo", "癫狂回响", "Maddening Echo"),
    ("blind_seed", "盲目之种", "Blind Seed"),
]


def load_loc():
    def read(lang):
        p = PROJECT / "DevouringVoid" / "localization" / lang / "relics.json"
        return json.loads(p.read_text(encoding="utf-8"))

    return read("zhs"), read("eng")


ZH_LOC, EN_LOC = load_loc()


# ---- small utilities -------------------------------------------------------
def smoothstep(edge0, edge1, x):
    t = max(0.0, min(1.0, (x - edge0) / (edge1 - edge0)))
    return t * t * (3 - 2 * t)


def make_bg(size):
    bg = Image.open(PROJECT / "images" / "bg_devouring_void.png").convert("RGB")
    bg = bg.resize(size, Image.LANCZOS)
    bg = ImageEnhance.Color(bg).enhance(1.06)
    bg = ImageEnhance.Contrast(bg).enhance(1.03)
    return bg


def overlay_gradient(base, alpha_func, color=(5, 4, 12), blur=0):
    """Composite a black/colored vertical gradient (alpha per row) over RGB base."""
    w, h = base.size
    if isinstance(alpha_func, (int, float)):
        alphas = [alpha_func] * h
    else:
        alphas = [alpha_func(y) for y in range(h)]
    layer = Image.new("RGBA", (w, h), color + (0,))
    px = layer.load()
    for y, a in enumerate(alphas):
        a = int(max(0, min(255, a)))
        if a <= 0:
            continue
        for x in range(w):
            px[x, y] = color + (a,)
    # the loop above is slow but only 2 sizes; acceptable for a preview generator
    base.paste(layer, (0, 0), layer)


def vertical_alpha_layer(w, h, alpha_by_y, color=(5, 4, 12)):
    """Fast vertical alpha layer using numpy-free simple row resize."""
    strip = Image.new("RGBA", (1, h))
    for y in range(h):
        a = int(max(0, min(255, alpha_by_y(y))))
        strip.putpixel((0, y), color + (a,))
    return strip.resize((w, h), Image.NEAREST)


def add_rich_text(draw, xy, text, width, font_n, font_h, base_fill, accents, line_h, max_lines=None):
    """Draw BBCode-ish [gold][blue][purple] text with wrapping; return (x, y_end, lines)."""
    x0, y0 = xy
    tag_re = re.compile(r"\[(gold|blue|purple|green)\](.*?)\[/\1\]", re.S)
    segments = []
    pos = 0
    for m in tag_re.finditer(text):
        if m.start() > pos:
            segments.append((text[pos:m.start()], None))
        segments.append((m.group(2), m.group(1)))
        pos = m.end()
    if pos < len(text):
        segments.append((text[pos:], None))

    token_re = re.compile(r"[A-Za-z0-9]+(?:['’\-][A-Za-z0-9]+)*|[ \t]+|.", re.S)
    tokens = []
    for seg, tag in segments:
        font = font_h if tag else font_n
        fill = accents.get(tag, base_fill) if tag else base_fill
        for part in token_re.findall(seg):
            tokens.append((part, font, fill))

    lines = 0
    cur_x = x0
    y = y0
    line_empty = True
    if max_lines is not None:
        max_lines = max_lines
    for tok, font, fill in tokens:
        if tok.isspace():
            w = draw.textlength(tok, font=font)
            if line_empty:
                continue
            if cur_x + w > x0 + width:
                continue
            cur_x += w
            continue
        w = draw.textlength(tok, font=font)
        if not line_empty and cur_x + w > x0 + width:
            lines += 1
            if max_lines is not None and lines >= max_lines:
                return x0, y0 + lines * line_h, lines
            y += line_h
            cur_x = x0
            line_empty = True
        draw.text((cur_x, y), tok, font=font, fill=fill)
        cur_x += w
        line_empty = False
    lines += 1
    return x0, y + line_h, lines


def draw_tracked(draw, x, y, text, font, fill, tracking=0.0, anchor="l"):
    widths = [draw.textlength(ch, font=font) for ch in text]
    total = sum(widths) + tracking * max(0, len(text) - 1)
    if anchor == "c":
        x -= total / 2
    elif anchor == "r":
        x -= total
    cx = x
    for ch, w in zip(text, widths):
        draw.text((cx, y), ch, font=font, fill=fill)
        cx += w + tracking
    return total


def paste_card(base, path, center, target_w, angle=0.0, shadow=True, glow_color=None):
    c = Image.open(path).convert("RGBA")
    scale = target_w / c.width
    c = c.resize((target_w, int(round(c.height * scale))), Image.LANCZOS)
    # Softly feather the dark crop edges into the poster (keeps the card intact).
    if angle:
        c = c.rotate(angle, resample=Image.BICUBIC, expand=True)
    if shadow:
        alpha = c.getchannel("A")
        sh = Image.new("RGBA", c.size, (0, 0, 0, 0))
        sh.putalpha(alpha)
        sh = sh.filter(ImageFilter.GaussianBlur(26))
        sh_layer = Image.new("RGBA", (c.width + 160, c.height + 160), (0, 0, 0, 0))
        sh_layer.paste((5, 3, 10, 205), (80, 92), sh)
        if glow_color:
            gl = Image.new("RGBA", (c.width + 160, c.height + 160), (0, 0, 0, 0))
            gm = Image.new("RGBA", c.size, glow_color + (0,))
            gm.putalpha(alpha)
            gm = gm.filter(ImageFilter.GaussianBlur(38))
            gl.paste(gm, (80, 74), gm)
            # composite shadow + glow
            sh_layer.alpha_composite(gl)
        x = int(center[0] - sh_layer.width / 2)
        y = int(center[1] - sh_layer.height / 2)
        base.alpha_composite(sh_layer, (x, y))
    x = int(center[0] - c.width / 2)
    y = int(center[1] - c.height / 2)
    base.alpha_composite(c, (x, y))
    return (x, y, c.width, c.height)


def relic_icon(name, size):
    icon = Image.open(PROJECT / "images" / "relics" / f"{name}.png").convert("RGBA")
    outline = Image.open(PROJECT / "images" / "relics" / f"{name}_outline.png").convert("RGBA")
    comp = Image.alpha_composite(outline, icon)
    comp = comp.resize((size, size), Image.LANCZOS)
    return comp


def icon_with_halo(base, icon, center, size, halo=(255, 180, 110, 70), shadow=True):
    x = int(center[0] - size / 2)
    y = int(center[1] - size / 2)
    pad = int(size * 0.7)
    halo_img = Image.new("RGBA", (size + pad * 2, size + pad * 2), (0, 0, 0, 0))
    hd = ImageDraw.Draw(halo_img)
    hd.ellipse((pad * 0.65, pad * 0.65, pad * 1.35 + size, pad * 1.35 + size), fill=halo)
    halo_img = halo_img.filter(ImageFilter.GaussianBlur(int(size * 0.16)))
    base.alpha_composite(halo_img, (int(center[0] - halo_img.width / 2), int(center[1] - halo_img.height / 2)))
    if shadow:
        sh = Image.new("RGBA", (size + 40, size + 40), (0, 0, 0, 0))
        sa = icon.getchannel("A").filter(ImageFilter.GaussianBlur(8))
        sh.paste((0, 0, 0, 170), (20, 26), sa)
        base.alpha_composite(sh, (x - 20, y - 20))
    base.alpha_composite(icon, (x, y))


# ---- promo ----------------------------------------------------------------
def build_promo():
    random.seed(7)
    base = Image.new("RGBA", (W, H), (0, 0, 0, 255))
    bg = make_bg((W, H))

    # Blur + darken the lower content area, leave the eye crisp.
    blurred = bg.filter(ImageFilter.GaussianBlur(7))
    mask = Image.new("L", (W, H), 0)
    mp = mask.load()
    for y in range(H):
        t = smoothstep(430, 760, y)
        v = int(255 * t)
        for x in range(W):
            mp[x, y] = v
    bg = Image.composite(blurred, bg, mask)

    # Darkening: slightly at the top, strong in the content area, edges vignetted.
    arr = __import__("numpy").asarray(bg).astype("float32")
    yy = __import__("numpy").linspace(0, 1, H)[:, None]
    xx = __import__("numpy").linspace(0, 1, W)[None, :]
    dark = (
        0.16
        + 0.20 * __import__("numpy").clip((yy - 0.20) / 0.22, 0, 1)
        + 0.22 * __import__("numpy").clip((yy - 0.32) / 0.22, 0, 1)
        + 0.09 * __import__("numpy").clip((yy - 0.80) / 0.20, 0, 1)
    )
    # extra edge vignette
    vign = 0.30 * ((xx - 0.5) * 2) ** 2 + 0.18 * ((yy - 0.5) * 2) ** 2
    dark = __import__("numpy").clip(dark + vign, 0, 0.88)
    arr *= (1 - dark[..., None])
    # warm light in the upper centre (behind the title / eye)
    gx = (xx - 0.5) * 2
    gy = (yy - 0.24) / 0.36
    glow = __import__("numpy").exp(-(gx * gx * 2.8 + gy * gy * 2.4)) * 34
    arr += glow[..., None] * __import__("numpy").array([1.0, 0.68, 0.46], dtype="float32")[None, None, :]
    arr = __import__("numpy").clip(arr, 0, 255).astype("uint8")
    bg = Image.fromarray(arr, "RGB").convert("RGBA")
    base.alpha_composite(bg)

    # dust / small stars
    stars = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sd = ImageDraw.Draw(stars)
    for _ in range(220):
        x = random.randint(0, W - 1)
        y = random.randint(0, 760)
        r = random.choice([1, 1, 1, 2, 2, 3])
        a = random.randint(30, 120)
        col = random.choice([(255, 224, 190), (200, 190, 255), (255, 180, 140)])
        sd.ellipse((x - r, y - r, x + r, y + r), fill=col + (a,))
    base.alpha_composite(stars)

    # ----- content panels (behind cards/tiles) -----
    panel = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    pd = ImageDraw.Draw(panel)
    # soft dark slabs behind left cards & right relic grid (keeps crops blending in)
    pd.rounded_rectangle((46, 572, 1462, 1692), radius=44, fill=(7, 6, 14, 72))
    pd.rounded_rectangle((1476, 572, 3152, 1692), radius=44, fill=(7, 6, 14, 76))
    base.alpha_composite(panel)

    # ----- ornament / map node -----
    orn = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    od = ImageDraw.Draw(orn)
    node_c = (2950, 158)
    for r, a, wd in [(150, 38, 2), (132, 70, 2), (174, 24, 1)]:
        od.ellipse((node_c[0] - r, node_c[1] - r, node_c[0] + r, node_c[1] + r), outline=GOLD + (a,), width=wd)
    # ticks
    for k in range(24):
        ang = math.radians(k * 15)
        r1, r2 = 138, 150 if k % 2 else 160
        od.line(
            (node_c[0] + math.cos(ang) * r1, node_c[1] + math.sin(ang) * r1,
             node_c[0] + math.cos(ang) * r2, node_c[1] + math.sin(ang) * r2),
            fill=GOLD + (100 if k % 2 else 60,), width=2,
        )
    # little orbit dots
    for ang_deg, rr, sz in [(20, 150, 4), (145, 150, 3), (250, 150, 5), (310, 150, 3), (75, 132, 3), (200, 132, 4)]:
        ang = math.radians(ang_deg)
        px, py = node_c[0] + math.cos(ang) * rr, node_c[1] + math.sin(ang) * rr
        od.ellipse((px - sz, py - sz, px + sz, py + sz), fill=GOLD_BRIGHT + (160,))
    base.alpha_composite(orn)

    node_icon = Image.open(PROJECT / "images" / "packed" / "map" / "ancients" / "ancient_node_devouring_void.png").convert("RGBA")
    node_outline = Image.open(PROJECT / "images" / "packed" / "map" / "ancients" / "ancient_node_devouring_void_outline.png").convert("RGBA")
    node = Image.alpha_composite(node_outline, node_icon).resize((182, 182), Image.LANCZOS)
    icon_with_halo(base, node, node_c, 182, halo=(255, 170, 100, 62))

    # ----- cards -----
    cards = PROMO_DIR / "cards"
    # top row
    paste_card(base, cards / "card_deathray_alpha.png", (548, 912), 372, angle=-2.2, glow_color=(255, 120, 80))
    paste_card(base, cards / "card_voidform_enchant_alpha.png", (1000, 910), 372, angle=2.2, glow_color=(160, 130, 255))
    # bottom row : umbilical 0 / +1 / +2
    paste_card(base, cards / "card_umbilical_base_alpha.png", (432, 1420), 310, angle=-3.0, glow_color=(190, 150, 255))
    paste_card(base, cards / "card_umbilical_plus1_alpha.png", (760, 1416), 310, angle=0.0, glow_color=(190, 150, 255))
    paste_card(base, cards / "card_umbilical_plus2_alpha.png", (1088, 1416), 310, angle=3.0, glow_color=(190, 150, 255))

    # ----- relic tiles -----
    tile_w, tile_h, gap = 530, 320, 18
    gx, gy = 1500, 650
    for i, (rid, zh_name, en_name) in enumerate(POSTER_RELICS):
        col, row = i % 3, i // 3
        x = gx + col * (tile_w + gap)
        y = gy + row * (tile_h + gap)
        tile = Image.new("RGBA", (tile_w, tile_h), (0, 0, 0, 0))
        td = ImageDraw.Draw(tile)
        # gradient fill
        for yy in range(tile_h):
            t = yy / tile_h
            c = (
                int(21 - 11 * t),
                int(17 - 9 * t),
                int(34 - 17 * t),
                224,
            )
            td.line((0, yy, tile_w, yy), fill=c)
        mask = Image.new("L", (tile_w, tile_h), 0)
        ImageDraw.Draw(mask).rounded_rectangle((0, 0, tile_w - 1, tile_h - 1), radius=24, fill=255)
        tile.putalpha(ImageChops.multiply(tile.getchannel("A"), mask))
        # border & top highlight
        td = ImageDraw.Draw(tile)
        td.rounded_rectangle((1, 1, tile_w - 2, tile_h - 2), radius=23, outline=GOLD + (64,), width=2)
        td.line((28, 2, tile_w - 28, 2), fill=GOLD_BRIGHT + (58,), width=2)
        td.line((28, tile_h - 3, tile_w - 28, tile_h - 3), fill=(10, 8, 18, 140), width=2)
        base.alpha_composite(tile, (x, y))
        # icon
        ic = relic_icon(rid, 108)
        icon_with_halo(base, ic, (x + 78, y + 80), 108, halo=(255, 176, 108, 56))
        # small index marker
        draw_tracked(ImageDraw.Draw(base), x + tile_w - 26, y + 18, f"{i + 1:02d}", F(FONT_UI, 16), GOLD + (126,), tracking=1.2, anchor="r")

    base_rgb = base.convert("RGB")
    draw = ImageDraw.Draw(base_rgb)

    # ----- title (fancy, layered on RGB via RGBA masks) -----
    title_font = F(FONT_TITLE_CN, 224)
    title_text = "噬灭虚空"
    bbox = title_font.getbbox(title_text)
    tw, th = bbox[2] - bbox[0], bbox[3] - bbox[1]
    cx = W // 2
    top_y = 48
    pad = 110
    m = Image.new("L", (tw + pad * 2, th + pad * 2), 0)
    md = ImageDraw.Draw(m)
    md.text((pad - bbox[0], pad - bbox[1]), title_text, font=title_font, fill=255)

    def composite_mask(mask_img, color, offset=(0, 0), blur=0):
        mk = mask_img.filter(ImageFilter.GaussianBlur(blur)) if blur else mask_img
        layer = Image.new("RGBA", mk.size, color)
        layer.putalpha(mk)
        px = int(cx - mask_img.width / 2 + offset[0])
        py = int(top_y - pad + offset[1])
        base_rgb.paste(layer, (px, py), layer)

    # glow + dark halo + soft drop shadow
    composite_mask(m, (255, 130, 80, 100), offset=(0, 6), blur=28)
    composite_mask(m, (130, 70, 190, 70), offset=(0, 4), blur=44)
    composite_mask(m, (4, 3, 10, 210), offset=(0, 12), blur=10)
    # dark outline
    stroke = Image.new("L", (tw + pad * 2, th + pad * 2), 0)
    sd2 = ImageDraw.Draw(stroke)
    sd2.text((pad - bbox[0], pad - bbox[1]), title_text, font=title_font, fill=255, stroke_width=7, stroke_fill=255)
    composite_mask(stroke, (10, 7, 18, 255), offset=(0, 0), blur=0)
    # gradient fill
    grad = Image.new("RGBA", m.size, (0, 0, 0, 0))
    for yy in range(m.height):
        t = max(0.0, min(1.0, (yy - pad + bbox[1]) / max(1, th)))
        col = (
            int(255 - (255 - 239) * t),
            int(247 - (247 - 184) * t),
            int(226 - (226 - 118) * t),
            255,
        )
        ImageDraw.Draw(grad).line((0, yy, m.width, yy), fill=col)
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    layer.paste(grad, (int(cx - m.width / 2), int(top_y - pad)), m)
    base_rgb.paste(layer, (0, 0), layer)
    title_bottom = top_y + th

    # ----- English title -----
    en_font = F(FONT_TITLE_EN, 50)
    en_text = "DEVOURING VOID"
    en_track = 14.0
    # measure tracked width
    tmpd = ImageDraw.Draw(base_rgb)
    en_w = sum(tmpd.textlength(ch, font=en_font) for ch in en_text) + en_track * (len(en_text) - 1)
    en_x = (W - en_w) / 2
    en_y = title_bottom + 14
    # shadow then gold-cream text
    draw_tracked(tmpd, en_x + 2, en_y + 3, en_text, en_font, (6, 5, 12), tracking=en_track)
    draw_tracked(tmpd, en_x, en_y, en_text, en_font, (250, 222, 178), tracking=en_track)
    # small diamonds around English title
    for sx in (-1, 1):
        lx = W / 2 + sx * (en_w / 2 + 46)
        draw.ellipse((lx - 4, en_y + 28 - 4, lx + 4, en_y + 28 + 4), fill=(242, 198, 128))
        line_x1 = lx + sx * 12
        line_x2 = lx + sx * 100
        draw.line((line_x1, en_y + 28, line_x2, en_y + 28), fill=(242, 198, 128), width=2)

    # ----- top-left eyebrow / top-right node label -----
    def mixed(draw_, cx_or_x, y, parts, anchor="l", shadow_color=None, shadow_offset=(1, 2)):
        """parts: list of (text, font, fill, tracking)."""
        widths = []
        for text, font, fill, tracking in parts:
            wsum = sum(draw_.textlength(ch, font=font) for ch in text) + tracking * max(0, len(text) - 1)
            widths.append(wsum)
        total = sum(widths)
        x = cx_or_x - total / 2 if anchor == "c" else cx_or_x
        if shadow_color:
            sx = x + shadow_offset[0]
            sy = y + shadow_offset[1]
            for (text, font, fill, tracking), wsum in zip(parts, widths):
                draw_tracked(draw_, sx, sy, text, font, shadow_color, tracking=tracking)
                sx += wsum
        for (text, font, fill, tracking), wsum in zip(parts, widths):
            draw_tracked(draw_, x, y, text, font, fill, tracking=tracking)
            x += wsum
        return total

    mixed(
        draw, 92, 58,
        [
            ("SLAY THE SPIRE 2", F(FONT_UI, 24), GOLD, 4.0),
            ("   ·   ", F(FONT_UI, 24), (150, 140, 160), 0.0),
            ("先古事件 MOD 1", F(FONT_ZH, 22), CREAM, 1.0),
        ],
    )
    mixed(
        draw, 92, 98,
        [
            ("ANCIENT EVENT MOD 1", F(FONT_UI, 18), (216, 196, 180), 3.0),
        ],
    )

    # little vertical line under eyebrow
    draw.line((92, 142, 430, 142), fill=(242, 198, 128, 120) if False else (180, 150, 120), width=2)

    # node label
    mixed(draw, node_c[0], 288, [("噬灭虚空", F(FONT_ZH_B, 22), CREAM, 1.0), ("  ·  ", F(FONT_UI, 20), (160, 150, 165), 0), ("ANCIENT MAP NODE", F(FONT_UI, 17), GOLD, 2.6)], anchor="c")
    mixed(
        draw, node_c[0], 320,
        [
            ("先古地图节点", F(FONT_ZH, 16), (196, 180, 190), 0.5),
            ("   ·   ", F(FONT_UI, 14), (160, 150, 165), 0.0),
            ("THE MAP AWAITS", F(FONT_UI, 14), (196, 180, 190), 1.8),
        ],
        anchor="c",
    )

    # ----- section headers -----
    def section_header(x, y, en, zh, right_x=None):
        barw = 6
        draw.rectangle((x, y + 4, x + barw - 1, y + 30), fill=GOLD)
        total = mixed(draw, x + 22, y, [(en, F(FONT_UI, 24), GOLD, 3.0), ("    ", F(FONT_UI, 24), GOLD, 0), (zh, F(FONT_ZH, 22), CREAM_SOFT, 1.0)])
        if right_x:
            draw.line((int(x + 22 + total + 26), y + 19, right_x, y + 19), fill=(242, 198, 128), width=1)
        return x + 22 + total

    section_header(90, 588, "CARDS & ENCHANTMENT", "卡牌 · 附魔", right_x=1452)
    section_header(1500, 588, "ANCIENT RELICS", "先古遗物 · 九件", right_x=3132)

    # ----- card labels -----
    def card_label(cx_, y, num, zh, en, accent=None):
        parts = [
            (num, F(FONT_UI, 19), GOLD, 2.0),
            ("  ·  ", F(FONT_UI, 19), (150, 140, 160), 0.0),
            (zh, F(FONT_ZH_B, 21), CREAM, 0.5),
            ("   ", F(FONT_UI, 18), GOLD, 0),
            (en, F(FONT_UI, 18), GOLD, 2.4),
        ]
        mixed(tmpd, cx_, y, parts, anchor="c", shadow_color=(6, 5, 12), shadow_offset=(1, 2))

    card_label(548, 632, "01", "死光", "DEATH RAY")
    card_label(1000, 632, "02", "噬灭附魔 · 虚空形态", "VOID FORM + DEVOUR")
    card_label(760, 1158, "03", "寄生脐带", "PARASITIC UMBILICAL 0 / +1 / +2")

    # ----- relic texts -----
    def tile_text(i, rid, zh_name, en_name):
        col, row = i % 3, i // 3
        x = gx + col * (tile_w + gap)
        y = gy + row * (tile_h + gap)
        # names
        draw.text((x + 150, y + 20), zh_name, font=F(FONT_ZH_B, 31), fill=CREAM)
        draw.text((x + 151, y + 64), en_name, font=F(FONT_UI, 17), fill=(242, 198, 128))
        # divider
        draw.line((x + 150, y + 94, x + tile_w - 26, y + 94), fill=(242, 198, 128), width=1)
        # Chinese description
        zh = ZH_LOC.get(f"{rid.upper()}.description", "")
        en = EN_LOC.get(f"{rid.upper()}.description", "")
        accents_zh = {"gold": (247, 207, 138), "blue": (141, 214, 255), "purple": (206, 168, 255), "green": (163, 231, 163)}
        accents_en = {"gold": (247, 207, 138), "blue": (141, 214, 255), "purple": (206, 168, 255), "green": (163, 231, 163)}
        _, yend, _ = add_rich_text(
            draw, (x + 26, y + 136), zh, tile_w - 52,
            F(FONT_ZH, 20), F(FONT_ZH_B, 20), (233, 226, 219), accents_zh, 28,
        )
        add_rich_text(
            draw, (x + 26, yend + 8), en, tile_w - 52,
            F(FONT_EN, 15), F(FONT_EN_B, 15), (206, 198, 208), accents_en, 20,
        )

    for i, (rid, zh_name, en_name) in enumerate(POSTER_RELICS):
        tile_text(i, rid, zh_name, en_name)

    # ----- card captions / effect line -----
    # Death Ray micro caption under its label? keep label only; add small keywords overlay at bottom of top cards
    def centered_rich(cx_, y, text, font_n, font_h, base_fill, accents, width, line_h):
        # approximate centered rich text: measure and let add_rich_text draw with left origin
        # measure by drawing to temporary for width is fiddly; here just left-align known blocks.
        pass

    # bottom caption (two centered lines, using manual measure)
    def draw_center_text(text, y, font, fill, tracking=0.0, shadow=True):
        wsum = sum(draw.textlength(ch, font=font) for ch in text) + tracking * max(0, len(text) - 1)
        x = W / 2 - wsum / 2
        if shadow:
            draw_tracked(draw, x + 1, y + 2, text, font, (6, 5, 12), tracking=tracking)
        draw_tracked(draw, x, y, text, font, fill, tracking=tracking)

    # Use left zone center for the umbilical caption.
    def center_zone(cx_, y, text, font, fill, tracking=0.0, shadow=True):
        wsum = sum(tmpd.textlength(ch, font=font) for ch in text) + tracking * max(0, len(text) - 1)
        x = cx_ - wsum / 2
        if shadow:
            draw_tracked(tmpd, x + 1, y + 2, text, font, (6, 5, 12), tracking=tracking)
        draw_tracked(tmpd, x, y, text, font, fill, tracking=tracking)

    center_zone(760, 1662, "回合结束时若仍在手中：失去 3 → 6 → 9 点生命，永久获得 1 点力量，然后升级。", F(FONT_ZH, 21), CREAM_SOFT, 0.5)
    center_zone(760, 1698, "END OF TURN IN HAND: LOSE 3 / 6 / 9 HP · GAIN 1 PERMANENT STRENGTH · UPGRADE", F(FONT_UI, 16), GOLD, 1.8)

    # ----- footer -----
    draw.line((90, 1722, 3110, 1722), fill=(185, 154, 120), width=2)
    # center diamond
    draw.polygon([(1600, 1714), (1608, 1722), (1600, 1730), (1592, 1722)], fill=(242, 198, 128))
    draw.text((92, 1738), "9 件遗物  ·  2 张卡牌  ·  1 种附魔", font=F(FONT_ZH, 19), fill=(230, 208, 170))
    right_t = "9 RELICS  ·  2 CARDS  ·  1 ENCHANTMENT"
    draw.text((3108 - draw.textlength(right_t, font=F(FONT_UI, 19)), 1738), right_t, font=F(FONT_UI, 19), fill=(230, 208, 170))
    center_zone(1600, 1736, "维度之外的低语，正在吞噬你的契约", F(FONT_ZH, 19), (220, 205, 210), 1.0)
    center_zone(1600, 1764, "WHISPERS BEYOND THE VEIL  —  THE VOID IS LISTENING", F(FONT_UI, 15), (214, 186, 150), 2.4)

    return base_rgb


def build_cover():
    random.seed(11)
    S = 1024
    # square crop around the ancient eye / tentacles
    bg = Image.open(PROJECT / "images" / "bg_devouring_void.png").convert("RGB")
    bg = bg.crop((512, 0, 1536, 1024)).resize((S, S), Image.LANCZOS)
    bg = ImageEnhance.Color(bg).enhance(1.06)
    bg = ImageEnhance.Contrast(bg).enhance(1.03)
    # slight lower blur + darkening
    blurred = bg.filter(ImageFilter.GaussianBlur(4))
    mask = Image.new("L", (S, S), 0)
    mp = mask.load()
    for y in range(S):
        v = int(255 * smoothstep(420, 700, y))
        for x in range(S):
            mp[x, y] = v
    bg = Image.composite(blurred, bg, mask)

    arr = __import__("numpy").asarray(bg).astype("float32")
    yy = __import__("numpy").linspace(0, 1, S)[:, None]
    xx = __import__("numpy").linspace(0, 1, S)[None, :]
    dark = (
        0.10
        + 0.28 * __import__("numpy").clip((yy - 0.36) / 0.20, 0, 1)
        + 0.34 * __import__("numpy").clip((yy - 0.52) / 0.20, 0, 1)
        + 0.08 * __import__("numpy").clip((yy - 0.86) / 0.14, 0, 1)
    )
    vign = 0.38 * ((xx - 0.5) * 2) ** 2 + 0.28 * ((yy - 0.5) * 2) ** 2
    dark = __import__("numpy").clip(dark + vign, 0, 0.93)
    arr *= (1 - dark[..., None])
    arr = __import__("numpy").clip(arr, 0, 255).astype("uint8")
    base = Image.fromarray(arr, "RGB").convert("RGBA")

    # dust / stars
    stars = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    sd = ImageDraw.Draw(stars)
    for _ in range(120):
        x = random.randint(0, S - 1)
        y = random.randint(0, 620)
        r = random.choice([1, 1, 1, 2])
        a = random.randint(25, 110)
        sd.ellipse((x - r, y - r, x + r, y + r), fill=(255, 224, 190, a))
    base.alpha_composite(stars)

    # top-right map node sigil
    orn = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    od = ImageDraw.Draw(orn)
    nc = (908, 92)
    for r, a, wd in [(74, 70, 2), (64, 100, 2), (86, 40, 1)]:
        od.ellipse((nc[0] - r, nc[1] - r, nc[0] + r, nc[1] + r), outline=GOLD + (a,), width=wd)
    for k in range(16):
        ang = math.radians(k * 22.5)
        r1, r2 = 68, 74 if k % 2 else 82
        od.line((nc[0] + math.cos(ang) * r1, nc[1] + math.sin(ang) * r1,
                 nc[0] + math.cos(ang) * r2, nc[1] + math.sin(ang) * r2), fill=GOLD + (90,), width=1)
    base.alpha_composite(orn)
    node_icon = Image.open(PROJECT / "images" / "packed" / "map" / "ancients" / "ancient_node_devouring_void.png").convert("RGBA")
    node_outline = Image.open(PROJECT / "images" / "packed" / "map" / "ancients" / "ancient_node_devouring_void_outline.png").convert("RGBA")
    node = Image.alpha_composite(node_outline, node_icon).resize((92, 92), Image.LANCZOS)
    icon_with_halo(base, node, nc, 92, halo=(255, 170, 100, 80))

    # thin inset frame
    frame = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    fd = ImageDraw.Draw(frame)
    fd.rectangle((22, 22, S - 23, S - 23), outline=GOLD + (74,), width=2)
    for (cx0, cy0) in [(22, 22), (S - 23, 22), (22, S - 23), (S - 23, S - 23)]:
        pass
    base.alpha_composite(frame)

    base_rgb = base.convert("RGB")
    draw = ImageDraw.Draw(base_rgb)

    # eyebrow
    def mixed(draw_, cx_or_x, y, parts, anchor="l", shadow_color=None, shadow_offset=(1, 2)):
        widths = []
        for text, font, fill, tracking in parts:
            wsum = sum(draw_.textlength(ch, font=font) for ch in text) + tracking * max(0, len(text) - 1)
            widths.append(wsum)
        total = sum(widths)
        x = cx_or_x - total / 2 if anchor == "c" else cx_or_x
        if shadow_color:
            sx, sy = x + shadow_offset[0], y + shadow_offset[1]
            for (text, font, fill, tracking), wsum in zip(parts, widths):
                draw_tracked(draw_, sx, sy, text, font, shadow_color, tracking=tracking)
                sx += wsum
        for (text, font, fill, tracking), wsum in zip(parts, widths):
            draw_tracked(draw_, x, y, text, font, fill, tracking=tracking)
            x += wsum
        return total

    mixed(
        draw, 44, 42,
        [
            ("SLAY THE SPIRE 2", F(FONT_UI, 18), GOLD, 3.0),
            ("   ·   ", F(FONT_UI, 18), (150, 140, 160), 0.0),
            ("先古事件 MOD 1", F(FONT_ZH, 17), CREAM, 0.5),
        ],
    )
    mixed(draw, 44, 72, [("ANCIENT EVENT MOD 1", F(FONT_UI, 13), (216, 196, 180), 2.4)])

    # title
    title_font = F(FONT_TITLE_CN, 164)
    title_text = "噬灭虚空"
    bbox = title_font.getbbox(title_text)
    tw, th = bbox[2] - bbox[0], bbox[3] - bbox[1]
    cx = S // 2
    top_y = 548
    pad = 80
    m = Image.new("L", (tw + pad * 2, th + pad * 2), 0)
    ImageDraw.Draw(m).text((pad - bbox[0], pad - bbox[1]), title_text, font=title_font, fill=255)

    def comp(mask_img, color, offset=(0, 0), blur=0):
        mk = mask_img.filter(ImageFilter.GaussianBlur(blur)) if blur else mask_img
        layer = Image.new("RGBA", mk.size, color)
        layer.putalpha(mk)
        base_rgb.paste(layer, (int(cx - mask_img.width / 2 + offset[0]), int(top_y - pad + offset[1])), layer)

    comp(m, (255, 130, 80, 100), offset=(0, 4), blur=20)
    comp(m, (130, 70, 190, 70), offset=(0, 3), blur=30)
    comp(m, (4, 3, 10, 215), offset=(0, 8), blur=7)
    stroke = Image.new("L", (tw + pad * 2, th + pad * 2), 0)
    ImageDraw.Draw(stroke).text((pad - bbox[0], pad - bbox[1]), title_text, font=title_font, fill=255, stroke_width=5, stroke_fill=255)
    comp(stroke, (10, 7, 18, 255), blur=0)
    grad = Image.new("RGBA", m.size, (0, 0, 0, 0))
    for yy in range(m.height):
        t = max(0.0, min(1.0, (yy - pad + bbox[1]) / max(1, th)))
        col = (int(255 - 16 * t), int(247 - 63 * t), int(226 - 108 * t), 255)
        ImageDraw.Draw(grad).line((0, yy, m.width, yy), fill=col)
    layer = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    layer.paste(grad, (int(cx - m.width / 2), int(top_y - pad)), m)
    base_rgb.paste(layer, (0, 0), layer)
    title_bottom = top_y + th

    # English title
    en_font = F(FONT_TITLE_EN, 32)
    en_text = "DEVOURING VOID"
    en_track = 7.0
    en_w = sum(draw.textlength(ch, font=en_font) for ch in en_text) + en_track * (len(en_text) - 1)
    en_x = (S - en_w) / 2
    en_y = title_bottom + 12
    draw_tracked(draw, en_x + 1, en_y + 2, en_text, en_font, (6, 5, 12), tracking=en_track)
    draw_tracked(draw, en_x, en_y, en_text, en_font, (250, 222, 178), tracking=en_track)
    for sx in (-1, 1):
        lx = S / 2 + sx * (en_w / 2 + 28)
        draw.ellipse((lx - 2.5, en_y + 18 - 2.5, lx + 2.5, en_y + 18 + 2.5), fill=(242, 198, 128))
        draw.line((lx + sx * 8, en_y + 18, lx + sx * 62, en_y + 18), fill=(242, 198, 128), width=1)

    # taglines / stats
    en_bottom = en_y + 44
    t = "维度之外的低语，正在吞噬你的契约"
    tw2 = draw.textlength(t, font=F(FONT_ZH, 18))
    draw.text(((S - tw2) / 2 + 1, en_bottom + 12), t, font=F(FONT_ZH, 18), fill=(6, 5, 12))
    draw.text(((S - tw2) / 2, en_bottom + 10), t, font=F(FONT_ZH, 18), fill=(226, 210, 210))
    en_t = "WHISPERS BEYOND THE VEIL  —  THE VOID IS LISTENING"
    en_t_font = F(FONT_UI, 11)
    en_t_w = sum(draw.textlength(ch, font=en_t_font) for ch in en_t) + 1.8 * (len(en_t) - 1)
    draw_tracked(draw, (S - en_t_w) / 2 + 1, en_bottom + 42, en_t, en_t_font, (6, 5, 12), tracking=1.8)
    draw_tracked(draw, (S - en_t_w) / 2, en_bottom + 40, en_t, en_t_font, (214, 186, 150), tracking=1.8)

    # stats
    st = "9 遗物  ·  2 卡牌  ·  1 附魔   |   9 RELICS  ·  2 CARDS  ·  1 ENCHANTMENT"
    st_font = F(FONT_UI, 14)
    # mixed CJK/Latin: the CJK glyphs fall back poorly in Bahnschrift, so draw the two halves separately
    st_zh = "9 遗物  ·  2 卡牌  ·  1 附魔"
    st_en = "9 RELICS  ·  2 CARDS  ·  1 ENCHANTMENT"
    w_zh = sum(draw.textlength(ch, font=F(FONT_ZH, 15)) for ch in st_zh)
    w_en = sum(draw.textlength(ch, font=F(FONT_UI, 14)) for ch in st_en) + 2.0 * (len(st_en) - 1)
    sep_w = 26
    total = w_zh + sep_w + w_en
    x0 = (S - total) / 2
    draw.text((x0, en_bottom + 62), st_zh, font=F(FONT_ZH, 15), fill=GOLD)
    draw.line((x0 + w_zh + 13, en_bottom + 66, x0 + w_zh + 13, en_bottom + 82), fill=(180, 150, 120), width=1)
    draw_tracked(draw, x0 + w_zh + sep_w, en_bottom + 64, st_en, F(FONT_UI, 14), GOLD, tracking=2.0)

    # row of 9 relic icons
    icons_y = 924
    icon_size = 44
    gap = 10
    total = len(RELICS) * icon_size + (len(RELICS) - 1) * gap
    x = (S - total) / 2
    for rid, _, _ in RELICS:
        ic = relic_icon(rid, icon_size)
        # soft shadow / halo
        hal = Image.new("RGBA", (icon_size + 24, icon_size + 24), (0, 0, 0, 0))
        ImageDraw.Draw(hal).ellipse((8, 8, 8 + icon_size, 8 + icon_size), fill=(255, 190, 120, 38))
        hal = hal.filter(ImageFilter.GaussianBlur(6))
        base_rgb.paste(hal, (int(x - 12), int(icons_y - icon_size / 2 - 12)), hal)
        base_rgb.paste(ic, (int(x), int(icons_y - icon_size / 2)), ic)
        x += icon_size + gap

    # footer
    draw.line((120, 978, 904, 978), fill=(180, 150, 120), width=1)
    ft = "SLAY THE SPIRE 2   ·   DEVOURING VOID   ·   ANCIENT EVENT MOD 1"
    ft_font = F(FONT_UI, 12)
    ft_w = sum(draw.textlength(ch, font=ft_font) for ch in ft) + 1.8 * (len(ft) - 1)
    draw_tracked(draw, (S - ft_w) / 2, 992, ft, ft_font, (190, 170, 155), tracking=1.8)

    return base_rgb


if __name__ == "__main__":
    out = PROMO_DIR
    promo = build_promo()
    promo.save(out / "promo_devouring_void_3200x1800.png")
    # quick preview
    promo.resize((1600, 900), Image.LANCZOS).save(out / "preview_promo_1600.jpg", quality=92)
    print("promo saved", promo.size)
    cover = build_cover()
    cover.save(out / "cover_devouring_void_1024.png")
    cover.resize((512, 512), Image.LANCZOS).save(out / "cover_devouring_void_512.png")
    print("cover saved", cover.size)
