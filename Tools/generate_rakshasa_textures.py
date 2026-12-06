#!/usr/bin/env python3
"""Generate stylized PBR albedo textures for Rakshasa Warrior and Trishul matching reference image."""

import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter


OUT_DIR = os.path.join(
    os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
    "Assets", "Art", "Characters", "Enemies", "Rakshasa", "Textures"
)


def make_skin_texture(path: str) -> None:
    w, h = 1024, 1024
    # Slate ash-charcoal skin matching reference image
    img = Image.new("RGBA", (w, h), (62, 67, 74, 255))
    arr = np.array(img, dtype=np.float32)

    yy, xx = np.mgrid[0:h, 0:w]
    body_mask = xx < 512
    v_norm = 1.0 - (yy / float(h))
    u_body = xx / 512.0
    chest_hi = np.exp(-((u_body - 0.5) ** 2) / 0.16) * 20.0
    shade = (v_norm - 0.45) * 20.0 + chest_hi
    for c in range(3):
        arr[:, :, c] = np.where(body_mask, np.clip(arr[:, :, c] + shade, 26, 145), arr[:, :, c])

    face_cx = 768.0
    face_mask = xx >= 512

    # Broad brow/cheek/nose highlights
    nose_hi = np.exp(-(((xx - face_cx) ** 2) / (2 * 22.0 ** 2) + ((yy - 555) ** 2) / (2 * 52.0 ** 2)))
    cheek_hi = np.exp(-(((np.abs(xx - face_cx) - 66) ** 2) / (2 * 30.0 ** 2) + ((yy - 595) ** 2) / (2 * 32.0 ** 2)))
    hi = nose_hi * 24.0 + cheek_hi * 18.0
    for c in range(3):
        arr[:, :, c] = np.where(face_mask, np.clip(arr[:, :, c] + hi, 26, 155), arr[:, :, c])

    img = Image.fromarray(arr.astype(np.uint8), "RGBA")
    draw = ImageDraw.Draw(img, "RGBA")

    # Forehead white & red warrior Tilak (y = 310..405)
    draw.polygon([(face_cx - 14, 315), (face_cx + 14, 315), (face_cx + 10, 405), (face_cx - 10, 405)], fill=(238, 240, 244, 255))
    draw.line([(face_cx, 318), (face_cx, 402)], fill=(208, 32, 24, 255), width=9)

    # Heavy fierce furrowed brows angled sharply inward toward bridge (y ~ 455..485)
    for sign in (-1, 1):
        pts = [
            (face_cx + sign * 22, 488),
            (face_cx + sign * 52, 464),
            (face_cx + sign * 88, 456),
            (face_cx + sign * 114, 470),
        ]
        draw.line(pts, fill=(18, 16, 20, 255), width=15, joint="curve")

    # Glowing fiery amber-red demonic eyes (y = 514, x = 768 ± 58)
    eye_y = 514
    for sign in (-1, 1):
        ex = int(face_cx + sign * 58)
        draw.ellipse((ex - 26, eye_y - 12, ex + 26, eye_y + 12), fill=(26, 14, 14, 255))
        draw.ellipse((ex - 20, eye_y - 9, ex + 20, eye_y + 9), fill=(232, 82, 22, 255))
        draw.ellipse((ex - 10, eye_y - 8, ex + 10, eye_y + 8), fill=(255, 196, 48, 255))
        draw.ellipse((ex - 5, eye_y - 5, ex + 5, eye_y + 5), fill=(28, 12, 8, 255))

    # Broad flared nostrils (y = 635)
    draw.ellipse((face_cx - 24, 628, face_cx - 9, 642), fill=(22, 24, 28, 210))
    draw.ellipse((face_cx + 9, 628, face_cx + 24, 642), fill=(22, 24, 28, 210))

    # Roaring open mouth with sharp white fangs (y = 685..762)
    draw.polygon(
        [
            (face_cx - 56, 696), (face_cx - 26, 682), (face_cx + 26, 682), (face_cx + 56, 696),
            (face_cx + 46, 756), (face_cx - 46, 756),
        ],
        fill=(62, 16, 18, 255),
    )
    # Upper & lower white teeth + prominent canines (fangs!)
    for tx in range(-32, 33, 16):
        draw.rectangle((face_cx + tx - 6, 686, face_cx + tx + 6, 704), fill=(244, 240, 232, 255))
        draw.rectangle((face_cx + tx - 6, 738, face_cx + tx + 6, 752), fill=(238, 234, 226, 255))
    # Prominent curved fangs
    for sign in (-1, 1):
        fx = face_cx + sign * 38
        draw.polygon([(fx - 9, 688), (fx + 9, 688), (fx + sign * 2, 728)], fill=(252, 248, 240, 255))
        draw.polygon([(fx - 8, 754), (fx + 8, 754), (fx + sign * 2, 720)], fill=(248, 244, 236, 255))

    img = img.filter(ImageFilter.GaussianBlur(radius=0.4))
    img.save(path)


