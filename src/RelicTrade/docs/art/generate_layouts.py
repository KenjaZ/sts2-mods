# Textless layout references for Relic Trade.
# All lettering is removed; bars are placeholders where localized text is filled at runtime.
import os
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
import generate_art as ga  # noqa: E402

ROOT = r"D:\DSH Workspace\Mods\docs\art"

TEXT_DARK = (64, 49, 34, 255)
TEXT_MID = (92, 70, 47, 255)
TEXT_LIGHT = (126, 96, 62, 255)
TEXT_GOLD = (168, 127, 76, 255)


def bar(dc, box, color=TEXT_DARK, r=4):
    """A text placeholder bar; deliberately contains no glyphs."""
    dc.rr(box, r, fill=color)
    # subtle top highlight so it reads as a text slot, not a button
    x1, y1, x2, y2 = box
    dc.line([(x1 + 4, y1 + 1.5), (x2 - 4, y1 + 1.5)],
            (max(0, color[0] - 15), max(0, color[1] - 12), max(0, color[2] - 8), 120), 0.8)


def empty_slot(dc, cx, cy, slot, selected=False):
    ga.draw_slot_frame_vector(dc, cx, cy, slot, selected=selected)
    # faint diamond to show the slot is intentionally empty
    dc.polygon([(cx, cy - 9), (cx + 9, cy), (cx, cy + 9), (cx - 9, cy)],
               fill=(58, 45, 32, 255), outline=(88, 66, 43, 255))


def textless_trade_layout():
    w, h = 1600, 900
    S = 2
    img = ga.draw_rich_background(w, h, S)
    dc = ga.DC(img, S)
    ga.draw_panel(dc, (56, 44, w - 56, h - 44), 24,
                  ga.PANEL_TOP, ga.PANEL_BOT, ga.BRONZE, ga.GOLD, 248)

    # header text placeholders
    bar(dc, (100, 76, 330, 88), TEXT_MID, 3)          # small kicker
    bar(dc, (100, 104, 430, 144), TEXT_GOLD, 6)       # title
    bar(dc, (100, 154, 250, 166), TEXT_MID, 3)        # subtitle

    # partner chip
    dc.rr([1210, 82, 1490, 146], 18, fill=(28, 21, 15, 255),
          outline=(110, 76, 45, 200), width=1.4)
    dc.ellipse([1224, 94, 1268, 138], fill=(44, 34, 24, 255),
               outline=ga.BRONZE, width=2)
    dc.polygon([(1246, 104), (1258, 116), (1246, 128), (1234, 116)],
               fill=(92, 70, 48, 255))
    bar(dc, (1284, 100, 1360, 112), TEXT_MID, 3)
    bar(dc, (1284, 120, 1450, 136), TEXT_LIGHT, 4)

    # separator
    dc.line([(100, 180), (w - 100, 180)], (120, 84, 50, 120), 1.2)
    dc.polygon([(w / 2, 175), (w / 2 + 8, 180), (w / 2, 185), (w / 2 - 8, 180)],
               fill=ga.GOLD)

    left_box = (96, 206, 516, 700)
    right_box = (1084, 206, 1504, 700)
    center_box = (552, 206, 1048, 700)

    for box in (left_box, right_box):
        dc.rr([box[0], box[1], box[2], box[1] + 46], 12,
              fill=(31, 24, 18, 255), outline=(110, 78, 46, 160), width=1.2)
        bar(dc, ((box[0] + box[2]) / 2 - 90, box[1] + 16,
                 (box[0] + box[2]) / 2 + 90, box[1] + 30), TEXT_GOLD, 4)

    # side grids, empty slots
    for box in ((110, 262, 502, 688), (1098, 262, 1490, 688)):
        x1, y1, x2, y2 = box
        slot, gap = 112, 18
        cols, rows = 3, 2
        total_w = cols * slot + (cols - 1) * gap
        total_h = rows * slot + (rows - 1) * gap
        ox = x1 + (x2 - x1 - total_w) / 2
        oy = y1 + (y2 - y1 - total_h) / 2
        for idx in range(cols * rows):
            r, c = divmod(idx, cols)
            cx = ox + c * (slot + gap) + slot / 2
            cy = oy + r * (slot + gap) + slot / 2
            empty_slot(dc, cx, cy, slot)

    # center panel
    dc.rr([center_box[0] + 18, center_box[1] + 8, center_box[2] - 18, center_box[3] - 8],
          18, fill=(24, 19, 14, 255), outline=(110, 78, 46, 110), width=1.2)
    sx = (center_box[0] + center_box[2]) / 2
    top_cy, bot_cy = 345, 555
    empty_slot(dc, sx, top_cy, 178, selected=True)
    empty_slot(dc, sx, bot_cy, 178, selected=True)

    # offer labels (small bars), no words
    bar(dc, (sx - 55, 232, sx + 55, 244), TEXT_MID, 3)
    bar(dc, (sx - 55, 664, sx + 55, 676), TEXT_MID, 3)

    dc.line([(sx, 438), (sx, 458)], (180, 132, 76, 150), 1.2)
    dc.polygon([(sx - 8, 452), (sx, 464), (sx + 8, 452)], fill=ga.GOLD)
    dc.line([(sx - 58, 446), (sx - 14, 446)], (180, 132, 76, 90), 1)
    dc.line([(sx + 14, 446), (sx + 58, 446)], (180, 132, 76, 90), 1)

    # bottom: price block
    dc.line([(100, 724), (w - 100, 724)], (120, 84, 50, 100), 1.2)
    bar(dc, (112, 744, 200, 756), TEXT_MID, 3)
    bar(dc, (112, 768, 172, 796), TEXT_GOLD, 4)
    bar(dc, (180, 776, 224, 788), TEXT_MID, 3)
    bar(dc, (112, 806, 160, 818), TEXT_DARK, 3)

    # status pill
    dc.rr([560, 746, 1040, 812], 14, fill=(27, 21, 16, 255),
          outline=(110, 78, 46, 130), width=1.2)
    dc.ellipse([584, 770, 596, 782], fill=ga.EMBER)
    bar(dc, (612, 766, 850, 780), TEXT_LIGHT, 4)
    bar(dc, (612, 790, 960, 800), TEXT_DARK, 3)

    # buttons, textless
    ga.paste_center(img, ga.make_button((220, 64), "cancel"), (1178, 776), scale=S)
    ga.paste_center(img, ga.make_button((220, 64), "confirm"), (1404, 776), scale=S)

    # footer hint bar
    bar(dc, (100, 830, 700, 840), TEXT_DARK, 3)

    img = ga.add_noise(img, 3, seed=201)
    img = ga.vignette(img, 0.35)
    return img.resize((w, h), Image.LANCZOS)


