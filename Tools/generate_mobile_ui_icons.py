#!/usr/bin/env python3
"""
Generates crisp, supersampled (4x AA) royal Ramayana-themed circular mobile UI sprites
into Assets/Resources/UI/Mobile/ for AdventureTouchControls:
  - joy_ring.png      : Ornate bronze-gold compass lotus joystick base ring
  - joy_thumb.png     : Tactile brushed-gold concave joystick thumb medallion
  - btn_base.png      : Smoked obsidian-bronze glass circular medallion frame
  - btn_fire.png      : Bold crimson-gold primary bow/attack medallion frame
  - icon_bow.png      : Curved royal bow + drawn arrow
  - icon_aim.png      : Sacred lotus crosshair / aim reticle
  - icon_jump.png     : Soaring double wing / upward leap chevron
  - icon_use.png      : Lotus sparkle interact emblem
  - icon_sprint.png   : Swift golden wind-runner dashes
  - icon_guard.png    : Royal temple shield with diamond crest
  - icon_astra.png    : 8-point celestial Astra star mandala
  - icon_surya.png    : Radiant Surya solar arrow
"""

import math
import os
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = os.path.join(ROOT, "Assets", "Resources", "UI", "Mobile")

GOLD = (255, 206, 108, 255)
GOLD_DARK = (168, 108, 42, 255)
IVORY = (255, 244, 218, 255)


def ss_canvas(size: int, scale: int = 4):
    s = size * scale
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    return img, ImageDraw.Draw(img, "RGBA"), s


def finish(img: Image.Image, size: int, name: str):
    out = img.resize((size, size), Image.LANCZOS)
    path = os.path.join(OUT_DIR, name)
    out.save(path)


def composite_layer(base: Image.Image, s: int, draw_fn) -> Image.Image:
    layer = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    draw_fn(ImageDraw.Draw(layer, "RGBA"))
    return Image.alpha_composite(base, layer)


def make_joy_ring(size=384):
    img, d, s = ss_canvas(size, 3)
    c = s / 2.0
    # Soft outer ambient glow / shadow
    for r_frac, a in [(0.495, 28), (0.48, 52), (0.465, 85)]:
        r = s * r_frac
        d.ellipse([c - r, c - r, c + r, c + r], fill=(12, 6, 8, a))
    # Rich dark smoked center for strong contrast over bright scenes
    r_bg = s * 0.445
    d.ellipse([c - r_bg, c - r_bg, c + r_bg, c + r_bg], fill=(22, 12, 14, 180))
    # Subtle inner radial gradient ring (alpha-composited, never overwrites center)
    img = composite_layer(img, s, lambda ld: [
        ld.ellipse(
            [c - s * (0.28 + (i / 17.0) * 0.16), c - s * (0.28 + (i / 17.0) * 0.16),
             c + s * (0.28 + (i / 17.0) * 0.16), c + s * (0.28 + (i / 17.0) * 0.16)],
            outline=(255, 198, 96, int(12 + 22 * (i / 17.0))),
            width=6,
        )
        for i in range(18)
    ])
    d = ImageDraw.Draw(img, "RGBA")
    # Outer antique-gold double rim
    r_out = s * 0.452
    d.ellipse([c - r_out, c - r_out, c + r_out, c + r_out], outline=GOLD_DARK, width=16)
    r_mid = s * 0.442
    d.ellipse([c - r_mid, c - r_mid, c + r_mid, c + r_mid], outline=GOLD, width=8)
    # Delicate inner ring (alpha-composited)
    r_in = s * 0.365
    img = composite_layer(img, s, lambda ld: ld.ellipse(
        [c - r_in, c - r_in, c + r_in, c + r_in],
        outline=(255, 206, 108, 118),
        width=4,
    ))
    # 8 cardinal/ordinal compass ticks & 4 cardinal diamonds (alpha-composited)
    def draw_ticks(ld):
        for k in range(16):
            ang = k * math.pi / 8.0
            ca, sa = math.cos(ang), math.sin(ang)
            if k % 4 == 0:
                rc = s * 0.415
                ds = s * 0.022
                px, py = c + ca * rc, c + sa * rc
                pts = [
                    (px + ca * ds, py + sa * ds),
                    (px - sa * ds * 0.68, py + ca * ds * 0.68),
                    (px - ca * ds, py - sa * ds),
                    (px + sa * ds * 0.68, py - ca * ds * 0.68),
                ]
                ld.polygon(pts, fill=GOLD)
            else:
                r0 = s * (0.39 if k % 2 == 0 else 0.408)
                r1 = s * 0.428
                ld.line(
                    [(c + ca * r0, c + sa * r0), (c + ca * r1, c + sa * r1)],
                    fill=(255, 206, 108, 165 if k % 2 == 0 else 95),
                    width=5 if k % 2 == 0 else 3,
                )
    img = composite_layer(img, s, draw_ticks)
    finish(img, size, "joy_ring.png")


