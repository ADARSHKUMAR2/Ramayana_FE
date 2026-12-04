#!/usr/bin/env python3
"""
Procedural 3D Sculpting, Rigging, Skinning, Animation, and Export Pipeline
for Goddess Sita and Separate Pink Lotus Prop (Project Ayodhya).

Outputs:
  1. Assets/Art/Characters/Sita/Data/Sita3DData.bytes
  2. 3DExports/Sita/{Sita,SitaLotus}.glb
  3. Tools/previews/sita_*.png (Front, Back, Side, Face Closeup, Namaste, HoldLotus, Walk)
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
    sample_keyframe_track,
    eval_skeleton_world_mats,
    skin_mesh_positions,
    render_preview,
    validate_mesh,
    export_glb,
    _write_str,
    _write_mesh_bin,
)


ROOT_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TEX_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Characters", "Sita", "Textures")
DATA_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Characters", "Sita", "Data")
EXPORT_DIR = os.path.join(ROOT_DIR, "3DExports", "Sita")
PREVIEW_DIR = os.path.join(ROOT_DIR, "Tools", "previews")


# ---------------------------------------------------------------------------
# Skeleton Definition (Graceful Feminine Humanoid + Veil & Hair Bones)
# ---------------------------------------------------------------------------

def build_sita_skeleton() -> List[Dict]:
    raw = [
        ("Hips", None, (0.0, 0.89, 0.0), (0, 0, 0)),
        ("Spine", "Hips", (0.0, 1.01, 0.0), (0, 0, 0)),
        ("Chest", "Spine", (0.0, 1.15, 0.0), (0, 0, 0)),
        ("UpperChest", "Chest", (0.0, 1.29, 0.0), (0, 0, 0)),
        ("Neck", "UpperChest", (0.0, 1.40, 0.0), (0, 0, 0)),
        ("Head", "Neck", (0.0, 1.48, 0.0), (0, 0, 0)),

        # Left Arm (-X)
        ("LeftShoulder", "UpperChest", (-0.06, 1.33, 0.0), (0, 0, 0)),
        ("LeftUpperArm", "LeftShoulder", (-0.15, 1.33, 0.0), (0, 0, 0)),
        ("LeftLowerArm", "LeftUpperArm", (-0.38, 1.33, 0.0), (0, 0, 0)),
        ("LeftHand", "LeftLowerArm", (-0.60, 1.33, 0.0), (0, 0, 0)),
        ("LeftThumb1", "LeftHand", (-0.62, 1.32, 0.025), (0, 0, 0)),
        ("LeftIndex1", "LeftHand", (-0.66, 1.33, 0.015), (0, 0, 0)),
        ("LeftHandSocket", "LeftHand", (-0.645, 1.325, 0.01), (0, 0, 0)),

        # Right Arm (+X)
        ("RightShoulder", "UpperChest", (0.06, 1.33, 0.0), (0, 0, 0)),
        ("RightUpperArm", "RightShoulder", (0.15, 1.33, 0.0), (0, 0, 0)),
        ("RightLowerArm", "RightUpperArm", (0.38, 1.33, 0.0), (0, 0, 0)),
        ("RightHand", "RightLowerArm", (0.60, 1.33, 0.0), (0, 0, 0)),
        ("RightThumb1", "RightHand", (0.62, 1.32, 0.025), (0, 0, 0)),
        ("RightIndex1", "RightHand", (0.66, 1.33, 0.015), (0, 0, 0)),
        ("RightHandSocket", "RightHand", (0.645, 1.325, 0.01), (0, 0, 0)),

        # Secondary Veil (Odhni) & Flowing Hair Bones
        ("VeilUpper", "Head", (0.0, 1.65, -0.04), (0, 0, 0)),
        ("VeilMid", "VeilUpper", (0.0, 1.26, -0.14), (0, 0, 0)),
        ("VeilLower", "VeilMid", (0.0, 0.86, -0.17), (0, 0, 0)),
        ("HairUpper", "Head", (0.0, 1.44, -0.10), (0, 0, 0)),
        ("HairLower", "HairUpper", (0.0, 1.16, -0.12), (0, 0, 0)),

        # Left Leg (-X)
        ("LeftUpperLeg", "Hips", (-0.085, 0.85, 0.0), (0, 0, 0)),
        ("LeftLowerLeg", "LeftUpperLeg", (-0.085, 0.46, 0.0), (0, 0, 0)),
        ("LeftFoot", "LeftLowerLeg", (-0.085, 0.06, 0.0), (0, 0, 0)),
        ("LeftToes", "LeftFoot", (-0.085, 0.02, 0.095), (0, 0, 0)),

        # Right Leg (+X)
        ("RightUpperLeg", "Hips", (0.085, 0.85, 0.0), (0, 0, 0)),
        ("RightLowerLeg", "RightUpperLeg", (0.085, 0.46, 0.0), (0, 0, 0)),
        ("RightFoot", "RightLowerLeg", (0.085, 0.06, 0.0), (0, 0, 0)),
        ("RightToes", "RightFoot", (0.085, 0.02, 0.095), (0, 0, 0)),
    ]

    bones = []
    name_to_idx = {}
    world_mats = {}
    for idx, (name, parent, wpos, leuler) in enumerate(raw):
        name_to_idx[name] = idx
        p_idx = name_to_idx[parent] if parent is not None else -1
        if parent is None:
            lpos = wpos
            lquat = quat_from_euler_xyz(*leuler)
            wmat = mat4_from_trs(lpos, lquat)
        else:
            p_wpos = bones[p_idx]["worldPos"]
            lpos = (wpos[0] - p_wpos[0], wpos[1] - p_wpos[1], wpos[2] - p_wpos[2])
            lquat = quat_from_euler_xyz(*leuler)
            wmat = world_mats[parent] @ mat4_from_trs(lpos, lquat)
        world_mats[name] = wmat
        inv_bind = np.linalg.inv(wmat)
        bones.append({
            "name": name,
            "parent": p_idx,
            "localPos": [float(v) for v in lpos],
            "localRot": [float(v) for v in lquat],
            "worldPos": [float(v) for v in wpos],
            "invBindPose": [float(v) for v in inv_bind.T.flatten()],
        })
    return bones


# ---------------------------------------------------------------------------
# Sculpt Goddess Sita Mesh (Matched to Front, Side, Back Reference Sheet)
# ---------------------------------------------------------------------------

def build_sita_mesh(bones: List[Dict]) -> MeshBuilder:
    b_idx = {b["name"]: i for i, b in enumerate(bones)}
    # Submeshes: 0=Skin, 1=Hair, 2=Saree, 3=Blouse, 4=Ornaments
    mb = MeshBuilder("Sita_Mesh", ["Sita_Skin", "Sita_Hair", "Sita_Saree", "Sita_Blouse", "Sita_Ornaments"])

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

    # --- 1. TORSO, WAIST MIDRIFF & NECK (Skin: Submesh 0) ---
    torso_levels = [
        (0.88, 0.145, 0.110, 0.115, 0.000),
        (0.98, 0.132, 0.098, 0.105, 0.000),  # hips / lower waist
        (1.09, 0.106, 0.082, 0.088, 0.002),  # slender natural waist
        (1.18, 0.122, 0.096, 0.096, 0.005),  # upper ribcage
        (1.27, 0.144, 0.116, 0.104, 0.008),  # bust contour
        (1.35, 0.138, 0.094, 0.094, 0.000),  # upper chest / shoulders
        (1.40, 0.050, 0.048, 0.050, -0.008), # base neck
        (1.48, 0.040, 0.039, 0.042, -0.010), # upper neck (clean chin overhang)
    ]
    n_tseg = 18
    t_rings, t_uvs = [], []
    for li, (y, rx, rzf, rzb, zs) in enumerate(torso_levels):
        ring, uv_row = [], []
        for s in range(n_tseg):
            ang = 2.0 * math.pi * (s / float(n_tseg))
            ca, sa = math.cos(ang), math.sin(ang)
            rz = rzf if sa >= 0 else rzb
            px = rx * ca
            pz = zs + rz * sa
            ring.append((px, y, pz))
            uv_row.append((0.08 + 0.34 * (s / float(n_tseg)), 0.1 + 0.8 * (li / float(len(torso_levels) - 1))))
        t_rings.append(ring)
        t_uvs.append(uv_row)
    mb.add_tube(0, t_rings, t_uvs, w_torso, closed_loop=True, cap_start=True, cap_end=True)

    # --- 2. SCULPTED GRACEFUL HEAD & FACE (Skin: Submesh 0) ---
    # Head centered at (0, 1.558, 0.004), height ~ 0.214m (1.451..1.665)
    def eval_head_point(v_lat: float, theta: float) -> Tuple[float, float, float]:
        phi = -math.pi * 0.46 + math.pi * 0.92 * v_lat
        cp, sp = math.cos(phi), math.sin(phi)
        ca, sa = math.cos(theta), math.sin(theta)

        hx = 0.077 * cp * ca
        hy = 1.558 + 0.107 * sp
        hz = 0.004 + 0.088 * cp * sa

        # Softer oval feminine jawline & delicate chin
        if v_lat < 0.38:
            jaw_t = (0.38 - v_lat) / 0.38
            hx *= (1.0 - 0.34 * (jaw_t ** 1.15))
            if sa > 0.25:
                chin_w = math.exp(-((ca / 0.30) ** 2)) * math.exp(-(((v_lat - 0.12) / 0.075) ** 2))
                hz += 0.007 * chin_w
            elif sa < 0:
                hz *= (1.0 - 0.15 * jaw_t)

        if sa > 0.55:
            eye_side = math.exp(-(((abs(ca) - 0.32) / 0.17) ** 2))
            eye_vert = math.exp(-(((v_lat - 0.50) / 0.07) ** 2))
            hz -= 0.0045 * eye_side * eye_vert

            cheek_side = math.exp(-(((abs(ca) - 0.46) / 0.20) ** 2))
            cheek_vert = math.exp(-(((v_lat - 0.38) / 0.09) ** 2))
            hz += 0.004 * cheek_side * cheek_vert

            # Delicate straight nose sloping from bridge (0.53) to tip (0.35)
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
            v = 0.08 + 0.84 * v_lat
            uv_row.append((u, v))
        head_rings.append(ring)
        head_uvs.append(uv_row)
    mb.add_tube(0, head_rings, head_uvs, w_head, closed_loop=True, cap_start=True, cap_end=True)

    for sign in (-1, 1):
        mb.add_ellipsoid(
            0, (sign * 0.078, 1.548, -0.005), (0.012, 0.025, 0.015),
            (0.10, 0.25, 0.35, 0.65), w_head, lat_segs=6, lon_segs=8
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
            (0.044, 0.044),
            (0.042, 0.042),
            (0.036, 0.038),
            (0.031, 0.032),
            (0.032, 0.032),
            (0.024, 0.026),
            (0.017, 0.034),
            (0.012, 0.028),
        ]
        mb.add_swept_tube(0, arm_pts, arm_radii, (0.08, 0.15, 0.40, 0.85), arm_wf, n_seg=10)

        hand_b = b_idx[f"{side}Hand"]
        th_b = b_idx[f"{side}Thumb1"]
        in_b = b_idx[f"{side}Index1"]
        mb.add_swept_tube(
            0,
            [(sign * 0.615, 1.32, 0.026), (sign * 0.648, 1.312, 0.042), (sign * 0.67, 1.308, 0.054)],
            [(0.010, 0.010), (0.009, 0.009), (0.007, 0.007)],
            (0.10, 0.20, 0.30, 0.50),
            lambda *_: [(th_b, 0.8), (hand_b, 0.2)],
            n_seg=6,
        )
        for fi, z_off in enumerate([0.020, 0.006, -0.008, -0.020]):
            flen = 0.054 if fi in (1, 2) else 0.046
            mb.add_swept_tube(
                0,
                [(sign * 0.675, 1.33, z_off), (sign * (0.675 + flen * 0.55), 1.328, z_off), (sign * (0.675 + flen), 1.324, z_off)],
                [(0.008, 0.008), (0.007, 0.007), (0.0055, 0.0055)],
                (0.10, 0.20, 0.30, 0.50),
                lambda *_: [(in_b, 0.75), (hand_b, 0.25)],
                n_seg=6,
            )

    # --- 4. ANKLES & BARE FEET BENEATH SAREE (Skin: Submesh 0) ---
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

    # --- 5. HAIR, CENTER PART, LONG WAVY BACK HAIR & WHITE JASMINE GAJRA (Submesh 1) ---
    def hairline_v_at(theta: float) -> float:
        sa = math.sin(theta)
        ca = math.cos(theta)
        # Soft center-parted hairline curving over temples & behind ears
        part_dip = 0.014 * math.exp(-((ca / 0.14) ** 2)) if sa > 0.5 else 0.0
        if sa >= 0.0:
            base_v = 0.56 + 0.22 * (sa ** 0.85) - part_dip
        else:
            base_v = 0.56 - 0.34 * ((-sa) ** 0.75)
        return max(0.20, min(0.84, base_v))

    h_rings, h_uvs = [], []
    h_lat_n, h_lon_n = 12, 32
    head_c = np.array([0.0, 1.558, 0.004])
    for i in range(h_lat_n + 1):
        t_h = i / float(h_lat_n)
        ring, uv_row = [], []
        for j in range(h_lon_n):
            theta = 2.0 * math.pi * (j / float(h_lon_n))
            v_start = hairline_v_at(theta)
            v_lat = v_start + (0.985 - v_start) * t_h
            sx, sy, sz = eval_head_point(v_lat, theta)
            p_vec = np.array([sx, sy, sz])
            out_dir = p_vec - head_c
            out_dir /= max(1e-6, np.linalg.norm(out_dir))
            thick = -0.001 + 0.014 * math.sin(min(1.0, t_h * 1.4) * math.pi * 0.5)
            if math.sin(theta) < -0.2:
                thick += 0.006 * t_h
            hp = p_vec + out_dir * thick
            ring.append((float(hp[0]), float(hp[1]), float(hp[2])))
            uv_row.append((0.04 + 0.50 * (j / float(h_lon_n)), 0.04 + 0.50 * t_h))
        h_rings.append(ring)
        h_uvs.append(uv_row)
    mb.add_tube(1, h_rings, h_uvs, w_head, closed_loop=True, cap_start=False, cap_end=True)

    # Half-up gathered back hair bun
    mb.add_ellipsoid(
        1, (0.0, 1.565, -0.095), (0.046, 0.040, 0.036),
        (0.05, 0.05, 0.50, 0.50), w_head, lat_segs=8, lon_segs=10
    )

    # Long wavy dark hair cascading down the back (to mid-back y=1.12, skinned to Head -> HairUpper -> HairLower)
    def w_long_hair(p, *_):
        y = p[1]
        if y > 1.48:
            return [(b_idx["Head"], 1.0)]
        if y > 1.32:
            t = (1.48 - y) / 0.16
            return [(b_idx["Head"], 1 - t), (b_idx["HairUpper"], t)]
        t = max(0.0, min(1.0, (1.32 - y) / 0.22))
        return [(b_idx["HairUpper"], 1 - t), (b_idx["HairLower"], t)]

    for lx, lz in [(-0.055, -0.075), (-0.028, -0.098), (0.0, -0.105), (0.028, -0.098), (0.055, -0.075)]:
        pts = [
            (lx * 0.90, 1.55, lz),
            (lx * 1.05, 1.42, lz - 0.022),
            (lx * 1.15, 1.28, lz - 0.028),
            (lx * 1.10, 1.14, lz - 0.020),
            (lx * 0.95, 1.04, lz - 0.010),
        ]
        rads = [(0.022, 0.018), (0.030, 0.022), (0.028, 0.020), (0.022, 0.016), (0.010, 0.008)]
        mb.add_swept_tube(1, pts, rads, (0.04, 0.04, 0.50, 0.50), w_long_hair, n_seg=8)

    # White Jasmine Flower Ornament (Gajra) tucked around back hair bun (UV top-right: 0.65..0.95, 0.65..0.95)
    for fi in range(7):
        ang = math.radians(-65 + fi * 21.5)
        fx = 0.054 * math.sin(ang)
        fy = 1.585 - 0.014 * abs(math.sin(ang))
        fz = -0.088 - 0.026 * math.cos(ang)
        mb.add_ellipsoid(
            1, (fx, fy, fz), (0.014, 0.013, 0.013),
            (0.66, 0.66, 0.96, 0.96), w_head, lat_segs=5, lon_segs=6
        )

    # --- 6. GOLDEN-SAFFRON SILK SAREE SKIRT, CRIMSON BORDER & VEIL (Submesh 2) ---
    # Pleated floor-length Saree Skirt (y = 0.08..0.96) smoothly skinned across Hips & Legs
    def w_saree_skirt(p, *_):
        y = p[1]
        x = p[0]
        if y > 0.86:
            return [(b_idx["Hips"], 1.0)]
        # Smooth hip blend into left/right legs with center cross-weight so skirt never splits awkwardly
        hip_w = max(0.0, min(1.0, (y - 0.65) / 0.21)) * 0.55
        rem = 1.0 - hip_w
        # Left/Right split smoothly over [-0.055, +0.055]
        lr_t = max(0.0, min(1.0, (x + 0.055) / 0.11))
        lw = rem * (1.0 - lr_t)
        rw = rem * lr_t
        if y > 0.48:
            return [(b_idx["Hips"], hip_w), (b_idx["LeftUpperLeg"], lw), (b_idx["RightUpperLeg"], rw)]
        knee_t = max(0.0, min(1.0, (0.48 - y) / 0.14))
        return [
            (b_idx["LeftUpperLeg"], lw * (1 - knee_t)),
            (b_idx["LeftLowerLeg"], lw * knee_t),
            (b_idx["RightUpperLeg"], rw * (1 - knee_t)),
            (b_idx["RightLowerLeg"], rw * knee_t),
        ]

    skirt_levels = [
        (0.075, 0.175, 0.155),  # wide ornate brocade hem
        (0.165, 0.165, 0.145),
        (0.320, 0.154, 0.132),
        (0.500, 0.148, 0.125),
        (0.680, 0.154, 0.128),
        (0.840, 0.162, 0.130),
        (0.945, 0.148, 0.114),
    ]
    sk_rings, sk_uvs = [], []
    n_sk_seg = 24
    for li, (y, rx, rz) in enumerate(skirt_levels):
        ring, uv_row = [], []
        for s in range(n_sk_seg):
            ang = 2.0 * math.pi * (s / float(n_sk_seg))
            ca, sa = math.cos(ang), math.sin(ang)
            # Crisp center front saree pleats (sa > 0.6, |ca| < 0.4)
            pleat = 0.010 * math.sin(ca * 24.0) if (sa > 0.45 and abs(ca) < 0.48 and li < 6) else 0.003 * math.sin(ang * 8.0)
            ring.append(((rx + pleat) * ca, y, (rz + pleat) * sa))
            # Bottom hem (li == 0, 1) uses ornate crimson+gold brocade border wrapped horizontally (u across height, v around hem)
            if li == 0:
                uv_row.append((0.66, 0.05 + 0.90 * (s / float(n_sk_seg))))
            elif li == 1:
                uv_row.append((0.97, 0.05 + 0.90 * (s / float(n_sk_seg))))
            else:
                uv_row.append((0.04 + 0.56 * (s / float(n_sk_seg)), 0.06 + 0.88 * (li / 6.0)))
        sk_rings.append(ring)
        sk_uvs.append(uv_row)
    mb.add_tube(2, sk_rings, sk_uvs, w_saree_skirt, closed_loop=True, cap_start=True, cap_end=True)

    # Diagonal Crimson-Gold Hip Drape Band wrapping from Left Hip across Front Thigh down toward Right Knee (Side/Front views!)
    hip_band_pts = [
        (-0.148, 0.86, 0.06),
        (-0.080, 0.78, 0.138),
        (0.020, 0.66, 0.142),
        (0.115, 0.52, 0.120),
        (0.155, 0.38, 0.03),
        (0.140, 0.26, -0.09),
    ]
    mb.add_swept_tube(2, hip_band_pts, [(0.042, 0.012)] * len(hip_band_pts), (0.65, 0.05, 0.98, 0.95), w_saree_skirt, n_seg=8)

    # Diagonal Saree Pallu crossing Right Waist (+X) -> Chest -> Left Shoulder (-X) -> Back Drape
    pallu_pts = [
        (0.142, 0.92, 0.04),
        (0.090, 1.03, 0.115),
        (0.010, 1.18, 0.130),
        (-0.075, 1.32, 0.105),
        (-0.108, 1.385, -0.010),
        (-0.105, 1.32, -0.108),
        (-0.070, 1.12, -0.128),
        (-0.020, 0.88, -0.138),
    ]
    pallu_rad = [
        (0.046, 0.012), (0.054, 0.013), (0.058, 0.013), (0.052, 0.013),
        (0.050, 0.013), (0.056, 0.013), (0.064, 0.013), (0.072, 0.013),
    ]
    mb.add_swept_tube(2, pallu_pts, pallu_rad, (0.65, 0.05, 0.98, 0.95), w_torso, n_seg=8)

    # Flowing Head Veil / Odhni draping from crown (y=1.67) over shoulders down the back (VeilUpper -> VeilMid -> VeilLower)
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
        (0.58, 0.235, -0.175, 0.018),  # flowing hem with gold border
        (0.86, 0.228, -0.165, 0.024),
        (1.16, 0.210, -0.150, 0.032),
        (1.42, 0.165, -0.110, 0.044),
        (1.57, 0.096, -0.042, 0.058),
        (1.662, 0.064, 0.002, 0.045),
    ]
    v_rings, v_uvs = [], []
    n_vseg = 20
    for li, (y, hw, zc, depth_curve) in enumerate(veil_levels):
        ring, uv_row = [], []
        for s in range(n_vseg):
            ang = 2.0 * math.pi * (s / float(n_vseg))
            ca, sa = math.cos(ang), math.sin(ang)
            px = hw * ca
            # Soft arched crown & curved drape around head/shoulders
            py = y - (0.025 * (ca * ca) if li >= 4 else 0.0)
            pz = zc + 0.012 * sa - depth_curve * (1.0 - ca * ca) + depth_curve * 0.55
            ring.append((px, py, pz))
            if li == 0:
                uv_row.append((0.67, 0.05 + 0.90 * (s / float(n_vseg))))
            elif li == 5:
                uv_row.append((0.94, 0.05 + 0.90 * (s / float(n_vseg))))
            else:
                uv_row.append((0.06 + 0.52 * (s / float(n_vseg)), li / 5.0))
        v_rings.append(ring)
        v_uvs.append(uv_row)
    mb.add_tube(2, v_rings, v_uvs, w_veil, closed_loop=True, cap_start=True, cap_end=True)

    # --- 7. CRIMSON-MAROON CROPPED BLOUSE (CHOLI) & SHORT SLEEVES (Submesh 3) ---
    blouse_levels = [
        (1.175, 0.132, 0.106, 0.104, 0.005),  # gold brocade lower blouse hem
        (1.205, 0.138, 0.114, 0.106, 0.006),
        (1.275, 0.155, 0.128, 0.114, 0.008),  # bust fit
        (1.345, 0.154, 0.108, 0.106, 0.000),  # upper chest / shoulder coverage
        (1.385, 0.098, 0.075, 0.080, -0.005), # neckline trim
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

    # Blouse short sleeves with full deltoid coverage + gold cuffs (u >= 0.80 at cuff)
    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        arm_wf = w_arm(side)
        sl_pts = [(sign * 0.115, 1.33, 0.0), (sign * 0.175, 1.33, 0.0), (sign * 0.255, 1.33, 0.0)]
        sl_rad = [(0.056, 0.056), (0.052, 0.052), (0.046, 0.046)]
        mb.add_swept_tube(3, sl_pts, sl_rad, (0.06, 0.05, 0.72, 0.95), arm_wf, n_seg=10)
        # Gold brocade cuff band at sleeve end
        mb.add_swept_tube(3, [(sign * 0.245, 1.33, 0.0), (sign * 0.270, 1.33, 0.0)], [(0.048, 0.048), (0.048, 0.048)], (0.80, 0.05, 0.98, 0.95), arm_wf, n_seg=10)

    # --- 8. TEMPLE-STYLE GOLD JEWELLERY (Submesh 4) ---
    # Maang Tikka (forehead gold chain & central drop above Bindi)
    mb.add_swept_tube(4, [(0.0, 1.662, 0.048), (0.0, 1.635, 0.076), (0.0, 1.608, 0.088)], [(0.0035, 0.0035)] * 3, (0.05, 0.05, 0.50, 0.95), w_head, n_seg=6)
    mb.add_ellipsoid(4, (0.0, 1.598, 0.091), (0.009, 0.011, 0.005), (0.05, 0.05, 0.50, 0.95), w_head, lat_segs=6, lon_segs=8)

    # Temple Jhumka Bell Earrings
    for sign in (-1, 1):
        ex = sign * 0.084
        mb.add_ellipsoid(4, (ex, 1.530, -0.005), (0.008, 0.008, 0.008), (0.05, 0.05, 0.50, 0.95), w_head, lat_segs=5, lon_segs=6)
        mb.add_swept_tube(4, [(ex, 1.525, -0.005), (ex, 1.502, -0.005)], [(0.007, 0.007), (0.015, 0.015)], (0.05, 0.05, 0.50, 0.95), w_head, n_seg=8)

    # Temple Choker Collar Necklace
    choker_pts = [(0.068 * math.cos(2 * math.pi * k / 24), 1.40 - 0.022 * max(0, math.sin(2 * math.pi * k / 24)), 0.068 * math.sin(2 * math.pi * k / 24)) for k in range(25)]
    mb.add_swept_tube(4, choker_pts, [(0.009, 0.009)] * 25, (0.05, 0.05, 0.50, 0.95), lambda *_: [(b_idx["UpperChest"], 0.7), (b_idx["Neck"], 0.3)], n_seg=8, cap_start=False, cap_end=False)
    # Ruby & Emerald Center Jewel on Choker
    mb.add_ellipsoid(4, (0.0, 1.375, 0.072), (0.016, 0.016, 0.008), (0.60, 0.60, 0.95, 0.95), lambda *_: [(b_idx["UpperChest"], 1.0)], lat_segs=6, lon_segs=8)

    # Long Layered Temple Haram Necklace (drapes cleanly over blouse & pallu!)
    haram_pts = [
        (-0.065, 1.39, 0.045),
        (-0.058, 1.29, 0.145),
        (-0.032, 1.19, 0.148),
        (0.000, 1.14, 0.144),
        (0.032, 1.19, 0.145),
        (0.058, 1.29, 0.142),
        (0.065, 1.39, 0.045),
    ]
    mb.add_swept_tube(4, haram_pts, [(0.008, 0.008)] * len(haram_pts), (0.05, 0.05, 0.50, 0.95), w_torso, n_seg=6)
    mb.add_ellipsoid(4, (0.0, 1.132, 0.148), (0.020, 0.026, 0.010), (0.05, 0.05, 0.50, 0.95), lambda *_: [(b_idx["Chest"], 1.0)], lat_segs=6, lon_segs=8)
    mb.add_ellipsoid(4, (0.0, 1.132, 0.156), (0.010, 0.012, 0.006), (0.60, 0.05, 0.95, 0.40), lambda *_: [(b_idx["Chest"], 1.0)], lat_segs=5, lon_segs=6)

    # Ornate Gold Waist Belt (Kamarbandh / Vaddanam)
    belt_rings, belt_uvs = [], []
    for li, (y, rx, rz) in enumerate([(0.925, 0.158, 0.124), (0.970, 0.152, 0.118)]):
        ring = [(rx * math.cos(2 * math.pi * s / 20), y, rz * math.sin(2 * math.pi * s / 20)) for s in range(20)]
        uv_row = [(0.04 + 0.44 * (s / 20.0), 0.1 + 0.8 * li) for s in range(20)]
        belt_rings.append(ring)
        belt_uvs.append(uv_row)
    mb.add_tube(4, belt_rings, belt_uvs, lambda *_: [(b_idx["Hips"], 1.0)], closed_loop=True, cap_start=True, cap_end=True)
    mb.add_ellipsoid(4, (0.0, 0.948, 0.125), (0.036, 0.032, 0.012), (0.05, 0.05, 0.50, 0.95), lambda *_: [(b_idx["Hips"], 1.0)], lat_segs=8, lon_segs=10)
    mb.add_ellipsoid(4, (0.0, 0.948, 0.136), (0.012, 0.012, 0.006), (0.60, 0.60, 0.95, 0.95), lambda *_: [(b_idx["Hips"], 1.0)], lat_segs=5, lon_segs=6)

    # Stacked Gold Bangles (Kangan) & Anklets (Payal)
    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        la_b = b_idx[f"{side}LowerArm"]
        ha_b = b_idx[f"{side}Hand"]
        mb.add_swept_tube(4, [(sign * 0.548, 1.33, 0.0), (sign * 0.582, 1.33, 0.0)], [(0.032, 0.034), (0.032, 0.034)], (0.05, 0.05, 0.50, 0.95), lambda *_: [(la_b, 0.45), (ha_b, 0.55)], n_seg=10)

        ll_b = b_idx[f"{side}LowerLeg"]
        ft_b = b_idx[f"{side}Foot"]
        cx = sign * 0.085
        mb.add_swept_tube(4, [(cx, 0.068, 0.0), (cx, 0.088, 0.0)], [(0.035, 0.037), (0.035, 0.037)], (0.05, 0.05, 0.50, 0.95), lambda *_: [(ll_b, 0.6), (ft_b, 0.4)], n_seg=8)

    mb.compute_normals()
    return mb


# ---------------------------------------------------------------------------
# Separate 3D Prop: Pink Lotus Blossom (Padma)
# ---------------------------------------------------------------------------

def build_lotus_mesh() -> MeshBuilder:
    mb = MeshBuilder("SitaLotus_Mesh", ["Sita_Lotus"])
    w_root = lambda *_: [(0, 1.0)]

    # Green stem (-0.18 .. 0.0)
    mb.add_swept_tube(0, [(0.0, -0.18, 0.0), (0.0, -0.09, 0.005), (0.0, 0.0, 0.0)], [(0.005, 0.005)] * 3, (0.58, 0.06, 0.92, 0.42), w_root, n_seg=8)
    # Golden stamen center
    mb.add_ellipsoid(0, (0.0, 0.025, 0.0), (0.018, 0.020, 0.018), (0.58, 0.58, 0.92, 0.92), w_root, lat_segs=6, lon_segs=8)

    # Outer & inner sculpted pink lotus petals
    for ring_idx, (n_petals, tilt, rad, len_p, wid_p) in enumerate([
        (8, 52.0, 0.018, 0.070, 0.020),
        (6, 28.0, 0.012, 0.062, 0.017),
    ]):
        for p in range(n_petals):
            ang = 2.0 * math.pi * (p / float(n_petals)) + ring_idx * 0.35
            rm = mat4_from_trs((0, 0, 0), quat_from_euler_xyz(0, math.degrees(ang), 0))[:3, :3]
            tilt_r = math.radians(tilt)
            pts = []
            rads = []
            for k, t_k in enumerate([0.0, 0.45, 0.85, 1.0]):
                d_r = rad + len_p * t_k * math.sin(tilt_r)
                d_y = 0.005 + len_p * t_k * math.cos(tilt_r)
                wp = rm @ np.array([0.0, d_y, d_r])
                pts.append((float(wp[0]), float(wp[1]), float(wp[2])))
                w = wid_p * (0.55 if k == 0 else (1.0 if k == 1 else (0.75 if k == 2 else 0.18)))
                rads.append((w, 0.0035))
            mb.add_swept_tube(0, pts, rads, (0.06, 0.06, 0.44, 0.94), w_root, n_seg=6)

    mb.compute_normals()
    return mb


# ---------------------------------------------------------------------------
# Handcrafted Keyframed Animations for Goddess Sita
# ---------------------------------------------------------------------------

def build_sita_animations(bones: List[Dict]) -> List[Dict]:
    parent_map = {b["name"]: (bones[b["parent"]]["name"] if b["parent"] >= 0 else None) for b in bones}
    base_pos_map = {b["name"]: b["localPos"] for b in bones}

    def bone_path(bone_name: str) -> str:
        parts = []
        cur = bone_name
        while cur is not None:
            parts.append(cur)
            cur = parent_map[cur]
        return "/".join(reversed(parts))

    def make_clip(name: str, duration: float, loop: bool, fps: int, pose_fn) -> Dict:
        n_frames = max(2, int(round(duration * fps)) + 1)
        times = [duration * (i / float(n_frames - 1)) for i in range(n_frames)]
        rot_tracks: Dict[str, List[List[float]]] = {}
        pos_tracks: Dict[str, List[List[float]]] = {}

        for t in times:
            rot_dict, pos_dict = pose_fn(t / duration, t)
            for bname, euler in rot_dict.items():
                path = bone_path(bname)
                if path not in rot_tracks:
                    rot_tracks[path] = []
                q = quat_from_euler_xyz(*euler)
                rot_tracks[path].append([float(q[0]), float(q[1]), float(q[2]), float(q[3])])
            for bname, offset in pos_dict.items():
                path = bone_path(bname)
                base = base_pos_map[bname]
                if path not in pos_tracks:
                    pos_tracks[path] = []
                pos_tracks[path].append([float(base[0] + offset[0]), float(base[1] + offset[1]), float(base[2] + offset[2])])

        for path, quats in rot_tracks.items():
            for i in range(1, len(quats)):
                if sum(quats[i][k] * quats[i - 1][k] for k in range(4)) < 0.0:
                    quats[i] = [-v for v in quats[i]]

        return {
            "name": name,
            "duration": float(duration),
            "loop": loop,
            "times": [float(t) for t in times],
            "rotTracks": rot_tracks,
            "posTracks": pos_tracks,
        }

    # --- 1. IDLE (2.4s loop — Serene stance with hands gently clasped in front of waist) ---
    def pose_idle(u, _t):
        s = math.sin(u * 2.0 * math.pi)
        rot = {
            "Hips": (0.0, 2.0, 0.0),
            "Spine": (1.5 + s * 1.0, -1.0, 0.0),
            "Chest": (1.5 + s * 1.2, -1.0, 0.0),
            "UpperChest": (1.0 + s * 0.8, 0.0, 0.0),
            "Head": (-2.0 - s * 1.0, 0.0, 0.0),
            # Both arms relaxed gracefully inward in front of waist (Left ry > 0, Right ry < 0)
            "LeftShoulder": (0.0, 0.0, 6.0),
            "LeftUpperArm": (-12.0, 0.0, 56.0 + s * 1.0),
            "LeftLowerArm": (0.0, 46.0, 12.0),
            "LeftHand": (0.0, 14.0, -8.0),
            "RightShoulder": (0.0, 0.0, -6.0),
            "RightUpperArm": (-12.0, 0.0, -56.0 - s * 1.0),
            "RightLowerArm": (0.0, -46.0, -12.0),
            "RightHand": (0.0, -14.0, 8.0),
            "LeftUpperLeg": (-1.5, -4.0, -2.0),
            "LeftLowerLeg": (3.0, 0.0, 0.0),
            "RightUpperLeg": (1.5, 4.0, 2.0),
            "RightLowerLeg": (3.0, 0.0, 0.0),
            "VeilUpper": (4.0 + s * 1.5, 0.0, 0.0),
            "VeilMid": (4.0 + s * 2.0, 0.0, 0.0),
            "VeilLower": (3.0 - s * 2.0, 0.0, 0.0),
            "HairUpper": (3.0 + s * 1.2, 0.0, 0.0),
            "HairLower": (2.0 - s * 1.5, 0.0, 0.0),
        }
        return rot, {"Hips": (0.0, -0.005 + s * 0.004, 0.0)}

    # --- 2. WALK (1.0s loop — Graceful feminine walk stride) ---
    def pose_walk(u, _t):
        ph = u * 2.0 * math.pi
        s = math.sin(ph)
        c = math.cos(ph)
        bob = abs(c) * 0.024 - 0.014
        rot = {
            "Hips": (2.0, s * 5.0, -s * 3.5),
            "Spine": (3.0, -s * 4.0, s * 2.0),
            "Chest": (2.0, -s * 4.0, 0.0),
            "Head": (-3.0, s * 2.5, 0.0),
            # Opposing arms with rx swing & forward elbow bend (Left ry > 0, Right ry < 0)
            "LeftShoulder": (0.0, 0.0, 6.0),
            "LeftUpperArm": (-4.0 + s * 16.0, 0.0, 64.0),
            "LeftLowerArm": (0.0, 20.0 + max(0.0, -s) * 12.0, 6.0),
            "LeftHand": (0.0, 0.0, -8.0),
            "RightShoulder": (0.0, 0.0, -6.0),
            "RightUpperArm": (-4.0 - s * 16.0, 0.0, -64.0),
            "RightLowerArm": (0.0, -20.0 - max(0.0, s) * 12.0, -6.0),
            "RightHand": (0.0, 0.0, 8.0),
            "LeftUpperLeg": (-s * 22.0 - 2.0, 0.0, -1.5),
            "LeftLowerLeg": (max(0.0, -c) * 34.0 + 4.0, 0.0, 0.0),
            "LeftFoot": (s * 12.0, 0.0, 0.0),
            "RightUpperLeg": (s * 22.0 - 2.0, 0.0, 1.5),
            "RightLowerLeg": (max(0.0, c) * 34.0 + 4.0, 0.0, 0.0),
            "RightFoot": (-s * 12.0, 0.0, 0.0),
            "VeilUpper": (10.0 + abs(s) * 3.0, 0.0, 0.0),
            "VeilMid": (8.0 + c * 4.0, 0.0, 0.0),
            "VeilLower": (6.0 - s * 4.0, 0.0, 0.0),
            "HairUpper": (8.0 + abs(s) * 3.0, 0.0, 0.0),
            "HairLower": (6.0 - s * 4.0, 0.0, 0.0),
        }
        return rot, {"Hips": (0.0, bob, 0.0)}

    # --- 3. RUN (0.68s loop) ---
    def pose_run(u, _t):
        ph = u * 2.0 * math.pi
        s = math.sin(ph)
        c = math.cos(ph)
        bob = -abs(s) * 0.042 + 0.020
        rot = {
            "Hips": (8.0, s * 8.0, -s * 3.5),
            "Spine": (7.0, -s * 6.0, 0.0),
            "Chest": (6.0, -s * 6.0, 0.0),
            "Head": (-10.0, s * 4.0, 0.0),
            "LeftShoulder": (0.0, 0.0, 8.0),
            "LeftUpperArm": (-8.0 + s * 30.0, 0.0, 60.0),
            "LeftLowerArm": (0.0, 56.0 + max(0.0, -s) * 14.0, 6.0),
            "LeftHand": (0.0, 0.0, -8.0),
            "RightShoulder": (0.0, 0.0, -8.0),
            "RightUpperArm": (-8.0 - s * 30.0, 0.0, -60.0),
            "RightLowerArm": (0.0, -56.0 - max(0.0, s) * 14.0, -6.0),
            "RightHand": (0.0, 0.0, 8.0),
            "LeftUpperLeg": (-s * 38.0 - 4.0, 0.0, -1.5),
            "LeftLowerLeg": (max(0.0, -c) * 62.0 + 8.0, 0.0, 0.0),
            "LeftFoot": (s * 18.0, 0.0, 0.0),
            "RightUpperLeg": (s * 38.0 - 4.0, 0.0, 1.5),
            "RightLowerLeg": (max(0.0, c) * 62.0 + 8.0, 0.0, 0.0),
            "RightFoot": (-s * 18.0, 0.0, 0.0),
            "VeilUpper": (22.0 + abs(s) * 6.0, 0.0, 0.0),
            "VeilMid": (16.0 + c * 6.0, 0.0, 0.0),
            "VeilLower": (12.0 - s * 8.0, 0.0, 0.0),
            "HairUpper": (20.0 + abs(s) * 5.0, 0.0, 0.0),
            "HairLower": (14.0 - s * 7.0, 0.0, 0.0),
        }
        return rot, {"Hips": (0.0, bob, 0.0)}

    # --- 4. JUMP (0.90s non-loop) ---
    def pose_jump(u, _t):
        hip_y = sample_keyframe_track(
            [(0.0, (0, -0.03, 0)), (0.18, (0, -0.11, 0)), (0.45, (0, 0.07, 0)), (0.78, (0, 0.02, 0)), (1.0, (0, -0.01, 0))], u
        )
        lu_leg = sample_keyframe_track([(0.0, (-6, 0, -2)), (0.18, (-32, 0, -2)), (0.45, (-24, 0, -3)), (1.0, (-3, 0, -2))], u)
        ll_leg = sample_keyframe_track([(0.0, (10, 0, 0)), (0.18, (58, 0, 0)), (0.45, (48, 0, 0)), (1.0, (6, 0, 0))], u)
        ru_leg = sample_keyframe_track([(0.0, (3, 0, 2)), (0.18, (-22, 0, 2)), (0.45, (10, 0, 3)), (1.0, (2, 0, 2))], u)
        rl_leg = sample_keyframe_track([(0.0, (8, 0, 0)), (0.18, (48, 0, 0)), (0.45, (24, 0, 0)), (1.0, (5, 0, 0))], u)
        l_arm = sample_keyframe_track([(0.0, (-6, 0, 60)), (0.18, (14, 0, 50)), (0.45, (-28, 0, 34)), (1.0, (-4, 0, 60))], u)
        r_arm = sample_keyframe_track([(0.0, (-6, 0, -60)), (0.18, (14, 0, -50)), (0.45, (-28, 0, -34)), (1.0, (-4, 0, -60))], u)
        rot = {
            "Hips": (0.0, 0.0, 0.0),
            "Spine": (4.0, 0.0, 0.0),
            "LeftUpperArm": l_arm,
            "LeftLowerArm": (0.0, 32.0, 8.0),
            "RightUpperArm": r_arm,
            "RightLowerArm": (0.0, -32.0, -8.0),
            "LeftUpperLeg": lu_leg,
            "LeftLowerLeg": ll_leg,
            "RightUpperLeg": ru_leg,
            "RightLowerLeg": rl_leg,
            "VeilUpper": (18.0, 0.0, 0.0),
            "VeilMid": (20.0, 0.0, 0.0),
            "VeilLower": (16.0, 0.0, 0.0),
        }
        return rot, {"Hips": hip_y}

    # --- 5. NAMASTE / ANJALI MUDRA (2.0s loop — Vertical prayer palms in front of heart) ---
    def pose_namaste(u, _t):
        s = math.sin(u * 2.0 * math.pi)
        rot = {
            "Hips": (0.0, 0.0, 0.0),
            "Spine": (3.0 + s * 0.8, 0.0, 0.0),
            "Chest": (3.0 + s * 0.8, 0.0, 0.0),
            "Head": (8.0 + s * 1.2, 0.0, 0.0),
            # Vertical Anjali palms pressed at chest center
            "LeftShoulder": (0.0, 14.0, 4.0),
            "LeftUpperArm": (-28.0, 12.0, 44.0),
            "LeftLowerArm": (0.0, 96.0, 26.0),
            "LeftHand": (-76.0, 12.0, 10.0),
            "RightShoulder": (0.0, -14.0, -4.0),
            "RightUpperArm": (-28.0, -12.0, -44.0),
            "RightLowerArm": (0.0, -96.0, -26.0),
            "RightHand": (-76.0, -12.0, -10.0),
            "VeilUpper": (5.0 + s * 1.5, 0.0, 0.0),
            "VeilMid": (4.0 + s * 1.5, 0.0, 0.0),
        }
        return rot, {"Hips": (0.0, -0.006, 0.0)}

    # --- 6. HOLD LOTUS (2.2s loop — Left Action Pose from Reference Sheet) ---
    def pose_hold_lotus(u, _t):
        s = math.sin(u * 2.0 * math.pi)
        rot = {
            "Hips": (0.0, -8.0, 0.0),
            "Spine": (2.0 + s * 0.8, 4.0, 0.0),
            "Chest": (2.0 + s * 0.8, 4.0, 0.0),
            "Head": (6.0 + s * 1.0, 6.0, -4.0),
            "LeftShoulder": (0.0, 6.0, 6.0),
            "LeftUpperArm": (-16.0, 0.0, 56.0),
            "LeftLowerArm": (0.0, 58.0, 10.0),
            "LeftHand": (0.0, 12.0, 0.0),
            "RightShoulder": (0.0, -10.0, -4.0),
            "RightUpperArm": (-28.0, -8.0, -48.0 + s * 1.2),
            "RightLowerArm": (0.0, -90.0, -24.0),
            "RightHand": (-45.0, -16.0, -18.0),
            "VeilUpper": (5.0 + s * 1.5, 0.0, 0.0),
            "VeilMid": (4.0 + s * 1.5, 0.0, 0.0),
        }
        return rot, {"Hips": (0.0, -0.005, 0.0)}

    # --- 7. HIT (0.45s non-loop) ---
    def pose_hit(u, _t):
        recoil = sample_keyframe_track([(0.0, (0, 0, 0)), (0.28, (-16, 8, -6)), (1.0, (0, 0, 0))], u)
        rot = {
            "Hips": (recoil[0] * 0.3, recoil[1] * 0.4, 0.0),
            "Spine": recoil,
            "Head": (recoil[0] * 0.7, -recoil[1] * 0.4, 0.0),
            "LeftUpperArm": (-4.0, 0.0, 58.0),
            "LeftLowerArm": (0.0, 30.0, 8.0),
            "RightUpperArm": (-4.0, 0.0, -58.0),
            "RightLowerArm": (0.0, -30.0, -8.0),
        }
        return rot, {"Hips": (0.0, -0.015, -0.03 * math.sin(u * math.pi))}

    # --- 8. DEFEAT (1.35s non-loop) ---
    def pose_defeat(u, _t):
        hip_p = sample_keyframe_track([(0.0, (0, 0, 0)), (0.4, (0, -0.25, -0.04)), (1.0, (0, -0.68, -0.18))], u)
        hip_r = sample_keyframe_track([(0.0, (0, 0, 0)), (0.4, (16, 0, 0)), (1.0, (76, 0, 6))], u)
        rot = {
            "Hips": hip_r,
            "Spine": (12.0 * u, 0.0, 0.0),
            "Head": (16.0 * u, 0.0, 0.0),
            "LeftUpperArm": (-4.0, 0.0, 62.0 - 18.0 * u),
            "LeftLowerArm": (0.0, 28.0, 8.0),
            "RightUpperArm": (-4.0, 0.0, -62.0 + 18.0 * u),
            "RightLowerArm": (0.0, -28.0, -8.0),
            "LeftUpperLeg": (-22.0 * u, 0.0, -3.0),
            "LeftLowerLeg": (42.0 * u, 0.0, 0.0),
            "RightUpperLeg": (-12.0 * u, 0.0, 3.0),
            "RightLowerLeg": (28.0 * u, 0.0, 0.0),
        }
        return rot, {"Hips": hip_p}

    return [
        make_clip("Sita_Idle", 2.40, True, 24, pose_idle),
        make_clip("Sita_Walk", 1.00, True, 30, pose_walk),
        make_clip("Sita_Run", 0.68, True, 30, pose_run),
        make_clip("Sita_Jump", 0.90, False, 30, pose_jump),
        make_clip("Sita_Namaste", 2.00, True, 24, pose_namaste),
        make_clip("Sita_HoldLotus", 2.20, True, 24, pose_hold_lotus),
        make_clip("Sita_Hit", 0.45, False, 30, pose_hit),
        make_clip("Sita_Defeat", 1.35, False, 24, pose_defeat),
    ]


def write_sita_binary_data(
    out_path: str,
    sita_mb: MeshBuilder,
    sita_bones: List[Dict],
    lotus_mb: MeshBuilder,
    lotus_bones: List[Dict],
    animations: List[Dict],
) -> None:
    buf = bytearray(b"SITA3D01")
    _write_mesh_bin(buf, sita_mb, sita_bones)
    _write_mesh_bin(buf, lotus_mb, lotus_bones)

    buf.extend(struct.pack("<H", len(animations)))
    for anim in animations:
        _write_str(buf, anim["name"])
        buf.extend(struct.pack("<fB", anim["duration"], 1 if anim["loop"] else 0))
        times = anim["times"]
        buf.extend(struct.pack("<H", len(times)))
        if times:
            buf.extend(struct.pack(f"<{len(times)}f", *times))

        rot_tracks = anim["rotTracks"]
        buf.extend(struct.pack("<H", len(rot_tracks)))
        for path, quats in rot_tracks.items():
            _write_str(buf, path)
            flat = [c for q in quats for c in q]
            buf.extend(struct.pack(f"<{len(flat)}f", *flat))

        pos_tracks = anim["posTracks"]
        buf.extend(struct.pack("<H", len(pos_tracks)))
        for path, poss in pos_tracks.items():
            _write_str(buf, path)
            flat = [c for p in poss for c in p]
            buf.extend(struct.pack(f"<{len(flat)}f", *flat))

    with open(out_path, "wb") as f:
        f.write(buf)


def main() -> None:
    os.makedirs(DATA_DIR, exist_ok=True)
    os.makedirs(EXPORT_DIR, exist_ok=True)
    os.makedirs(PREVIEW_DIR, exist_ok=True)

    sita_bones = build_sita_skeleton()
    root_bone = [{"name": "Root", "parent": -1, "localPos": [0, 0, 0], "localRot": [0, 0, 0, 1], "worldPos": [0, 0, 0], "invBindPose": [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1]}]

    sita_mb = build_sita_mesh(sita_bones)
    lotus_mb = build_lotus_mesh()

    validate_mesh(sita_mb, sita_bones)
    validate_mesh(lotus_mb, root_bone)

    animations = build_sita_animations(sita_bones)
    print(f"Generated {len(animations)} Sita animations:", [a["name"] for a in animations])

    bytes_path = os.path.join(DATA_DIR, "Sita3DData.bytes")
    write_sita_binary_data(bytes_path, sita_mb, sita_bones, lotus_mb, root_bone, animations)
    print(f"Saved Unity 3D binary data -> {bytes_path} ({os.path.getsize(bytes_path) / 1024:.1f} KB)")

    sita_tex_files = [
        os.path.join(TEX_DIR, "Sita_Skin.png"),
        os.path.join(TEX_DIR, "Sita_Hair.png"),
        os.path.join(TEX_DIR, "Sita_Saree.png"),
        os.path.join(TEX_DIR, "Sita_Blouse.png"),
        os.path.join(TEX_DIR, "Sita_Ornaments.png"),
    ]
    lotus_tex_file = os.path.join(TEX_DIR, "Sita_Lotus.png")

    export_glb(
        os.path.join(EXPORT_DIR, "Sita.glb"),
        sita_mb, sita_bones, sita_tex_files,
        [0.0, 0.0, 0.08, 0.05, 0.80], [0.55, 0.68, 0.42, 0.55, 0.28],
        animations=animations,
    )
    export_glb(os.path.join(EXPORT_DIR, "SitaLotus.glb"), lotus_mb, root_bone, [lotus_tex_file], [0.0], [0.50])
    print("Exported portable GLB models ->", EXPORT_DIR)

    sita_tex_imgs = [np.array(Image.open(p).convert("RGB")) for p in sita_tex_files]
    lotus_tex_img = [np.array(Image.open(lotus_tex_file).convert("RGB"))]
    sita_idx = {b["name"]: i for i, b in enumerate(sita_bones)}
    anim_map = {a["name"]: a for a in animations}

    def render_sita_pose(filename: str, anim_obj: Dict = None, norm_t: float = 0.0, cam_pos=(0.0, 0.95, 3.2), look=(0.0, 0.88, 0.0), with_lotus: bool = False):
        mats = eval_skeleton_world_mats(sita_bones, anim_obj, norm_t)
        pts = skin_mesh_positions(sita_mb, sita_bones, mats)
        batches = [(sita_mb, pts, sita_tex_imgs)]
        if with_lotus:
            ls_m = mats[sita_idx["RightHandSocket"]] @ mat4_from_trs((0.0, 0.04, 0.02), quat_from_euler_xyz(10, 0, -28))
            l_pts = (ls_m @ np.column_stack([np.array(lotus_mb.positions), np.ones(len(lotus_mb.positions))]).T).T[:, :3]
            batches.append((lotus_mb, l_pts, lotus_tex_img))
        render_preview(os.path.join(PREVIEW_DIR, filename), batches, cam_pos, look)

    render_sita_pose("sita_01_front_idle.png", anim_map["Sita_Idle"], 0.25, cam_pos=(0.0, 0.92, 3.15), look=(0.0, 0.86, 0.0))
    render_sita_pose("sita_02_back.png", anim_map["Sita_Idle"], 0.25, cam_pos=(0.0, 0.98, -3.15), look=(0.0, 0.88, 0.0))
    render_sita_pose("sita_03_side.png", anim_map["Sita_Idle"], 0.25, cam_pos=(3.15, 0.94, 0.0), look=(0.0, 0.88, 0.0))
    render_sita_pose("sita_04_face_closeup.png", anim_map["Sita_Idle"], 0.25, cam_pos=(0.14, 1.56, 0.68), look=(0.0, 1.54, 0.0))
    render_sita_pose("sita_05_namaste.png", anim_map["Sita_Namaste"], 0.25, cam_pos=(0.75, 1.05, 2.45), look=(0.0, 0.96, 0.0))
    render_sita_pose("sita_06_hold_lotus.png", anim_map["Sita_HoldLotus"], 0.25, cam_pos=(0.75, 1.05, 2.45), look=(0.0, 0.98, 0.0), with_lotus=True)
    render_sita_pose("sita_07_walk.png", anim_map["Sita_Walk"], 0.25, cam_pos=(2.25, 0.95, 2.15), look=(0.0, 0.88, 0.0))
    print("Rendered Sita verification previews ->", PREVIEW_DIR)


if __name__ == "__main__":
    main()
