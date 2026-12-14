#!/usr/bin/env python3
"""
Procedural 3D Architecture, Colonnade, Swayamvara Mandap, Sculpted Pinaka Bow, and Colliders
for the Mithila Palace (Chapter 3 - The Bow of Mithila).

Submeshes (Materials):
  0: Mithila_IvoryMarble      (White marble walls, chhatri towers, dais marble)
  1: Mithila_CheckeredFloor   (Polished diagonal diamond checkered interior floor)
  2: Mithila_SandstoneCarved  (Fluted columns, cusped scalloped arches, capitals)
  3: Mithila_TerracottaTrim   (Terracotta wainscoting, plinth bases, cornices, mandap borders)
  4: Mithila_EmeraldTrim      (Ribbed white/emerald domes & eave bands)
  5: Mithila_GoldBrass        (Kalash spires, hanging lanterns, Pinaka bow brass/gold)
  6: Mithila_JaliSaffron      (u<0.5: Perforated Jali screens | u>=0.5: Saffron temple flags)

Outputs:
  1. Assets/Art/Environment/MithilaPalace/Data/MithilaPalace3DData.bytes
  2. 3DExports/MithilaPalace/MithilaPalace.glb
  3. Tools/previews/mithila_*.png
"""

import math
import os
import struct
from typing import Dict, List, Tuple
import numpy as np
from PIL import Image

from generate_rama_3d import (
    MeshBuilder,
    render_preview,
    export_glb,
    _write_str,
    _write_mesh_bin,
)

ROOT_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TEX_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Environment", "MithilaPalace", "Textures")
DATA_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Environment", "MithilaPalace", "Data")
EXPORT_DIR = os.path.join(ROOT_DIR, "3DExports", "MithilaPalace")
PREVIEW_DIR = os.path.join(ROOT_DIR, "Tools", "previews")

MAT_NAMES = [
    "Mithila_IvoryMarble",
    "Mithila_CheckeredFloor",
    "Mithila_SandstoneCarved",
    "Mithila_TerracottaTrim",
    "Mithila_EmeraldTrim",
    "Mithila_GoldBrass",
    "Mithila_JaliSaffron",
]

W_ROOT = lambda *_: [(0, 1.0)]


def add_solid_box(
    mb: MeshBuilder,
    submesh: int,
    x0: float, x1: float,
    y0: float, y1: float,
    z0: float, z1: float,
    uv_scale: float = 0.25,
    uv_box: Tuple[float, float, float, float] = None,
    colliders: List[Tuple[str, Tuple[float, float, float], Tuple[float, float, float]]] = None,
    col_name: str = None,
) -> None:
    cx, cy, cz = (x0 + x1) * 0.5, (y0 + y1) * 0.5, (z0 + z1) * 0.5
    sx, sy, sz = abs(x1 - x0), abs(y1 - y0), abs(z1 - z0)
    if sx < 1e-4 or sy < 1e-4 or sz < 1e-4:
        return

    if uv_box is not None:
        mb.add_box(submesh, (cx, cy, cz), (sx, sy, sz), uv_box, W_ROOT)
    else:
        hx, hy, hz = sx * 0.5, sy * 0.5, sz * 0.5
        faces = [
            ((cx - hx, cy - hy, cz + hz), (cx - hx, cy + hy, cz + hz), (cx + hx, cy + hy, cz + hz), (cx + hx, cy - hy, cz + hz), (0, 0, 1), sx, sy),
            ((cx + hx, cy - hy, cz - hz), (cx + hx, cy + hy, cz - hz), (cx - hx, cy + hy, cz - hz), (cx - hx, cy - hy, cz - hz), (0, 0, -1), sx, sy),
            ((cx + hx, cy - hy, cz + hz), (cx + hx, cy + hy, cz + hz), (cx + hx, cy + hy, cz - hz), (cx + hx, cy - hy, cz - hz), (1, 0, 0), sz, sy),
            ((cx - hx, cy - hy, cz - hz), (cx - hx, cy + hy, cz - hz), (cx - hx, cy + hy, cz + hz), (cx - hx, cy - hy, cz + hz), (-1, 0, 0), sz, sy),
            ((cx - hx, cy + hy, cz + hz), (cx - hx, cy + hy, cz - hz), (cx + hx, cy + hy, cz - hz), (cx + hx, cy + hy, cz + hz), (0, 1, 0), sx, sz),
            ((cx - hx, cy - hy, cz - hz), (cx - hx, cy - hy, cz + hz), (cx + hx, cy - hy, cz + hz), (cx + hx, cy - hy, cz - hz), (0, -1, 0), sx, sz),
        ]
        for p0, p1, p2, p3, fn, uw, vh in faces:
            idxs = [
                mb.add_vertex(p0, (0.0, 0.0), [(0, 1.0)], fn),
                mb.add_vertex(p1, (0.0, vh * uv_scale), [(0, 1.0)], fn),
                mb.add_vertex(p2, (uw * uv_scale, vh * uv_scale), [(0, 1.0)], fn),
                mb.add_vertex(p3, (uw * uv_scale, 0.0), [(0, 1.0)], fn),
            ]
            mb.add_quad(submesh, *idxs)

    if colliders is not None and col_name:
        colliders.append((col_name, (cx, cy, cz), (sx, sy, sz)))


