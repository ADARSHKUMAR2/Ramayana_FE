#!/usr/bin/env python3
"""
Generate stylized PBR textures for Chapter 1 Ayodhya NPCs:
  1. King Dasharatha (royal red/gold brocade, cream dhoti, silver-white hair/beard, serene regal face)
  2. Guru Vashishtha (warm golden-ochre skin, cream/white robes, silver-white beard, wooden staff)
  3. Sage Vishvamitra (warm bronze skin, saffron-terracotta ascetic robes, salt-and-pepper beard, wooden staff)
"""

import math
import os
import numpy as np
from PIL import Image, ImageDraw


OUT_DIR = os.path.join(
    os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
    "Assets", "Art", "Characters", "Chapter1NPCs", "Textures"
)


def _make_symmetrical_face_skin(
    path: str,
    skin_rgb: tuple,
    brow_rgb: tuple,
    eye_iris_rgb: tuple,
    tilak_style: str = "vaishnava",
    age_lines: bool = True,
) -> None:
    """1024x1024: Left half = body skin; Right half = bit-for-bit symmetrical detailed face."""
    w, h = 1024, 1024
    arr = np.zeros((h, w, 4), dtype=np.float32)
    arr[:, :, 3] = 255.0

    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    v_norm = 1.0 - (yy / float(h))

    # Left half: body skin with gentle pectoral/limb shading
    u_body = xx[:, :512] / 512.0
    v_body = v_norm[:, :512]
    glow = np.exp(-((u_body - 0.5) ** 2) / 0.18) * 16.0 + (v_body - 0.45) * 14.0
    arr[:, :512, 0] = np.clip(skin_rgb[0] + glow * 0.95, 45, 255)
    arr[:, :512, 1] = np.clip(skin_rgb[1] + glow * 0.80, 35, 248)
    arr[:, :512, 2] = np.clip(skin_rgb[2] + glow * 0.65, 25, 235)

    # Right half: face skin centered cleanly at x = 767.5
    face_cx = 767.5
    xf = xx[:, 512:]
    yf = yy[:, 512:]
    dx = np.abs(xf - face_cx)

    socket_w = np.exp(-(((dx - 54.0) ** 2) / (2.0 * 32.0 ** 2) + ((yf - 508.0) ** 2) / (2.0 * 22.0 ** 2)))
    cheek_hi = np.exp(-(((dx - 74.0) ** 2) / (2.0 * 30.0 ** 2) + ((yf - 586.0) ** 2) / (2.0 * 24.0 ** 2)))
    nose_hi = np.exp(-((dx ** 2) / (2.0 * 10.0 ** 2) + ((yf - 564.0) ** 2) / (2.0 * 56.0 ** 2)))
    forehead_hi = np.exp(-((dx ** 2) / (2.0 * 78.0 ** 2) + ((yf - 385.0) ** 2) / (2.0 * 32.0 ** 2)))

    r_f = skin_rgb[0] - socket_w * 28.0 + cheek_hi * 14.0 + nose_hi * 16.0 + forehead_hi * 10.0
    g_f = skin_rgb[1] - socket_w * 28.0 + cheek_hi * 11.0 + nose_hi * 13.0 + forehead_hi * 8.0
    b_f = skin_rgb[2] - socket_w * 22.0 + cheek_hi * 8.0 + nose_hi * 10.0 + forehead_hi * 6.0

    edge_fade = np.clip((dx - 168.0) / 80.0, 0.0, 1.0)
    arr[:, 512:, 0] = np.clip(r_f - edge_fade * 24.0, 35, 255)
    arr[:, 512:, 1] = np.clip(g_f - edge_fade * 24.0, 28, 245)
    arr[:, 512:, 2] = np.clip(b_f - edge_fade * 18.0, 20, 232)

    img = Image.fromarray(arr.astype(np.uint8), "RGBA")
    draw = ImageDraw.Draw(img, "RGBA")

    # Forehead Tilak (Vaishnava Urdhva Pundra + horizontal sandalwood lines for Dasharatha/Vashishtha, subtle Tripundra/vertical for Vishvamitra)
    if tilak_style == "vaishnava":
        # Horizontal subtle sandalwood forehead lines behind Tilak
        for hy in (358, 378, 398):
            draw.line([(767.5 - 56, hy), (767.5 + 56, hy)], fill=(242, 236, 222, 165), width=4)
        draw.polygon(
            [
                (767.5 - 15, 318), (767.5 - 7, 318), (767.5 - 6, 424),
                (767.5 + 6, 424), (767.5 + 7, 318), (767.5 + 15, 318),
                (767.5 + 12, 436), (767.5, 446), (767.5 - 12, 436),
            ],
            fill=(252, 250, 245, 255),
        )
        draw.polygon(
            [(767.5 - 4, 322), (767.5 + 4, 322), (767.5 + 3, 430), (767.5, 438), (767.5 - 3, 430)],
            fill=(206, 28, 24, 255),
        )
    else:
        # Rishi sandalwood/vermilion vertical tilak + subtle ash brow crease
        for hy in (362, 380):
            draw.line([(767.5 - 48, hy), (767.5 + 48, hy)], fill=(228, 214, 194, 130), width=3)
        draw.polygon(
            [(767.5 - 8, 326), (767.5 + 8, 326), (767.5 + 6, 436), (767.5, 444), (767.5 - 6, 436)],
            fill=(242, 234, 218, 235),
        )
        draw.polygon(
            [(767.5 - 3, 330), (767.5 + 3, 330), (767.5 + 2, 430), (767.5, 438), (767.5 - 2, 430)],
            fill=(196, 36, 26, 255),
        )

    # Smooth sculpted eyebrows
    for sgn in (-1, 1):
        brow_pts = []
        for bk in range(17):
            bt = bk / 16.0
            bx = 767.5 + sgn * (18.0 + 74.0 * bt)
            by = 468.0 - 13.0 * math.sin(bt * math.pi * 0.92) + 5.0 * (bt ** 2)
            brow_pts.append((bx, by))
        draw.line(brow_pts, fill=(*brow_rgb, 255), width=9, joint="curve")

    # Dignified calm eyes
    eye_y = 514
    for sgn in (-1, 1):
        ex = 767.5 + sgn * 54
        draw.arc((ex - 25, eye_y - 19, ex + 25, eye_y + 8), start=194, end=346, fill=(104, 62, 42, 165), width=3)
        draw.ellipse((ex - 22, eye_y - 10, ex + 22, eye_y + 10), fill=(248, 244, 238, 255))
        draw.ellipse((ex - 10, eye_y - 9, ex + 10, eye_y + 10), fill=(*eye_iris_rgb, 255))
        draw.ellipse((ex - 5, eye_y - 4, ex + 5, eye_y + 6), fill=(16, 12, 10, 255))
        draw.ellipse((ex - 2, eye_y - 3, ex + 2, eye_y + 1), fill=(255, 252, 245, 240))
        draw.arc((ex - 23, eye_y - 11, ex + 23, eye_y + 11), start=188, end=352, fill=(28, 18, 14, 255), width=5)
        draw.arc((ex - 20, eye_y - 6, ex + 20, eye_y + 12), start=22, end=158, fill=(76, 46, 34, 155), width=2)
        if age_lines:
            draw.arc((ex - 22, eye_y + 2, ex + 22, eye_y + 20), start=25, end=155, fill=(116, 70, 50, 115), width=2)

    # Nostrils & gentle serene smile lines
    for sgn in (-1, 1):
        nx = 767.5 + sgn * 14
        draw.ellipse((nx - 6, 650, nx + 6, 658), fill=(88, 46, 32, 185))

    lip_y = 752
    draw.polygon(
        [
            (767.5 - 38, lip_y + 1), (767.5 - 18, lip_y - 6), (767.5, lip_y - 4),
            (767.5 + 18, lip_y - 6), (767.5 + 38, lip_y + 1),
            (767.5 + 20, lip_y + 10), (767.5, lip_y + 12), (767.5 - 20, lip_y + 10),
        ],
        fill=(176, 94, 72, 195),
    )
    draw.line([(767.5 - 40, lip_y), (767.5, lip_y + 3), (767.5 + 40, lip_y)], fill=(96, 46, 34, 210), width=3)

    # Exact L/R mirror symmetry on face half
    final_arr = np.array(img, dtype=np.uint8)
    final_arr[:, 512:768, :] = final_arr[:, 1023:767:-1, :]
    Image.fromarray(final_arr, "RGBA").save(path)


