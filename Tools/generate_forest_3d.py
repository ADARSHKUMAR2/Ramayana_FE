#!/usr/bin/env python3
"""
Procedural 3D Terrain, Dense Jungle Trees, Cascading Waterfall, Mossy Log Bridge,
Ancient Sandstone Shrine Ruins, Rock/Fern Props, Waypoints, and Binary Export
for the Dandakaranya Forest Environment (Project Ayodhya).

Outputs:
  1. Assets/Art/Environment/Forest/Data/Forest3DData.bytes (FORS3D01)
  2. 3DExports/Forest/DandakaranyaForest_Sample.glb
  3. Tools/previews/forest_*.png (Terrain+Trail Overview, Trail Eye-Level, Waterfall, Shrine, Bridge, Tree Showcase)
"""

import math
import os
import struct
import sys
from typing import Dict, List, Tuple
import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from forest_layout import (
    TERRAIN_HALF,
    BG_HALF,
    WATER_LEVEL,
    POOL_CENTER,
    BRIDGE_START,
    BRIDGE_END,
    SHRINE_POS,
    TRAIL_SAMPLES,
    WALKABLE_WAYPOINTS,
    eval_forest_height,
    eval_trail_distance_and_height,
)
from generate_rama_3d import (
    MeshBuilder,
    quat_from_euler_xyz,
    mat4_from_trs,
    validate_mesh,
    export_glb,
    _write_str,
    _write_mesh_bin,
)


ROOT_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TEX_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Environment", "Forest", "Textures")
DATA_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Environment", "Forest", "Data")
EXPORT_DIR = os.path.join(ROOT_DIR, "3DExports", "Forest")
PREVIEW_DIR = os.path.join(ROOT_DIR, "Tools", "previews")

# Submesh materials for Environment & Foliage:
# 0: TerrainAlbedo
# 1: BarkMoss
# 2: FoliageAtlas (Alpha-Cutout Double-Sided)
# 3: SandstoneRuins
# 4: WaterfallWater (Transparent)
SUBMESH_NAMES = [
    "Forest_Terrain",
    "Forest_BarkMoss",
    "Forest_Foliage",
    "Forest_SandstoneRuins",
    "Forest_Water",
]


def _w_root(*_):
    return [(0, 1.0)]


# ---------------------------------------------------------------------------
# 1. Sculpted Heightfield Terrain Mesh + Distant Canopy Horizon Ridges
# ---------------------------------------------------------------------------

def build_terrain_mesh() -> MeshBuilder:
    mb = MeshBuilder("Forest_Terrain_Mesh", SUBMESH_NAMES)
    grid_n = 160
    xs = np.linspace(-TERRAIN_HALF, TERRAIN_HALF, grid_n + 1, dtype=np.float64)
    zs = np.linspace(-TERRAIN_HALF, TERRAIN_HALF, grid_n + 1, dtype=np.float64)
    gx, gz = np.meshgrid(xs, zs)  # shape (N+1, N+1) -> row = z, col = x
    gh, _, _ = eval_forest_height(gx, gz)

    # Exact central-difference surface normals
    dx = xs[1] - xs[0]
    dz = zs[1] - zs[0]
    dh_dx = np.gradient(gh, dx, axis=1)
    dh_dz = np.gradient(gh, dz, axis=0)

    v_grid = np.zeros((grid_n + 1, grid_n + 1), dtype=np.int32)
    for zi in range(grid_n + 1):
        z_v = float(zs[zi])
        v_uv = (z_v + TERRAIN_HALF) / (2.0 * TERRAIN_HALF)
        for xi in range(grid_n + 1):
            x_v = float(xs[xi])
            u_uv = (x_v + TERRAIN_HALF) / (2.0 * TERRAIN_HALF)
            nx = -float(dh_dx[zi, xi])
            nz = -float(dh_dz[zi, xi])
            ny = 1.0
            nlen = math.sqrt(nx * nx + ny * ny + nz * nz)
            v_grid[zi, xi] = mb.add_vertex(
                (x_v, float(gh[zi, xi]), z_v),
                (u_uv, v_uv),
                [(0, 1.0)],
                normal=(nx / nlen, ny / nlen, nz / nlen),
            )

    for zi in range(grid_n):
        for xi in range(grid_n):
            a = int(v_grid[zi, xi])
            b = int(v_grid[zi + 1, xi])
            c = int(v_grid[zi + 1, xi + 1])
            d = int(v_grid[zi, xi + 1])
            # In Unity LH: up normal (+Y) uses (a, b, c, d) when +Z is v and +X is u: (b-a) x (d-a) = +Z x +X = +Y!
            mb.add_quad(0, a, b, c, d)

    # Distant Rolling Mountain Horizon Skirt (extruded smoothly from square [-75..+75] border out to BG_HALF = 145m, always +Y normal!)
    border_pts: List[Tuple[float, float]] = []
    segs_per_side = 32
    for k in range(segs_per_side):
        t = k / float(segs_per_side)
        border_pts.append((-TERRAIN_HALF + 2.0 * TERRAIN_HALF * t, -TERRAIN_HALF))
    for k in range(segs_per_side):
        t = k / float(segs_per_side)
        border_pts.append((TERRAIN_HALF, -TERRAIN_HALF + 2.0 * TERRAIN_HALF * t))
    for k in range(segs_per_side):
        t = k / float(segs_per_side)
        border_pts.append((TERRAIN_HALF - 2.0 * TERRAIN_HALF * t, TERRAIN_HALF))
    for k in range(segs_per_side):
        t = k / float(segs_per_side)
        border_pts.append((-TERRAIN_HALF, TERRAIN_HALF - 2.0 * TERRAIN_HALF * t))

    n_b = len(border_pts)
    skirt_idx_rings: List[List[int]] = []
    ring_scales = [1.0, 1.38, 1.85, 2.35]
    for r_i, sc in enumerate(ring_scales):
        row_idx = []
        for bx, bz in border_pts:
            h_edge, _, _ = eval_forest_height(bx, bz)
            if r_i == 0:
                sx, sz, sy = bx, bz, float(h_edge) - 0.05
            else:
                ang = math.atan2(bz, bx)
                north_boost = 1.0 + 0.55 * max(0.0, math.sin(ang))
                ridge = (5.5 * r_i + 6.5 * abs(math.sin(ang * 4.0 + r_i * 0.7)) + 3.2 * math.cos(ang * 7.0)) * north_boost
                sx = bx * sc
                sz = bz * sc
                sy = float(h_edge) + ridge
            uv_x = 0.05 + 0.25 * abs(math.cos(sx * 0.05))
            uv_y = 0.05 + 0.25 * abs(math.sin(sz * 0.05))
            row_idx.append(mb.add_vertex((sx, sy, sz), (uv_x, uv_y), [(0, 1.0)], normal=(0.0, 1.0, 0.0)))
        skirt_idx_rings.append(row_idx)

    for r_i in range(len(ring_scales) - 1):
        for j in range(n_b):
            jn = (j + 1) % n_b
            a = skirt_idx_rings[r_i][j]
            b = skirt_idx_rings[r_i + 1][j]
            c = skirt_idx_rings[r_i + 1][jn]
            d = skirt_idx_rings[r_i][jn]
            pa, pb, pd = np.array(mb.positions[a]), np.array(mb.positions[b]), np.array(mb.positions[d])
            if np.cross(pb - pa, pd - pa)[1] >= 0.0:
                mb.add_quad(0, a, b, c, d)
            else:
                mb.add_quad(0, a, d, c, b)

    mb.compute_normals()
    return mb


# ---------------------------------------------------------------------------
# 2. Botanical Foliage Helpers & 4 Modular Tree Prefabs + 2 Detail Props
# ---------------------------------------------------------------------------

