#!/usr/bin/env python3
"""
High-Craft PBR Texture Upgrade Pipeline for Ravana (King of Lanka) & Chandrahas Sword.

Reads backups from Tools/Blender/tex_backup/Ravana/ (never destroys originals),
and writes upgraded diffuse + tangent-space Normal (*_Normal.png) +
Metallic/Smoothness (*_MetalSmooth.png) textures to Assets/Art/Characters/Ravana/Textures/.

Design Goals:
  - Preserve Rakshasa-matched slate ash-charcoal warrior skin tone & white/red tilak
  - Upgrade skin with pore micro-grain, muscular pectoral/ab/arm shading, blazing amber-gold
    fierce lotus-demon eyes with catchlights, feathered arched brows, nose/cheek highlight depth
  - Hair/Beard: glossy jet-ebony multi-tone directional hair strands + normal relief
  - Dhoti: rich imperial Lanka purple silk weave + antique gold damask brocade + crimson/gold patka
  - Cape: deep royal velvet crimson-plum mantle with lush ornate gold zari temple border
  - GoldArmor: hammered royal Lanka gold with fine filigree engraving + ruby/emerald jewel inlays
    (eliminating the flat grey polka-dot ovals!)
  - Chandrahas: etched moonlit Damascus steel fuller + razor edge + ornate gold hilt & ruby inlays
"""

import os
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
BACKUP_DIR = os.path.join(ROOT, "Tools", "Blender", "tex_backup", "Ravana")
OUT_DIR = os.path.join(ROOT, "Assets", "Art", "Characters", "Ravana", "Textures")


