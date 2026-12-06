#!/usr/bin/env python3
"""
Procedural 3D Architecture, Props, Doors, Throne, Static NPCs, and Collision Generator
for the Ayodhya Royal Palace (Project Ayodhya).

Rooms & Zones:
  - Grand Entry Stairs & Gatehouse (Simhadwara) with Twin Giant Brass-Studded Teak Doors
  - Central Marble Courtyard (Angana) with Octagonal Lotus Fountain, Palms, Lanterns, Diwans
  - Grand Throne Room (Rajya Sabha) with Raised Dais, Surya Emblem, & Golden Lion Throne
  - East Council Chamber (Mantri Sabha)
  - West Armory & Treasury (Shastragara)
  - North-West Royal Quarters (Antahpura)
  - North-East Sacred Shrine Room (Puja Kaksha)
  - 8 Static Palace Characters (Gate Guards, Throne Guards, Courtiers, Maidens)

Outputs:
  1. Assets/Art/Environment/AyodhyaPalace/Data/Palace3DData.bytes
  2. 3DExports/Palace/AyodhyaPalace.glb
  3. Tools/previews/palace_*.png
"""

import math
import os
import struct
from typing import Dict, List, Tuple
import numpy as np
from PIL import Image

from generate_rama_3d import (
    MeshBuilder,
    quat_from_euler_xyz,
    mat4_from_trs,
    render_preview,
    export_glb,
    _write_str,
    _write_mesh_bin,
)


ROOT_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TEX_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Environment", "AyodhyaPalace", "Textures")
DATA_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Environment", "AyodhyaPalace", "Data")
EXPORT_DIR = os.path.join(ROOT_DIR, "3DExports", "Palace")
PREVIEW_DIR = os.path.join(ROOT_DIR, "Tools", "previews")


# Material submesh indices on unified palace meshes:
# 0: Sandstone, 1: Marble, 2: WoodDoor, 3: Gold, 4: CrimsonCarpet, 5: Water, 6: PropsNPC
MAT_NAMES = [
    "Palace_Sandstone",
    "Palace_Marble",
    "Palace_WoodDoor",
    "Palace_Gold",
    "Palace_CrimsonCarpet",
    "Palace_WaterFountain",
    "Palace_PropsNPC",
]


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
    """Add an axis-aligned box [x0..x1, y0..y1, z0..z1] with tiled or boxed UVs + optional collider."""
    w_root = lambda *_: [(0, 1.0)]
    cx, cy, cz = (x0 + x1) * 0.5, (y0 + y1) * 0.5, (z0 + z1) * 0.5
    sx, sy, sz = abs(x1 - x0), abs(y1 - y0), abs(z1 - z0)
    if sx < 1e-4 or sy < 1e-4 or sz < 1e-4:
        return

    if uv_box is not None:
        mb.add_box(submesh, (cx, cy, cz), (sx, sy, sz), uv_box, w_root)
    else:
        # Tile UVs cleanly proportionally to face dimensions
        hx, hy, hz = sx * 0.5, sy * 0.5, sz * 0.5
        faces = [
            # (+Z, -Z, +X, -X, +Y, -Y)
            ((cx - hx, cy - hy, cz + hz), (cx - hx, cy + hy, cz + hz), (cx + hx, cy + hy, cz + hz), (cx + hx, cy - hy, cz + hz), (0, 0, 1), sx, sy),
            ((cx + hx, cy - hy, cz - hz), (cx + hx, cy + hy, cz - hz), (cx - hx, cy + hy, cz - hz), (cx - hx, cy - hy, cz - hz), (0, 0, -1), sx, sy),
            ((cx + hx, cy - hy, cz + hz), (cx + hx, cy + hy, cz + hz), (cx + hx, cy + hy, cz - hz), (cx + hx, cy - hy, cz - hz), (1, 0, 0), sz, sy),
            ((cx - hx, cy - hy, cz - hz), (cx - hx, cy + hy, cz - hz), (cx - hx, cy + hy, cz + hz), (cx - hx, cy - hy, cz + hz), (-1, 0, 0), sz, sy),
            ((cx - hx, cy + hy, cz + hz), (cx - hx, cy + hy, cz - hz), (cx + hx, cy + hy, cz - hz), (cx + hx, cy + hy, cz + hz), (0, 1, 0), sx, sz),
            ((cx - hx, cy - hy, cz - hz), (cx - hx, cy - hy, cz + hz), (cx + hx, cy - hy, cz + hz), (cx + hx, cy - hy, cz - hz), (0, -1, 0), sx, sz),
        ]
        for p0, p1, p2, p3, fn, uw, vh in faces:
            v0, v1, v2 = np.array(p0), np.array(p1), np.array(p2)
            pts = (p0, p1, p2, p3)
            if np.dot(np.cross(v1 - v0, v2 - v0), np.array(fn)) < 0:
                pts = (p0, p3, p2, p1)
            u_max = max(0.25, uw * uv_scale)
            v_max = max(0.25, vh * uv_scale)
            # Keep Sandstone ashlar in u: 0..0.70 so carved strip isn't hit inadvertently
            if submesh == 0:
                u_max = min(0.70, max(0.20, (uw * uv_scale) % 0.70))
                v_max = min(0.95, max(0.20, (vh * uv_scale) % 0.95))
            uvs = [(0.0, 0.0), (0.0, v_max), (u_max, v_max), (u_max, 0.0)]
            idxs = [mb.add_vertex(p, uv, [(0, 1.0)]) for p, uv in zip(pts, uvs)]
            mb.add_quad(submesh, *idxs)

    if colliders is not None:
        colliders.append((col_name or "PalaceCol", (cx, cy, cz), (sx, sy, sz)))


def add_wall_with_archway(
    mb: MeshBuilder,
    submesh: int,
    axis: str,
    fixed_coord: float,
    thickness: float,
    span_min: float,
    span_max: float,
    y_base: float,
    y_top: float,
    door_center: float,
    door_width: float,
    door_height: float,
    colliders: List = None,
) -> None:
    """Build a solid wall along X or Z with a centered scalloped-style stepped archway opening."""
    ht = thickness * 0.5
    d0 = door_center - door_width * 0.5
    d1 = door_center + door_width * 0.5
    dy_top = y_base + door_height

    def place_piece(a0, a1, yb, yt, cname="Wall"):
        if a1 - a0 < 0.05 or yt - yb < 0.05:
            return
        if axis == "X":  # Wall spans along X, fixed Z
            add_solid_box(mb, submesh, a0, a1, yb, yt, fixed_coord - ht, fixed_coord + ht, colliders=colliders, col_name=cname)
        else:  # Wall spans along Z, fixed X
            add_solid_box(mb, submesh, fixed_coord - ht, fixed_coord + ht, yb, yt, a0, a1, colliders=colliders, col_name=cname)

    place_piece(span_min, d0, y_base, y_top, "WallLeft")
    place_piece(d1, span_max, y_base, y_top, "WallRight")
    place_piece(d0, d1, dy_top, y_top, "WallLintel")

    # Decorative carved arch spandrel corners & keystone trim
    corner_w = min(0.85, door_width * 0.24)
    corner_h = min(0.95, door_height * 0.22)
    place_piece(d0, d0 + corner_w, dy_top - corner_h, dy_top, "ArchCornerL")
    place_piece(d1 - corner_w, d1, dy_top - corner_h, dy_top, "ArchCornerR")
    # Carved lintel cornice band
    if axis == "X":
        add_solid_box(mb, 0, d0 - 0.3, d1 + 0.3, dy_top, dy_top + 0.35, fixed_coord - ht - 0.14, fixed_coord + ht + 0.14, uv_box=(0.74, 0.05, 0.98, 0.95))
    else:
        add_solid_box(mb, 0, fixed_coord - ht - 0.14, fixed_coord + ht + 0.14, dy_top, dy_top + 0.35, d0 - 0.3, d1 + 0.3, uv_box=(0.74, 0.05, 0.98, 0.95))


