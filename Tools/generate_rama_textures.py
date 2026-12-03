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

    # Subtle rosy blush on right half (face UV: x in 512..1024, y in 0..1024)
    # Note: In PIL coordinates, y=0 is TOP (UV v=1.0), y=h is BOTTOM (UV v=0.0).
    # Face UV maps u in [0.5, 1.0] (center at u=0.75 -> x=768) and v in [0.0, 1.0].
    face_cx = 768.0
    cheek_l = np.exp(-(((xx - (face_cx - 68)) ** 2 + (yy - 565) ** 2) / (2 * 40.0 ** 2)))
    cheek_r = np.exp(-(((xx - (face_cx + 68)) ** 2 + (yy - 565) ** 2) / (2 * 40.0 ** 2)))
    blush = (cheek_l + cheek_r) * 0.25
    face_mask = xx >= 512
    arr[:, :, 0] = np.where(face_mask, np.clip(arr[:, :, 0] + blush * 120, 0, 255), arr[:, :, 0])
    arr[:, :, 1] = np.where(face_mask, np.clip(arr[:, :, 1] - blush * 15, 0, 255), arr[:, :, 1])
    arr[:, :, 2] = np.where(face_mask, np.clip(arr[:, :, 2] - blush * 25, 0, 255), arr[:, :, 2])

    # Soft nose bridge highlight & chin highlight
    nose_hi = np.exp(-(((xx - face_cx) ** 2) / (2 * 16.0 ** 2) + ((yy - 510) ** 2) / (2 * 65.0 ** 2)))
    arr[:, :, 0] = np.where(face_mask, np.clip(arr[:, :, 0] + nose_hi * 24, 0, 255), arr[:, :, 0])
    arr[:, :, 1] = np.where(face_mask, np.clip(arr[:, :, 1] + nose_hi * 28, 0, 255), arr[:, :, 1])
    arr[:, :, 2] = np.where(face_mask, np.clip(arr[:, :, 2] + nose_hi * 20, 0, 255), arr[:, :, 2])

    img = Image.fromarray(arr.astype(np.uint8), "RGBA")
    draw = ImageDraw.Draw(img, "RGBA")

    # Forehead Vaishnava Tilak (U-shaped white + central red stroke)
    # Center face x = 768, forehead y ~ 290..395
    tilak_cx = 768
    tilak_pts_left = [(tilak_cx - 18, 285), (tilak_cx - 14, 378), (tilak_cx, 392)]
    tilak_pts_right = [(tilak_cx + 18, 285), (tilak_cx + 14, 378), (tilak_cx, 392)]
    draw.line(tilak_pts_left, fill=(246, 248, 255, 255), width=8)
    draw.line(tilak_pts_right, fill=(246, 248, 255, 255), width=8)
    draw.ellipse((tilak_cx - 14, 378, tilak_cx + 14, 398), fill=(246, 248, 255, 255))
    # Inner sky-blue cutout inside U
    draw.polygon(
        [(tilak_cx - 8, 282), (tilak_cx + 8, 282), (tilak_cx + 5, 374), (tilak_cx - 5, 374)],
        fill=(108, 174, 248, 255),
    )
    # Central red Tilak flame/drop
    draw.line([(tilak_cx, 292), (tilak_cx, 382)], fill=(214, 36, 26, 255), width=7)
    draw.ellipse((tilak_cx - 5, 372, tilak_cx + 5, 388), fill=(214, 36, 26, 255))

    # Eyebrows (arched dark charcoal-brown)
    for sign in (-1, 1):
        pts = [
            (face_cx + sign * 32, 434),
            (face_cx + sign * 58, 418),
            (face_cx + sign * 88, 422),
            (face_cx + sign * 112, 436),
        ]
        draw.line(pts, fill=(28, 20, 24, 255), width=9, joint="curve")

    # Eyes (almond sclera + warm brown iris + dark pupil + catchlight + upper lash)
    eye_y = 468
    for sign in (-1, 1):
        ex = int(face_cx + sign * 66)
        # Sclera almond
        draw.ellipse((ex - 28, eye_y - 13, ex + 28, eye_y + 13), fill=(248, 250, 255, 255))
        # Subtle upper eye shadow
        draw.arc((ex - 30, eye_y - 16, ex + 30, eye_y + 12), start=185, end=355, fill=(40, 55, 95, 160), width=4)
        # Iris
        draw.ellipse((ex - 13, eye_y - 12, ex + 13, eye_y + 12), fill=(68, 38, 22, 255))
        # Pupil
        draw.ellipse((ex - 7, eye_y - 7, ex + 7, eye_y + 7), fill=(18, 12, 12, 255))
        # Catchlight
        draw.ellipse((ex - 4, eye_y - 6, ex + 1, eye_y - 1), fill=(255, 255, 255, 240))
        # Upper eyelash line
        draw.arc((ex - 31, eye_y - 15, ex + 31, eye_y + 13), start=190, end=350, fill=(20, 14, 16, 255), width=6)
        # Lower lash subtle line
        draw.arc((ex - 26, eye_y - 10, ex + 26, eye_y + 14), start=20, end=160, fill=(45, 58, 92, 180), width=3)

    # Gentle nostril accents
    draw.ellipse((face_cx - 17, 560, face_cx - 8, 567), fill=(62, 114, 188, 170))
    draw.ellipse((face_cx + 8, 560, face_cx + 17, 567), fill=(62, 114, 188, 170))

    # Serene rosy lips (bow-shaped upper lip, fuller lower lip)
    lip_y = 626
    draw.polygon(
        [
            (face_cx - 32, lip_y),
            (face_cx - 13, lip_y - 11),
            (face_cx, lip_y - 6),
            (face_cx + 13, lip_y - 11),
            (face_cx + 32, lip_y),
            (face_cx, lip_y + 3),
        ],
        fill=(196, 68, 90, 255),
    )
    draw.polygon(
        [
            (face_cx - 28, lip_y + 1),
            (face_cx + 28, lip_y + 1),
            (face_cx + 16, lip_y + 14),
            (face_cx, lip_y + 16),
            (face_cx - 16, lip_y + 14),
        ],
        fill=(224, 96, 116, 255),
    )
    # Center smile crease
    draw.line([(face_cx - 33, lip_y), (face_cx, lip_y + 2), (face_cx + 33, lip_y)], fill=(120, 38, 60, 220), width=3)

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