def _add_canopy_cluster(
    mb: MeshBuilder,
    center: Tuple[float, float, float],
    radius_xz: float,
    radius_y: float,
    sunlit: bool = False,
    seed: int = 1,
) -> None:
    """
    Build a lush volumetric crossed-card botanical foliage canopy cluster using Fur/Leaf Alpha Cutout quads.
    Uses 5 intersecting tilted cards + top dome cards so the tree reads 100% full from every angle.
    """
    rng = np.random.default_rng(seed)
    cx, cy, cz = center
    # Atlas quadrants: dark emerald top-left (u 0..0.48, v 0.52..0.98), sunlit lime bot-left (u 0..0.48, v 0.02..0.48)
    u0, u1 = 0.02, 0.48
    v0, v1 = (0.02, 0.48) if sunlit else (0.52, 0.98)

    card_specs = [
        (0.0, 12.0, 0.0, 1.0),
        (55.0, 8.0, 18.0, 0.96),
        (115.0, -10.0, -14.0, 0.96),
        (25.0, 62.0, 10.0, 0.92),
        (135.0, -58.0, -10.0, 0.92),
        (85.0, 86.0, 0.0, 0.88),  # Near-horizontal crown top card
    ]
    for yaw_base, pitch_deg, roll_deg, sc in card_specs:
        yaw = yaw_base + rng.uniform(-14.0, 14.0)
        rot = mat4_from_trs((0, 0, 0), quat_from_euler_xyz(pitch_deg, yaw, roll_deg))[:3, :3]
        hx = radius_xz * sc
        hy = radius_y * sc
        off = np.array([rng.uniform(-0.18, 0.18) * hx, rng.uniform(-0.12, 0.14) * hy, rng.uniform(-0.18, 0.18) * hx])
        local_corners = [
            np.array([-hx, -hy, 0.0]),
            np.array([hx, -hy, 0.0]),
            np.array([hx, hy, 0.0]),
            np.array([-hx, hy, 0.0]),
        ]
        nrm = rot @ np.array([0.0, 0.0, 1.0])
        idxs = []
        uvs = [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]
        for k, lc in enumerate(local_corners):
            wp = rot @ lc + np.array([cx, cy, cz]) + off
            idxs.append(mb.add_vertex((float(wp[0]), float(wp[1]), float(wp[2])), uvs[k], [(0, 1.0)], normal=(float(nrm[0]), float(nrm[1]), float(nrm[2]))))
        mb.add_quad(2, idxs[0], idxs[1], idxs[2], idxs[3])


def _add_arched_fern_frond(
    mb: MeshBuilder,
    origin: Tuple[float, float, float],
    yaw_deg: float,
    length: float,
    width: float,
    pitch_start_deg: float = 48.0,
    droop_deg: float = 54.0,
) -> None:
    """Create a 4-segment curving 3D arched pinnate fern frond using the top-right foliage atlas."""
    ox, oy, oz = origin
    yaw_rad = math.radians(yaw_deg)
    fwd_x, fwd_z = math.sin(yaw_rad), math.cos(yaw_rad)
    right_x, right_z = math.cos(yaw_rad), -math.sin(yaw_rad)

    n_segs = 5
    rings = []
    cur = np.array([ox, oy, oz], dtype=np.float64)
    step_len = length / n_segs
    for i in range(n_segs + 1):
        t = i / float(n_segs)
        pitch = math.radians(pitch_start_deg - droop_deg * (t ** 1.25))
        dir_y = math.sin(pitch)
        dir_h = math.cos(pitch)
        if i > 0:
            cur = cur + np.array([fwd_x * dir_h, dir_y, fwd_z * dir_h]) * step_len
        hw = width * 0.5 * (0.65 + 0.45 * math.sin(min(0.95, t) * math.pi))
        v_coord = 0.52 + 0.46 * t
        # Gentle V-fold upward on frond blade edges
        pL = cur + np.array([-right_x * hw, 0.04 * hw, -right_z * hw])
        pR = cur + np.array([right_x * hw, 0.04 * hw, right_z * hw])
        iL = mb.add_vertex((float(pL[0]), float(pL[1]), float(pL[2])), (0.51, v_coord), [(0, 1.0)], normal=(0.0, 1.0, 0.0))
        iR = mb.add_vertex((float(pR[0]), float(pR[1]), float(pR[2])), (0.99, v_coord), [(0, 1.0)], normal=(0.0, 1.0, 0.0))
        rings.append((iL, iR))

    for i in range(n_segs):
        mb.add_quad(2, rings[i][0], rings[i][1], rings[i + 1][1], rings[i + 1][0])


def _add_hanging_vines(
    mb: MeshBuilder,
    anchor: Tuple[float, float, float],
    width: float,
    drop_len: float,
    yaw_deg: float,
) -> None:
    """Create crossed vertical hanging liana vine cards from bottom-right foliage atlas."""
    ax, ay, az = anchor
    for ang_off in (0.0, 72.0):
        rot = mat4_from_trs((0, 0, 0), quat_from_euler_xyz(0.0, yaw_deg + ang_off, 0.0))[:3, :3]
        hw = width * 0.5
        corners = [
            np.array([-hw, -drop_len, 0.0]),
            np.array([hw, -drop_len, 0.0]),
            np.array([hw, 0.0, 0.0]),
            np.array([-hw, 0.0, 0.0]),
        ]
        uvs = [(0.52, 0.02), (0.98, 0.02), (0.98, 0.48), (0.52, 0.48)]
        nrm = rot @ np.array([0.0, 0.0, 1.0])
        idxs = []
        for k, lc in enumerate(corners):
            wp = rot @ lc + np.array([ax, ay, az])
            idxs.append(mb.add_vertex((float(wp[0]), float(wp[1]), float(wp[2])), uvs[k], [(0, 1.0)], normal=(float(nrm[0]), float(nrm[1]), float(nrm[2]))))
        mb.add_quad(2, idxs[0], idxs[1], idxs[2], idxs[3])


def build_tree_banyan_giant() -> MeshBuilder:
    mb = MeshBuilder("Forest_Tree_BanyanGiant_Mesh", SUBMESH_NAMES)
    # Main trunk sunk -0.9m so steep hills never expose floating roots
    trunk_pts = [(0.0, -0.9, 0.0), (0.06, 0.8, 0.03), (-0.08, 3.0, -0.05), (0.05, 5.2, 0.06), (0.0, 6.8, 0.0)]
    trunk_rad = [(0.92, 0.92), (0.64, 0.62), (0.52, 0.48), (0.42, 0.40), (0.28, 0.28)]
    mb.add_swept_tube(1, trunk_pts, trunk_rad, (0.04, 0.04, 0.54, 0.95), _w_root, n_seg=10)

    # 5 Sprawling Mossy Buttress Roots
    for k in range(5):
        ang = 2.0 * math.pi * (k / 5.0) + 0.3
        ca, sa = math.cos(ang), math.sin(ang)
        r_pts = [(0.35 * ca, 1.4, 0.35 * sa), (0.95 * ca, 0.3, 0.95 * sa), (1.65 * ca, -0.55, 1.65 * sa)]
        mb.add_swept_tube(1, r_pts, [(0.26, 0.32), (0.20, 0.24), (0.12, 0.14)], (0.58, 0.1, 0.95, 0.9), _w_root, n_seg=6)

    # 5 Massive Spreading Boughs + Dense Tiered Emerald & Sunlit Gold Crowns + Aerial Roots
    boughs = [
        (0.0, 4.4, (3.2, 7.6, 1.4), 3.4, 2.2),
        (72.0, 4.8, (-2.6, 8.2, 2.5), 3.2, 2.1),
        (148.0, 5.1, (-3.4, 7.9, -1.8), 3.3, 2.2),
        (225.0, 4.6, (2.2, 7.4, -2.8), 3.0, 2.0),
        (300.0, 5.6, (0.2, 9.6, 0.2), 3.8, 2.5),
    ]
    for bi, (yaw, base_y, tip, rx_c, ry_c) in enumerate(boughs):
        mid = (tip[0] * 0.45, (base_y + tip[1]) * 0.48, tip[2] * 0.45)
        mb.add_swept_tube(1, [(0.0, base_y, 0.0), mid, tip], [(0.28, 0.28), (0.20, 0.20), (0.11, 0.11)], (0.04, 0.05, 0.54, 0.95), _w_root, n_seg=7)
        # Shaded dense emerald under-crown + sunlit chartreuse top crown
        _add_canopy_cluster(mb, (tip[0], tip[1] - 0.3, tip[2]), rx_c, ry_c, sunlit=False, seed=10 + bi)
        _add_canopy_cluster(mb, (tip[0] * 0.9, tip[1] + 0.95, tip[2] * 0.9), rx_c * 0.85, ry_c * 0.82, sunlit=True, seed=20 + bi)
        # Hanging aerial banyan prop roots / vines
        if bi < 4:
            _add_hanging_vines(mb, (tip[0] * 0.72, tip[1] - 0.5, tip[2] * 0.72), 1.6, 3.8, yaw)

    mb.compute_normals()
    return mb


