#!/usr/bin/env python3
"""
Generate high-detail textures for the Dandakaranya Forest Environment (Project Ayodhya):
  - Forest_TerrainAlbedo.png (2048x2048 synced 1:1 to heightfield, trail spline & slope)
  - Forest_BarkMoss.png (512x512 grooved bark + emerald moss / liana wrap)
  - Forest_FoliageAtlas.png (1024x1024 RGBA alpha-cutout tropical leaf clusters, fern fronds, hanging vines)
  - Forest_SandstoneRuins.png (1024x1024 ancient carved sandstone temple + mossy cliff boulders)
  - Forest_WaterfallWater.png (512x512 RGBA crystal turquoise pool & streaking foam cascade)
"""

import math
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from forest_layout import TERRAIN_HALF, eval_forest_height


OUT_DIR = os.path.join(
    os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
    "Assets", "Art", "Environment", "Forest", "Textures"
)


def _fbm_grid(h: int, w: int, seed: int = 101) -> np.ndarray:
    rng = np.random.default_rng(seed)
    acc = np.zeros((h, w), dtype=np.float32)
    amp = 0.55
    for res in (24, 64, 160, 384):
        g = rng.uniform(-1.0, 1.0, (res, res)).astype(np.float32)
        im = Image.fromarray(((g * 0.5 + 0.5) * 255.0).astype(np.uint8), "L")
        up = np.array(im.resize((w, h), Image.Resampling.BILINEAR), dtype=np.float32) / 255.0 - 0.5
        acc += up * amp
        amp *= 0.52
    return acc


def make_terrain_albedo(path: str) -> None:
    """2048x2048 world terrain texture aligned identically with UV = (x+H)/(2H), (z+H)/(2H)."""
    res = 2048
    xs = np.linspace(-TERRAIN_HALF, TERRAIN_HALF, res, dtype=np.float64)
    # Image row 0 = v=1.0 -> z = +TERRAIN_HALF, row res-1 = v=0.0 -> z = -TERRAIN_HALF
    zs = np.linspace(TERRAIN_HALF, -TERRAIN_HALF, res, dtype=np.float64)
    gx, gz = np.meshgrid(xs, zs)

    h, d_trail, d_water = eval_forest_height(gx, gz)

    # Compute terrain slope magnitude
    dh_dx = np.gradient(h, xs[1] - xs[0], axis=1)
    dh_dz = np.gradient(h, xs[1] - xs[0], axis=0)
    slope = np.sqrt(dh_dx ** 2 + dh_dz ** 2)

    noise_a = _fbm_grid(res, res, seed=11)
    noise_b = _fbm_grid(res, res, seed=37)

    # Base lush emerald/olive forest floor grass + moss
    moss_r = 44.0 + noise_a * 32.0 + noise_b * 18.0
    moss_g = 86.0 + noise_a * 42.0 + noise_b * 24.0
    moss_b = 34.0 + noise_a * 16.0

    # Sunlit chartreuse patches & dry leaf humus pockets
    warm_glade = np.clip((noise_a + 0.12) * 2.2, 0.0, 1.0)
    r = moss_r * (1.0 - warm_glade * 0.35) + 92.0 * (warm_glade * 0.35)
    g = moss_g * (1.0 - warm_glade * 0.25) + 114.0 * (warm_glade * 0.25)
    b = moss_b * (1.0 - warm_glade * 0.30) + 46.0 * (warm_glade * 0.30)

    # Steep Cliff Rock / Craggy Granite & Moss Blotches (no zebra stripes!)
    rock_t = np.clip((slope - 0.44 + noise_b * 0.16) / 0.34, 0.0, 1.0)
    rock_crag = noise_a * 44.0 + noise_b * 28.0
    rock_r = 92.0 + rock_crag
    rock_g = 88.0 + rock_crag * 0.92
    rock_b = 76.0 + rock_crag * 0.78
    # Green moss clinging to upper-facing cliff cracks
    cliff_moss = np.clip((noise_a + 0.08) * 3.0, 0.0, 1.0) * 0.42
    rock_r = rock_r * (1.0 - cliff_moss) + 52.0 * cliff_moss
    rock_g = rock_g * (1.0 - cliff_moss) + 104.0 * cliff_moss
    rock_b = rock_b * (1.0 - cliff_moss) + 38.0 * cliff_moss
    r = r * (1.0 - rock_t) + rock_r * rock_t
    g = g * (1.0 - rock_t) + rock_g * rock_t
    b = b * (1.0 - rock_t) + rock_b * rock_t

    # River / Waterfall Pool Wet Stone Basin
    wet_t = np.clip(1.0 - (d_water - 3.2) / 5.5, 0.0, 1.0)
    r = r * (1.0 - wet_t) + (48.0 + noise_b * 16.0) * wet_t
    g = g * (1.0 - wet_t) + (74.0 + noise_b * 20.0) * wet_t
    b = b * (1.0 - wet_t) + (70.0 + noise_b * 20.0) * wet_t

    # Organic Winding Earth & Pebble Trail (`d_trail < 2.3m` with jittered mossy verge!)
    jitter_d = d_trail + noise_a * 0.85 + noise_b * 0.45
    verge_t = np.clip(1.0 - (jitter_d - 2.0) / 3.0, 0.0, 1.0)
    trail_t = np.clip(1.0 - (jitter_d - 1.45) / 1.40, 0.0, 1.0)
    # Foot-worn center path lighter tan + scattered stones + edge leaf litter
    center_warm = np.exp(-((d_trail / 1.1) ** 2)) * 18.0
    pebbles = np.where((noise_b > 0.24) & (jitter_d < 2.5), 24.0, 0.0)
    earth_r = 122.0 + noise_a * 28.0 + center_warm + pebbles
    earth_g = 90.0 + noise_a * 20.0 + center_warm * 0.82 + pebbles * 0.85
    earth_b = 54.0 + noise_a * 14.0 + center_warm * 0.60 + pebbles * 0.65

    # Damp mossy border right outside trail
    r = r * (1.0 - verge_t * 0.45) + 86.0 * (verge_t * 0.45)
    g = g * (1.0 - verge_t * 0.45) + 74.0 * (verge_t * 0.45)
    b = b * (1.0 - verge_t * 0.45) + 42.0 * (verge_t * 0.45)

    r = r * (1.0 - trail_t) + earth_r * trail_t
    g = g * (1.0 - trail_t) + earth_g * trail_t
    b = b * (1.0 - trail_t) + earth_b * trail_t

    arr = np.zeros((res, res, 4), dtype=np.uint8)
    arr[:, :, 0] = np.clip(r, 12, 245).astype(np.uint8)
    arr[:, :, 1] = np.clip(g, 14, 245).astype(np.uint8)
    arr[:, :, 2] = np.clip(b, 12, 240).astype(np.uint8)
    arr[:, :, 3] = 255
    Image.fromarray(arr, "RGBA").save(path)


