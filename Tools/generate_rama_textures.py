#!/usr/bin/env python3
"""Generate stylized low-poly PBR albedo textures for Lord Rama, Kodanda Bow, Arrow, and Quiver."""

import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter


OUT_DIR = os.path.join(
    os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
    "Assets", "Art", "Characters", "Rama", "Textures"
)


def make_skin_texture(path: str) -> None:
    w, h = 1024, 1024
    # Base sky-blue / azure skin matching reference image
    img = Image.new("RGBA", (w, h), (108, 174, 248, 255))
    arr = np.array(img, dtype=np.float32)

    # Left half (x: 0..512): body skin subtle vertical & rim-like shading
    yy, xx = np.mgrid[0:h, 0:w]
    body_mask = xx < 512
    # Gentle warm highlight toward top/center of body UV
    v_norm = 1.0 - (yy / float(h))
    u_body = xx / 512.0
    chest_glow = np.exp(-((u_body - 0.5) ** 2) / 0.16) * 18.0
    shade = (v_norm - 0.45) * 26.0 + chest_glow
    for c, boost in enumerate([0.75, 0.90, 1.05]):
        arr[:, :, c] = np.where(
            body_mask,
            np.clip(arr[:, :, c] + shade * boost, 45, 255),
            arr[:, :, c],
        )

    # --- Perfectly symmetrical Face UV shading (x: 512..1024, front center at x=768) ---
    face_cx = 768.0
    face_mask = xx >= 512
    dx_abs = np.abs(xx - face_cx)

    cheek_warm = np.exp(-(((dx_abs - 72.0) ** 2) / (2 * 34.0 ** 2) + ((yy - 636.0) ** 2) / (2 * 32.0 ** 2)))
    jaw_contour = np.exp(-(((dx_abs - 125.0) ** 2) / (2 * 30.0 ** 2) + ((yy - 735.0) ** 2) / (2 * 65.0 ** 2)))
    eye_socket = np.exp(-(((dx_abs - 58.0) ** 2) / (2 * 34.0 ** 2) + ((yy - 538.0) ** 2) / (2 * 26.0 ** 2)))

    arr[:, :, 0] = np.where(face_mask, np.clip(arr[:, :, 0] + cheek_warm * 50.0 - jaw_contour * 18.0 - eye_socket * 14.0, 45, 255), arr[:, :, 0])
    arr[:, :, 1] = np.where(face_mask, np.clip(arr[:, :, 1] - cheek_warm * 4.0 - jaw_contour * 18.0 - eye_socket * 14.0, 45, 255), arr[:, :, 1])
    arr[:, :, 2] = np.where(face_mask, np.clip(arr[:, :, 2] - cheek_warm * 10.0 - jaw_contour * 12.0 - eye_socket * 10.0, 45, 255), arr[:, :, 2])

    nose_hi = np.exp(-((dx_abs ** 2) / (2 * 10.0 ** 2) + ((yy - 575.0) ** 2) / (2 * 56.0 ** 2)))
    chin_hi = np.exp(-((dx_abs ** 2) / (2 * 24.0 ** 2) + ((yy - 825.0) ** 2) / (2 * 20.0 ** 2)))
    face_hi = nose_hi * 20.0 + chin_hi * 14.0
    arr[:, :, 0] = np.where(face_mask, np.clip(arr[:, :, 0] + face_hi * 0.85, 0, 255), arr[:, :, 0])
    arr[:, :, 1] = np.where(face_mask, np.clip(arr[:, :, 1] + face_hi * 1.0, 0, 255), arr[:, :, 1])
    arr[:, :, 2] = np.where(face_mask, np.clip(arr[:, :, 2] + face_hi * 0.75, 0, 255), arr[:, :, 2])

    img = Image.fromarray(arr.astype(np.uint8), "RGBA")
    draw = ImageDraw.Draw(img, "RGBA")

    # Forehead Vaishnava Tilak (U-shaped white + central red stroke) -> y = 376..456
    tilak_cx = 768
    draw.line([(tilak_cx - 12, 376), (tilak_cx - 9, 444), (tilak_cx, 456)], fill=(246, 248, 255, 255), width=7)
    draw.line([(tilak_cx + 12, 376), (tilak_cx + 9, 444), (tilak_cx, 456)], fill=(246, 248, 255, 255), width=7)
    draw.ellipse((tilak_cx - 10, 444, tilak_cx + 10, 460), fill=(246, 248, 255, 255))
    draw.polygon(
        [(tilak_cx - 5, 374), (tilak_cx + 5, 374), (tilak_cx + 3, 442), (tilak_cx - 3, 442)],
        fill=(108, 174, 248, 255),
    )
    draw.line([(tilak_cx, 382), (tilak_cx, 448)], fill=(214, 36, 26, 255), width=6)
    draw.ellipse((tilak_cx - 4, 441, tilak_cx + 4, 453), fill=(214, 36, 26, 255))

    # Sculpted symmetrical eyebrows -> y ~ 495
    for sign in (-1, 1):
        pts = [
            (face_cx + sign * 20, 504),
            (face_cx + sign * 48, 491),
            (face_cx + sign * 78, 492),
            (face_cx + sign * 102, 503),
        ]
        draw.line(pts, fill=(24, 16, 20, 255), width=10, joint="curve")

    # Symmetrical lotus/almond eyes at y = 538, x = 768 ± 54
    eye_y = 538
    for sign in (-1, 1):
        ex = int(face_cx + sign * 54)
        draw.ellipse((ex - 26, eye_y - 11, ex + 26, eye_y + 11), fill=(248, 250, 255, 255))
        draw.arc((ex - 28, eye_y - 18, ex + 28, eye_y + 6), start=192, end=348, fill=(52, 92, 160, 155), width=3)
        draw.ellipse((ex - 12, eye_y - 11, ex + 12, eye_y + 11), fill=(64, 36, 20, 255))
        draw.ellipse((ex - 6, eye_y - 6, ex + 6, eye_y + 6), fill=(16, 10, 12, 255))
        draw.ellipse((ex - 3, eye_y - 5, ex + 2, eye_y), fill=(255, 255, 255, 245))
        draw.arc((ex - 28, eye_y - 13, ex + 28, eye_y + 12), start=188, end=352, fill=(20, 14, 16, 255), width=5)
        draw.arc((ex - 24, eye_y - 8, ex + 24, eye_y + 13), start=18, end=162, fill=(48, 66, 112, 155), width=3)

    # Subtle symmetric nostril accents under nose tip -> y = 644
    draw.ellipse((face_cx - 15, 642, face_cx - 7, 648), fill=(58, 108, 184, 145))
    draw.ellipse((face_cx + 7, 642, face_cx + 15, 648), fill=(58, 108, 184, 145))

    # Serene symmetrical royal lips -> y = 742
    lip_y = 742
    draw.polygon(
        [
            (face_cx - 38, lip_y),
            (face_cx - 14, lip_y - 9),
            (face_cx, lip_y - 5),
            (face_cx + 14, lip_y - 9),
            (face_cx + 38, lip_y),
            (face_cx, lip_y + 3),
        ],
        fill=(198, 68, 92, 255),
    )
    draw.polygon(
        [
            (face_cx - 34, lip_y + 1),
            (face_cx + 34, lip_y + 1),
            (face_cx + 18, lip_y + 13),
            (face_cx, lip_y + 15),
            (face_cx - 18, lip_y + 13),
        ],
        fill=(228, 98, 120, 255),
    )
    draw.line([(face_cx - 39, lip_y), (face_cx, lip_y + 2), (face_cx + 39, lip_y)], fill=(120, 38, 60, 210), width=3)

    img = img.filter(ImageFilter.GaussianBlur(radius=0.4))
    img.save(path)


