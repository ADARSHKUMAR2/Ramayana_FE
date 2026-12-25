#!/usr/bin/env python3
"""
Generates high-craft mythic royal gold/crimson/sapphire mobile battle medallions,
floating lotus joystick, and richly shaded glowing action icons for Chapters 12 & 14.
Uses true per-pixel radial gradients, metallic bevel shading, lotus filigree, specular
highlights, and soft emissive bloom — supersampled 2x/4x and saved with clean RGBA alpha.
"""
import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT_DIR = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets", "Resources", "UI", "Mobile")
PREVIEW_PATH = "/Users/adarsh/.gemini/antigravity/brain/6dfa6439-e244-482b-b187-955393e923aa/scratch/ch14_mobile_icons_sheet.png"

S = 512  # render size
FINAL = 256


def grid(size=S):
    y, x = np.mgrid[0:size, 0:size].astype(np.float32)
    cx = (size - 1) * 0.5
    nx = (x - cx) / cx
    ny = (y - cx) / cx
    r = np.sqrt(nx * nx + ny * ny)
    ang = np.arctan2(ny, nx)
    return nx, ny, r, ang


def gold_ramp(t):
    """Rich metallic antique-gold -> bright champagne-gold -> warm bronze."""
    t = np.clip(t, 0.0, 1.0)
    stops = [
        (0.00, np.array([0.34, 0.18, 0.05])),
        (0.28, np.array([0.74, 0.48, 0.14])),
        (0.55, np.array([1.00, 0.84, 0.42])),
        (0.75, np.array([1.00, 0.95, 0.72])),
        (1.00, np.array([0.52, 0.30, 0.08])),
    ]
    rgb = np.zeros(t.shape + (3,), dtype=np.float32)
    for i in range(len(stops) - 1):
        t0, c0 = stops[i]
        t1, c1 = stops[i + 1]
        m = (t >= t0) & (t <= t1)
        u = (t[m] - t0) / max(1e-5, t1 - t0)
        rgb[m] = c0 + (c1 - c0) * u[:, None]
    return rgb