def add_cylinder_pillar(
    mb: MeshBuilder,
    submesh: int,
    cx: float, cz: float,
    y0: float, y1: float,
    r_bot: float, r_top: float,
    n_seg: int = 12,
    flute_depth: float = 0.0,
    cap_start: bool = True,
    cap_end: bool = True,
) -> None:
    rings, uvs = [], []
    n_rings = 4
    for r in range(n_rings + 1):
        t = r / float(n_rings)
        y = y0 + (y1 - y0) * t
        rad_base = r_bot + (r_top - r_bot) * t
        ring, uv_row = [], []
        for s in range(n_seg):
            ang = 2.0 * math.pi * (s / float(n_seg))
            flute = flute_depth * math.cos(ang * (n_seg * 0.5)) if (0.12 < t < 0.88 and flute_depth > 0.0) else 0.0
            rad = rad_base - flute
            ring.append((cx + math.cos(ang) * rad, y, cz + math.sin(ang) * rad))
            uv_row.append((s / float(n_seg), t * 2.0))
        rings.append(ring)
        uvs.append(uv_row)
    mb.add_tube(submesh, rings, uvs, W_ROOT, closed_loop=True, cap_start=cap_start, cap_end=cap_end)


def add_carved_column(
    mb: MeshBuilder,
    cx: float, cz: float,
    y_floor: float, y_top: float,
    shaft_r: float = 0.28,
    plinth_h: float = 0.48,
    colliders: List[Tuple[str, Tuple[float, float, float], Tuple[float, float, float]]] = None,
    col_name: str = None,
) -> None:
    """Reference-accurate square terracotta-trimmed plinth + fluted sandstone shaft + tiered lotus capital."""
    # Terracotta base step & ivory plinth block (no coplanar top faces)
    add_solid_box(mb, 3, cx - shaft_r * 1.65, cx + shaft_r * 1.65, y_floor - 0.02, y_floor + 0.14, cz - shaft_r * 1.65, cz + shaft_r * 1.65, 0.4)
    add_solid_box(mb, 0, cx - shaft_r * 1.45, cx + shaft_r * 1.45, y_floor + 0.14, y_floor + plinth_h - 0.08, cz - shaft_r * 1.45, cz + shaft_r * 1.45, 0.4)
    add_solid_box(mb, 3, cx - shaft_r * 1.52, cx + shaft_r * 1.52, y_floor + plinth_h - 0.08, y_floor + plinth_h, cz - shaft_r * 1.52, cz + shaft_r * 1.52, 0.4)

    # Fluted column shaft (uncapped sandwiched ends -> zero coplanar caps)
    shaft_y0 = y_floor + plinth_h
    shaft_y1 = y_top - 0.65
    add_cylinder_pillar(mb, 2, cx, cz, shaft_y0, shaft_y1, shaft_r, shaft_r * 0.86, n_seg=12, flute_depth=0.018, cap_start=False, cap_end=False)

    # Ornate flared capital + terracotta collar
    add_cylinder_pillar(mb, 3, cx, cz, shaft_y1, shaft_y1 + 0.22, shaft_r * 0.90, shaft_r * 1.32, n_seg=12, cap_start=False, cap_end=False)
    add_solid_box(mb, 2, cx - shaft_r * 1.48, cx + shaft_r * 1.48, shaft_y1 + 0.22, y_top, cz - shaft_r * 1.48, cz + shaft_r * 1.48, 0.4)

    if colliders is not None and col_name:
        colliders.append((col_name, (cx, (y_floor + y_top) * 0.5, cz), (shaft_r * 3.1, y_top - y_floor, shaft_r * 3.1)))


