"""生成「先古事件mod1 虚空噬灭」策划图。

输出：docs/art/design_sheet_devouring_void.png
不入 pck（docs/ 有 .gdignore）。

字体从系统字体目录解析（不写死用户名路径）。
"""

from __future__ import annotations

import math
import os
import random
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

W = 1600
MARGIN = 72
GAP = 22

COL_BG_TOP = (11, 7, 19)
COL_BG_BOT = (18, 9, 32)
COL_TEXT = (233, 231, 242)
COL_MUTED = (158, 152, 186)
COL_DIM = (108, 102, 138)
COL_LINE = (58, 48, 92)
COL_CARD_BG = (26, 20, 48)

ACCENT_TENTACLE = (178, 59, 214)
ACCENT_COSMIC = (53, 199, 232)
ACCENT_INFLUENCE = (232, 163, 61)
ACCENT_EXTRA = (150, 140, 210)


# ---------------------------------------------------------------- 字体

def _font_candidates(bold: bool) -> list[Path]:
    win = Path(os.environ.get("WINDIR", "C:/Windows")) / "Fonts"
    names = ["msyhbd.ttc", "msyh.ttc"] if bold else ["msyh.ttc", "msyhbd.ttc"]
    names += ["simhei.ttf", "Dengb.ttf", "msjhbd.ttc"]
    return [win / n for n in names]


_cache: dict[tuple[int, bool], ImageFont.FreeTypeFont] = {}


def load_font(size: int, bold: bool = False) -> ImageFont.FreeTypeFont:
    key = (size, bold)
    if key in _cache:
        return _cache[key]
    last: Exception | None = None
    for path in _font_candidates(bold):
        if not path.exists():
            continue
        try:
            font = ImageFont.truetype(str(path), size, index=0)
            _cache[key] = font
            return font
        except OSError as exc:  # pragma: no cover
            last = exc
    raise SystemExit(f"找不到可用的中文字体: {last}")


# ---------------------------------------------------------------- 文本

_NO_LEADING = set("），。、；：！？》：」』】…%")  # 中文避头点


def _fix_leading_punct(lines: list[str]) -> list[str]:
    """把行首的标点挪回上一行末尾，避免"）。"单独成行。"""
    i = 1
    while i < len(lines):
        moved = ""
        while lines[i] and lines[i][0] in _NO_LEADING:
            moved += lines[i][0]
            lines[i] = lines[i][1:]
        if moved:
            lines[i - 1] += moved
            if not lines[i]:
                lines.pop(i)
                continue
        i += 1
    return lines


def wrap(text: str, font: ImageFont.FreeTypeFont, max_w: float) -> list[str]:
    lines: list[str] = []
    for raw in text.split("\n"):
        if raw == "":
            lines.append("")
            continue
        cur = ""
        for ch in raw:
            trial = cur + ch
            if font.getlength(trial) > max_w and cur:
                lines.append(cur)
                cur = ch
            else:
                cur = trial
        lines.append(cur)
    return _fix_leading_punct(lines)


def text_block_height(text: str, font: ImageFont.FreeTypeFont, max_w: float, lh: float) -> float:
    return len(wrap(text, font, max_w)) * lh


def draw_text_block(
    draw: ImageDraw.ImageDraw,
    xy: tuple[float, float],
    text: str,
    font: ImageFont.FreeTypeFont,
    fill,
    max_w: float,
    lh: float,
) -> None:
    x, y = xy
    for line in wrap(text, font, max_w):
        draw.text((x, y), line, font=font, fill=fill)
        y += lh


# ---------------------------------------------------------------- 背景

