#!/usr/bin/env python3
"""
Shared geographic layout for the Dandakaranya Forest Environment (Project Ayodhya).
Provides the deterministic heightfield, winding character trail spline, waterfall gorge,
temple terrace, and mossy log bridge anchors so terrain textures, 3D geometry, tree
scattering, and C# ForestTrailPath waypoints align seamlessly.
"""

import math
from typing import List, Tuple
import numpy as np


TERRAIN_HALF = 75.0          # Playable sculpted terrain covers [-75, +75] x [-75, +75] (150m x 150m)
BG_HALF = 145.0              # Surrounding distant canopy mountain ridges out to [-145, +145]
WATER_LEVEL = -1.95          # Turquoise waterfall pool & stream water surface Y
POOL_CENTER = (-23.0, -4.0)  # Center of twin-tier waterfall plunge pool
BRIDGE_START = (-16.5, -15.5)
BRIDGE_END = (-29.0, -9.0)
SHRINE_POS = (0.0, 6.40, 66.0)


# Control points for the winding character trail (x, z, target_y)
# South entrance (0, -60) -> curves west overlooking waterfall gorge -> winds east/north -> ascends steps to Sandstone Shrine (0, 62)
TRAIL_CONTROL_POINTS: List[Tuple[float, float, float]] = [
    (0.0, -62.0, 0.25),     # Trailhead clearing (Player spawn)
    (-2.5, -50.0, 0.35),
    (-7.5, -38.0, 0.55),
    (-11.5, -26.0, 0.85),   # Near mossy log bridge overlook
    (-9.0, -14.0, 1.05),    # Waterfall viewing bend
    (-1.0, -4.0, 1.15),
    (9.5, 4.0, 1.45),
    (17.5, 14.0, 1.95),     # Sunlit eastern glade
    (14.5, 25.5, 2.55),
    (4.5, 34.0, 3.25),
    (-5.5, 41.5, 4.00),     # Ancient ruined pillar bend
    (-3.0, 48.5, 4.65),     # Base of temple cliff boulders
    (0.0, 54.0, 5.35),      # Approach to carved sandstone stairs
    (0.0, 60.5, 6.38),      # Temple courtyard plateau
]


def _catmull_rom(p0: np.ndarray, p1: np.ndarray, p2: np.ndarray, p3: np.ndarray, t: float) -> np.ndarray:
    t2 = t * t
    t3 = t2 * t
    return 0.5 * (
        (2.0 * p1)
        + (-p0 + p2) * t
        + (2.0 * p0 - 5.0 * p1 + 4.0 * p2 - p3) * t2
        + (-p0 + 3.0 * p1 - 3.0 * p2 + p3) * t3
    )


def build_trail_samples(n_samples: int = 180) -> np.ndarray:
    """Return dense (N, 3) array of [x, y, z] points smoothly along the winding trail."""
    pts = [np.array([p[0], p[2], p[1]], dtype=np.float64) for p in TRAIL_CONTROL_POINTS]
    n_seg = len(pts) - 1
    out = []
    for i in range(n_samples):
        u = (i / float(n_samples - 1)) * n_seg
        seg = min(n_seg - 1, int(u))
        t = u - seg
        p0 = pts[max(0, seg - 1)]
        p1 = pts[seg]
        p2 = pts[seg + 1]
        p3 = pts[min(n_seg, seg + 2)]
        p = _catmull_rom(p0, p1, p2, p3, t)
        out.append(p)
    return np.array(out, dtype=np.float64)


TRAIL_SAMPLES = build_trail_samples(220)
WALKABLE_WAYPOINTS = build_trail_samples(36)


def eval_trail_distance_and_height(x: np.ndarray, z: np.ndarray) -> Tuple[np.ndarray, np.ndarray]:
    """
    Vectorized distance in XZ from any point(s) (x, z) to the trail centerline,
    along with the interpolated trail elevation H_trail at the closest point.
    Works on scalars or NumPy 2D grids.
    """
    x_arr = np.asarray(x, dtype=np.float64)
    z_arr = np.asarray(z, dtype=np.float64)
    flat_x = x_arr.ravel()
    flat_z = z_arr.ravel()

    sx = TRAIL_SAMPLES[:, 0]
    sy = TRAIL_SAMPLES[:, 1]
    sz = TRAIL_SAMPLES[:, 2]

    # Segment-exact closest distance in batches for memory efficiency
    n_pts = flat_x.shape[0]
    best_d2 = np.full(n_pts, 1e12, dtype=np.float64)
    best_y = np.zeros(n_pts, dtype=np.float64)

    batch = 8192
    for s_idx in range(0, n_pts, batch):
        e_idx = min(n_pts, s_idx + batch)
        bx = flat_x[s_idx:e_idx, None]  # (B, 1)
        bz = flat_z[s_idx:e_idx, None]
        d2 = (bx - sx[None, :]) ** 2 + (bz - sz[None, :]) ** 2
        idx_min = np.argmin(d2, axis=1)
        best_d2[s_idx:e_idx] = d2[np.arange(e_idx - s_idx), idx_min]
        best_y[s_idx:e_idx] = sy[idx_min]

    return np.sqrt(best_d2).reshape(x_arr.shape), best_y.reshape(x_arr.shape)


