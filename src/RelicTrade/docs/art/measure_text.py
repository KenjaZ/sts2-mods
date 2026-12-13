from PIL import ImageFont

ZH = r"C:\Windows\Fonts\msyhbd.ttc"
EN = r"C:\Windows\Fonts\bahnschrift.ttf"


def width(text, path, size, tracking=0):
    f = ImageFont.truetype(path, size)
    return round(f.getlength(text) + tracking * max(0, len(text) - 1), 1)


samples = [
    ("window title", "遗物交换", "Relic Trade", 44, 44, 0),
    ("window subtitle", "休息处 · 联机", "Rest Site · Multiplayer", 13, 13, 4.5),
    ("column header", "队友遗物", "Teammate's Relics", 18, 18, 0),
    ("status", "等待对方确认…", "Waiting for the other player to confirm…", 16, 16, 0),
    ("hint", "交换会消耗双方各一次休息行动",
     "Trading spends one rest action from each player", 10, 10, 0),
    ("invite body", "玩家名字想和你交换遗物。",
     "PlayerName wants to trade relics with you.", 16, 16, 0),
    ("button", "确认", "Confirm", 19, 19, 0),
    ("error", "队友金币不足", "Your teammate doesn't have enough gold", 16, 16, 0),
    ("price", "共 50 金币（每人 25）", "50 gold total (25 each)", 16, 16, 0),
    ("settings desc", "每次成功交换后，总价增加的数量，必须是 10 的倍数。",
     "Added to the total price after each completed trade. Must be a multiple of 10.", 12, 12, 0),
    ("teammate status", "可继续行动", "Can act again", 12, 12, 0),
]

for name, zh, en, zsize, esize, track in samples:
    print(f"{name:18} ZH {width(zh, ZH, zsize):7}px  EN {width(en, EN, esize, track):7}px")