def make_joy_thumb(size=192):
    img, d, s = ss_canvas(size, 3)
    c = s / 2.0
    # Drop shadow
    for rf, a in [(0.48, 35), (0.45, 70), (0.42, 110)]:
        r = s * rf
        d.ellipse([c - r, c - r + 10, c + r, c + r + 10], fill=(8, 4, 4, a))
    # Outer brushed gold bezel
    r = s * 0.42
    d.ellipse([c - r, c - r, c + r, c + r], fill=GOLD_DARK)
    r = s * 0.39
    d.ellipse([c - r, c - r, c + r, c + r], fill=GOLD)
    # Recessed dark ruby-bronze center disk
    r = s * 0.31
    d.ellipse([c - r, c - r, c + r, c + r], fill=(58, 28, 22, 240))
    # Top crescent highlight sheen
    r_hi = s * 0.285
    d.arc([c - r_hi, c - r_hi, c + r_hi, c + r_hi], 200, 340, fill=(255, 238, 196, 180), width=12)
    # Glowing center diamond lotus gem
    ds = s * 0.13
    d.polygon([(c, c - ds), (c + ds, c), (c, c + ds), (c - ds, c)], fill=GOLD)
    ds2 = s * 0.068
    d.polygon([(c, c - ds2), (c + ds2, c), (c, c + ds2), (c - ds2, c)], fill=IVORY)
    finish(img, size, "joy_thumb.png")


def make_medallion(size=256, primary=False, name="btn_base.png"):
    img, d, s = ss_canvas(size, 4)
    c = s / 2.0
    # Soft outer shadow halo
    for rf, a in [(0.49, 24), (0.47, 50), (0.45, 85)]:
        r = s * rf
        d.ellipse([c - r, c - r + 8, c + r, c + r + 8], fill=(10, 4, 6, a))
    # Outer bronze border
    r = s * 0.445
    d.ellipse([c - r, c - r, c + r, c + r], fill=GOLD_DARK)
    # Inner bright gold ring
    r = s * 0.422
    d.ellipse([c - r, c - r, c + r, c + r], fill=GOLD)
    # Rich opaque obsidian-bronze / deep crimson-gold center glass fill
    r = s * 0.392
    fill_col = (108, 22, 20, 228) if primary else (28, 14, 16, 224)
    d.ellipse([c - r, c - r, c + r, c + r], fill=fill_col)
    # Subtle inner radial glow (alpha-composited so it never erases center alpha)
    def draw_glow(ld):
        for i in range(12):
            t = i / 11.0
            rr = s * (0.37 - t * 0.24)
            col = (255, 168, 68, int(8 + 9 * t)) if primary else (255, 198, 108, int(5 + 7 * t))
            ld.ellipse([c - rr, c - rr, c + rr, c + rr], fill=col)
    img = composite_layer(img, s, draw_glow)
    # Delicate inner filigree hairline & top glass arc reflection (alpha-composited)
    def draw_details(ld):
        r_f = s * 0.355
        ld.ellipse([c - r_f, c - r_f, c + r_f, c + r_f], outline=(255, 218, 132, 135), width=4)
        r_h = s * 0.345
        ld.arc([c - r_h, c - r_h, c + r_h, c + r_h], 205, 335, fill=(255, 244, 214, 125), width=10)
        for ang_deg in (0, 90, 180, 270):
            ang = math.radians(ang_deg)
            ca, sa = math.cos(ang), math.sin(ang)
            rc = s * 0.408
            ds = s * 0.020
            px, py = c + ca * rc, c + sa * rc
            ld.polygon([
                (px + ca * ds, py + sa * ds),
                (px - sa * ds * 0.7, py + ca * ds * 0.7),
                (px - ca * ds, py - sa * ds),
                (px + sa * ds * 0.7, py - ca * ds * 0.7),
            ], fill=IVORY)
    img = composite_layer(img, s, draw_details)
    finish(img, size, name)


