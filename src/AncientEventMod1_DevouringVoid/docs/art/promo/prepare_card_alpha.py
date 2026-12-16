#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Cut the card faces out of their capture backgrounds.

The inspect screenshots (Death Ray / Void Form / Umbilical base) have an almost
black background; a border flood fill at a low brightness threshold separates
the card cleanly.  The +1 / +2 captures are hand-hover crops over a combat
background, so they reuse the silhouette of the base Umbilical card.

Run this before generate_promo.py whenever the raw captures in cards/ change.
"""
from collections import deque
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
CARDS = HERE / "cards"


def background_mask(img: Image.Image, threshold: int = 55):
    a = np.asarray(img.convert("RGB")).astype(int)
    cand = a.max(axis=2) < threshold
    h, w = cand.shape
    seen = np.zeros((h, w), dtype=bool)
    todo = deque()
    for x in range(w):
        for y in (0, h - 1):
            if cand[y, x] and not seen[y, x]:
                seen[y, x] = True
                todo.append((y, x))
    for y in range(h):
        for x in (0, w - 1):
            if cand[y, x] and not seen[y, x]:
                seen[y, x] = True
                todo.append((y, x))
    while todo:
        y, x = todo.popleft()
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            ny, nx = y + dy, x + dx
            if 0 <= ny < h and 0 <= nx < w and cand[ny, nx] and not seen[ny, nx]:
                seen[ny, nx] = True
                todo.append((ny, nx))
    return ~seen  # True = card / foreground


def write_alpha(src_name: str, mask: np.ndarray, mask_offset=None):
    """mask is either full-size, or a fitted L-size mask pasted at mask_offset."""
    img = Image.open(CARDS / src_name).convert("RGB")
    if mask.shape != (img.height, img.width):
        m = Image.fromarray((mask * 255).astype("uint8"))
        full = Image.new("L", img.size, 0)
        full.paste(m, mask_offset)
        mask_img = full
    else:
        mask_img = Image.fromarray((mask * 255).astype("uint8"))
    rgba = img.convert("RGBA")
    rgba.putalpha(mask_img)
    rgba.save(CARDS / src_name.replace(".png", "_alpha.png"))


# Cards captured from NInspectCardScreen: border flood fill on their own.
for name in ("card_deathray.png", "card_voidform_enchant.png", "card_umbilical_base.png"):
    img = Image.open(CARDS / name)
    write_alpha(name, background_mask(img))

# Hover captures (+1 / +2): reuse the base Umbilical card silhouette.
base = Image.open(CARDS / "card_umbilical_base.png")
base_mask = background_mask(base)
ys, xs = np.where(base_mask)
box = (int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1)
alpha = Image.fromarray((base_mask[box[1]:box[3], box[0]:box[2]] * 255).astype("uint8")).resize((400, 560), Image.LANCZOS)
for name in ("card_umbilical_plus1.png", "card_umbilical_plus2.png"):
    write_alpha(name, np.asarray(alpha) > 127, (3, 5))
print("card alpha assets written to", CARDS)