def eval_stream_distance(x: np.ndarray, z: np.ndarray) -> np.ndarray:
    """Distance to the curving jungle stream flowing from pool (-23, -4) toward SW (-58, -32)."""
    x_arr = np.asarray(x, dtype=np.float64)
    z_arr = np.asarray(z, dtype=np.float64)
    # Parameterize stream curve as 18 points from cliff waterfall base outward
    stream_pts = []
    for k in range(24):
        t = k / 23.0
        px = -23.0 - 42.0 * t + 3.5 * math.sin(t * math.pi * 2.0)
        pz = -4.0 - 30.0 * t - 4.0 * math.sin(t * math.pi * 1.4)
        stream_pts.append((px, pz))
    sp = np.array(stream_pts, dtype=np.float64)
    flat_x = x_arr.ravel()
    flat_z = z_arr.ravel()
    best_d2 = np.full(flat_x.shape[0], 1e12, dtype=np.float64)
    batch = 8192
    for s_idx in range(0, flat_x.shape[0], batch):
        e_idx = min(flat_x.shape[0], s_idx + batch)
        d2 = (flat_x[s_idx:e_idx, None] - sp[None, :, 0]) ** 2 + (flat_z[s_idx:e_idx, None] - sp[None, :, 1]) ** 2
        best_d2[s_idx:e_idx] = np.min(d2, axis=1)
    return np.sqrt(best_d2).reshape(x_arr.shape)


def eval_forest_height(x: np.ndarray, z: np.ndarray) -> Tuple[np.ndarray, np.ndarray, np.ndarray]:
    """
    Compute continuous forest terrain height (y), distance to trail (d_trail), and distance to stream/pool (d_water).
    Handles rolling layered jungle hills, exposed west waterfall escarpment, sunken turquoise pool/stream gorge,
    north shrine cliff plateau, and smooth walkable trail carving.
    """
    x_a = np.asarray(x, dtype=np.float64)
    z_a = np.asarray(z, dtype=np.float64)

    # Multi-layered undulating terrain (layered hills)
    h = (
        0.55
        + 1.35 * np.sin(x_a * 0.048 + 0.3) * np.cos(z_a * 0.044 - 0.2)
        + 0.72 * np.sin(x_a * 0.115 - z_a * 0.085)
        + 0.32 * np.cos(x_a * 0.23 + z_a * 0.19)
    )
    # Gentle south-to-north elevation rise toward the Sacred Forest Shrine
    h += np.clip((z_a + 35.0) / 100.0, 0.0, 1.0) * 4.4

    # Towering Layered Hills & Mountain Ridges along East (+X), West (-X), and North (+Z) perimeter
    east_ridge = np.clip((x_a - 34.0) / 40.0, 0.0, 1.6) ** 1.75 * (12.5 + 3.2 * np.sin(z_a * 0.09))
    west_ridge = np.clip((-x_a - 34.0) / 40.0, 0.0, 1.6) ** 1.75 * (13.0 + 3.5 * np.cos(z_a * 0.085))
    north_ridge = np.clip((z_a - 54.0) / 36.0, 0.0, 1.8) ** 1.65 * (15.0 + 4.0 * np.cos(x_a * 0.095))
    # Subtle south framing hills outside spawn entrance
    south_edge = np.clip((-z_a - 56.0) / 28.0, 0.0, 1.5) ** 1.8 * 7.5 * (1.0 - np.exp(-((x_a / 14.0) ** 2)))
    h += east_ridge + west_ridge + north_ridge + south_edge

    # Waterfall Cliff Escarpment rising sharply behind/north-west of pool (-32, +10)
    wf_dx = (x_a + 31.5) / 15.0
    wf_dz = (z_a - 11.5) / 15.0
    wf_mound = 12.2 * np.exp(-(wf_dx ** 2 + wf_dz ** 2))
    h += wf_mound

    # Flat Shrine Terrace Plateau around (0, 62..68) & Carved Stairs approach
    shrine_d = np.sqrt((x_a / 11.5) ** 2 + ((z_a - 64.5) / 9.0) ** 2)
    shrine_blend = np.exp(-(shrine_d ** 4) * 1.4)
    h = h * (1.0 - shrine_blend) + 6.40 * shrine_blend

    # Carve sunken waterfall plunge pool (-23, -4) and winding stream channel
    d_pool = np.sqrt(((x_a - POOL_CENTER[0]) / 10.5) ** 2 + ((z_a - POOL_CENTER[1]) / 8.8) ** 2)
    d_stream = eval_stream_distance(x_a, z_a)
    # Combined water basin factor (pool depth ~ -3.4m below Y=0)
    pool_carve = np.exp(-(d_pool ** 2.6))
    stream_carve = np.exp(-((d_stream / 5.4) ** 2.2))
    water_carve = np.maximum(pool_carve, stream_carve * 0.88)
    water_bed_y = WATER_LEVEL - 1.35 * pool_carve - 0.85 * stream_carve
    h = h * (1.0 - water_carve) + water_bed_y * water_carve

    # Smooth Trail Corridor Carving (keeps 4.5m trail completely walkable & clear with natural bank slope!)
    d_trail, y_trail = eval_trail_distance_and_height(x_a, z_a)
    trail_blend = np.clip(1.0 - (d_trail - 2.3) / 6.2, 0.0, 1.0)
    trail_blend = trail_blend * trail_blend * (3.0 - 2.0 * trail_blend)
    h = h * (1.0 - trail_blend) + y_trail * trail_blend

    # Flatten trailhead spawn clearing around (0, -60)
    spawn_blend = np.exp(-(((x_a / 7.5) ** 2 + ((z_a + 60.0) / 7.0) ** 2) ** 1.8))
    h = h * (1.0 - spawn_blend) + 0.25 * spawn_blend

    return h, d_trail, np.minimum(d_pool * 9.0, d_stream)