def build_tree_sal_canopy() -> MeshBuilder:
    mb = MeshBuilder("Forest_Tree_SalCanopy_Mesh", SUBMESH_NAMES)
    # Tall straight forest timber trunk (lets sunlit shafts pass cleanly between trunks!)
    trunk_pts = [(0.0, -0.9, 0.0), (0.04, 2.5, -0.04), (-0.05, 6.4, 0.05), (0.02, 10.2, -0.03)]
    trunk_rad = [(0.52, 0.52), (0.36, 0.36), (0.28, 0.28), (0.16, 0.16)]
    mb.add_swept_tube(1, trunk_pts, trunk_rad, (0.04, 0.04, 0.54, 0.95), _w_root, n_seg=8)

    # Flared mossy base buttresses
    for k in range(4):
        ang = 2.0 * math.pi * (k / 4.0) + 0.4
        mb.add_swept_tube(
            1,
            [(0.18 * math.cos(ang), 0.7, 0.18 * math.sin(ang)), (0.85 * math.cos(ang), -0.5, 0.85 * math.sin(ang))],
            [(0.18, 0.22), (0.10, 0.12)], (0.58, 0.1, 0.95, 0.9), _w_root, n_seg=5,
        )

    # High airy canopy layers
    crowns = [
        ((0.0, 11.4, 0.0), 3.4, 2.2, True, 41),
        ((1.8, 9.8, 1.4), 2.8, 1.8, False, 42),
        ((-1.9, 10.1, -1.2), 2.7, 1.8, True, 43),
        ((-1.4, 9.4, 1.8), 2.5, 1.7, False, 44),
        ((1.5, 10.5, -1.7), 2.6, 1.8, False, 45),
    ]
    for pos, rx_c, ry_c, sun, sd in crowns:
        mb.add_swept_tube(1, [(0.0, 8.2, 0.0), (pos[0] * 0.7, pos[1] - 0.5, pos[2] * 0.7)], [(0.16, 0.16), (0.09, 0.09)], (0.04, 0.04, 0.52, 0.9), _w_root, n_seg=6)
        _add_canopy_cluster(mb, pos, rx_c, ry_c, sunlit=sun, seed=sd)

    mb.compute_normals()
    return mb


def build_tree_mossy_jungle() -> MeshBuilder:
    mb = MeshBuilder("Forest_Tree_MossyJungle_Mesh", SUBMESH_NAMES)
    # Gnarled medium leaning moss-draped tree ideal for framing winding trails & cliff edges
    trunk_pts = [(0.0, -0.8, 0.0), (0.28, 1.4, 0.15), (0.68, 3.6, 0.35), (0.92, 5.8, 0.18)]
    trunk_rad = [(0.48, 0.48), (0.34, 0.34), (0.24, 0.24), (0.14, 0.14)]
    mb.add_swept_tube(1, trunk_pts, trunk_rad, (0.30, 0.04, 0.96, 0.95), _w_root, n_seg=8)

    limbs = [
        ((0.92, 5.8, 0.18), (2.4, 6.9, 1.2), 2.5, 1.7, True, 51),
        ((0.55, 3.4, 0.25), (-1.4, 5.2, -1.1), 2.4, 1.6, False, 52),
        ((0.78, 4.8, 0.25), (1.0, 6.4, -1.6), 2.3, 1.5, False, 53),
    ]
    for st, en, rx_c, ry_c, sun, sd in limbs:
        mb.add_swept_tube(1, [st, en], [(0.16, 0.16), (0.08, 0.08)], (0.40, 0.05, 0.95, 0.95), _w_root, n_seg=6)
        _add_canopy_cluster(mb, en, rx_c, ry_c, sunlit=sun, seed=sd)
        _add_hanging_vines(mb, (en[0] * 0.85, en[1] - 0.5, en[2] * 0.85), 1.3, 2.8, float(sd))

    mb.compute_normals()
    return mb


def build_tree_fern() -> MeshBuilder:
    mb = MeshBuilder("Forest_Tree_TreeFern_Mesh", SUBMESH_NAMES)
    # Slender curving fibrous Cyathea tree-fern trunk + 10 arching pinnate fronds (Reference Tile C!)
    mb.add_swept_tube(
        1,
        [(0.0, -0.5, 0.0), (0.08, 1.4, 0.06), (0.14, 3.1, 0.12), (0.10, 4.15, 0.08)],
        [(0.20, 0.20), (0.16, 0.16), (0.13, 0.13), (0.11, 0.11)],
        (0.05, 0.05, 0.55, 0.95), _w_root, n_seg=8,
    )
    crown = (0.10, 4.10, 0.08)
    for k in range(10):
        yaw = k * 36.0 + (k % 2) * 12.0
        _add_arched_fern_frond(mb, crown, yaw, length=2.45 + 0.25 * (k % 3), width=1.15, pitch_start_deg=44.0 + (k % 2) * 14.0, droop_deg=62.0)

    mb.compute_normals()
    return mb


def build_prop_fern_cluster() -> MeshBuilder:
    mb = MeshBuilder("Forest_FernCluster_Mesh", SUBMESH_NAMES)
    # Dense low jungle undergrowth rosette for trail verges & boulder bases
    for k in range(8):
        yaw = k * 45.0 + 11.0
        _add_arched_fern_frond(mb, (0.0, -0.05, 0.0), yaw, length=1.35 + 0.18 * (k % 3), width=0.68, pitch_start_deg=48.0 + (k % 2) * 18.0, droop_deg=68.0)
    mb.compute_normals()
    return mb


def _add_craggy_rock(
    mb: MeshBuilder,
    center: Tuple[float, float, float],
    radii: Tuple[float, float, float],
    rot_euler: Tuple[float, float, float] = (0.0, 0.0, 0.0),
    seed: int = 1,
) -> None:
    """Create a multi-faceted craggy mossy granite cliff rock / boulder (zero smooth stripes)."""
    cx, cy, cz = center
    rx, ry, rz = radii
    rot = mat4_from_trs((0, 0, 0), quat_from_euler_xyz(*rot_euler))[:3, :3]
    n_lat, n_lon = 8, 12
    rings, uvs = [], []
    for i in range(n_lat + 1):
        v_l = i / float(n_lat)
        phi = (v_l - 0.5) * math.pi
        cphi, sphi = max(0.02, math.cos(phi)), math.sin(phi)
        ring, ruv = [], []
        for j in range(n_lon):
            th = 2.0 * math.pi * (j / float(n_lon))
            crag = (
                1.0
                + 0.22 * math.sin(th * 3.0 + seed * 1.7 + v_l * 4.0)
                + 0.14 * math.cos(th * 5.0 - v_l * 6.0 + seed)
                + 0.09 * math.sin(th * 7.0 + v_l * 3.0)
            )
            flat_top = 0.84 if v_l > 0.72 else 1.0
            lp = np.array([
                rx * crag * cphi * math.cos(th),
                ry * sphi * flat_top * (0.9 + 0.15 * math.cos(th * 3.0 + seed)),
                rz * crag * cphi * math.sin(th),
            ])
            wp = rot @ lp + np.array([cx, cy, cz])
            ring.append((float(wp[0]), float(wp[1]), float(wp[2])))
            ruv.append((0.70 + 0.24 * (j / float(n_lon)), 0.12 + 0.76 * v_l))
        rings.append(ring)
        uvs.append(ruv)
    mb.add_tube(3, rings, uvs, _w_root, closed_loop=True, cap_start=True, cap_end=True)


