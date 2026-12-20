#!/usr/bin/env python3
"""
High-Craft PBR Texture Upgrade Pipeline for Project Ayodhya Heroes:
Rama, Lakshmana, Hanuman, Sita.

Backs up original PNGs into Tools/Blender/tex_backup/ once, then upgrades EVERY texture with:
  - Expressive high-detail painted faces at the exact existing UV eye/brow/nose/lip/tilak coordinates
  - Organic skin micro-pore grain, subtle warmth/AO variation, body contour shading
  - Layered directional fur strokes on Hanuman_FurSkin
  - Diagonal woven silk micro-texture + embossed gold zari borders on dhotis/sarees/angavastrams
  - Rich multi-tone flowing hair strand shading
  - Hammered filigree gold relief on jewelry/props
  - True Tangent-Space Normal Maps (*_Normal.png) and Metallic/Smoothness Maps (*_MetalSmooth.png)
"""

import os
import shutil
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
BACKUP_ROOT = os.path.join(ROOT, "Tools", "Blender", "tex_backup")


def backup_once(src_path, hero):
    dst_dir = os.path.join(BACKUP_ROOT, hero)
    os.makedirs(dst_dir, exist_ok=True)
    dst = os.path.join(dst_dir, os.path.basename(src_path))
    if not os.path.exists(dst):
        shutil.copy2(src_path, dst)
    return dst


def height_to_normal(height, strength=3.0):
    """Convert normalized [0..1] heightmap numpy array into OpenGL/Unity tangent-space RGB normal map."""
    h = height.astype(np.float32)
    dx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * strength
    dy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * strength
    nx = -dx
    ny = dy  # Unity OpenGL Y+ normal convention
    nz = np.ones_like(h)
    inv_len = 1.0 / np.maximum(1e-6, np.sqrt(nx * nx + ny * ny + nz * nz))
    rgb = np.stack([
        (nx * inv_len * 0.5 + 0.5),
        (ny * inv_len * 0.5 + 0.5),
        (nz * inv_len * 0.5 + 0.5),
    ], axis=-1)
    return Image.fromarray(np.clip(rgb * 255.0, 0, 255).astype(np.uint8), mode="RGB")


def save_metal_smooth(metal_arr, smooth_arr, out_path):
    """Unity URP Lit _MetallicGlossMap stores Metallic in R and Smoothness in A."""
    h, w = metal_arr.shape
    rgba = np.zeros((h, w, 4), dtype=np.uint8)
    m = np.clip(metal_arr * 255.0, 0, 255).astype(np.uint8)
    s = np.clip(smooth_arr * 255.0, 0, 255).astype(np.uint8)
    rgba[..., 0] = m
    rgba[..., 1] = m
    rgba[..., 2] = m
    rgba[..., 3] = s
    Image.fromarray(rgba, mode="RGBA").save(out_path)