def fbm_noise(h, w, seed=1, freqs=(4, 10, 22, 48)):
    rng = np.random.default_rng(seed)
    acc = np.zeros((h, w), dtype=np.float32)
    amp = 0.5
    tot = 0.0
    for f in freqs:
        small = rng.random((max(2, f), max(2, f))).astype(np.float32)
        up = np.array(
            Image.fromarray((small * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC),
            dtype=np.float32,
        ) / 255.0
        acc += up * amp
        tot += amp
        amp *= 0.5
    return acc / max(1e-5, tot)


def height_to_normal(height, strength=3.0):
    h = height.astype(np.float32)
    dx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * strength
    dy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * strength
    nx = -dx
    ny = dy  # Unity OpenGL Y+ convention
    nz = np.ones_like(h)
    inv = 1.0 / np.maximum(1e-6, np.sqrt(nx * nx + ny * ny + nz * nz))
    rgb = np.stack([nx * inv * 0.5 + 0.5, ny * inv * 0.5 + 0.5, nz * inv * 0.5 + 0.5], axis=-1)
    return Image.fromarray(np.clip(rgb * 255.0, 0, 255).astype(np.uint8), mode="RGB")


def save_metal_smooth(metal, smooth, out_path):
    h, w = metal.shape
    rgba = np.zeros((h, w, 4), dtype=np.uint8)
    m = np.clip(metal * 255.0, 0, 255).astype(np.uint8)
    s = np.clip(smooth * 255.0, 0, 255).astype(np.uint8)
    rgba[..., 0] = m
    rgba[..., 1] = m
    rgba[..., 2] = m
    rgba[..., 3] = s
    Image.fromarray(rgba, mode="RGBA").save(out_path)


def upgrade_skin():
    w, h = 1024, 1024
    # Slate ash-charcoal skin matching Rakshasa reference (slightly richer depth & warmth!)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    grain = fbm_noise(h, w, seed=101, freqs=(8, 20, 48, 96))
    pores = fbm_noise(h, w, seed=202, freqs=(24, 64, 128))

    arr = np.zeros((h, w, 3), dtype=np.float32)
    arr[..., 0] = 60.0 + (grain - 0.5) * 14.0 + (pores - 0.5) * 6.0
    arr[..., 1] = 65.0 + (grain - 0.5) * 14.0 + (pores - 0.5) * 6.0
    arr[..., 2] = 73.0 + (grain - 0.5) * 16.0 + (pores - 0.5) * 6.0

    # Body muscular contour shading (left half U < 0.5)
    body_mask = (xx < 512).astype(np.float32)
    u_b = xx / 512.0
    v_b = 1.0 - (yy / float(h))
    pec_hi = np.exp(-(((np.abs(u_b - 0.5) - 0.19) ** 2) / 0.025 + ((v_b - 0.72) ** 2) / 0.012)) * 30.0
    ab_hi = (np.sin(v_b * math.pi * 8.0) * 0.5 + 0.5) * np.exp(-((u_b - 0.5) ** 2) / 0.065) * 14.0
    center_ao = -np.exp(-((u_b - 0.5) ** 2) / 0.002) * 18.0
    limb_grad = (v_b - 0.45) * 18.0
    body_delta = (pec_hi + ab_hi + center_ao + limb_grad) * body_mask
    arr += body_delta[..., None]

    # Symmetric face contouring (right half U >= 0.5, center x = 768)
    face_mask = (xx >= 512).astype(np.float32)
    dx = np.abs(xx - 768.0)
    nose_hi = np.exp(-(dx ** 2 / (2 * 18.0 ** 2) + (yy - 565.0) ** 2 / (2 * 52.0 ** 2)))
    brow_hi = np.exp(-(((dx - 58.0) ** 2) / (2 * 38.0 ** 2) + (yy - 472.0) ** 2 / (2 * 16.0 ** 2)))
    cheek_hi = np.exp(-(((dx - 70.0) ** 2) / (2 * 34.0 ** 2) + (yy - 606.0) ** 2 / (2 * 30.0 ** 2)))
    socket_ao = np.exp(-(((dx - 56.0) ** 2) / (2 * 34.0 ** 2) + (yy - 538.0) ** 2 / (2 * 24.0 ** 2)))
    jaw_ao = np.exp(-(((dx - 125.0) ** 2) / (2 * 34.0 ** 2) + (yy - 730.0) ** 2 / (2 * 64.0 ** 2)))
    face_delta = (nose_hi * 28.0 + brow_hi * 18.0 + cheek_hi * 22.0 - socket_ao * 18.0 - jaw_ao * 18.0) * face_mask
    arr += face_delta[..., None]

    img = Image.fromarray(np.clip(arr, 18, 185).astype(np.uint8), mode="RGB").convert("RGBA")
    draw = ImageDraw.Draw(img, "RGBA")
    cx = 768

    # Subtle bronze/ash war-dust under eyes
    for s in (-1, 1):
        draw.ellipse((cx + s * 56 - 42, 520, cx + s * 56 + 42, 566), fill=(26, 20, 26, 65))

    # Crisp royal Rakshasa white & crimson Tripundra/Tilak (y=368..458)
    draw.polygon([(cx - 14, 370), (cx + 14, 370), (cx + 10, 458), (cx - 10, 458)], fill=(242, 240, 236, 255))
    draw.line([(cx, 376), (cx, 452)], fill=(214, 28, 22, 255), width=9)
    # Subtle golden bindi dot at base of tilak
    draw.ellipse((cx - 5, 448, cx + 5, 458), fill=(240, 196, 68, 255))

    # Fierce feathered royal brows angled menacingly inward (100% symmetric)
    for s in (-1, 1):
        pts = [(cx + s * 16, 514), (cx + s * 46, 488), (cx + s * 84, 476), (cx + s * 116, 492)]
        draw.line(pts, fill=(14, 14, 18, 255), width=16, joint="curve")
        # Fine feathered brow hair strokes
        for k in range(10):
            t = k / 9.0
            bx = int(cx + s * (18 + t * 92))
            by = int(510 - 28 * math.sin(t * math.pi * 0.85))
            draw.line([(bx, by + 6), (bx + s * 8, by - 9)], fill=(22, 20, 26, 175), width=3)

    # Blazing fiery amber-gold demonic lotus eyes with dark kohl rim & sharp catchlights
    eye_y = 538
    for s in (-1, 1):
        ex = cx + s * 56
        # Dark kohl almond outline
        almond = [
            (ex - 30, eye_y + 2),
            (ex - 16, eye_y - 14),
            (ex + 16, eye_y - 14),
            (ex + 30, eye_y + 2),
            (ex + 16, eye_y + 13),
            (ex - 16, eye_y + 13),
        ]
        draw.polygon(almond, fill=(18, 10, 12, 255))
        # Crimson-ember sclera halo
        inner = [
            (ex - 25, eye_y + 1),
            (ex - 13, eye_y - 10),
            (ex + 13, eye_y - 10),
            (ex + 25, eye_y + 1),
            (ex + 13, eye_y + 9),
            (ex - 13, eye_y + 9),
        ]
        draw.polygon(inner, fill=(214, 62, 18, 255))
        # Golden iris + bright ember core
        draw.ellipse((ex - 12, eye_y - 9, ex + 12, eye_y + 9), fill=(255, 172, 34, 255))
        draw.ellipse((ex - 7, eye_y - 6, ex + 7, eye_y + 6), fill=(255, 224, 96, 255))
        # Sharp dark pupil
        draw.ellipse((ex - 4, eye_y - 4, ex + 4, eye_y + 4), fill=(20, 8, 6, 255))
        # Crisp dual white catchlights
        draw.ellipse((ex - s * 4 - 2, eye_y - 5, ex - s * 4 + 2, eye_y - 1), fill=(255, 252, 240, 240))
        draw.ellipse((ex + s * 6 - 1, eye_y + 2, ex + s * 6 + 1, eye_y + 4), fill=(255, 240, 200, 190))

    # Flared nostrils with warm shadow depth
    draw.ellipse((cx - 24, 636, cx - 8, 651), fill=(20, 20, 24, 225))
    draw.ellipse((cx + 8, 636, cx + 24, 651), fill=(20, 20, 24, 225))

    # Deep beard base shadow framing jawline
    draw.polygon([
        (cx - 110, 690), (cx - 118, 772), (cx - 74, 860), (cx, 892),
        (cx + 74, 860), (cx + 118, 772), (cx + 110, 690),
        (cx + 82, 748), (cx + 46, 776), (cx, 782), (cx - 46, 776), (cx - 82, 748),
    ], fill=(16, 14, 18, 255))

    # Roaring mouth + teeth + sharp canine fangs
    draw.polygon([(cx - 52, 718), (cx - 24, 706), (cx + 24, 706), (cx + 52, 718), (cx + 42, 770), (cx - 42, 770)],
                 fill=(58, 12, 16, 255))
    for tx in range(-28, 29, 14):
        draw.rectangle((cx + tx - 5, 708, cx + tx + 5, 725), fill=(246, 240, 232, 255))
        draw.rectangle((cx + tx - 5, 754, cx + tx + 5, 767), fill=(238, 232, 222, 255))
    for s in (-1, 1):
        fx = cx + s * 35
        draw.polygon([(fx - 8, 710), (fx + 8, 710), (fx + s * 2, 747)], fill=(252, 248, 240, 255))
        draw.polygon([(fx - 7, 768), (fx + 7, 768), (fx + s * 2, 738)], fill=(248, 242, 234, 255))

    # Handlebar mustache
    for s in (-1, 1):
        pts_m = [(cx + s * 4, 684), (cx + s * 32, 678), (cx + s * 64, 694), (cx + s * 86, 710), (cx + s * 100, 692)]
        draw.line(pts_m, fill=(14, 14, 18, 255), width=18, joint="curve")

    img = img.filter(ImageFilter.GaussianBlur(radius=0.35)).convert("RGB")
    img.save(os.path.join(OUT_DIR, "Ravana_Skin.png"))

    # Skin Normal map (pore micro-grain + subtle muscle/brow height)
    hmap = 0.5 + (pores - 0.5) * 0.25 + (grain - 0.5) * 0.18 + body_delta * 0.008 + face_delta * 0.009
    height_to_normal(hmap, strength=2.2).save(os.path.join(OUT_DIR, "Ravana_Skin_Normal.png"))

    # Skin MetalSmooth (non-metallic, natural oiled warrior sheen ~0.36 smoothness, higher on glowing eyes)
    metal = np.zeros((h, w), dtype=np.float32)
    smooth = np.full((h, w), 0.34, dtype=np.float32) + (grain - 0.5) * 0.08
    # Subtle sheen on forehead/nose/cheeks & wet glow on eyes
    smooth += face_mask * np.clip(nose_hi * 0.18 + cheek_hi * 0.12, 0.0, 0.20)
    eye_glow = np.exp(-(((dx - 56.0) ** 2) / (2 * 22.0 ** 2) + (yy - 538.0) ** 2 / (2 * 12.0 ** 2))) * face_mask
    smooth = np.clip(smooth + eye_glow * 0.45, 0.22, 0.90)
    save_metal_smooth(metal, smooth, os.path.join(OUT_DIR, "Ravana_Skin_MetalSmooth.png"))


def upgrade_hair():
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    grain = fbm_noise(h, w, seed=303, freqs=(6, 18, 40))
    # Lush multi-scale vertical hair/beard locks
    locks = np.sin(xx * 0.18 + np.sin(yy * 0.045) * 2.4) * 0.5 + 0.5
    fine = np.sin(xx * 0.55 + np.sin(yy * 0.09) * 1.4) * 0.5 + 0.5
    strand = locks * 0.55 + fine * 0.35 + grain * 0.10
    # Deep jet ebony with cool dark mahogany sheen highlights
    r = 16.0 + strand * 28.0
    g = 12.0 + strand * 20.0
    b = 18.0 + strand * 24.0
    arr = np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255)], axis=-1).astype(np.uint8)
    Image.fromarray(arr, mode="RGB").save(os.path.join(OUT_DIR, "Ravana_Hair.png"))
    height_to_normal(strand, strength=3.2).save(os.path.join(OUT_DIR, "Ravana_Hair_Normal.png"))
    metal = np.zeros((h, w), dtype=np.float32)
    smooth = 0.22 + strand * 0.30  # anisotropic-feeling dark hair sheen
    save_metal_smooth(metal, smooth, os.path.join(OUT_DIR, "Ravana_Hair_MetalSmooth.png"))