def build_prop_mossy_boulder() -> MeshBuilder:
    mb = MeshBuilder("Forest_MossyBoulder_Mesh", SUBMESH_NAMES)
    _add_craggy_rock(mb, (0.0, 0.22, 0.0), (1.15, 0.72, 0.98), (0.0, 15.0, 0.0), seed=9)
    mb.compute_normals()
    return mb


# ---------------------------------------------------------------------------
# 3. Landmark Meshes: Cascading Waterfall + Pool, Mossy Log Bridge, Sandstone Shrine Ruins
# ---------------------------------------------------------------------------

def build_waterfall_and_pool_mesh() -> MeshBuilder:
    mb = MeshBuilder("Forest_WaterfallCliff_Mesh", SUBMESH_NAMES)

    # Twin-tier sculpted dark mossy basalt cliff outcrops FLANKING and BEHIND the open waterfall face!
    cliff_clusters = [
        ((-32.0, 4.8, 4.2), (4.8, 7.2, 4.4), (8, 18, 4)),
        ((-16.2, 3.8, 3.8), (4.4, 6.2, 4.2), (-6, -24, -4)),
        ((-24.2, 8.8, 8.0), (8.2, 4.0, 4.2), (2, 12, 0)),
        ((-33.5, 1.8, -4.0), (4.4, 4.6, 4.8), (14, 30, -8)),
        ((-14.5, 0.8, -3.5), (3.4, 3.2, 3.6), (-8, -28, 10)),
    ]
    for idx_c, (c_pos, c_rad, c_rot) in enumerate(cliff_clusters):
        _add_craggy_rock(mb, c_pos, c_rad, c_rot, seed=20 + idx_c * 3)

    # Crystal Turquoise Waterfall Plunge Pool & Curving Jungle Stream Surface (`Submesh 4 - Water`, y = WATER_LEVEL)
    w_grid = 28
    pxs = np.linspace(-62.0, -11.0, w_grid + 1)
    pzs = np.linspace(-38.0, 5.0, w_grid + 1)
    wv = np.zeros((w_grid + 1, w_grid + 1), dtype=np.int32)
    for zi in range(w_grid + 1):
        for xi in range(w_grid + 1):
            u_w = 0.04 + 0.42 * (xi / float(w_grid)) * 2.0
            v_w = (zi / float(w_grid)) * 2.0
            wv[zi, xi] = mb.add_vertex((float(pxs[xi]), WATER_LEVEL, float(pzs[zi])), (u_w, v_w), [(0, 1.0)], normal=(0.0, 1.0, 0.0))
    for zi in range(w_grid):
        for xi in range(w_grid):
            mb.add_quad(4, int(wv[zi, xi]), int(wv[zi + 1, xi]), int(wv[zi + 1, xi + 1]), int(wv[zi, xi + 1]))

    # Twin Prominent Open Cascading Waterfall Sheets (`Submesh 4 - Water`, proud above cliff face!)
    cascades = [
        # Main broad right-center cascade dropping from cliff lip (z=7.4) into plunge pool (z=-1.0)
        ((-21.5, 8.6, 7.6), (-20.8, WATER_LEVEL - 0.15, -0.8), 4.8),
        # Upper-left secondary cascade dropping beside rocks
        ((-27.5, 10.6, 7.2), (-26.5, WATER_LEVEL - 0.15, -1.2), 3.2),
    ]
    for top_p, bot_p, width in cascades:
        n_segs = 14
        rings = []
        v_tx = np.array(top_p, dtype=np.float64)
        v_bx = np.array(bot_p, dtype=np.float64)
        horiz = np.array([v_bx[0] - v_tx[0], 0.0, v_bx[2] - v_tx[2]])
        horiz /= max(1e-5, np.linalg.norm(horiz))
        side_v = np.cross(np.array([0.0, 1.0, 0.0]), horiz)
        for i in range(n_segs + 1):
            t = i / float(n_segs)
            mid = v_tx * (1.0 - t) + v_bx * t
            # Ensure water sheet flows proud outside the cliff slope!
            terr_y, _, _ = eval_forest_height(float(mid[0]), float(mid[2]))
            arc_y = (v_tx[1] * ((1.0 - t) ** 0.72)) + (v_bx[1] * (1.0 - (1.0 - t) ** 0.72)) + 1.15 * math.sin(t * math.pi)
            mid[1] = max(arc_y, float(terr_y) + 0.55) if t < 0.88 else v_bx[1] * t + mid[1] * (1.0 - t)
            pL = mid - side_v * (width * 0.5)
            pR = mid + side_v * (width * 0.5)
            v_c = 1.0 - t
            iL = mb.add_vertex((float(pL[0]), float(pL[1]), float(pL[2])), (0.52, v_c), [(0, 1.0)], normal=(float(horiz[0]), 0.35, float(horiz[2])))
            iR = mb.add_vertex((float(pR[0]), float(pR[1]), float(pR[2])), (0.98, v_c), [(0, 1.0)], normal=(float(horiz[0]), 0.35, float(horiz[2])))
            rings.append((iL, iR))
        for i in range(n_segs):
            # Face frontward toward viewer/trail (-Z/horiz direction -> a, d, c, b gives cross facing +horiz)
            pa, pb, pd = np.array(mb.positions[rings[i][0]]), np.array(mb.positions[rings[i + 1][0]]), np.array(mb.positions[rings[i][1]])
            if np.dot(np.cross(pb - pa, pd - pa), horiz) >= 0.0:
                mb.add_quad(4, rings[i][0], rings[i + 1][0], rings[i + 1][1], rings[i][1])
            else:
                mb.add_quad(4, rings[i][0], rings[i][1], rings[i + 1][1], rings[i + 1][0])

        mb.add_ellipsoid(
            4, (float(v_bx[0]), WATER_LEVEL + 0.14, float(v_bx[2])),
            (width * 0.68, 0.38, 1.5), (0.55, 0.05, 0.95, 0.35),
            _w_root, lat_segs=6, lon_segs=10,
        )

    mb.compute_normals()
    return mb