def add_carved_pillar(
    mb: MeshBuilder,
    x: float, y_base: float, z: float,
    height: float, radius: float = 0.28,
    colliders: List = None,
) -> None:
    """Ornate Indo-Nagari palace column: square plinth, octagonal/fluted shaft, lotus capital."""
    w_root = lambda *_: [(0, 1.0)]
    # Square sandstone plinth base
    add_solid_box(mb, 0, x - radius * 1.4, x + radius * 1.4, y_base, y_base + 0.45, z - radius * 1.4, z + radius * 1.4, uv_box=(0.74, 0.05, 0.98, 0.95))
    # Fluted marble shaft
    pts = [
        (x, y_base + 0.45, z),
        (x, y_base + height * 0.45, z),
        (x, y_base + height - 0.55, z),
    ]
    rads = [(radius * 1.05, radius * 1.05), (radius * 0.92, radius * 0.92), (radius * 0.85, radius * 0.85)]
    mb.add_swept_tube(1, pts, rads, (0.05, 0.05, 0.95, 0.95), w_root, n_seg=10)
    # Carved lotus capital & bracket top
    add_solid_box(mb, 0, x - radius * 1.55, x + radius * 1.55, y_base + height - 0.55, y_base + height, z - radius * 1.55, z + radius * 1.55, uv_box=(0.74, 0.05, 0.98, 0.95))
    if colliders is not None:
        colliders.append(("PillarCol", (x, y_base + height * 0.5, z), (radius * 2.2, height, radius * 2.2)))


def add_chhatri_dome(
    mb: MeshBuilder,
    cx: float, y_base: float, cz: float,
    width: float = 3.2, height: float = 4.6,
    is_main_shikhara: bool = False,
) -> None:
    """Rajasthani/Ayodhya Chhatri pavilion or grand central Shikhara dome with gilded lotus finial."""
    w_root = lambda *_: [(0, 1.0)]
    hw = width * 0.5
    p_h = height * 0.48
    # Base podium & 4 corner columns
    add_solid_box(mb, 0, cx - hw, cx + hw, y_base, y_base + 0.35, cz - hw, cz + hw, uv_box=(0.74, 0.05, 0.98, 0.95))
    for sx in (-1, 1):
        for sz in (-1, 1):
            add_carved_pillar(mb, cx + sx * (hw - 0.35), y_base + 0.35, cz + sz * (hw - 0.35), p_h, radius=0.16 if not is_main_shikhara else 0.28)
    # Overhanging Chhajja eave slab
    eave_y = y_base + 0.35 + p_h
    eave_w = hw + (0.95 if is_main_shikhara else 0.55)
    add_solid_box(mb, 0, cx - eave_w, cx + eave_w, eave_y, eave_y + 0.28, cz - eave_w, cz + eave_w, uv_box=(0.74, 0.05, 0.98, 0.95))

    # Tiered Onion / Lotus Dome
    dome_y = eave_y + 0.28
    dome_h = height * 0.44
    dome_r = hw * (1.05 if is_main_shikhara else 0.92)
    dome_pts = [
        (cx, dome_y, cz),
        (cx, dome_y + dome_h * 0.28, cz),
        (cx, dome_y + dome_h * 0.65, cz),
        (cx, dome_y + dome_h * 0.92, cz),
        (cx, dome_y + dome_h, cz),
    ]
    dome_rads = [
        (dome_r * 0.90, dome_r * 0.90),
        (dome_r * 1.02, dome_r * 1.02),
        (dome_r * 0.78, dome_r * 0.78),
        (dome_r * 0.30, dome_r * 0.30),
        (dome_r * 0.06, dome_r * 0.06),
    ]
    mb.add_swept_tube(0 if not is_main_shikhara else 0, dome_pts, dome_rads, (0.05, 0.05, 0.68, 0.95), w_root, n_seg=14)

    # Golden Kalash Spire Finial on top!
    k_y = dome_y + dome_h
    k_h = height * 0.26
    mb.add_swept_tube(
        3,
        [(cx, k_y, cz), (cx, k_y + k_h * 0.35, cz), (cx, k_y + k_h * 0.65, cz), (cx, k_y + k_h, cz)],
        [(dome_r * 0.18, dome_r * 0.18), (dome_r * 0.24, dome_r * 0.24), (dome_r * 0.08, dome_r * 0.08), (0.02, 0.02)],
        (0.05, 0.05, 0.95, 0.95), w_root, n_seg=10,
    )


# ---------------------------------------------------------------------------
# Build Palace Structure (Floors, Steps, Walls, Arches, Courtyard, 5 Rooms, Domes)
# ---------------------------------------------------------------------------

