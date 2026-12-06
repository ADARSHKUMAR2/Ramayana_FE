#!/usr/bin/env python3
"""Generate stylized PBR albedo textures for the Ayodhya Royal Palace matching reference images."""

import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter


OUT_DIR = os.path.join(
    os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
    "Assets", "Art", "Environment", "AyodhyaPalace", "Textures"
)


def make_sandstone_texture(path: str) -> None:
    """Warm carved Rajasthani/Ayodhya golden sandstone with ashlar masonry & floral carving band."""
    w, h = 1024, 1024
    yy, xx = np.mgrid[0:h, 0:w]
    grain = np.sin(xx * 0.08 + yy * 0.03) * 6 + np.sin(xx * 0.25) * 3
    r = 214 + grain
    g = 178 + grain * 0.85
    b = 128 + grain * 0.65

    # Ashlar block mortar lines (left half u < 0.72)
    row = (yy // 64)
    col_off = (row % 2) * 64
    h_mortar = (yy % 64) < 3
    v_mortar = ((xx + col_off) % 128) < 3
    mortar = (xx < 736) & (h_mortar | v_mortar)
    r = np.where(mortar, 174, r)
    g = np.where(mortar, 140, g)
    b = np.where(mortar, 96, b)

    # Carved filigree relief band (x >= 736)
    carve = xx >= 736
    motif = (np.sin((xx - 736) * 0.16) * np.cos(yy * 0.16)) > 0.18
    border = (np.abs(((xx - 736) % 96) - 48) < 6)
    r = np.where(carve, np.where(motif | border, 232, 184), r)
    g = np.where(carve, np.where(motif | border, 198, 148), g)
    b = np.where(carve, np.where(motif | border, 144, 100), b)

    arr = np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255), np.full_like(r, 255)], axis=-1)
    Image.fromarray(arr.astype(np.uint8), "RGBA").save(path)


def make_marble_texture(path: str) -> None:
    """Inlaid cream-white marble floor & courtyard geometric paving."""
    w, h = 1024, 1024
    yy, xx = np.mgrid[0:h, 0:w]
    vein = np.sin(xx * 0.035 + np.sin(yy * 0.02) * 3.0) * 6.0
    r = 238 + vein
    g = 228 + vein * 0.9
    b = 208 + vein * 0.8

    # Subtle sandstone/ochre geometric tile inlays
    gx = xx % 128
    gy = yy % 128
    tile_seam = (gx < 3) | (gy < 3)
    inlay_diamond = (np.abs(gx - 64) + np.abs(gy - 64)) < 16
    inlay_border = ((gx >= 12) & (gx <= 16)) | ((gy >= 12) & (gy <= 16))
    r = np.where(tile_seam, 196, np.where(inlay_diamond, 206, np.where(inlay_border, 220, r)))
    g = np.where(tile_seam, 176, np.where(inlay_diamond, 172, np.where(inlay_border, 196, g)))
    b = np.where(tile_seam, 148, np.where(inlay_diamond, 124, np.where(inlay_border, 160, b)))

    arr = np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255), np.full_like(r, 255)], axis=-1)
    Image.fromarray(arr.astype(np.uint8), "RGBA").save(path)


def make_wood_door_texture(path: str) -> None:
    """Carved teakwood fort/palace door with iron grid straps and sunburst brass bosses (Image 4)."""
    w, h = 1024, 1024
    yy, xx = np.mgrid[0:h, 0:w]
    grain = np.sin(yy * 0.14 + np.sin(xx * 0.08) * 1.6) * 10 + np.sin(xx * 0.35) * 4
    r = 102 + grain
    g = 62 + grain * 0.7
    b = 34 + grain * 0.45

    # Iron grid straps (4x6 grid panels matching Image 4!)
    strap_x = (xx % 256) < 20
    strap_y = (yy % 170) < 18
    iron = strap_x | strap_y
    r = np.where(iron, 48 + grain * 0.3, r)
    g = np.where(iron, 46 + grain * 0.3, g)
    b = np.where(iron, 48 + grain * 0.3, b)

    img = Image.fromarray(np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255), np.full_like(r, 255)], axis=-1).astype(np.uint8), "RGBA")
    draw = ImageDraw.Draw(img, "RGBA")

    # Sunburst brass bosses centered in each wood panel
    for row in range(6):
        cy = row * 170 + 94
        for col in range(4):
            cx = col * 256 + 138
            # Starburst spikes
            for k in range(16):
                ang = k * math.pi / 8.0
                x1 = cx + math.cos(ang) * 44
                y1 = cy + math.sin(ang) * 44
                draw.line([(cx, cy), (x1, y1)], fill=(198, 152, 52, 255), width=4)
            draw.ellipse((cx - 34, cy - 34, cx + 34, cy + 34), fill=(182, 138, 44, 255), outline=(92, 66, 20, 255), width=3)
            draw.ellipse((cx - 22, cy - 22, cx + 14, cy + 14), fill=(238, 198, 92, 255))
            draw.ellipse((cx - 6, cy - 6, cx + 6, cy + 6), fill=(112, 82, 26, 255))

    # Iron rivets along grid intersections
    for row in range(6):
        ry = row * 170 + 9
        for col in range(4):
            rx = col * 256 + 10
            draw.ellipse((rx - 6, ry - 6, rx + 6, ry + 6), fill=(82, 80, 82, 255))

    img.save(path)


def make_gold_texture(path: str) -> None:
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    emboss = np.sin(xx * 0.20) * np.sin(yy * 0.20) * 0.5 + 0.5
    r = 224 + emboss * 28
    g = 172 + emboss * 44
    b = 42 + emboss * 32
    arr = np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255), np.full_like(r, 255)], axis=-1)
    Image.fromarray(arr.astype(np.uint8), "RGBA").save(path)