def upgrade_dhoti():
    """Imperial Lanka deep royal purple brocade (x<640) + crimson & gold zari patka (x>=640)."""
    w, h = 1024, 1024
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    grain = fbm_noise(h, w, seed=404, freqs=(12, 32, 80))

    # Diagonal silk twill weave
    weave = 0.5 + 0.5 * np.sin((xx + yy) * 0.55) * np.sin((xx - yy) * 0.35)
    purple_mask = (xx < 640).astype(np.float32)

    # Rich imperial lotus-diamond brocade motif (deeper regal purple silk!)
    gx = (xx % 80.0) / 80.0 - 0.5
    gy = (yy % 80.0) / 80.0 - 0.5
    dist = np.abs(gx) + np.abs(gy)
    lotus_ring = np.exp(-((dist - 0.28) ** 2) / 0.0022)
    lotus_core = np.exp(-(dist ** 2) / 0.0065)
    brocade_p = np.clip(lotus_ring * 0.75 + lotus_core * 0.55, 0.0, 1.0)
    # Ornate bottom gold border band
    hem_gold = ((yy > 880) | (yy < 88)).astype(np.float32)
    hem_border = np.clip(((yy > 852) & (yy <= 880)).astype(np.float32) * (0.55 + 0.45 * np.cos(xx * 0.22)), 0.0, 1.0)

    r_p = (66.0 + weave * 12.0 + (grain - 0.5) * 10.0) * (1.0 - 0.58 * brocade_p) + 216.0 * (0.58 * brocade_p)
    g_p = (14.0 + weave * 6.0 + (grain - 0.5) * 6.0) * (1.0 - 0.58 * brocade_p) + 168.0 * (0.58 * brocade_p)
    b_p = (104.0 + weave * 16.0 + (grain - 0.5) * 12.0) * (1.0 - 0.58 * brocade_p) + 48.0 * (0.58 * brocade_p)
    gold_band = np.clip(hem_gold * (0.78 + 0.22 * np.cos(xx * 0.16)) + hem_border, 0.0, 1.0)
    r_p = r_p * (1.0 - gold_band) + 232.0 * gold_band
    g_p = g_p * (1.0 - gold_band) + 184.0 * gold_band
    b_p = b_p * (1.0 - gold_band) + 52.0 * gold_band

    # Crimson & Gold Zari Patka (x >= 640) — crisp straight vertical zari trim + delicate lattice!
    u_s = np.clip((xx - 640.0) / 384.0, 0.0, 1.0)
    edge_zari = ((u_s < 0.14) | (u_s > 0.86)).astype(np.float32)
    stripe_zari = (np.abs(u_s - 0.5) < 0.04).astype(np.float32)
    sub_stripe = ((np.abs(u_s - 0.22) < 0.018) | (np.abs(u_s - 0.78) < 0.018)).astype(np.float32)
    # Subtle fine diagonal zari diamonds
    dx_s = (xx % 64.0) / 64.0 - 0.5
    dy_s = (yy % 64.0) / 64.0 - 0.5
    motif_s = np.clip(np.exp(-((np.abs(dx_s) + np.abs(dy_s) - 0.26) ** 2) / 0.0018), 0.0, 1.0) * 0.65
    zari_s = np.clip(edge_zari + stripe_zari * 0.9 + sub_stripe * 0.7 + motif_s, 0.0, 1.0)
    r_s = (148.0 + weave * 14.0) * (1.0 - zari_s) + 236.0 * zari_s
    g_s = (14.0 + weave * 6.0) * (1.0 - zari_s) + 186.0 * zari_s
    b_s = (28.0 + weave * 8.0) * (1.0 - zari_s) + 52.0 * zari_s

    r = purple_mask * r_p + (1.0 - purple_mask) * r_s
    g = purple_mask * g_p + (1.0 - purple_mask) * g_s
    b = purple_mask * b_p + (1.0 - purple_mask) * b_s
    Image.fromarray(np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255)], axis=-1).astype(np.uint8), mode="RGB").save(
        os.path.join(OUT_DIR, "Ravana_Dhoti.png")
    )

    is_gold = purple_mask * np.clip(brocade_p * 0.7 + gold_band, 0.0, 1.0) + (1.0 - purple_mask) * zari_s
    hmap = weave * 0.20 + is_gold * 0.35 + grain * 0.12
    height_to_normal(hmap, strength=2.2).save(os.path.join(OUT_DIR, "Ravana_Dhoti_Normal.png"))
    metal = is_gold * 0.72
    smooth = 0.28 + is_gold * 0.44 + weave * 0.08
    save_metal_smooth(metal, smooth, os.path.join(OUT_DIR, "Ravana_Dhoti_MetalSmooth.png"))