def build_palace_structure() -> Tuple[MeshBuilder, List[Tuple[str, Tuple[float, float, float], Tuple[float, float, float]]]]:
    mb = MeshBuilder("AyodhyaPalace_Structure", MAT_NAMES)
    cols: List[Tuple[str, Tuple[float, float, float], Tuple[float, float, float]]] = []
    Y0 = 1.20  # Main walkable plinth floor top!

    # 1. Plinth Foundations & Walkable Marble Floors (Y = 0.0 .. 1.20), gridded for crisp UVs & clipping
    for xi, (fx0, fx1) in enumerate([(-14.5, -5.0), (-5.0, 5.0), (5.0, 14.5)]):
        for zi, (fz0, fz1) in enumerate([(-24.5, -18.0), (-18.0, -9.0), (-9.0, 0.0), (0.0, 8.0), (8.0, 18.0), (18.0, 28.5)]):
            add_solid_box(mb, 1, fx0, fx1, 0.0, Y0, fz0, fz1, uv_scale=0.22)
    cols.append(("Floor_Main", (0.0, Y0 * 0.5, 2.0), (29.0, Y0, 53.0)))
    add_solid_box(mb, 1, -27.5, -14.0, 0.0, Y0, -12.5, 22.5, uv_scale=0.22, colliders=cols, col_name="Floor_WestWing")
    add_solid_box(mb, 1, 14.0, 27.5, 0.0, Y0, -12.5, 22.5, uv_scale=0.22, colliders=cols, col_name="Floor_EastWing")

    # Grand Entry Forecourt Steps (8 broad carved steps rising z = -31.0 -> -24.5, x = -5.5 .. +5.5)
    n_steps = 8
    for s in range(n_steps):
        sz0 = -31.0 + s * (6.5 / n_steps)
        sz1 = -31.0 + (s + 1) * (6.5 / n_steps) + 0.05
        sy1 = Y0 * ((s + 1) / float(n_steps))
        add_solid_box(mb, 0, -5.5, 5.5, 0.0, sy1, sz0, sz1, uv_scale=0.22, colliders=cols, col_name=f"EntryStep_{s+1}")
    # Flanking entry step balustrades
    add_solid_box(mb, 0, -6.2, -5.5, 0.0, Y0 + 0.85, -31.2, -24.2, colliders=cols, col_name="StairRail_L")
    add_solid_box(mb, 0, 5.5, 6.2, 0.0, Y0 + 0.85, -31.2, -24.2, colliders=cols, col_name="StairRail_R")

    # 2. Gatehouse & Giant Palace Entryway (z = -24.5 .. -18.0, x = -14.5 .. +14.5)
    # Outer Gate Wall with 4.4m x 6.0m Giant Door Opening!
    add_wall_with_archway(mb, 0, "X", -21.0, 1.4, -14.5, 14.5, Y0, 11.2, 0.0, 4.4, 6.0, cols)
    # Gatehouse roof deck & grand facade parapet
    add_solid_box(mb, 0, -14.8, 14.8, 11.2, 11.8, -24.8, -17.8, colliders=cols, col_name="GateRoof")
    add_solid_box(mb, 0, -4.5, 4.5, 11.8, 13.0, -22.2, -20.0, uv_box=(0.74, 0.05, 0.98, 0.95))
    # Giant Entry Portico Columns & Ornate Scalloped Cusped Arch (Image 4!)
    for gx in (-3.2, 3.2):
        add_carved_pillar(mb, gx, Y0, -23.6, 9.8, radius=0.42, colliders=cols)
    # Sculpted multi-cusp arch petals framing the Giant Entry Doors
    for k in range(7):
        ang = math.radians(15 + k * 25)
        ax = 2.0 * math.cos(ang)
        ay = Y0 + 4.95 + 1.05 * math.sin(ang)
        add_solid_box(mb, 0, ax - 0.36, ax + 0.36, ay - 0.32, ay + 0.32, -21.85, -20.15, uv_box=(0.74, 0.05, 0.98, 0.95))
    # Horizontal Carved Sandstone Cornice Stringcourses along Front Facade
    add_solid_box(mb, 0, -14.8, 14.8, 6.05, 6.45, -22.0, -20.2, uv_box=(0.74, 0.05, 0.98, 0.95))
    add_solid_box(mb, 0, -14.8, 14.8, 11.05, 11.55, -22.2, -20.2, uv_box=(0.74, 0.05, 0.98, 0.95))
    # Ornate Front Jharokha Balconies & Engaged Columns flanking the Giant Gate (Image 1)
    for bx in (-11.0, -6.8, 6.8, 11.0):
        add_carved_pillar(mb, bx - 1.2, Y0, -21.9, 4.9, radius=0.22)
        add_carved_pillar(mb, bx + 1.2, Y0, -21.9, 4.9, radius=0.22)
        # Upper overhanging Jharokha balcony bay
        add_solid_box(mb, 0, bx - 1.6, bx + 1.6, 6.45, 7.15, -22.9, -21.7, uv_box=(0.74, 0.05, 0.98, 0.95))
        add_carved_pillar(mb, bx - 1.25, 7.15, -22.5, 3.2, radius=0.16)
        add_carved_pillar(mb, bx + 1.25, 7.15, -22.5, 3.2, radius=0.16)
        add_solid_box(mb, 0, bx - 1.85, bx + 1.85, 10.35, 10.65, -23.1, -21.7, uv_box=(0.74, 0.05, 0.98, 0.95))
    # Corner Chhatris on Gatehouse Facade
    add_chhatri_dome(mb, -11.5, 11.8, -21.0, width=3.8, height=5.8)
    add_chhatri_dome(mb, 11.5, 11.8, -21.0, width=3.8, height=5.8)
    add_chhatri_dome(mb, 0.0, 13.0, -21.0, width=4.6, height=6.5)

    # 3. Central Courtyard Colonnades & Upper Gallery (x = -14..+14, z = -18..+8)
    # Courtyard Veranda Ceiling / 2nd Floor Walkway at y = 6.20 .. 6.70 around the open sky center (-10.5..+10.5, -14.5..+4.5)
    add_solid_box(mb, 0, -14.5, 14.5, 6.20, 6.75, -18.2, -14.2)  # South veranda roof
    add_solid_box(mb, 0, -14.5, 14.5, 6.20, 6.75, 4.2, 8.2)     # North veranda roof
    add_solid_box(mb, 0, -14.5, -10.2, 6.20, 6.75, -14.5, 4.5)   # West veranda roof
    add_solid_box(mb, 0, 10.2, 14.5, 6.20, 6.75, -14.5, 4.5)     # East veranda roof

    # Upper Gallery Roof & Parapet at y = 11.20 .. 11.80
    add_solid_box(mb, 0, -14.8, 14.8, 11.20, 11.80, -18.5, -14.0)
    add_solid_box(mb, 0, -14.8, 14.8, 11.20, 11.80, 4.0, 8.5)
    add_solid_box(mb, 0, -14.8, -10.0, 11.20, 11.80, -14.5, 4.5)
    add_solid_box(mb, 0, 10.0, 14.8, 11.20, 11.80, -14.5, 4.5)

    # Courtyard Ground & Upper Pillars around the open central square
    pillar_coords = [
        (-10.5, -14.5), (-5.2, -14.5), (0.0, -14.5), (5.2, -14.5), (10.5, -14.5),
        (-10.5, 4.5), (-5.2, 4.5), (5.2, 4.5), (10.5, 4.5),
        (-10.5, -9.8), (-10.5, -5.0), (-10.5, -0.2),
        (10.5, -9.8), (10.5, -5.0), (10.5, -0.2),
    ]
    for px, pz in pillar_coords:
        add_carved_pillar(mb, px, Y0, pz, 5.0, radius=0.26, colliders=cols)
        add_carved_pillar(mb, px, 6.75, pz, 4.45, radius=0.22)

    # 2nd-floor Carved Balustrade Railings facing Courtyard
    add_solid_box(mb, 0, -10.5, 10.5, 6.75, 7.65, -14.7, -14.3, uv_box=(0.74, 0.05, 0.98, 0.95))
    add_solid_box(mb, 0, -10.5, 10.5, 6.75, 7.65, 4.3, 4.7, uv_box=(0.74, 0.05, 0.98, 0.95))
    add_solid_box(mb, 0, -10.7, -10.3, 6.75, 7.65, -14.5, 4.5, uv_box=(0.74, 0.05, 0.98, 0.95))
    add_solid_box(mb, 0, 10.3, 10.7, 6.75, 7.65, -14.5, 4.5, uv_box=(0.74, 0.05, 0.98, 0.95))

    # 4 Corner Courtyard Chhatri Domes
    for cx in (-12.4, 12.4):
        for cz in (-16.2, 6.2):
            add_chhatri_dome(mb, cx, 11.80, cz, width=3.4, height=5.2)

    # 4. Grand Throne Room (Rajya Sabha: x = -11..+11, z = +8..+28)
    # North Courtyard -> Throne Room Archway (6.0m wide x 5.4m tall!)
    add_wall_with_archway(mb, 0, "X", 8.0, 1.0, -14.5, 14.5, Y0, 11.2, 0.0, 5.6, 5.4, cols)
    # Back Throne Wall (z = +28.0) & Side Throne Walls (x = ±11.0, with doorways to NW/NE rooms at z = +15.0!)
    add_solid_box(mb, 0, -11.5, 11.5, Y0, 11.4, 27.6, 28.6, colliders=cols, col_name="ThroneBackWall")
    add_wall_with_archway(mb, 0, "Z", -11.0, 0.9, 8.0, 28.0, Y0, 11.2, 15.0, 3.0, 4.4, cols)
    add_wall_with_archway(mb, 0, "Z", 11.0, 0.9, 8.0, 28.0, Y0, 11.2, 15.0, 3.0, 4.4, cols)
    # Throne Room High Roof + Towering Central Shikhara Dome!
    add_solid_box(mb, 0, -11.6, 11.6, 11.2, 12.0, 8.0, 28.6)
    add_chhatri_dome(mb, 0.0, 12.0, 18.5, width=10.5, height=12.5, is_main_shikhara=True)

    # Throne Room Interior Columns
    for tx in (-6.8, 6.8):
        for tz in (12.0, 17.5, 23.0):
            add_carved_pillar(mb, tx, Y0, tz, 10.0, radius=0.34, colliders=cols)

    # 3-Step Raised Marble Dais for Golden Throne (z = +20.0 .. +25.5, x = -4.5 .. +4.5)
    add_solid_box(mb, 1, -4.6, 4.6, Y0, Y0 + 0.25, 20.0, 25.8, colliders=cols, col_name="DaisStep1")
    add_solid_box(mb, 1, -4.0, 4.0, Y0 + 0.25, Y0 + 0.50, 20.8, 25.6, colliders=cols, col_name="DaisStep2")
    add_solid_box(mb, 1, -3.4, 3.4, Y0 + 0.50, Y0 + 0.75, 21.6, 25.4, colliders=cols, col_name="DaisStep3")

    # 5. East Wing — Council Chamber (Mantri Sabha: x = +14..+27, z = -12..+4)
    add_wall_with_archway(mb, 0, "Z", 14.0, 0.9, -18.0, 8.0, Y0, 11.2, -4.0, 3.4, 4.6, cols)
    add_solid_box(mb, 0, 14.0, 27.6, Y0, 6.4, -12.6, -11.8, colliders=cols, col_name="CouncilWallS")
    add_solid_box(mb, 0, 14.0, 27.6, Y0, 6.4, 3.6, 4.4, colliders=cols, col_name="CouncilWallN")
    add_wall_with_archway(mb, 0, "Z", 27.0, 0.9, -12.5, 4.5, Y0, 6.4, -4.0, 2.2, 3.2, cols)  # East balcony window/arch
    add_solid_box(mb, 0, 14.0, 27.6, 6.2, 6.8, -12.6, 4.4)
    add_chhatri_dome(mb, 20.8, 6.8, -4.0, width=4.4, height=5.6)

    # 6. West Wing — Royal Armory & Treasury (Shastragara: x = -27..-14, z = -12..+4)
    add_wall_with_archway(mb, 0, "Z", -14.0, 0.9, -18.0, 8.0, Y0, 11.2, -4.0, 3.4, 4.6, cols)
    add_solid_box(mb, 0, -27.6, -14.0, Y0, 6.4, -12.6, -11.8, colliders=cols, col_name="ArmoryWallS")
    add_solid_box(mb, 0, -27.6, -14.0, Y0, 6.4, 3.6, 4.4, colliders=cols, col_name="ArmoryWallN")
    add_wall_with_archway(mb, 0, "Z", -27.0, 0.9, -12.5, 4.5, Y0, 6.4, -4.0, 2.2, 3.2, cols)
    add_solid_box(mb, 0, -27.6, -14.0, 6.2, 6.8, -12.6, 4.4)
    add_chhatri_dome(mb, -20.8, 6.8, -4.0, width=4.4, height=5.6)

    # 7. North-West Chamber — Royal Quarters (Antahpura: x = -25..-11, z = +8..+22)
    add_solid_box(mb, 0, -25.6, -11.0, Y0, 6.4, 7.6, 8.4, colliders=cols, col_name="NWWallS")
    add_solid_box(mb, 0, -25.6, -11.0, Y0, 6.4, 21.6, 22.4, colliders=cols, col_name="NWWallN")
    add_solid_box(mb, 0, -25.6, -24.8, Y0, 6.4, 8.0, 22.4, colliders=cols, col_name="NWWallW")
    add_solid_box(mb, 0, -25.6, -11.0, 6.2, 6.8, 7.6, 22.4)
    add_chhatri_dome(mb, -18.2, 6.8, 15.0, width=4.0, height=5.2)

    # 8. North-East Chamber — Sacred Puja Shrine (Puja Kaksha: x = +11..+25, z = +8..+22)
    add_solid_box(mb, 0, 11.0, 25.6, Y0, 6.4, 7.6, 8.4, colliders=cols, col_name="NEWallS")
    add_solid_box(mb, 0, 11.0, 25.6, Y0, 6.4, 21.6, 22.4, colliders=cols, col_name="NEWallN")
    add_solid_box(mb, 0, 24.8, 25.6, Y0, 6.4, 8.0, 22.4, colliders=cols, col_name="NEWallE")
    add_solid_box(mb, 0, 11.0, 25.6, 6.2, 6.8, 7.6, 22.4)
    add_chhatri_dome(mb, 18.2, 6.8, 15.0, width=4.0, height=5.2)

    mb.compute_normals()
    return mb, cols


