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

def text(draw, xy, value, size, fill=(240, 224, 190, 255), anchor="mm"):
    draw.text(xy, value, font=font(size), fill=fill, anchor=anchor,
              stroke_width=2, stroke_fill=(20, 12, 6, 255))

def glow(canvas, box, color=(255, 213, 105, 190), spread=12):
    layer = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    d.rounded_rectangle((box[0] - spread, box[1] - spread, box[2] + spread, box[3] + spread),
                        radius=18, outline=color, width=6)
    layer = layer.filter(ImageFilter.GaussianBlur(8))
    canvas.alpha_composite(layer)

def medallion(color, size=74, kind=0):
    s = size * 2
    layer = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    # soft glow
    for r in range(size, 0, -2):
        alpha = int(35 * (r / size))
        d.ellipse((s // 2 - r, s // 2 - r, s // 2 + r, s // 2 + r),
                  fill=(color[0], color[1], color[2], alpha))
    d.ellipse((s // 2 - size * 0.55, s // 2 - size * 0.55,
               s // 2 + size * 0.55, s // 2 + size * 0.55),
              fill=(28, 22, 16, 255), outline=color, width=3)
    c = (color[0], color[1], color[2], 255)
    cx = cy = s // 2
    if kind % 4 == 0:
        d.polygon([(cx, cy - 22), (cx + 22, cy), (cx, cy + 22), (cx - 22, cy)], fill=c)
    elif kind % 4 == 1:
        d.polygon([(cx, cy - 24), (cx + 22, cy + 16), (cx - 22, cy + 16)], fill=c)
    elif kind % 4 == 2:
        d.ellipse((cx - 20, cy - 20, cx + 20, cy + 20), fill=c)
        d.ellipse((cx - 9, cy - 9, cx + 9, cy + 9), fill=(28, 22, 16, 255))
    else:
        d.rectangle((cx - 18, cy - 18, cx + 18, cy + 18), fill=c)
        d.rectangle((cx - 8, cy - 8, cx + 8, cy + 8), fill=(28, 22, 16, 255))
    return layer.resize((size, size), Image.LANCZOS)

def cell_tile(box, color, kind, selected=False):
    if selected:
        glow(img, box)
    d.rounded_rectangle(box, radius=12, fill=(22, 16, 11, 255))
    border = (255, 216, 112, 255) if selected else color
    d.rounded_rectangle(box, radius=12, outline=border, width=4 if selected else 3)
    icon = medallion((255, 216, 112, 255) if selected else color, 72, kind)
    img.alpha_composite(icon, (box[0] + (box[2] - box[0] - icon.width) // 2,
                               box[1] + (box[3] - box[1] - icon.height) // 2))

# ---------------------------------------------------------------- trade
w, h = 1600, 900
img = Image.new("RGBA", (w, h), (8, 6, 5, 255))
img.alpha_composite(panel_asset(1320, 790), (140, 55))
d = ImageDraw.Draw(img)

text(d, (w // 2, 112), "遗物交换", 48, (246, 226, 184, 255))
text(d, (w // 2, 170), "正在与 Player 1001", 23, (210, 190, 158, 255))
text(d, (200, 228), "队友遗物", 25, anchor="lm")
text(d, (1000, 228), "我的遗物", 25, anchor="lm")

rarities = [
    COLORS["starter"], COLORS["common"], COLORS["common"], COLORS["common"],
    COLORS["uncommon"], COLORS["uncommon"], COLORS["rare"], COLORS["event"],
    COLORS["event"], COLORS["shop"], COLORS["shop"], COLORS["ancient"],
    COLORS["ancient"], COLORS["ancient"], COLORS["ancient"], COLORS["common"],
]
for col in range(4):
    for row in range(4):
        i = row * 4 + col
        cell_tile((200 + col * 116, 260 + row * 116,
                   200 + col * 116 + 98, 260 + row * 116 + 98), rarities[i], i)
        cell_tile((1000 + col * 116, 260 + row * 116,
                   1000 + col * 116 + 98, 260 + row * 116 + 98), rarities[(i + 5) % 16], i + 3)

cx = w // 2
text(d, (cx, 232), "我的选择", 22, (225, 207, 174, 255))
my_box = (cx - 65, 250, cx + 65, 380)
cell_tile(my_box, COLORS["starter"], 0, selected=True)

swap = Image.open(ART / "icon_swap.png").convert("RGBA").resize((150, 150), Image.LANCZOS)
img.alpha_composite(swap, (cx - 75, 395))
text(d, (cx, 470), "50", 40, (255, 204, 72, 255))

text(d, (cx, 535), "对方选择", 22, (225, 207, 174, 255))
other_box = (cx - 65, 555, cx + 65, 685)
cell_tile(other_box, COLORS["rare"], 2, selected=False)

text(d, (cx, 708), "请选择要交换的遗物", 21)
text(d, (cx, 732), "双方确认后才会交换", 15, (175, 160, 135, 255))
img.alpha_composite(button_asset("button_cancel.png", 220, 60), (cx - 240, 760))
img.alpha_composite(button_asset("button_confirm.png", 220, 60), (cx + 20, 760))
text(d, (cx - 130, 790), "取消", 21)
text(d, (cx + 130, 790), "确认", 21)
img.convert("RGB").save(ART / "ui_preview_trade_v2.png")
print("trade preview")

# ---------------------------------------------------------------- picker
w, h = 900, 620
img = Image.new("RGBA", (w, h), (8, 6, 5, 255))
img.alpha_composite(panel_asset(680, 500), (110, 40))
d = ImageDraw.Draw(img)
text(d, (w // 2, 100), "选择一名队友", 38)
text(d, (w // 2, 145), "只能选择仍有交换行动的队友", 17, (190, 175, 150, 255))

grid_x, grid_y, cell_w, cell_h = 140, 205, 300, 76
line_color = (158, 132, 92, 95)
for slot in range(8):
    col, row = slot % 2, slot // 2
    box = (grid_x + col * cell_w, grid_y + row * cell_h,
           grid_x + (col + 1) * cell_w, grid_y + (row + 1) * cell_h)
    d.rectangle(box, fill=(22, 17, 12, 255))
for col in range(2):
    for row in range(4):
        x1 = grid_x + col * cell_w
        y1 = grid_y + row * cell_h
        d.rounded_rectangle((x1 + 6, y1 + 6, x1 + cell_w - 6, y1 + cell_h - 6),
                            radius=8, fill=(28, 22, 15, 255))
for row in range(1, 4):
    d.line((grid_x, grid_y + row * cell_h, grid_x + 2 * cell_w, grid_y + row * cell_h),
           fill=line_color, width=1)
d.line((grid_x + cell_w, grid_y, grid_x + cell_w, grid_y + 4 * cell_h),
       fill=line_color, width=1)

for i, (name, sub, col) in enumerate([("Host", "Player 1", COLORS["rare"]),
                                      ("Client", "Player 1001", COLORS["uncommon"])]):
    x = grid_x + (i % 2) * cell_w
    y = grid_y + (i // 2) * cell_h
    box = (x + 10, y + 9, x + cell_w - 10, y + cell_h - 9)
    d.rounded_rectangle(box, radius=10, fill=(28, 21, 14, 255))
    d.rounded_rectangle(box, radius=10, outline=col, width=3)
    d.ellipse((x + 22, y + 17, x + 74, y + 69), fill=(45, 35, 24, 255), outline=col, width=2)
    text(d, (x + 48, y + 43), name[0], 22)
    text(d, (x + 88, y + 31), name, 22, anchor="lm")
    text(d, (x + 88, y + 56), sub, 16, (190, 175, 150, 255), anchor="lm")

img.alpha_composite(button_asset("button_cancel.png", 260, 66), (w // 2 - 130, 510))
text(d, (w // 2, 543), "取消", 21)
img.convert("RGB").save(ART / "ui_preview_picker_v2.png")
print("picker preview")

# ---------------------------------------------------------------- invite
w, h = 900, 560
img = Image.new("RGBA", (w, h), (8, 6, 5, 255))
img.alpha_composite(panel_asset(680, 400), (110, 80))
d = ImageDraw.Draw(img)
text(d, (w // 2, 165), "交换请求", 38)
text(d, (w // 2, 245), "Player 1001 想和你交换遗物。", 20)
text(d, (w // 2, 285), "预计价格：50 金币（每人 25）", 18, (205, 185, 155, 255))
img.alpha_composite(button_asset("button_cancel.png", 220, 64), (w // 2 - 240, 385))
img.alpha_composite(button_asset("button_confirm.png", 220, 64), (w // 2 + 20, 385))
text(d, (w // 2 - 130, 417), "拒绝", 21)
text(d, (w // 2 + 130, 417), "接受", 21)
img.convert("RGB").save(ART / "ui_preview_invite_v2.png")
print("invite preview")