def upgrade_cape():
    """Royal crimson-burgundy velvet mantle with majestic embroidered gold zari borders & Lanka sun emblem."""
    w, h = 1024, 1024
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xx / float(w)
    v = 1.0 - (yy / float(h))  # v=1 shoulder top, v=0 bottom hem
    grain = fbm_noise(h, w, seed=505, freqs=(8, 22, 60))
    weave = 0.5 + 0.5 * np.sin(xx * 0.45) * np.sin(yy * 0.45)

    # Side & bottom ornate temple gold border
    side_b = ((u < 0.075) | (u > 0.925)).astype(np.float32)
    bot_b = (v < 0.115).astype(np.float32)
    top_trim = (v > 0.945).astype(np.float32)
    border_base = np.clip(side_b + bot_b + top_trim, 0.0, 1.0)
    # Inner filigree line just inside border
    inner_line = (((u >= 0.088) & (u <= 0.102)) | ((u >= 0.898) & (u <= 0.912)) | ((v >= 0.130) & (v <= 0.145))).astype(np.float32)

    # Majestic royal Lanka Sun-Chakra crest on lower-middle back!
    dx = u - 0.5
    dy = (v - 0.42) * 1.15
    rad = np.sqrt(dx * dx + dy * dy)
    ang = np.arctan2(dy, dx)
    emblem = (
        np.exp(-((rad - 0.165) ** 2) / 0.00025)
        + np.exp(-((rad - 0.115) ** 2) / 0.00018)
        + np.clip((rad > 0.115) & (rad < 0.215), 0, 1) * np.clip(np.cos(ang * 12.0), 0, 1) ** 6
        + np.exp(-(rad ** 2) / 0.0022)
    )
    emblem = np.clip(emblem, 0.0, 1.0)

    # Subtle repeating damask on burgundy velvet field
    damask = np.clip(np.sin(u * math.pi * 16.0) * np.sin(v * math.pi * 18.0), 0.0, 1.0) * 0.35

    # Deep velvet crimson-plum gradient (darker toward shoulders, warmer crimson down the folds)
    folds = 0.5 + 0.5 * np.sin((u - 0.5) * math.pi * 7.0)
    vr = 88.0 + 38.0 * (1.0 - v * 0.45) + folds * 18.0 + damask * 20.0 + (grain - 0.5) * 10.0
    vg = 10.0 + 8.0 * (1.0 - v * 0.3) + folds * 6.0 + damask * 6.0 + (grain - 0.5) * 5.0
    vb = 30.0 + 22.0 * (v * 0.55) + folds * 10.0 + damask * 10.0 + (grain - 0.5) * 6.0

    # Refined satin gold zari border (subtle temple diamond trim instead of heavy diagonal stripes!)
    border_motif = 0.84 + 0.16 * np.cos(xx * 0.14) * np.cos(yy * 0.14)
    gold_mask = np.clip(border_base * border_motif + inner_line + emblem, 0.0, 1.0)
    r = vr * (1.0 - gold_mask) + 228.0 * gold_mask
    g = vg * (1.0 - gold_mask) + 178.0 * gold_mask
    b = vb * (1.0 - gold_mask) + 48.0 * gold_mask
    Image.fromarray(np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255)], axis=-1).astype(np.uint8), mode="RGB").save(
        os.path.join(OUT_DIR, "Ravana_Cape.png")
    )

    hmap = weave * 0.14 + damask * 0.16 + gold_mask * 0.36 + grain * 0.08
    height_to_normal(hmap, strength=2.0).save(os.path.join(OUT_DIR, "Ravana_Cape_Normal.png"))
    metal = gold_mask * 0.80
    smooth = 0.26 + gold_mask * 0.48 + weave * 0.05
    save_metal_smooth(metal, smooth, os.path.join(OUT_DIR, "Ravana_Cape_MetalSmooth.png"))


