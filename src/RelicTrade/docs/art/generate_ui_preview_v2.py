from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter

# Paths are relative to this file so the script works on any machine.
# The screenshot used for relic-icon crops is a local input: point RELICTRADE_SHOT at it
# (or drop a copy next to this script) instead of hardcoding a user directory.
import os

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "docs" / "art"
SHOT = Path(os.environ.get("RELICTRADE_SHOT", ART / "gameplay_screenshot.png"))
FONT = str(Path(os.environ.get("WINDIR", r"C:\Windows")) / "Fonts" / "msyhbd.ttc")

if not SHOT.exists():
    raise SystemExit(f"screenshot not found: {SHOT}\nset RELICTRADE_SHOT to a gameplay screenshot")

COLORS = {
    "starter": (230, 76, 76, 255),
    "common": (196, 196, 196, 255),
    "uncommon": (105, 184, 235, 255),
    "rare": (239, 200, 81, 255),
    "shop": (112, 205, 122, 255),
    "event": (205, 130, 235, 255),
    "ancient": (255, 165, 40, 255),
}

def font(size):
    return ImageFont.truetype(FONT, size)

def panel_asset(w, h):
    return Image.open(ART / "panel_trade_9patch.png").convert("RGBA").resize((w, h), Image.LANCZOS)

def button_asset(name, w, h):
    return Image.open(ART / name).convert("RGBA").resize((w, h), Image.LANCZOS)

def rounded_border(draw, box, color, width=3, radius=10):
    draw.rounded_rectangle(box, radius=radius, outline=color, width=width)

def glow(canvas, box, color, radius=12, spread=10):
    layer = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    d.rounded_rectangle(
        (box[0] - spread, box[1] - spread, box[2] + spread, box[3] + spread),
        radius=radius + spread,
        outline=color,
        width=6,
    )
    layer = layer.filter(ImageFilter.GaussianBlur(8))
    canvas.alpha_composite(layer)

