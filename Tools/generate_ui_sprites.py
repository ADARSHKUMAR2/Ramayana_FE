#!/usr/bin/env python3
"""
Generate cohesive Ramayana-themed 9-slice UI sprites, ornate frames, medallions,
dividers, health bar textures, and celestial bow reticle in Assets/Art/UI/Sprites/.
"""

import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter


OUT_DIR = os.path.join(
    os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
    "Assets", "Art", "UI", "Sprites",
)


def _rounded_rect_sdf(xx: np.ndarray, yy: np.ndarray, x0: float, y0: float, x1: float, y1: float, r: float) -> np.ndarray:
    cx = 0.5 * (x0 + x1)
    cy = 0.5 * (y0 + y1)
    hw = 0.5 * (x1 - x0) - r
    hh = 0.5 * (y1 - y0) - r
    dx = np.maximum(np.abs(xx - cx) - hw, 0.0)
    dy = np.maximum(np.abs(yy - cy) - hh, 0.0)
    return np.sqrt(dx * dx + dy * dy) - r


def _aa_mask(sdf: np.ndarray, edge: float = 1.2) -> np.ndarray:
    return np.clip(0.5 - sdf / edge, 0.0, 1.0)


def _aa_stroke(sdf: np.ndarray, half_width: float, feather: float = 1.1) -> np.ndarray:
    return np.clip((half_width - np.abs(sdf)) / feather + 0.5, 0.0, 1.0)


def _draw_lotus_corner(draw: ImageDraw.ImageDraw, cx: int, cy: int, sx: int, sy: int, size: int = 24) -> None:
    """Draw a delicate carved temple corner bracket & lotus petal flourish."""
    gold_hi = (246, 217, 134, 245)
    gold_mid = (206, 160, 68, 235)
    # Outer L filigree + stepped temple notch
    p0 = (cx, cy + sy * size)
    p1 = (cx, cy + sy * 6)
    p2 = (cx + sx * 6, cy)
    p3 = (cx + sx * size, cy)
    draw.line([p0, p1, p2, p3], fill=gold_hi, width=3)
    draw.line([(cx + sx * 4, cy + sy * (size - 4)), (cx + sx * 4, cy + sy * 4), (cx + sx * (size - 4), cy + sy * 4)], fill=gold_mid, width=2)
    # Corner lotus diamond stud
    d = 5
    diamond = [
        (cx + sx * (7 + d), cy + sy * 7),
        (cx + sx * 7, cy + sy * (7 + d)),
        (cx + sx * (7 - d), cy + sy * 7),
        (cx + sx * 7, cy + sy * (7 - d)),
    ]
    draw.polygon(diamond, fill=gold_hi)


def make_ornate_panel(path: str, w: int = 256, h: int = 256) -> None:
    """Ornate dark obsidian-emerald temple tablet with double Surya gold borders & lotus corners."""
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    sdf = _rounded_rect_sdf(xx, yy, 6, 6, w - 7, h - 7, 16)
    fill_a = _aa_mask(sdf)

    # Rich vertical nocturnal obsidian-emerald / royal indigo depth gradient
    v = yy / float(h - 1)
    u = xx / float(w - 1)
    rad_glow = np.exp(-(((u - 0.5) ** 2) / 0.35 + ((v - 0.15) ** 2) / 0.25)) * 12.0
    damask = (np.sin(xx * 0.26 + yy * 0.26) * np.sin(xx * 0.26 - yy * 0.26)) * 3.0

    r = np.clip(14.0 + (1.0 - v) * 8.0 + rad_glow * 0.9 + damask, 8, 42)
    g = np.clip(22.0 + (1.0 - v) * 12.0 + rad_glow * 1.0 + damask, 14, 54)
    b = np.clip(24.0 + (1.0 - v) * 10.0 + rad_glow * 0.8 + damask, 16, 52)
    a = fill_a * 242.0

    # Inner dark recess + double carved Surya gold border
    outer_gold = _aa_stroke(sdf + 1.0, 1.6)
    inner_gold = _aa_stroke(sdf + 7.0, 0.9)
    top_spec = np.clip((1.0 - v * 2.2), 0.0, 1.0)

    gold_r = 212.0 + 36.0 * top_spec
    gold_g = 166.0 + 44.0 * top_spec
    gold_b = 72.0 + 52.0 * top_spec

    for stroke_m, strength in ((outer_gold, 0.96), (inner_gold, 0.70)):
        r = r * (1.0 - stroke_m * strength) + gold_r * (stroke_m * strength)
        g = g * (1.0 - stroke_m * strength) + gold_g * (stroke_m * strength)
        b = b * (1.0 - stroke_m * strength) + gold_b * (stroke_m * strength)
        a = np.maximum(a, stroke_m * 255.0)

    arr = np.stack([r, g, b, a], axis=-1).clip(0, 255).astype(np.uint8)
    img = Image.fromarray(arr, "RGBA")
    draw = ImageDraw.Draw(img, "RGBA")
    _draw_lotus_corner(draw, 11, 11, 1, 1, 26)
    _draw_lotus_corner(draw, w - 12, 11, -1, 1, 26)
    _draw_lotus_corner(draw, 11, h - 12, 1, -1, 26)
    _draw_lotus_corner(draw, w - 12, h - 12, -1, -1, 26)
    img.save(path)