def upgrade_gold_armor():
    """Hammered royal Lanka gold with refined filigree engraving & faceted ruby inlays (no polka dots!)."""
    w, h = 1024, 1024
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    hammer = fbm_noise(h, w, seed=606, freqs=(10, 24, 52))
    fine = fbm_noise(h, w, seed=607, freqs=(36, 90))

    # Elegant lotus-scroll filigree engraving bands
    scroll_a = np.sin(xx * 0.095 + np.sin(yy * 0.065) * 2.2)
    scroll_b = np.cos(yy * 0.095 + np.cos(xx * 0.065) * 2.2)
    filigree = np.clip((scroll_a * scroll_b) * 1.4, 0.0, 1.0)
    # Recessed dark-bronze line grooves
    groove = np.clip(np.exp(-((np.abs((yy % 128.0) - 64.0) - 52.0) ** 2) / 3.2), 0.0, 1.0)

    # Faceted ruby cabochons in right half (matches existing jewel UV region)
    gx = (xx % 128.0) - 64.0
    gy = (yy % 128.0) - 64.0
    gem_d = np.abs(gx) + np.abs(gy)
    jewel = ((xx >= 512.0) & (gem_d < 18.0)).astype(np.float32)
    jewel_rim = ((xx >= 512.0) & (gem_d >= 18.0) & (gem_d < 24.0)).astype(np.float32)
    gem_hi = np.clip(1.0 - np.sqrt((gx + 5.0) ** 2 + (gy + 5.0) ** 2) / 14.0, 0.0, 1.0)

    # Warm rich imperial gold base (slightly warmer antique bronze in grooves)
    gr = 232.0 + (hammer - 0.5) * 24.0 - filigree * 22.0 - groove * 68.0 - jewel_rim * 35.0
    gg = 184.0 + (hammer - 0.5) * 20.0 - filigree * 28.0 - groove * 64.0 - jewel_rim * 30.0
    gb = 64.0 + (hammer - 0.5) * 14.0 - filigree * 16.0 - groove * 30.0 - jewel_rim * 12.0

    r = gr * (1.0 - jewel) + (192.0 + gem_hi * 60.0) * jewel
    g = gg * (1.0 - jewel) + (18.0 + gem_hi * 36.0) * jewel
    b = gb * (1.0 - jewel) + (32.0 + gem_hi * 40.0) * jewel

    Image.fromarray(np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255)], axis=-1).astype(np.uint8), mode="RGB").save(
        os.path.join(OUT_DIR, "Ravana_GoldArmor.png")
    )

    hmap = 0.5 + (hammer - 0.5) * 0.10 + (fine - 0.5) * 0.05 - filigree * 0.12 - groove * 0.24 + jewel * 0.34
    height_to_normal(hmap, strength=2.0).save(os.path.join(OUT_DIR, "Ravana_GoldArmor_Normal.png"))
    metal = np.where(jewel > 0.5, 0.18, 0.94 - groove * 0.14)
    smooth = np.where(jewel > 0.5, 0.96, 0.84 - groove * 0.20 - filigree * 0.08 + (hammer - 0.5) * 0.06)
    save_metal_smooth(metal, smooth, os.path.join(OUT_DIR, "Ravana_GoldArmor_MetalSmooth.png"))