def make_crimson_carpet_texture(path: str) -> None:
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    weave = np.sin(xx * 0.14) * np.sin(yy * 0.14) * 10
    r = 152 + weave
    g = 18 + weave * 0.3
    b = 22 + weave * 0.3

    # Ornate golden border along edges (x < 68 or x > 444)
    border = (xx < 68) | (xx > 444)
    inner_line = ((xx >= 78) & (xx <= 88)) | ((xx >= 424) & (xx <= 434))
    motif = (np.sin(xx * 0.22) * np.cos(yy * 0.22)) > 0.25
    r = np.where(border | inner_line, 232, np.where(motif, 182, r))
    g = np.where(border | inner_line, 180, np.where(motif, 72, g))
    b = np.where(border | inner_line, 44, np.where(motif, 24, b))

    arr = np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255), np.full_like(r, 255)], axis=-1)
    Image.fromarray(arr.astype(np.uint8), "RGBA").save(path)


def make_water_texture(path: str) -> None:
    """Rich fountain water with floating orange marigold & pink lotus petals (Image 3)."""
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    ripple = np.sin(np.sqrt((xx - 256) ** 2 + (yy - 256) ** 2) * 0.14) * 14
    r = 46 + ripple
    g = 112 + ripple * 1.1
    b = 128 + ripple * 1.2
    img = Image.fromarray(np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255), np.full_like(r, 235)], axis=-1).astype(np.uint8), "RGBA")
    draw = ImageDraw.Draw(img, "RGBA")

    rng = np.random.default_rng(108)
    for _ in range(95):
        px = int(rng.integers(24, 488))
        py = int(rng.integers(24, 488))
        dist = math.hypot(px - 256, py - 256)
        if dist < 50 or dist > 235:
            continue
        col = (244, 154, 24, 255) if rng.random() < 0.6 else (238, 92, 138, 255)
        rad = int(rng.integers(4, 9))
        draw.ellipse((px - rad, py - rad, px + rad, py + rad), fill=col)

    img = img.filter(ImageFilter.GaussianBlur(radius=0.3))
    img.save(path)


def make_props_npc_texture(path: str) -> None:
    """Atlas for Foliage, Lantern Glow, Static Palace NPCs (Guards, Courtiers, Maidens).
    Quadrants (PIL coords):
      - (x<256, y<256): Lush Courtyard Palm Green
      - (x>=256, y<256): Warm Glowing Lantern Amber Glass
      - (x<128, y>=256): Warm Wheatish Skin
      - (128<=x<256, y>=256): Dark Hair / Beard
      - (256<=x<384, y>=256): Royal Saffron-Orange Robe / Saree
      - (384<=x<512, y>=256): Royal Teal-Blue / Cream Robe
    """
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    arr = np.zeros((h, w, 4), dtype=np.float32)
    arr[:, :, 3] = 255.0

    # Top-Left: Palm Foliage
    tl = (xx < 256) & (yy < 256)
    vein = np.sin(xx * 0.25 + yy * 0.12) * 18
    arr[tl, 0] = 44 + vein[tl]
    arr[tl, 1] = 116 + vein[tl] * 1.2
    arr[tl, 2] = 36 + vein[tl] * 0.6

    # Top-Right: Warm Glowing Lantern Amber
    tr = (xx >= 256) & (yy < 256)
    glow = np.sin(yy * 0.08) * 16
    arr[tr, 0] = 252
    arr[tr, 1] = 196 + glow[tr]
    arr[tr, 2] = 84 + glow[tr]

    # Bottom-Left 1: Warm NPC Skin
    b1 = (xx < 128) & (yy >= 256)
    arr[b1, 0], arr[b1, 1], arr[b1, 2] = 216, 164, 124

    # Bottom-Left 2: Dark Hair / Mustache
    b2 = (xx >= 128) & (xx < 256) & (yy >= 256)
    arr[b2, 0], arr[b2, 1], arr[b2, 2] = 28, 22, 22

    # Bottom-Right 1: Saffron-Orange Royal Robes
    b3 = (xx >= 256) & (xx < 384) & (yy >= 256)
    fold = np.sin(xx * 0.2) * 16
    arr[b3, 0] = 224 + fold[b3]
    arr[b3, 1] = 114 + fold[b3]
    arr[b3, 2] = 28

    # Bottom-Right 2: Royal Cream-Teal Robes
    b4 = (xx >= 384) & (yy >= 256)
    arr[b4, 0] = 48 + fold[b4]
    arr[b4, 1] = 118 + fold[b4]
    arr[b4, 2] = 132 + fold[b4]

    Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA").save(path)


def main() -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    make_sandstone_texture(os.path.join(OUT_DIR, "Palace_Sandstone.png"))
    make_marble_texture(os.path.join(OUT_DIR, "Palace_Marble.png"))
    make_wood_door_texture(os.path.join(OUT_DIR, "Palace_WoodDoor.png"))
    make_gold_texture(os.path.join(OUT_DIR, "Palace_Gold.png"))
    make_crimson_carpet_texture(os.path.join(OUT_DIR, "Palace_CrimsonCarpet.png"))
    make_water_texture(os.path.join(OUT_DIR, "Palace_WaterFountain.png"))
    make_props_npc_texture(os.path.join(OUT_DIR, "Palace_PropsNPC.png"))
    print("Generated 7 Ayodhya Palace textures in", OUT_DIR)


if __name__ == "__main__":
    main()
