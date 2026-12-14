#!/usr/bin/env python3
"""Generate stylized PBR albedo textures for Ravana (King of Lanka) and Chandrahas Sword."""

import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Characters", "Ravana", "Textures")


def make_skin_texture(path: str) -> None:
    w, h = 1024, 1024
    # Slate ash-charcoal skin matching the Rakshasa Warrior reference
    base_rgb = (62.0, 67.0, 74.0)
    arr = np.zeros((h, w, 4), dtype=np.float32)
    arr[:, :, 0] = base_rgb[0]
    arr[:, :, 1] = base_rgb[1]
    arr[:, :, 2] = base_rgb[2]
    arr[:, :, 3] = 255.0

    yy, xx = np.mgrid[0:h, 0:w]
    body_mask = xx < 512

    # Body muscular shading matching Rakshasa torso tone (x: 0..512)
    v_norm = 1.0 - (yy / float(h))
    u_body = xx / 512.0
    chest_hi = np.exp(-((u_body - 0.5) ** 2) / 0.16) * 22.0
    ab_ribs = np.sin(v_norm * math.pi * 7.0) * np.exp(-((u_body - 0.5) ** 2) / 0.10) * 6.5
    shade = (v_norm - 0.45) * 20.0 + chest_hi + ab_ribs
    for c in range(3):
        arr[:, :, c] = np.where(body_mask, np.clip(arr[:, :, c] + shade, 26, 150), arr[:, :, c])

    # Strictly symmetrical Face UV (x: 512..1024, center at x = 768)
    face_cx = 768.0
    face_mask = xx >= 512
    dx_abs = np.abs(xx - face_cx)

    # Broad brow/cheek/nose highlights + orbital & jaw contour (100% symmetric)
    nose_hi = np.exp(-((dx_abs ** 2) / (2 * 20.0 ** 2) + ((yy - 565.0) ** 2) / (2 * 52.0 ** 2)))
    cheek_hi = np.exp(-(((dx_abs - 66.0) ** 2) / (2 * 30.0 ** 2) + ((yy - 608.0) ** 2) / (2 * 32.0 ** 2)))
    jaw_contour = np.exp(-(((dx_abs - 122.0) ** 2) / (2 * 30.0 ** 2) + ((yy - 735.0) ** 2) / (2 * 64.0 ** 2)))
    eye_socket = np.exp(-(((dx_abs - 56.0) ** 2) / (2 * 32.0 ** 2) + ((yy - 538.0) ** 2) / (2 * 24.0 ** 2)))

    hi = nose_hi * 24.0 + cheek_hi * 18.0 - jaw_contour * 16.0 - eye_socket * 14.0
    for c in range(3):
        arr[:, :, c] = np.where(face_mask, np.clip(arr[:, :, c] + hi, 26, 155), arr[:, :, c])

    img = Image.fromarray(arr.astype(np.uint8), "RGBA")
    draw = ImageDraw.Draw(img, "RGBA")
    cx = 768

    # Forehead white & red warrior Tilak matching Rakshasa (y = 376..458)
    draw.polygon([(cx - 13, 376), (cx + 13, 376), (cx + 10, 458), (cx - 10, 458)], fill=(238, 240, 244, 255))
    draw.line([(cx, 380), (cx, 454)], fill=(208, 32, 24, 255), width=8)

    # Heavy fierce furrowed brows angled sharply inward toward bridge (y ~ 482..512)
    for sign in (-1, 1):
        pts = [(cx + sign * 18, 512), (cx + sign * 48, 488), (cx + sign * 84, 480), (cx + sign * 110, 494)]
        draw.line(pts, fill=(14, 14, 18, 255), width=15, joint="curve")

    # Glowing fiery amber-orange demonic eyes matching Rakshasa (y = 538, cx ± 54)
    eye_y = 538
    for sign in (-1, 1):
        ex = cx + sign * 54
        draw.ellipse((ex - 26, eye_y - 12, ex + 26, eye_y + 12), fill=(26, 14, 14, 255))
        draw.ellipse((ex - 21, eye_y - 9, ex + 21, eye_y + 9), fill=(232, 82, 22, 255))
        draw.ellipse((ex - 11, eye_y - 8, ex + 11, eye_y + 8), fill=(255, 196, 48, 255))
        draw.ellipse((ex - 5, eye_y - 5, ex + 5, eye_y + 5), fill=(24, 10, 8, 255))

    # Broad flared nostrils (y = 644)
    draw.ellipse((cx - 22, 636, cx - 8, 650), fill=(22, 24, 28, 215))
    draw.ellipse((cx + 8, 636, cx + 22, 650), fill=(22, 24, 28, 215))

    # Sculpted Dark Beard framing jawline & chin
    draw.polygon(
        [
            (cx - 108, 692), (cx - 116, 770), (cx - 72, 858), (cx, 890),
            (cx + 72, 858), (cx + 116, 770), (cx + 108, 692),
            (cx + 82, 748), (cx + 46, 776), (cx, 782), (cx - 46, 776), (cx - 82, 748),
        ],
        fill=(18, 16, 20, 255),
    )

    # Fierce roaring open mouth with sharp white fangs (y = 706..772) matching Rakshasa
    draw.polygon(
        [(cx - 52, 718), (cx - 24, 706), (cx + 24, 706), (cx + 52, 718), (cx + 42, 770), (cx - 42, 770)],
        fill=(62, 16, 18, 255),
    )
    for tx in range(-28, 29, 14):
        draw.rectangle((cx + tx - 5, 708, cx + tx + 5, 724), fill=(244, 240, 232, 255))
        draw.rectangle((cx + tx - 5, 754, cx + tx + 5, 767), fill=(238, 234, 226, 255))
    for sign in (-1, 1):
        fx = cx + sign * 35
        draw.polygon([(fx - 8, 710), (fx + 8, 710), (fx + sign * 2, 746)], fill=(252, 248, 240, 255))
        draw.polygon([(fx - 7, 768), (fx + 7, 768), (fx + sign * 2, 738)], fill=(248, 244, 236, 255))

    # Bold royal handlebar mustache above fanged mouth (100% symmetric!)
    for sign in (-1, 1):
        pts_m = [(cx + sign * 4, 684), (cx + sign * 32, 678), (cx + sign * 62, 694), (cx + sign * 84, 710), (cx + sign * 98, 694)]
        draw.line(pts_m, fill=(14, 14, 18, 255), width=18, joint="curve")

    img = img.filter(ImageFilter.GaussianBlur(radius=0.35))
    img.save(path)