def make_icon_bow(size=256):
    img, d, s = ss_canvas(size, 4)
    c = s / 2.0
    # Curved golden bow arc (rotated diagonally upward-right)
    pts = []
    for i in range(41):
        t = (i / 40.0) * 2.0 - 1.0  # -1..1
        bx = c + (0.06 - 0.14 * (t * t)) * s
        by = c + (0.31 * t) * s
        pts.append((bx, by))
    # Rotate -35 deg
    def rot(pt):
        ang = math.radians(-35)
        dx, dy = pt[0] - c, pt[1] - c
        return (c + dx * math.cos(ang) - dy * math.sin(ang), c + dx * math.sin(ang) + dy * math.cos(ang))

    rpts = [rot(p) for p in pts]
    # String
    d.line([rpts[0], rot((c - 0.20 * s, c)), rpts[-1]], fill=(255, 244, 218, 220), width=10, joint="curve")
    # Bow stave
    d.line(rpts, fill=GOLD, width=26, joint="curve")
    d.line(rpts, fill=IVORY, width=8, joint="curve")
    # Drawn arrow
    tail = rot((c - 0.24 * s, c))
    tip = rot((c + 0.34 * s, c))
    d.line([tail, tip], fill=IVORY, width=16)
    # Arrowhead
    d.polygon([
        tip,
        rot((c + 0.18 * s, c - 0.08 * s)),
        rot((c + 0.22 * s, c)),
        rot((c + 0.18 * s, c + 0.08 * s)),
    ], fill=GOLD)
    # Fletching
    for sg in (-1, 1):
        d.line([rot((c - 0.22 * s, c)), rot((c - 0.29 * s, c + sg * 0.06 * s))], fill=GOLD, width=10)
    finish(img, size, "icon_bow.png")


def make_icon_aim(size=256):
    img, d, s = ss_canvas(size, 4)
    c = s / 2.0
    r = s * 0.25
    d.ellipse([c - r, c - r, c + r, c + r], outline=IVORY, width=22)
    r2 = s * 0.16
    d.ellipse([c - r2, c - r2, c + r2, c + r2], outline=GOLD, width=10)
    for k in range(4):
        ang = k * math.pi / 2.0
        ca, sa = math.cos(ang), math.sin(ang)
        d.line([(c + ca * s * 0.12, c + sa * s * 0.12), (c + ca * s * 0.36, c + sa * s * 0.36)], fill=IVORY, width=20)
    d.ellipse([c - s * 0.045, c - s * 0.045, c + s * 0.045, c + s * 0.045], fill=GOLD)
    finish(img, size, "icon_aim.png")


def make_icon_jump(size=256):
    img, d, s = ss_canvas(size, 4)
    c = s / 2.0
    for dy, w, col in [(-0.08, 32, IVORY), (0.09, 26, GOLD)]:
        cy = c + dy * s
        pts = [(c - s * 0.26, cy + s * 0.14), (c, cy - s * 0.12), (c + s * 0.26, cy + s * 0.14)]
        d.line(pts, fill=col, width=w, joint="curve")
    # Small diamond star above peak
    ds = s * 0.055
    cy = c - s * 0.28
    d.polygon([(c, cy - ds), (c + ds, cy), (c, cy + ds), (c - ds, cy)], fill=GOLD)
    finish(img, size, "icon_jump.png")


def make_icon_use(size=256):
    img, d, s = ss_canvas(size, 4)
    c = s / 2.0
    # Sacred 8-petal lotus / sparkle emblem for interaction!
    for k in range(8):
        ang = k * math.pi / 4.0
        ca, sa = math.cos(ang), math.sin(ang)
        L = s * (0.31 if k % 2 == 0 else 0.21)
        W = s * (0.068 if k % 2 == 0 else 0.050)
        pts = [
            (c + ca * L, c + sa * L),
            (c - sa * W, c + ca * W),
            (c - ca * s * 0.04, c - sa * s * 0.04),
            (c + sa * W, c - ca * W),
        ]
        d.polygon(pts, fill=IVORY if k % 2 == 0 else GOLD)
    d.ellipse([c - s * 0.07, c - s * 0.07, c + s * 0.07, c + s * 0.07], fill=GOLD)
    d.ellipse([c - s * 0.036, c - s * 0.036, c + s * 0.036, c + s * 0.036], fill=IVORY)
    finish(img, size, "icon_use.png")