def crop_icon(center, size=52):
    shot = Image.open(SHOT).convert("RGBA")
    x, y = center
    return shot.crop((x - size // 2, y - size // 2, x + size // 2, y + size // 2))

def cell(canvas, draw, box, icon, color, selected=False):
    if selected:
        glow(canvas, box, (255, 213, 105, 190), spread=12)
    draw.rounded_rectangle(box, radius=10, fill=(24, 18, 12, 255))
    rounded_border(draw, box, color, 4 if selected else 3, 10)
    canvas.alpha_composite(icon, (box[0] + (box[2] - box[0] - icon.width) // 2,
                                  box[1] + (box[3] - box[1] - icon.height) // 2))

def add_center_text(draw, xy, text, size, fill=(240, 224, 190, 255), anchor="mm"):
    draw.text(xy, text, font=font(size), fill=fill, anchor=anchor,
              stroke_width=2, stroke_fill=(20, 12, 6, 255))

# ---------------------------------------------------------------- trade window
w, h = 1600, 900
img = Image.new("RGBA", (w, h), (8, 6, 5, 255))
bg = Image.new("RGBA", (w, h), (10, 7, 5, 255))
img.alpha_composite(bg)
panel = panel_asset(1320, 790)
img.alpha_composite(panel, ((w - 1320) // 2, (h - 790) // 2))
d = ImageDraw.Draw(img)

add_center_text(d, (w // 2, 112), "遗物交换", 50, (246, 226, 184, 255))
add_center_text(d, (w // 2, 170), "正在与 Player 1001", 23, (210, 190, 158, 255))

# grids
left_x, right_x, top_y = 200, 1160, 260
step = 116
host_icons = [
    ((463, 434), "starter"), ((533, 434), "common"), ((603, 434), "common"), ((673, 434), "common"),
    ((463, 504), "uncommon"), ((533, 504), "uncommon"), ((603, 504), "rare"), ((673, 504), "event"),
    ((463, 574), "event"), ((533, 574), "shop"), ((603, 574), "shop"), ((673, 574), "ancient"),
    ((463, 644), "ancient"), ((533, 644), "ancient"), ((603, 644), "ancient"), ((673, 644), "ancient"),
]
client_icons = [
    ((1127, 434), "starter"), ((1197, 434), "common"), ((1267, 434), "common"), ((1337, 434), "uncommon"),
    ((1127, 504), "rare"), ((1197, 504), "shop"), ((1267, 504), "event"), ((1337, 504), "ancient"),
    ((1127, 574), "common"), ((1197, 574), "common"), ((1267, 574), "common"), ((1337, 574), "uncommon"),
    ((1127, 644), "event"), ((1197, 644), "event"), ((1267, 644), "shop"), ((1337, 644), "ancient"),
]

def draw_grid(x0, items, selected_index=None):
    for i, (center, rarity) in enumerate(items):
        r, c = divmod(i, 4)
        box = (x0 + c * step, top_y + r * step, x0 + c * step + 98, top_y + r * step + 98)
        cell(img, d, box, crop_icon(center, 50), COLORS[rarity], selected_index == i)

draw_grid(left_x, host_icons)
draw_grid(right_x, client_icons, selected_index=4)

add_center_text(d, (left_x + 2, 228), "队友遗物", 26, anchor="lm")
add_center_text(d, (right_x + 2, 228), "我的遗物", 26, anchor="lm")

# center
cx = w // 2
add_center_text(d, (cx, 232), "我的选择", 22, (225, 207, 174, 255))
slot_my = (cx - 65, 250, cx + 65, 380)
cell(img, d, slot_my, crop_icon((1127, 434), 66), COLORS["starter"], selected=True)

# swap icon with price
swap = Image.open(ART / "icon_swap.png").convert("RGBA").resize((150, 150), Image.LANCZOS)
img.alpha_composite(swap, (cx - 75, 395))
add_center_text(d, (cx, 470), "50", 40, (255, 204, 72, 255))

add_center_text(d, (cx, 535), "对方选择", 22, (225, 207, 174, 255))
slot_other = (cx - 65, 555, cx + 65, 685)
cell(img, d, slot_other, crop_icon((1127, 504), 66), COLORS["rare"], selected=False)

# status / hint / buttons
add_center_text(d, (cx, 708), "请选择要交换的遗物", 21, (240, 222, 190, 255))
add_center_text(d, (cx, 732), "双方确认后才会交换", 15, (175, 160, 135, 255))

cancel = button_asset("button_cancel.png", 220, 60)
confirm = button_asset("button_confirm.png", 220, 60)
img.alpha_composite(cancel, (cx - 240, 760))
img.alpha_composite(confirm, (cx + 20, 760))
add_center_text(d, (cx - 130, 790), "取消", 21, (235, 218, 190, 255))
add_center_text(d, (cx + 130, 790), "确认", 21, (235, 218, 190, 255))

img.convert("RGB").save(ART / "ui_preview_trade_v2.png")
print("trade preview written")

# ---------------------------------------------------------------- picker
w, h = 900, 620
img = Image.new("RGBA", (w, h), (8, 6, 5, 255))
panel = panel_asset(680, 500)
img.alpha_composite(panel, ((w - 680) // 2, 40))
d = ImageDraw.Draw(img)
add_center_text(d, (w // 2, 100), "选择一名队友", 38, (246, 226, 184, 255))
add_center_text(d, (w // 2, 145), "只能选择仍有交换行动的队友", 17, (190, 175, 150, 255))

cards = [("Host", "Player 1", (463, 100)), ("Client", "Player 1001", (1127, 100))]
for i, (name, sub, avatar_center) in enumerate(cards):
    x = 140 + (i % 2) * 320
    y = 220
    box = (x, y, x + 300, y + 108)
    d.rounded_rectangle(box, radius=12, fill=(28, 21, 14, 255))
    rounded_border(d, box, COLORS["rare"] if i == 0 else COLORS["uncommon"], 3, 12)
    avatar = crop_icon(avatar_center, 58)
    img.alpha_composite(avatar, (x + 18, y + 25))
    add_center_text(d, (x + 92, y + 40), name, 24, (240, 224, 192, 255), anchor="lm")
    add_center_text(d, (x + 92, y + 72), sub, 18, (190, 175, 150, 255), anchor="lm")

cancel = button_asset("button_cancel.png", 260, 66)
img.alpha_composite(cancel, (w // 2 - 130, 500))
add_center_text(d, (w // 2, 533), "取消", 21, (235, 218, 190, 255))
img.convert("RGB").save(ART / "ui_preview_picker_v2.png")
print("picker preview written")

# ---------------------------------------------------------------- invite
w, h = 900, 560
img = Image.new("RGBA", (w, h), (8, 6, 5, 255))
panel = panel_asset(680, 400)
img.alpha_composite(panel, ((w - 680) // 2, 80))
d = ImageDraw.Draw(img)
add_center_text(d, (w // 2, 170), "交换请求", 38, (246, 226, 184, 255))
add_center_text(d, (w // 2, 245), "Player 1001 想和你交换遗物。", 20, (236, 220, 190, 255))
add_center_text(d, (w // 2, 285), "预计价格：50 金币（每人 25）", 18, (205, 185, 155, 255))
decline = button_asset("button_cancel.png", 220, 64)
accept = button_asset("button_confirm.png", 220, 64)
img.alpha_composite(decline, (w // 2 - 240, 385))
img.alpha_composite(accept, (w // 2 + 20, 385))
add_center_text(d, (w // 2 - 130, 417), "拒绝", 21, (235, 218, 190, 255))
add_center_text(d, (w // 2 + 130, 417), "接受", 21, (235, 218, 190, 255))
img.convert("RGB").save(ART / "ui_preview_invite_v2.png")
print("invite preview written")
