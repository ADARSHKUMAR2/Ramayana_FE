#!/usr/bin/env python3
"""Generate stylized PBR albedo textures for Goddess Sita and Lotus prop matching reference sheet."""

import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter


OUT_DIR = os.path.join(
    os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
    "Assets", "Art", "Characters", "Sita", "Textures"
)


def make_skin_texture(path: str) -> None:
    w, h = 1024, 1024
    # Warm golden-ivory / wheatish skin matching Goddess Sita reference sheet
    base_rgb = (232, 180, 142)
    img = Image.new("RGBA", (w, h), (*base_rgb, 255))
    arr = np.array(img, dtype=np.float32)

    yy, xx = np.mgrid[0:h, 0:w]
    body_mask = xx < 512
    v_norm = 1.0 - (yy / float(h))
    u_body = xx / 512.0
    glow = np.exp(-((u_body - 0.5) ** 2) / 0.18) * 12.0
    shade = (v_norm - 0.45) * 18.0 + glow
    for c, boost in enumerate([1.0, 0.92, 0.84]):
        arr[:, :, c] = np.where(
            body_mask,
            np.clip(arr[:, :, c] + shade * boost, 90, 255),
            arr[:, :, c],
        )

    face_cx = 768.0
    face_mask = xx >= 512

    # Soft rosy cheek blush
    cheek_l = np.exp(-(((xx - (face_cx - 70)) ** 2 + (yy - 608) ** 2) / (2 * 38.0 ** 2)))
    cheek_r = np.exp(-(((xx - (face_cx + 70)) ** 2 + (yy - 608) ** 2) / (2 * 38.0 ** 2)))
    blush = (cheek_l + cheek_r) * 0.22
    arr[:, :, 0] = np.where(face_mask, np.clip(arr[:, :, 0] + blush * 50, 0, 255), arr[:, :, 0])
    arr[:, :, 1] = np.where(face_mask, np.clip(arr[:, :, 1] - blush * 45, 0, 255), arr[:, :, 1])
    arr[:, :, 2] = np.where(face_mask, np.clip(arr[:, :, 2] - blush * 40, 0, 255), arr[:, :, 2])

    # Gentle nose bridge & chin highlights
    nose_hi = np.exp(-(((xx - face_cx) ** 2) / (2 * 12.0 ** 2) + ((yy - 552) ** 2) / (2 * 60.0 ** 2)))
    chin_hi = np.exp(-(((xx - face_cx) ** 2) / (2 * 24.0 ** 2) + ((yy - 820) ** 2) / (2 * 20.0 ** 2)))
    hi = nose_hi * 18.0 + chin_hi * 12.0
    arr[:, :, 0] = np.where(face_mask, np.clip(arr[:, :, 0] + hi, 0, 255), arr[:, :, 0])
    arr[:, :, 1] = np.where(face_mask, np.clip(arr[:, :, 1] + hi * 0.9, 0, 255), arr[:, :, 1])
    arr[:, :, 2] = np.where(face_mask, np.clip(arr[:, :, 2] + hi * 0.8, 0, 255), arr[:, :, 2])

    img = Image.fromarray(arr.astype(np.uint8), "RGBA")
    draw = ImageDraw.Draw(img, "RGBA")

    # Subtle Sindoor at center forehead hairline (y ~ 292..325)
    draw.line([(face_cx, 286), (face_cx, 326)], fill=(198, 26, 24, 255), width=7)

    # Round Crimson Bindi between eyebrows (y = 434)
    draw.ellipse((face_cx - 11, 423, face_cx + 11, 445), fill=(176, 20, 22, 255))

    # Graceful arched dark eyebrows (y ~ 468)
    for sign in (-1, 1):
        pts = [
            (face_cx + sign * 24, 480),
            (face_cx + sign * 52, 464),
            (face_cx + sign * 82, 468),
            (face_cx + sign * 102, 482),
        ]
        draw.line(pts, fill=(26, 16, 16, 255), width=7, joint="curve")

    # Expressive dark-brown almond eyes with kohl eyeliner (y = 516, x = 768 ± 58)
    eye_y = 516
    for sign in (-1, 1):
        ex = int(face_cx + sign * 58)
        draw.ellipse((ex - 25, eye_y - 12, ex + 25, eye_y + 12), fill=(250, 248, 246, 255))
        draw.arc((ex - 27, eye_y - 19, ex + 27, eye_y + 7), start=190, end=350, fill=(145, 92, 68, 150), width=3)
        draw.ellipse((ex - 12, eye_y - 11, ex + 12, eye_y + 11), fill=(52, 28, 18, 255))
        draw.ellipse((ex - 6, eye_y - 6, ex + 6, eye_y + 6), fill=(14, 10, 10, 255))
        draw.ellipse((ex - 4, eye_y - 5, ex + 1, eye_y), fill=(255, 255, 255, 245))
        draw.arc((ex - 27, eye_y - 14, ex + 27, eye_y + 12), start=190, end=350, fill=(18, 12, 12, 255), width=5)
        draw.arc((ex - 23, eye_y - 9, ex + 23, eye_y + 13), start=20, end=160, fill=(48, 32, 28, 150), width=3)

    # Gentle nostril shadows under nose tip (y = 648)
    draw.ellipse((face_cx - 14, 644, face_cx - 6, 651), fill=(158, 98, 72, 150))
    draw.ellipse((face_cx + 6, 644, face_cx + 14, 651), fill=(158, 98, 72, 150))

    # Soft rose-terracotta lips (y = 716)
    lip_y = 716
    draw.polygon(
        [
            (face_cx - 35, lip_y),
            (face_cx - 13, lip_y - 10),
            (face_cx, lip_y - 6),
            (face_cx + 13, lip_y - 10),
            (face_cx + 35, lip_y),
            (face_cx, lip_y + 4),
        ],
        fill=(182, 72, 74, 255),
    )
    draw.polygon(
        [
            (face_cx - 31, lip_y + 1),
            (face_cx + 31, lip_y + 1),
            (face_cx + 16, lip_y + 14),
            (face_cx, lip_y + 17),
            (face_cx - 16, lip_y + 14),
        ],
        fill=(212, 98, 96, 255),
    )
    draw.line([(face_cx - 36, lip_y - 1), (face_cx, lip_y + 3), (face_cx + 36, lip_y - 1)], fill=(128, 42, 46, 200), width=3)

    img = img.filter(ImageFilter.GaussianBlur(radius=0.4))
    img.save(path)