def make_background(height: int) -> Image.Image:
    strip = Image.new("RGB", (1, height))
    sp = strip.load()
    for y in range(height):
        t = y / max(1, height - 1)
        sp[0, y] = (
            int(COL_BG_TOP[0] + (COL_BG_BOT[0] - COL_BG_TOP[0]) * t),
            int(COL_BG_TOP[1] + (COL_BG_BOT[1] - COL_BG_TOP[1]) * t),
            int(COL_BG_TOP[2] + (COL_BG_BOT[2] - COL_BG_TOP[2]) * t),
        )
    img = strip.resize((W, height), Image.BILINEAR).convert("RGBA")

    # 星尘
    stars = Image.new("RGBA", (W, height), (0, 0, 0, 0))
    sd = ImageDraw.Draw(stars)
    rng = random.Random(20261214)
    for _ in range(380):
        x = rng.uniform(0, W)
        y = rng.uniform(0, height)
        r = rng.choice([0.6, 0.9, 1.2, 1.6])
        a = rng.randint(16, 78)
        sd.ellipse([x - r, y - r, x + r, y + r], fill=(200, 190, 255, a))

    # 右上黑洞光环
    cx, cy = W - 200, 250
    rings = Image.new("RGBA", (W, height), (0, 0, 0, 0))
    rd = ImageDraw.Draw(rings)
    for i in range(10):
        rr = 220 - i * 17
        rd.ellipse(
            [cx - rr, cy - rr * 0.62, cx + rr, cy + rr * 0.62],
            outline=(150, 110, 240, 8 + i * 3),
            width=2,
        )
    halo = Image.new("RGBA", (W, height), (0, 0, 0, 0))
    hd = ImageDraw.Draw(halo)
    hd.ellipse([cx - 200, cy - 130, cx + 200, cy + 130], fill=(90, 40, 170, 30))
    halo = halo.filter(ImageFilter.GaussianBlur(50))

    # 左上隐约触须
    ten = Image.new("RGBA", (W, height), (0, 0, 0, 0))
    td = ImageDraw.Draw(ten)
    for k in range(4):
        base_y = 140 + k * 118
        pts = []
        for step in range(64):
            t = step / 63
            pts.append((
                -70 + t * 600,
                base_y + math.sin(t * 3.1 + k) * (50 + 16 * k) + t * 46,
            ))
        for i in range(len(pts) - 1):
            width = int(15 - i * 0.17)
            if width < 1:
                break
            td.line([pts[i], pts[i + 1]], fill=(150, 60, 190, 15), width=width)
    ten = ten.filter(ImageFilter.GaussianBlur(9))

    for layer in (halo, ten, rings, stars):
        img = Image.alpha_composite(img, layer)
    return img


# ---------------------------------------------------------------- 组件

def section_header(draw, y: float, cn: str, en: str, note: str, color) -> float:
    draw.rounded_rectangle([MARGIN, y + 4, MARGIN + 6, y + 44], radius=3, fill=color)
    f_cn, f_en, f_note = load_font(31, bold=True), load_font(14), load_font(14)
    draw.text((MARGIN + 22, y), cn, font=f_cn, fill=COL_TEXT)
    x = MARGIN + 22 + f_cn.getlength(cn) + 16
    draw.text((x, y + 12), en, font=f_en, fill=color)
    x += f_en.getlength(en) + 16
    draw.text((x, y + 12), note, font=f_note, fill=COL_DIM)
    return y + 58


def card_height(effect: str, w: float) -> float:
    pad = 20
    inner = w - pad * 2
    head = pad + 33 + 20 + 14          # 名称 + 英文 + 分隔
    body = text_block_height(effect, load_font(16), inner, 23)
    return head + body + pad