def build_mossy_log_bridge_mesh() -> MeshBuilder:
    """Matching Reference Tile A: Giant fallen mossy trunk spanning gorge with ferns & hanging vines."""
    mb = MeshBuilder("Forest_MossyLogBridge_Mesh", SUBMESH_NAMES)

    sx, sz = BRIDGE_START
    ex, ez = BRIDGE_END
    hy0, _, _ = eval_forest_height(sx, sz)
    hy1, _, _ = eval_forest_height(ex, ez)
    # Elevate bridge gently over water gorge & stream (~2.5m above pool)
    sy = max(float(hy0) - 0.1, WATER_LEVEL + 2.35)
    ey = max(float(hy1) - 0.1, WATER_LEVEL + 2.75)

    n_log = 14
    log_rings, log_uvs, log_pts = [], [], []
    n_ls = 14
    for i in range(n_log + 1):
        t = i / float(n_log)
        px = sx * (1.0 - t) + ex * t
        pz = sz * (1.0 - t) + ez * t
        py = sy * (1.0 - t) + ey * t + 0.42 * math.sin(t * math.pi)
        log_pts.append((px, py, pz))
        rad = 0.85 - 0.14 * t + 0.04 * math.sin(t * math.pi * 3.0)
        tang = np.array([ex - sx, 0.0, ez - sz], dtype=np.float64)
        tang /= max(1e-5, np.linalg.norm(tang))
        side_v = np.cross(np.array([0.0, 1.0, 0.0]), tang)
        up_v = np.array([0.0, 1.0, 0.0])
        ring, ruv = [], []
        for j in range(n_ls):
            ang = 2.0 * math.pi * (j / float(n_ls))
            pt = np.array([px, py, pz]) + side_v * (rad * 1.15 * math.cos(ang)) + up_v * (rad * 0.82 * math.sin(ang))
            ring.append((float(pt[0]), float(pt[1]), float(pt[2])))
            ruv.append((0.35 + 0.60 * (j / float(n_ls)), t * 2.5))
        log_rings.append(ring)
        log_uvs.append(ruv)

    mb.add_tube(1, log_rings, log_uvs, _w_root, closed_loop=True, cap_start=True, cap_end=True)

    # Sprouting jungle ferns along top sides & lush hanging liana vines dangling underneath over stream!
    dx, dz = ex - sx, ez - sz
    bridge_yaw = math.degrees(math.atan2(dx, dz))
    for i in range(2, n_log - 1, 2):
        lp = log_pts[i]
        sgn = -1.0 if (i % 4 == 0) else 1.0
        _add_arched_fern_frond(mb, (lp[0] + sgn * 0.55, lp[1] + 0.35, lp[2]), bridge_yaw + sgn * 80.0, length=1.35, width=0.62)
        _add_hanging_vines(mb, (lp[0], lp[1] - 0.35, lp[2]), width=1.45, drop_len=2.65, yaw_deg=bridge_yaw + 90.0)

    mb.compute_normals()
    return mb


def build_shrine_ruins_mesh() -> MeshBuilder:
    """
    Matching Reference Tile B: Ancient Indian Sandstone Forest Shrine perched atop rocky terrace & stone stairs,
    plus scattered weathered temple pillar ruins flanking the final approach along the trail.
    """
    mb = MeshBuilder("Forest_ShrineRuins_Mesh", SUBMESH_NAMES)
    sx, sy, sz = SHRINE_POS

    # 1. Flanking Craggy Cliff Boulders cradling the Shrine Terrace & Stairway (`Submesh 3 - SandstoneRuins`, moss rock u >= 0.68)
    cliff_rocks = [
        ((sx - 6.8, sy - 0.8, sz - 6.2), (3.4, 2.8, 3.6), (8, 22, -6)),
        ((sx + 6.8, sy - 0.6, sz - 5.8), (3.6, 3.0, 3.8), (-6, -18, 10)),
        ((sx - 8.2, sy + 0.8, sz + 1.5), (4.2, 4.4, 4.6), (12, 35, -14)),
        ((sx + 8.4, sy + 1.0, sz + 1.2), (4.4, 4.6, 4.5), (-10, -30, 12)),
        ((sx - 5.5, sy + 1.4, sz + 6.5), (4.8, 4.2, 4.2), (6, 12, 8)),
        ((sx + 5.8, sy + 1.2, sz + 6.4), (4.6, 4.0, 4.0), (-8, -14, -6)),
    ]
    for idx_c, (cp, cr, crot) in enumerate(cliff_rocks):
        _add_craggy_rock(mb, cp, cr, crot, seed=60 + idx_c * 5)

    # 2. Carved Sandstone Stairway climbing cleanly from Trail (`z = 54.0, y = 5.30`) -> Shrine Plateau (`z = 60.5, y = 6.42`)
    n_steps = 11
    z_bot, z_top = 54.0, 60.2
    y_bot, y_top = 5.20, 6.42
    for si in range(n_steps):
        t0 = si / float(n_steps)
        t1 = (si + 1) / float(n_steps)
        zc = (z_bot * (1.0 - (t0 + t1) * 0.5)) + (z_top * (t0 + t1) * 0.5)
        step_top = y_bot + (y_top - y_bot) * t1
        step_h = step_top - (y_bot - 0.9)
        mb.add_box(3, (sx, step_top - step_h * 0.5, zc), (4.4, step_h, (z_top - z_bot) / n_steps + 0.14), (0.04, 0.04, 0.62, 0.38), _w_root)
    # Stone stair cheek parapets
    for side in (-1.0, 1.0):
        mb.add_box(3, (sx + side * 2.38, 6.05, 57.1), (0.48, 2.2, 6.6), (0.04, 0.04, 0.62, 0.38), _w_root, rot_euler=(-11.0, 0.0, 0.0))

    # 3. Ancient Carved Sandstone Shrine (`Vanavasa Mandir` at `(0, 6.40, 66.0)`)
    # Broad Adhishthana stepped plinth base
    mb.add_box(3, (sx, sy - 0.15, sz), (8.6, 1.4, 8.6), (0.04, 0.04, 0.62, 0.60), _w_root)
    mb.add_box(3, (sx, sy + 0.68, sz), (7.4, 0.45, 7.4), (0.04, 0.42, 0.62, 0.64), _w_root)

    # Garbhagriha inner sanctum walls & side open pillared Mandapa columns
    # Back & flanking carved shrine walls
    mb.add_box(3, (sx, sy + 2.85, sz + 2.45), (5.8, 3.9, 0.72), (0.04, 0.35, 0.62, 0.92), _w_root)
    for side in (-1.0, 1.0):
        mb.add_box(3, (sx + side * 2.55, sy + 2.85, sz + 0.65), (0.72, 3.9, 4.2), (0.04, 0.35, 0.62, 0.92), _w_root)
    # Front Mandapa carved sandstone pillars (4 tall pillars framing shrine entrance!)
    for px_off in (-2.45, -1.10, 1.10, 2.45):
        p_pos_z = sz - 2.45
        mb.add_swept_tube(
            3,
            [(sx + px_off, sy + 0.90, p_pos_z), (sx + px_off, sy + 4.70, p_pos_z)],
            [(0.28, 0.28), (0.24, 0.24)], (0.04, 0.35, 0.62, 0.92), _w_root, n_seg=8,
        )
        # Bracket capital
        mb.add_box(3, (sx + px_off, sy + 4.75, p_pos_z), (0.78, 0.30, 0.78), (0.04, 0.42, 0.62, 0.62), _w_root)

    # Curved tiered Shikhara Spire Tower + Eave Overhangs (`Kapota`) + Amalaka Crown
    shikhara_levels = [
        (sy + 4.95, 6.8, 0.50),
        (sy + 5.45, 5.8, 0.55),
        (sy + 6.00, 5.1, 0.58),
        (sy + 6.58, 4.4, 0.60),
        (sy + 7.18, 3.8, 0.62),
        (sy + 7.80, 3.2, 0.64),
        (sy + 8.44, 2.6, 0.62),
        (sy + 9.06, 2.0, 0.58),
    ]
    for ty, tw, th in shikhara_levels:
        mb.add_box(3, (sx, ty, sz + 0.25), (tw, th, tw), (0.04, 0.38, 0.62, 0.72), _w_root)
    mb.add_box(3, (sx, sy + 5.05, sz - 0.8), (6.4, 0.36, 4.2), (0.04, 0.40, 0.62, 0.68), _w_root)

    # Fluted Amalaka Stone Crown & Kalasha Spire Top (`y ~ sy + 9.4..10.9`)
    mb.add_ellipsoid(3, (sx, sy + 9.65, sz + 0.25), (1.15, 0.48, 1.15), (0.04, 0.40, 0.62, 0.68), _w_root, lat_segs=8, lon_segs=14)
    mb.add_swept_tube(
        3,
        [(sx, sy + 10.05, sz + 0.25), (sx, sy + 10.55, sz + 0.25), (sx, sy + 10.95, sz + 0.25)],
        [(0.32, 0.32), (0.16, 0.16), (0.03, 0.03)],
        (0.04, 0.40, 0.62, 0.68), _w_root, n_seg=10,
    )

    # Weathered ancient ruined sandstone pillars / carved markers along lower trail bends (guiding players!)
    ruin_markers = [
        (-8.2, -31.0, 2.1),
        (-13.2, -17.0, 2.4),
        (13.8, 10.5, 2.2),
        (-8.5, 39.0, 2.8),
        (2.8, 46.5, 2.6),
    ]
    for rx_m, rz_m, r_h in ruin_markers:
        ry_m, _, _ = eval_forest_height(rx_m, rz_m)
        mb.add_swept_tube(
            3,
            [(rx_m, float(ry_m) - 0.3, rz_m), (rx_m, float(ry_m) + r_h, rz_m)],
            [(0.32, 0.32), (0.25, 0.25)], (0.04, 0.08, 0.62, 0.90), _w_root, n_seg=8,
        )
        mb.add_box(3, (rx_m, float(ry_m) + r_h + 0.12, rz_m), (0.76, 0.24, 0.76), (0.04, 0.40, 0.62, 0.64), _w_root)

    mb.compute_normals()
    return mb