def make_chapter_row_card(path: str, w: int = 256, h: int = 128) -> None:
    """Sleek royal chapter list card with carved gold frame and left crest pillar."""
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    sdf = _rounded_rect_sdf(xx, yy, 5, 5, w - 6, h - 6, 12)
    fill_a = _aa_mask(sdf)

    v = yy / float(h - 1)
    u = xx / float(w - 1)
    sheen = np.exp(-((u - 0.15) ** 2) / 0.20) * 14.0
    r = np.clip(20.0 + (1.0 - v) * 10.0 + sheen * 0.9, 12, 52)
    g = np.clip(34.0 + (1.0 - v) * 14.0 + sheen * 1.1, 22, 68)
    b = np.clip(31.0 + (1.0 - v) * 10.0 + sheen * 0.7, 20, 60)
    a = fill_a * 238.0

    # Left vertical Surya crest bar inside card
    crest = np.clip(1.0 - np.abs(xx - 12.0) / 3.0, 0.0, 1.0) * fill_a * np.clip(1.0 - np.abs(yy - h * 0.5) / (h * 0.36), 0.0, 1.0)
    border = _aa_stroke(sdf + 1.0, 1.4)

    gold_r, gold_g, gold_b = 224.0, 178.0, 82.0
    for m, st in ((border, 0.85), (crest, 0.92)):
        r = r * (1.0 - m * st) + gold_r * (m * st)
        g = g * (1.0 - m * st) + gold_g * (m * st)
        b = b * (1.0 - m * st) + gold_b * (m * st)
        a = np.maximum(a, m * 245.0)

    arr = np.stack([r, g, b, a], axis=-1).clip(0, 255).astype(np.uint8)
    Image.fromarray(arr, "RGBA").save(path)


def make_button_sprite(path: str, is_gold: bool, w: int = 256, h: int = 128) -> None:
    """Burnished royal gold button OR dark slate-obsidian temple button with gold border."""
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    sdf = _rounded_rect_sdf(xx, yy, 5, 5, w - 6, h - 6, 12)
    fill_a = _aa_mask(sdf)

    v = yy / float(h - 1)
    u = xx / float(w - 1)
    center_sheen = np.exp(-((u - 0.5) ** 2) / 0.25)

    if is_gold:
        # Rich antique saffron-gold metallic fill
        top_lit = np.clip(1.0 - v * 1.15, 0.0, 1.0)
        r = 166.0 + top_lit * 58.0 + center_sheen * 24.0
        g = 108.0 + top_lit * 56.0 + center_sheen * 18.0
        b = 28.0 + top_lit * 34.0 + center_sheen * 10.0
        rim_col = (255.0, 232.0, 154.0)
    else:
        # Dark slate-emerald carved button
        top_lit = np.clip(1.0 - v, 0.0, 1.0)
        r = 22.0 + top_lit * 14.0 + center_sheen * 8.0
        g = 36.0 + top_lit * 18.0 + center_sheen * 10.0
        b = 34.0 + top_lit * 15.0 + center_sheen * 8.0
        rim_col = (218.0, 174.0, 80.0)

    a = fill_a * 248.0
    outer_rim = _aa_stroke(sdf + 1.0, 1.5)
    inner_rim = _aa_stroke(sdf + 5.5, 0.75)

    for m, st in ((outer_rim, 0.95), (inner_rim, 0.50)):
        r = r * (1.0 - m * st) + rim_col[0] * (m * st)
        g = g * (1.0 - m * st) + rim_col[1] * (m * st)
        b = b * (1.0 - m * st) + rim_col[2] * (m * st)
        a = np.maximum(a, m * 255.0)

    arr = np.stack([r, g, b, a], axis=-1).clip(0, 255).astype(np.uint8)
    img = Image.fromarray(arr, "RGBA")
    draw = ImageDraw.Draw(img, "RGBA")
    # Small corner studs
    for sx, sy in ((14, 14), (w - 15, 14), (14, h - 15), (w - 15, h - 15)):
        draw.ellipse((sx - 2, sy - 2, sx + 2, sy + 2), fill=(252, 224, 140, 220))
    img.save(path)