def make_hair_beard_texture(path: str, base_rgb: tuple, streak_rgb: tuple) -> None:
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xx / w
    v = 1.0 - yy / h
    strand = np.sin(u * 210.0 + np.sin(v * 24.0) * 2.0) * 0.5 + np.sin(u * 390.0) * 0.3
    mix = np.clip(0.5 + strand * 0.6, 0.0, 1.0)
    arr = np.zeros((h, w, 4), dtype=np.uint8)
    for c in range(3):
        arr[:, :, c] = np.clip(base_rgb[c] * (1.0 - mix) + streak_rgb[c] * mix, 10, 250).astype(np.uint8)
    arr[:, :, 3] = 255
    Image.fromarray(arr, "RGBA").save(path)


def make_dasharatha_robes_texture(path: str) -> None:
    """1024x1024: u < 0.55 Royal Crimson-Gold Brocade tunic & sash; u >= 0.55 Cream-Gold Silk Dhoti."""
    w, h = 1024, 1024
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xx / w
    v = 1.0 - yy / h

    brocade_mask = u < 0.55
    motif = (np.sin(u * 170.0) * np.cos(v * 170.0)) > 0.32
    pleat = np.sin(u * 90.0) * 14.0

    # Crimson-gold brocade
    br_r = np.where(motif, 206.0, 148.0) + pleat
    br_g = np.where(motif, 142.0, 34.0) + pleat * 0.4
    br_b = np.where(motif, 48.0, 26.0) + pleat * 0.3

    # Cream-gold silk dhoti
    cr_r = 238.0 + pleat
    cr_g = 224.0 + pleat * 0.9
    cr_b = 190.0 + pleat * 0.7
    # Gold zari border on lower hem (v < 0.14)
    zari = (~brocade_mask) & (v < 0.14)
    cr_r = np.where(zari, 214.0, cr_r)
    cr_g = np.where(zari, 162.0, cr_g)
    cr_b = np.where(zari, 46.0, cr_b)

    arr = np.zeros((h, w, 4), dtype=np.uint8)
    arr[:, :, 0] = np.clip(np.where(brocade_mask, br_r, cr_r), 15, 255).astype(np.uint8)
    arr[:, :, 1] = np.clip(np.where(brocade_mask, br_g, cr_g), 15, 255).astype(np.uint8)
    arr[:, :, 2] = np.clip(np.where(brocade_mask, br_b, cr_b), 12, 255).astype(np.uint8)
    arr[:, :, 3] = 255
    Image.fromarray(arr, "RGBA").save(path)