# ---------------------------------------------------------------------------
# 4. Dense Scatter Generator (Zero Trail Obstruction, Rich Verges & Ridges)
# ---------------------------------------------------------------------------

def generate_scatter_instances() -> Tuple[List[Dict], List[Dict]]:
    """
    Generate dense deterministic tree & foreground rock/fern placement lists.
    Prefab Type Indices:
      Trees (list 0): 0 = BanyanGiant, 1 = SalCanopy, 2 = MossyJungle, 3 = TreeFern
      Props (list 1): 0 = FernCluster, 1 = MossyBoulder
    """
    rng = np.random.default_rng(777)
    trees: List[Dict] = []
    props: List[Dict] = []

    # Candidate dense jittered grid over [-70..+70] -> dense forest canopy!
    grid_pts = []
    step = 4.6
    for gx in np.arange(-70.0, 71.0, step):
        for gz in np.arange(-70.0, 71.0, step):
            px = float(gx + rng.uniform(-1.9, 1.9))
            pz = float(gz + rng.uniform(-1.9, 1.9))
            grid_pts.append((px, pz))

    placed_xy: List[Tuple[float, float]] = []

    # Keep ALL placed trees strictly inside the sculpted [-72..+72] terrain mesh so zero trees float!
    for px, pz in grid_pts:
        if abs(px) > 72.0 or abs(pz) > 72.0:
            continue
        # Clamp inside outer distant hills
        hy, d_trail, d_water = eval_forest_height(px, pz)
        hy_f = float(hy)
        dt_f = float(d_trail)
        dw_f = float(d_water)

        # Strict exclusions: keep walkable trail clear (dt > 3.6m), keep pool/stream bed clear (hy > WATER_LEVEL + 0.35),
        # keep Shrine terrace & stairway clear, keep Log Bridge clear, and keep spawn glade open!
        if dt_f < 3.55:
            continue
        if hy_f < WATER_LEVEL + 0.40:
            continue
        # Shrine terrace & steps clearing
        if abs(px - SHRINE_POS[0]) < 9.8 and (SHRINE_POS[2] - 14.5) <= pz <= (SHRINE_POS[2] + 9.0):
            continue
        # Waterfall cascade wall & pool immediate splash
        if -30.5 <= px <= -16.5 and -2.5 <= pz <= 10.5 and hy_f < 10.0:
            continue
        # Spawn glade immediate radius
        if math.hypot(px - 0.0, pz + 60.0) < 5.5:
            continue
        # Bridge corridor exclusion
        bx0, bz0 = BRIDGE_START
        bx1, bz1 = BRIDGE_END
        t_proj = max(0.0, min(1.0, ((px - bx0) * (bx1 - bx0) + (pz - bz0) * (bz1 - bz0)) / ((bx1 - bx0) ** 2 + (bz1 - bz0) ** 2)))
        d_bridge = math.hypot(px - (bx0 + t_proj * (bx1 - bx0)), pz - (bz0 + t_proj * (bz1 - bz0)))
        if d_bridge < 2.8:
            continue

        # Minimum trunk spacing so crowns interlock heroically without Z-fighting trunks
        too_close = False
        for ox, oz in placed_xy:
            if (px - ox) ** 2 + (pz - oz) ** 2 < (3.4 ** 2):
                too_close = True
                break
        if too_close:
            continue

        placed_xy.append((px, pz))

        # Choose botanical mix by zone!
        if dw_f < 13.0 or (-36.0 <= px <= -8.0 and -22.0 <= pz <= 14.0):
            # Lush moisture-loving Tree Ferns + Mossy Jungle trees near waterfall & pool
            p_type = int(rng.choice([3, 3, 2, 1, 0]))
            scale = float(rng.uniform(0.88, 1.25))
        elif dt_f < 7.0:
            # Framing trailhead & trail verges: picturesque Banyans, Mossy leaning trees, Tree Ferns
            p_type = int(rng.choice([0, 1, 2, 2, 3]))
            scale = float(rng.uniform(0.85, 1.18))
        else:
            # Deep hillside forest ocean: towering Sal & Giant Banyan canopy
            p_type = int(rng.choice([0, 1, 1, 1, 2]))
            scale = float(rng.uniform(0.92, 1.38))

        trees.append({
            "type": p_type,
            "pos": [px, hy_f, pz],
            "yaw": float(rng.uniform(0.0, 360.0)),
            "scale": [scale, scale * float(rng.uniform(0.92, 1.14)), scale],
        })

        # Add lush fern undergrowth & occasional mossy boulder near trail verges & tree bases
        if dt_f < 11.0 or dw_f < 14.0:
            if rng.random() < 0.72:
                fx = px + float(rng.uniform(-1.6, 1.6))
                fz = pz + float(rng.uniform(-1.6, 1.6))
                fy, fdt, _ = eval_forest_height(fx, fz)
                if float(fdt) >= 2.55 and float(fy) > WATER_LEVEL + 0.15:
                    fsc = float(rng.uniform(0.85, 1.40))
                    props.append({
                        "type": 0,
                        "pos": [fx, float(fy), fz],
                        "yaw": float(rng.uniform(0.0, 360.0)),
                        "scale": [fsc, fsc, fsc],
                    })

    # Add dedicated trail-edge & waterfall-pool boulders + ferns (matches Tile B & Tile C closely!)
    for i in range(56):
        s_idx = int((i / 56.0) * (len(TRAIL_SAMPLES) - 6)) + 3
        pt = TRAIL_SAMPLES[s_idx]
        nxt = TRAIL_SAMPLES[min(len(TRAIL_SAMPLES) - 1, s_idx + 1)]
        tang = np.array([nxt[0] - pt[0], nxt[2] - pt[2]])
        tang /= max(1e-5, np.linalg.norm(tang))
        perp = np.array([-tang[1], tang[0]])
        sgn = 1.0 if (i % 2 == 0) else -1.0
        off = float(rng.uniform(2.65, 4.10)) * sgn
        rx = float(pt[0] + perp[0] * off)
        rz = float(pt[2] + perp[1] * off)
        ry, _, _ = eval_forest_height(rx, rz)
        if abs(rx) < 8.0 and rz > 52.0:
            continue
        p_kind = 1 if (i % 3 == 0) else 0
        sc = float(rng.uniform(0.70, 1.35)) if p_kind == 1 else float(rng.uniform(0.90, 1.45))
        props.append({
            "type": p_kind,
            "pos": [rx, float(ry) - 0.12, rz],
            "yaw": float(rng.uniform(0.0, 360.0)),
            "scale": [sc, sc * float(rng.uniform(0.82, 1.15)), sc],
        })

    # Mossy river boulders sitting in/around the Waterfall Turquoise Pool (`Tile C`)
    pool_boulders = [
        (-19.5, -5.8, 1.45), (-25.8, -6.5, 1.65), (-21.2, -1.2, 1.20),
        (-28.4, -2.2, 1.55), (-16.8, -3.5, 1.35), (-26.0, -10.5, 1.30),
        (-31.0, -7.8, 1.60), (-34.5, -13.0, 1.45),
    ]
    for bx, bz, bsc in pool_boulders:
        by, _, _ = eval_forest_height(bx, bz)
        props.append({
            "type": 1,
            "pos": [bx, max(float(by) + 0.15, WATER_LEVEL - 0.15), bz],
            "yaw": float(rng.uniform(0.0, 360.0)),
            "scale": [bsc * 1.2, bsc * 0.9, bsc * 1.1],
        })

    return trees, props