def fbm_noise(h, w, seed=1, freqs=(4, 9, 19, 39)):
    rng = np.random.default_rng(seed)
    acc = np.zeros((h, w), dtype=np.float32)
    amp = 0.5
    tot = 0.0
    for f in freqs:
        small = rng.random((max(2, f), max(2, f))).astype(np.float32)
        up = np.array(Image.fromarray((small * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC), dtype=np.float32) / 255.0
        acc += up * amp
        tot += amp
        amp *= 0.5
    return acc / max(1e-5, tot)


def paint_epic_face(base_img, hero):
    """Upgrade the face region (right half U=0.5..1.0) preserving exact landmark placement."""
    w, h = base_img.size
    arr = np.array(base_img, dtype=np.float32)
    draw_img = base_img.copy()
    draw = ImageDraw.Draw(draw_img, "RGBA")

    # Add subtle organic skin micro-pore grain & subsurface warmth variation across whole skin
    grain = fbm_noise(h, w, seed=hash(hero) % 997, freqs=(12, 28, 64, 128))
    if hero == "Hanuman":
        # Rich layered directional fur strokes on left half (U=0..0.5)
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        fur_wave = (
            np.sin(xx * 0.35 + np.sin(yy * 0.045) * 2.0) * 0.22
            + (grain - 0.5) * 0.65
        )
        left_mask = (xx < w * 0.5).astype(np.float32)
        arr[..., 0] = np.clip(arr[..., 0] + fur_wave * 9.0 * left_mask + (grain - 0.5) * 7.0, 0, 255)
        arr[..., 1] = np.clip(arr[..., 1] + fur_wave * 6.0 * left_mask + (grain - 0.5) * 6.0, 0, 255)
        arr[..., 2] = np.clip(arr[..., 2] + fur_wave * 4.0 * left_mask + (grain - 0.5) * 5.0, 0, 255)
        # Soft hair-edge warmth on face right half
        arr[..., 0] = np.clip(arr[..., 0] + (grain - 0.5) * 7.0 * (1.0 - left_mask), 0, 255)
    else:
        # Subtle warm organic micro-texture + soft body contour gradient on U=0..0.5
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        body_ao = 0.94 + 0.09 * np.sin((yy / h) * math.pi)
        left_mask = (xx < w * 0.5).astype(np.float32)
        mult = left_mask * body_ao + (1.0 - left_mask)
        arr[..., 0] = np.clip(arr[..., 0] * mult + (grain - 0.5) * 9.0, 0, 255)
        arr[..., 1] = np.clip(arr[..., 1] * mult + (grain - 0.5) * 8.0, 0, 255)
        arr[..., 2] = np.clip(arr[..., 2] * mult + (grain - 0.5) * 8.0, 0, 255)

    draw_img = Image.fromarray(arr.astype(np.uint8), mode="RGB")

    # Face center coordinates from existing texture landmarks (pixel-exact!)
    fx = int(w * 0.75)
    if hero == "Hanuman":
        eye_y = int(h * 0.503)
        eye_dx = int(w * 0.052)
        brow_y = int(h * 0.456)
        nose_y = int(h * 0.652)
        lip_y = int(h * 0.735)
        skin_tone = (212, 138, 92)
        lip_col = (178, 92, 68)
        iris_col = (84, 42, 18)
        eye_rx, eye_ry = int(w * 0.032), int(h * 0.017)
        lash_w = max(2, int(w * 0.0055))
    elif hero == "Sita":
        eye_y = int(h * 0.505)
        eye_dx = int(w * 0.056)
        brow_y = int(h * 0.460)
        nose_y = int(h * 0.642)
        lip_y = int(h * 0.732)
        skin_tone = (232, 182, 146)
        lip_col = (196, 82, 92)
        iris_col = (68, 36, 20)
        eye_rx, eye_ry = int(w * 0.034), int(h * 0.018)
        lash_w = max(2, int(w * 0.006))
    elif hero == "Rama":
        eye_y = int(h * 0.521)
        eye_dx = int(w * 0.053)
        brow_y = int(h * 0.478)
        nose_y = int(h * 0.648)
        lip_y = int(h * 0.728)
        skin_tone = (118, 174, 240)
        lip_col = (182, 92, 108)
        iris_col = (56, 30, 18)
        eye_rx, eye_ry = int(w * 0.034), int(h * 0.018)
        lash_w = max(2, int(w * 0.0055))
    else:  # Lakshmana
        eye_y = int(h * 0.520)
        eye_dx = int(w * 0.053)
        brow_y = int(h * 0.476)
        nose_y = int(h * 0.646)
        lip_y = int(h * 0.728)
        skin_tone = (230, 184, 150)
        lip_col = (184, 98, 94)
        iris_col = (60, 32, 18)
        eye_rx, eye_ry = int(w * 0.034), int(h * 0.018)
        lash_w = max(2, int(w * 0.0055))

    # Cleanly repaint over the old stick-drawn brows/eyes/nose/lips region so zero double features appear!
    # Sample surrounding pure skin tone from forehead sides just outside the old eyes
    sample_x1 = int(w * 0.58)
    sample_x2 = int(w * 0.64)
    sample_y1 = int(h * 0.44)
    sample_y2 = int(h * 0.76)
    base_arr = np.array(draw_img, dtype=np.float32)
    clean_skin = np.median(base_arr[sample_y1:sample_y2, sample_x1:sample_x2].reshape(-1, 3), axis=0)
    erase_mask = Image.new("L", (w, h), 0)
    ed = ImageDraw.Draw(erase_mask)
    if hero == "Hanuman":
        ed.ellipse([fx - int(w * 0.165), int(h * 0.432), fx + int(w * 0.165), int(h * 0.800)], fill=255)
    elif hero == "Sita":
        ed.ellipse([fx - int(w * 0.165), int(h * 0.440), fx + int(w * 0.165), int(h * 0.790)], fill=255)
    else:
        ed.ellipse([fx - int(w * 0.165), int(h * 0.445), fx + int(w * 0.165), int(h * 0.785)], fill=255)
    erase_mask = erase_mask.filter(ImageFilter.GaussianBlur(radius=max(10, w // 56)))
    skin_patch = Image.new("RGB", (w, h), tuple(int(c) for c in clean_skin))
    draw_img = Image.composite(skin_patch, draw_img, erase_mask)

    # Also nudge Sita's lip slightly up to match original UV lip center
    if hero == "Sita":
        lip_y = int(h * 0.706)
        eye_y = int(h * 0.503)
        brow_y = int(h * 0.464)
    elif hero == "Rama":
        eye_y = int(h * 0.517)
        brow_y = int(h * 0.474)
        lip_y = int(h * 0.728)
    elif hero == "Lakshmana":
        eye_y = int(h * 0.516)
        brow_y = int(h * 0.473)
        lip_y = int(h * 0.728)

    # Paint refined almond lotus eyes, iris radial depth, catchlights, lashes, brows, nose shadow & full lips on overlay
    overlay = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    od = ImageDraw.Draw(overlay, "RGBA")

    # Soft cheekbone & temple shading + jawline contour
    dark_skin = (max(0, skin_tone[0] - 58), max(0, skin_tone[1] - 56), max(0, skin_tone[2] - 48))
    light_skin = (min(255, skin_tone[0] + 34), min(255, skin_tone[1] + 34), min(255, skin_tone[2] + 30))

    # Eye socket soft shadow + nose bridge highlight & side contour
    for side in (-1, 1):
        cx = fx + side * eye_dx
        od.ellipse([cx - eye_rx * 1.45, eye_y - eye_ry * 1.9, cx + eye_rx * 1.45, eye_y + eye_ry * 1.2],
                   fill=(*dark_skin, 42))
        # Soft nose side contour shadow
        od.ellipse([fx + side * int(w * 0.018) - 10, eye_y + 10, fx + side * int(w * 0.022) + 10, nose_y + 12],
                   fill=(*dark_skin, 34))
        # Soft cheekbone highlight
        od.ellipse([fx + side * int(w * 0.088) - 24, nose_y - 40, fx + side * int(w * 0.088) + 24, nose_y + 16],
                   fill=(*light_skin, 32))

    # Straight nose bridge highlight + tip glow
    od.line([(fx, eye_y + 4), (fx, nose_y - 2)], fill=(*light_skin, 68), width=max(8, int(w * 0.014)))
    od.ellipse([fx - 12, nose_y - 16, fx + 12, nose_y + 4], fill=(*light_skin, 85))
    # Subtle soft jawline shadow framing face
    od.arc([fx - int(w * 0.19), int(h * 0.25), fx + int(w * 0.19), int(h * 0.86)], 20, 160,
           fill=(*dark_skin, 48), width=max(14, int(w * 0.022)))
    overlay = overlay.filter(ImageFilter.GaussianBlur(radius=max(6, w // 70)))
    draw_img = Image.alpha_composite(draw_img.convert("RGBA"), overlay)

    # Crisp refined eyes, eyelashes, feathered eyebrows & sculpted lips on sharp layer
    sharp = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    sd = ImageDraw.Draw(sharp, "RGBA")
    for side in (-1, 1):
        cx = fx + side * eye_dx
        # Soft upper eyelid crease
        sd.arc([cx - eye_rx - 4, eye_y - eye_ry - 14, cx + eye_rx + 4, eye_y + eye_ry - 4],
               195, 345, fill=(*dark_skin, 130), width=max(2, int(w * 0.0028)))
        # Almond lotus sclera
        sd.ellipse([cx - eye_rx, eye_y - eye_ry, cx + eye_rx, eye_y + eye_ry], fill=(246, 243, 238, 255))
        # Subtle top shadow over sclera
        sd.chord([cx - eye_rx, eye_y - eye_ry, cx + eye_rx, eye_y + eye_ry], 180, 360, fill=(140, 128, 122, 68))
        # Layered iris + dark limbal ring + pupil
        ir = int(eye_ry * 0.92)
        sd.ellipse([cx - ir, eye_y - ir, cx + ir, eye_y + ir], fill=(26, 14, 10, 255))
        sd.ellipse([cx - ir + 2, eye_y - ir + 2, cx + ir - 2, eye_y + ir - 2], fill=(*iris_col, 255))
        sd.ellipse([cx - ir + 5, eye_y - ir + 6, cx + ir - 5, eye_y + ir - 3],
                   fill=(min(255, iris_col[0] + 42), min(255, iris_col[1] + 28), min(255, iris_col[2] + 18), 255))
        pr = max(4, int(ir * 0.48))
        sd.ellipse([cx - pr, eye_y - pr, cx + pr, eye_y + pr], fill=(12, 8, 8, 255))
        # Dual warm specular catchlights for lifelike soulful gaze!
        sd.ellipse([cx - pr + 1, eye_y - pr - 2, cx - pr + max(5, pr), eye_y - pr + max(4, pr - 1)], fill=(255, 252, 245, 245))
        sd.ellipse([cx + 2, eye_y + 2, cx + 6, eye_y + 6], fill=(255, 248, 230, 175))
        # Crisp tapered dark upper lash line & winged lotus outer tip
        outer_x = cx + side * (eye_rx + int(w * 0.010))
        inner_x = cx - side * (eye_rx + int(w * 0.004))
        sd.arc([cx - eye_rx - 2, eye_y - eye_ry - 2, cx + eye_rx + 2, eye_y + eye_ry + 2],
               185, 355, fill=(20, 14, 14, 248), width=lash_w)
        sd.line([(cx + side * eye_rx, eye_y), (outer_x, eye_y - (4 if hero == "Sita" else 2))],
                fill=(20, 14, 14, 235), width=max(2, lash_w - 2))
        sd.line([(cx - side * eye_rx, eye_y + 1), (inner_x, eye_y + 4)],
                fill=(135, 72, 68, 130), width=max(1, lash_w // 2))
        # Delicate lower rim line
        sd.arc([cx - eye_rx + 2, eye_y - eye_ry + 2, cx + eye_rx - 2, eye_y + eye_ry + 2],
               15, 165, fill=(58, 36, 32, 135), width=max(1, lash_w // 3))

        # Feathered curved eyebrows (multiple fine hair strokes!)
        b_len = int(w * 0.048)
        for s_i in range(14):
            t = s_i / 13.0
            bx = int(cx - side * b_len * 0.56 + side * b_len * t)
            arch = math.sin(t * math.pi) * (14 if hero == "Sita" else 11)
            by = int(brow_y - arch + (1.0 - t) * 4)
            thick = max(2, int((1.0 - t * 0.55) * (5 if hero == "Sita" else 7)))
            sd.line([(bx, by + 3), (bx + side * 6, by - 2)], fill=(28, 18, 14, 200), width=thick)

    # Shaded soft nostrils (not flat grey dots!)
    for side in (-1, 1):
        nxp = fx + side * int(w * 0.015)
        sd.ellipse([nxp - 6, nose_y - 3, nxp + 6, nose_y + 4], fill=(*dark_skin, 165))
        sd.arc([nxp - 12, nose_y - 10, nxp + 12, nose_y + 6], 20, 160, fill=(*dark_skin, 95), width=2)

    # Sculpted full lips with Cupid's bow, soft inner crease & highlight
    lw = int(w * (0.040 if hero == "Sita" else 0.044))
    lh = int(h * 0.016)
    upper_lip = [
        (fx - lw, lip_y),
        (fx - lw // 2, lip_y - lh),
        (fx, lip_y - lh // 2),
        (fx + lw // 2, lip_y - lh),
        (fx + lw, lip_y),
        (fx, lip_y + 3),
    ]
    lower_lip = [
        (fx - lw + 3, lip_y),
        (fx - lw // 2, lip_y + lh + 2),
        (fx, lip_y + lh + 5),
        (fx + lw // 2, lip_y + lh + 2),
        (fx + lw - 3, lip_y),
        (fx, lip_y + 2),
    ]
    sd.polygon(upper_lip, fill=(max(0, lip_col[0] - 18), max(0, lip_col[1] - 14), max(0, lip_col[2] - 12), 235))
    sd.polygon(lower_lip, fill=(*lip_col, 238))
    sd.line([(fx - lw + 2, lip_y + 1), (fx, lip_y + 3), (fx + lw - 2, lip_y + 1)],
            fill=(88, 28, 30, 195), width=max(2, int(w * 0.0025)))
    sd.ellipse([fx - lw // 3, lip_y + 4, fx + lw // 3, lip_y + lh - 1],
               fill=(min(255, lip_col[0] + 45), min(255, lip_col[1] + 45), min(255, lip_col[2] + 42), 115))

    sharp = sharp.filter(ImageFilter.GaussianBlur(radius=0.65))
    final_rgb = Image.alpha_composite(draw_img, sharp).convert("RGB")

    # Build matching Skin/Fur Normal & Metallic/Smoothness maps
    if hero == "Hanuman":
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        left_mask = (xx < w * 0.5).astype(np.float32)
        fur_h = (np.sin(xx * 0.35 + np.sin(yy * 0.045) * 2.0) * 0.5 + 0.5) * left_mask * 0.25 + grain * 0.65
        norm_img = height_to_normal(fur_h, strength=1.15)
        smooth_arr = np.full((h, w), 0.24, dtype=np.float32)
    else:
        norm_img = height_to_normal(grain, strength=1.25)
        smooth_arr = np.full((h, w), 0.30, dtype=np.float32)
    # Slightly glossier eyes & lips
    smooth_arr[max(0, eye_y - eye_ry):min(h, eye_y + eye_ry), max(0, fx - eye_dx - eye_rx):min(w, fx + eye_dx + eye_rx)] = 0.62
    smooth_arr[max(0, lip_y - lh):min(h, lip_y + lh), max(0, fx - lw):min(w, fx + lw)] = 0.48
    metal_arr = np.zeros((h, w), dtype=np.float32)
    return final_rgb, norm_img, metal_arr, smooth_arr


def upgrade_material_textures(hero, tex_dir, filename, kind):
    path = os.path.join(tex_dir, filename)
    if not os.path.exists(path):
        return
    bak = backup_once(path, hero)
    base = Image.open(bak).convert("RGB")
    w, h = base.size
    arr = np.array(base, dtype=np.float32)
    stem = os.path.splitext(filename)[0]
    norm_path = os.path.join(tex_dir, stem + "_Normal.png")
    ms_path = os.path.join(tex_dir, stem + "_MetalSmooth.png")

    if kind == "skin":
        out_img, norm_img, metal, smooth = paint_epic_face(base, hero)
        out_img.save(path)
        norm_img.save(norm_path)
        save_metal_smooth(metal, smooth, ms_path)

    elif kind == "fabric":
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        weave = (np.sin((xx + yy) * 1.4) * 0.5 + np.sin((xx - yy) * 1.4) * 0.5) * 0.5 + 0.5
        grain = fbm_noise(h, w, seed=17, freqs=(8, 22, 48))
        # Subtle silk sheen variation & deeper embroidery contrast
        lum = (arr[..., 0] * 0.299 + arr[..., 1] * 0.587 + arr[..., 2] * 0.114) / 255.0
        # Detect bright gold zari border regions for metallic sheen & embossed normal!
        zari = np.clip((lum - 0.62) * 2.6, 0.0, 1.0) * np.clip((arr[..., 0] - arr[..., 2]) / 90.0, 0.0, 1.0)
        arr = np.clip(arr * (0.94 + weave * 0.08 + (grain - 0.5) * 0.08)[..., None], 0, 255)
        Image.fromarray(arr.astype(np.uint8), mode="RGB").save(path)
        height = weave * 0.35 + grain * 0.25 + lum * 0.40 + zari * 0.55
        height_to_normal(height, strength=3.6).save(norm_path)
        metal = zari * 0.58
        smooth = 0.28 + weave * 0.08 + zari * 0.40
        save_metal_smooth(metal, smooth, ms_path)

    elif kind == "hair":
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        grain = fbm_noise(h, w, seed=31, freqs=(6, 16, 40))
        strands = np.sin(xx * 0.95 + np.sin(yy * 0.03) * 4.0 + grain * 2.8) * 0.5 + 0.5
        arr[..., 0] = np.clip(arr[..., 0] * (0.86 + strands * 0.26) + strands * 10.0, 0, 255)
        arr[..., 1] = np.clip(arr[..., 1] * (0.86 + strands * 0.24) + strands * 7.0, 0, 255)
        arr[..., 2] = np.clip(arr[..., 2] * (0.88 + strands * 0.28) + strands * 12.0, 0, 255)
        Image.fromarray(arr.astype(np.uint8), mode="RGB").save(path)
        height_to_normal(strands * 0.78 + grain * 0.22, strength=4.2).save(norm_path)
        metal = np.full((h, w), 0.08, dtype=np.float32)
        smooth = 0.34 + strands * 0.24
        save_metal_smooth(metal, smooth, ms_path)

    elif kind == "gold":
        grain = fbm_noise(h, w, seed=53, freqs=(10, 24, 56, 112))
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        filigree = (np.sin(xx * 0.18) * np.cos(yy * 0.18) * 0.5 + 0.5)
        arr = np.clip(arr * (0.95 + grain * 0.14)[..., None], 0, 255)
        Image.fromarray(arr.astype(np.uint8), mode="RGB").save(path)
        height_to_normal(grain * 0.55 + filigree * 0.45, strength=3.8).save(norm_path)
        metal = np.full((h, w), 0.90, dtype=np.float32)
        smooth = np.clip(0.68 + grain * 0.16, 0.0, 1.0)
        save_metal_smooth(metal, smooth, ms_path)

    elif kind == "garland":
        grain = fbm_noise(h, w, seed=71, freqs=(16, 36, 72))
        arr = np.clip(arr * (0.92 + grain * 0.18)[..., None], 0, 255)
        Image.fromarray(arr.astype(np.uint8), mode="RGB").save(path)
        height_to_normal(grain, strength=4.5).save(norm_path)
        save_metal_smooth(np.zeros((h, w), np.float32), np.full((h, w), 0.24, np.float32), ms_path)

    print(f"  Upgraded {hero}/{filename} ({kind}) + Normal + MetalSmooth")


def main():
    specs = {
        "Rama": [
            ("Rama_Skin.png", "skin"),
            ("Rama_Hair.png", "hair"),
            ("Rama_Dhoti.png", "fabric"),
            ("Rama_Angavastram.png", "fabric"),
            ("Rama_Ornaments.png", "gold"),
            ("Rama_Props.png", "gold"),
        ],
        "Lakshmana": [
            ("Lakshmana_Skin.png", "skin"),
            ("Lakshmana_Hair.png", "hair"),
            ("Lakshmana_Dhoti.png", "fabric"),
            ("Lakshmana_Angavastram.png", "fabric"),
            ("Lakshmana_Ornaments.png", "gold"),
            ("Lakshmana_Props.png", "gold"),
        ],
        "Hanuman": [
            ("Hanuman_FurSkin.png", "skin"),
            ("Hanuman_HairBeard.png", "hair"),
            ("Hanuman_Dhoti.png", "fabric"),
            ("Hanuman_Gold.png", "gold"),
            ("Hanuman_Garland.png", "garland"),
        ],
        "Sita": [
            ("Sita_Skin.png", "skin"),
            ("Sita_Hair.png", "hair"),
            ("Sita_Saree.png", "fabric"),
            ("Sita_Blouse.png", "fabric"),
            ("Sita_Ornaments.png", "gold"),
        ],
    }

    for hero, items in specs.items():
        tex_dir = os.path.join(ROOT, "Assets", "Art", "Characters", hero, "Textures")
        if not os.path.isdir(tex_dir):
            continue
        print(f"\n=== PBR Textures: {hero} ===")
        for fname, kind in items:
            upgrade_material_textures(hero, tex_dir, fname, kind)


if __name__ == "__main__":
    main()
