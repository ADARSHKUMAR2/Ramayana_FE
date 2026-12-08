#!/usr/bin/env python3
"""Generate stylized PBR albedo textures for Queen Kaikeyi matching reference portrait."""

import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter


OUT_DIR = os.path.join(
    os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
    "Assets", "Art", "Characters", "Kaikeyi", "Textures",
)


def make_skin_texture(path: str) -> None:
    w, h = 1024, 1024
    # Luminous warm porcelain-golden skin matching Queen Kaikeyi portrait
    base_rgb = (230, 178, 140)
    img = Image.new("RGBA", (w, h), (*base_rgb, 255))
    arr = np.array(img, dtype=np.float32)

    yy, xx = np.mgrid[0:h, 0:w]
    body_mask = xx < 512
    v_norm = 1.0 - (yy / float(h))
    u_body = xx / 512.0
    glow = np.exp(-((u_body - 0.5) ** 2) / 0.18) * 10.0
    shade = (v_norm - 0.45) * 16.0 + glow
    for c, boost in enumerate([1.0, 0.92, 0.84]):
        arr[:, :, c] = np.where(
            body_mask,
            np.clip(arr[:, :, c] + shade * boost, 90, 255),
            arr[:, :, c],
        )

    face_cx = 768.0
    face_mask = xx >= 512

    # Soft royal rose cheek tint & nose/chin light
    cheek_l = np.exp(-(((xx - (face_cx - 70)) ** 2 + (yy - 608) ** 2) / (2 * 38.0 ** 2)))
    cheek_r = np.exp(-(((xx - (face_cx + 70)) ** 2 + (yy - 608) ** 2) / (2 * 38.0 ** 2)))
    blush = (cheek_l + cheek_r) * 0.20
    arr[:, :, 0] = np.where(face_mask, np.clip(arr[:, :, 0] + blush * 46, 0, 255), arr[:, :, 0])
    arr[:, :, 1] = np.where(face_mask, np.clip(arr[:, :, 1] - blush * 42, 0, 255), arr[:, :, 1])
    arr[:, :, 2] = np.where(face_mask, np.clip(arr[:, :, 2] - blush * 36, 0, 255), arr[:, :, 2])

    nose_hi = np.exp(-(((xx - face_cx) ** 2) / (2 * 11.0 ** 2) + ((yy - 552) ** 2) / (2 * 58.0 ** 2)))
    chin_hi = np.exp(-(((xx - face_cx) ** 2) / (2 * 22.0 ** 2) + ((yy - 818) ** 2) / (2 * 18.0 ** 2)))
    hi = nose_hi * 18.0 + chin_hi * 11.0
    arr[:, :, 0] = np.where(face_mask, np.clip(arr[:, :, 0] + hi, 0, 255), arr[:, :, 0])
    arr[:, :, 1] = np.where(face_mask, np.clip(arr[:, :, 1] + hi * 0.9, 0, 255), arr[:, :, 1])
    arr[:, :, 2] = np.where(face_mask, np.clip(arr[:, :, 2] + hi * 0.8, 0, 255), arr[:, :, 2])

    img = Image.fromarray(arr.astype(np.uint8), "RGBA")
    draw = ImageDraw.Draw(img, "RGBA")

    # Fine Crimson Sindoor line & Round Royal Red Bindi
    draw.line([(face_cx, 286), (face_cx, 326)], fill=(192, 22, 22, 255), width=6)
    draw.ellipse((face_cx - 12, 422, face_cx + 12, 446), fill=(176, 18, 22, 255))

    # Sharp symmetrical arched royal eyebrows
    for sign in (-1, 1):
        pts = [
            (face_cx + sign * 24, 480),
            (face_cx + sign * 52, 461),
            (face_cx + sign * 82, 466),
            (face_cx + sign * 104, 482),
        ]
        draw.line(pts, fill=(22, 14, 14, 255), width=8, joint="curve")

    # Regal dark-brown eyes with winged kohl liner
    eye_y = 516
    for sign in (-1, 1):
        ex = int(face_cx + sign * 58)
        draw.ellipse((ex - 26, eye_y - 12, ex + 26, eye_y + 12), fill=(250, 248, 246, 255))
        draw.arc((ex - 28, eye_y - 20, ex + 28, eye_y + 7), start=190, end=350, fill=(138, 86, 66, 160), width=3)
        draw.ellipse((ex - 12, eye_y - 11, ex + 12, eye_y + 11), fill=(46, 26, 16, 255))
        draw.ellipse((ex - 6, eye_y - 6, ex + 6, eye_y + 6), fill=(12, 8, 8, 255))
        draw.ellipse((ex - 4, eye_y - 5, ex + 1, eye_y), fill=(255, 255, 255, 245))
        draw.arc((ex - 28, eye_y - 14, ex + 28, eye_y + 12), start=190, end=350, fill=(16, 10, 10, 255), width=6)
        draw.arc((ex - 24, eye_y - 9, ex + 24, eye_y + 13), start=20, end=160, fill=(40, 26, 24, 165), width=3)

    # Nostril shadows & poised rose-plum lips
    draw.ellipse((face_cx - 14, 644, face_cx - 6, 651), fill=(154, 96, 72, 150))
    draw.ellipse((face_cx + 6, 644, face_cx + 14, 651), fill=(154, 96, 72, 150))

    lip_y = 716
    draw.polygon(
        [
            (face_cx - 34, lip_y),
            (face_cx - 13, lip_y - 10),
            (face_cx, lip_y - 6),
            (face_cx + 13, lip_y - 10),
            (face_cx + 34, lip_y),
            (face_cx, lip_y + 4),
        ],
        fill=(176, 66, 74, 255),
    )
    draw.polygon(
        [
            (face_cx - 30, lip_y + 1),
            (face_cx + 30, lip_y + 1),
            (face_cx + 15, lip_y + 14),
            (face_cx, lip_y + 17),
            (face_cx - 15, lip_y + 14),
        ],
        fill=(206, 90, 94, 255),
    )
    draw.line([(face_cx - 35, lip_y - 1), (face_cx, lip_y + 3), (face_cx + 35, lip_y - 1)], fill=(120, 38, 46, 210), width=3)

    img = img.filter(ImageFilter.GaussianBlur(radius=0.4))
    img.save(path)