def textless_invite_layout():
    w, h = 900, 520
    S = 2
    img = ga.vgrad(w * S, h * S, (14, 11, 9, 255), (6, 5, 4, 255))
    dc = ga.DC(img, S)
    ga.draw_panel(dc, (36, 30, w - 36, h - 30), 22,
                  ga.PANEL_TOP, ga.PANEL_BOT, ga.BRONZE, ga.GOLD, 252)

    ga.paste_center(img, ga.make_option_icon(), (w / 2, 112), (104, 104), scale=S)
    bar(dc, (w / 2 - 110, 174, w / 2 + 110, 206), TEXT_GOLD, 5)     # title
    bar(dc, (w / 2 - 170, 222, w / 2 + 170, 236), TEXT_LIGHT, 4)    # body
    bar(dc, (w / 2 - 150, 252, w / 2 + 150, 264), TEXT_MID, 3)      # price
    bar(dc, (w / 2 - 80, 282, w / 2 + 80, 292), TEXT_DARK, 3)       # timer

    dc.line([(120, 318), (w - 120, 318)], (120, 84, 50, 100), 1)
    dc.polygon([(w / 2, 313), (w / 2 + 7, 318), (w / 2, 323), (w / 2 - 7, 318)],
               fill=ga.GOLD)

    ga.paste_center(img, ga.make_button((240, 64), "cancel"), (310, 404), scale=S)
    ga.paste_center(img, ga.make_button((240, 64), "confirm"), (590, 404), scale=S)

    img = ga.add_noise(img, 3, seed=211)
    return img.resize((w, h), Image.LANCZOS)