# ---------------------------------------------------------------------------
# Separate Giant Palace Entry Doors (Left & Right Pivoted Leaves, Image 4)
# ---------------------------------------------------------------------------

def build_palace_door_leaf(is_left: bool) -> MeshBuilder:
    """Build one leaf of the giant carved teakwood & brass-studded door with origin at hinge jamb."""
    name = "Palace_DoorLeft" if is_left else "Palace_DoorRight"
    mb = MeshBuilder(name, MAT_NAMES)
    w_root = lambda *_: [(0, 1.0)]

    # Door spans width 2.15m from hinge x=0, height 5.85m from y=0, thickness 0.24m
    x0, x1 = (0.0, 2.15) if is_left else (-2.15, 0.0)
    # Teakwood & Brass-Studded Door Leaf (Submesh 2 = Palace_WoodDoor)
    add_solid_box(mb, 2, x0, x1, 0.0, 5.80, -0.11, 0.11, uv_box=(0.0, 0.0, 1.0, 1.0))

    # Heavy Gold Door Frame Trim + Brass Ring Knocker (Submesh 3 = Palace_Gold)
    knob_x = 1.65 if is_left else -1.65
    mb.add_ellipsoid(3, (knob_x, 1.85, -0.14), (0.14, 0.14, 0.06), (0.1, 0.1, 0.9, 0.9), w_root, lat_segs=6, lon_segs=8)
    mb.add_ellipsoid(3, (knob_x, 1.85, 0.14), (0.14, 0.14, 0.06), (0.1, 0.1, 0.9, 0.9), w_root, lat_segs=6, lon_segs=8)
    # Brass Ring Loop
    ring_pts = [(knob_x + 0.11 * math.cos(2 * math.pi * k / 12), 1.68 + 0.11 * math.sin(2 * math.pi * k / 12), -0.18) for k in range(13)]
    mb.add_swept_tube(3, ring_pts, [(0.025, 0.025)] * 13, (0.1, 0.1, 0.9, 0.9), w_root, n_seg=6, cap_start=False, cap_end=False)

    mb.compute_normals()
    return mb