def composite_glow(base, draw_fn, glow_color, blur=14, strength=0.85):
    layer = Image.new("RGBA", base.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    draw_fn(d)
    alpha = layer.split()[3].filter(ImageFilter.GaussianBlur(blur))
    glow = Image.new("RGBA", base.size, (*glow_color, 0))
    ga = np.array(alpha, dtype=np.float32) * strength
    glow.putalpha(Image.fromarray(np.clip(ga, 0, 255).astype(np.uint8)))
    out = Image.alpha_composite(base, glow)
    out = Image.alpha_composite(out, layer)
    return out


def make_medallion(filename, inner_top, inner_mid, inner_edge, glow_rgb, lotus_petals=12, is_primary=False):
    nx, ny, r, ang = grid(S)
    rgba = np.zeros((S, S, 4), dtype=np.float32)

    # Soft outer golden-ambient drop shadow & rim halo (clean alpha, NO grey ring!)
    outer_halo = np.clip((1.0 - r) / 0.14, 0.0, 1.0) ** 2.2 * (r > 0.85)
    rgba[..., 0] = glow_rgb[0]
    rgba[..., 1] = glow_rgb[1]
    rgba[..., 2] = glow_rgb[2]
    rgba[..., 3] = outer_halo * (0.48 if is_primary else 0.32)

    # Dark drop shadow ring right behind bezel
    shadow = np.clip(1.0 - np.abs(r - 0.895) / 0.045, 0.0, 1.0) ** 1.4
    sh_a = shadow * 0.65
    rgba[..., :3] = rgba[..., :3] * (1.0 - sh_a[..., None])
    rgba[..., 3] = np.clip(rgba[..., 3] + sh_a * (1.0 - rgba[..., 3]), 0.0, 1.0)

    # Beveled metallic gold outer bezel (r: 0.77 -> 0.885)
    rim_in, rim_out = (0.76, 0.895) if is_primary else (0.78, 0.885)
    bevel_m = (r >= rim_in) & (r <= rim_out)
    u_rim = np.clip((r - rim_in) / (rim_out - rim_in), 0.0, 1.0)
    # Directional top-left key light + wave scallop sheen
    light = 0.55 - 0.38 * (nx * 0.65 + ny * 0.76)
    bevel_t = np.clip(0.18 + 0.75 * np.sin(u_rim * math.pi) * 0.72 + light * 0.42, 0.0, 1.0)
    # Subtle lotus scallop ridge modulation
    if lotus_petals > 0:
        ridge = 0.5 + 0.5 * np.cos(ang * lotus_petals)
        bevel_t = np.clip(bevel_t + (ridge - 0.5) * 0.14 * (u_rim > 0.3), 0.0, 1.0)
    gold_col = gold_ramp(bevel_t)
    # Crisp AA mask at edges
    aa_rim = np.clip((r - rim_in + 0.008) / 0.016, 0.0, 1.0) * np.clip((rim_out - r + 0.008) / 0.016, 0.0, 1.0)
    rgba[..., :3] = rgba[..., :3] * (1.0 - aa_rim[..., None]) + gold_col * aa_rim[..., None]
    rgba[..., 3] = np.clip(rgba[..., 3] + aa_rim * (1.0 - rgba[..., 3]), 0.0, 1.0)

    # Glossy recessed enamel interior (r <= rim_in + 0.005)
    aa_in = np.clip((rim_in + 0.006 - r) / 0.016, 0.0, 1.0)
    rad_u = np.clip(r / rim_in, 0.0, 1.0)
    vert_u = np.clip((ny + rim_in) / (2.0 * rim_in), 0.0, 1.0)
    enamel = np.zeros((S, S, 3), dtype=np.float32)
    it, im, ie = np.array(inner_top), np.array(inner_mid), np.array(inner_edge)
    core_col = it[None, None, :] * (1.0 - vert_u[..., None] * 0.75) + im[None, None, :] * (vert_u[..., None] * 0.75)
    enamel = core_col * (1.0 - (rad_u[..., None] ** 1.8) * 0.85) + ie[None, None, :] * ((rad_u[..., None] ** 1.8) * 0.85)

    # Fine carved inner filigree circle + subtle mandala lines
    thin_ring = np.exp(-((r - (rim_in - 0.055)) / 0.009) ** 2) * 0.75
    enamel += np.array([1.0, 0.82, 0.42]) * thin_ring[..., None] * 0.60

    # Top curved glass specular highlight arc
    spec = np.exp(-((r - (rim_in - 0.115)) / 0.036) ** 2) * np.clip((-ny - 0.16) / 0.55, 0.0, 1.0) ** 1.4
    enamel = np.clip(enamel + np.array([1.0, 0.96, 0.86]) * spec[..., None] * 0.34, 0.0, 1.0)

    # Bottom inner bounce glow
    bounce = np.exp(-((r - (rim_in - 0.08)) / 0.14) ** 2) * np.clip((ny - 0.10) / 0.65, 0.0, 1.0) ** 1.6
    enamel = np.clip(enamel + np.array(glow_rgb) * bounce[..., None] * 0.25, 0.0, 1.0)

    rgba[..., :3] = rgba[..., :3] * (1.0 - aa_in[..., None]) + enamel * aa_in[..., None]
    rgba[..., 3] = np.clip(rgba[..., 3] + aa_in * (1.0 - rgba[..., 3]), 0.0, 1.0)

    img = Image.fromarray(np.clip(rgba * 255.0, 0, 255).astype(np.uint8), "RGBA")
    d = ImageDraw.Draw(img)
    cx = S * 0.5
    # 4 cardinal jewel studs + 4 diagonal gold beads
    for i in range(8):
        a = i * math.pi / 4.0
        rr = (rim_in + rim_out) * 0.5 * cx
        px = cx + math.cos(a) * rr
        py = cx + math.sin(a) * rr
        if i % 2 == 0:
            sz = 18 if is_primary else 14
            pts = [(px, py - sz), (px + sz * 0.72, py), (px, py + sz), (px - sz * 0.72, py)]
            d.polygon(pts, fill=(140, 82, 22, 255))
            sz2 = sz * 0.72
            pts2 = [(px, py - sz2), (px + sz2 * 0.72, py), (px, py + sz2), (px - sz2 * 0.72, py)]
            d.polygon(pts2, fill=(255, 240, 195, 255))
        else:
            sz = 7
            d.ellipse((px - sz, py - sz, px + sz, py + sz), fill=(255, 222, 145, 255), outline=(120, 68, 18, 255), width=2)

    img.resize((FINAL, FINAL), Image.Resampling.LANCZOS).save(os.path.join(OUT_DIR, filename))
    return img.resize((FINAL, FINAL), Image.Resampling.LANCZOS)


def make_joystick_ring():
    nx, ny, r, ang = grid(S)
    rgba = np.zeros((S, S, 4), dtype=np.float32)

    # Translucent obsidian glass base so scene shows through cleanly
    base_m = np.clip((0.86 - r) / 0.025, 0.0, 1.0)
    rgba[..., :3] = np.array([0.08, 0.04, 0.05])
    rgba[..., 3] = base_m * (0.34 + 0.22 * (r / 0.86) ** 2.0)

    # Double filigree gold rings
    r_outer = np.exp(-((r - 0.865) / 0.020) ** 2)
    r_inner = np.exp(-((r - 0.765) / 0.008) ** 2)
    light = 0.52 - 0.35 * (nx * 0.6 + ny * 0.8)
    gcol = gold_ramp(np.clip(light + 0.20, 0.0, 1.0))
    rmask = np.clip(r_outer + r_inner * 0.65, 0.0, 1.0)
    rgba[..., :3] = rgba[..., :3] * (1.0 - rmask[..., None]) + gcol * rmask[..., None]
    rgba[..., 3] = np.clip(rgba[..., 3] + rmask * 0.96, 0.0, 1.0)

    # Faint soft golden lotus petal aura inside
    petal = np.abs(np.cos(ang * 4.0)) ** 3.0 * np.exp(-((r - 0.52) / 0.19) ** 2)
    rgba[..., :3] += np.array([1.0, 0.80, 0.35]) * petal[..., None] * 0.16
    rgba[..., 3] = np.clip(rgba[..., 3] + petal * 0.10, 0.0, 1.0)

    img = Image.fromarray(np.clip(rgba * 255.0, 0, 255).astype(np.uint8), "RGBA")
    d = ImageDraw.Draw(img)
    cx = S * 0.5
    # Cardinal directional gold chevrons
    for a_deg in (0, 90, 180, 270):
        a = math.radians(a_deg)
        rr = 0.68 * cx
        tx, ty = cx + math.cos(a) * (rr + 22), cx + math.sin(a) * (rr + 22)
        lx, ly = cx + math.cos(a - 0.11) * rr, cx + math.sin(a - 0.11) * rr
        rx, ry = cx + math.cos(a + 0.11) * rr, cx + math.sin(a + 0.11) * rr
        d.polygon([(tx, ty), (lx, ly), (rx, ry)], fill=(255, 224, 140, 230))
    out = img.resize((FINAL, FINAL), Image.Resampling.LANCZOS)
    out.save(os.path.join(OUT_DIR, "joy_battle_ring.png"))
    return out


def make_joystick_thumb():
    return make_medallion(
        "joy_battle_thumb.png",
        inner_top=(0.98, 0.78, 0.36),
        inner_mid=(0.56, 0.28, 0.08),
        inner_edge=(0.24, 0.10, 0.04),
        glow_rgb=(1.0, 0.78, 0.28),
        lotus_petals=8,
        is_primary=False,
    )


def new_icon_canvas():
    return Image.new("RGBA", (S, S), (0, 0, 0, 0))


def finish_icon(img, filename):
    out = img.resize((FINAL, FINAL), Image.Resampling.LANCZOS)
    out.save(os.path.join(OUT_DIR, filename))
    return out


def icon_shoot():
    """Ornate golden Kodanda recurve bow + blazing solar arrow."""
    img = new_icon_canvas()
    cx, cy = S * 0.5, S * 0.5

    def glow_parts(d):
        # Radiant arrow flame aura & bow curve
        d.line([(125, 385), (392, 118)], fill=(255, 195, 70, 255), width=22)
        d.polygon([(418, 92), (324, 134), (376, 186)], fill=(255, 230, 140, 255))

    img = composite_glow(img, glow_parts, (255, 145, 30), blur=22, strength=0.95)
    d = ImageDraw.Draw(img)

    # Bowstring
    d.line([(145, 130), (195, 315)], fill=(255, 240, 195, 220), width=7)
    d.line([(195, 315), (382, 365)], fill=(255, 240, 195, 220), width=7)

    # Ornate curved golden recurve bow limbs (multi-layer metallic bevel!)
    pts = []
    for i in range(41):
        t = i / 40.0
        # Bow curves from top-left (138,124) out toward (310,210) down to (388,370)
        p0, p1, p2 = (142, 126), (345, 165), (384, 368)
        x = (1 - t) ** 2 * p0[0] + 2 * (1 - t) * t * p1[0] + t ** 2 * p2[0]
        y = (1 - t) ** 2 * p0[1] + 2 * (1 - t) * t * p1[1] + t ** 2 * p2[1]
        # slight recurve tips
        if t < 0.1:
            x -= (0.1 - t) * 90
        if t > 0.9:
            y += (t - 0.9) * 90
        pts.append((x, y))
    d.line(pts, fill=(118, 62, 14, 255), width=36, joint="curve")
    d.line(pts, fill=(235, 174, 58, 255), width=24, joint="curve")
    d.line([(x - 2, y - 3) for x, y in pts], fill=(255, 238, 172, 255), width=10, joint="curve")
    # Center grip jewel
    d.ellipse((248, 228, 294, 274), fill=(185, 38, 24, 255), outline=(255, 228, 145, 255), width=6)

    # Fletched solar arrow shaft
    d.line([(125, 385), (366, 144)], fill=(140, 68, 12, 255), width=20)
    d.line([(125, 385), (366, 144)], fill=(255, 218, 108, 255), width=12)
    d.line([(125, 385), (366, 144)], fill=(255, 252, 228, 255), width=5)

    # Crimson-gold feathers
    for off in (0, 26):
        bx, by = 132 + off, 378 - off
        d.polygon([(bx, by), (bx - 42, by - 14), (bx - 22, by - 38), (bx + 18, by - 18)], fill=(235, 76, 36, 255), outline=(255, 220, 120, 255), width=3)
        d.polygon([(bx, by), (bx + 14, by + 42), (bx + 38, by + 22), (bx + 18, by - 18)], fill=(235, 76, 36, 255), outline=(255, 220, 120, 255), width=3)

    # Blazing broadhead tip
    d.polygon([(426, 84), (316, 128), (358, 152), (382, 194)], fill=(255, 130, 25, 255))
    d.polygon([(420, 90), (334, 132), (364, 146), (378, 176)], fill=(255, 232, 120, 255))
    d.polygon([(412, 98), (356, 134), (376, 154)], fill=(255, 255, 245, 255))
    return finish_icon(img, "icon_ch14_shoot.png")


def icon_counter():
    """Ornate Vedic royal golden shield with blazing sapphire-gold parry starburst."""
    img = new_icon_canvas()
    cx = S * 0.5
    outer = [(cx, 66), (408, 118), (392, 286), (cx, 448), (120, 286), (104, 118)]
    mid = [(cx, 94), (380, 140), (366, 276), (cx, 414), (146, 276), (132, 140)]
    inner = [(cx, 122), (350, 162), (340, 268), (cx, 384), (172, 268), (162, 162)]

    img = composite_glow(img, lambda d: d.polygon(outer, fill=(80, 190, 255, 255)), (65, 185, 255), blur=22, strength=0.85)
    d = ImageDraw.Draw(img)
    d.polygon(outer, fill=(116, 62, 14, 255))
    d.polygon(mid, fill=(248, 194, 72, 255))
    d.polygon(inner, fill=(26, 78, 168, 255))
    # Faceted darker right half for depth
    d.polygon([(cx, 122), (350, 162), (340, 268), (cx, 384)], fill=(14, 48, 118, 255))
    # Bevel inner gold edge
    d.line(mid + [mid[0]], fill=(255, 240, 180, 255), width=6)

    # Radiant sapphire-gold 8-point parry starburst in center
    def burst(dd):
        cy = 244
        for i in range(8):
            a = i * math.pi / 4.0
            ln = 108 if i % 2 == 0 else 66
            w = 22 if i % 2 == 0 else 13
            p1 = (cx + math.cos(a) * ln, cy + math.sin(a) * ln)
            p2 = (cx + math.cos(a + math.pi / 2) * w, cy + math.sin(a + math.pi / 2) * w)
            p3 = (cx - math.cos(a) * ln * 0.25, cy - math.sin(a) * ln * 0.25)
            p4 = (cx - math.cos(a + math.pi / 2) * w, cy - math.sin(a + math.pi / 2) * w)
            dd.polygon([p1, p2, p3, p4], fill=(170, 242, 255, 255))
        dd.ellipse((cx - 32, cy - 32, cx + 32, cy + 32), fill=(255, 255, 255, 255))

    img = composite_glow(img, burst, (95, 220, 255), blur=14, strength=0.95)
    return finish_icon(img, "icon_ch14_counter.png")


def icon_dodge():
    """Dynamic Vayu winged wind-dash chevrons + swirling cyan/gold air ribbons."""
    img = new_icon_canvas()

    def trails(d):
        d.line([(68, 165), (275, 165)], fill=(120, 232, 255, 255), width=18)
        d.line([(92, 256), (318, 256)], fill=(255, 222, 118, 255), width=22)
        d.line([(68, 347), (265, 347)], fill=(120, 232, 255, 255), width=18)

    img = composite_glow(img, trails, (85, 215, 255), blur=18, strength=0.85)
    d = ImageDraw.Draw(img)

    # Trailing tapered wind ribbons
    for y, col in [(165, (145, 238, 255, 240)), (256, (255, 236, 175, 255)), (347, (145, 238, 255, 240))]:
        d.polygon([(70, y), (268, y - 10), (268, y + 10)], fill=col)

    # Two bold beveled winged dash chevrons
    for ox, fill, hi in [(0, (112, 62, 18, 255), (255, 228, 130, 255)), (92, (132, 68, 16, 255), (255, 248, 200, 255))]:
        x0 = 178 + ox
        pts = [(x0, 112), (x0 + 132, 256), (x0, 400), (x0 - 44, 400), (x0 + 78, 256), (x0 - 44, 112)]
        d.polygon(pts, fill=fill)
        pts_in = [(x0 - 4, 126), (x0 + 114, 256), (x0 - 4, 386), (x0 - 30, 386), (x0 + 76, 256), (x0 - 30, 126)]
        d.polygon(pts_in, fill=hi)

    # Spark diamonds
    for px, py, sz in [(140, 118, 13), (120, 396, 11), (424, 148, 14), (434, 360, 10)]:
        d.polygon([(px, py - sz), (px + sz * 0.65, py), (px, py + sz), (px - sz * 0.65, py)], fill=(235, 252, 255, 255))
    return finish_icon(img, "icon_ch14_dodge.png")


def icon_gada():
    """Ornate fluted golden Hanuman Gada mace with lotus collar and fiery aura."""
    img = new_icon_canvas()

    def glow(d):
        d.ellipse((202, 76, 424, 298), fill=(255, 195, 65, 255))
        d.line([(106, 406), (298, 214)], fill=(255, 185, 55, 255), width=26)

    img = composite_glow(img, glow, (255, 145, 24), blur=22, strength=0.90)
    d = ImageDraw.Draw(img)

    # Shaft + wrapped bronze grip
    d.line([(108, 404), (318, 194)], fill=(96, 48, 12, 255), width=40)
    d.line([(108, 404), (318, 194)], fill=(228, 168, 56, 255), width=26)
    d.line([(108, 404), (318, 194)], fill=(255, 236, 164, 255), width=9)
    # Pommel globe
    d.ellipse((74, 370, 146, 442), fill=(154, 88, 22, 255), outline=(255, 226, 130, 255), width=6)

    # Fluted royal mace head (layered gold spheres for 3D metallic look)
    d.ellipse((206, 80, 420, 294), fill=(132, 72, 16, 255))
    d.ellipse((218, 92, 408, 282), fill=(238, 174, 52, 255))
    # Ribbed gold ridges across the mace globe
    for off in (-36, 0, 36):
        d.arc((228 + off, 96, 398 + off, 276), start=210, end=30, fill=(255, 238, 170, 230), width=10)
    d.ellipse((244, 112, 344, 212), fill=(255, 246, 198, 210))
    # Top finial spike pointing up-right
    d.polygon([(446, 56), (356, 108), (398, 150)], fill=(255, 226, 124, 255), outline=(128, 70, 16, 255))
    # Lotus collar ring
    d.polygon([(208, 256), (256, 304), (236, 324), (188, 276)], fill=(255, 218, 108, 255), outline=(118, 62, 14, 255))
    return finish_icon(img, "icon_ch12_gada.png")


def icon_slash():
    """Blazing curved khanda sword & fiery amber crescent slash arc."""
    img = new_icon_canvas()

    def arc_glow(d):
        d.arc((64, 64, 448, 448), start=205, end=38, fill=(255, 165, 42, 255), width=42)

    img = composite_glow(img, arc_glow, (255, 128, 20), blur=22, strength=0.95)
    d = ImageDraw.Draw(img)

    # Bright crescent sweep
    d.arc((74, 74, 438, 438), start=210, end=35, fill=(255, 196, 68, 240), width=28)
    d.arc((82, 82, 430, 430), start=216, end=28, fill=(255, 252, 226, 255), width=11)

    # Diagonal golden khanda sword
    d.polygon([(148, 364), (366, 108), (402, 118), (182, 392)], fill=(120, 68, 18, 255))
    d.polygon([(156, 358), (368, 116), (390, 124), (180, 378)], fill=(242, 244, 248, 255))
    d.line([(170, 362), (378, 122)], fill=(255, 255, 255, 255), width=6)
    # Ornate crossguard & hilt
    d.line([(122, 316), (222, 412)], fill=(255, 206, 84, 255), width=20)
    d.line([(118, 396), (170, 344)], fill=(175, 46, 28, 255), width=22)
    d.ellipse((94, 384, 134, 424), fill=(255, 218, 112, 255), outline=(112, 56, 14, 255), width=4)
    return finish_icon(img, "icon_ch12_slash.png")


def icon_parry():
    """Crossed ornate golden blades with central bright sapphire-gold spark."""
    img = new_icon_canvas()
    d = ImageDraw.Draw(img)

    # Blade 1 (bottom-left -> top-right)
    d.polygon([(112, 398), (398, 96), (416, 114), (132, 416)], fill=(108, 60, 16, 255))
    d.polygon([(122, 392), (394, 108), (406, 120), (136, 404)], fill=(255, 224, 132, 255))
    # Blade 2 (bottom-right -> top-left)
    d.polygon([(400, 398), (114, 96), (96, 114), (380, 416)], fill=(108, 60, 16, 255))
    d.polygon([(390, 392), (118, 108), (106, 120), (376, 404)], fill=(242, 246, 255, 255))
    # Crossguards
    d.line([(106, 336), (192, 420)], fill=(255, 198, 68, 255), width=18)
    d.line([(406, 336), (320, 420)], fill=(255, 198, 68, 255), width=18)
    # Ruby pommels
    d.ellipse((84, 386, 124, 426), fill=(210, 40, 28, 255), outline=(255, 228, 140, 255), width=4)
    d.ellipse((388, 386, 428, 426), fill=(210, 40, 28, 255), outline=(255, 228, 140, 255), width=4)

    def clash(dd):
        cx, cy = 256, 256
        for i in range(4):
            a = i * math.pi / 4.0
            ln = 104 if i % 2 == 0 else 64
            dd.line([(cx - math.cos(a) * ln, cy - math.sin(a) * ln),
                     (cx + math.cos(a) * ln, cy + math.sin(a) * ln)], fill=(165, 238, 255, 255), width=16 if i % 2 == 0 else 10)
        dd.ellipse((cx - 28, cy - 28, cx + 28, cy + 28), fill=(255, 255, 255, 255))

    img = composite_glow(img, clash, (90, 215, 255), blur=18, strength=1.0)
    return finish_icon(img, "icon_ch12_parry.png")


def icon_lunge():
    """Piercing golden-crimson spearhead lunge streaking diagonally upward."""
    img = new_icon_canvas()

    def wake(d):
        d.line([(72, 440), (384, 128)], fill=(255, 125, 32, 255), width=32)

    img = composite_glow(img, wake, (255, 92, 20), blur=20, strength=0.95)
    d = ImageDraw.Draw(img)
    # Speed streaks
    for dx, dy in [(-46, -12), (12, 46)]:
        d.line([(92 + dx, 412 + dy), (292 + dx, 212 + dy)], fill=(255, 218, 120, 200), width=10)
    # Spearhead
    d.polygon([(436, 76), (272, 160), (352, 240)], fill=(142, 46, 16, 255))
    d.polygon([(426, 86), (292, 162), (350, 220)], fill=(255, 198, 72, 255))
    d.polygon([(416, 96), (324, 164), (348, 188)], fill=(255, 252, 232, 255))
    d.line([(88, 424), (332, 180)], fill=(255, 236, 162, 255), width=16)
    return finish_icon(img, "icon_ch12_lunge.png")


def icon_astra():
    """Radiant 8-point Sudarshan/Astra golden chakra starburst."""
    img = new_icon_canvas()
    cx = cy = 256

    def glow(d):
        d.ellipse((116, 116, 396, 396), fill=(110, 225, 255, 255))
        for i in range(8):
            a = i * math.pi / 4.0
            d.line([(cx, cy), (cx + math.cos(a) * 195, cy + math.sin(a) * 195)], fill=(255, 228, 130, 255), width=18)

    img = composite_glow(img, glow, (95, 215, 255), blur=20, strength=0.95)
    d = ImageDraw.Draw(img)
    d.ellipse((142, 142, 370, 370), outline=(255, 218, 110, 255), width=18)
    for i in range(12):
        a = i * math.pi / 6.0
        ln = 196 if i % 2 == 0 else 150
        p1 = (cx + math.cos(a) * ln, cy + math.sin(a) * ln)
        p2 = (cx + math.cos(a + 0.20) * 86, cy + math.sin(a + 0.20) * 86)
        p3 = (cx + math.cos(a - 0.20) * 86, cy + math.sin(a - 0.20) * 86)
        d.polygon([p1, p2, p3], fill=(255, 228, 132, 255) if i % 2 == 0 else (150, 238, 255, 255))
    d.ellipse((196, 196, 316, 316), fill=(255, 255, 240, 255), outline=(255, 196, 60, 255), width=10)
    return finish_icon(img, "icon_ch12_astra.png")


def icon_quake():
    """Shockwave earthquake crown radiating from a glowing golden impact core."""
    img = new_icon_canvas()
    cx = 256

    def glow(d):
        d.ellipse((106, 290, 406, 400), outline=(255, 168, 42, 255), width=22)
        d.polygon([(cx, 88), (222, 240), (290, 240)], fill=(255, 220, 108, 255))

    img = composite_glow(img, glow, (255, 138, 24), blur=18, strength=0.95)
    d = ImageDraw.Draw(img)
    # Concentric shock rings
    d.ellipse((74, 286, 438, 408), outline=(255, 190, 64, 245), width=16)
    d.ellipse((134, 308, 378, 388), outline=(255, 244, 196, 255), width=12)
    # Downward impact spike
    d.polygon([(cx, 356), (192, 168), (224, 168), (224, 72), (288, 72), (288, 168), (320, 168)],
              fill=(255, 220, 102, 255), outline=(128, 66, 14, 255), width=6)
    # Flying golden debris shards
    for px, py, r in [(112, 246, 16), (398, 240, 18), (156, 196, 12), (358, 192, 12)]:
        d.polygon([(px, py - r), (px + r, py + r * 0.4), (px - r * 0.8, py + r)], fill=(255, 184, 58, 255))
    return finish_icon(img, "icon_ch12_quake.png")


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    items = [
        ("btn_primary", make_medallion("btn_battle_primary.png", (0.68, 0.14, 0.10), (0.36, 0.05, 0.06), (0.14, 0.02, 0.03), (1.0, 0.56, 0.18), 12, True)),
        ("btn_secondary", make_medallion("btn_battle_secondary.png", (0.28, 0.18, 0.14), (0.14, 0.08, 0.08), (0.06, 0.03, 0.04), (1.0, 0.78, 0.34), 8, False)),
        ("btn_counter", make_medallion("btn_battle_counter.png", (0.12, 0.36, 0.68), (0.05, 0.16, 0.36), (0.02, 0.06, 0.16), (0.36, 0.82, 1.0), 8, False)),
        ("joy_ring", make_joystick_ring()),
        ("joy_thumb", make_joystick_thumb()),
        ("shoot", icon_shoot()),
        ("counter", icon_counter()),
        ("dodge", icon_dodge()),
        ("gada", icon_gada()),
        ("slash", icon_slash()),
        ("parry", icon_parry()),
        ("lunge", icon_lunge()),
        ("astra", icon_astra()),
        ("quake", icon_quake()),
    ]
    # Studio preview sheet on dark velvet background
    cols, rows = 5, 3
    tile = 220
    sheet = Image.new("RGBA", (cols * tile, rows * tile), (24, 18, 22, 255))
    d = ImageDraw.Draw(sheet)
    for idx, (label, im) in enumerate(items):
        cx = (idx % cols) * tile
        cy = (idx // cols) * tile
        sm = im.resize((172, 172), Image.Resampling.LANCZOS)
        sheet.alpha_composite(sm, (cx + 24, cy + 12))
        d.text((cx + 68, cy + 190), label.upper(), fill=(255, 224, 145, 255))
    os.makedirs(os.path.dirname(PREVIEW_PATH), exist_ok=True)
    sheet.save(PREVIEW_PATH)
    print(f"Generated {len(items)} assets -> {OUT_DIR}")
    print(f"Preview sheet -> {PREVIEW_PATH}")


if __name__ == "__main__":
    main()