def add_cusped_arch_span(
    mb: MeshBuilder,
    center: Tuple[float, float, float],
    span_w: float,
    arch_h: float,
    thickness: float,
    along_x: bool = True,
) -> None:
    """Build a multi-foil scalloped Maithil-Rajput arch spandrel filling top beam [0..arch_h] cleanly."""
    cx, y_base, cz = center
    y_top = y_base + arch_h
    n_seg = 18
    half_w = span_w * 0.5
    ht = thickness * 0.5

    for i in range(n_seg):
        u0 = i / float(n_seg)
        u1 = (i + 1) / float(n_seg)
        # Arch curve (from -half_w to +half_w) with 7 scalloped cusp lobes!
        a0 = math.pi * (1.0 - u0)
        a1 = math.pi * (1.0 - u1)
        x0_off = math.cos(a0) * half_w
        x1_off = math.cos(a1) * half_w
        cusp0 = abs(math.sin(u0 * math.pi * 7.0)) * (arch_h * 0.085)
        cusp1 = abs(math.sin(u1 * math.pi * 7.0)) * (arch_h * 0.085)
        h0 = math.sin(a0) * (arch_h * 0.78) + cusp0
        h1 = math.sin(a1) * (arch_h * 0.78) + cusp1

        ya0 = min(y_top - 0.12, y_base + h0)
        ya1 = min(y_top - 0.12, y_base + h1)

        if along_x:
            p00 = (cx + x0_off, ya0, cz - ht)
            p01 = (cx + x0_off, ya0, cz + ht)
            p10 = (cx + x1_off, ya1, cz - ht)
            p11 = (cx + x1_off, ya1, cz + ht)
            t00 = (cx + x0_off, y_top, cz - ht)
            t01 = (cx + x0_off, y_top, cz + ht)
            t10 = (cx + x1_off, y_top, cz - ht)
            t11 = (cx + x1_off, y_top, cz + ht)
        else:
            p00 = (cx - ht, ya0, cz + x0_off)
            p01 = (cx + ht, ya0, cz + x0_off)
            p10 = (cx - ht, ya1, cz + x1_off)
            p11 = (cx + ht, ya1, cz + x1_off)
            t00 = (cx - ht, y_top, cz + x0_off)
            t01 = (cx + ht, y_top, cz + x0_off)
            t10 = (cx - ht, y_top, cz + x1_off)
            t11 = (cx + ht, y_top, cz + x1_off)

        # Front & Back spandrel faces + underside arch soffit
        for quad_pts in [
            (p00, t00, t10, p10),
            (p11, t11, t01, p01),
            (p01, p00, p10, p11),
        ]:
            idxs = [mb.add_vertex(pt, (u0, 0.5), [(0, 1.0)]) for pt in quad_pts]
            mb.add_quad(2, *idxs)

        # Terracotta inner rim trim beneath each cusp
        rim_pts = (
            (p00[0], ya0 - 0.07, p00[2]),
            p00,
            p10,
            (p10[0], ya1 - 0.07, p10[2]),
        )
        idxs = [mb.add_vertex(pt, (u0, 0.2), [(0, 1.0)]) for pt in rim_pts]
        mb.add_quad(3, *idxs)


def add_ribbed_dome(
    mb: MeshBuilder,
    center: Tuple[float, float, float],
    radius: float,
    height: float,
    submesh_dome: int = 4,
    with_kalash: bool = True,
) -> None:
    """Ribbed Janaki-Mandir style chhatri dome with emerald/white ribs + golden Kalash spire."""
    cx, cy, cz = center
    lat_n, lon_n = 10, 16
    rings, uvs = [], []
    for i in range(lat_n + 1):
        v = i / float(lat_n)
        ang = v * math.pi * 0.52
        y = cy + math.sin(ang) * height
        r_lat = math.cos(ang) * radius * (1.0 + 0.08 * math.sin(v * math.pi))
        ring, uv_row = [], []
        for j in range(lon_n):
            theta = 2.0 * math.pi * (j / float(lon_n))
            rib = 1.0 + 0.035 * math.cos(theta * 8.0) * math.sin(v * math.pi)
            rx = cx + math.cos(theta) * r_lat * rib
            rz = cz + math.sin(theta) * r_lat * rib
            ring.append((rx, y, rz))
            uv_row.append((j / float(lon_n), v))
        rings.append(ring)
        uvs.append(uv_row)
    mb.add_tube(submesh_dome, rings, uvs, W_ROOT, closed_loop=True, cap_start=True, cap_end=True)

    # White marble drum ring under dome
    add_cylinder_pillar(mb, 0, cx, cz, cy - 0.28, cy + 0.05, radius * 0.96, radius * 0.98, n_seg=12)

    if with_kalash:
        top_y = cy + height
        add_cylinder_pillar(mb, 5, cx, cz, top_y - 0.05, top_y + radius * 0.48, radius * 0.16, radius * 0.03, n_seg=10)
        mb.add_ellipsoid(5, (cx, top_y + radius * 0.16, cz), (radius * 0.16, radius * 0.14, radius * 0.16),
                         (0.1, 0.1, 0.9, 0.9), W_ROOT, lat_segs=6, lon_segs=10)


def add_chhatri_kiosk(
    mb: MeshBuilder,
    center: Tuple[float, float, float],
    size: float,
    kiosk_h: float,
    dome_h: float,
    with_flag: bool = True,
) -> None:
    cx, cy, cz = center
    hs = size * 0.5
    # Base plinth
    add_solid_box(mb, 0, cx - hs, cx + hs, cy, cy + 0.35, cz - hs, cz + hs, 0.35)
    add_solid_box(mb, 3, cx - hs * 1.06, cx + hs * 1.06, cy + 0.35, cy + 0.50, cz - hs * 1.06, cz + hs * 1.06, 0.35)

    # 4 corner kiosk pillars (uncapped sandwiched ends -> zero coplanar caps)
    p_off = hs * 0.78
    for sx in (-1, 1):
        for sz in (-1, 1):
            add_cylinder_pillar(mb, 0, cx + sx * p_off, cz + sz * p_off, cy + 0.50, cy + kiosk_h, 0.14, 0.12, n_seg=8, cap_start=False, cap_end=False)

    # Eave cornice & top slab
    add_solid_box(mb, 3, cx - hs * 1.15, cx + hs * 1.15, cy + kiosk_h, cy + kiosk_h + 0.22, cz - hs * 1.15, cz + hs * 1.15, 0.35)
    add_solid_box(mb, 0, cx - hs * 0.98, cx + hs * 0.98, cy + kiosk_h + 0.22, cy + kiosk_h + 0.45, cz - hs * 0.98, cz + hs * 0.98, 0.35)

    add_ribbed_dome(mb, (cx, cy + kiosk_h + 0.55, cz), size * 0.44, dome_h, submesh_dome=4, with_kalash=True)

    if with_flag:
        pole_y0 = cy + kiosk_h + 0.55 + dome_h
        add_cylinder_pillar(mb, 5, cx + hs * 0.65, cz, cy + kiosk_h + 0.35, pole_y0 + 1.2, 0.03, 0.02, n_seg=6)
        add_solid_box(mb, 6, cx + hs * 0.68, cx + hs * 0.68 + 1.05, pole_y0 + 0.55, pole_y0 + 1.18, cz - 0.02, cz + 0.02,
                      uv_box=(0.55, 0.05, 0.95, 0.95))