# ---------------------------------------------------------------------------
# Separate Ornate Golden Lion Throne (Simhasana) with SitAnchor
# ---------------------------------------------------------------------------

def build_golden_throne() -> MeshBuilder:
    """Detailed Golden Simhasana Throne centered at (0, 0, 0) facing -Z (toward Throne Room entrance)."""
    mb = MeshBuilder("Palace_Throne", MAT_NAMES)
    w_root = lambda *_: [(0, 1.0)]

    # Carved golden stepped throne base
    add_solid_box(mb, 3, -1.05, 1.05, 0.0, 0.22, -0.85, 0.85, uv_box=(0.05, 0.05, 0.95, 0.95))
    add_solid_box(mb, 3, -0.88, 0.88, 0.22, 0.52, -0.68, 0.68, uv_box=(0.05, 0.05, 0.95, 0.95))
    # Plush Crimson Velvet Seat Cushion
    add_solid_box(mb, 4, -0.78, 0.78, 0.52, 0.68, -0.58, 0.58, uv_box=(0.05, 0.05, 0.95, 0.95))
    # Carved Golden Backrest Frame + Crimson Velvet Cushion
    add_solid_box(mb, 3, -0.86, 0.86, 0.52, 2.25, 0.50, 0.72, uv_box=(0.05, 0.05, 0.95, 0.95))
    add_solid_box(mb, 4, -0.70, 0.70, 0.68, 2.05, 0.44, 0.52, uv_box=(0.05, 0.05, 0.95, 0.95))
    # Ornate Golden Armrests with Lion/Lotus Finials
    for sx in (-1, 1):
        add_solid_box(mb, 3, sx * 0.78 - 0.12, sx * 0.78 + 0.12, 0.52, 1.02, -0.62, 0.56, uv_box=(0.05, 0.05, 0.95, 0.95))
        mb.add_ellipsoid(3, (sx * 0.78, 1.04, -0.56), (0.14, 0.15, 0.15), (0.05, 0.05, 0.95, 0.95), w_root, lat_segs=8, lon_segs=10)
    # Radiant Golden Surya (Sun) Halo Emblem above Backrest + Royal Chhatra Canopy
    mb.add_ellipsoid(3, (0.0, 2.45, 0.62), (0.72, 0.72, 0.12), (0.05, 0.05, 0.95, 0.95), w_root, lat_segs=10, lon_segs=16)
    mb.add_swept_tube(3, [(0.0, 2.25, 0.62), (0.0, 3.25, 0.58), (0.0, 3.35, 0.05)], [(0.06, 0.06)] * 3, (0.05, 0.05, 0.95, 0.95), w_root, n_seg=8)
    mb.add_swept_tube(3, [(0.0, 3.22, 0.0), (0.0, 3.45, 0.0), (0.0, 3.65, 0.0)], [(0.75, 0.75), (0.35, 0.35), (0.03, 0.03)], (0.05, 0.05, 0.95, 0.95), w_root, n_seg=12)

    mb.compute_normals()
    return mb


# ---------------------------------------------------------------------------
# Palace Props (Fountain, Carpets, Diwans, Palms, Lanterns, Room Furniture)
# ---------------------------------------------------------------------------