def make_hair_texture(path: str) -> None:
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    wave = np.sin(xx * 0.14 + np.sin(yy * 0.05) * 2.5) * 0.5 + 0.5
    fine = np.sin(xx * 0.42 + yy * 0.03) * 0.5 + 0.5
    base = np.zeros((h, w, 4), dtype=np.uint8)
    base[:, :, 0] = np.clip(24 + wave * 18 + fine * 8, 0, 255).astype(np.uint8)
    base[:, :, 1] = np.clip(18 + wave * 14 + fine * 6, 0, 255).astype(np.uint8)
    base[:, :, 2] = np.clip(20 + wave * 15 + fine * 7, 0, 255).astype(np.uint8)
    base[:, :, 3] = 255
    Image.fromarray(base, "RGBA").save(path)


def make_dhoti_texture(path: str) -> None:
    w, h = 1024, 1024
    yy, xx = np.mgrid[0:h, 0:w]
    # Base golden yellow silk (x: 0..768)
    folds = np.sin(xx * 0.055 + np.sin(yy * 0.015) * 1.4) * 0.5 + 0.5
    micro = np.sin(yy * 0.12) * 0.5 + 0.5
    r = 235 + folds * 20 - micro * 6
    g = 172 + folds * 42 - micro * 8
    b = 14 + folds * 30

    # Ornate brocade border band (x: 768..1024) for Patka & hems
    border_mask = xx >= 768
    u_b = (xx - 768) / 256.0
    edge_band = (u_b < 0.12) | (u_b > 0.88)
    motif = (np.sin((xx - 768) * 0.16) * np.cos(yy * 0.09)) > 0.28
    diamond = (np.abs(((xx - 768) % 64) - 32) + np.abs((yy % 64) - 32)) < 18

    r = np.where(border_mask, np.where(edge_band, 185, np.where(motif | diamond, 252, 212)), r)
    g = np.where(border_mask, np.where(edge_band, 70, np.where(motif | diamond, 212, 148)), g)
    b = np.where(border_mask, np.where(edge_band, 16, np.where(motif | diamond, 72, 22)), b)

    arr = np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255), np.full_like(r, 255)], axis=-1)
    Image.fromarray(arr.astype(np.uint8), "RGBA").save(path)