# ---------------------------------------------------------------------------
# 5. Alpha-Cutout + Atmospheric Mist Forest Software Renderer for Previews
# ---------------------------------------------------------------------------

def render_forest_preview(
    out_path: str,
    batches: List[Tuple[MeshBuilder, np.ndarray, List[np.ndarray]]],
    cam_pos: Tuple[float, float, float],
    look_at: Tuple[float, float, float],
    width: int = 840,
    height: int = 580,
    fov_deg: float = 48.0,
) -> None:
    """Custom RGBA alpha-cutout + golden morning atmospheric mist Z-buffered rasterizer."""
    # Sky gradient matching golden misty forest sunrise (`Tile D`)
    color_buf = np.zeros((height, width, 3), dtype=np.float32)
    t_y = np.linspace(0.0, 1.0, height, dtype=np.float32)[:, None]
    sky_top = np.array([158.0, 198.0, 224.0], dtype=np.float32)
    sky_hor = np.array([236.0, 238.0, 218.0], dtype=np.float32)
    color_buf[:, :, :] = sky_top[None, None, :] * (1.0 - t_y[:, :, None]) + sky_hor[None, None, :] * t_y[:, :, None]
    z_buf = np.full((height, width), 1e9, dtype=np.float32)

    cam = np.array(cam_pos, dtype=np.float64)
    tgt = np.array(look_at, dtype=np.float64)
    fwd = tgt - cam
    fwd /= max(1e-6, np.linalg.norm(fwd))
    right = np.cross(np.array([0.0, 1.0, 0.0]), fwd)
    right /= max(1e-6, np.linalg.norm(right))
    up = np.cross(fwd, right)

    fy = 0.5 * height / math.tan(math.radians(fov_deg * 0.5))
    cx_p = width * 0.5
    cy_p = height * 0.5

    light_dir = np.array([-0.45, 0.78, 0.42], dtype=np.float64)
    light_dir /= np.linalg.norm(light_dir)
    fog_col = np.array([214.0, 226.0, 206.0], dtype=np.float32)

    for mb, world_pts, tex_imgs in batches:
        # Project all vertices cleanly
        rel = world_pts - cam[None, :]
        cz = rel @ fwd
        cx_v = rel @ right
        cy_v = rel @ up
        sx = cx_p + (cx_v / np.maximum(0.25, cz)) * fy
        sy = cy_p - (cy_v / np.maximum(0.25, cz)) * fy

        uvs = np.array(mb.uvs, dtype=np.float64)

        for sm_idx, tris in enumerate(mb.submeshes):
            if not tris:
                continue
            tex = tex_imgs[sm_idx]
            th, tw = tex.shape[0], tex.shape[1]
            is_foliage = (sm_idx == 2)
            is_water = (sm_idx == 4)

            arr_t = np.array(tris, dtype=np.int32).reshape(-1, 3)
            z0 = cz[arr_t[:, 0]]
            z1 = cz[arr_t[:, 1]]
            z2 = cz[arr_t[:, 2]]
            vis = (z0 > 0.35) & (z1 > 0.35) & (z2 > 0.35)
            arr_t = arr_t[vis]
            if len(arr_t) == 0:
                continue

            # Painterly far-to-near only needed for water; opaque/cutout uses Z-buffer
            for i0, i1, i2 in arr_t:
                x0, y0, z0_s = sx[i0], sy[i0], cz[i0]
                x1, y1, z1_s = sx[i1], sy[i1], cz[i1]
                x2, y2, z2_s = sx[i2], sy[i2], cz[i2]

                min_x = max(0, int(math.floor(min(x0, x1, x2))))
                max_x = min(width - 1, int(math.ceil(max(x0, x1, x2))))
                min_y = max(0, int(math.floor(min(y0, y1, y2))))
                max_y = min(height - 1, int(math.ceil(max(y0, y1, y2))))
                if min_x > max_x or min_y > max_y:
                    continue

                area = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0)
                if abs(area) < 0.08:
                    continue
                if area < 0.0 and not is_foliage:
                    # Backface cull non-double-sided meshes
                    continue

                p0, p1, p2 = world_pts[i0], world_pts[i1], world_pts[i2]
                fn = np.cross(p1 - p0, p2 - p0)
                fn_len = np.linalg.norm(fn)
                if fn_len < 1e-8:
                    continue
                fn /= fn_len
                if is_foliage and np.dot(fn, cam - p0) < 0:
                    fn = -fn

                ndotl = max(0.0, float(np.dot(fn, light_dir)))
                hemi = 0.48 + 0.52 * max(0.0, float(fn[1]))
                shade = (0.64 + 0.44 * ndotl) if is_foliage else (0.38 * hemi + 0.72 * ndotl)

                px_g, py_g = np.meshgrid(np.arange(min_x, max_x + 1), np.arange(min_y, max_y + 1))
                w0 = ((x1 - px_g) * (y2 - py_g) - (x2 - px_g) * (y1 - py_g)) / area
                w1 = ((x2 - px_g) * (y0 - py_g) - (x0 - px_g) * (y2 - py_g)) / area
                w2 = 1.0 - w0 - w1
                if area < 0.0:
                    w0, w1, w2 = -w0, -w1, -w2
                    # Wait above formula divides by signed area, so w0>=0 is already inside regardless of sign!
                mask = (w0 >= -1e-4) & (w1 >= -1e-4) & (w2 >= -1e-4)
                if not np.any(mask):
                    continue

                zs = w0[mask] * z0_s + w1[mask] * z1_s + w2[mask] * z2_s
                ys_m = py_g[mask]
                xs_m = px_g[mask]

                zb_old = z_buf[ys_m, xs_m]
                z_pass = zs < zb_old
                if not np.any(z_pass):
                    continue

                uu = np.mod(w0[mask][z_pass] * uvs[i0, 0] + w1[mask][z_pass] * uvs[i1, 0] + w2[mask][z_pass] * uvs[i2, 0], 1.0)
                vv = np.mod(w0[mask][z_pass] * uvs[i0, 1] + w1[mask][z_pass] * uvs[i1, 1] + w2[mask][z_pass] * uvs[i2, 1], 1.0)
                tx = np.clip((uu * (tw - 1)).astype(np.int32), 0, tw - 1)
                ty = np.clip(((1.0 - vv) * (th - 1)).astype(np.int32), 0, th - 1)
                sampled = tex[ty, tx].astype(np.float32)

                if is_foliage:
                    a_pass = sampled[:, 3] >= 105.0
                    if not np.any(a_pass):
                        continue
                    xs_f = xs_m[z_pass][a_pass]
                    ys_f = ys_m[z_pass][a_pass]
                    zs_f = zs[z_pass][a_pass]
                    rgb_f = sampled[a_pass, :3] * shade
                else:
                    xs_f = xs_m[z_pass]
                    ys_f = ys_m[z_pass]
                    zs_f = zs[z_pass]
                    rgb_f = sampled[:, :3] * (0.95 if is_water else shade)

                # Atmospheric warm misty valley depth blend
                fog_f = np.clip((zs_f - 32.0) / 115.0, 0.0, 0.72)[:, None]
                final_c = rgb_f * (1.0 - fog_f) + fog_col[None, :] * fog_f

                z_buf[ys_f, xs_f] = zs_f
                color_buf[ys_f, xs_f] = np.clip(final_c, 0, 255)

    Image.fromarray(color_buf.astype(np.uint8), "RGB").save(out_path)