def upgrade_chandrahas():
    """Moonlit etched Damascus steel blade (x<512) + ornate gold hilt & ruby wrap (x>=512)."""
    w, h = 1024, 1024
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    blade = (xx < 512.0).astype(np.float32)
    grain = fbm_noise(h, w, seed=707, freqs=(10, 28, 64))

    # Flowing Damascus wave pattern along blade
    damascus = 0.5 + 0.5 * np.sin(xx * 0.14 + np.sin(yy * 0.04) * 4.0 + grain * 5.0)
    # Bright gleaming razor bevel highlight along edge
    edge_hi = np.exp(-((xx - 455.0) ** 2) / (2 * 28.0 ** 2)) + np.exp(-((xx - 55.0) ** 2) / (2 * 28.0 ** 2))
    rb = 196.0 + damascus * 28.0 + edge_hi * 40.0
    gb = 208.0 + damascus * 30.0 + edge_hi * 38.0
    bb = 228.0 + damascus * 24.0 + edge_hi * 30.0

    # Ornate gold hilt with subtle crimson leather grip bands & filigree
    grip_band = (np.sin(yy * 0.14) > 0.35).astype(np.float32)
    filigree = np.clip(np.sin(xx * 0.18) * np.cos(yy * 0.18), 0.0, 1.0)
    rh = 236.0 - filigree * 28.0 - grip_band * 35.0
    gh = 186.0 - filigree * 32.0 - grip_band * 115.0
    bh = 58.0 - filigree * 16.0 - grip_band * 20.0

    r = blade * rb + (1.0 - blade) * rh
    g = blade * gb + (1.0 - blade) * gh
    b = blade * bb + (1.0 - blade) * bh
    Image.fromarray(np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255)], axis=-1).astype(np.uint8), mode="RGB").save(
        os.path.join(OUT_DIR, "Ravana_Chandrahas.png")
    )

    hmap = blade * (0.5 + damascus * 0.10) + (1.0 - blade) * (0.5 + grip_band * 0.18 - filigree * 0.10)
    height_to_normal(hmap, strength=2.0).save(os.path.join(OUT_DIR, "Ravana_Chandrahas_Normal.png"))
    metal = blade * 0.96 + (1.0 - blade) * np.where(grip_band > 0.5, 0.25, 0.95)
    smooth = blade * (0.86 + damascus * 0.08) + (1.0 - blade) * np.where(grip_band > 0.5, 0.42, 0.80)
    save_metal_smooth(metal, smooth, os.path.join(OUT_DIR, "Ravana_Chandrahas_MetalSmooth.png"))


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    upgrade_skin()
    upgrade_hair()
    upgrade_dhoti()
    upgrade_cape()
    upgrade_gold_armor()
    upgrade_chandrahas()
    print(f"Upgraded all 6 Ravana PBR texture sets (diffuse + Normal + MetalSmooth) in {OUT_DIR}")


if __name__ == "__main__":
    main()
