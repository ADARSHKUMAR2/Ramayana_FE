#!/usr/bin/env python3
"""Generate stylized PBR albedo textures for Lord Lakshmana, Bow, Arrow, and Quiver."""

import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter


OUT_DIR = os.path.join(
    os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
    "Assets", "Art", "Characters", "Lakshmana", "Textures"
)


def make_skin_texture(path: str) -> None:
    w, h = 1024, 1024
    # Warm fair wheatish-golden human complexion matching reference image
    base_rgb = (224.0, 176.0, 140.0)
    arr = np.zeros((h, w, 4), dtype=np.float32)
    arr[:, :, 0] = base_rgb[0]
    arr[:, :, 1] = base_rgb[1]
    arr[:, :, 2] = base_rgb[2]
    arr[:, :, 3] = 255.0

    yy, xx = np.mgrid[0:h, 0:w]
    body_mask = xx < 512

    # --- Body muscular shading (x: 0..512) ---
    # UV v maps vertically along torso/arms/legs (v=0..1 -> y=1023..0)
    v_norm = 1.0 - (yy / float(h))
    u_body = xx / 512.0
    chest_glow = np.exp(-((u_body - 0.5) ** 2) / 0.14) * 16.0
    # Subtle warm shadow under pectorals & subtle linea alba groove at center front (u_body ~ 0.34 or symmetric)
    vert_grad = (v_norm - 0.42) * 18.0 + chest_glow
    muscle_micro = np.sin(v_norm * math.pi * 6.0) * np.exp(-((u_body - 0.5) ** 2) / 0.12) * 4.5
    shade = vert_grad + muscle_micro
    for c, boost in enumerate([0.85, 0.72, 0.60]):
        arr[:, :, c] = np.where(
            body_mask,
            np.clip(arr[:, :, c] + shade * boost, 95, 250),
            arr[:, :, c],
        )

    # --- Perfectly symmetrical Face UV shading (x: 512..1024, front center at x=768) ---
    # Head geometry maps v_lat in [0, 1] -> v = 0.08 + 0.84 * v_lat -> y_pil = (1 - v) * 1024
    face_cx = 768.0
    face_mask = xx >= 512

    # Soft cheek warmth below eye level (v_lat ~ 0.36 -> v ~ 0.382 -> y ~ 632)
    dx_abs = np.abs(xx - face_cx)
    cheek_warm = np.exp(-(((dx_abs - 72.0) ** 2) / (2 * 34.0 ** 2) + ((yy - 636.0) ** 2) / (2 * 32.0 ** 2)))
    # Subtle jawline contour shadow near outer lower cheeks
    jaw_contour = np.exp(-(((dx_abs - 125.0) ** 2) / (2 * 30.0 ** 2) + ((yy - 735.0) ** 2) / (2 * 65.0 ** 2)))
    # Soft orbital socket shading around eyes (y ~ 538, dx ~ 58)
    eye_socket = np.exp(-(((dx_abs - 58.0) ** 2) / (2 * 34.0 ** 2) + ((yy - 538.0) ** 2) / (2 * 26.0 ** 2)))

    arr[:, :, 0] = np.where(face_mask, np.clip(arr[:, :, 0] + cheek_warm * 14.0 - jaw_contour * 18.0 - eye_socket * 12.0, 80, 255), arr[:, :, 0])
    arr[:, :, 1] = np.where(face_mask, np.clip(arr[:, :, 1] - cheek_warm * 4.0 - jaw_contour * 18.0 - eye_socket * 14.0, 60, 255), arr[:, :, 1])
    arr[:, :, 2] = np.where(face_mask, np.clip(arr[:, :, 2] - cheek_warm * 8.0 - jaw_contour * 16.0 - eye_socket * 12.0, 50, 255), arr[:, :, 2])

    # Subtle symmetric nose bridge & chin highlights
    nose_hi = np.exp(-((dx_abs ** 2) / (2 * 10.0 ** 2) + ((yy - 575.0) ** 2) / (2 * 56.0 ** 2)))
    chin_hi = np.exp(-((dx_abs ** 2) / (2 * 24.0 ** 2) + ((yy - 825.0) ** 2) / (2 * 20.0 ** 2)))
    face_hi = nose_hi * 16.0 + chin_hi * 12.0
    for c in range(3):
        arr[:, :, c] = np.where(face_mask, np.clip(arr[:, :, c] + face_hi, 0, 255), arr[:, :, c])

    img = Image.fromarray(arr.astype(np.uint8), "RGBA")
    draw = ImageDraw.Draw(img, "RGBA")

    # Forehead Vaishnava Tilak (white U + vivid vermilion central streak)
    # Positioned cleanly in center forehead (y ~ 380..456)
    cx = 768
    draw.line([(cx - 11, 382), (cx - 9, 448), (cx, 458)], fill=(250, 248, 244, 255), width=6)
    draw.line([(cx + 11, 382), (cx + 9, 448), (cx, 458)], fill=(250, 248, 244, 255), width=6)
    draw.ellipse((cx - 9, 446, cx + 9, 462), fill=(250, 248, 244, 255))
    draw.polygon(
        [(cx - 5, 380), (cx + 5, 380), (cx + 3, 445), (cx - 3, 445)],
        fill=(224, 176, 140, 255),
    )
    draw.line([(cx, 386), (cx, 450)], fill=(208, 36, 26, 255), width=5)
    draw.ellipse((cx - 4, 443, cx + 4, 455), fill=(208, 36, 26, 255))

    # Bold sculpted symmetrical masculine eyebrows (v_lat ~ 0.525 -> y ~ 495)
    for sign in (-1, 1):
        pts = [
            (cx + sign * 20, 504),
            (cx + sign * 48, 491),
            (cx + sign * 78, 492),
            (cx + sign * 102, 503),
        ]
        draw.line(pts, fill=(32, 20, 16, 255), width=11, joint="curve")
        draw.polygon(
            [
                (cx + sign * 19, 498),
                (cx + sign * 54, 487),
                (cx + sign * 54, 496),
                (cx + sign * 19, 509),
            ],
            fill=(32, 20, 16, 255),
        )

    # Symmetrical expressive almond eyes (v_lat ~ 0.475 -> y ~ 538)
    eye_y = 538
    for sign in (-1, 1):
        ex = cx + sign * 54
        # Sclera almond
        draw.ellipse((ex - 26, eye_y - 11, ex + 26, eye_y + 11), fill=(248, 246, 242, 255))
        # Natural upper eyelid crease
        draw.arc((ex - 28, eye_y - 18, ex + 28, eye_y + 6), start=192, end=348, fill=(142, 94, 68, 175), width=3)
        # Warm dark chestnut iris
        draw.ellipse((ex - 12, eye_y - 11, ex + 12, eye_y + 11), fill=(68, 38, 22, 255))
        # Dark pupil
        draw.ellipse((ex - 6, eye_y - 6, ex + 6, eye_y + 6), fill=(18, 10, 10, 255))
        # Crisp symmetrical catchlight (mirrored inward slightly)
        draw.ellipse((ex - 3, eye_y - 5, ex + 2, eye_y), fill=(255, 252, 245, 245))
        # Crisp dark upper lash line
        draw.arc((ex - 28, eye_y - 13, ex + 28, eye_y + 12), start=188, end=352, fill=(24, 14, 12, 255), width=5)
        # Subtle lower lash shadow
        draw.arc((ex - 24, eye_y - 8, ex + 24, eye_y + 13), start=18, end=162, fill=(116, 74, 54, 155), width=3)

    # Very subtle symmetric nostril accents (v_lat ~ 0.35 -> y ~ 644)
    draw.ellipse((cx - 15, 642, cx - 7, 648), fill=(158, 108, 82, 140))
    draw.ellipse((cx + 7, 642, cx + 15, 648), fill=(158, 108, 82, 140))

    # Symmetrical calm determined lips (v_lat ~ 0.235 -> y ~ 742)
    lip_y = 742
    draw.polygon(
        [
            (cx - 38, lip_y),
            (cx - 14, lip_y - 9),
            (cx, lip_y - 5),
            (cx + 14, lip_y - 9),
            (cx + 38, lip_y),
            (cx, lip_y + 3),
        ],
        fill=(182, 92, 82, 255),
    )
    draw.polygon(
        [
            (cx - 34, lip_y + 1),
            (cx + 34, lip_y + 1),
            (cx + 18, lip_y + 13),
            (cx, lip_y + 15),
            (cx - 18, lip_y + 13),
        ],
        fill=(208, 118, 106, 255),
    )
    draw.line([(cx - 39, lip_y), (cx, lip_y + 2), (cx + 39, lip_y)], fill=(122, 56, 52, 210), width=3)

    img = img.filter(ImageFilter.GaussianBlur(radius=0.35))
    img.save(path)


