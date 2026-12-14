#!/usr/bin/env python3
"""Generate PBR albedo textures for the Mithila Palace (Janaki Mandir exterior + carved colonnade interior)."""

import os
import numpy as np
from PIL import Image, ImageDraw

ROOT_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Environment", "MithilaPalace", "Textures")


def ensure_dir(path: str) -> None:
    os.makedirs(path, exist_ok=True)


def make_ivory_marble(path: str) -> None:
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    vein = np.sin(xx * 0.03 + np.sin(yy * 0.04) * 2.2) * 0.5 + 0.5
    brick_y = (yy % 128) < 4
    brick_x = ((xx + ((yy // 128) % 2) * 128) % 256) < 4
    seam = brick_x | brick_y
    arr = np.zeros((h, w, 4), dtype=np.uint8)
    base_r = np.clip(240 - vein * 12 - seam * 22, 0, 255)
    base_g = np.clip(234 - vein * 13 - seam * 24, 0, 255)
    base_b = np.clip(222 - vein * 14 - seam * 26, 0, 255)
    arr[:, :, 0] = base_r.astype(np.uint8)
    arr[:, :, 1] = base_g.astype(np.uint8)
    arr[:, :, 2] = base_b.astype(np.uint8)
    arr[:, :, 3] = 255
    Image.fromarray(arr, "RGBA").save(path)


def make_checkered_floor(path: str) -> None:
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    # Diagonal rotated marble diamonds matching colonnade reference image
    u_rot = (xx + yy) / 128.0
    v_rot = (xx - yy) / 128.0
    tile_id = (np.floor(u_rot).astype(np.int32) + np.floor(v_rot).astype(np.int32)) & 1
    grout = (np.abs(u_rot - np.round(u_rot)) < 0.035) | (np.abs(v_rot - np.round(v_rot)) < 0.035)
    vein = np.sin(xx * 0.05 + yy * 0.04) * 6.0

    r = np.where(tile_id == 0, 232.0 + vein, 44.0 + vein * 0.4)
    g = np.where(tile_id == 0, 224.0 + vein, 46.0 + vein * 0.4)
    b = np.where(tile_id == 0, 210.0 + vein, 50.0 + vein * 0.4)

    r = np.where(grout, 155.0, r)
    g = np.where(grout, 138.0, g)
    b = np.where(grout, 118.0, b)

    arr = np.stack([
        np.clip(r, 0, 255).astype(np.uint8),
        np.clip(g, 0, 255).astype(np.uint8),
        np.clip(b, 0, 255).astype(np.uint8),
        np.full((h, w), 255, dtype=np.uint8),
    ], axis=-1)
    Image.fromarray(arr, "RGBA").save(path)


def make_sandstone_carved(path: str) -> None:
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    flute = np.sin(xx * 0.24) * 0.5 + 0.5
    band = (np.abs((yy % 256) - 24) < 10) | (np.abs((yy % 256) - 232) < 10)
    motif = (np.sin(xx * 0.16) * np.cos(yy * 0.16)) > 0.35

    r = 216.0 - flute * 22.0 + band * 14.0 - motif * 16.0
    g = 178.0 - flute * 20.0 - band * 10.0 - motif * 18.0
    b = 124.0 - flute * 16.0 - band * 16.0 - motif * 14.0

    arr = np.stack([
        np.clip(r, 0, 255).astype(np.uint8),
        np.clip(g, 0, 255).astype(np.uint8),
        np.clip(b, 0, 255).astype(np.uint8),
        np.full((h, w), 255, dtype=np.uint8),
    ], axis=-1)
    Image.fromarray(arr, "RGBA").save(path)


def make_terracotta_trim(path: str) -> None:
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    ornament = (np.sin(xx * 0.14) * np.cos(yy * 0.14)) > 0.3
    border = (yy % 128) < 10

    r = np.where(border, 232, np.where(ornament, 206, 172))
    g = np.where(border, 178, np.where(ornament, 98, 68))
    b = np.where(border, 76, np.where(ornament, 64, 52))

    arr = np.stack([r.astype(np.uint8), g.astype(np.uint8), b.astype(np.uint8), np.full((h, w), 255, dtype=np.uint8)], axis=-1)
    Image.fromarray(arr, "RGBA").save(path)


def make_emerald_trim(path: str) -> None:
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    # Iconic Janaki Mandir ribbed white domes with subtle emerald-green vertical ribs & cornice band
    rib_stripe = (np.sin(xx * 0.196) > 0.45)
    band = (yy % 128) < 16
    r = np.where(band, 46, np.where(rib_stripe, 56, 238))
    g = np.where(band, 138, np.where(rib_stripe, 146, 236))
    b = np.where(band, 102, np.where(rib_stripe, 110, 228))
    arr = np.stack([
        r.astype(np.uint8),
        g.astype(np.uint8),
        b.astype(np.uint8),
        np.full((h, w), 255, dtype=np.uint8),
    ], axis=-1)
    Image.fromarray(arr, "RGBA").save(path)


def make_gold_brass(path: str) -> None:
    w, h = 256, 256
    yy, xx = np.mgrid[0:h, 0:w]
    sheen = np.sin(xx * 0.08 + yy * 0.06) * 14.0
    arr = np.stack([
        np.clip(236 + sheen, 0, 255).astype(np.uint8),
        np.clip(186 + sheen, 0, 255).astype(np.uint8),
        np.clip(62 + sheen * 0.5, 0, 255).astype(np.uint8),
        np.full((h, w), 255, dtype=np.uint8),
    ], axis=-1)
    Image.fromarray(arr, "RGBA").save(path)


def make_jali_saffron(path: str) -> None:
    w, h = 512, 512
    img = Image.new("RGBA", (w, h), (220, 174, 72, 255))
    draw = ImageDraw.Draw(img)
    # Left half: carved dark lattice jali window panel
    draw.rectangle([0, 0, 255, 511], fill=(224, 186, 92, 255))
    for gx in range(16, 248, 28):
        for gy in range(16, 496, 28):
            draw.polygon([(gx, gy - 9), (gx + 9, gy), (gx, gy + 9), (gx - 9, gy)], fill=(54, 38, 28, 255))
    # Right half: bright saffron festival flag cloth
    draw.rectangle([256, 0, 511, 511], fill=(244, 118, 24, 255))
    draw.rectangle([256, 0, 276, 511], fill=(246, 202, 72, 255))
    img.save(path)


def main() -> None:
    ensure_dir(OUT_DIR)
    make_ivory_marble(os.path.join(OUT_DIR, "Mithila_IvoryMarble.png"))
    make_checkered_floor(os.path.join(OUT_DIR, "Mithila_CheckeredFloor.png"))
    make_sandstone_carved(os.path.join(OUT_DIR, "Mithila_SandstoneCarved.png"))
    make_terracotta_trim(os.path.join(OUT_DIR, "Mithila_TerracottaTrim.png"))
    make_emerald_trim(os.path.join(OUT_DIR, "Mithila_EmeraldTrim.png"))
    make_gold_brass(os.path.join(OUT_DIR, "Mithila_GoldBrass.png"))
    make_jali_saffron(os.path.join(OUT_DIR, "Mithila_JaliSaffron.png"))
    print(f"Generated 7 Mithila Palace textures in {OUT_DIR}")


if __name__ == "__main__":
    main()
