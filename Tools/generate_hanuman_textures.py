#!/usr/bin/env python3
"""Generate stylized PBR textures for Lord Hanuman ji and Golden Gada matching reference image."""

import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter


OUT_DIR = os.path.join(
    os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
    "Assets", "Art", "Characters", "Hanuman", "Textures"
)


def make_furskin_texture(path: str) -> None:
    """1024x1024: Left half (x<512) = saffron-russet fur body/tail; Right half = bit-for-bit symmetrical Vanara face."""
    w, h = 1024, 1024
    # Base fur russet-orange for left half, warm golden-peach for right half
    arr = np.zeros((h, w, 4), dtype=np.float32)
    arr[:, :, 3] = 255.0

    yy, xx = np.mgrid[0:h, 0:w]
    v_norm = 1.0 - (yy / float(h))

    # --- LEFT HALF: Textured Saffron-Russet Vanara Fur (x = 0..511) ---
    u_body = xx[:, :512] / 512.0
    v_body = v_norm[:, :512]
    rng = np.random.default_rng(42)
    # Fine vertical & diagonal fur strand noise
    coarse_noise = rng.normal(0.0, 1.0, (h // 4, 128)).astype(np.float32)
    coarse_img = Image.fromarray(((coarse_noise * 0.25 + 0.5).clip(0, 1) * 255).astype(np.uint8), "L")
    coarse_up = np.array(coarse_img.resize((512, h), Image.Resampling.BILINEAR), dtype=np.float32) / 255.0 - 0.5

    strand = (
        np.sin(u_body * 340.0 + np.sin(v_body * 48.0) * 1.4) * 0.5
        + np.sin(u_body * 620.0 + coarse_up * 5.0) * 0.35
        + coarse_up * 1.15
    )
    # Warm chest/limb golden-peach center glow
    glow = np.exp(-((u_body - 0.5) ** 2) / 0.16) * 24.0 + (v_body - 0.45) * 16.0
    r_fur = np.clip(212.0 + strand * 19.0 + glow * 0.95, 95, 252)
    g_fur = np.clip(102.0 + strand * 14.0 + glow * 0.80, 40, 215)
    b_fur = np.clip(42.0 + strand * 9.0 + glow * 0.55, 16, 155)
    arr[:, :512, 0] = r_fur
    arr[:, :512, 1] = g_fur
    arr[:, :512, 2] = b_fur

    # --- RIGHT HALF: Warm Vanara Face Skin (x = 512..1023, strictly mirrored around 767.5) ---
    face_cx = 767.5
    xf = xx[:, 512:].astype(np.float32)
    yf = yy[:, 512:].astype(np.float32)
    dx = np.abs(xf - face_cx)

    # Base warm terracotta-peach face skin
    r_face = np.full_like(xf, 222.0)
    g_face = np.full_like(xf, 138.0)
    b_face = np.full_like(xf, 92.0)

    # Recessed eye socket soft warm umber shadow (v_lat ~ 0.50 -> y ~ 512)
    socket_w = np.exp(-(((dx - 54.0) ** 2) / (2.0 * 34.0 ** 2) + ((yf - 504.0) ** 2) / (2.0 * 24.0 ** 2)))
    # Zygomatic cheekbone & nose bridge highlights
    cheek_hi = np.exp(-(((dx - 78.0) ** 2) / (2.0 * 32.0 ** 2) + ((yf - 592.0) ** 2) / (2.0 * 26.0 ** 2)))
    brow_hi = np.exp(-(((dx - 38.0) ** 2) / (2.0 * 36.0 ** 2) + ((yf - 418.0) ** 2) / (2.0 * 14.0 ** 2)))
    nose_hi = np.exp(-((dx ** 2) / (2.0 * 11.0 ** 2) + ((yf - 565.0) ** 2) / (2.0 * 58.0 ** 2)))
    # Projecting muzzle warm terracotta glow & soft peachy-rose cheek tint
    muzzle_warm = np.exp(-((dx ** 2) / (2.0 * 74.0 ** 2) + ((yf - 734.0) ** 2) / (2.0 * 44.0 ** 2)))
    cheek_rosy = np.exp(-(((dx - 66.0) ** 2) / (2.0 * 36.0 ** 2) + ((yf - 650.0) ** 2) / (2.0 * 28.0 ** 2)))
    # Subtle philtrum vertical groove (between nose y=645 and upper lip y=745)
    philtrum_sh = np.exp(-((dx ** 2) / (2.0 * 6.5 ** 2) + ((yf - 702.0) ** 2) / (2.0 * 24.0 ** 2)))

    r_face = r_face - socket_w * 32.0 + cheek_hi * 16.0 + brow_hi * 16.0 + nose_hi * 18.0 + muzzle_warm * 14.0 + cheek_rosy * 14.0 - philtrum_sh * 12.0
    g_face = g_face - socket_w * 34.0 + cheek_hi * 12.0 + brow_hi * 12.0 + nose_hi * 14.0 - muzzle_warm * 8.0 - cheek_rosy * 10.0 - philtrum_sh * 14.0
    b_face = b_face - socket_w * 28.0 + cheek_hi * 8.0 + brow_hi * 9.0 + nose_hi * 10.0 - muzzle_warm * 14.0 - cheek_rosy * 12.0 - philtrum_sh * 12.0

    # Slight darker perimeter vignette along outer face temples / ears / back of head UV wrap
    edge_fade = np.clip((dx - 165.0) / 85.0, 0.0, 1.0)
    r_face -= edge_fade * 26.0
    g_face -= edge_fade * 28.0
    b_face -= edge_fade * 20.0

    arr[:, 512:, 0] = np.clip(r_face, 40, 255)
    arr[:, 512:, 1] = np.clip(g_face, 28, 240)
    arr[:, 512:, 2] = np.clip(b_face, 18, 220)

    img = Image.fromarray(arr.astype(np.uint8), "RGBA")
    draw = ImageDraw.Draw(img, "RGBA")

    # Draw symmetric facial features on RIGHT side (x >= 767.5), then mirror pixel-exact to left!
    # We'll draw centered strokes symmetrically around face_cx = 767.5, and enforce exact mirror at the end.

    # 1. Vaishnava Urdhva Pundra Tilak on Forehead (y ~ 326..444)
    # Outer bright white U-shaped pillars
    draw.polygon(
        [
            (767.5 - 15, 324),
            (767.5 - 7, 324),
            (767.5 - 6, 426),
            (767.5 + 6, 426),
            (767.5 + 7, 324),
            (767.5 + 15, 324),
            (767.5 + 12, 438),
            (767.5, 448),
            (767.5 - 12, 438),
        ],
        fill=(252, 250, 245, 255),
    )
    # Center vibrant crimson-vermilion tilak streak
    draw.polygon(
        [
            (767.5 - 3.5, 328),
            (767.5 + 3.5, 328),
            (767.5 + 3, 432),
            (767.5, 439),
            (767.5 - 3, 432),
        ],
        fill=(206, 28, 24, 255),
    )

    # 2. Noble expressive dark sculpted eyebrows (smooth 17-pt curve, y ~ 458..480)
    for sgn in (-1, 1):
        brow_pts = []
        for bk in range(17):
            bt = bk / 16.0
            bx = 767.5 + sgn * (18.0 + 76.0 * bt)
            # Smooth arched brow curve: gentle inner rise, peak at bt=0.45, graceful outer taper
            by = 472.0 - 15.0 * math.sin(bt * math.pi * 0.92) + 6.0 * (bt ** 2)
            brow_pts.append((bx, by))
        draw.line(brow_pts, fill=(28, 19, 17, 255), width=8, joint="curve")

    # 3. Serene devotional eyes (y = 516, dx = 54)
    eye_y = 516
    for sgn in (-1, 1):
        ex = 767.5 + sgn * 54
        # Soft upper lid crease
        draw.arc((ex - 26, eye_y - 20, ex + 26, eye_y + 8), start=194, end=346, fill=(138, 72, 48, 165), width=3)
        # Warm bright sclera
        draw.ellipse((ex - 23, eye_y - 11, ex + 23, eye_y + 11), fill=(250, 246, 240, 255))
        # Subtle calm upper eyelid edge (warm skin blend, not sleepy-dark)
        draw.chord((ex - 24, eye_y - 12, ex + 24, eye_y + 3), start=188, end=352, fill=(214, 130, 86, 255))
        # Deep warm amber-brown iris
        draw.ellipse((ex - 11, eye_y - 8, ex + 11, eye_y + 11), fill=(68, 34, 18, 255))
        # Dark pupil
        draw.ellipse((ex - 5, eye_y - 3, ex + 5, eye_y + 7), fill=(16, 10, 8, 255))
        # Warm catchlight
        draw.ellipse((ex - 2, eye_y - 2, ex + 2, eye_y + 2), fill=(255, 252, 242, 245))
        # Upper lash line & gentle lower lash line
        draw.arc((ex - 24, eye_y - 11, ex + 24, eye_y + 11), start=188, end=352, fill=(22, 14, 12, 255), width=5)
        draw.arc((ex - 20, eye_y - 6, ex + 20, eye_y + 12), start=22, end=158, fill=(78, 42, 30, 165), width=2)

    # 4. Gentle nostril shadows under sculpted nose tip (y ~ 658)
    draw.arc((767.5 - 22, 650, 767.5 + 22, 670), start=30, end=150, fill=(132, 68, 44, 140), width=3)
    for sgn in (-1, 1):
        nx = 767.5 + sgn * 15
        draw.ellipse((nx - 6, 654, nx + 6, 661), fill=(102, 48, 30, 185))

    # 5. Sculpted symmetrical Vanara muzzle crease & peaceful closed lips (y ~ 758)
    lip_y = 758
    draw.polygon(
        [
            (767.5 - 48, lip_y + 1),
            (767.5 - 24, lip_y - 7),
            (767.5, lip_y - 4),
            (767.5 + 24, lip_y - 7),
            (767.5 + 48, lip_y + 1),
            (767.5 + 26, lip_y + 11),
            (767.5, lip_y + 13),
            (767.5 - 26, lip_y + 11),
        ],
        fill=(196, 98, 66, 155),
    )
    smile_pts = [
        (767.5 - 52, lip_y - 1),
        (767.5 - 26, lip_y + 3),
        (767.5, lip_y + 4),
        (767.5 + 26, lip_y + 3),
        (767.5 + 52, lip_y - 1),
    ]
    draw.line(smile_pts, fill=(116, 48, 32, 210), width=3, joint="curve")
    draw.arc((767.5 - 24, lip_y + 11, 767.5 + 24, lip_y + 27), start=22, end=158, fill=(142, 72, 48, 130), width=3)

    # Bit-for-bit left/right mirror enforcement on the entire face half (512..767 <= mirror of 768..1023)
    final_arr = np.array(img, dtype=np.uint8)
    final_arr[:, 512:768, :] = final_arr[:, 1023:767:-1, :]
    img = Image.fromarray(final_arr, "RGBA")
    img.save(path)


def make_hair_beard_texture(path: str) -> None:
    """512x512: Rich dark charcoal-espresso hair & facial beard texture with wavy strand detail."""
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xx / w
    v = 1.0 - yy / h

    strand = (
        np.sin(u * 210.0 + np.sin(v * 22.0) * 2.2) * 0.5
        + np.sin(u * 380.0 + np.cos(v * 34.0) * 1.4) * 0.35
        + np.sin(v * 64.0) * 0.15
    )
    sheen = np.exp(-((v - 0.62) ** 2) / 0.08) * 10.0

    arr = np.zeros((h, w, 4), dtype=np.uint8)
    arr[:, :, 0] = np.clip(32.0 + strand * 11.0 + sheen, 12, 74).astype(np.uint8)
    arr[:, :, 1] = np.clip(24.0 + strand * 9.0 + sheen * 0.85, 10, 62).astype(np.uint8)
    arr[:, :, 2] = np.clip(22.0 + strand * 8.0 + sheen * 0.78, 10, 58).astype(np.uint8)
    arr[:, :, 3] = 255
    Image.fromarray(arr, "RGBA").save(path)


def make_dhoti_texture(path: str) -> None:
    """1024x1024: u < 0.70 saffron-gold silk Dhoti with zari hem; u >= 0.70 crimson-orange waist sash."""
    w, h = 1024, 1024
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xx / w
    v = 1.0 - yy / h

    arr = np.zeros((h, w, 4), dtype=np.float32)
    arr[:, :, 3] = 255.0

    saffron_mask = u < 0.70
    pleats_s = np.sin(u * 125.0) * 18.0 + np.sin(u * 260.0 + v * 12.0) * 6.0
    weave_s = (np.sin(u * 480.0) * np.sin(v * 480.0)) * 4.0
    arr[:, :, 0] = np.where(saffron_mask, np.clip(242.0 + pleats_s + weave_s, 145, 255), arr[:, :, 0])
    arr[:, :, 1] = np.where(saffron_mask, np.clip(174.0 + pleats_s * 0.88 + weave_s, 85, 224), arr[:, :, 1])
    arr[:, :, 2] = np.where(saffron_mask, np.clip(30.0 + pleats_s * 0.35, 10, 82), arr[:, :, 2])

    # Zari red + gold ornate lower trim border on saffron dhoti (v < 0.14)
    zari_band = saffron_mask & (v < 0.13)
    gold_motifs = (np.sin(u * 180.0) * np.sin(v * 340.0)) > 0.25
    arr[:, :, 0] = np.where(zari_band, np.where(gold_motifs, 240.0, 178.0), arr[:, :, 0])
    arr[:, :, 1] = np.where(zari_band, np.where(gold_motifs, 192.0, 38.0), arr[:, :, 1])
    arr[:, :, 2] = np.where(zari_band, np.where(gold_motifs, 56.0, 22.0), arr[:, :, 2])

    # Crimson-orange silk waist sash & front center drape (u >= 0.70)
    sash_mask = ~saffron_mask
    pleats_r = np.sin((u - 0.70) * 180.0) * 16.0 + np.cos(v * 32.0) * 8.0
    arr[:, :, 0] = np.where(sash_mask, np.clip(208.0 + pleats_r, 118, 245), arr[:, :, 0])
    arr[:, :, 1] = np.where(sash_mask, np.clip(62.0 + pleats_r * 0.55, 22, 112), arr[:, :, 1])
    arr[:, :, 2] = np.where(sash_mask, np.clip(22.0 + pleats_r * 0.25, 10, 52), arr[:, :, 2])

    # Gold border lines along edges of sash
    sash_border = sash_mask & ((v < 0.10) | (v > 0.90))
    arr[:, :, 0] = np.where(sash_border, 232.0, arr[:, :, 0])
    arr[:, :, 1] = np.where(sash_border, 178.0, arr[:, :, 1])
    arr[:, :, 2] = np.where(sash_border, 46.0, arr[:, :, 2])

    Image.fromarray(arr.astype(np.uint8), "RGBA").save(path)


def make_gold_texture(path: str) -> None:
    """512x512: Carved temple gold + jewel inset corner (u >= 0.65, v >= 0.65)."""
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xx / w
    v = 1.0 - yy / h

    carving = (
        np.sin(u * 96.0) * np.cos(v * 96.0) * 20.0
        + np.sin(u * 210.0) * 8.0
        + (v - 0.5) * 18.0
    )
    arr = np.zeros((h, w, 4), dtype=np.float32)
    arr[:, :, 0] = np.clip(228.0 + carving, 145, 255)
    arr[:, :, 1] = np.clip(174.0 + carving * 0.86, 102, 232)
    arr[:, :, 2] = np.clip(52.0 + carving * 0.45, 20, 128)
    arr[:, :, 3] = 255.0

    # Deep ruby jewel inset block (u >= 0.65, v >= 0.65)
    jewel = (u >= 0.65) & (v >= 0.65)
    sparkle = np.exp(-(((u - 0.82) ** 2 + (v - 0.82) ** 2) / 0.012)) * 70.0
    arr[:, :, 0] = np.where(jewel, np.clip(186.0 + sparkle, 95, 255), arr[:, :, 0])
    arr[:, :, 1] = np.where(jewel, np.clip(24.0 + sparkle * 0.65, 10, 210), arr[:, :, 1])
    arr[:, :, 2] = np.where(jewel, np.clip(38.0 + sparkle * 0.70, 14, 215), arr[:, :, 2])

    Image.fromarray(arr.astype(np.uint8), "RGBA").save(path)


def make_garland_texture(path: str) -> None:
    """512x512: u < 0.65 Jasmine white + marigold orange + tulsi green garland; u >= 0.65 white Janeu."""
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xx / w
    v = 1.0 - yy / h

    arr = np.zeros((h, w, 4), dtype=np.float32)
    arr[:, :, 3] = 255.0

    # Repeating flower pattern along v with subtle petal texture
    cyc = np.mod(v * 5.0, 1.0)
    petal = (np.sin(u * 140.0) * np.cos(v * 220.0)) * 18.0
    # Default: creamy jasmine white
    r = np.full_like(u, 246.0) + petal * 0.5
    g = np.full_like(u, 244.0) + petal * 0.5
    b = np.full_like(u, 230.0) + petal * 0.4

    # Marigold orange band (0.58 <= cyc < 0.84)
    marigold = (cyc >= 0.58) & (cyc < 0.84)
    r = np.where(marigold, 238.0 + petal, r)
    g = np.where(marigold, 114.0 + petal * 0.8, g)
    b = np.where(marigold, 18.0 + petal * 0.3, b)

    # Green tulsi leaf band (cyc >= 0.84)
    green = cyc >= 0.84
    r = np.where(green, 46.0 + petal * 0.6, r)
    g = np.where(green, 122.0 + petal, g)
    b = np.where(green, 42.0 + petal * 0.5, b)

    # Janeu twisted cotton thread on u >= 0.65
    janeu = u >= 0.65
    twist = np.sin(v * 180.0 + u * 60.0) * 10.0
    r = np.where(janeu, 244.0 + twist, r)
    g = np.where(janeu, 238.0 + twist, g)
    b = np.where(janeu, 224.0 + twist, b)

    arr[:, :, 0] = np.clip(r, 15, 255)
    arr[:, :, 1] = np.clip(g, 15, 255)
    arr[:, :, 2] = np.clip(b, 12, 255)
    Image.fromarray(arr.astype(np.uint8), "RGBA").save(path)


def make_gada_texture(path: str) -> None:
    """512x512: Embossed antique golden Gada texture (diagonal fluted handle + mandala mace head)."""
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xx / w
    v = 1.0 - yy / h

    shaft = u < 0.45
    flutes = np.sin((u * 90.0 + v * 110.0)) * 26.0
    emboss = (
        np.sin(u * 120.0) * np.cos(v * 84.0) * 22.0
        + np.sin(v * 140.0) * 14.0
        + np.cos(u * 64.0) * 10.0
    )
    pattern = np.where(shaft, flutes, emboss)

    arr = np.zeros((h, w, 4), dtype=np.float32)
    arr[:, :, 0] = np.clip(226.0 + pattern, 128, 255)
    arr[:, :, 1] = np.clip(170.0 + pattern * 0.85, 86, 230)
    arr[:, :, 2] = np.clip(48.0 + pattern * 0.42, 16, 120)
    arr[:, :, 3] = 255.0
    Image.fromarray(arr.astype(np.uint8), "RGBA").save(path)


def main() -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    make_furskin_texture(os.path.join(OUT_DIR, "Hanuman_FurSkin.png"))
    make_hair_beard_texture(os.path.join(OUT_DIR, "Hanuman_HairBeard.png"))
    make_dhoti_texture(os.path.join(OUT_DIR, "Hanuman_Dhoti.png"))
    make_gold_texture(os.path.join(OUT_DIR, "Hanuman_Gold.png"))
    make_garland_texture(os.path.join(OUT_DIR, "Hanuman_Garland.png"))
    make_gada_texture(os.path.join(OUT_DIR, "Hanuman_Gada.png"))
    print(f"Generated 6 Hanuman textures in {OUT_DIR}")


if __name__ == "__main__":
    main()