def make_hair_texture(path: str) -> None:
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    wave = np.sin(xx * 0.14 + np.sin(yy * 0.05) * 2.5) * 0.5 + 0.5
    fine = np.sin(xx * 0.42 + yy * 0.03) * 0.5 + 0.5
    base = np.zeros((h, w, 4), dtype=np.uint8)
    # Rich dark espresso-brown matching reference hair
    base[:, :, 0] = np.clip(28 + wave * 24 + fine * 10, 0, 255).astype(np.uint8)
    base[:, :, 1] = np.clip(18 + wave * 16 + fine * 7, 0, 255).astype(np.uint8)
    base[:, :, 2] = np.clip(14 + wave * 12 + fine * 6, 0, 255).astype(np.uint8)
    base[:, :, 3] = 255
    Image.fromarray(base, "RGBA").save(path)


def make_dhoti_texture(path: str) -> None:
    """Three-zone cloth atlas matching Lakshmana reference:
    - x in [0..600): Rich saffron-amber / golden-yellow silk dhoti folds
    - x in [600..820): Burnt vermilion / terracotta crimson waist sash & side pleats
    - x in [820..1024): Ornate gold-on-vermilion brocade border trims
    """
    w, h = 1024, 1024
    yy, xx = np.mgrid[0:h, 0:w]
    folds = np.sin(xx * 0.055 + np.sin(yy * 0.016) * 1.3) * 0.5 + 0.5
    micro = np.sin(yy * 0.12) * 0.5 + 0.5

    # Zone 1: Saffron-amber golden silk
    r = 232 + folds * 22 - micro * 6
    g = 152 + folds * 48 - micro * 8
    b = 26 + folds * 28

    # Zone 2: Vermilion / terracotta crimson waist sash (x: 600..820)
    sash_mask = (xx >= 600) & (xx < 820)
    sash_fold = np.sin((xx - 600) * 0.08 + yy * 0.02) * 0.5 + 0.5
    r = np.where(sash_mask, 168 + sash_fold * 46, r)
    g = np.where(sash_mask, 42 + sash_fold * 24, g)
    b = np.where(sash_mask, 18 + sash_fold * 12, b)

    # Zone 3: Gold-embroidered brocade trim (x: 820..1024)
    border_mask = xx >= 820
    u_b = (xx - 820) / 204.0
    edge_gold = (u_b < 0.14) | (u_b > 0.86)
    motif = (np.sin((xx - 820) * 0.18) * np.cos(yy * 0.10)) > 0.25
    diamond = (np.abs(((xx - 820) % 48) - 24) + np.abs((yy % 48) - 24)) < 14
    gold_pattern = edge_gold | motif | diamond

    r = np.where(border_mask, np.where(gold_pattern, 246, 178), r)
    g = np.where(border_mask, np.where(gold_pattern, 198, 48), g)
    b = np.where(border_mask, np.where(gold_pattern, 64, 20), b)

    arr = np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255), np.full_like(r, 255)], axis=-1)
    Image.fromarray(arr.astype(np.uint8), "RGBA").save(path)