def make_hair_texture(path: str) -> None:
    """Rich dark espresso-black wavy royal locks."""
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    wave = np.sin(xx * 0.28 + np.sin(yy * 0.04) * 2.2) * 0.5 + 0.5
    fine = np.sin(xx * 0.85 + yy * 0.02) * 0.25 + 0.5
    r = np.clip(20.0 + wave * 18.0 + fine * 8.0, 10, 58)
    g = np.clip(14.0 + wave * 14.0 + fine * 6.0, 8, 46)
    b = np.clip(18.0 + wave * 15.0 + fine * 7.0, 10, 52)
    arr = np.stack([r, g, b, np.full_like(r, 255.0)], axis=-1).astype(np.uint8)
    Image.fromarray(arr, "RGBA").save(path)


def make_saree_texture(path: str) -> None:
    """Magenta-plum silk body (u < 0.64) + wide gold, indigo & crimson zari border (u >= 0.64)."""
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    u = xx / float(w)
    v = yy / float(h)

    shimmer = np.sin(u * 60.0 + v * 48.0) * 6.0 + np.sin(v * 90.0) * 4.0
    motif = ((np.sin(u * 95.0) * np.sin(v * 95.0)) > 0.72).astype(np.float32) * 28.0

    # Deep royal magenta-plum silk base
    r = 128.0 + shimmer + motif * 1.4
    g = 24.0 + shimmer * 0.4 + motif * 1.0
    b = 76.0 + shimmer * 0.6 + motif * 0.2

    # Wide ornate border strip (u >= 0.64)
    in_border = u >= 0.64
    ub = np.clip((u - 0.64) / 0.36, 0.0, 1.0)
    diag = (np.sin((ub * 28.0 + v * 52.0)) * np.sin((ub * 28.0 - v * 52.0))) > 0.25

    br = np.where(ub < 0.14, 212.0, np.where(ub < 0.68, np.where(diag, 224.0, 34.0), np.where(ub < 0.84, 154.0, 218.0)))
    bg = np.where(ub < 0.14, 168.0, np.where(ub < 0.68, np.where(diag, 178.0, 42.0), np.where(ub < 0.84, 26.0, 172.0)))
    bb = np.where(ub < 0.14, 52.0, np.where(ub < 0.68, np.where(diag, 56.0, 108.0), np.where(ub < 0.84, 58.0, 56.0)))

    r = np.clip(np.where(in_border, br, r), 0, 255)
    g = np.clip(np.where(in_border, bg, g), 0, 255)
    b = np.clip(np.where(in_border, bb, b), 0, 255)
    arr = np.stack([r, g, b, np.full_like(r, 255.0)], axis=-1).astype(np.uint8)
    Image.fromarray(arr, "RGBA").save(path)


