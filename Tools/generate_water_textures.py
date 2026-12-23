#!/usr/bin/env python3
"""
Generates 100% seamlessly tileable PBR ocean textures for Project Ayodhya:
  - Assets/Art/Environment/Lanka/Textures/Water_Normal_Seamless.png (1024x1024 OpenGL normal map)
  - Assets/Art/Environment/Lanka/Textures/Water_Foam_Seamless.png   (512x512 organic foam/caustic web)
Uses exact integer-frequency periodic harmonic superposition + domain warp so edges wrap with ZERO seams!
"""

import os
import math
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = os.path.join(ROOT, "Assets", "Art", "Environment", "Lanka", "Textures")


def periodic_fbm(res: int, seed: int = 1, octaves=None) -> np.ndarray:
    rng = np.random.default_rng(seed)
    yy, xx = np.mgrid[0:res, 0:res].astype(np.float32) / float(res)
    two_pi = 2.0 * math.pi
    acc = np.zeros((res, res), dtype=np.float32)
    if octaves is None:
        octaves = [(2, 1.0, 5), (4, 0.65, 6), (7, 0.42, 7), (12, 0.25, 8), (20, 0.14, 9), (32, 0.08, 8)]
    for freq, amp, count in octaves:
        layer = np.zeros((res, res), dtype=np.float32)
        for _ in range(count):
            ang = rng.uniform(0.0, two_pi)
            kx = max(1, int(round(math.cos(ang) * freq)))
            ky = max(1, int(round(math.sin(ang) * freq)))
            ph = rng.uniform(0.0, two_pi)
            # Soft directional ocean wave sharpness (trochoidal-like ridges!)
            s = np.sin(two_pi * (kx * xx + ky * yy) + ph)
            layer += (s * 0.68 + 0.32 * (s * s - 0.5))
        acc += (layer / count) * amp
    mn, mx = float(acc.min()), float(acc.max())
    return (acc - mn) / max(1e-6, mx - mn)


def make_water_normal(path: str, res: int = 1024) -> None:
    h_big = periodic_fbm(res, seed=17)
    h_chop = periodic_fbm(
        res,
        seed=43,
        octaves=[(5, 0.8, 7), (9, 0.6, 8), (15, 0.4, 8), (25, 0.22, 8), (39, 0.12, 7)],
    )
    # Periodic domain warp creates sweeping natural ocean swell arcs!
    warp_x = (periodic_fbm(res, seed=91, octaves=[(2, 1.0, 4), (4, 0.5, 5)]) - 0.5) * 0.055
    warp_y = (periodic_fbm(res, seed=97, octaves=[(2, 1.0, 4), (4, 0.5, 5)]) - 0.5) * 0.055
    yy, xx = np.mgrid[0:res, 0:res]
    ix = np.mod((xx + warp_x * res).astype(np.int32), res)
    iy = np.mod((yy + warp_y * res).astype(np.int32), res)
    h = 0.60 * h_big[iy, ix] + 0.40 * h_chop

    # Periodic central differences -> OpenGL tangent-space normal
    strength = 7.2
    dx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * strength
    dy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * strength
    nx = -dx
    ny = dy
    nz = np.ones_like(h)
    inv = 1.0 / np.maximum(1e-6, np.sqrt(nx * nx + ny * ny + nz * nz))
    rgb = np.stack([nx * inv * 0.5 + 0.5, ny * inv * 0.5 + 0.5, nz * inv * 0.5 + 0.5], axis=-1)
    Image.fromarray(np.clip(rgb * 255.0, 0, 255).astype(np.uint8), mode="RGB").save(path)


def make_foam_web(path: str, res: int = 512) -> None:
    """Periodic cellular bubble-web foam + caustic filaments."""
    rng = np.random.default_rng(77)
    n_pts = 52
    pts = rng.random((n_pts, 2)).astype(np.float32)
    yy, xx = np.mgrid[0:res, 0:res].astype(np.float32) / float(res)
    f1 = np.full((res, res), 99.0, dtype=np.float32)
    f2 = np.full((res, res), 99.0, dtype=np.float32)
    for px, py in pts:
        dx = np.abs(xx - px)
        dx = np.minimum(dx, 1.0 - dx)
        dy = np.abs(yy - py)
        dy = np.minimum(dy, 1.0 - dy)
        d = np.sqrt(dx * dx + dy * dy)
        m1 = d < f1
        f2 = np.where(m1, f1, np.minimum(f2, d))
        f1 = np.where(m1, d, f1)
    edge = np.exp(-((f2 - f1) ** 2) / 0.00055)
    soft_noise = periodic_fbm(res, seed=123, octaves=[(3, 1.0, 5), (7, 0.5, 6), (13, 0.3, 6)])
    foam = np.clip(edge * 0.85 + np.power(np.clip(soft_noise, 0.0, 1.0), 2.4) * 0.55, 0.0, 1.0)
    # RGB holds foam pattern, A holds same soft mask
    gray = np.clip(foam * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(np.stack([gray, gray, gray], axis=-1), mode="RGB").save(path)


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    n_path = os.path.join(OUT_DIR, "Water_Normal_Seamless.png")
    f_path = os.path.join(OUT_DIR, "Water_Foam_Seamless.png")
    make_water_normal(n_path, 1024)
    make_foam_web(f_path, 512)
    print(f"Generated seamless water textures:\n  {n_path}\n  {f_path}")


if __name__ == "__main__":
    main()