def make_hair_texture(path: str) -> None:
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    wave = np.sin(xx * 0.14 + np.sin(yy * 0.05) * 2.5) * 0.5 + 0.5
    fine = np.sin(xx * 0.42 + yy * 0.03) * 0.5 + 0.5
    arr = np.zeros((h, w, 4), dtype=np.uint8)
    arr[:, :, 0] = np.clip(18 + wave * 16 + fine * 8, 0, 255).astype(np.uint8)
    arr[:, :, 1] = np.clip(14 + wave * 12 + fine * 6, 0, 255).astype(np.uint8)
    arr[:, :, 2] = np.clip(20 + wave * 16 + fine * 8, 0, 255).astype(np.uint8)
    arr[:, :, 3] = 255
    Image.fromarray(arr, "RGBA").save(path)


def make_dhoti_texture(path: str) -> None:
    """Imperial Lanka Purple Silk (x: 0..640) + Crimson & Gold Brocade Sash/Trim (x: 640..1024)."""
    w, h = 1024, 1024
    yy, xx = np.mgrid[0:h, 0:w]
    folds = np.sin(xx * 0.06 + np.sin(yy * 0.015) * 1.3) * 0.5 + 0.5
    motif = (np.sin(xx * 0.14) * np.cos(yy * 0.10)) > 0.35

    purple_mask = xx < 640
    # Royal deep purple silk
    r_p = 74 + folds * 36 + motif * 28
    g_p = 20 + folds * 16 + motif * 16
    b_p = 102 + folds * 48 + motif * 18

    # Crimson & Gold Waist Sash / Front Patka Band
    u_b = np.maximum(0.0, (xx - 640) / 384.0)
    edge_gold = (u_b < 0.14) | (u_b > 0.86)
    r_s = np.where(edge_gold, 242, np.where(motif, 232, 168))
    g_s = np.where(edge_gold, 192, np.where(motif, 174, 24))
    b_s = np.where(edge_gold, 56, np.where(motif, 52, 34))

    r = np.where(purple_mask, r_p, r_s)
    g = np.where(purple_mask, g_p, g_s)
    b = np.where(purple_mask, b_p, b_s)
    arr = np.stack([
        np.clip(r, 0, 255).astype(np.uint8),
        np.clip(g, 0, 255).astype(np.uint8),
        np.clip(b, 0, 255).astype(np.uint8),
        np.full((h, w), 255, dtype=np.uint8),
    ], axis=-1)
    Image.fromarray(arr, "RGBA").save(path)