def make_hair_texture(path: str) -> None:
    """Left/bottom: dark wavy espresso hair. Top-right (u>=0.6, v>=0.6 => x>=307, y<205): white jasmine Gajra flowers."""
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    wave = np.sin(xx * 0.14 + np.sin(yy * 0.05) * 2.5) * 0.5 + 0.5
    fine = np.sin(xx * 0.40 + yy * 0.04) * 0.5 + 0.5
    r = 26 + wave * 20 + fine * 8
    g = 17 + wave * 13 + fine * 6
    b = 15 + wave * 11 + fine * 5

    # White jasmine flower quadrant (x >= 307, y < 205)
    flw = (xx >= 307) & (yy < 205)
    petal = np.sin((xx - 307) * 0.18) * np.sin(yy * 0.18) * 0.5 + 0.5
    r = np.where(flw, 240 + petal * 15, r)
    g = np.where(flw, 236 + petal * 15, g)
    b = np.where(flw, 212 + petal * 22, b)

    arr = np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255), np.full_like(r, 255)], axis=-1)
    Image.fromarray(arr.astype(np.uint8), "RGBA").save(path)


def make_saree_texture(path: str) -> None:
    """Golden-saffron silk saree (u: 0..0.62) + Crimson-maroon & Gold brocade border (u: 0.62..1.0)."""
    w, h = 1024, 1024
    yy, xx = np.mgrid[0:h, 0:w]

    # Saffron / amber-gold silk folds + subtle small gold floral dots
    folds = np.sin(xx * 0.055 + np.sin(yy * 0.015) * 1.4) * 0.5 + 0.5
    dot = (np.abs(((xx % 72) - 36)) + np.abs(((yy % 72) - 36))) < 6
    r = 228 + folds * 24 + np.where(dot, 18, 0)
    g = 144 + folds * 42 + np.where(dot, 45, 0)
    b = 18 + folds * 22 + np.where(dot, 20, 0)

    # Crimson & Gold brocade border (x >= 640)
    b_mask = xx >= 640
    ub = (xx - 640) / 384.0
    gold_outer = (ub < 0.12) | (ub > 0.88)
    gold_inner = ((ub >= 0.22) & (ub <= 0.28)) | ((ub >= 0.72) & (ub <= 0.78))
    motif = (np.sin((xx - 640) * 0.14) * np.cos(yy * 0.11)) > 0.24
    diamond = (np.abs(((xx - 640) % 48) - 24) + np.abs((yy % 48) - 24)) < 13

    br_r = np.where(gold_outer | gold_inner, 236, np.where(motif | diamond, 242, 152))
    br_g = np.where(gold_outer | gold_inner, 182, np.where(motif | diamond, 188, 22))
    br_b = np.where(gold_outer | gold_inner, 44, np.where(motif | diamond, 50, 24))

    r = np.where(b_mask, br_r, r)
    g = np.where(b_mask, br_g, g)
    b = np.where(b_mask, br_b, b)

    arr = np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255), np.full_like(r, 255)], axis=-1)
    Image.fromarray(arr.astype(np.uint8), "RGBA").save(path)