def make_badge_pill(path: str, w: int = 256, h: int = 96) -> None:
    """Crisp dark obsidian pill with subtle gold double trim for objective counter / toast / prompts."""
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    sdf = _rounded_rect_sdf(xx, yy, 5, 5, w - 6, h - 6, 18)
    fill_a = _aa_mask(sdf)

    v = yy / float(h - 1)
    r = 12.0 + (1.0 - v) * 8.0
    g = 22.0 + (1.0 - v) * 10.0
    b = 22.0 + (1.0 - v) * 9.0
    a = fill_a * 234.0

    rim = _aa_stroke(sdf + 1.0, 1.4)
    r = r * (1.0 - rim * 0.92) + 224.0 * (rim * 0.92)
    g = g * (1.0 - rim * 0.92) + 180.0 * (rim * 0.92)
    b = b * (1.0 - rim * 0.92) + 84.0 * (rim * 0.92)
    a = np.maximum(a, rim * 250.0)

    arr = np.stack([r, g, b, a], axis=-1).clip(0, 255).astype(np.uint8)
    Image.fromarray(arr, "RGBA").save(path)


def make_vit_bar_frame(path: str, w: int = 512, h: int = 96) -> None:
    """Recessed obsidian temple trough with sculpted gold bezel for Vitality bar."""
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    sdf = _rounded_rect_sdf(xx, yy, 6, 6, w - 7, h - 7, 14)
    fill_a = _aa_mask(sdf)

    v = yy / float(h - 1)
    r = 10.0 + v * 6.0
    g = 15.0 + v * 7.0
    b = 14.0 + v * 6.0
    a = fill_a * 245.0

    rim = _aa_stroke(sdf + 1.0, 1.9)
    rim2 = _aa_stroke(sdf + 5.0, 0.8)
    for m, st in ((rim, 0.95), (rim2, 0.65)):
        r = r * (1.0 - m * st) + 228.0 * (m * st)
        g = g * (1.0 - m * st) + 182.0 * (m * st)
        b = b * (1.0 - m * st) + 82.0 * (m * st)
        a = np.maximum(a, m * 255.0)

    arr = np.stack([r, g, b, a], axis=-1).clip(0, 255).astype(np.uint8)
    Image.fromarray(arr, "RGBA").save(path)


def make_vit_bar_fill(path: str, w: int = 256, h: int = 64) -> None:
    """Luminous vermilion-crimson to saffron-gold vitality bar fill with glossy highlight."""
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    sdf = _rounded_rect_sdf(xx, yy, 2, 2, w - 3, h - 3, 8)
    fill_a = _aa_mask(sdf)

    u = xx / float(w - 1)
    v = yy / float(h - 1)
    gloss = np.exp(-(((v - 0.24) / 0.14) ** 2)) * 46.0
    bottom_shade = np.clip((v - 0.55) / 0.45, 0.0, 1.0) * 42.0

    r = np.clip(178.0 + u * 58.0 + gloss - bottom_shade, 90, 255)
    g = np.clip(36.0 + u * 96.0 + gloss * 0.9 - bottom_shade * 0.5, 16, 235)
    b = np.clip(28.0 + u * 24.0 + gloss * 0.45 - bottom_shade * 0.3, 14, 150)

    arr = np.stack([r, g, b, fill_a * 255.0], axis=-1).clip(0, 255).astype(np.uint8)
    Image.fromarray(arr, "RGBA").save(path)


def make_keycap_gold(path: str, w: int = 96, h: int = 96) -> None:
    """Raised antique gold keycap emblem for `[E]` interaction prompt."""
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    sdf = _rounded_rect_sdf(xx, yy, 4, 4, w - 5, h - 5, 14)
    fill_a = _aa_mask(sdf)

    v = yy / float(h - 1)
    r = 165.0 + (1.0 - v) * 55.0
    g = 115.0 + (1.0 - v) * 50.0
    b = 36.0 + (1.0 - v) * 28.0
    rim = _aa_stroke(sdf + 1.0, 1.8)
    r = r * (1.0 - rim * 0.9) + 255.0 * (rim * 0.9)
    g = g * (1.0 - rim * 0.9) + 236.0 * (rim * 0.9)
    b = b * (1.0 - rim * 0.9) + 160.0 * (rim * 0.9)

    arr = np.stack([r, g, b, np.maximum(fill_a * 245.0, rim * 255.0)], axis=-1).clip(0, 255).astype(np.uint8)
    Image.fromarray(arr, "RGBA").save(path)