def make_cape_texture(path: str) -> None:
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    folds = np.sin(xx * 0.09 + yy * 0.02) * 0.5 + 0.5
    border = (xx < 32) | (xx > 480) | (yy > 470)
    r = np.where(border, 236, 128 + folds * 42)
    g = np.where(border, 182, 22 + folds * 14)
    b = np.where(border, 46, 56 + folds * 24)
    arr = np.stack([
        np.clip(r, 0, 255).astype(np.uint8),
        np.clip(g, 0, 255).astype(np.uint8),
        np.clip(b, 0, 255).astype(np.uint8),
        np.full((h, w), 255, dtype=np.uint8),
    ], axis=-1)
    Image.fromarray(arr, "RGBA").save(path)


def make_gold_armor_texture(path: str) -> None:
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    engraving = (np.sin(xx * 0.16) * np.cos(yy * 0.16)) > 0.32
    sheen = np.sin(xx * 0.05 + yy * 0.04) * 16.0
    # Left half: bright Lanka royal gold, Right half: ruby/crimson jewel inlays + dark bronze shadow
    jewel = (xx >= 256) & ((np.abs((xx % 128) - 64) + np.abs((yy % 128) - 64)) < 22)
    r = np.where(jewel, 212, 234 - engraving * 32 + sheen)
    g = np.where(jewel, 32, 184 - engraving * 36 + sheen)
    b = np.where(jewel, 38, 52 - engraving * 14 + sheen * 0.4)
    arr = np.stack([
        np.clip(r, 0, 255).astype(np.uint8),
        np.clip(g, 0, 255).astype(np.uint8),
        np.clip(b, 0, 255).astype(np.uint8),
        np.full((h, w), 255, dtype=np.uint8),
    ], axis=-1)
    Image.fromarray(arr, "RGBA").save(path)


def make_weapon_texture(path: str) -> None:
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    # Left half (x < 256): gleaming etched Chandrahas steel blade; Right half: ornate gold hilt
    blade_mask = xx < 256
    wave = np.sin(yy * 0.22 + xx * 0.15) * 10.0
    r = np.where(blade_mask, 218 + wave, 238 + wave)
    g = np.where(blade_mask, 226 + wave, 188 + wave)
    b = np.where(blade_mask, 238 + wave, 56 + wave * 0.4)
    arr = np.stack([
        np.clip(r, 0, 255).astype(np.uint8),
        np.clip(g, 0, 255).astype(np.uint8),
        np.clip(b, 0, 255).astype(np.uint8),
        np.full((h, w), 255, dtype=np.uint8),
    ], axis=-1)
    Image.fromarray(arr, "RGBA").save(path)


def main() -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    make_skin_texture(os.path.join(OUT_DIR, "Ravana_Skin.png"))
    make_hair_texture(os.path.join(OUT_DIR, "Ravana_Hair.png"))
    make_dhoti_texture(os.path.join(OUT_DIR, "Ravana_Dhoti.png"))
    make_cape_texture(os.path.join(OUT_DIR, "Ravana_Cape.png"))
    make_gold_armor_texture(os.path.join(OUT_DIR, "Ravana_GoldArmor.png"))
    make_weapon_texture(os.path.join(OUT_DIR, "Ravana_Chandrahas.png"))
    print(f"Generated 6 Ravana textures in {OUT_DIR}")


if __name__ == "__main__":
    main()