def add_brass_lantern(mb: MeshBuilder, pos: Tuple[float, float, float]) -> None:
    cx, cy, cz = pos
    # Suspension chain rod (embeds slightly into ceiling so top cap isn't coplanar)
    add_cylinder_pillar(mb, 5, cx, cz, cy + 0.45, cy + 1.75, 0.025, 0.025, n_seg=6, cap_start=False, cap_end=False)
    # Lantern cap + glowing brass body + finial
    add_cylinder_pillar(mb, 5, cx, cz, cy + 0.28, cy + 0.48, 0.24, 0.06, n_seg=8)
    add_cylinder_pillar(mb, 5, cx, cz, cy, cy + 0.28, 0.16, 0.22, n_seg=8)
    add_cylinder_pillar(mb, 5, cx, cz, cy - 0.14, cy, 0.03, 0.14, n_seg=8)


def build_mithila_palace_mesh() -> Tuple[MeshBuilder, List[Tuple[str, Tuple[float, float, float], Tuple[float, float, float]]]]:
    mb = MeshBuilder("MithilaPalace_Structure", MAT_NAMES)
    colliders: List[Tuple[str, Tuple[float, float, float], Tuple[float, float, float]]] = []

    Y_FLOOR = 0.80

    # --- 1. MAIN PALACE PLINTH & POLISHED CHECKERED MARBLE INTERIOR FLOOR ---
    # Solid exterior base plinth fully supporting all 4 corner towers & checkered floor (embeds 5cm below plaza ground)
    add_solid_box(mb, 0, -31.5, 31.5, -0.05, Y_FLOOR - 0.08, -22.5, 27.5, 0.25, colliders=colliders, col_name="Col_MithilaMainPlinth")
    add_solid_box(mb, 1, -30.0, 30.0, Y_FLOOR - 0.08, Y_FLOOR, -21.0, 26.0, 0.22)

    # Grand South Entry Stairs (z = -26.8 .. -22.5) leading cleanly up from plaza to Grand Gate
    for step_i in range(4):
        sz0 = -26.8 + step_i * 1.10
        sy1 = (step_i + 1) * (Y_FLOOR / 4.0)
        add_solid_box(mb, 0, -7.2, 7.2, -0.05, sy1, sz0, sz0 + 1.15, 0.30, colliders=colliders, col_name=f"Col_SouthStep_{step_i}")
    add_solid_box(mb, 3, -7.6, -7.1, -0.05, 1.35, -27.0, -22.2, 0.35, colliders=colliders, col_name="Col_StairRailL")
    add_solid_box(mb, 3, 7.1, 7.6, -0.05, 1.35, -27.0, -22.2, 0.35, colliders=colliders, col_name="Col_StairRailR")

    # --- 2. EXTERIOR JANAKI MANDIR FACADE (South z = -19.0) ---
    # Central 3-Story Gatehouse Pavilion (x = -6.2 .. +6.2) with WIDE OPEN CENTRAL GATE (x = -3.1 .. +3.1)
    add_solid_box(mb, 0, -6.2, -3.1, Y_FLOOR - 0.02, 5.80, -19.5, -16.8, 0.24, colliders=colliders, col_name="Col_GatePierL")
    add_solid_box(mb, 0, 3.1, 6.2, Y_FLOOR - 0.02, 5.80, -19.5, -16.8, 0.24, colliders=colliders, col_name="Col_GatePierR")
    # Upper gatehouse bridge & projecting balcony (above walk clearance y=5.8, no overlap with piers)
    add_solid_box(mb, 0, -6.2, 6.2, 5.80, 10.40, -19.5, -16.8, 0.24)
    add_solid_box(mb, 3, -6.5, 6.5, 6.1, 6.65, -20.3, -19.4, 0.35)  # Iconic terracotta balcony cornice
    add_solid_box(mb, 3, -6.4, 6.4, 10.40, 10.85, -20.1, -16.6, 0.35)
    # Gate cusped archway trim
    add_cusped_arch_span(mb, (0.0, 3.3, -18.8), 6.2, 2.50, 1.4, along_x=True)

    # Second-floor 3 Jali arched windows on Central Gatehouse
    for wx in (-3.2, 0.0, 3.2):
        add_solid_box(mb, 6, wx - 0.9, wx + 0.9, 7.0, 9.6, -19.62, -19.52, uv_box=(0.05, 0.05, 0.45, 0.95))
        add_cusped_arch_span(mb, (wx, 8.6, -19.55), 1.9, 1.0, 0.35, along_x=True)

    # Central Roofline Crown & Large Ribbed White-Emerald Dome + Parapet Chhatris + Saffron Flags
    add_solid_box(mb, 0, -3.1, 3.1, 10.85, 12.0, -19.2, -16.9, 0.25)
    add_ribbed_dome(mb, (0.0, 12.2, -18.0), 2.55, 3.2, submesh_dome=4, with_kalash=True)
    add_cylinder_pillar(mb, 5, 0.0, -18.0, 15.1, 17.8, 0.04, 0.03, n_seg=6)
    add_solid_box(mb, 6, 0.04, 1.65, 16.4, 17.65, -18.02, -17.98, uv_box=(0.55, 0.05, 0.95, 0.95))
    for cx_k in (-4.4, 4.4):
        add_chhatri_kiosk(mb, (cx_k, 10.85, -18.0), 2.1, 2.2, 1.6, with_flag=True)

    # Symmetrical Two-Story Arched Wing Galleries (x = -19.5..-6.2 and +6.2..+19.5)
    for side in (-1, 1):
        wx0 = -19.5 if side < 0 else 6.2
        wx1 = -6.2 if side < 0 else 19.5
        w_mid = (wx0 + wx1) * 0.5
        add_solid_box(mb, 0, wx0, wx1, Y_FLOOR - 0.03, 7.2, -19.0, -17.0, 0.24, colliders=colliders, col_name=f"Col_FrontWing_{side}")
        add_solid_box(mb, 3, wx0 - 0.2, wx1 + 0.2, 3.9, 4.25, -19.35, -16.9, 0.35)
        add_solid_box(mb, 3, wx0 - 0.2, wx1 + 0.2, 7.05, 7.45, -19.45, -16.9, 0.35)
        # Jali windows & parapet domelets across wing facade
        for b_i in range(4):
            bx = wx0 + 1.8 + b_i * 3.1
            add_solid_box(mb, 6, bx - 0.75, bx + 0.75, 4.5, 6.4, -19.12, -19.02, uv_box=(0.05, 0.05, 0.45, 0.95))
            add_cusped_arch_span(mb, (bx, 5.7, -19.05), 1.6, 0.85, 0.3, along_x=True)
            add_ribbed_dome(mb, (bx, 7.75, -18.0), 0.72, 1.1, submesh_dome=4, with_kalash=True)

    # --- 3. FOUR GRAND 3-STORY CORNER CHHATRI DOME TOWERS ---
    corner_towers = [
        (-24.2, -17.5, "FL"),
        (24.2, -17.5, "FR"),
        (-26.0, 22.5, "BL"),
        (26.0, 22.5, "BR"),
    ]
    for tx, tz, tag in corner_towers:
        tw = 4.6
        add_solid_box(mb, 0, tx - tw, tx + tw, Y_FLOOR - 0.05, 10.40, tz - tw, tz + tw, 0.24, colliders=colliders, col_name=f"Col_Tower_{tag}")
        add_solid_box(mb, 3, tx - tw - 0.25, tx + tw + 0.25, 4.2, 4.55, tz - tw - 0.25, tz + tw + 0.25, 0.35)
        add_solid_box(mb, 3, tx - tw - 0.30, tx + tw + 0.30, 7.6, 7.95, tz - tw - 0.30, tz + tw + 0.30, 0.35)
        add_solid_box(mb, 3, tx - tw - 0.35, tx + tw + 0.35, 10.40, 10.85, tz - tw - 0.35, tz + tw + 0.35, 0.35)
        # Jali lattice panels on front/sides of tower
        for ang_deg in (0, 90, 180, 270):
            rad = math.radians(ang_deg)
            ox, oz = math.sin(rad) * (tw + 0.06), math.cos(rad) * (tw + 0.06)
            if ang_deg in (0, 180):
                add_solid_box(mb, 6, tx - 1.3, tx + 1.3, 5.1, 7.1, tz + oz - 0.05, tz + oz + 0.05, uv_box=(0.05, 0.05, 0.45, 0.95))
            else:
                add_solid_box(mb, 6, tx + ox - 0.05, tx + ox + 0.05, 5.1, 7.1, tz - 1.3, tz + 1.3, uv_box=(0.05, 0.05, 0.45, 0.95))

        # Grand Top Chhatri Pavilion + Ribbed Emerald/White Dome
        add_chhatri_kiosk(mb, (tx, 10.85, tz), 6.4, 3.6, 3.2, with_flag=True)

    # --- 4. ENCLOSURE PERIMETER PALACE WALLS (East, West & North Courtyard Bounds) ---
    # West & East Perimeter Walls (tucked cleanly inside FL/FR and BL/BR towers with staggered trims)
    for side in (-1, 1):
        wx = side * 27.6
        x0, x1 = (wx - 1.1, wx + 1.1)
        add_solid_box(mb, 0, x0, x1, Y_FLOOR - 0.04, 7.45, -13.1, 18.1, 0.24, colliders=colliders, col_name=f"Col_SideWall_{side}")
        add_solid_box(mb, 3, x0 - 0.18, x1 + 0.18, Y_FLOOR - 0.06, 2.2, -13.0, 18.0, 0.35)
        add_solid_box(mb, 3, x0 - 0.22, x1 + 0.22, 7.45, 7.85, -13.0, 18.0, 0.35)
        for wz in range(-10, 18, 6):
            add_ribbed_dome(mb, (wx, 8.15, float(wz)), 0.72, 1.15, submesh_dome=4, with_kalash=True)

    # North Swayamvara Shrine Wall (tucked cleanly inside BL/BR towers with distinct X/Y bounds per trim)
    add_solid_box(mb, 0, -21.7, 21.7, Y_FLOOR - 0.02, 7.80, 23.8, 25.4, 0.24, colliders=colliders, col_name="Col_NorthWall")
    add_solid_box(mb, 3, -21.5, 21.5, Y_FLOOR - 0.04, 2.3, 23.6, 25.55, 0.35)
    add_solid_box(mb, 3, -21.55, 21.55, 7.80, 8.30, 23.5, 25.6, 0.35)
    add_chhatri_kiosk(mb, (0.0, 8.30, 24.2), 5.6, 3.2, 2.6, with_flag=True)

    # --- 5. GRAND INTERIOR COLONNADE WITH FLUTED PILLARS, CUSPED ARCHES & HANGING LANTERNS (Ref 2!) ---
    # Leading from Entry Arch (z = -15) cleanly toward Swayamvara Dais (z = -3)
    col_zs = [-15.0, -11.0, -7.0, -3.0]
    col_xs = [-4.2, 4.2]
    Y_ARCH_BASE = 4.6
    Y_CEIL = 6.85

    for idx_z, cz in enumerate(col_zs):
        for sx in col_xs:
            add_carved_column(mb, sx, cz, Y_FLOOR, Y_ARCH_BASE, shaft_r=0.30, plinth_h=0.52,
                              colliders=colliders, col_name=f"Col_NavePillar_{idx_z}_{int(sx)}")
            # Outer aisle columns matching deep perspective
            outer_x = sx * 2.05
            add_carved_column(mb, outer_x, cz, Y_FLOOR, Y_ARCH_BASE, shaft_r=0.28, plinth_h=0.48,
                              colliders=colliders, col_name=f"Col_OuterPillar_{idx_z}_{int(sx)}")

        # Transverse Multi-foil Cusped Arch spanning cleanly between column faces (no arch intersection!)
        add_cusped_arch_span(mb, (0.0, Y_ARCH_BASE, cz), 7.65, 2.20, 0.52, along_x=True)
        # Side transverse arches cleanly between inner and outer columns
        add_cusped_arch_span(mb, (-6.4, Y_ARCH_BASE, cz), 3.65, 2.20, 0.44, along_x=True)
        add_cusped_arch_span(mb, (6.4, Y_ARCH_BASE, cz), 3.65, 2.20, 0.44, along_x=True)

    # Longitudinal Cusped Arches connecting column bays along Z + Hanging Brass Lanterns!
    for i in range(len(col_zs) - 1):
        mid_z = 0.5 * (col_zs[i] + col_zs[i + 1])
        for sx in col_xs:
            add_cusped_arch_span(mb, (sx, Y_ARCH_BASE, mid_z), 3.30, 2.20, 0.46, along_x=False)
        add_brass_lantern(mb, (0.0, Y_CEIL - 1.65, mid_z))

    # Coffered Carved Ceiling + Ivory Marble Terrace Roof over Entry Colonnade Aisle (z = -16.5 .. -2.5)
    add_solid_box(mb, 2, -9.2, 9.2, Y_CEIL, Y_CEIL + 0.45, -16.5, -2.5, 0.25)
    add_solid_box(mb, 0, -9.35, 9.35, Y_CEIL + 0.45, Y_CEIL + 0.72, -16.65, -2.35, 0.25)

    # Terracotta Inlaid Carpet Runner along Central Colonnade floor (2.5cm raised thickness, no coplanar floor overlap)
    add_solid_box(mb, 3, -1.85, 1.85, Y_FLOOR + 0.002, Y_FLOOR + 0.032, -21.0, 4.5, 0.30)

    # --- 6. CENTRAL SWAYAMVARA MANDAP PAVILION (z = +9.5) ---
    dais_z = 9.5
    # Stepped Marble & Terracotta Platform (starts slightly embedded so no coplanar bottom on floor)
    add_cylinder_pillar(mb, 3, 0.0, dais_z, Y_FLOOR - 0.02, Y_FLOOR + 0.28, 6.2, 6.0, n_seg=8)
    add_cylinder_pillar(mb, 0, 0.0, dais_z, Y_FLOOR + 0.28, Y_FLOOR + 0.60, 5.5, 5.4, n_seg=8)
    colliders.append(("Col_SwayamvaraDais", (0.0, Y_FLOOR + 0.30, dais_z), (11.2, 0.60, 11.2)))

    # 8 Ornate Mandap Columns + Canopy Dome over the Swayamvara Dais
    mandap_r = 4.65
    for k in range(8):
        ang = (k + 0.5) * (2.0 * math.pi / 8.0)
        mx = math.cos(ang) * mandap_r
        mz = dais_z + math.sin(ang) * mandap_r
        add_carved_column(mb, mx, mz, Y_FLOOR + 0.60, 6.2, shaft_r=0.22, plinth_h=0.38)

    add_cylinder_pillar(mb, 3, 0.0, dais_z, 6.18, 6.75, mandap_r + 0.65, mandap_r + 0.75, n_seg=8)
    add_ribbed_dome(mb, (0.0, 6.95, dais_z), 4.6, 3.8, submesh_dome=4, with_kalash=True)
    add_brass_lantern(mb, (0.0, 5.15, dais_z))

    # North Elevated Sita Pavilion Dais (z = 19.5) framed behind Swayamvara with full columns
    add_solid_box(mb, 3, -3.6, 3.6, Y_FLOOR - 0.02, Y_FLOOR + 0.35, 17.5, 22.8, 0.35)
    add_solid_box(mb, 0, -3.2, 3.2, Y_FLOOR + 0.35, Y_FLOOR + 0.60, 17.9, 22.4, 0.30)
    add_carved_column(mb, -2.8, 18.2, Y_FLOOR + 0.60, Y_FLOOR + 3.2, shaft_r=0.22, plinth_h=0.36)
    add_carved_column(mb, 2.8, 18.2, Y_FLOOR + 0.60, Y_FLOOR + 3.2, shaft_r=0.22, plinth_h=0.36)
    add_cusped_arch_span(mb, (0.0, Y_FLOOR + 3.2, 18.2), 5.6, 2.0, 0.50, along_x=True)

    mb.compute_normals()
    return mb, colliders