def make_angavastram_texture(path: str) -> None:
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    folds = np.sin(xx * 0.09 + yy * 0.025) * 0.5 + 0.5
    r = 188 + folds * 34
    g = 26 + folds * 18
    b = 18 + folds * 12

    # Gold border stripe on right edge (u in 0.86..0.98)
    gold_stripe = (xx >= 440) & (xx <= 496)
    inner_line = (xx >= 426) & (xx <= 433)
    r = np.where(gold_stripe | inner_line, 242, r)
    g = np.where(gold_stripe | inner_line, 190, g)
    b = np.where(gold_stripe | inner_line, 44, b)

    arr = np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255), np.full_like(r, 255)], axis=-1)
    Image.fromarray(arr.astype(np.uint8), "RGBA").save(path)


def make_ornaments_texture(path: str) -> None:
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    # Left half (u: 0..0.5): Luminous carved gold
    emboss = np.sin(xx * 0.25) * np.sin(yy * 0.25) * 0.5 + 0.5
    r = 228 + emboss * 27
    g = 176 + emboss * 42
    b = 42 + emboss * 36

    # Right half top (u: 0.5..1.0, v: 0.5..1.0 => PIL y < 256): Dark Rudraksha Mala beads
    mala_mask = (xx >= 256) & (yy < 256)
    bead = np.sin((xx % 24) / 24.0 * math.pi) * np.sin((yy % 24) / 24.0 * math.pi)
    r = np.where(mala_mask, 32 + bead * 48, r)
    g = np.where(mala_mask, 16 + bead * 26, g)
    b = np.where(mala_mask, 14 + bead * 20, b)

    # Right half bottom (u: 0.5..1.0, v: 0.0..0.5 => PIL y >= 256): Ruby/red jewel accent
    gem_mask = (xx >= 256) & (yy >= 256)
    r = np.where(gem_mask, 198 + emboss * 40, r)
    g = np.where(gem_mask, 24 + emboss * 20, g)
    b = np.where(gem_mask, 28 + emboss * 20, b)

    arr = np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255), np.full_like(r, 255)], axis=-1)
    Image.fromarray(arr.astype(np.uint8), "RGBA").save(path)