def make_bark_moss_texture(path: str) -> None:
    """512x512: u < 0.58 fluted gnarled tree bark; u >= 0.58 vibrant clinging moss & roots."""
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xx / w
    v = 1.0 - yy / h

    n = _fbm_grid(h, w, seed=71)
    ridge = np.sin(u * 135.0 + np.sin(v * 22.0) * 1.8 + n * 4.0) * 18.0
    moss_side = u >= 0.58

    r = np.where(moss_side, 56.0 + n * 24.0 + ridge * 0.3, 82.0 + ridge + n * 22.0)
    g = np.where(moss_side, 108.0 + n * 38.0 + ridge * 0.4, 62.0 + ridge * 0.78 + n * 16.0)
    b = np.where(moss_side, 38.0 + n * 14.0, 42.0 + ridge * 0.52 + n * 12.0)

    # Moss creep speckles onto bark edges
    creep = (~moss_side) & ((n + (v - 0.5) * 0.2) > 0.26)
    r = np.where(creep, 60.0 + n * 20.0, r)
    g = np.where(creep, 104.0 + n * 25.0, g)
    b = np.where(creep, 40.0, b)

    arr = np.zeros((h, w, 4), dtype=np.uint8)
    arr[:, :, 0] = np.clip(r, 15, 220).astype(np.uint8)
    arr[:, :, 1] = np.clip(g, 15, 220).astype(np.uint8)
    arr[:, :, 2] = np.clip(b, 12, 200).astype(np.uint8)
    arr[:, :, 3] = 255
    Image.fromarray(arr, "RGBA").save(path)