def build_palace_props(colliders: List) -> MeshBuilder:
    mb = MeshBuilder("AyodhyaPalace_Props", MAT_NAMES)
    w_root = lambda *_: [(0, 1.0)]
    Y0 = 1.20

    # 1. Courtyard Centerpiece Octagonal Fountain Pool (Image 3) at (0, Y0, -5.0)
    fx, fz = 0.0, -5.0
    # 8 sandstone basin rim walls
    n_oct = 8
    r_in, r_out = 3.55, 4.15
    for k in range(n_oct):
        a0 = (k - 0.5) * (2.0 * math.pi / n_oct)
        a1 = (k + 0.5) * (2.0 * math.pi / n_oct)
        am = (a0 + a1) * 0.5
        wx = fx + ((r_in + r_out) * 0.5) * math.cos(am)
        wz = fz + ((r_in + r_out) * 0.5) * math.sin(am)
        seg_len = 2.0 * r_out * math.sin(math.pi / n_oct) + 0.15
        mb.add_box(0, (wx, Y0 + 0.36, wz), (0.60, 0.72, seg_len), (0.74, 0.05, 0.98, 0.95), w_root, rot_euler=(0, -math.degrees(am), 0))
    colliders.append(("FountainPoolCol", (fx, Y0 + 0.4, fz), (7.6, 0.85, 7.6)))

    # Shimmering Fountain Water Disk with Floating Petals (Submesh 5 = Water)
    w_rings = []
    w_uvs = []
    for r_f, uv_r in [(0.15, 0.04), (3.60, 0.48)]:
        ring, uv_row = [], []
        for s in range(16):
            ang = 2.0 * math.pi * (s / 16.0)
            ring.append((fx + r_f * math.cos(ang), Y0 + 0.54, fz + r_f * math.sin(ang)))
            uv_row.append((0.5 + uv_r * math.cos(ang), 0.5 + uv_r * math.sin(ang)))
        w_rings.append(ring)
        w_uvs.append(uv_row)
    mb.add_tube(5, w_rings, w_uvs, w_root, closed_loop=True, cap_start=False, cap_end=False)

    # Central 2-Tier Sculpted Sandstone & Gold Fountain Spout
    mb.add_swept_tube(
        0,
        [(fx, Y0, fz), (fx, Y0 + 1.0, fz), (fx, Y0 + 1.15, fz), (fx, Y0 + 1.9, fz), (fx, Y0 + 2.05, fz), (fx, Y0 + 2.65, fz)],
        [(0.65, 0.65), (0.35, 0.35), (1.15, 1.15), (0.28, 0.28), (0.68, 0.68), (0.12, 0.12)],
        (0.74, 0.05, 0.98, 0.95), w_root, n_seg=12,
    )
    mb.add_ellipsoid(3, (fx, Y0 + 2.78, fz), (0.16, 0.22, 0.16), (0.1, 0.1, 0.9, 0.9), w_root, lat_segs=6, lon_segs=8)

    # 2. Courtyard Cushioned Royal Diwan Benches & Brass Lanterns (Image 3)
    for dx, dz, rot_y in [(-8.6, -9.5, 90), (-8.6, -0.5, 90), (8.6, -9.5, -90), (8.6, -0.5, -90)]:
        bw, bd = (2.4, 1.05) if rot_y == 0 else (1.05, 2.4)
        add_solid_box(mb, 2, dx - bw * 0.5, dx + bw * 0.5, Y0, Y0 + 0.38, dz - bd * 0.5, dz + bd * 0.5, uv_box=(0.05, 0.05, 0.45, 0.45), colliders=colliders, col_name="Diwan")
        add_solid_box(mb, 4, dx - bw * 0.46, dx + bw * 0.46, Y0 + 0.38, Y0 + 0.52, dz - bd * 0.46, dz + bd * 0.46, uv_box=(0.05, 0.05, 0.95, 0.95))

    # Standing Brass Lanterns flanking Fountain & Throne Dais
    for lx, lz in [(-4.8, -9.8), (4.8, -9.8), (-4.8, -0.2), (4.8, -0.2), (-4.2, 10.2), (4.2, 10.2), (-4.2, 19.2), (4.2, 19.2)]:
        mb.add_swept_tube(3, [(lx, Y0, lz), (lx, Y0 + 0.95, lz)], [(0.20, 0.20), (0.10, 0.10)], (0.1, 0.1, 0.9, 0.9), w_root, n_seg=8)
        # Glowing Amber Lantern Core (Top-Right of PropsNPC: u 0.55..0.95, v 0.55..0.95)
        add_solid_box(mb, 6, lx - 0.16, lx + 0.16, Y0 + 0.95, Y0 + 1.42, lz - 0.16, lz + 0.16, uv_box=(0.56, 0.56, 0.94, 0.94))
        mb.add_swept_tube(3, [(lx, Y0 + 1.42, lz), (lx, Y0 + 1.65, lz)], [(0.24, 0.24), (0.04, 0.04)], (0.1, 0.1, 0.9, 0.9), w_root, n_seg=8)

    # Potted Courtyard Palms (Image 3)
    for px, pz in [(-9.4, -13.2), (9.4, -13.2), (-9.4, 3.2), (9.4, 3.2), (-6.8, 3.4), (6.8, 3.4)]:
        mb.add_swept_tube(0, [(px, Y0, pz), (px, Y0 + 0.55, pz)], [(0.28, 0.28), (0.42, 0.42)], (0.74, 0.05, 0.98, 0.95), w_root, n_seg=8)
        # Palm fronds (Top-Left of PropsNPC: u 0.05..0.45, v 0.55..0.95)
        for fi in range(6):
            ang = math.radians(fi * 60.0)
            fx1, fz1 = px + math.cos(ang) * 0.95, pz + math.sin(ang) * 0.95
            mb.add_swept_tube(6, [(px, Y0 + 0.65, pz), (px + math.cos(ang) * 0.5, Y0 + 1.45, pz + math.sin(ang) * 0.5), (fx1, Y0 + 1.25, fz1)], [(0.08, 0.04), (0.20, 0.04), (0.04, 0.02)], (0.06, 0.56, 0.44, 0.94), w_root, n_seg=5)

    # 3. Throne Room Royal Crimson & Gold Carpet Runner (z = +6.0 .. +20.0)
    add_solid_box(mb, 4, -2.1, 2.1, Y0 + 0.005, Y0 + 0.035, 6.0, 20.0, uv_box=(0.0, 0.0, 1.0, 1.0))

    # 4. East Wing Council Chamber Furniture (x = +14..+27, z = -12..+4)
    add_solid_box(mb, 2, 18.5, 22.5, Y0, Y0 + 0.85, -5.8, -2.2, uv_box=(0.05, 0.05, 0.45, 0.45), colliders=colliders, col_name="CouncilTable")
    add_solid_box(mb, 4, 17.0, 24.0, Y0, Y0 + 0.02, -7.5, -0.5, uv_box=(0.0, 0.0, 1.0, 1.0))
    # Golden Scrolls & Central Brass Lamp on Council Table
    mb.add_swept_tube(3, [(20.5, Y0 + 0.85, -4.0), (20.5, Y0 + 1.30, -4.0)], [(0.16, 0.16), (0.04, 0.04)], (0.1, 0.1, 0.9, 0.9), w_root, n_seg=8)
    for cz in (-6.6, -1.4):
        add_solid_box(mb, 4, 18.8, 22.2, Y0, Y0 + 0.48, cz - 0.45, cz + 0.45, uv_box=(0.05, 0.05, 0.95, 0.95), colliders=colliders, col_name="CouncilBench")

    # 5. West Wing Armory & Treasury (x = -27..-14, z = -12..+4)
    add_solid_box(mb, 4, -24.0, -17.0, Y0, Y0 + 0.02, -7.5, -0.5, uv_box=(0.0, 0.0, 1.0, 1.0))
    for rx in (-24.5, -21.0, -17.5):
        # Gold-banded Treasure Chests along South Wall
        add_solid_box(mb, 2, rx - 0.65, rx + 0.65, Y0, Y0 + 0.68, -11.2, -10.2, uv_box=(0.05, 0.05, 0.45, 0.45), colliders=colliders, col_name="Chest")
        add_solid_box(mb, 3, rx - 0.68, rx + 0.68, Y0 + 0.55, Y0 + 0.72, -11.22, -10.18, uv_box=(0.1, 0.1, 0.9, 0.9))
        # Weapon Racks with Golden Spears along North Wall
        add_solid_box(mb, 2, rx - 0.8, rx + 0.8, Y0, Y0 + 1.9, 2.4, 2.7, uv_box=(0.05, 0.05, 0.45, 0.45), colliders=colliders, col_name="WeaponRack")
        for sx in (-0.45, 0.0, 0.45):
            mb.add_swept_tube(3, [(rx + sx, Y0 + 0.1, 2.55), (rx + sx, Y0 + 2.35, 2.55)], [(0.03, 0.03), (0.06, 0.02)], (0.1, 0.1, 0.9, 0.9), w_root, n_seg=6)

    # 6. North-West Royal Quarters (x = -25..-11, z = +8..+22)
    # Royal Four-Poster Canopy Bed at (-21.0, Y0, 16.5)
    add_solid_box(mb, 2, -23.4, -18.6, Y0, Y0 + 0.55, 14.5, 19.5, uv_box=(0.05, 0.05, 0.45, 0.45), colliders=colliders, col_name="RoyalBed")
    add_solid_box(mb, 4, -23.2, -18.8, Y0 + 0.55, Y0 + 0.78, 14.7, 19.3, uv_box=(0.05, 0.05, 0.95, 0.95))
    for bx in (-23.3, -18.7):
        for bz in (14.6, 19.4):
            mb.add_swept_tube(3, [(bx, Y0 + 0.55, bz), (bx, Y0 + 3.2, bz)], [(0.07, 0.07)] * 2, (0.1, 0.1, 0.9, 0.9), w_root, n_seg=8)
    add_solid_box(mb, 4, -23.5, -18.5, Y0 + 3.15, Y0 + 3.35, 14.4, 19.6, uv_box=(0.05, 0.05, 0.95, 0.95))
    add_solid_box(mb, 4, -19.5, -14.0, Y0, Y0 + 0.02, 11.0, 18.0, uv_box=(0.0, 0.0, 1.0, 1.0))

    # 7. North-East Sacred Puja Shrine Room (x = +11..+25, z = +8..+22)
    add_solid_box(mb, 4, 14.0, 21.0, Y0, Y0 + 0.02, 11.5, 18.5, uv_box=(0.0, 0.0, 1.0, 1.0))
    add_solid_box(mb, 0, 20.5, 23.2, Y0, Y0 + 1.05, 13.0, 17.0, uv_box=(0.74, 0.05, 0.98, 0.95), colliders=colliders, col_name="PujaAltar")
    add_chhatri_dome(mb, 21.8, Y0 + 1.05, 15.0, width=2.2, height=3.2)
    for lz in (13.3, 16.7):
        mb.add_swept_tube(3, [(19.8, Y0, lz), (19.8, Y0 + 1.15, lz)], [(0.18, 0.18), (0.10, 0.10)], (0.1, 0.1, 0.9, 0.9), w_root, n_seg=8)
        mb.add_ellipsoid(6, (19.8, Y0 + 1.24, lz), (0.11, 0.12, 0.11), (0.56, 0.56, 0.94, 0.94), w_root, lat_segs=6, lon_segs=8)

    mb.compute_normals()
    return mb


