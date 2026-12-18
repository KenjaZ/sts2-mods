#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Generate the Void Devourer promo posters and cover.

Sources:
  - images/bg_devouring_void.png (2K warm pink/orange version)
  - cards/*.png  (in-game captured card faces; see ../promo/README.md)
  - images/relics/*.png (+ *_outline.png)
  - images/packed/map/ancients/ancient_node_devouring_void*.png
  - images/enchantments/devour.png

Outputs (docs/art/promo/):
  poster_design_a_starfall_3200x1800.png
  poster_design_b_archive_3200x1800.png
  poster_design_c_ritual_3200x1800.png
  poster_design_2_cult_and_ruins_3200x1800.png
  cover_devouring_void_1024.png / cover_devouring_void_512.png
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
NEW_CARDS = PROMO_DIR / "cards" / "20261218"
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


def draw_mixed(draw, cx_or_x, y, parts, anchor="l", shadow_color=None, shadow_offset=(1, 2)):
    """Draw runs with different fonts/colours on one baseline; returns total width."""
    widths = []
    for text, font, fill, tracking in parts:
        widths.append(sum(draw.textlength(ch, font=font) for ch in text) + tracking * max(0, len(text) - 1))
    total = sum(widths)
    x = cx_or_x - total / 2 if anchor == "c" else cx_or_x
    if shadow_color:
        sx = x + shadow_offset[0]
        sy = y + shadow_offset[1]
        for (text, font, fill, tracking), wsum in zip(parts, widths):
            draw_tracked(draw, sx, sy, text, font, shadow_color, tracking=tracking)
            sx += wsum
    for (text, font, fill, tracking), wsum in zip(parts, widths):
        draw_tracked(draw, x, y, text, font, fill, tracking=tracking)
        x += wsum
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
    cards = NEW_CARDS
    # Top row: Death Ray / Mangle + Devour.
    paste_card(base, cards / "card_death_ray.png", (548, 912), 372, angle=-2.2, glow_color=(255, 120, 80))
    paste_card(base, cards / "card_mangle_devour_enchanted.png", (1000, 910), 372, angle=2.2, glow_color=(160, 130, 255))
    # Bottom row: umbilical 0 / +1 / +2.
    paste_card(base, cards / "card_umbilical_parasite.png", (432, 1420), 310, angle=-3.0, glow_color=(190, 150, 255))
    paste_card(base, cards / "card_umbilical_parasite_plus1.png", (760, 1416), 310, angle=0.0, glow_color=(190, 150, 255))
    paste_card(base, cards / "card_umbilical_parasite_plus2.png", (1088, 1416), 310, angle=3.0, glow_color=(190, 150, 255))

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
    title_text = "虚空噬灭"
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
    en_text = "VOID DEVOURER"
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

    # Mod vs. ancient naming: the large title above is the MOD name.
    mixed(
        draw, W / 2, en_y + 76,
        [
            ("先古之民", F(FONT_ZH, 24), (222, 204, 188), 2.0),
            ("   ·   ", F(FONT_UI, 22), (160, 150, 165), 0.0),
            ("噬灭虚空", F(FONT_ZH_B, 28), GOLD_BRIGHT, 1.0),
            ("   ·   ", F(FONT_UI, 22), (160, 150, 165), 0.0),
            ("ANCIENT: DEVOURING VOID", F(FONT_UI, 20), GOLD, 2.6),
        ],
        anchor="c", shadow_color=(6, 5, 12), shadow_offset=(1, 2),
    )

    mixed(
        draw, 92, 58,
        [
            ("SLAY THE SPIRE 2", F(FONT_UI, 24), GOLD, 4.0),
            ("   ·   ", F(FONT_UI, 24), (150, 140, 160), 0.0),
            ("先古事件 MOD", F(FONT_ZH, 22), CREAM, 1.0),
        ],
    )
    mixed(
        draw, 92, 98,
        [
            ("AN ANCIENT EVENT MOD", F(FONT_UI, 18), (216, 196, 180), 3.0),
        ],
    )

    # little vertical line under eyebrow
    draw.line((92, 142, 430, 142), fill=(242, 198, 128, 120) if False else (180, 150, 120), width=2)

    # node label
    mixed(draw, node_c[0], 288, [("先古之民 · 噬灭虚空", F(FONT_ZH_B, 22), CREAM, 1.0), ("  ·  ", F(FONT_UI, 20), (160, 150, 165), 0), ("ANCIENT MAP NODE", F(FONT_UI, 17), GOLD, 2.6)], anchor="c")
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
    card_label(1000, 632, "02", "噬灭附魔 · 凌虐", "MANGLE + DEVOUR")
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
    draw.text((92, 1738), "MOD 虚空噬灭  ·  9 件遗物  ·  2 张卡牌  ·  1 种附魔", font=F(FONT_ZH, 19), fill=(230, 208, 170))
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
    title_text = "虚空噬灭"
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
    en_text = "VOID DEVOURER"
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
    ft = "SLAY THE SPIRE 2   ·   VOID DEVOURER   ·   ANCIENT EVENT MOD 1"
    ft_font = F(FONT_UI, 12)
    ft_w = sum(draw.textlength(ch, font=ft_font) for ch in ft) + 1.8 * (len(ft) - 1)
    draw_tracked(draw, (S - ft_w) / 2, 992, ft, ft_font, (190, 170, 155), tracking=1.8)

    return base_rgb


def build_poster_second():
    """Poster 2: the two Act events, their new cards, and the event relic.

    Intentionally no "phase 1 / phase 2" labels anywhere on the image.
    """
    random.seed(23)
    # Blurred ruins make a distinct backdrop while the event panels stay sharp.
    src = Image.open(PROJECT / "images" / "bg_archaeological_ruins.png").convert("RGB")
    bg = src.resize((W, H), Image.LANCZOS).filter(ImageFilter.GaussianBlur(10))
    bg = ImageEnhance.Brightness(bg).enhance(0.42)
    bg = ImageEnhance.Color(bg).enhance(0.92)
    base = bg.convert("RGBA")

    overlay = Image.new("RGBA", (W, H), (4, 7, 14, 0))
    od = ImageDraw.Draw(overlay)
    for y in range(H):
        t = y / H
        a = int(36 + 115 * min(1.0, max(0.0, (t - 0.25) / 0.65)))
        od.line((0, y, W, y), fill=(3, 5, 12, a))
    base.alpha_composite(overlay)

    stars = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sd = ImageDraw.Draw(stars)
    for _ in range(150):
        x = random.randint(0, W - 1)
        y = random.randint(0, 680)
        r = random.choice([1, 1, 1, 2])
        a = random.randint(20, 90)
        sd.ellipse((x - r, y - r, x + r, y + r), fill=(255, 228, 198, a))
    base.alpha_composite(stars)

    # Node glyph in the upper-right, echoing the original poster.
    node_c = (2980, 150)
    orn = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    nod = ImageDraw.Draw(orn)
    for r, a, wd in [(124, 34, 2), (108, 62, 2), (144, 22, 1)]:
        nod.ellipse((node_c[0] - r, node_c[1] - r, node_c[0] + r, node_c[1] + r), outline=GOLD + (a,), width=wd)
    for k in range(24):
        ang = math.radians(k * 15)
        r1, r2 = 112, 124 if k % 2 else 132
        nod.line((node_c[0] + math.cos(ang) * r1, node_c[1] + math.sin(ang) * r1,
                  node_c[0] + math.cos(ang) * r2, node_c[1] + math.sin(ang) * r2),
                 fill=GOLD + (85,), width=1)
    base.alpha_composite(orn)
    node_icon = Image.open(PROJECT / "images" / "packed" / "map" / "ancients" / "ancient_node_devouring_void.png").convert("RGBA")
    node_outline = Image.open(PROJECT / "images" / "packed" / "map" / "ancients" / "ancient_node_devouring_void_outline.png").convert("RGBA")
    node = Image.alpha_composite(node_outline, node_icon).resize((156, 156), Image.LANCZOS)
    icon_with_halo(base, node, node_c, 156, halo=(255, 170, 100, 62))

    base_rgb = base.convert("RGB")
    title_bottom = _draw_mod_title_center(base_rgb, title_y=28, title_size=184)
    base = base_rgb.convert("RGBA")
    draw = ImageDraw.Draw(base)

    # generic eyebrow
    draw_tracked(draw, 76, 48, "SLAY THE SPIRE 2", F(FONT_UI, 22), GOLD, tracking=3.4)
    draw_tracked(draw, 76, 82, "ANCIENT EVENT MOD", F(FONT_UI, 16), (216, 196, 180), tracking=2.4)
    draw.line((76, 118, 420, 118), fill=(180, 150, 120), width=2)

    sec_y = title_bottom + 10

    def sec_header(x, y, en, zh):
        draw.rectangle((x, y + 5, x + 5, y + 30), fill=GOLD)
        draw_mixed(draw, x + 20, y, [
            (en, F(FONT_UI, 23), GOLD, 3.0),
            ("    ", F(FONT_UI, 23), GOLD, 0.0),
            (zh, F(FONT_ZH, 21), CREAM_SOFT, 1.0),
        ])

    # --- left: two encounter panels ---
    left_x, right_x = 76, 884
    panel_w, panel_h = 760, 428
    panel_y = sec_y + 100
    sec_header(left_x, sec_y, "ENCOUNTERS", "事件")

    def draw_event(x, title_cn, title_en, bg_name, desc_cn, desc_en, act):
        # Label above the panel.
        draw_mixed(draw, x, sec_y + 48, [
            (act, F(FONT_UI, 20), GOLD, 2.8),
            ("   ·   ", F(FONT_UI, 20), (160, 150, 165), 0.0),
            (title_cn, F(FONT_ZH_B, 27), CREAM, 1.0),
            ("   ", F(FONT_ZH, 20), GOLD, 0.0),
            (title_en, F(FONT_UI, 17), GOLD, 2.2),
        ])
        img = Image.open(PROJECT / "images" / bg_name).convert("RGB").resize((panel_w, panel_h), Image.LANCZOS)
        mask = Image.new("L", (panel_w, panel_h), 0)
        ImageDraw.Draw(mask).rounded_rectangle((0, 0, panel_w - 1, panel_h - 1), radius=22, fill=255)
        img_rgba = img.convert("RGBA")
        img_rgba.putalpha(mask)
        # shadow
        sh = Image.new("RGBA", (panel_w + 50, panel_h + 50), (0, 0, 0, 0))
        ImageDraw.Draw(sh).rounded_rectangle((25, 31, 25 + panel_w, 31 + panel_h), radius=25, fill=(0, 0, 0, 150))
        sh = sh.filter(ImageFilter.GaussianBlur(15))
        base.alpha_composite(sh, (x - 25, panel_y - 25))
        base.alpha_composite(img_rgba, (x, panel_y))
        ImageDraw.Draw(base).rounded_rectangle((x, panel_y, x + panel_w - 1, panel_y + panel_h - 1),
                                               radius=22, outline=GOLD + (90,), width=2)
        ytext = panel_y + panel_h + 18
        draw.text((x, ytext), desc_cn, font=F(FONT_ZH, 21), fill=CREAM_SOFT)
        draw.text((x, ytext + 34), desc_en, font=F(FONT_EN, 16), fill=(200, 190, 202))

    draw_event(left_x, "癫狂教徒", "MAD CULTIST", "bg_mad_cultist.png",
               "倾听布道，或夺取未知的印记。",
               "Listen to the sermon — or seize the unknown brand.", "ACT 1")
    draw_event(right_x, "考古遗迹", "ARCHAEOLOGICAL RUINS", "bg_archaeological_ruins.png",
               "阅读手稿，或把手伸入裂缝。",
               "Read the manuscript — or reach into the rift.", "ACT 2")

    # Lower-left statement; large and quiet, no phase labels.
    quote_y = panel_y + panel_h + 120
    draw_mixed(draw, 860, quote_y, [
        ("布道", F(FONT_TITLE_CN, 46), GOLD_BRIGHT, 6.0),
        ("  ·  ", F(FONT_UI, 38), (150, 140, 160), 0),
        ("印记", F(FONT_TITLE_CN, 46), GOLD_BRIGHT, 6.0),
        ("  ·  ", F(FONT_UI, 38), (150, 140, 160), 0),
        ("手稿", F(FONT_TITLE_CN, 46), GOLD_BRIGHT, 6.0),
        ("  ·  ", F(FONT_UI, 38), (150, 140, 160), 0),
        ("裂缝", F(FONT_TITLE_CN, 46), GOLD_BRIGHT, 6.0),
    ], anchor="c", shadow_color=(5, 4, 10), shadow_offset=(2, 3))
    center_quote = "在低语与遗迹之间，你选择带走什么。"
    wq = draw.textlength(center_quote, font=F(FONT_ZH, 24))
    draw.text((860 - wq / 2, quote_y + 76), center_quote, font=F(FONT_ZH, 24), fill=(220, 204, 202))
    en_quote = "BETWEEN WHISPERS AND RUINS, WHAT WILL YOU TAKE?"
    draw_tracked(draw, 860, quote_y + 112, en_quote, F(FONT_UI, 17),
                 (200, 174, 150), tracking=2.0, anchor="c")

    # Event choices below the quote; enough detail for the two encounters without
    # adding any "phase 1 / phase 2" wording.
    sec_header(left_x, quote_y + 170, "CHOICES", "选择")
    choices = [
        ("倾听布道", "失去 6 点生命，随机移除一张牌。", "Listen to the sermon."),
        ("夺取印记", "失去 9 点最大生命，获得一张未知烙印。", "Seize the unknown brand."),
        ("阅读手稿", "选择 2 张牌，费用 -1 并获得虚无。", "Read the manuscript."),
        ("伸入裂缝", "获得诅咒雕像与一张幻象。", "Reach into the rift."),
    ]
    for i, (cn, desc, en) in enumerate(choices):
        col, row = i % 2, i // 2
        x = left_x + col * 790
        y = quote_y + 220 + row * 108
        draw_mixed(draw, x, y, [
            (cn, F(FONT_ZH_B, 22), GOLD_BRIGHT, 0.8),
        ], shadow_color=(5, 4, 10), shadow_offset=(1, 2))
        draw.text((x, y + 34), desc, font=F(FONT_ZH, 18), fill=CREAM_SOFT)
        draw.text((x, y + 64), en, font=F(FONT_EN, 14), fill=(190, 180, 194))

    # --- right: four new cards ---
    cards = NEW_CARDS
    right_col = 1724
    sec_header(right_col, sec_y, "CARDS", "卡牌")
    card_w = 305
    card_gap = 32
    card_centers = [right_col + card_w / 2 + i * (card_w + card_gap) for i in range(4)]
    card_y = sec_y + 292
    card_paths = [
        cards / "card_unknown_brand.png",
        cards / "card_devouring_brand.png",
        cards / "card_devouring_brand_plus.png",
        cards / "card_illusion.png",
    ]
    card_names = [
        ("未知烙印", "UNKNOWN BRAND", "任务牌 · 进入 Act 2 转化"),
        ("吞噬烙印", "DEVOURING BRAND", "事件能力牌"),
        ("吞噬烙印+", "DEVOURING BRAND+", "升级版"),
        ("幻象", "ILLUSION", "诅咒"),
    ]
    for cx, path, (cn, en, sub) in zip(card_centers, card_paths, card_names):
        paste_card(base, path, (cx, card_y), card_w, angle=0.0,
                   glow_color=(190, 150, 255) if "illusion" in path.name else (255, 130, 90))
        draw = ImageDraw.Draw(base)
        draw_mixed(draw, cx, card_y + 210, [
            (cn, F(FONT_ZH_B, 21), CREAM, 0.6),
            ("  ", F(FONT_ZH, 18), GOLD, 0),
        ], anchor="c", shadow_color=(5, 4, 10), shadow_offset=(1, 2))
        draw_tracked(draw, cx, card_y + 242, en, F(FONT_UI, 13), GOLD, 1.5, anchor="c")
        draw.text((cx - draw.textlength(sub, font=F(FONT_ZH, 15)) / 2, card_y + 266),
                  sub, font=F(FONT_ZH, 15), fill=(190, 180, 192))

    # --- lower-right: event relic ---
    relic_y = card_y + 352
    sec_header(right_col, relic_y, "EVENT RELIC", "事件遗物")
    relic = relic_icon("cursed_artifact", 176)
    icon_with_halo(base, relic, (right_col + 118, relic_y + 190), 176, halo=(150, 105, 255, 80))
    draw = ImageDraw.Draw(base)
    zh_title = ZH_LOC.get("CURSED_ARTIFACT.title", "诅咒雕像")
    en_title = EN_LOC.get("CURSED_ARTIFACT.title", "Cursed Statue")
    draw.text((right_col + 236, relic_y + 118), zh_title, font=F(FONT_ZH_B, 38), fill=CREAM)
    draw.text((right_col + 238, relic_y + 170), en_title, font=F(FONT_UI, 20), fill=GOLD)
    desc_zh = ZH_LOC.get("CURSED_ARTIFACT.description", "")
    desc_en = EN_LOC.get("CURSED_ARTIFACT.description", "")
    accents = _accent_colors()
    _, yend, _ = add_rich_text(draw, (right_col + 236, relic_y + 212), desc_zh, 1040,
                               F(FONT_ZH, 21), F(FONT_ZH_B, 21), (233, 226, 219), accents, 29)
    add_rich_text(draw, (right_col + 236, yend + 8), desc_en, 1040,
                  F(FONT_EN, 15), F(FONT_EN_B, 15), (206, 198, 208), accents, 20)

    # A quiet closing line on the lower right; no phase labels.
    qx = right_col + 236
    qy = 1482
    draw.line((qx, qy - 26, qx + 1040, qy - 26), fill=(180, 150, 120), width=1)
    draw.text((qx, qy), "手稿已经翻开，裂缝不会合上。", font=F(FONT_ZH, 28), fill=(226, 208, 200))
    draw_tracked(draw, qx, qy + 48, "THE MANUSCRIPT IS OPEN. THE RIFT WILL NOT CLOSE.",
                 F(FONT_UI, 16), (200, 174, 150), tracking=2.2)

    # footer
    draw.line((76, 1698, 3124, 1698), fill=(185, 154, 120), width=2)
    draw.polygon([(1600, 1690), (1608, 1698), (1600, 1706), (1592, 1698)], fill=GOLD)
    draw.text((78, 1714), "MOD 虚空噬灭  ·  事件  ·  卡牌  ·  事件遗物", font=F(FONT_ZH, 19), fill=(230, 208, 170))
    right_t = "EVENTS  ·  CARDS  ·  EVENT RELIC"
    draw.text((3122 - draw.textlength(right_t, font=F(FONT_UI, 18)), 1714), right_t, font=F(FONT_UI, 18), fill=(230, 208, 170))
    draw_tracked(draw, 1600, 1714, "维度之外的低语，正在吞噬你的契约", F(FONT_ZH, 18),
                 (220, 205, 210), 1.0, anchor="c")

    return base.convert("RGB")


def _accent_colors():
    return {
        "gold": (247, 207, 138),
        "blue": (141, 214, 255),
        "purple": (206, 168, 255),
        "green": (163, 231, 163),
    }


def _draw_mod_title_center(base_rgb, title_y=48, title_size=224):
    """Centered mod title + ancient name; shared by design C."""
    draw = ImageDraw.Draw(base_rgb)
    title_font = F(FONT_TITLE_CN, title_size)
    title_text = "虚空噬灭"
    bbox = title_font.getbbox(title_text)
    tw, th = bbox[2] - bbox[0], bbox[3] - bbox[1]
    x = (W - tw) // 2
    for off, col in [((0, 14), (6, 4, 11)), ((0, 5), (140, 76, 190)), ((0, 0), (250, 225, 190))]:
        draw.text((x - bbox[0] + off[0], title_y - bbox[1] + off[1]), title_text, font=title_font, fill=col)
    en_font = F(FONT_TITLE_EN, 48)
    en_text = "VOID DEVOURER"
    en_track = 13.0
    en_w = sum(draw.textlength(ch, font=en_font) for ch in en_text) + en_track * (len(en_text) - 1)
    ex = (W - en_w) / 2
    draw_tracked(draw, ex + 2, title_y + th + 21, en_text, en_font, (6, 5, 12), tracking=en_track)
    draw_tracked(draw, ex, title_y + th + 18, en_text, en_font, (250, 222, 178), tracking=en_track)
    draw_mixed(draw, W / 2, title_y + th + 92, [
        ("先古之民", F(FONT_ZH, 25), (224, 207, 190), 2.0),
        ("   ·   ", F(FONT_UI, 22), (160, 150, 165), 0.0),
        ("噬灭虚空", F(FONT_ZH_B, 30), GOLD_BRIGHT, 1.0),
        ("   ·   ", F(FONT_UI, 22), (160, 150, 165), 0.0),
        ("ANCIENT: DEVOURING VOID", F(FONT_UI, 20), GOLD, 2.8),
    ], anchor="c", shadow_color=(6, 5, 12), shadow_offset=(1, 2))
    return title_y + th + 130


def _paste_relic_icon(base, rid, center, size=78):
    ic = relic_icon(rid, size)
    x = int(center[0] - size / 2)
    y = int(center[1] - size / 2)
    base.alpha_composite(ic, (x, y))


def _draw_relic_text(base, draw, x, y, w, rid, zh_name, en_name, zh_size=19, en_size=13, line_h=25, en_h=18):
    draw.text((x, y), zh_name, font=F(FONT_ZH_B, 27), fill=CREAM)
    draw.text((x + 1, y + 37), en_name, font=F(FONT_UI, 16), fill=GOLD)
    draw.line((x, y + 63, x + w, y + 63), fill=(242, 198, 128, 150), width=1)
    zh = ZH_LOC.get(f"{rid.upper()}.description", "")
    en = EN_LOC.get(f"{rid.upper()}.description", "")
    accents = _accent_colors()
    _, yend, _ = add_rich_text(
        draw, (x, y + 75), zh, w, F(FONT_ZH, zh_size), F(FONT_ZH_B, zh_size),
        (233, 226, 219), accents, line_h,
    )
    add_rich_text(
        draw, (x, yend + 4), en, w, F(FONT_EN, en_size), F(FONT_EN_B, en_size),
        (198, 194, 204), accents, en_h,
    )


def build_poster_b():
    """Design B — Archive: title left, cards right, 3×3 relic archive below, cool teal light."""
    random.seed(23)
    bg = make_bg((W, H)).transpose(Image.FLIP_LEFT_RIGHT)
    bg = ImageEnhance.Color(bg).enhance(0.62)
    arr = __import__("numpy").asarray(bg).astype("float32")
    yy = __import__("numpy").linspace(0, 1, H)[:, None]
    xx = __import__("numpy").linspace(0, 1, W)[None, :]
    dark = 0.22 + 0.22 * __import__("numpy").clip((yy - 0.18) / 0.30, 0, 1) + 0.30 * __import__("numpy").clip((yy - 0.52) / 0.28, 0, 1)
    dark = __import__("numpy").clip(dark + 0.20 * ((xx - 0.5) * 2) ** 2, 0, 0.88)
    arr *= (1 - dark[..., None])
    arr[..., 1] *= 1.04
    arr[..., 2] *= 1.10
    arr = __import__("numpy").clip(arr, 0, 255)
    base = Image.fromarray(arr.astype("uint8"), "RGB").convert("RGBA")

    # Soft archive band at the bottom.
    panel = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    pd = ImageDraw.Draw(panel)
    pd.rounded_rectangle((64, 988, 3136, 1715), radius=36, fill=(6, 12, 20, 186))
    pd.rounded_rectangle((64, 988, 3136, 1715), radius=36, outline=(148, 224, 220, 44), width=2)
    base.alpha_composite(panel)

    # Top-right map node.
    node_c = (2940, 166)
    node_icon = Image.open(PROJECT / "images" / "packed" / "map" / "ancients" / "ancient_node_devouring_void.png").convert("RGBA")
    node_outline = Image.open(PROJECT / "images" / "packed" / "map" / "ancients" / "ancient_node_devouring_void_outline.png").convert("RGBA")
    node = Image.alpha_composite(node_outline, node_icon).resize((158, 158), Image.LANCZOS)
    base.alpha_composite(node, (node_c[0] - 79, node_c[1] - 79))

    # Cards: top row right of the title block.
    cards = PROMO_DIR / "cards"
    paste_card(base, cards / "card_deathray_deck_alpha.png", (1210, 790), 286, angle=-3.2, glow_color=(255, 120, 80))
    paste_card(base, cards / "card_mangle_deck_alpha.png", (1560, 774), 286, angle=-1.4, glow_color=(160, 130, 255))
    paste_card(base, cards / "card_umbilical_base_alpha.png", (1910, 768), 286, angle=0.0, glow_color=(190, 150, 255))
    paste_card(base, cards / "card_umbilical_plus1_alpha.png", (2260, 774), 286, angle=1.2, glow_color=(190, 150, 255))
    paste_card(base, cards / "card_umbilical_plus2_alpha.png", (2610, 790), 286, angle=2.8, glow_color=(190, 150, 255))

    rgb = base.convert("RGB")
    draw = ImageDraw.Draw(rgb)
    # Left title block.
    draw_tracked(draw, 88, 58, "SLAY THE SPIRE 2", F(FONT_UI, 24), GOLD, tracking=4.0)
    draw_tracked(draw, 88, 94, "AN ANCIENT EVENT MOD", F(FONT_UI, 18), (192, 216, 218), tracking=3.0)
    draw.line((88, 134, 880, 134), fill=(148, 224, 220), width=2)
    draw.text((82, 158), "虚空噬灭", font=F(FONT_TITLE_CN, 170), fill=(8, 8, 14), stroke_width=5, stroke_fill=(8, 8, 14))
    draw.text((80, 154), "虚空噬灭", font=F(FONT_TITLE_CN, 170), fill=(246, 236, 216))
    draw_tracked(draw, 90, 354, "VOID DEVOURER", F(FONT_TITLE_EN, 43), (248, 225, 185), tracking=10.0)
    draw_mixed(draw, 90, 438, [
        ("先古之民", F(FONT_ZH, 24), (202, 216, 218), 2.0),
        ("   ·   ", F(FONT_UI, 22), (130, 145, 155), 0.0),
        ("噬灭虚空", F(FONT_ZH_B, 30), (255, 225, 160), 1.0),
        ("   ·   ", F(FONT_UI, 22), (130, 145, 155), 0.0),
        ("ANCIENT: DEVOURING VOID", F(FONT_UI, 19), (160, 224, 220), 2.5),
    ], shadow_color=(6, 5, 12), shadow_offset=(1, 2))
    draw.text((88, 506), "MOD 虚空噬灭  /  ANCIENT EVENT MOD", font=F(FONT_UI, 17), fill=(154, 178, 184))
    draw_mixed(draw, node_c[0], 270, [
        ("先古之民 · 噬灭虚空", F(FONT_ZH_B, 20), CREAM, 1.0),
        ("  ·  ", F(FONT_UI, 18), (160, 150, 165), 0),
        ("ANCIENT MAP NODE", F(FONT_UI, 15), GOLD, 2.4),
    ], anchor="c", shadow_color=(6, 5, 12), shadow_offset=(1, 2))

    # Card labels above cards.
    labels = [
        (1210, "01", "死光", "DEATH RAY"),
        (1560, "02", "噬灭附魔 · 凌虐", "MANGLE + DEVOUR"),
        (1910, "03", "寄生脐带", "0 / +1 / +2"),
    ]
    for cx, num, zh, en in labels:
        draw_mixed(draw, cx, 536, [(num + "  ·  ", F(FONT_UI, 17), (160, 224, 220), 1.0),
                                   (zh, F(FONT_ZH_B, 19), CREAM, 0.5),
                                   ("   " + en, F(FONT_UI, 15), (240, 205, 150), 2.0)],
                   anchor="c", shadow_color=(6, 5, 12), shadow_offset=(1, 2))

    # Archive header and 3×3 relic rows.
    draw.rectangle((96, 1020, 102, 1052), fill=(160, 228, 222))
    draw_mixed(draw, 118, 1018, [
        ("ANCIENT RELICS", F(FONT_UI, 25), (160, 228, 222), 3.0),
        ("    先古遗物 · 九件", F(FONT_ZH, 22), CREAM_SOFT, 1.0),
    ])
    col_w = 984
    row_h = 208
    gx, gy = 96, 1070
    # Composite icons first, then draw the archive text on top.
    base = rgb.convert("RGBA")
    for i, (rid, zh_name, en_name) in enumerate(POSTER_RELICS):
        col, row = i % 3, i // 3
        x = gx + col * (col_w + 32)
        y = gy + row * row_h
        _paste_relic_icon(base, rid, (x + 54, y + 65), 74)
    rgb = base.convert("RGB")
    draw = ImageDraw.Draw(rgb)
    for i, (rid, zh_name, en_name) in enumerate(POSTER_RELICS):
        col, row = i % 3, i // 3
        x = gx + col * (col_w + 32) + 108
        y = gy + row * row_h
        _draw_relic_text(rgb, draw, x, y, col_w - 138, rid, zh_name, en_name, 18, 13, 24, 17)

    # Footer.
    draw.line((90, 1730, 3110, 1730), fill=(97, 160, 164), width=1)
    draw.text((92, 1744), "MOD 虚空噬灭  ·  先古之民 噬灭虚空  ·  9 件遗物 / 2 张卡牌 / 1 种附魔", font=F(FONT_ZH, 18), fill=(210, 226, 226))
    right = "9 RELICS  ·  2 CARDS  ·  1 ENCHANTMENT"
    draw.text((3108 - draw.textlength(right, font=F(FONT_UI, 18)), 1744), right, font=F(FONT_UI, 18), fill=(210, 226, 226))
    return rgb


def build_poster_c():
    """Design C — Ritual: centered title, five cards fanned in the middle, wide relic band below."""
    random.seed(31)
    bg = make_bg((W, H))
    bg = ImageEnhance.Color(bg).enhance(0.86)
    arr = __import__("numpy").asarray(bg).astype("float32")
    yy = __import__("numpy").linspace(0, 1, H)[:, None]
    xx = __import__("numpy").linspace(0, 1, W)[None, :]
    dark = 0.18 + 0.20 * __import__("numpy").clip((yy - 0.16) / 0.24, 0, 1) + 0.34 * __import__("numpy").clip((yy - 0.48) / 0.24, 0, 1)
    dark = __import__("numpy").clip(dark + 0.24 * ((xx - 0.5) * 2) ** 2, 0, 0.90)
    arr *= (1 - dark[..., None])
    arr[..., 0] *= 1.08
    arr[..., 1] *= 0.90
    arr = __import__("numpy").clip(arr, 0, 255)
    base = Image.fromarray(arr.astype("uint8"), "RGB").convert("RGBA")

    # Deep red bottom panel for the relic band.
    panel = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    pd = ImageDraw.Draw(panel)
    pd.rounded_rectangle((64, 1112, 3136, 1718), radius=34, fill=(17, 6, 12, 190))
    pd.rounded_rectangle((64, 1112, 3136, 1718), radius=34, outline=(238, 176, 108, 50), width=2)
    base.alpha_composite(panel)

    cards = PROMO_DIR / "cards"
    paste_card(base, cards / "card_deathray_deck_alpha.png", (720, 800), 314, angle=-4.0, glow_color=(255, 100, 70))
    paste_card(base, cards / "card_mangle_deck_alpha.png", (1164, 780), 314, angle=-2.0, glow_color=(170, 120, 255))
    paste_card(base, cards / "card_umbilical_base_alpha.png", (1608, 774), 314, angle=0.0, glow_color=(200, 140, 255))
    paste_card(base, cards / "card_umbilical_plus1_alpha.png", (2052, 780), 314, angle=2.0, glow_color=(200, 140, 255))
    paste_card(base, cards / "card_umbilical_plus2_alpha.png", (2496, 800), 314, angle=4.0, glow_color=(200, 140, 255))

    rgb = base.convert("RGB")
    draw = ImageDraw.Draw(rgb)
    title_bottom = _draw_mod_title_center(rgb, 46, 224)
    draw = ImageDraw.Draw(rgb)
    # Eyebrow and node.
    draw_mixed(draw, 90, 58, [
        ("SLAY THE SPIRE 2", F(FONT_UI, 24), (242, 206, 150), 4.0),
        ("   ·   ", F(FONT_UI, 24), (150, 130, 140), 0.0),
        ("先古事件 MOD", F(FONT_ZH, 22), CREAM, 1.0),
    ])
    draw_mixed(draw, 90, 98, [("AN ANCIENT EVENT MOD", F(FONT_UI, 18), (216, 188, 170), 3.0)])
    draw.line((90, 142, 430, 142), fill=(180, 140, 110), width=2)
    node_c = (2950, 150)
    node_icon = Image.open(PROJECT / "images" / "packed" / "map" / "ancients" / "ancient_node_devouring_void.png").convert("RGBA")
    node_outline = Image.open(PROJECT / "images" / "packed" / "map" / "ancients" / "ancient_node_devouring_void_outline.png").convert("RGBA")
    node = Image.alpha_composite(node_outline, node_icon).resize((166, 166), Image.LANCZOS)
    base = rgb.convert("RGBA")
    base.alpha_composite(node, (node_c[0] - 83, node_c[1] - 83))
    rgb = base.convert("RGB")
    draw = ImageDraw.Draw(rgb)
    draw_mixed(draw, node_c[0], 278, [
        ("先古之民 · 噬灭虚空", F(FONT_ZH_B, 21), CREAM, 1.0),
        ("  ·  ", F(FONT_UI, 19), (170, 145, 150), 0),
        ("ANCIENT MAP NODE", F(FONT_UI, 16), GOLD, 2.5),
    ], anchor="c", shadow_color=(6, 5, 12), shadow_offset=(1, 2))

    # Section headers.
    def sec(x, y, en, zh, right_x=None):
        draw.rectangle((x, y + 4, x + 5, y + 30), fill=GOLD)
        total = draw_mixed(draw, x + 20, y, [
            (en, F(FONT_UI, 24), GOLD, 3.0),
            ("    " + zh, F(FONT_ZH, 22), CREAM_SOFT, 1.0),
        ])
        if right_x:
            draw.line((int(x + 20 + total + 24), y + 19, right_x, y + 19), fill=(242, 198, 128), width=1)

    sec(84, 488, "CARDS & ENCHANTMENT", "卡牌 · 附魔", right_x=1510)
    for cx, num, zh, en in [
        (720, "01", "死光", "DEATH RAY"),
        (1164, "02", "噬灭附魔 · 凌虐", "MANGLE + DEVOUR"),
        (1608, "03", "寄生脐带", "0 / +1 / +2"),
    ]:
        draw_mixed(draw, cx, 526, [(num + "  ·  ", F(FONT_UI, 18), GOLD, 1.5),
                                   (zh, F(FONT_ZH_B, 20), CREAM, 0.5),
                                   ("   " + en, F(FONT_UI, 16), (242, 206, 150), 2.0)],
                   anchor="c", shadow_color=(6, 5, 12), shadow_offset=(1, 2))

    sec(84, 1136, "ANCIENT RELICS", "先古遗物 · 九件", right_x=3116)

    # Wide 3×3 archive band.
    col_w = 988
    row_h = 172
    gx, gy = 84, 1188
    base = rgb.convert("RGBA")
    for i, (rid, zh_name, en_name) in enumerate(POSTER_RELICS):
        col, row = i % 3, i // 3
        x = gx + col * (col_w + 24)
        y = gy + row * row_h
        _paste_relic_icon(base, rid, (x + 46, y + 62), 68)
    rgb = base.convert("RGB")
    draw = ImageDraw.Draw(rgb)
    for i, (rid, zh_name, en_name) in enumerate(POSTER_RELICS):
        col, row = i % 3, i // 3
        x = gx + col * (col_w + 24) + 96
        y = gy + row * row_h
        _draw_relic_text(rgb, draw, x, y, col_w - 124, rid, zh_name, en_name, 18, 13, 24, 17)

    draw.line((90, 1730, 3110, 1730), fill=(190, 145, 115), width=1)
    draw.text((92, 1744), "MOD 虚空噬灭  ·  先古之民 噬灭虚空  ·  9 件遗物 / 2 张卡牌 / 1 种附魔", font=F(FONT_ZH, 18), fill=(230, 208, 170))
    right = "9 RELICS  ·  2 CARDS  ·  1 ENCHANTMENT"
    draw.text((3108 - draw.textlength(right, font=F(FONT_UI, 18)), 1744), right, font=F(FONT_UI, 18), fill=(230, 208, 170))
    return rgb


if __name__ == "__main__":
    out = PROMO_DIR
    posters = [
        ("poster_design_a_starfall", build_promo),
        ("poster_design_b_archive", build_poster_b),
        ("poster_design_c_ritual", build_poster_c),
        ("poster_design_2_cult_and_ruins", build_poster_second),
    ]
    for name, builder in posters:
        poster = builder()
        poster.save(out / f"{name}_3200x1800.png")
        poster.resize((1600, 900), Image.LANCZOS).save(out / f"preview_{name}_1600.jpg", quality=92)
        print(name, poster.size)

    cover = build_cover()
    cover.save(out / "cover_devouring_void_1024.png")
    cover.resize((512, 512), Image.LANCZOS).save(out / "cover_devouring_void_512.png")
    print("cover", cover.size)