def make_blouse_texture(path: str) -> None:
    """Deep crimson-maroon silk blouse with gold brocade cuff/hem strip (u >= 0.76)."""
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    weave = np.sin(xx * 0.12) * np.sin(yy * 0.12) * 0.5 + 0.5
    gold_dot = (np.abs(((xx % 32) - 16)) + np.abs(((yy % 32) - 16))) < 3
    r = np.where(gold_dot, 224, 134 + weave * 22)
    g = np.where(gold_dot, 170, 18 + weave * 10)
    b = np.where(gold_dot, 42, 22 + weave * 10)

    cuff = xx >= 390
    motif = (np.sin(xx * 0.25) * np.cos(yy * 0.22)) > 0.0
    r = np.where(cuff, np.where(motif, 240, 198), r)
    g = np.where(cuff, np.where(motif, 192, 146), g)
    b = np.where(cuff, np.where(motif, 54, 28), b)

    arr = np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255), np.full_like(r, 255)], axis=-1)
    Image.fromarray(arr.astype(np.uint8), "RGBA").save(path)


def make_ornaments_texture(path: str) -> None:
    """Temple-style gold ornaments + emerald/ruby gemstone inlays."""
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    emboss = np.sin(xx * 0.26) * np.sin(yy * 0.26) * 0.5 + 0.5
    r = 226 + emboss * 28
    g = 174 + emboss * 44
    b = 44 + emboss * 36

    # Ruby inset (u: 0.55..1.0, v: 0.55..1.0 => x>=282, y<230)
    ruby = (xx >= 282) & (yy < 230)
    r = np.where(ruby, 196 + emboss * 42, r)
    g = np.where(ruby, 22 + emboss * 16, g)
    b = np.where(ruby, 34 + emboss * 16, b)

    # Emerald inset (u: 0.55..1.0, v: 0.0..0.45 => x>=282, y>=282)
    em = (xx >= 282) & (yy >= 282)
    r = np.where(em, 26 + emboss * 18, r)
    g = np.where(em, 138 + emboss * 38, g)
    b = np.where(em, 64 + emboss * 24, b)

    arr = np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255), np.full_like(r, 255)], axis=-1)
    Image.fromarray(arr.astype(np.uint8), "RGBA").save(path)


def make_lotus_texture(path: str) -> None:
    """Pink lotus petal gradient (left u<0.5), golden stamen (top-right), green stem (bottom-right)."""
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    v_norm = 1.0 - (yy / float(h))
    # Petals (x < 256): cream-pink base -> vibrant rose tip
    r = 248 - v_norm * 18
    g = 202 - v_norm * 98
    b = 216 - v_norm * 60

    # Golden stamen (x >= 256, y < 256)
    stamen = (xx >= 256) & (yy < 256)
    grain = np.sin(xx * 0.35) * np.cos(yy * 0.35) * 14
    r = np.where(stamen, 242 + grain, r)
    g = np.where(stamen, 184 + grain, g)
    b = np.where(stamen, 32 + grain, b)

    # Green stem (x >= 256, y >= 256)
    stem = (xx >= 256) & (yy >= 256)
    r = np.where(stem, 58 + grain * 0.6, r)
    g = np.where(stem, 126 + grain * 0.8, g)
    b = np.where(stem, 52 + grain * 0.5, b)

    arr = np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255), np.full_like(r, 255)], axis=-1)
    Image.fromarray(arr.astype(np.uint8), "RGBA").save(path)


def main() -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    make_skin_texture(os.path.join(OUT_DIR, "Sita_Skin.png"))
    make_hair_texture(os.path.join(OUT_DIR, "Sita_Hair.png"))
    make_saree_texture(os.path.join(OUT_DIR, "Sita_Saree.png"))
    make_blouse_texture(os.path.join(OUT_DIR, "Sita_Blouse.png"))
    make_ornaments_texture(os.path.join(OUT_DIR, "Sita_Ornaments.png"))
    make_lotus_texture(os.path.join(OUT_DIR, "Sita_Lotus.png"))
    print("Generated 6 Goddess Sita textures in", OUT_DIR)


if __name__ == "__main__":
    main()