def make_foliage_atlas(path: str) -> None:
    """1024x1024 RGBA Alpha-Cutout Foliage Atlas:
       - Left top (u<0.5, v>=0.5): Rich dark emerald canopy leaf cluster
       - Left bot (u<0.5, v<0.5): Sunlit golden-lime canopy leaf cluster
       - Right top (u>=0.5, v>=0.5): Arched pinnate Tree Fern frond blade
       - Right bot (u>=0.5, v<0.5): Vertical hanging liana vines & dripping moss strands
    """
    w, h = 1024, 1024
    img = Image.new("RGBA", (w, h), (42, 86, 30, 0))
    draw = ImageDraw.Draw(img, "RGBA")
    rng = np.random.default_rng(202)

    # Helper: draw dense overlapping organic pointed leaf sprays radially oriented
    def draw_leaf_spray(ox: int, oy: int, base_c, hi_c):
        for k in range(210):
            ang = rng.uniform(0, 2.0 * math.pi)
            rad = (rng.uniform(0.0, 1.0) ** 0.62) * 202.0
            cx = ox + 256 + math.cos(ang) * rad
            cy = oy + 256 + math.sin(ang) * rad
            l_len = rng.uniform(28, 52)
            l_wid = rng.uniform(14, 24)
            la = ang + rng.uniform(-0.45, 0.45)
            ca, sa = math.cos(la), math.sin(la)
            mix = rng.uniform(0.0, 1.0)
            col = (
                int(base_c[0] * (1 - mix) + hi_c[0] * mix),
                int(base_c[1] * (1 - mix) + hi_c[1] * mix),
                int(base_c[2] * (1 - mix) + hi_c[2] * mix),
                255,
            )
            pts = [
                (cx - ca * l_len * 0.5, cy - sa * l_len * 0.5),
                (cx - sa * l_wid * 0.5, cy + ca * l_wid * 0.5),
                (cx + ca * l_len * 0.65, cy + sa * l_len * 0.65),
                (cx + sa * l_wid * 0.5, cy - ca * l_wid * 0.5),
            ]
            draw.polygon(pts, fill=col)

    draw_leaf_spray(0, 0, (24, 68, 26), (58, 122, 42))         # Top-left (u < 0.5, v >= 0.5)
    draw_leaf_spray(0, 512, (64, 118, 34), (146, 178, 48))     # Bot-left (u < 0.5, v < 0.5)

    # Top-right (x = 512..1024, y = 0..512): Pinnate Fern Frond tapering to clean sharp apex
    cx_stem = 768
    draw.line([(cx_stem, 495), (cx_stem, 18)], fill=(76, 124, 38, 255), width=9)
    for row_i in range(28):
        fy = 478 - row_i * 16.0
        t = row_i / 27.0
        span = 225.0 * (math.sin(min(0.99, t * 0.92 + 0.08) * math.pi) ** 0.72) * (1.05 - 0.55 * t)
        for sgn in (-1, 1):
            col = (46 + int(32 * t), 118 + int(46 * t), 34, 255)
            pts = [
                (cx_stem, fy - 3),
                (cx_stem + sgn * span * 0.55, fy - 11),
                (cx_stem + sgn * span, fy - 6),
                (cx_stem + sgn * span * 0.55, fy + 4),
                (cx_stem, fy + 4),
            ]
            draw.polygon(pts, fill=col)

    # Bottom-right (x = 512..1024, y = 512..1024): Hanging Moss & Liana Vines
    for vx in range(538, 1005, 36):
        pts = []
        length = rng.uniform(280, 480)
        for step in range(18):
            st = step / 17.0
            px = vx + math.sin(st * 7.0 + vx) * 8.0
            py = 514 + st * length
            pts.append((px, py))
        draw.line(pts, fill=(44, 88, 34, 255), width=7)
        # Tiny vine leaf tufts along strand
        for px, py in pts[2::2]:
            draw.ellipse((px - 11, py - 7, px + 11, py + 7), fill=(62, 114, 38, 255))

    img.save(path)