def make_sage_robes_texture(path: str, main_rgb: tuple, border_rgb: tuple) -> None:
    """1024x1024: Pleated ascetic robes / dhoti + woven border."""
    w, h = 1024, 1024
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xx / w
    v = 1.0 - yy / h

    pleat = np.sin(u * 130.0 + np.cos(v * 20.0) * 1.5) * 16.0
    weave = np.sin(u * 420.0) * np.sin(v * 420.0) * 5.0
    border = (v < 0.11) | (v > 0.91)

    arr = np.zeros((h, w, 4), dtype=np.uint8)
    for c in range(3):
        val = np.where(border, border_rgb[c] + weave, main_rgb[c] + pleat + weave)
        arr[:, :, c] = np.clip(val, 15, 252).astype(np.uint8)
    arr[:, :, 3] = 255
    Image.fromarray(arr, "RGBA").save(path)


def make_ornaments_staff_texture(path: str) -> None:
    """512x512: u < 0.45 Carved Temple Gold; 0.45..0.72 Cream Pearl/Rudraksha; u >= 0.72 Polished Wood Staff + Ruby corner."""
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xx / w
    v = 1.0 - yy / h

    carve = np.sin(u * 110.0) * np.cos(v * 110.0) * 16.0
    wood_grain = np.sin(u * 180.0 + np.sin(v * 28.0) * 2.5) * 14.0
    gold_m = u < 0.45
    bead_m = (u >= 0.45) & (u < 0.72)

    r = np.where(gold_m, 228.0 + carve, np.where(bead_m, 238.0 + carve * 0.4, 118.0 + wood_grain))
    g = np.where(gold_m, 174.0 + carve * 0.85, np.where(bead_m, 228.0 + carve * 0.4, 76.0 + wood_grain * 0.7))
    b = np.where(gold_m, 52.0 + carve * 0.4, np.where(bead_m, 206.0 + carve * 0.3, 42.0 + wood_grain * 0.4))

    # Ruby & emerald gem cluster at top-right (u >= 0.72, v >= 0.72)
    ruby = (u >= 0.72) & (v >= 0.72)
    r = np.where(ruby, 188.0, r)
    g = np.where(ruby, 28.0, g)
    b = np.where(ruby, 38.0, b)

    # Dark rudraksha bead band (0.45 <= u < 0.72, v < 0.45)
    rudra = bead_m & (v < 0.45)
    r = np.where(rudra, 92.0 + carve * 0.5, r)
    g = np.where(rudra, 46.0 + carve * 0.3, g)
    b = np.where(rudra, 28.0 + carve * 0.2, b)

    arr = np.zeros((h, w, 4), dtype=np.uint8)
    arr[:, :, 0] = np.clip(r, 15, 255).astype(np.uint8)
    arr[:, :, 1] = np.clip(g, 15, 255).astype(np.uint8)
    arr[:, :, 2] = np.clip(b, 12, 255).astype(np.uint8)
    arr[:, :, 3] = 255
    Image.fromarray(arr, "RGBA").save(path)