def draw_card(
    img: Image.Image, x: float, y: float, w: float, h: float,
    name: str, en: str, effect: str, color, icon_kind: int,
) -> None:
    draw = ImageDraw.Draw(img, "RGBA")
    f_name, f_en, f_body = load_font(25, bold=True), load_font(13), load_font(16)
    pad = 20
    inner = w - pad * 2

    draw.rounded_rectangle(
        [x, y, x + w, y + h], radius=12, fill=(*COL_CARD_BG, 228),
        outline=(*color, 92), width=1,
    )
    draw.rounded_rectangle([x, y + 12, x + 4, y + h - 12], radius=2, fill=(*color, 205))

    # 右上占位图标
    isz = 32
    ix, iy = x + w - pad - isz, y + pad
    draw.rounded_rectangle([ix, iy, ix + isz, iy + isz], radius=8, outline=(*color, 115))
    ccx, ccy = ix + isz / 2, iy + isz / 2
    if icon_kind == 0:            # 触须：三点
        for k in range(3):
            ox, oy = -8 + k * 7, -2 + (k % 2) * 6
            draw.ellipse([ccx + ox - 2, ccy + oy - 2, ccx + ox + 2, ccy + oy + 2],
                         fill=(*color, 200))
    elif icon_kind == 1:          # 天体：环 + 核
        draw.ellipse([ccx - 9, ccy - 9, ccx + 9, ccy + 9], outline=(*color, 200), width=2)
        draw.ellipse([ccx - 3, ccy - 3, ccx + 3, ccy + 3], fill=(*color, 200))
    else:                          # 影响：波纹
        for k in range(3):
            r = 4 + k * 4
            draw.ellipse([ccx - r, ccy - r, ccx + r, ccy + r],
                         outline=(*color, 160 - k * 40), width=1)

    tx, ty = x + pad, y + pad
    draw.text((tx, ty), name, font=f_name, fill=COL_TEXT)
    draw.text((tx, ty + 33), en, font=f_en, fill=color)
    line_y = ty + 33 + 24
    draw.line([x + pad, line_y, x + w - pad, line_y], fill=(*COL_LINE, 200))
    draw_text_block(draw, (tx, line_y + 12), effect, f_body, COL_MUTED, inner, 23)


def section_cards(img, y: float, items: list[dict], color, per_row: int = 3) -> float:
    w = (W - MARGIN * 2 - GAP * (per_row - 1)) / per_row
    for i in range(0, len(items), per_row):
        row = items[i:i + per_row]
        h = max(card_height(it["effect"], w) for it in row)
        for j, it in enumerate(row):
            draw_card(img, MARGIN + j * (w + GAP), y, w, h,
                      it["name"], it["en"], it["effect"], color, it["icon"])
        y += h + GAP
    return y


# ---------------------------------------------------------------- 数据

GROUPS = [
    ("触须", "TENTACLE", "克苏鲁 · 血肉 · 寄生", ACCENT_TENTACLE, [
        dict(name="噬灭之触", en="DEVOURING TENTACLE", icon=0,
             effect="拾取时，牌库里所有未被附魔的牌获得「噬灭」附魔（消耗 + 重放 1）。只影响当时已有的牌。"),
        dict(name="诡异脐带", en="CRAWLING UMBILICAL", icon=0,
              effect="战斗开始时，在你的抽牌堆中加入一张「寄生脐带」。"),
        dict(name="旧日胞衣", en="ELDER AFTERBIRTH", icon=0,
             effect="失去 9 点最大生命值。战斗开始时获得 1 层无实体。"),
    ]),
    ("天体", "COSMIC", "黑洞 · 宇宙 · 未知技术", ACCENT_COSMIC, [
        dict(name="异形构造体", en="ABERRANT CONSTRUCT", icon=1,
             effect="当一张实际消耗 3 点及以上能量的牌被打出时，将手牌中随机一张牌变为 0 费，持续到本回合结束。"),
        dict(name="极聚化能量", en="ACCRETION ENERGY", icon=1,
             effect="战斗开始时，将 2 张「死光」加入你的手牌。"),
        dict(name="超引力核心", en="SUPERGRAVITY CORE", icon=1,
             effect="当你的攻击牌杀死一名敌人时，会对随机敌人再打出一次。允许连锁。"),
    ]),
    ("影响", "INFLUENCE", "心智侵蚀 · 感官与判断", ACCENT_INFLUENCE, [
        dict(name="疑团碎屑", en="MYSTERY DEBRIS", icon=2,
             effect="地图上所有休息处变为问号（影响全队）。每场战斗后随机获得其一：休息（按原生休息逻辑，枕头等遗物照常生效），或随机升级牌库一张牌（优先未升级）。"),
        dict(name="癫狂回响", en="MADDENING ECHO", icon=2,
             effect="每回合第一次由卡牌触发的抽牌，额外抽 2 张；这 2 张牌本回合费用随机 0–3。回合开始的正常抽牌不触发。"),
        dict(name="盲目之种", en="BLIND SEED", icon=2,
             effect="敌人的意图图标被替换为问号，实际行动照常。你的攻击无视格挡，且不会受到虚弱影响。"),
    ]),
]