def make_hair_texture(path: str) -> None:
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    wave = np.sin(xx * 0.14 + np.sin(yy * 0.05) * 2.5) * 0.5 + 0.5
    r = 16 + wave * 18
    g = 15 + wave * 17
    b = 19 + wave * 20
    arr = np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255), np.full_like(r, 255)], axis=-1)
    Image.fromarray(arr.astype(np.uint8), "RGBA").save(path)


def make_cloth_texture(path: str) -> None:
    w, h = 1024, 1024
    yy, xx = np.mgrid[0:h, 0:w]
    folds = np.sin(xx * 0.06 + np.sin(yy * 0.02) * 1.4) * 0.5 + 0.5
    r = 156 + folds * 42
    g = 22 + folds * 16
    b = 14 + folds * 10

    # Ornate gold brocade border (x >= 720)
    b_mask = xx >= 720
    ub = (xx - 720) / 304.0
    edge = (ub < 0.14) | (ub > 0.86)
    motif = (np.sin((xx - 720) * 0.18) * np.cos(yy * 0.12)) > 0.25
    r = np.where(b_mask, np.where(edge | motif, 238, 178), r)
    g = np.where(b_mask, np.where(edge | motif, 184, 118), g)
    b = np.where(b_mask, np.where(edge | motif, 44, 24), b)

    arr = np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255), np.full_like(r, 255)], axis=-1)
    Image.fromarray(arr.astype(np.uint8), "RGBA").save(path)


def make_armor_texture(path: str) -> None:
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    emboss = np.sin(xx * 0.22) * np.sin(yy * 0.22) * 0.5 + 0.5
    band = ((yy // 24) % 2) * 12
    r = 204 + emboss * 44 - band
    g = 144 + emboss * 46 - band * 0.8
    b = 30 + emboss * 30

    # Ruby crown gem (x >= 332, y < 180)
    gem = (xx >= 332) & (yy < 180)
    r = np.where(gem, 206 + emboss * 38, r)
    g = np.where(gem, 20 + emboss * 16, g)
    b = np.where(gem, 24 + emboss * 18, b)

    arr = np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255), np.full_like(r, 255)], axis=-1)
    Image.fromarray(arr.astype(np.uint8), "RGBA").save(path)


def make_weapon_texture(path: str) -> None:
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w]
    emboss = np.sin(xx * 0.22) * np.cos(yy * 0.22) * 0.5 + 0.5
    # Left (x < 256): Carved gold trident head; Right (x >= 256): Dark gunmetal shaft
    is_gold = xx < 256
    r = np.where(is_gold, 212 + emboss * 38, 42 + emboss * 16)
    g = np.where(is_gold, 158 + emboss * 42, 44 + emboss * 16)
    b = np.where(is_gold, 34 + emboss * 32, 50 + emboss * 18)
    arr = np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255), np.full_like(r, 255)], axis=-1)
    Image.fromarray(arr.astype(np.uint8), "RGBA").save(path)


def main() -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    make_skin_texture(os.path.join(OUT_DIR, "Rakshasa_Skin.png"))
    make_hair_texture(os.path.join(OUT_DIR, "Rakshasa_Hair.png"))
    make_cloth_texture(os.path.join(OUT_DIR, "Rakshasa_Cloth.png"))
    make_armor_texture(os.path.join(OUT_DIR, "Rakshasa_GoldArmor.png"))
    make_weapon_texture(os.path.join(OUT_DIR, "Rakshasa_Weapon.png"))
    print("Generated 5 Rakshasa Warrior textures in", OUT_DIR)


if __name__ == "__main__":
    main()