# ---------------------------------------------------------------------------
# 8 Static Palace Characters (Guards, Courtiers, Maidens)
# ---------------------------------------------------------------------------

def build_static_npcs(colliders: List) -> MeshBuilder:
    """Sculpt 8 static traditional Ayodhya Palace NPCs placed around Gate, Courtyard, Throne Room, and Chambers."""
    mb = MeshBuilder("AyodhyaPalace_StaticNPCs", MAT_NAMES)
    w_root = lambda *_: [(0, 1.0)]
    Y0 = 1.20

    def add_npc(x: float, y: float, z: float, yaw_deg: float, role: str) -> None:
        rm = mat4_from_trs((x, y, z), quat_from_euler_xyz(0, yaw_deg, 0))

        def xf(pt):
            res = rm @ np.array([pt[0], pt[1], pt[2], 1.0])
            return (float(res[0]), float(res[1]), float(res[2]))

        def add_part(submesh, pts, rads, uv_box, n_seg=8):
            xpts = [xf(p) for p in pts]
            mb.add_swept_tube(submesh, xpts, rads, uv_box, w_root, n_seg=n_seg)

        # Skin UV: (0.05, 0.05, 0.22, 0.45), Hair UV: (0.28, 0.05, 0.46, 0.45)
        # Saffron Robe UV: (0.54, 0.05, 0.72, 0.45), Teal Robe UV: (0.78, 0.05, 0.96, 0.45)
        skin_uv = (0.05, 0.05, 0.22, 0.45)
        hair_uv = (0.28, 0.05, 0.46, 0.45)
        robe_uv = (0.54, 0.05, 0.72, 0.45) if role in ("guard", "maiden_saffron") else (0.78, 0.05, 0.96, 0.45)
        robe_sub = 4 if role == "guard" else 6  # Crimson for guards, Saffron/Teal for courtiers/maidens

        # Lower robe / dhoti / saree
        add_part(robe_sub, [(0, 0.04, 0), (0, 0.48, 0), (0, 0.92, 0)], [(0.19, 0.17), (0.16, 0.14), (0.15, 0.12)], (0.1, 0.1, 0.9, 0.9) if robe_sub == 4 else robe_uv, n_seg=10)
        # Torso tunic / blouse
        add_part(robe_sub, [(0, 0.92, 0), (0, 1.22, 0), (0, 1.42, 0)], [(0.15, 0.12), (0.18, 0.13), (0.16, 0.11)], (0.1, 0.1, 0.9, 0.9) if robe_sub == 4 else robe_uv, n_seg=10)
        # Head & Neck
        add_part(6, [(0, 1.42, 0), (0, 1.54, 0), (0, 1.66, 0), (0, 1.74, 0)], [(0.05, 0.05), (0.095, 0.10), (0.09, 0.095), (0.05, 0.05)], skin_uv, n_seg=10)
        # Arms at sides (or right arm forward for spear guard)
        add_part(6, [(-0.18, 1.38, 0), (-0.21, 1.12, 0.02), (-0.20, 0.88, 0.04)], [(0.045, 0.045), (0.038, 0.038), (0.03, 0.03)], skin_uv, n_seg=6)
        if role == "guard":
            add_part(6, [(0.18, 1.38, 0), (0.24, 1.18, 0.16), (0.24, 1.15, 0.28)], [(0.045, 0.045), (0.04, 0.04), (0.032, 0.032)], skin_uv, n_seg=6)
            # Golden Armor Collar & Helmet + Tall Palace Spear
            add_part(3, [(0, 1.34, 0), (0, 1.43, 0)], [(0.19, 0.14), (0.15, 0.12)], (0.1, 0.1, 0.9, 0.9), n_seg=10)
            add_part(3, [(0, 1.68, 0), (0, 1.78, 0), (0, 1.85, 0)], [(0.105, 0.11), (0.08, 0.08), (0.02, 0.02)], (0.1, 0.1, 0.9, 0.9), n_seg=10)
            add_part(3, [(0.24, 0.0, 0.28), (0.24, 1.95, 0.28), (0.24, 2.28, 0.28)], [(0.022, 0.022), (0.022, 0.022), (0.004, 0.004)], (0.1, 0.1, 0.9, 0.9), n_seg=6)
        else:
            add_part(6, [(0.18, 1.38, 0), (0.21, 1.12, 0.02), (0.20, 0.88, 0.04)], [(0.045, 0.045), (0.038, 0.038), (0.03, 0.03)], skin_uv, n_seg=6)
            if role == "courtier":
                # Royal Turban (Pagdi)
                add_part(6, [(0, 1.67, 0), (0, 1.76, 0), (0, 1.82, 0)], [(0.11, 0.115), (0.105, 0.11), (0.05, 0.05)], (0.54, 0.05, 0.72, 0.45), n_seg=10)
            else:
                # Hair & Bun for Maiden
                add_part(6, [(0, 1.67, -0.02), (0, 1.50, -0.09), (0, 1.32, -0.10)], [(0.10, 0.10), (0.07, 0.05), (0.04, 0.03)], hair_uv, n_seg=8)

        colliders.append((f"NPC_{role}", (x, y + 0.9, z), (0.55, 1.8, 0.55)))

    # Place 8 Static Palace Characters:
    add_npc(-4.1, Y0, -23.6, 180, "guard")          # Left Gate Guard
    add_npc(4.1, Y0, -23.6, 180, "guard")           # Right Gate Guard
    add_npc(-4.5, Y0, 19.6, 180, "guard")           # Throne Room Left Guard
    add_npc(4.5, Y0, 19.6, 180, "guard")            # Throne Room Right Guard
    add_npc(6.2, Y0, -8.5, -125, "courtier")        # Courtyard Minister 1
    add_npc(17.6, Y0, -3.8, 90, "courtier")         # Council Chamber Minister 2
    add_npc(-6.0, Y0, -7.0, 115, "maiden_saffron")  # Courtyard Attendant
    add_npc(-16.0, Y0, 13.0, -45, "maiden_teal")    # Royal Chamber Attendant

    mb.compute_normals()
    return mb