def _eval_pinaka_curve(u: float) -> Tuple[Tuple[float, float, float], Tuple[float, float]]:
    x = u * 1.18
    y = -0.14 * (u ** 2) + 0.16 * (u ** 4)
    z = -0.20 * (u ** 2) + 0.12 * (u ** 4)
    r = 0.082 * (1.0 - 0.55 * abs(u))
    return (x, y, z), (r, r)


def build_pinaka_bow_mesh() -> MeshBuilder:
    """Sculpted monumental Sacred Shiva Bow (Pinaka) centered cleanly at its hand grip (0,0,0)."""
    mb = MeshBuilder("Mithila_PinakaBow", MAT_NAMES)

    n_pts = 24
    bow_pts, bow_rads = [], []
    for i in range(n_pts + 1):
        u = -1.0 + 2.0 * (i / float(n_pts))
        pt, rad = _eval_pinaka_curve(u)
        bow_pts.append(pt)
        bow_rads.append(rad)

    mb.add_swept_tube(5, bow_pts, bow_rads, (0.05, 0.05, 0.95, 0.95), W_ROOT, n_seg=10, cap_start=True, cap_end=True)

    # Ornate terracotta & gold central grip rings
    add_solid_box(mb, 3, -0.14, 0.14, -0.09, 0.09, -0.09, 0.09, 0.4)
    mb.add_ellipsoid(5, (0.0, 0.0, 0.0), (0.095, 0.095, 0.095), (0.1, 0.1, 0.9, 0.9), W_ROOT, lat_segs=6, lon_segs=10)

    # Taut bowstring spanning between both curved bow tips
    tip_l = bow_pts[0]
    tip_r = bow_pts[-1]
    mb.add_swept_tube(
        0,
        [tip_l, ((tip_l[0] + tip_r[0]) * 0.5, tip_l[1], tip_l[2]), tip_r],
        [(0.012, 0.012), (0.012, 0.012), (0.012, 0.012)],
        (0.05, 0.05, 0.95, 0.95),
        W_ROOT,
        n_seg=6,
    )

    mb.compute_normals()
    return mb