def make_sandstone_ruins_texture(path: str) -> None:
    """1024x1024: u < 0.65 Ancient carved Indian sandstone blocks; u >= 0.65 mossy cliff rock."""
    w, h = 1024, 1024
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xx / w
    v = 1.0 - yy / h
    n = _fbm_grid(h, w, seed=89)

    ashlar = u < 0.65
    # Sandstone courses + mortar lines
    row = np.floor(v * 10.0)
    col_u = u * 8.0 + (row % 2) * 0.5
    seam_v = np.abs(np.mod(v * 10.0, 1.0) - 0.5) > 0.45
    seam_u = np.abs(np.mod(col_u, 1.0) - 0.5) > 0.46
    seam = seam_v | seam_u

    # Temple carving subtle frieze wave around middle v in 0.42..0.62
    carving = np.where((v > 0.42) & (v < 0.62), np.sin(u * 240.0) * np.cos(v * 180.0) * 14.0, 0.0)
    s_r = np.where(seam, 92.0, 174.0 + n * 34.0 + carving)
    s_g = np.where(seam, 76.0, 142.0 + n * 28.0 + carving * 0.85)
    s_b = np.where(seam, 58.0, 104.0 + n * 22.0 + carving * 0.65)

    # Moss weathering spots on lower/shaded sandstone seams
    moss_spot = n > 0.27
    s_r = np.where(moss_spot, s_r * 0.55 + 48.0 * 0.45, s_r)
    s_g = np.where(moss_spot, s_g * 0.55 + 92.0 * 0.45, s_g)
    s_b = np.where(moss_spot, s_b * 0.55 + 36.0 * 0.45, s_b)

    # Dark mossy cliff granite (u >= 0.65)
    c_r = 96.0 + n * 32.0
    c_g = 98.0 + n * 36.0
    c_b = 84.0 + n * 24.0
    rock_moss = (v > 0.60) | (n > 0.16)
    c_r = np.where(rock_moss, c_r * 0.5 + 52.0 * 0.5, c_r)
    c_g = np.where(rock_moss, c_g * 0.5 + 104.0 * 0.5, c_g)
    c_b = np.where(rock_moss, c_b * 0.5 + 36.0 * 0.5, c_b)

    arr = np.zeros((h, w, 4), dtype=np.uint8)
    arr[:, :, 0] = np.clip(np.where(ashlar, s_r, c_r), 20, 245).astype(np.uint8)
    arr[:, :, 1] = np.clip(np.where(ashlar, s_g, c_g), 20, 240).astype(np.uint8)
    arr[:, :, 2] = np.clip(np.where(ashlar, s_b, c_b), 20, 225).astype(np.uint8)
    arr[:, :, 3] = 255
    Image.fromarray(arr, "RGBA").save(path)


def make_waterfall_water_texture(path: str) -> None:
    """512x512 RGBA: u < 0.5 turquoise plunge pool + ripples; u >= 0.5 vertical white-foam waterfall sheet."""
    w, h = 512, 512
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xx / w
    v = 1.0 - yy / h
    n = _fbm_grid(h, w, seed=143)

    fall = u >= 0.5
    ripple = np.sin(u * 64.0 + n * 5.0) * np.cos(v * 52.0) * 14.0
    streak = np.sin((u - 0.5) * 240.0 + n * 6.0) * 0.5 + 0.5
    foam = np.clip(streak * 0.75 + np.clip(1.0 - v * 2.4, 0.0, 0.8) + n * 0.55, 0.0, 1.0)

    pool_r, pool_g, pool_b, pool_a = 42.0 + ripple, 134.0 + ripple * 1.1, 148.0 + ripple * 1.1, 212.0
    fall_r = 128.0 * (1.0 - foam) + 244.0 * foam
    fall_g = 196.0 * (1.0 - foam) + 250.0 * foam
    fall_b = 216.0 * (1.0 - foam) + 255.0 * foam
    fall_a = 175.0 + 75.0 * foam

    arr = np.zeros((h, w, 4), dtype=np.uint8)
    arr[:, :, 0] = np.clip(np.where(fall, fall_r, pool_r), 10, 255).astype(np.uint8)
    arr[:, :, 1] = np.clip(np.where(fall, fall_g, pool_g), 10, 255).astype(np.uint8)
    arr[:, :, 2] = np.clip(np.where(fall, fall_b, pool_b), 10, 255).astype(np.uint8)
    arr[:, :, 3] = np.clip(np.where(fall, fall_a, pool_a), 60, 255).astype(np.uint8)
    Image.fromarray(arr, "RGBA").save(path)


def main() -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    make_terrain_albedo(os.path.join(OUT_DIR, "Forest_TerrainAlbedo.png"))
    make_bark_moss_texture(os.path.join(OUT_DIR, "Forest_BarkMoss.png"))
    make_foliage_atlas(os.path.join(OUT_DIR, "Forest_FoliageAtlas.png"))
    make_sandstone_ruins_texture(os.path.join(OUT_DIR, "Forest_SandstoneRuins.png"))
    make_waterfall_water_texture(os.path.join(OUT_DIR, "Forest_WaterfallWater.png"))
    print(f"Generated 5 Forest Environment textures in {OUT_DIR}")


if __name__ == "__main__":
    main()