def make_angavastram_texture(path: str) -> None:
    """Cream-ivory pleated Angavastram with golden-saffron inner drape & fine border stripes."""
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    folds = np.sin(xx * 0.095 + yy * 0.025) * 0.5 + 0.5

    # Cream/ivory pleated fabric (x: 0..340)
    r = 232 + folds * 20
    g = 214 + folds * 22
    b = 180 + folds * 22

    # Thin gold border stripe near cream edge (x: 318..336)
    gold_edge = (xx >= 316) & (xx < 340)
    r = np.where(gold_edge, 224, r)
    g = np.where(gold_edge, 154, g)
    b = np.where(gold_edge, 44, b)

    # Golden saffron-orange inner Angavastram layer (x: 340..512)
    inner = xx >= 340
    inner_fold = np.sin((xx - 340) * 0.10 + yy * 0.025) * 0.5 + 0.5
    r = np.where(inner, 222 + inner_fold * 28, r)
    g = np.where(inner, 134 + inner_fold * 38, g)
    b = np.where(inner, 20 + inner_fold * 18, b)

    arr = np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255), np.full_like(r, 255)], axis=-1)
    Image.fromarray(arr.astype(np.uint8), "RGBA").save(path)


def make_ornaments_texture(path: str) -> None:
    """Quadrant atlas for ornaments, Rudraksha mala, leather straps/bracers/sandals, and ruby gems:
    - TL (u: 0..0.5, v: 0.5..1.0 => y < 256, x < 256): Carved Gold
    - TR (u: 0.5..1.0, v: 0.5..1.0 => y < 256, x >= 256): Brown Rudraksha Mala Beads
    - BL (u: 0..0.5, v: 0.0..0.5 => y >= 256, x < 256): Dark Tooled Brown Leather
    - BR (u: 0.5..1.0, v: 0.0..0.5 => y >= 256, x >= 256): Garnet / Ruby Gem
    """
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    arr = np.zeros((h, w, 4), dtype=np.float32)
    arr[:, :, 3] = 255.0

    # Top-Left: Luminous Carved Gold
    tl = (xx < 256) & (yy < 256)
    emboss = np.sin(xx * 0.25) * np.sin(yy * 0.25) * 0.5 + 0.5
    arr[tl, 0] = 226 + emboss[tl] * 28
    arr[tl, 1] = 172 + emboss[tl] * 44
    arr[tl, 2] = 40 + emboss[tl] * 34

    # Top-Right: Rudraksha / Wooden Mala Beads
    tr = (xx >= 256) & (yy < 256)
    bead = np.sin((xx % 22) / 22.0 * math.pi) * np.sin((yy % 22) / 22.0 * math.pi)
    arr[tr, 0] = 68 + bead[tr] * 62
    arr[tr, 1] = 36 + bead[tr] * 34
    arr[tr, 2] = 20 + bead[tr] * 20

    # Bottom-Left: Rich Dark Brown Tooled Leather (chest strap, wrist bracers, sandal soles & straps)
    bl = (xx < 256) & (yy >= 256)
    grain = np.sin(yy * 0.32 + np.sin(xx * 0.14) * 1.4) * 0.5 + 0.5
    arr[bl, 0] = 92 + grain[bl] * 32
    arr[bl, 1] = 52 + grain[bl] * 20
    arr[bl, 2] = 28 + grain[bl] * 14

    # Bottom-Right: Garnet / Ruby Accent
    br = (xx >= 256) & (yy >= 256)
    arr[br, 0] = 196 + emboss[br] * 40
    arr[br, 1] = 28 + emboss[br] * 20
    arr[br, 2] = 26 + emboss[br] * 18

    arr = np.clip(arr, 0, 255).astype(np.uint8)
    Image.fromarray(arr, "RGBA").save(path)