COMPANIONS = [
    dict(name="寄生脐带", en="PARASITIC UMBILICAL · 状态牌", icon=0,
         effect="不可打出。回合结束时若仍在手中：失去 3 点生命值（每级 +3，无上限），本局永久获得 1 点力量，然后这张牌升级（0/+1/+2 升级卡图）。"),
    dict(name="死光", en="DEATH RAY · 0 费 · 保留 · 消耗", icon=1,
         effect="失去 5 点生命值；将 2 张升级过的随机稀有攻击牌加入手牌（升级版 3 张），它们获得虚无与消耗，本回合可免费打出（限本角色卡池）。"),
    dict(name="噬灭", en="DEVOUR · 附魔", icon=2,
         effect="这张牌获得消耗与重放 1。诅咒 / 状态 / 任务牌无法被附魔（原生限制）。"),
]


def main() -> None:
    img = make_background(4600)
    draw = ImageDraw.Draw(img, "RGBA")

    y = 58.0
    draw.text((MARGIN, y), "先古之民   ·   ACT 3   ·   ANCIENT", font=load_font(15), fill=ACCENT_COSMIC)
    y += 34
    draw.text((MARGIN, y), "噬灭虚空", font=load_font(64, bold=True), fill=COL_TEXT)
    y += 84
    f_sub = load_font(28)
    draw.text((MARGIN, y), "Devouring Void", font=f_sub, fill=ACCENT_TENTACLE)

    f_badge = load_font(15)
    bx = MARGIN + f_sub.getlength("Devouring Void") + 40
    for label in ("只在第三层出现", "三组各抽 1", "3 选 1 · 得 1 件"):
        bw = f_badge.getlength(label) + 26
        draw.rounded_rectangle([bx, y + 1, bx + bw, y + 33], radius=16,
                               outline=(*COL_LINE, 255), fill=(30, 24, 52, 200))
        draw.text((bx + 13, y + 8), label, font=f_badge, fill=COL_MUTED)
        bx += bw + 10
    y += 52

    draw.line([MARGIN, y, W - MARGIN, y], fill=(*COL_LINE, 255), width=1)
    y += 26

    box_h = 96
    draw.rounded_rectangle([MARGIN, y, W - MARGIN, y + box_h], radius=14,
                           fill=(24, 18, 44, 220), outline=(*ACCENT_TENTACLE, 70))
    f_flavor = load_font(21)
    draw.text((MARGIN + 26, y + 18), "＊不可名状的呢喃＊", font=f_flavor, fill=COL_MUTED)
    draw.text((MARGIN + 26, y + 52), "＊发出了难以忍受的诡异光芒＊", font=f_flavor, fill=COL_MUTED)
    f_tagline = load_font(16)
    draw.text((W - MARGIN - 26 - f_tagline.getlength("克苏鲁 × 黑洞"), y + 40),
              "克苏鲁 × 黑洞", font=f_tagline, fill=ACCENT_TENTACLE)
    y += box_h + 34

    for cn, en, note, color, items in GROUPS:
        y = section_header(draw, y, cn, en, note, color)
        y = section_cards(img, y, items, color)
        y += 26

    y = section_header(draw, y, "附属内容", "COMPANIONS", "2 张卡 + 1 种附魔", ACCENT_EXTRA)
    y = section_cards(img, y, COMPANIONS, ACCENT_EXTRA)

    y += 12
    draw.line([MARGIN, y, W - MARGIN, y], fill=(*COL_LINE, 255), width=1)
    y += 18
    draw.text(
        (MARGIN, y),
        "ModId DevouringVoid   ·   依赖 RitsuLib 0.6.18   ·   目标 0.115.0   ·   设计稿 v0.1   ·   作者 Axian",
        font=load_font(14), fill=COL_DIM,
    )
    y += 76

    img = img.crop((0, 0, W, int(y)))
    out = Path(__file__).resolve().parent / "design_sheet_devouring_void.png"
    img.convert("RGB").save(out, "PNG", optimize=True)
    print(f"saved: {out}  size={img.size}")


if __name__ == "__main__":
    main()