def write_palace_binary_data(
    out_path: str,
    meshes: List[MeshBuilder],
    colliders: List[Tuple[str, Tuple[float, float, float], Tuple[float, float, float]]],
) -> None:
    root_bone = [{"name": "Root", "parent": -1, "localPos": [0, 0, 0], "localRot": [0, 0, 0, 1], "worldPos": [0, 0, 0], "invBindPose": [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1]}]
    buf = bytearray(b"AYOD3D01")
    buf.extend(struct.pack("<H", len(meshes)))
    for mb in meshes:
        _write_mesh_bin(buf, mb, root_bone)

    buf.extend(struct.pack("<I", len(colliders)))
    for cname, center, size in colliders:
        _write_str(buf, cname)
        buf.extend(struct.pack("<6f", center[0], center[1], center[2], size[0], size[1], size[2]))

    with open(out_path, "wb") as f:
        f.write(buf)


def main() -> None:
    os.makedirs(DATA_DIR, exist_ok=True)
    os.makedirs(EXPORT_DIR, exist_ok=True)
    os.makedirs(PREVIEW_DIR, exist_ok=True)

    struct_mb, colliders = build_palace_structure()
    door_l_mb = build_palace_door_leaf(True)
    door_r_mb = build_palace_door_leaf(False)
    throne_mb = build_golden_throne()
    props_mb = build_palace_props(colliders)
    npcs_mb = build_static_npcs(colliders)

    for m in (struct_mb, door_l_mb, door_r_mb, throne_mb, props_mb, npcs_mb):
        print(f"Built {m.name}: {len(m.positions)} verts, {m.total_triangles()} tris")

    bytes_path = os.path.join(DATA_DIR, "Palace3DData.bytes")
    write_palace_binary_data(bytes_path, [struct_mb, door_l_mb, door_r_mb, throne_mb, props_mb, npcs_mb], colliders)
    print(f"Saved Unity 3D binary data -> {bytes_path} ({os.path.getsize(bytes_path) / 1024:.1f} KB), {len(colliders)} colliders")

    tex_files = [os.path.join(TEX_DIR, f"{m}.png") for m in MAT_NAMES]
    tex_imgs = [np.array(Image.open(p).convert("RGB")) for p in tex_files]

    # Export standalone portable GLB of the full palace assembly
    comb = MeshBuilder("AyodhyaPalace_Full", MAT_NAMES)
    offset_transforms = [
        (struct_mb, (0.0, 0.0, 0.0)),
        (door_l_mb, (-2.15, 1.20, -21.0)),
        (door_r_mb, (2.15, 1.20, -21.0)),
        (throne_mb, (0.0, 1.95, 23.4)),
        (props_mb, (0.0, 0.0, 0.0)),
        (npcs_mb, (0.0, 0.0, 0.0)),
    ]
    for src, off in offset_transforms:
        base_v = len(comb.positions)
        for vi in range(len(src.positions)):
            p = src.positions[vi]
            comb.add_vertex((p[0] + off[0], p[1] + off[1], p[2] + off[2]), src.uvs[vi], [(0, 1.0)], src.normals[vi])
        for si, tris in enumerate(src.submeshes):
            comb.submeshes[si].extend([idx + base_v for idx in tris])

    root_bone = [{"name": "Root", "parent": -1, "localPos": [0, 0, 0], "localRot": [0, 0, 0, 1], "worldPos": [0, 0, 0], "invBindPose": [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1]}]
    export_glb(
        os.path.join(EXPORT_DIR, "AyodhyaPalace.glb"),
        comb, root_bone, tex_files,
        [0.0, 0.05, 0.15, 0.80, 0.0, 0.10, 0.05],
        [0.72, 0.38, 0.65, 0.28, 0.78, 0.15, 0.55],
    )
    print("Exported portable GLB ->", os.path.join(EXPORT_DIR, "AyodhyaPalace.glb"))

    # Render verification previews!
    all_pts = np.array(comb.positions)
    # 1. Exterior Front 3/4 view (Steps, Giant Gate, Corner Chhatris, Main Central Dome)
    render_preview(os.path.join(PREVIEW_DIR, "palace_01_exterior.png"), [(comb, all_pts, tex_imgs)], cam_pos=(26.0, 16.0, -48.0), look_at=(0.0, 7.5, -12.0), width=760, height=520, fov_deg=44.0)
    # 2. Giant Door Closeup
    render_preview(os.path.join(PREVIEW_DIR, "palace_02_giant_gate.png"), [(comb, all_pts, tex_imgs)], cam_pos=(3.5, 4.2, -32.5), look_at=(0.0, 3.8, -21.0), width=640, height=560, fov_deg=40.0)
    # 3. Courtyard Fountain, Colonnade, Diwans, Palms, Static NPCs
    render_preview(os.path.join(PREVIEW_DIR, "palace_03_courtyard.png"), [(comb, all_pts, tex_imgs)], cam_pos=(-7.5, 6.5, -14.5), look_at=(0.0, 2.5, -2.0), width=760, height=520, fov_deg=52.0)
    # 4. Throne Room Interior (Golden Lion Throne, Dais, Carpet, Guards)
    render_preview(os.path.join(PREVIEW_DIR, "palace_04_throne_room.png"), [(comb, all_pts, tex_imgs)], cam_pos=(0.0, 4.5, 9.5), look_at=(0.0, 3.2, 23.0), width=760, height=520, fov_deg=48.0)
    print("Rendered Ayodhya Palace previews ->", PREVIEW_DIR)


if __name__ == "__main__":
    main()