def textless_rest_layout():
    w, h = 1200, 460
    S = 2
    img = ga.vgrad(w * S, h * S, (22, 17, 13, 255), (7, 6, 5, 255))
    glow = ga.radial_glow(w * S, (190, 92, 42, 70), 2.0)
    img.alpha_composite(glow, (0, int(h * 0.15 * S)))
    dc = ga.DC(img, S)

    bar(dc, (60, 46, 260, 58), TEXT_MID, 3)
    bar(dc, (60, 74, 280, 108), TEXT_GOLD, 5)
    bar(dc, (60, 118, 480, 130), TEXT_DARK, 3)

    cards = ["rest", "smith", "mend", "trade"]
    size, gap = 190, 36
    total = len(cards) * size + (len(cards) - 1) * gap
    x0 = (w - total) / 2
    cy = 240

    for i, kind in enumerate(cards):
        cx = x0 + i * (size + gap) + size / 2
        selected = kind == "trade"
        if selected:
            g = ga.radial_glow(int(size * S * 1.35), (235, 180, 92, 115), 2.0)
            img.alpha_composite(g, (int((cx - size * 0.675) * S),
                                    int((cy - size * 0.675) * S)))
        body = ga.rounded_gradient(int((size - 8) * S), int((size - 8) * S), int(18 * S),
                                   (41, 32, 23, 252) if selected else (32, 25, 19, 252),
                                   (16, 12, 9, 252))
        body = ga.add_noise(body, 5, seed=301 + i)
        dc.img.alpha_composite(body, (int((cx - size / 2 + 4) * S),
                                      int((cy - size / 2 + 4) * S)))
        dc.rr([cx - size / 2 + 4, cy - size / 2 + 4,
               cx + size / 2 - 4, cy + size / 2 - 4], 18,
              outline=(6, 5, 3, 255), width=6)
        dc.rr([cx - size / 2 + 4, cy - size / 2 + 4,
               cx + size / 2 - 4, cy + size / 2 - 4], 18,
              outline=ga.GOLD_BRIGHT if selected else ga.BRONZE,
              width=3.2 if selected else 2.6)
        for rx, ry in [(cx - size / 2 + 20, cy - size / 2 + 20),
                       (cx + size / 2 - 20, cy - size / 2 + 20),
                       (cx - size / 2 + 20, cy + size / 2 - 20),
                       (cx + size / 2 - 20, cy + size / 2 - 20)]:
            ga.rivet(dc, rx, ry, 3.0, ga.GOLD_BRIGHT if selected else ga.GOLD)

        icon_cy = cy - 12
        if kind == "rest":
            dc.line([(cx - 34, icon_cy + 34), (cx + 30, icon_cy + 16)],
                    (92, 62, 38, 255), 9)
            dc.line([(cx - 30, icon_cy + 16), (cx + 34, icon_cy + 34)],
                    (72, 48, 30, 255), 9)
            ga.draw_symbol(dc, cx, icon_cy - 8, 78, "flame", ga.EMBER, ga.GOLD_BRIGHT)
        elif kind == "smith":
            dc.line([(cx - 26, icon_cy + 38), (cx + 14, icon_cy - 22)],
                    (104, 70, 42, 255), 10)
            dc.polygon([(cx + 4, icon_cy - 38), (cx + 42, icon_cy - 20),
                        (cx + 30, icon_cy + 8), (cx - 2, icon_cy - 12)],
                       fill=ga.STEEL, outline=(30, 32, 34, 230))
            dc.line([(cx + 10, icon_cy - 30), (cx + 28, icon_cy - 16)],
                    (230, 238, 240, 120), 2)
        elif kind == "mend":
            dc.ellipse([cx - 34, icon_cy - 28, cx - 2, icon_cy + 4],
                       fill=(170, 62, 54, 255))
            dc.ellipse([cx + 2, icon_cy - 28, cx + 34, icon_cy + 4],
                       fill=(170, 62, 54, 255))
            dc.polygon([(cx - 34, icon_cy - 6), (cx + 34, icon_cy - 6),
                        (cx, icon_cy + 40)],
                       fill=(170, 62, 54, 255), outline=(60, 20, 18, 200))
            dc.line([(cx, icon_cy - 18), (cx, icon_cy + 18)],
                    (255, 214, 170, 220), 4)
            dc.line([(cx - 18, icon_cy), (cx + 18, icon_cy)],
                    (255, 214, 170, 220), 4)
        else:
            ga.paste_center(img, ga.make_option_icon(), (cx, icon_cy),
                            (116, 116), scale=S)

        # label placeholders, no text
        bar(dc, (cx - 42, cy + size / 2 + 18, cx + 42, cy + size / 2 + 36),
            TEXT_GOLD if selected else TEXT_LIGHT, 4)
        bar(dc, (cx - 52, cy + size / 2 + 44, cx + 52, cy + size / 2 + 54),
            TEXT_DARK, 3)

    bar(dc, (w / 2 - 220, h - 26, w / 2 + 220, h - 16), TEXT_DARK, 3)

    img = ga.add_noise(img, 3, seed=311)
    img = ga.vignette(img, 0.45)
    return img.resize((w, h), Image.LANCZOS)


def component_sheet():
    w, h = 1600, 900
    img = ga.draw_rich_background(w, h, 1)
    ga.paste_center(img, ga.make_option_icon(), (180, 210), (220, 220))
    ga.paste_center(img, ga.make_swap_icon(), (450, 210), (200, 200))
    ga.paste_center(img, ga.make_slot(160, False), (700, 220), (150, 150))
    ga.paste_center(img, ga.make_slot(160, True), (880, 220), (150, 150))
    ga.paste_center(img, ga.make_divider((640, 64)), (1260, 210), (560, 56))

    ga.paste_center(img, ga.make_button((300, 82), "confirm"), (220, 470), (300, 82))
    ga.paste_center(img, ga.make_button((300, 82), "cancel"), (560, 470), (300, 82))
    ga.paste_center(img, ga.make_panel_asset(512), (1000, 520), (340, 340))

    img = ga.add_noise(img, 3, seed=321)
    img = ga.vignette(img, 0.35)
    return img


def main():
    files = {
        "trade_window_layout": textless_trade_layout(),
        "invite_popup_layout": textless_invite_layout(),
        "rest_site_layout": textless_rest_layout(),
        "component_sheet": component_sheet(),
    }
    for name, image in files.items():
        path = os.path.join(ROOT, f"{name}.png")
        image.save(path)
        print(f"wrote {path} {image.size}")


if __name__ == "__main__":
    main()