def build_pinaka_bow_parts() -> Tuple[MeshBuilder, MeshBuilder, MeshBuilder]:
    """Splittable Left Limb, Right Limb, and Bowstring meshes so Pinaka bends and snaps cleanly into two halves."""
    mb_l = MeshBuilder("Mithila_PinakaBow_Left", MAT_NAMES)
    mb_r = MeshBuilder("Mithila_PinakaBow_Right", MAT_NAMES)
    mb_s = MeshBuilder("Mithila_PinakaBow_String", MAT_NAMES)

    n_half = 12
    l_pts, l_rads = [], []
    for i in range(n_half + 1):
        u = -1.0 + (i / float(n_half)) * 0.992  # -1.0 .. -0.008
        pt, rad = _eval_pinaka_curve(u)
        l_pts.append(pt)
        l_rads.append(rad)
    mb_l.add_swept_tube(5, l_pts, l_rads, (0.05, 0.05, 0.95, 0.95), W_ROOT, n_seg=10, cap_start=True, cap_end=True)
    add_solid_box(mb_l, 3, -0.14, -0.005, -0.09, 0.09, -0.09, 0.09, 0.4)
    # Fractured divine core tip visible when broken apart
    mb_l.add_ellipsoid(3, (-0.01, 0.0, 0.0), (0.05, 0.072, 0.072), (0.1, 0.1, 0.9, 0.9), W_ROOT, lat_segs=5, lon_segs=8)
    mb_l.compute_normals()

    r_pts, r_rads = [], []
    for i in range(n_half + 1):
        u = 0.008 + (i / float(n_half)) * 0.992  # +0.008 .. +1.0
        pt, rad = _eval_pinaka_curve(u)
        r_pts.append(pt)
        r_rads.append(rad)
    mb_r.add_swept_tube(5, r_pts, r_rads, (0.05, 0.05, 0.95, 0.95), W_ROOT, n_seg=10, cap_start=True, cap_end=True)
    add_solid_box(mb_r, 3, 0.005, 0.14, -0.09, 0.09, -0.09, 0.09, 0.4)
    mb_r.add_ellipsoid(5, (0.01, 0.0, 0.0), (0.055, 0.088, 0.088), (0.1, 0.1, 0.9, 0.9), W_ROOT, lat_segs=5, lon_segs=8)
    mb_r.compute_normals()

    tip_l, _ = _eval_pinaka_curve(-1.0)
    tip_r, _ = _eval_pinaka_curve(1.0)
    mb_s.add_swept_tube(
        0,
        [tip_l, ((tip_l[0] + tip_r[0]) * 0.5, tip_l[1], tip_l[2]), tip_r],
        [(0.014, 0.014), (0.014, 0.014), (0.014, 0.014)],
        (0.05, 0.05, 0.95, 0.95),
        W_ROOT,
        n_seg=6,
    )
    mb_s.compute_normals()

    return mb_l, mb_r, mb_s


