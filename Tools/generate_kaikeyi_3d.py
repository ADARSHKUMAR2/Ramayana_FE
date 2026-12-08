#!/usr/bin/env python3
"""
Procedural 3D Sculpting, Rigging, Skinning, Animation, and Binary Pack
for Queen Kaikeyi (Project Ayodhya) matching portrait reference.

Outputs:
  1. Assets/Art/Characters/Kaikeyi/Data/Kaikeyi3DData.bytes (`KAIK3D01`)
  2. Tools/previews/kaikeyi_{01_front,02_side,03_back,04_face_crown}.png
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
    eval_skeleton_world_mats,
    skin_mesh_positions,
    render_preview,
    validate_mesh,
    _write_str,
    _write_mesh_bin,
)
from generate_sita_3d import build_sita_skeleton
from generate_ch1_npcs_3d import _add_closed_drape_loop


ROOT_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TEX_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Characters", "Kaikeyi", "Textures")
DATA_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Characters", "Kaikeyi", "Data")
PREVIEW_DIR = os.path.join(ROOT_DIR, "Tools", "previews")


def build_kaikeyi_mesh(bones: List[Dict]) -> MeshBuilder:
    b_idx = {b["name"]: i for i, b in enumerate(bones)}
    mb = MeshBuilder(
        "Kaikeyi_Mesh",
        ["Kaikeyi_Skin", "Kaikeyi_Hair", "Kaikeyi_Saree", "Kaikeyi_Blouse", "Kaikeyi_Ornaments"],
    )

    def w_torso(p, *_):
        y = p[1]
        if y < 0.96:
            return [(b_idx["Hips"], 0.75), (b_idx["Spine"], 0.25)]
        if y < 1.09:
            t = (y - 0.96) / 0.13
            return [(b_idx["Hips"], (1 - t) * 0.4), (b_idx["Spine"], 0.6 + t * 0.4)]
        if y < 1.23:
            t = (y - 1.09) / 0.14
            return [(b_idx["Spine"], 1 - t), (b_idx["Chest"], t)]
        if y < 1.35:
            t = (y - 1.23) / 0.12
            return [(b_idx["Chest"], 1 - t), (b_idx["UpperChest"], t)]
        return [(b_idx["UpperChest"], 0.7), (b_idx["Neck"], 0.3)]

    def w_head(p, *_):
        if p[1] < 1.46:
            return [(b_idx["Neck"], 0.55), (b_idx["Head"], 0.45)]
        return [(b_idx["Head"], 1.0)]

    def w_arm(side: str):
        sh = b_idx[f"{side}Shoulder"]
        ua = b_idx[f"{side}UpperArm"]
        la = b_idx[f"{side}LowerArm"]
        ha = b_idx[f"{side}Hand"]
        sign = -1.0 if side == "Left" else 1.0

        def fn(p, *_):
            ax = p[0] * sign
            if ax < 0.135:
                return [(b_idx["UpperChest"], 0.35), (sh, 0.65)]
            if ax < 0.21:
                t = (ax - 0.135) / 0.075
                return [(sh, 1 - t), (ua, t)]
            if ax < 0.35:
                return [(ua, 1.0)]
            if ax < 0.41:
                t = (ax - 0.35) / 0.06
                return [(ua, 1 - t), (la, t)]
            if ax < 0.57:
                return [(la, 1.0)]
            if ax < 0.62:
                t = (ax - 0.57) / 0.05
                return [(la, 1 - t), (ha, t)]
            return [(ha, 1.0)]

        return fn

    def w_leg(side: str):
        ul = b_idx[f"{side}UpperLeg"]
        ll = b_idx[f"{side}LowerLeg"]
        ft = b_idx[f"{side}Foot"]
        to = b_idx[f"{side}Toes"]

        def fn(p, *_):
            y = p[1]
            if y > 0.83:
                return [(b_idx["Hips"], 0.5), (ul, 0.5)]
            if y > 0.50:
                return [(ul, 1.0)]
            if y > 0.42:
                t = (0.50 - y) / 0.08
                return [(ul, 1 - t), (ll, t)]
            if y > 0.10:
                return [(ll, 1.0)]
            if y > 0.05:
                t = (0.10 - y) / 0.05
                return [(ll, 1 - t), (ft, t)]
            if p[2] > 0.075:
                return [(ft, 0.3), (to, 0.7)]
            return [(ft, 1.0)]

        return fn

    # --- 1. TORSO & NECK (Skin: Submesh 0) ---
    torso_levels = [
        (0.88, 0.145, 0.110, 0.115, 0.000),
        (0.98, 0.132, 0.098, 0.105, 0.000),
        (1.09, 0.106, 0.082, 0.088, 0.002),
        (1.18, 0.122, 0.096, 0.096, 0.005),
        (1.27, 0.144, 0.116, 0.104, 0.008),
        (1.35, 0.138, 0.094, 0.094, 0.000),
        (1.40, 0.050, 0.048, 0.050, -0.008),
        (1.48, 0.040, 0.039, 0.042, -0.010),
    ]
    n_tseg = 18
    t_rings, t_uvs = [], []
    for li, (y, rx, rzf, rzb, zs) in enumerate(torso_levels):
        ring, uv_row = [], []
        for s in range(n_tseg):
            ang = 2.0 * math.pi * (s / float(n_tseg))
            ca, sa = math.cos(ang), math.sin(ang)
            rz = rzf if sa >= 0 else rzb
            ring.append((rx * ca, y, zs + rz * sa))
            uv_row.append((0.08 + 0.34 * (s / float(n_tseg)), 0.1 + 0.8 * (li / float(len(torso_levels) - 1))))
        t_rings.append(ring)
        t_uvs.append(uv_row)
    mb.add_tube(0, t_rings, t_uvs, w_torso, closed_loop=True, cap_start=True, cap_end=True)

    # --- 2. SCULPTED SYMMETRICAL ROYAL HEAD & FACE (Skin: Submesh 0) ---
    def eval_head_point(v_lat: float, theta: float) -> Tuple[float, float, float]:
        phi = -math.pi * 0.46 + math.pi * 0.92 * v_lat
        cp, sp = math.cos(phi), math.sin(phi)
        ca, sa = math.cos(theta), math.sin(theta)

        hx = 0.077 * cp * ca
        hy = 1.558 + 0.107 * sp
        hz = 0.004 + 0.088 * cp * sa

        if v_lat < 0.38:
            jaw_t = (0.38 - v_lat) / 0.38
            hx *= 1.0 - 0.32 * (jaw_t ** 1.15)
            if sa > 0.25:
                chin_w = math.exp(-((ca / 0.30) ** 2)) * math.exp(-(((v_lat - 0.12) / 0.075) ** 2))
                hz += 0.007 * chin_w
            elif sa < 0:
                hz *= 1.0 - 0.15 * jaw_t

        if sa > 0.55:
            eye_side = math.exp(-(((abs(ca) - 0.32) / 0.17) ** 2))
            eye_vert = math.exp(-(((v_lat - 0.50) / 0.07) ** 2))
            hz -= 0.0045 * eye_side * eye_vert

            cheek_side = math.exp(-(((abs(ca) - 0.46) / 0.20) ** 2))
            cheek_vert = math.exp(-(((v_lat - 0.38) / 0.09) ** 2))
            hz += 0.0045 * cheek_side * cheek_vert

            if 0.29 <= v_lat <= 0.53:
                nose_lat = math.exp(-((ca / 0.13) ** 2))
                if v_lat >= 0.35:
                    nose_prof = ((0.53 - v_lat) / 0.18) ** 0.85
                else:
                    nose_prof = max(0.0, (v_lat - 0.29) / 0.06) ** 1.4
                hz += 0.017 * nose_lat * nose_prof

            brow_w = math.exp(-((ca / 0.50) ** 2)) * math.exp(-(((v_lat - 0.57) / 0.05) ** 2))
            hz += 0.003 * brow_w

            lip_w = math.exp(-((ca / 0.21) ** 2)) * math.exp(-(((v_lat - 0.23) / 0.036) ** 2))
            hz += 0.004 * lip_w

        return (hx, hy, hz)

    head_rings, head_uvs = [], []
    lat_n, lon_n = 24, 32
    for i in range(lat_n + 1):
        v_lat = i / float(lat_n)
        ring, uv_row = [], []
        for j in range(lon_n):
            theta = 2.0 * math.pi * (j / float(lon_n))
            ca, sa = math.cos(theta), math.sin(theta)
            ring.append(eval_head_point(v_lat, theta))
            if sa >= 0.0:
                u = 0.75 + 0.21 * ca
            elif ca >= 0.0:
                u = 0.96 + 0.03 * (1.0 - ca)
            else:
                u = 0.54 - 0.03 * (1.0 + ca)
            uv_row.append((u, 0.08 + 0.84 * v_lat))
        head_rings.append(ring)
        head_uvs.append(uv_row)
    mb.add_tube(0, head_rings, head_uvs, w_head, closed_loop=True, cap_start=True, cap_end=True)

    for sign in (-1, 1):
        mb.add_ellipsoid(
            0, (sign * 0.078, 1.548, -0.005), (0.012, 0.025, 0.015),
            (0.10, 0.25, 0.35, 0.65), w_head, lat_segs=6, lon_segs=8,
        )

    # --- 3. SLENDER ARMS & HANDS (Skin: Submesh 0) ---
    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        arm_wf = w_arm(side)
        arm_pts = [
            (sign * 0.125, 1.33, 0.00),
            (sign * 0.175, 1.33, 0.00),
            (sign * 0.270, 1.33, 0.00),
            (sign * 0.380, 1.33, -0.004),
            (sign * 0.480, 1.33, 0.00),
            (sign * 0.585, 1.33, 0.00),
            (sign * 0.635, 1.33, 0.004),
            (sign * 0.680, 1.33, 0.006),
        ]
        arm_radii = [
            (0.044, 0.044), (0.042, 0.042), (0.036, 0.038), (0.031, 0.032),
            (0.032, 0.032), (0.024, 0.026), (0.017, 0.034), (0.012, 0.028),
        ]
        mb.add_swept_tube(0, arm_pts, arm_radii, (0.08, 0.15, 0.40, 0.85), arm_wf, n_seg=10)

        hand_b, th_b, in_b = b_idx[f"{side}Hand"], b_idx[f"{side}Thumb1"], b_idx[f"{side}Index1"]
        mb.add_swept_tube(
            0,
            [(sign * 0.615, 1.32, 0.026), (sign * 0.648, 1.312, 0.042), (sign * 0.67, 1.308, 0.054)],
            [(0.010, 0.010), (0.009, 0.009), (0.007, 0.007)],
            (0.10, 0.20, 0.30, 0.50), lambda *_: [(th_b, 0.8), (hand_b, 0.2)], n_seg=6,
        )
        for fi, z_off in enumerate([0.020, 0.006, -0.008, -0.020]):
            flen = 0.054 if fi in (1, 2) else 0.046
            mb.add_swept_tube(
                0,
                [(sign * 0.675, 1.33, z_off), (sign * (0.675 + flen * 0.55), 1.328, z_off), (sign * (0.675 + flen), 1.324, z_off)],
                [(0.008, 0.008), (0.007, 0.007), (0.0055, 0.0055)],
                (0.10, 0.20, 0.30, 0.50), lambda *_: [(in_b, 0.75), (hand_b, 0.25)], n_seg=6,
            )

    # --- 4. ANKLES & BARE FEET (Skin: Submesh 0) ---
    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        leg_wf = w_leg(side)
        cx = sign * 0.085
        mb.add_swept_tube(
            0,
            [(cx, 0.84, 0.0), (cx, 0.45, 0.0), (cx, 0.14, 0.0), (cx, 0.06, 0.0), (cx, 0.022, 0.008)],
            [(0.054, 0.056), (0.040, 0.042), (0.030, 0.032), (0.027, 0.029), (0.028, 0.038)],
            (0.08, 0.15, 0.40, 0.85), leg_wf, n_seg=8,
        )
        mb.add_swept_tube(
            0,
            [(cx, 0.030, -0.020), (cx, 0.026, 0.030), (cx, 0.021, 0.090), (cx, 0.015, 0.142)],
            [(0.030, 0.028), (0.032, 0.022), (0.034, 0.018), (0.028, 0.012)],
            (0.10, 0.15, 0.35, 0.55), leg_wf, n_seg=8,
        )

    # --- 5. DARK WAVY CENTER-PARTED HAIR & TEMPLE CURLS (Submesh 1) ---
    def hairline_v_at(theta: float) -> float:
        sa = math.sin(theta)
        ca = math.cos(theta)
        part_dip = 0.014 * math.exp(-((ca / 0.14) ** 2)) if sa > 0.5 else 0.0
        base_v = (0.56 + 0.22 * (sa ** 0.85) - part_dip) if sa >= 0.0 else (0.56 - 0.34 * ((-sa) ** 0.75))
        return max(0.20, min(0.84, base_v))

    h_rings, h_uvs = [], []
    head_c = np.array([0.0, 1.558, 0.004])
    for i in range(13):
        t_h = i / 12.0
        ring, uv_row = [], []
        for j in range(32):
            theta = 2.0 * math.pi * (j / 32.0)
            v_start = hairline_v_at(theta)
            v_lat = v_start + (0.985 - v_start) * t_h
            sx, sy, sz = eval_head_point(v_lat, theta)
            p_vec = np.array([sx, sy, sz])
            out_dir = p_vec - head_c
            out_dir /= max(1e-6, np.linalg.norm(out_dir))
            thick = -0.001 + 0.015 * math.sin(min(1.0, t_h * 1.4) * math.pi * 0.5)
            if math.sin(theta) < -0.2:
                thick += 0.007 * t_h
            hp = p_vec + out_dir * thick
            ring.append((float(hp[0]), float(hp[1]), float(hp[2])))
            uv_row.append((0.06 + 0.88 * (j / 32.0), 0.06 + 0.88 * t_h))
        h_rings.append(ring)
        h_uvs.append(uv_row)
    mb.add_tube(1, h_rings, h_uvs, w_head, closed_loop=True, cap_start=False, cap_end=True)

    # Full wavy temple locks framing sides of face (`media_1796663458149_129d1b28.jpg`)
    for sgn in (-1.0, 1.0):
        mb.add_swept_tube(
            1,
            [(sgn * 0.062, 1.635, 0.035), (sgn * 0.086, 1.595, 0.025), (sgn * 0.082, 1.540, 0.005), (sgn * 0.072, 1.485, -0.025)],
            [(0.016, 0.014), (0.020, 0.018), (0.020, 0.018), (0.015, 0.015)],
            (0.08, 0.08, 0.90, 0.90), w_head, n_seg=7,
        )

    def w_long_hair(p, *_):
        y = p[1]
        if y > 1.48:
            return [(b_idx["Head"], 1.0)]
        if y > 1.32:
            t = (1.48 - y) / 0.16
            return [(b_idx["Head"], 1 - t), (b_idx["HairUpper"], t)]
        t = max(0.0, min(1.0, (1.32 - y) / 0.22))
        return [(b_idx["HairUpper"], 1 - t), (b_idx["HairLower"], t)]

    mb.add_ellipsoid(1, (0.0, 1.565, -0.095), (0.048, 0.042, 0.038), (0.08, 0.08, 0.90, 0.90), w_head, lat_segs=8, lon_segs=10)
    for lx, lz in [(-0.055, -0.075), (-0.028, -0.098), (0.0, -0.105), (0.028, -0.098), (0.055, -0.075)]:
        pts = [(lx * 0.9, 1.55, lz), (lx * 1.05, 1.42, lz - 0.022), (lx * 1.15, 1.28, lz - 0.028), (lx * 1.1, 1.14, lz - 0.02), (lx * 0.95, 1.04, lz - 0.01)]
        rads = [(0.022, 0.018), (0.030, 0.022), (0.028, 0.020), (0.022, 0.016), (0.010, 0.008)]
        mb.add_swept_tube(1, pts, rads, (0.08, 0.08, 0.90, 0.90), w_long_hair, n_seg=8)

    # --- 6. MAGENTA-PLUM SILK SAREE, ORNATE ZARI BORDER & HEAD VEIL (`Odhni`) (Submesh 2) ---
    def w_saree_skirt(p, *_):
        y, x = p[1], p[0]
        if y > 0.86:
            return [(b_idx["Hips"], 1.0)]
        hip_w = max(0.0, min(1.0, (y - 0.65) / 0.21)) * 0.55
        rem = 1.0 - hip_w
        lr_t = max(0.0, min(1.0, (x + 0.055) / 0.11))
        lw, rw = rem * (1.0 - lr_t), rem * lr_t
        if y > 0.48:
            return [(b_idx["Hips"], hip_w), (b_idx["LeftUpperLeg"], lw), (b_idx["RightUpperLeg"], rw)]
        knee_t = max(0.0, min(1.0, (0.48 - y) / 0.14))
        return [
            (b_idx["LeftUpperLeg"], lw * (1 - knee_t)), (b_idx["LeftLowerLeg"], lw * knee_t),
            (b_idx["RightUpperLeg"], rw * (1 - knee_t)), (b_idx["RightLowerLeg"], rw * knee_t),
        ]

    skirt_levels = [
        (0.075, 0.175, 0.155), (0.165, 0.165, 0.145), (0.320, 0.154, 0.132),
        (0.500, 0.148, 0.125), (0.680, 0.154, 0.128), (0.840, 0.162, 0.130), (0.945, 0.148, 0.114),
    ]
    sk_rings, sk_uvs = [], []
    for li, (y, rx, rz) in enumerate(skirt_levels):
        ring, uv_row = [], []
        for s in range(24):
            ang = 2.0 * math.pi * (s / 24.0)
            ca, sa = math.cos(ang), math.sin(ang)
            pleat = 0.010 * math.sin(ca * 24.0) if (sa > 0.45 and abs(ca) < 0.48 and li < 6) else 0.003 * math.sin(ang * 8.0)
            ring.append(((rx + pleat) * ca, y, (rz + pleat) * sa))
            if li == 0:
                uv_row.append((0.66, 0.05 + 0.90 * (s / 24.0)))
            elif li == 1:
                uv_row.append((0.97, 0.05 + 0.90 * (s / 24.0)))
            else:
                uv_row.append((0.04 + 0.56 * (s / 24.0), 0.06 + 0.88 * (li / 6.0)))
        sk_rings.append(ring)
        sk_uvs.append(uv_row)
    mb.add_tube(2, sk_rings, sk_uvs, w_saree_skirt, closed_loop=True, cap_start=True, cap_end=True)

    # Draped Diagonal Magenta-Plum Silk Pallu with Gold/Indigo Zari Border over Left Shoulder (`media_1796663458149_129d1b28.jpg`)
    pallu_pts = [
        (0.145, 0.92, 0.03),
        (0.095, 1.03, 0.125),
        (0.015, 1.18, 0.142),
        (-0.075, 1.32, 0.118),
        (-0.112, 1.388, -0.005),
        (-0.105, 1.32, -0.110),
        (-0.070, 1.12, -0.130),
        (-0.020, 0.88, -0.138),
    ]
    pallu_rad = [
        (0.052, 0.013), (0.062, 0.014), (0.068, 0.014), (0.060, 0.014),
        (0.056, 0.014), (0.062, 0.014), (0.070, 0.014), (0.076, 0.014),
    ]
    mb.add_swept_tube(2, pallu_pts, pallu_rad, (0.12, 0.05, 0.94, 0.95), w_torso, n_seg=8)

    # Flowing Back Veil (`Odhni`) behind hair & crown with ornate gold/indigo border
    def w_veil(p, *_):
        y = p[1]
        if y > 1.50:
            return [(b_idx["Head"], 0.65), (b_idx["VeilUpper"], 0.35)]
        if y > 1.24:
            t = (1.50 - y) / 0.26
            return [(b_idx["VeilUpper"], 1 - t), (b_idx["VeilMid"], t)]
        if y > 0.90:
            t = (1.24 - y) / 0.34
            return [(b_idx["VeilMid"], 1 - t), (b_idx["VeilLower"], t)]
        return [(b_idx["VeilLower"], 1.0)]

    veil_levels = [
        (0.62, 0.235, -0.175, 0.018), (0.88, 0.228, -0.165, 0.024), (1.16, 0.210, -0.150, 0.032),
        (1.42, 0.165, -0.110, 0.044), (1.56, 0.100, -0.048, 0.055), (1.635, 0.072, -0.015, 0.042),
    ]
    v_rings, v_uvs = [], []
    for li, (y, hw, zc, depth_curve) in enumerate(veil_levels):
        ring, uv_row = [], []
        for s in range(20):
            ang = 2.0 * math.pi * (s / 20.0)
            ca, sa = math.cos(ang), math.sin(ang)
            px = hw * ca
            py = y - (0.022 * (ca * ca) if li >= 4 else 0.0)
            pz = zc + 0.012 * sa - depth_curve * (1.0 - ca * ca) + depth_curve * 0.55
            ring.append((px, py, pz))
            if li == 0:
                uv_row.append((0.67, 0.05 + 0.90 * (s / 20.0)))
            elif li == 5:
                uv_row.append((0.94, 0.05 + 0.90 * (s / 20.0)))
            else:
                uv_row.append((0.06 + 0.52 * (s / 20.0), li / 5.0))
        v_rings.append(ring)
        v_uvs.append(uv_row)
    mb.add_tube(2, v_rings, v_uvs, w_veil, closed_loop=True, cap_start=True, cap_end=True)

    # --- 7. ROYAL INDIGO BROCADE BLOUSE (CHOLI) & GOLD-TRIMMED SLEEVES (Submesh 3) ---
    blouse_levels = [
        (1.175, 0.132, 0.106, 0.104, 0.005), (1.205, 0.138, 0.114, 0.106, 0.006),
        (1.275, 0.155, 0.128, 0.114, 0.008), (1.345, 0.154, 0.108, 0.106, 0.000),
        (1.385, 0.098, 0.075, 0.080, -0.005),
    ]
    bl_rings, bl_uvs = [], []
    for li, (y, rx, rzf, rzb, zs) in enumerate(blouse_levels):
        ring, uv_row = [], []
        for s in range(n_tseg):
            ang = 2.0 * math.pi * (s / float(n_tseg))
            ca, sa = math.cos(ang), math.sin(ang)
            rz = rzf if sa >= 0 else rzb
            ring.append((rx * ca, y, zs + rz * sa))
            u = (0.80 + 0.18 * (s / float(n_tseg))) if li in (0, 4) else (0.05 + 0.70 * (s / float(n_tseg)))
            uv_row.append((u, li / 4.0))
        bl_rings.append(ring)
        bl_uvs.append(uv_row)
    mb.add_tube(3, bl_rings, bl_uvs, w_torso, closed_loop=True, cap_start=True, cap_end=True)

    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        arm_wf = w_arm(side)
        mb.add_swept_tube(
            3, [(sign * 0.115, 1.33, 0.0), (sign * 0.175, 1.33, 0.0), (sign * 0.255, 1.33, 0.0)],
            [(0.056, 0.056), (0.052, 0.052), (0.046, 0.046)], (0.06, 0.05, 0.72, 0.95), arm_wf, n_seg=10,
        )
        mb.add_swept_tube(
            3, [(sign * 0.245, 1.33, 0.0), (sign * 0.270, 1.33, 0.0)],
            [(0.049, 0.049), (0.049, 0.049)], (0.80, 0.05, 0.98, 0.95), arm_wf, n_seg=10,
        )

    # --- 8. ROYAL GOLD CROWN (`MUKUT`), MAANG TIKKA, TIERED JEWELRY & BANGLES (Submesh 4) ---
    # Tall Imperial Ruby-Emerald Gold Tiara (`media_1796663458149_129d1b28.jpg`)
    crown_pts = []
    for k in range(15):
        tj = k / 14.0
        ang = math.pi * (0.06 + 0.88 * tj)
        arch = 0.046 * (math.sin(ang) ** 1.35)
        crown_pts.append((0.082 * math.cos(ang), 1.636 + arch, 0.012 + 0.072 * math.sin(ang)))
    mb.add_swept_tube(4, crown_pts, [(0.015, 0.016)] * len(crown_pts), (0.05, 0.10, 0.40, 0.90), w_head, n_seg=8)
    # Center Ruby Medallion & Spire + Side Emeralds (in Unity V=0 is image bottom: Ruby v=0.58..0.92, Emerald v=0.08..0.42)
    mb.add_ellipsoid(4, (0.0, 1.694, 0.088), (0.014, 0.018, 0.010), (0.74, 0.58, 0.96, 0.92), w_head, lat_segs=6, lon_segs=8)
    mb.add_ellipsoid(4, (0.0, 1.718, 0.080), (0.008, 0.012, 0.008), (0.05, 0.10, 0.40, 0.90), w_head, lat_segs=5, lon_segs=6)
    for sgn in (-1.0, 1.0):
        mb.add_ellipsoid(4, (sgn * 0.036, 1.678, 0.074), (0.008, 0.010, 0.007), (0.74, 0.08, 0.96, 0.42), w_head, lat_segs=5, lon_segs=6)

    # Maang Tikka (forehead gold pendant with central ruby)
    mb.add_swept_tube(4, [(0.0, 1.672, 0.068), (0.0, 1.644, 0.086), (0.0, 1.622, 0.092)], [(0.0035, 0.0035)] * 3, (0.05, 0.10, 0.40, 0.90), w_head, n_seg=6)
    mb.add_ellipsoid(4, (0.0, 1.610, 0.094), (0.010, 0.011, 0.005), (0.74, 0.58, 0.96, 0.92), w_head, lat_segs=6, lon_segs=8)

    # Ornate Jhumka Bell Earrings + Pearl Drop
    for sign in (-1, 1):
        ex = sign * 0.084
        mb.add_ellipsoid(4, (ex, 1.530, -0.005), (0.009, 0.009, 0.009), (0.05, 0.10, 0.40, 0.90), w_head, lat_segs=5, lon_segs=6)
        mb.add_swept_tube(4, [(ex, 1.525, -0.005), (ex, 1.498, -0.005)], [(0.008, 0.008), (0.017, 0.017)], (0.05, 0.10, 0.40, 0.90), w_head, n_seg=8)
        mb.add_ellipsoid(4, (ex, 1.492, -0.005), (0.007, 0.005, 0.007), (0.48, 0.10, 0.65, 0.90), w_head, lat_segs=5, lon_segs=6)

    # Multi-tiered Gold, Pearl, Ruby & Emerald Necklaces (closed twist-free chest loops clearing pallu/blouse!)
    choker_pts = [
        (-0.064, 1.41, 0.01), (-0.060, 1.39, 0.065), (0.0, 1.375, 0.082),
        (0.060, 1.39, 0.065), (0.064, 1.41, 0.01), (0.0, 1.42, -0.060),
    ]
    _add_closed_drape_loop(mb, 4, choker_pts, 0.009, 0.009, (0.05, 0.10, 0.40, 0.90), lambda *_: [(b_idx["UpperChest"], 0.75), (b_idx["Neck"], 0.25)], n_seg=8)
    mb.add_ellipsoid(4, (0.0, 1.372, 0.088), (0.014, 0.016, 0.007), (0.74, 0.58, 0.96, 0.92), lambda *_: [(b_idx["UpperChest"], 1.0)], lat_segs=6, lon_segs=8)

    mid_haar_pts = [
        (-0.072, 1.40, 0.02), (-0.072, 1.34, 0.128), (-0.048, 1.26, 0.155),
        (0.0, 1.22, 0.158), (0.048, 1.26, 0.155), (0.072, 1.34, 0.128),
        (0.072, 1.40, 0.02), (0.0, 1.41, -0.085),
    ]
    _add_closed_drape_loop(mb, 4, mid_haar_pts, 0.009, 0.009, (0.05, 0.10, 0.40, 0.90), w_torso, n_seg=8)
    mb.add_ellipsoid(4, (0.0, 1.215, 0.163), (0.015, 0.019, 0.008), (0.74, 0.08, 0.96, 0.42), lambda *_: [(b_idx["Chest"], 1.0)], lat_segs=6, lon_segs=8)

    rani_haar_pts = [
        (-0.076, 1.40, 0.02), (-0.078, 1.33, 0.132), (-0.055, 1.20, 0.160),
        (0.0, 1.11, 0.156), (0.055, 1.20, 0.160), (0.078, 1.33, 0.132),
        (0.076, 1.40, 0.02), (0.0, 1.41, -0.088),
    ]
    _add_closed_drape_loop(mb, 4, rani_haar_pts, 0.008, 0.008, (0.48, 0.10, 0.65, 0.90), w_torso, n_seg=8)
    mb.add_ellipsoid(4, (0.0, 1.102, 0.162), (0.016, 0.022, 0.008), (0.74, 0.58, 0.96, 0.92), lambda *_: [(b_idx["Chest"], 1.0)], lat_segs=6, lon_segs=8)

    # Ornate Gold Kamarbandh Waist Belt
    belt_rings, belt_uvs = [], []
    for li, (y, rx, rz) in enumerate([(0.925, 0.158, 0.124), (0.970, 0.152, 0.118)]):
        ring = [(rx * math.cos(2 * math.pi * s / 20), y, rz * math.sin(2 * math.pi * s / 20)) for s in range(20)]
        uv_row = [(0.04 + 0.40 * (s / 20.0), 0.1 + 0.8 * li) for s in range(20)]
        belt_rings.append(ring)
        belt_uvs.append(uv_row)
    mb.add_tube(4, belt_rings, belt_uvs, lambda *_: [(b_idx["Hips"], 1.0)], closed_loop=True, cap_start=True, cap_end=True)
    mb.add_ellipsoid(4, (0.0, 0.948, 0.125), (0.036, 0.032, 0.012), (0.05, 0.10, 0.40, 0.90), lambda *_: [(b_idx["Hips"], 1.0)], lat_segs=8, lon_segs=10)
    mb.add_ellipsoid(4, (0.0, 0.948, 0.136), (0.012, 0.012, 0.006), (0.74, 0.08, 0.96, 0.42), lambda *_: [(b_idx["Hips"], 1.0)], lat_segs=5, lon_segs=6)

    # Bajubandh Upper Armbands, Gold Wrist Bangles & Anklets
    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        ua_b, la_b, ha_b = b_idx[f"{side}UpperArm"], b_idx[f"{side}LowerArm"], b_idx[f"{side}Hand"]
        # Bajubandh just below blouse cuff
        mb.add_swept_tube(4, [(sign * 0.272, 1.33, 0.0), (sign * 0.296, 1.33, 0.0)], [(0.042, 0.044), (0.042, 0.044)], (0.05, 0.10, 0.40, 0.90), lambda *_, b=ua_b: [(b, 1.0)], n_seg=10)
        mb.add_ellipsoid(4, (sign * 0.284, 1.33, 0.042), (0.009, 0.009, 0.006), (0.74, 0.08, 0.96, 0.42), lambda *_, b=ua_b: [(b, 1.0)], lat_segs=5, lon_segs=6)
        # Bangles
        mb.add_swept_tube(4, [(sign * 0.548, 1.33, 0.0), (sign * 0.582, 1.33, 0.0)], [(0.032, 0.034), (0.032, 0.034)], (0.05, 0.10, 0.40, 0.90), lambda *_, la=la_b, ha=ha_b: [(la, 0.45), (ha, 0.55)], n_seg=10)
        # Anklets
        ll_b, ft_b = b_idx[f"{side}LowerLeg"], b_idx[f"{side}Foot"]
        cx = sign * 0.085
        mb.add_swept_tube(4, [(cx, 0.068, 0.0), (cx, 0.088, 0.0)], [(0.035, 0.037), (0.035, 0.037)], (0.05, 0.10, 0.40, 0.90), lambda *_, ll=ll_b, ft=ft_b: [(ll, 0.6), (ft, 0.4)], n_seg=8)

    mb.compute_normals()
    return mb


def build_kaikeyi_idle_anim(bones: List[Dict]) -> Dict:
    """Commanding regal upright queen posture: calm breath, proud head tilt, poised decree hand."""
    parent_map = {b["name"]: (bones[b["parent"]]["name"] if b["parent"] >= 0 else None) for b in bones}
    base_pos_map = {b["name"]: b["localPos"] for b in bones}
    full_path = {}
    for b in bones:
        parts, cur = [], b["name"]
        while cur is not None:
            parts.append(cur)
            cur = parent_map[cur]
        full_path[b["name"]] = "/".join(reversed(parts))

    duration = 2.6
    n_frames = 25
    times = [duration * (i / float(n_frames - 1)) for i in range(n_frames)]
    rot_e, pos_d = {}, {}

    for t in times:
        s = math.sin((t / duration) * 2.0 * math.pi)
        em = {
            "Hips": (0.0, -3.0, 0.0),
            "Spine": (-1.5 + 0.8 * s, 1.5, 0.0),
            "Chest": (1.0 + 1.0 * s, 1.5, 0.0),
            "UpperChest": (-1.0 + 0.6 * s, 0.0, 0.0),
            "Head": (-4.0 - 0.8 * s, 4.0 * math.sin((t / duration) * 2.0 * math.pi + 0.4), 0.0),
            # Left arm relaxed alongside waist
            "LeftShoulder": (0.0, 0.0, 6.0),
            "LeftUpperArm": (-4.0, 6.0, 68.0 + 1.2 * s),
            "LeftLowerArm": (0.0, 22.0, 0.0),
            "LeftHand": (0.0, 6.0, -8.0),
            # Right arm gracefully lifted across waist in authoritative royal posture
            "RightShoulder": (0.0, 0.0, -6.0),
            "RightUpperArm": (-14.0, -10.0, -56.0 - 1.2 * s),
            "RightLowerArm": (0.0, -58.0, 12.0),
            "RightHand": (-6.0, -8.0, 10.0),
            "VeilUpper": (3.0 + 1.2 * s, 0.0, 0.0),
            "VeilMid": (3.0 - 1.0 * s, 0.0, 0.0),
        }
        pm = {"Hips": (0.0, 0.004 * s, 0.0)}
        for k, v in em.items():
            rot_e.setdefault(k, []).append(v)
        for k, v in pm.items():
            pos_d.setdefault(k, []).append(v)

    rot_tracks = {}
    for bn, erots in rot_e.items():
        qs = [list(quat_from_euler_xyz(*e)) for e in erots]
        for k in range(1, len(qs)):
            if sum(qs[k - 1][c] * qs[k][c] for c in range(4)) < 0.0:
                qs[k] = [-c for c in qs[k]]
        rot_tracks[full_path[bn]] = qs

    pos_tracks = {}
    for bn, dels in pos_d.items():
        base = base_pos_map[bn]
        pos_tracks[full_path[bn]] = [[base[0] + d[0], base[1] + d[1], base[2] + d[2]] for d in dels]

    return {
        "name": "Kaikeyi_Idle",
        "duration": duration,
        "loop": True,
        "times": times,
        "rotTracks": rot_tracks,
        "posTracks": pos_tracks,
    }


def write_kaikeyi_binary(out_path: str, mb: MeshBuilder, bones: List[Dict], anim: Dict) -> None:
    buf = bytearray(b"KAIK3D01")
    _write_mesh_bin(buf, mb, bones)
    buf.extend(struct.pack("<H", 1))
    _write_str(buf, anim["name"])
    buf.extend(struct.pack("<fB", anim["duration"], 1 if anim["loop"] else 0))
    times = anim["times"]
    buf.extend(struct.pack("<H", len(times)))
    if times:
        buf.extend(struct.pack(f"<{len(times)}f", *times))
    buf.extend(struct.pack("<H", len(anim["rotTracks"])))
    for path, quats in anim["rotTracks"].items():
        _write_str(buf, path)
        flat = [c for q in quats for c in q]
        buf.extend(struct.pack(f"<{len(flat)}f", *flat))
    buf.extend(struct.pack("<H", len(anim["posTracks"])))
    for path, poss in anim["posTracks"].items():
        _write_str(buf, path)
        flat = [c for p in poss for c in p]
        buf.extend(struct.pack(f"<{len(flat)}f", *flat))
    with open(out_path, "wb") as f:
        f.write(buf)


def main() -> None:
    os.makedirs(DATA_DIR, exist_ok=True)
    os.makedirs(PREVIEW_DIR, exist_ok=True)

    bones = build_sita_skeleton()
    mb = build_kaikeyi_mesh(bones)
    validate_mesh(mb, bones)
    anim = build_kaikeyi_idle_anim(bones)

    out_bytes = os.path.join(DATA_DIR, "Kaikeyi3DData.bytes")
    write_kaikeyi_binary(out_bytes, mb, bones, anim)
    print(f"Saved Queen Kaikeyi binary -> {out_bytes} ({os.path.getsize(out_bytes) / 1024:.1f} KB)")

    tex_files = [
        os.path.join(TEX_DIR, "Kaikeyi_Skin.png"),
        os.path.join(TEX_DIR, "Kaikeyi_Hair.png"),
        os.path.join(TEX_DIR, "Kaikeyi_Saree.png"),
        os.path.join(TEX_DIR, "Kaikeyi_Blouse.png"),
        os.path.join(TEX_DIR, "Kaikeyi_Ornaments.png"),
    ]
    tex_imgs = [np.array(Image.open(p).convert("RGB")) for p in tex_files]
    mats = eval_skeleton_world_mats(bones, anim, 0.25)
    pts = skin_mesh_positions(mb, bones, mats)

    render_preview(os.path.join(PREVIEW_DIR, "kaikeyi_01_front.png"), [(mb, pts, tex_imgs)], (0.0, 0.94, 3.10), (0.0, 0.88, 0.0))
    render_preview(os.path.join(PREVIEW_DIR, "kaikeyi_02_side.png"), [(mb, pts, tex_imgs)], (3.05, 0.96, 0.0), (0.0, 0.90, 0.0))
    render_preview(os.path.join(PREVIEW_DIR, "kaikeyi_03_back.png"), [(mb, pts, tex_imgs)], (0.0, 0.98, -3.10), (0.0, 0.90, 0.0))
    render_preview(os.path.join(PREVIEW_DIR, "kaikeyi_04_face_crown.png"), [(mb, pts, tex_imgs)], (0.12, 1.56, 0.72), (0.0, 1.54, 0.0))
    print("Rendered Queen Kaikeyi previews ->", PREVIEW_DIR)


if __name__ == "__main__":
    main()