def make_icon_sprint(size=256):
    img, d, s = ss_canvas(size, 4)
    c = s / 2.0
    # Dynamic forward double-chevron + wind streaks
    for dx, w, col in [(0.08, 30, IVORY), (-0.11, 24, GOLD)]:
        cx = c + dx * s
        pts = [(cx - s * 0.14, c - s * 0.22), (cx + s * 0.12, c), (cx - s * 0.14, c + s * 0.22)]
        d.line(pts, fill=col, width=w, joint="curve")
    for yy, x0, x1 in [(-0.14, -0.34, -0.18), (0.0, -0.38, -0.20), (0.14, -0.34, -0.18)]:
        d.line([(c + x0 * s, c + yy * s), (c + x1 * s, c + yy * s)], fill=IVORY, width=16)
    finish(img, size, "icon_sprint.png")


def make_icon_guard(size=256):
    img, d, s = ss_canvas(size, 4)
    c = s / 2.0
    shield = [
        (c, c - s * 0.30),
        (c + s * 0.26, c - s * 0.19),
        (c + s * 0.22, c + s * 0.08),
        (c, c + s * 0.32),
        (c - s * 0.22, c + s * 0.08),
        (c - s * 0.26, c - s * 0.19),
    ]
    d.polygon(shield, fill=(255, 206, 108, 255))
    inner = [
        (c, c - s * 0.22),
        (c + s * 0.18, c - s * 0.13),
        (c + s * 0.15, c + s * 0.06),
        (c, c + s * 0.23),
        (c - s * 0.15, c + s * 0.06),
        (c - s * 0.18, c - s * 0.13),
    ]
    d.polygon(inner, fill=(44, 24, 18, 235))
    ds = s * 0.105
    d.polygon([(c, c - ds), (c + ds, c), (c, c + ds), (c - ds, c)], fill=IVORY)
    finish(img, size, "icon_guard.png")


def make_icon_astra(size=256):
    img, d, s = ss_canvas(size, 4)
    c = s / 2.0
    r = s * 0.23
    d.ellipse([c - r, c - r, c + r, c + r], outline=(110, 224, 255, 245), width=16)
    for k in range(8):
        ang = k * math.pi / 4.0
        ca, sa = math.cos(ang), math.sin(ang)
        L = s * (0.34 if k % 2 == 0 else 0.21)
        W = s * (0.056 if k % 2 == 0 else 0.042)
        d.polygon([
            (c + ca * L, c + sa * L),
            (c - sa * W, c + ca * W),
            (c + sa * W, c - ca * W),
        ], fill=IVORY if k % 2 == 0 else (110, 224, 255, 255))
    d.ellipse([c - s * 0.075, c - s * 0.075, c + s * 0.075, c + s * 0.075], fill=IVORY)
    finish(img, size, "icon_astra.png")


def make_icon_surya(size=256):
    img, d, s = ss_canvas(size, 4)
    c = s / 2.0
    # Radiant solar disc + sharp diagonal flying arrow
    for k in range(12):
        ang = k * math.pi / 6.0
        ca, sa = math.cos(ang), math.sin(ang)
        d.line([(c + ca * s * 0.14, c + sa * s * 0.14), (c + ca * s * 0.28, c + sa * s * 0.28)], fill=GOLD, width=10)
    d.ellipse([c - s * 0.14, c - s * 0.14, c + s * 0.14, c + s * 0.14], outline=GOLD, width=14)
    ang = math.radians(-42)
    ca, sa = math.cos(ang), math.sin(ang)
    p0 = (c - ca * s * 0.30, c - sa * s * 0.30)
    p1 = (c + ca * s * 0.32, c + sa * s * 0.32)
    d.line([p0, p1], fill=IVORY, width=18)
    d.polygon([
        p1,
        (c + ca * s * 0.15 - sa * s * 0.10, c + sa * s * 0.15 + ca * s * 0.10),
        (c + ca * s * 0.19, c + sa * s * 0.19),
        (c + ca * s * 0.15 + sa * s * 0.10, c + sa * s * 0.15 - ca * s * 0.10),
    ], fill=GOLD)
    finish(img, size, "icon_surya.png")


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    make_joy_ring()
    make_joy_thumb()
    make_medallion(primary=False, name="btn_base.png")
    make_medallion(primary=True, name="btn_fire.png")
    make_icon_bow()
    make_icon_aim()
    make_icon_jump()
    make_icon_use()
    make_icon_sprint()
    make_icon_guard()
    make_icon_astra()
    make_icon_surya()
    print(f"Generated 12 royal mobile UI sprites in {OUT_DIR}")


if __name__ == "__main__":
    main()