def make_props_texture(path: str) -> None:
    """Quadrant atlas for Bow, Arrow, and Quiver:
    - Top-Left (u: 0..0.5, v: 0.5..1.0 => y < 256, x < 256): Ornate Carved Gold (Bow limbs & quiver rings)
    - Top-Right (u: 0.5..1.0, v: 0.5..1.0 => y < 256, x >= 256): Rich Tooled Leather (Quiver body & bow grip)
    - Bottom-Left (u: 0..0.5, v: 0.0..0.5 => y >= 256, x < 256): Wood Shaft & Braided Bowstring
    - Bottom-Right (u: 0.5..1.0, v: 0.0..0.5 => y >= 256, x >= 256): Striped Feather Fletching & Steel Broadhead
    """
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    arr = np.zeros((h, w, 4), dtype=np.float32)
    arr[:, :, 3] = 255.0

    # Top-Left: Carved Gold
    tl = (xx < 256) & (yy < 256)
    filigree = np.sin(xx * 0.22) * np.cos(yy * 0.22) * 0.5 + 0.5
    arr[tl, 0] = 224 + filigree[tl] * 30
    arr[tl, 1] = 172 + filigree[tl] * 45
    arr[tl, 2] = 38 + filigree[tl] * 35

    # Top-Right: Rich Leather
    tr = (xx >= 256) & (yy < 256)
    grain = np.sin(yy * 0.35 + np.sin(xx * 0.1) * 1.2) * 0.5 + 0.5
    arr[tr, 0] = 104 + grain[tr] * 32
    arr[tr, 1] = 56 + grain[tr] * 22
    arr[tr, 2] = 30 + grain[tr] * 14

    # Bottom-Left: Wood (left sub-half x<128) & Cream Bowstring (128<=x<256)
    bl_wood = (xx < 128) & (yy >= 256)
    wood_grain = np.sin(xx * 0.35 + np.sin(yy * 0.08) * 1.5) * 0.5 + 0.5
    arr[bl_wood, 0] = 132 + wood_grain[bl_wood] * 32
    arr[bl_wood, 1] = 84 + wood_grain[bl_wood] * 22
    arr[bl_wood, 2] = 44 + wood_grain[bl_wood] * 12

    bl_str = (xx >= 128) & (xx < 256) & (yy >= 256)
    twist = np.sin((xx + yy) * 0.4) * 12
    arr[bl_str, 0] = 228 + twist[bl_str]
    arr[bl_str, 1] = 216 + twist[bl_str]
    arr[bl_str, 2] = 188 + twist[bl_str]

    # Bottom-Right: Striped Feather Fletching (x: 256..384) & Steel/Silver Arrowhead (x: 384..512)
    br_feather = (xx >= 256) & (xx < 384) & (yy >= 256)
    stripe = ((yy // 12) % 3) == 0
    barb = np.sin((xx - yy * 0.7) * 0.45) * 10
    arr[br_feather, 0] = np.where(stripe[br_feather], 72, 238) + barb[br_feather]
    arr[br_feather, 1] = np.where(stripe[br_feather], 48, 232) + barb[br_feather]
    arr[br_feather, 2] = np.where(stripe[br_feather], 34, 222) + barb[br_feather]

    br_steel = (xx >= 384) & (yy >= 256)
    sheen = np.sin(xx * 0.08) * 20
    arr[br_steel, 0] = 200 + sheen[br_steel]
    arr[br_steel, 1] = 208 + sheen[br_steel]
    arr[br_steel, 2] = 218 + sheen[br_steel]

    arr = np.clip(arr, 0, 255).astype(np.uint8)
    Image.fromarray(arr, "RGBA").save(path)


def main() -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    make_skin_texture(os.path.join(OUT_DIR, "Rama_Skin.png"))
    make_hair_texture(os.path.join(OUT_DIR, "Rama_Hair.png"))
    make_dhoti_texture(os.path.join(OUT_DIR, "Rama_Dhoti.png"))
    make_angavastram_texture(os.path.join(OUT_DIR, "Rama_Angavastram.png"))
    make_ornaments_texture(os.path.join(OUT_DIR, "Rama_Ornaments.png"))
    make_props_texture(os.path.join(OUT_DIR, "Rama_Props.png"))
    print("Generated 6 Rama textures in", OUT_DIR)


if __name__ == "__main__":
    main()