def write_binary_data(
    out_path: str,
    meshes: List[MeshBuilder],
    colliders: List[Tuple[str, Tuple[float, float, float], Tuple[float, float, float]]],
) -> None:
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    buf = bytearray()
    buf.extend(b"AYOD3D01")
    buf.extend(struct.pack("<H", len(meshes)))
    for m in meshes:
        _write_mesh_bin(buf, m, [])

    buf.extend(struct.pack("<I", len(colliders)))
    for name, c_pos, c_size in colliders:
        _write_str(buf, name)
        buf.extend(struct.pack("<ffffff", c_pos[0], c_pos[1], c_pos[2], c_size[0], c_size[1], c_size[2]))

    with open(out_path, "wb") as f:
        f.write(buf)


def build_color_map() -> Dict[int, np.ndarray]:
    color_map: Dict[int, np.ndarray] = {}
    tex_files = [
        "Mithila_IvoryMarble.png",
        "Mithila_CheckeredFloor.png",
        "Mithila_SandstoneCarved.png",
        "Mithila_TerracottaTrim.png",
        "Mithila_EmeraldTrim.png",
        "Mithila_GoldBrass.png",
        "Mithila_JaliSaffron.png",
    ]
    for s_idx, fname in enumerate(tex_files):
        t_path = os.path.join(TEX_DIR, fname)
        if os.path.exists(t_path):
            im = Image.open(t_path).convert("RGBA")
            color_map[s_idx] = np.array(im, dtype=np.uint8)
    return color_map