def main() -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    # 1. King Dasharatha
    _make_symmetrical_face_skin(os.path.join(OUT_DIR, "Dasharatha_Skin.png"), (224, 174, 138), (225, 225, 222), (82, 92, 74), "vaishnava", True)
    make_hair_beard_texture(os.path.join(OUT_DIR, "Dasharatha_HairBeard.png"), (218, 220, 222), (242, 242, 240))
    make_dasharatha_robes_texture(os.path.join(OUT_DIR, "Dasharatha_Robes.png"))

    # 2. Guru Vashishtha
    _make_symmetrical_face_skin(os.path.join(OUT_DIR, "Vashishtha_Skin.png"), (216, 156, 108), (220, 218, 214), (64, 42, 28), "vaishnava", True)
    make_hair_beard_texture(os.path.join(OUT_DIR, "Vashishtha_HairBeard.png"), (206, 208, 210), (238, 238, 236))
    make_sage_robes_texture(os.path.join(OUT_DIR, "Vashishtha_Robes.png"), (242, 236, 220), (196, 148, 56))

    # 3. Sage Vishvamitra
    _make_symmetrical_face_skin(os.path.join(OUT_DIR, "Vishvamitra_Skin.png"), (194, 130, 84), (72, 68, 64), (58, 36, 22), "rishi", True)
    make_hair_beard_texture(os.path.join(OUT_DIR, "Vishvamitra_HairBeard.png"), (52, 48, 46), (146, 142, 136))
    make_sage_robes_texture(os.path.join(OUT_DIR, "Vishvamitra_Robes.png"), (198, 86, 30), (142, 54, 18))

    # Shared Ornaments, Pearls, Rudraksha & Wooden Staff texture
    make_ornaments_staff_texture(os.path.join(OUT_DIR, "Ch1NPC_OrnamentsStaff.png"))
    print(f"Generated 10 Chapter 1 NPC textures in {OUT_DIR}")


if __name__ == "__main__":
    main()