def make_surya_crest(path: str, size: int = 192) -> None:
    """Sacred Solar Dynasty (Surya Vamsa) sun-and-lotus emblem medallion."""
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img, "RGBA")
    c = size * 0.5

    # Outer soft halo
    for rad, alpha in ((size * 0.45, 22), (size * 0.36, 38)):
        draw.ellipse((c - rad, c - rad, c + rad, c + rad), fill=(235, 185, 72, alpha))

    # 12 Solar rays
    for i in range(12):
        ang = math.radians(i * 30.0)
        perp = ang + math.pi * 0.5
        r_in = size * 0.24
        r_out = size * (0.44 if i % 2 == 0 else 0.37)
        half_w = size * (0.048 if i % 2 == 0 else 0.032)
        tip = (c + r_out * math.cos(ang), c + r_out * math.sin(ang))
        b1 = (c + r_in * math.cos(ang) + half_w * math.cos(perp), c + r_in * math.sin(ang) + half_w * math.sin(perp))
        b2 = (c + r_in * math.cos(ang) - half_w * math.cos(perp), c + r_in * math.sin(ang) - half_w * math.sin(perp))
        col = (242, 200, 96, 240) if i % 2 == 0 else (206, 154, 58, 225)
        draw.polygon([tip, b1, b2], fill=col)

    # Double golden rings + crimson-ruby core
    r1 = size * 0.24
    r2 = size * 0.17
    draw.ellipse((c - r1, c - r1, c + r1, c + r1), fill=(36, 22, 16, 245), outline=(246, 214, 126, 255), width=4)
    draw.ellipse((c - r2, c - r2, c + r2, c + r2), fill=(184, 42, 32, 245), outline=(232, 182, 78, 255), width=3)
    # Inner golden flame / bindu dot
    r3 = size * 0.065
    draw.ellipse((c - r3, c - r3, c + r3, c + r3), fill=(252, 226, 146, 255))

    img = img.filter(ImageFilter.GaussianBlur(radius=0.35))
    img.save(path)


def make_divider_ornament(path: str, w: int = 512, h: int = 48) -> None:
    """Tapering antique gold horizontal rule with center lotus diamond jewel."""
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img, "RGBA")
    cy = h // 2
    cx = w // 2

    for i in range(18, cx - 8):
        fade = 1.0 - (i / float(cx)) ** 1.35
        a = int(230 * fade)
        col = (232, 188, 86, a)
        draw.line([(cx - i, cy), (cx - i - 2, cy)], fill=col, width=2)
        draw.line([(cx + i, cy), (cx + i + 2, cy)], fill=col, width=2)

    # Center diamond lotus & flanking dots
    draw.polygon([(cx, cy - 9), (cx + 12, cy), (cx, cy + 9), (cx - 12, cy)], fill=(248, 218, 134, 255))
    draw.polygon([(cx, cy - 4), (cx + 5, cy), (cx, cy + 4), (cx - 5, cy)], fill=(188, 46, 36, 255))
    for off in (-20, 20):
        draw.ellipse((cx + off - 3, cy - 3, cx + off + 3, cy + 3), fill=(238, 194, 96, 235))

    img.save(path)


def make_bow_reticle(path: str, size: int = 128) -> None:
    """Delicate celestial archery crosshair (center gold pip + 4 tapered arrow ticks)."""
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img, "RGBA")
    c = size // 2

    # Crisp dark outline + bright Surya gold center pip
    draw.ellipse((c - 4, c - 4, c + 4, c + 4), fill=(252, 232, 158, 255), outline=(28, 20, 12, 200), width=2)
    gap, length = 14, 22
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        p0 = (c + dx * gap, c + dy * gap)
        p1 = (c + dx * (gap + length), c + dy * (gap + length))
        draw.line([p0, p1], fill=(24, 18, 12, 190), width=5)
        draw.line([p0, p1], fill=(248, 222, 134, 245), width=3)

    img.save(path)


def main() -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    make_ornate_panel(os.path.join(OUT_DIR, "UI_Panel_OrnateFrame.png"))
    make_chapter_row_card(os.path.join(OUT_DIR, "UI_Card_ChapterRow.png"))
    make_button_sprite(os.path.join(OUT_DIR, "UI_Button_RoyalGold.png"), is_gold=True)
    make_button_sprite(os.path.join(OUT_DIR, "UI_Button_RoyalSlate.png"), is_gold=False)
    make_badge_pill(os.path.join(OUT_DIR, "UI_Badge_Pill.png"))
    make_vit_bar_frame(os.path.join(OUT_DIR, "UI_Hud_VitBarFrame.png"))
    make_vit_bar_fill(os.path.join(OUT_DIR, "UI_Hud_VitBarFill.png"))
    make_keycap_gold(os.path.join(OUT_DIR, "UI_KeyCap_Gold.png"))
    make_surya_crest(os.path.join(OUT_DIR, "UI_Surya_Crest.png"))
    make_divider_ornament(os.path.join(OUT_DIR, "UI_Divider_Ornament.png"))
    make_bow_reticle(os.path.join(OUT_DIR, "UI_Bow_Reticle.png"))
    print("Generated 11 Ramayana UI sprites in", OUT_DIR)


if __name__ == "__main__":
    main()