def _transform_mesh_pts(mb: MeshBuilder, pos: List[float], yaw_deg: float, scale: List[float]) -> np.ndarray:
    pts = np.array(mb.positions, dtype=np.float64)
    pts[:, 0] *= scale[0]
    pts[:, 1] *= scale[1]
    pts[:, 2] *= scale[2]
    ry = math.radians(yaw_deg)
    ca, sa = math.cos(ry), math.sin(ry)
    # Unity LH rotation around +Y: x' = x*ca + z*sa, z' = -x*sa + z*ca
    nx = pts[:, 0] * ca + pts[:, 2] * sa + pos[0]
    ny = pts[:, 1] + pos[1]
    nz = -pts[:, 0] * sa + pts[:, 2] * ca + pos[2]
    return np.column_stack([nx, ny, nz])


# ---------------------------------------------------------------------------
# 6. Binary Pack Export (`FORS3D01`) & Main
# ---------------------------------------------------------------------------

def write_forest_binary(
    out_path: str,
    meshes: List[MeshBuilder],
    root_bone: List[Dict],
    trees: List[Dict],
    props: List[Dict],
    waypoints: np.ndarray,
) -> None:
    buf = bytearray()
    buf.extend(b"FORS3D01")
    buf.extend(struct.pack("<III", len(meshes), len(trees), len(props)))

    for mb in meshes:
        _write_mesh_bin(buf, mb, root_bone)

    for tr in trees:
        buf.extend(struct.pack("<H", tr["type"]))
        buf.extend(struct.pack("<3f", *tr["pos"]))
        buf.extend(struct.pack("<f", tr["yaw"]))
        buf.extend(struct.pack("<3f", *tr["scale"]))

    for pr in props:
        buf.extend(struct.pack("<H", pr["type"]))
        buf.extend(struct.pack("<3f", *pr["pos"]))
        buf.extend(struct.pack("<f", pr["yaw"]))
        buf.extend(struct.pack("<3f", *pr["scale"]))

    buf.extend(struct.pack("<H", len(waypoints)))
    for wp in waypoints:
        buf.extend(struct.pack("<3f", float(wp[0]), float(wp[1]), float(wp[2])))

    with open(out_path, "wb") as f:
        f.write(buf)


def main() -> None:
    os.makedirs(DATA_DIR, exist_ok=True)
    os.makedirs(EXPORT_DIR, exist_ok=True)
    os.makedirs(PREVIEW_DIR, exist_ok=True)

    root_bone = [{
        "name": "Root",
        "parent": -1,
        "localPos": [0, 0, 0],
        "localRot": [0, 0, 0, 1],
        "worldPos": [0, 0, 0],
        "invBindPose": [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1],
    }]

    terrain_mb = build_terrain_mesh()
    waterfall_mb = build_waterfall_and_pool_mesh()
    bridge_mb = build_mossy_log_bridge_mesh()
    shrine_mb = build_shrine_ruins_mesh()

    banyan_mb = build_tree_banyan_giant()
    sal_mb = build_tree_sal_canopy()
    mossy_mb = build_tree_mossy_jungle()
    fern_tree_mb = build_tree_fern()

    fern_prop_mb = build_prop_fern_cluster()
    boulder_mb = build_prop_mossy_boulder()

    all_meshes = [
        terrain_mb, waterfall_mb, bridge_mb, shrine_mb,
        banyan_mb, sal_mb, mossy_mb, fern_tree_mb,
        fern_prop_mb, boulder_mb,
    ]
    for mb in all_meshes:
        validate_mesh(mb, root_bone)

    trees, props = generate_scatter_instances()
    print(f"Generated dense forest layout: {len(trees)} trees, {len(props)} rocks/ferns, {len(WALKABLE_WAYPOINTS)} trail waypoints")

    bytes_path = os.path.join(DATA_DIR, "Forest3DData.bytes")
    write_forest_binary(bytes_path, all_meshes, root_bone, trees, props, WALKABLE_WAYPOINTS)
    print(f"Saved Unity Forest 3D data -> {bytes_path} ({os.path.getsize(bytes_path) / 1024:.1f} KB)")

    tex_files = [
        os.path.join(TEX_DIR, "Forest_TerrainAlbedo.png"),
        os.path.join(TEX_DIR, "Forest_BarkMoss.png"),
        os.path.join(TEX_DIR, "Forest_FoliageAtlas.png"),
        os.path.join(TEX_DIR, "Forest_SandstoneRuins.png"),
        os.path.join(TEX_DIR, "Forest_WaterfallWater.png"),
    ]
    # Export key static assets + hero tree prefabs cleanly to 3DExports/Forest
    export_glb(os.path.join(EXPORT_DIR, "ForestTerrain.glb"), terrain_mb, root_bone, tex_files, [0.0]*5, [0.85, 0.88, 0.72, 0.78, 0.15])
    export_glb(os.path.join(EXPORT_DIR, "ForestShrineRuins.glb"), shrine_mb, root_bone, tex_files, [0.0]*5, [0.85, 0.88, 0.72, 0.78, 0.15])
    export_glb(os.path.join(EXPORT_DIR, "ForestTreeBanyan.glb"), banyan_mb, root_bone, tex_files, [0.0]*5, [0.85, 0.88, 0.72, 0.78, 0.15])
    print("Exported portable GLB previews ->", EXPORT_DIR)

    # Render Multi-Angle Verification Previews
    tex_imgs = [np.array(Image.open(p).convert("RGBA")) for p in tex_files]
    tree_mbs = [banyan_mb, sal_mb, mossy_mb, fern_tree_mb]
    prop_mbs = [fern_prop_mb, boulder_mb]

    full_batches: List[Tuple[MeshBuilder, np.ndarray, List[np.ndarray]]] = [
        (terrain_mb, np.array(terrain_mb.positions, dtype=np.float64), tex_imgs),
        (waterfall_mb, np.array(waterfall_mb.positions, dtype=np.float64), tex_imgs),
        (bridge_mb, np.array(bridge_mb.positions, dtype=np.float64), tex_imgs),
        (shrine_mb, np.array(shrine_mb.positions, dtype=np.float64), tex_imgs),
    ]
    for tr in trees:
        tmb = tree_mbs[tr["type"]]
        full_batches.append((tmb, _transform_mesh_pts(tmb, tr["pos"], tr["yaw"], tr["scale"]), tex_imgs))
    for pr in props:
        pmb = prop_mbs[pr["type"]]
        full_batches.append((pmb, _transform_mesh_pts(pmb, pr["pos"], pr["yaw"], pr["scale"]), tex_imgs))

    # 1. Aerial overview showing dense jungle canopy + clear winding earth trail
    render_forest_preview(
        os.path.join(PREVIEW_DIR, "forest_01_aerial_overview.png"),
        full_batches, cam_pos=(36.0, 48.0, -74.0), look_at=(-4.0, 2.0, 12.0), fov_deg=50.0,
    )
    # 2. Player trail-eye view from south trailhead walking up the dirt path into dense jungle
    render_forest_preview(
        os.path.join(PREVIEW_DIR, "forest_02_trail_entrance.png"),
        full_batches, cam_pos=(-1.0, 2.6, -54.0), look_at=(-8.5, 2.2, -26.0), fov_deg=52.0,
    )
    # 3. Cascading twin-tier waterfall, turquoise pool, tree ferns & mossy log bridge (Tile A & Tile C)
    render_forest_preview(
        os.path.join(PREVIEW_DIR, "forest_03_waterfall_bridge.png"),
        full_batches, cam_pos=(-6.5, 4.5, -18.0), look_at=(-24.0, 3.0, 1.5), fov_deg=52.0,
    )
    # 4. Winding trail up stone stairs to Ancient Sandstone Shikhara Shrine (Tile B)
    render_forest_preview(
        os.path.join(PREVIEW_DIR, "forest_04_trail_shrine.png"),
        full_batches, cam_pos=(-4.5, 5.2, 41.5), look_at=(0.0, 8.8, 65.5), fov_deg=50.0,
    )
    print("Rendered Forest verification previews ->", PREVIEW_DIR)


if __name__ == "__main__":
    main()