def main() -> None:
    os.makedirs(DATA_DIR, exist_ok=True)
    os.makedirs(EXPORT_DIR, exist_ok=True)
    os.makedirs(PREVIEW_DIR, exist_ok=True)

    palace_mb, colliders = build_mithila_palace_mesh()
    pinaka_mb = build_pinaka_bow_mesh()
    pinaka_l_mb, pinaka_r_mb, pinaka_s_mb = build_pinaka_bow_parts()

    bytes_path = os.path.join(DATA_DIR, "MithilaPalace3DData.bytes")
    write_binary_data(bytes_path, [palace_mb, pinaka_mb, pinaka_l_mb, pinaka_r_mb, pinaka_s_mb], colliders)
    print(f"Saved Mithila Palace binary -> {bytes_path} ({os.path.getsize(bytes_path) / 1024:.1f} KB), "
          f"verts={len(palace_mb.positions)}, tris={sum(len(s)//3 for s in palace_mb.submeshes)}, cols={len(colliders)}")

    tex_paths = [os.path.join(TEX_DIR, f"{name}.png") for name in MAT_NAMES]
    export_glb(
        os.path.join(EXPORT_DIR, "MithilaPalace.glb"),
        palace_mb,
        [],
        tex_paths,
        [0.05, 0.05, 0.05, 0.05, 0.08, 0.85, 0.15],
        [0.55, 0.28, 0.65, 0.65, 0.45, 0.22, 0.70],
    )

    color_map = build_color_map()
    render_preview(
        os.path.join(PREVIEW_DIR, "mithila_01_exterior.png"),
        [(palace_mb, np.array(palace_mb.positions), color_map)],
        cam_pos=(0.0, 7.5, -48.0),
        look_at=(0.0, 6.2, -16.0),
        width=900, height=540, fov_deg=42.0,
    )
    render_preview(
        os.path.join(PREVIEW_DIR, "mithila_02_colonnade.png"),
        [(palace_mb, np.array(palace_mb.positions), color_map)],
        cam_pos=(0.0, 2.35, -17.5),
        look_at=(0.0, 3.2, 6.0),
        width=900, height=540, fov_deg=52.0,
    )
    render_preview(
        os.path.join(PREVIEW_DIR, "mithila_03_swayamvara.png"),
        [(palace_mb, np.array(palace_mb.positions), color_map)],
        cam_pos=(9.5, 4.8, -1.5),
        look_at=(0.0, 2.4, 9.5),
        width=900, height=540, fov_deg=48.0,
    )
    print(f"Rendered Mithila Palace previews -> {PREVIEW_DIR}")


if __name__ == "__main__":
    main()