def make_blouse_texture(path: str) -> None:
    """Royal indigo-sapphire brocade with gold motifs (u < 0.78) + gold/plum trim (u >= 0.78)."""
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    u = xx / float(w)
    v = yy / float(h)

    buti = ((np.sin(u * 85.0) * np.sin(v * 85.0)) > 0.76).astype(np.float32)
    weave = np.sin(u * 120.0) * 3.0 + np.sin(v * 120.0) * 3.0

    r = np.where(buti > 0.5, 214.0, 24.0 + weave)
    g = np.where(buti > 0.5, 168.0, 44.0 + weave)
    b = np.where(buti > 0.5, 56.0, 114.0 + weave * 1.3)

    in_cuff = u >= 0.78
    uc = np.clip((u - 0.78) / 0.22, 0.0, 1.0)
    dots = np.sin(v * 70.0) > 0.35
    cr = np.where(uc < 0.28, 220.0, np.where(uc < 0.72, np.where(dots, 218.0, 134.0), 220.0))
    cg = np.where(uc < 0.28, 174.0, np.where(uc < 0.72, np.where(dots, 168.0, 26.0), 174.0))
    cb = np.where(uc < 0.28, 52.0, np.where(uc < 0.72, np.where(dots, 56.0, 68.0), 52.0))

    r = np.clip(np.where(in_cuff, cr, r), 0, 255)
    g = np.clip(np.where(in_cuff, cg, g), 0, 255)
    b = np.clip(np.where(in_cuff, cb, b), 0, 255)
    arr = np.stack([r, g, b, np.full_like(r, 255.0)], axis=-1).astype(np.uint8)
    Image.fromarray(arr, "RGBA").save(path)


def make_ornaments_texture(path: str) -> None:
    """Antique gold (u < 0.45), lustrous pearls (0.45..0.68), rubies & emeralds (u >= 0.68)."""
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    u = xx / float(w)
    v = yy / float(h)

    grain = np.sin(u * 140.0) * np.cos(v * 140.0) * 14.0
    # Gold region
    r = 224.0 + grain
    g = 176.0 + grain * 0.8
    b = 62.0 + grain * 0.4

    # Pearl region (0.45 <= u < 0.68)
    pearl = (u >= 0.45) & (u < 0.68)
    p_hi = np.sin(v * 55.0) * 10.0
    r = np.where(pearl, 244.0 + p_hi, r)
    g = np.where(pearl, 238.0 + p_hi, g)
    b = np.where(pearl, 224.0 + p_hi, b)

    # Gem region: Ruby (v < 0.5) & Emerald (v >= 0.5)
    gem = u >= 0.68
    is_emerald = v >= 0.50
    gr = np.where(is_emerald, 24.0 + grain * 0.5, 192.0 + grain * 0.8)
    gg = np.where(is_emerald, 134.0 + grain * 0.8, 22.0 + grain * 0.3)
    gb = np.where(is_emerald, 58.0 + grain * 0.5, 38.0 + grain * 0.4)
    r = np.clip(np.where(gem, gr, r), 0, 255)
    g = np.clip(np.where(gem, gg, g), 0, 255)
    b = np.clip(np.where(gem, gb, b), 0, 255)

    arr = np.stack([r, g, b, np.full_like(r, 255.0)], axis=-1).astype(np.uint8)
    Image.fromarray(arr, "RGBA").save(path)


def main() -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    make_skin_texture(os.path.join(OUT_DIR, "Kaikeyi_Skin.png"))
    make_hair_texture(os.path.join(OUT_DIR, "Kaikeyi_Hair.png"))
    make_saree_texture(os.path.join(OUT_DIR, "Kaikeyi_Saree.png"))
    make_blouse_texture(os.path.join(OUT_DIR, "Kaikeyi_Blouse.png"))
    make_ornaments_texture(os.path.join(OUT_DIR, "Kaikeyi_Ornaments.png"))
    print("Generated 5 Queen Kaikeyi textures in", OUT_DIR)


if __name__ == "__main__":
    main()
