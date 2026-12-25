#!/usr/bin/env python3
"""Generates crisp 4x supersampled Hanuman power icons for Chapter 9 Lanka Shore Battle."""

import math
import os
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "Resources", "UI", "Mobile")

GOLD = (255, 206, 108, 255)
GOLD_DARK = (182, 114, 38, 255)
IVORY = (255, 244, 218, 255)
ORANGE = (255, 134, 40, 255)


def ss(size=256, scale=4):
    s = size * scale
    im = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im, "RGBA"), s


def save(im, size, name):
    im.resize((size, size), Image.LANCZOS).save(os.path.join(OUT, name))


def make_icon_gada():
    im, d, s = ss()
    c = s / 2.0
    ang = math.radians(-38)
    ca, sa = math.cos(ang), math.sin(ang)

    def rpt(dx, dy):
        return (c + (dx * ca - dy * sa) * s, c + (dx * sa + dy * ca) * s)

    # Handle shaft
    d.line([rpt(-0.34, 0.0), rpt(0.10, 0.0)], fill=GOLD_DARK, width=42)
    d.line([rpt(-0.34, 0.0), rpt(0.10, 0.0)], fill=IVORY, width=16)
    # Handle pommel ring
    px, py = rpt(-0.35, 0.0)
    d.ellipse([px - 0.048 * s, py - 0.048 * s, px + 0.048 * s, py + 0.048 * s], fill=GOLD)
    # Ornate heavy golden mace head (sphere with lotus ribs)
    hx, hy = rpt(0.17, 0.0)
    R = 0.175 * s
    d.ellipse([hx - R, hy - R, hx + R, hy + R], fill=GOLD_DARK)
    R2 = 0.148 * s
    d.ellipse([hx - R2, hy - R2, hx + R2, hy + R2], fill=GOLD)
    R3 = 0.095 * s
    d.ellipse([hx - R3, hy - R3, hx + R3, hy + R3], fill=IVORY)
    # Top finial crown spike
    d.polygon([rpt(0.41, 0.0), rpt(0.30, -0.055), rpt(0.30, 0.055)], fill=GOLD)
    save(im, 256, "icon_gada.png")


def make_icon_quake():
    im, d, s = ss()
    c = s / 2.0
    # Cracked golden ground shockwave arcs + central impact star
    for rx, ry, w, col in [(0.34, 0.14, 24, ORANGE), (0.23, 0.09, 20, GOLD)]:
        cy = c + 0.14 * s
        d.ellipse([c - rx * s, cy - ry * s, c + rx * s, cy + ry * s], outline=col, width=w)
    # Lightning-style shock fissures bursting up
    for pts, col, w in [
        ([(c - 0.02 * s, c + 0.12 * s), (c - 0.12 * s, c - 0.06 * s), (c - 0.24 * s, c - 0.24 * s)], IVORY, 22),
        ([(c + 0.02 * s, c + 0.12 * s), (c + 0.12 * s, c - 0.06 * s), (c + 0.24 * s, c - 0.24 * s)], IVORY, 22),
        ([(c, c + 0.10 * s), (c, c - 0.30 * s)], GOLD, 26),
    ]:
        d.line(pts, fill=col, width=w, joint="curve")
    ds = 0.075 * s
    cy = c + 0.12 * s
    d.polygon([(c, cy - ds), (c + ds, cy), (c, cy + ds), (c - ds, cy)], fill=IVORY)
    save(im, 256, "icon_quake.png")


def make_icon_titan():
    im, d, s = ss()
    c = s / 2.0
    # Radiant solar Mahakaya crown/sunburst around bold upward roaring silhouette chevron
    for k in range(12):
        ang = k * math.pi / 6.0
        ca, sa = math.cos(ang), math.sin(ang)
        r0 = s * 0.20
        r1 = s * (0.36 if k % 2 == 0 else 0.28)
        d.line([(c + ca * r0, c + sa * r0), (c + ca * r1, c + sa * r1)],
               fill=GOLD if k % 2 == 0 else ORANGE, width=18 if k % 2 == 0 else 12)
    r = s * 0.19
    d.ellipse([c - r, c - r, c + r, c + r], fill=ORANGE, outline=IVORY, width=16)
    # Upward twin expansion chevron
    d.line([(c - 0.09 * s, c + 0.04 * s), (c, c - 0.08 * s), (c + 0.09 * s, c + 0.04 * s)],
           fill=IVORY, width=22, joint="curve")
    save(im, 256, "icon_titan.png")


def main():
    os.makedirs(OUT, exist_ok=True)
    make_icon_gada()
    make_icon_quake()
    make_icon_titan()
    print(f"Generated icon_gada.png, icon_quake.png, icon_titan.png in {OUT}")


if __name__ == "__main__":
    main()