def make_props_texture(path: str) -> None:
    """Quadrant atlas for Bow, Arrow, and Quiver (same UV layout as Rama_Props)."""
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    arr = np.zeros((h, w, 4), dtype=np.float32)
    arr[:, :, 3] = 255.0

    # Top-Left: Carved Warm Gold/Bronze
    tl = (xx < 256) & (yy < 256)
    filigree = np.sin(xx * 0.22) * np.cos(yy * 0.22) * 0.5 + 0.5
    arr[tl, 0] = 216 + filigree[tl] * 32
    arr[tl, 1] = 152 + filigree[tl] * 44
    arr[tl, 2] = 36 + filigree[tl] * 30

    # Top-Right: Deep Tooled Leather (Quiver & Bow grip)
    tr = (xx >= 256) & (yy < 256)
    grain = np.sin(yy * 0.35 + np.sin(xx * 0.1) * 1.2) * 0.5 + 0.5
    arr[tr, 0] = 92 + grain[tr] * 30
    arr[tr, 1] = 50 + grain[tr] * 20
    arr[tr, 2] = 26 + grain[tr] * 12

    # Bottom-Left: Wood Shaft & Braided Cream Bowstring
    bl_wood = (xx < 128) & (yy >= 256)
    wood_grain = np.sin(xx * 0.35 + np.sin(yy * 0.08) * 1.5) * 0.5 + 0.5
    arr[bl_wood, 0] = 136 + wood_grain[bl_wood] * 30
    arr[bl_wood, 1] = 86 + wood_grain[bl_wood] * 22
    arr[bl_wood, 2] = 44 + wood_grain[bl_wood] * 12

    bl_str = (xx >= 128) & (xx < 256) & (yy >= 256)
    twist = np.sin((xx + yy) * 0.4) * 12
    arr[bl_str, 0] = 230 + twist[bl_str]
    arr[bl_str, 1] = 216 + twist[bl_str]
    arr[bl_str, 2] = 186 + twist[bl_str]

    # Bottom-Right: Striped Feather Fletching & Steel Broadhead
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
    make_skin_texture(os.path.join(OUT_DIR, "Lakshmana_Skin.png"))
    make_hair_texture(os.path.join(OUT_DIR, "Lakshmana_Hair.png"))
    make_dhoti_texture(os.path.join(OUT_DIR, "Lakshmana_Dhoti.png"))
    make_angavastram_texture(os.path.join(OUT_DIR, "Lakshmana_Angavastram.png"))
    make_ornaments_texture(os.path.join(OUT_DIR, "Lakshmana_Ornaments.png"))
    make_props_texture(os.path.join(OUT_DIR, "Lakshmana_Props.png"))
    print("Generated 6 Lakshmana textures in", OUT_DIR)


if __name__ == "__main__":
    main()
