#!/usr/bin/env python3
"""
Procedural 3D Sculpting, Rigging, Skinning, Animation, and Export Pipeline
for the Rakshasa Warrior Enemy & Separate Trishul Weapon (Project Ayodhya).

Outputs:
  1. Assets/Art/Characters/Enemies/Rakshasa/Data/Rakshasa3DData.bytes
  2. 3DExports/Enemies/{Rakshasa,RakshasaTrishul}.glb
  3. Tools/previews/rakshasa_*.png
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
TEX_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Characters", "Enemies", "Rakshasa", "Textures")
DATA_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Characters", "Enemies", "Rakshasa", "Data")
EXPORT_DIR = os.path.join(ROOT_DIR, "3DExports", "Enemies")
PREVIEW_DIR = os.path.join(ROOT_DIR, "Tools", "previews")


# ---------------------------------------------------------------------------
# Skeleton Definition (~2.15m Imposing Rakshasa Warrior)
# ---------------------------------------------------------------------------

def build_rakshasa_skeleton() -> List[Dict]:
    raw = [
        ("Hips", None, (0.0, 1.08, 0.0), (0, 0, 0)),
        ("Spine", "Hips", (0.0, 1.24, 0.0), (0, 0, 0)),
        ("Chest", "Spine", (0.0, 1.43, 0.0), (0, 0, 0)),
        ("UpperChest", "Chest", (0.0, 1.62, 0.0), (0, 0, 0)),
        ("Neck", "UpperChest", (0.0, 1.76, 0.0), (0, 0, 0)),
        ("Head", "Neck", (0.0, 1.87, 0.0), (0, 0, 0)),

        # Left Arm (-X)
        ("LeftShoulder", "UpperChest", (-0.09, 1.68, 0.0), (0, 0, 0)),
        ("LeftUpperArm", "LeftShoulder", (-0.24, 1.68, 0.0), (0, 0, 0)),
        ("LeftLowerArm", "LeftUpperArm", (-0.56, 1.68, 0.0), (0, 0, 0)),
        ("LeftHand", "LeftLowerArm", (-0.84, 1.68, 0.0), (0, 0, 0)),
        ("LeftThumb1", "LeftHand", (-0.87, 1.67, 0.035), (0, 0, 0)),
        ("LeftIndex1", "LeftHand", (-0.92, 1.68, 0.02), (0, 0, 0)),

        # Right Arm (+X) + Weapon Socket for Trishul
        ("RightShoulder", "UpperChest", (0.09, 1.68, 0.0), (0, 0, 0)),
        ("RightUpperArm", "RightShoulder", (0.24, 1.68, 0.0), (0, 0, 0)),
        ("RightLowerArm", "RightUpperArm", (0.56, 1.68, 0.0), (0, 0, 0)),
        ("RightHand", "RightLowerArm", (0.84, 1.68, 0.0), (0, 0, 0)),
        ("RightThumb1", "RightHand", (0.87, 1.67, 0.035), (0, 0, 0)),
        ("RightIndex1", "RightHand", (0.92, 1.68, 0.02), (0, 0, 0)),
        ("WeaponHandSocket", "RightHand", (0.895, 1.67, 0.025), (0, 0, 0)),

        # Flowing Crimson Sash Tails
        ("SashTailLeft", "Hips", (-0.20, 1.00, 0.0), (0, 0, 0)),
        ("SashTailRight", "Hips", (0.20, 1.00, 0.0), (0, 0, 0)),

        # Left Leg (-X)
        ("LeftUpperLeg", "Hips", (-0.125, 1.02, 0.0), (0, 0, 0)),
        ("LeftLowerLeg", "LeftUpperLeg", (-0.125, 0.55, 0.0), (0, 0, 0)),
        ("LeftFoot", "LeftLowerLeg", (-0.125, 0.08, 0.0), (0, 0, 0)),
        ("LeftToes", "LeftFoot", (-0.125, 0.02, 0.13), (0, 0, 0)),

        # Right Leg (+X)
        ("RightUpperLeg", "Hips", (0.125, 1.02, 0.0), (0, 0, 0)),
        ("RightLowerLeg", "RightUpperLeg", (0.125, 0.55, 0.0), (0, 0, 0)),
        ("RightFoot", "RightLowerLeg", (0.125, 0.08, 0.0), (0, 0, 0)),
        ("RightToes", "RightFoot", (0.125, 0.02, 0.13), (0, 0, 0)),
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
# Sculpt Rakshasa Warrior Mesh (Matching Reference Image)
# ---------------------------------------------------------------------------

def build_rakshasa_mesh(bones: List[Dict]) -> MeshBuilder:
    b_idx = {b["name"]: i for i, b in enumerate(bones)}
    # Submeshes: 0=Skin, 1=Hair, 2=Cloth, 3=GoldArmor
    mb = MeshBuilder("Rakshasa_Mesh", ["Rakshasa_Skin", "Rakshasa_Hair", "Rakshasa_Cloth", "Rakshasa_GoldArmor"])

    def w_torso(p, *_):
        y = p[1]
        if y < 1.18:
            return [(b_idx["Hips"], 0.7), (b_idx["Spine"], 0.3)]
        if y < 1.35:
            t = (y - 1.18) / 0.17
            return [(b_idx["Hips"], (1 - t) * 0.35), (b_idx["Spine"], 0.65 + t * 0.35)]
        if y < 1.54:
            t = (y - 1.35) / 0.19
            return [(b_idx["Spine"], 1 - t), (b_idx["Chest"], t)]
        if y < 1.72:
            t = (y - 1.54) / 0.18
            return [(b_idx["Chest"], 1 - t), (b_idx["UpperChest"], t)]
        return [(b_idx["UpperChest"], 0.7), (b_idx["Neck"], 0.3)]

    def w_head(p, *_):
        if p[1] < 1.84:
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
            if ax < 0.21:
                return [(b_idx["UpperChest"], 0.35), (sh, 0.65)]
            if ax < 0.31:
                t = (ax - 0.21) / 0.10
                return [(sh, 1 - t), (ua, t)]
            if ax < 0.52:
                return [(ua, 1.0)]
            if ax < 0.60:
                t = (ax - 0.52) / 0.08
                return [(ua, 1 - t), (la, t)]
            if ax < 0.81:
                return [(la, 1.0)]
            if ax < 0.87:
                t = (ax - 0.81) / 0.06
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
            if y > 1.00:
                return [(b_idx["Hips"], 0.5), (ul, 0.5)]
            if y > 0.62:
                return [(ul, 1.0)]
            if y > 0.50:
                t = (0.62 - y) / 0.12
                return [(ul, 1 - t), (ll, t)]
            if y > 0.13:
                return [(ll, 1.0)]
            if y > 0.06:
                t = (0.13 - y) / 0.07
                return [(ll, 1 - t), (ft, t)]
            if p[2] > 0.10:
                return [(ft, 0.3), (to, 0.7)]
            return [(ft, 1.0)]

        return fn

    # --- 1. MUSCULAR TORSO & THICK NECK (Skin: Submesh 0) ---
    torso_levels = [
        (1.04, 0.200, 0.145, 0.150, 0.00),
        (1.18, 0.190, 0.140, 0.145, 0.00),
        (1.32, 0.205, 0.155, 0.148, 0.008),  # abs / obliques
        (1.48, 0.255, 0.178, 0.162, 0.015),  # wide lats & lower pecs
        (1.61, 0.275, 0.184, 0.165, 0.012),  # massive pectorals
        (1.70, 0.230, 0.138, 0.140, 0.000),  # heavy traps
        (1.76, 0.088, 0.082, 0.085, -0.008), # thick warrior neck
        (1.86, 0.072, 0.068, 0.074, -0.012),
    ]
    n_tseg = 20
    t_rings, t_uvs = [], []
    for li, (y, rx, rzf, rzb, zs) in enumerate(torso_levels):
        ring, uv_row = [], []
        for s in range(n_tseg):
            ang = 2.0 * math.pi * (s / float(n_tseg))
            ca, sa = math.cos(ang), math.sin(ang)
            rz = rzf if sa >= 0 else rzb
            pec = 0.018 if (1.50 <= y <= 1.66 and sa > 0.35 and abs(ca) > 0.15) else 0.0
            ab = 0.010 if (1.20 <= y <= 1.44 and sa > 0.65 and abs(ca) > 0.12) else 0.0
            px = rx * ca
            pz = zs + (rz + pec + ab) * sa
            ring.append((px, y, pz))
            uv_row.append((0.08 + 0.34 * (s / float(n_tseg)), 0.1 + 0.8 * (li / float(len(torso_levels) - 1))))
        t_rings.append(ring)
        t_uvs.append(uv_row)
    mb.add_tube(0, t_rings, t_uvs, w_torso, closed_loop=True, cap_start=True, cap_end=True)

    # --- 2. FIERCE SCULPTED HEAD & FACE (Skin: Submesh 0) ---
    # Head centered at (0, 1.96, 0.008), height ~ 0.26m (1.83..2.09)
    def eval_head_point(v_lat: float, theta: float) -> Tuple[float, float, float]:
        phi = -math.pi * 0.46 + math.pi * 0.92 * v_lat
        cp, sp = math.cos(phi), math.sin(phi)
        ca, sa = math.cos(theta), math.sin(theta)

        hx = 0.102 * cp * ca
        hy = 1.960 + 0.132 * sp
        hz = 0.008 + 0.114 * cp * sa

        # Square broad muscular jaw
        if v_lat < 0.38:
            jaw_t = (0.38 - v_lat) / 0.38
            hx *= (1.0 - 0.14 * jaw_t)
            if sa > 0.3:
                hz += 0.012 * math.exp(-((ca / 0.45) ** 2)) * (1.0 - jaw_t * 0.4)

        if sa > 0.50:
            # Deep fierce eye sockets
            eye_side = math.exp(-(((abs(ca) - 0.32) / 0.17) ** 2))
            eye_vert = math.exp(-(((v_lat - 0.50) / 0.07) ** 2))
            hz -= 0.008 * eye_side * eye_vert

            # Heavy brow ridge
            brow_w = math.exp(-((ca / 0.56) ** 2)) * math.exp(-(((v_lat - 0.58) / 0.06) ** 2))
            hz += 0.012 * brow_w

            # Broad flared demonic nose
            if 0.30 <= v_lat <= 0.54:
                nose_lat = math.exp(-((ca / 0.17) ** 2))
                nose_prof = ((0.54 - v_lat) / 0.18) ** 0.85 if v_lat >= 0.36 else max(0.0, (v_lat - 0.30) / 0.06) ** 1.3
                hz += 0.022 * nose_lat * nose_prof

            # Slightly recessed open-mouth / roaring jaw pocket
            mouth_w = math.exp(-((ca / 0.28) ** 2)) * math.exp(-(((v_lat - 0.22) / 0.055) ** 2))
            hz -= 0.007 * mouth_w

        return (hx, hy, hz)

    head_rings, head_uvs = [], []
    lat_n, lon_n = 22, 30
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

    # Pointed Rakshasa Ears
    for sign in (-1, 1):
        mb.add_ellipsoid(0, (sign * 0.106, 1.96, -0.008), (0.018, 0.042, 0.022), (0.10, 0.25, 0.35, 0.65), w_head, lat_segs=6, lon_segs=8, rot_euler=(0, 0, sign * -18))

    # --- 3. HEAVY MUSCULAR ARMS & FISTS (Skin: Submesh 0) ---
    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        arm_wf = w_arm(side)
        arm_pts = [
            (sign * 0.20, 1.68, 0.00),
            (sign * 0.26, 1.68, 0.00),
            (sign * 0.39, 1.68, 0.00),
            (sign * 0.55, 1.68, -0.006),
            (sign * 0.70, 1.68, 0.00),
            (sign * 0.83, 1.68, 0.00),
            (sign * 0.89, 1.68, 0.008),
            (sign * 0.95, 1.68, 0.010),
        ]
        arm_radii = [
            (0.085, 0.085),
            (0.080, 0.080),
            (0.072, 0.074),
            (0.060, 0.062),
            (0.066, 0.066),
            (0.046, 0.048),
            (0.032, 0.052),
            (0.022, 0.042),
        ]
        mb.add_swept_tube(0, arm_pts, arm_radii, (0.08, 0.15, 0.40, 0.85), arm_wf, n_seg=12)

        hand_b = b_idx[f"{side}Hand"]
        th_b = b_idx[f"{side}Thumb1"]
        in_b = b_idx[f"{side}Index1"]
        mb.add_swept_tube(
            0,
            [(sign * 0.86, 1.67, 0.040), (sign * 0.90, 1.66, 0.065), (sign * 0.93, 1.65, 0.080)],
            [(0.017, 0.017), (0.015, 0.015), (0.012, 0.012)],
            (0.10, 0.20, 0.30, 0.50), lambda *_: [(th_b, 0.8), (hand_b, 0.2)], n_seg=6,
        )
        for fi, z_off in enumerate([0.032, 0.010, -0.012, -0.032]):
            flen = 0.072 if fi in (1, 2) else 0.064
            mb.add_swept_tube(
                0,
                [(sign * 0.94, 1.68, z_off), (sign * (0.94 + flen * 0.55), 1.665, z_off), (sign * (0.94 + flen), 1.645, z_off)],
                [(0.013, 0.013), (0.012, 0.012), (0.009, 0.009)],
                (0.10, 0.20, 0.30, 0.50), lambda *_: [(in_b, 0.75), (hand_b, 0.25)], n_seg=6,
            )

    # --- 4. POWERFUL THIGHS, CALVES & BARE FEET (Skin: Submesh 0) ---
    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        leg_wf = w_leg(side)
        cx = sign * 0.125
        leg_pts = [
            (cx, 1.02, 0.0), (cx, 0.78, 0.012), (cx, 0.55, 0.0),
            (cx, 0.35, -0.010), (cx, 0.18, 0.0), (cx, 0.08, 0.0), (cx, 0.025, 0.012),
        ]
        leg_radii = [
            (0.105, 0.112), (0.095, 0.102), (0.068, 0.072),
            (0.072, 0.078), (0.052, 0.055), (0.044, 0.046), (0.045, 0.058),
        ]
        mb.add_swept_tube(0, leg_pts, leg_radii, (0.08, 0.15, 0.40, 0.85), leg_wf, n_seg=12)
        mb.add_swept_tube(
            0,
            [(cx, 0.042, -0.030), (cx, 0.036, 0.045), (cx, 0.028, 0.130), (cx, 0.020, 0.200)],
            [(0.046, 0.042), (0.050, 0.034), (0.054, 0.028), (0.046, 0.018)],
            (0.10, 0.15, 0.35, 0.55), leg_wf, n_seg=10,
        )

    # --- 5. WILD MANE, TOPKNOT, CURLED MUSTACHE & POINTED BEARD (Hair: Submesh 1) ---
    # Topknot bun peeking out above gold crown
    mb.add_ellipsoid(1, (0.0, 2.225, -0.015), (0.046, 0.065, 0.046), (0.1, 0.1, 0.9, 0.9), w_head, lat_segs=8, lon_segs=10)
    # Wild flowing mane fanning behind head & upper shoulders
    for lx, lz, flare in [
        (-0.15, -0.055, -0.09), (-0.09, -0.098, -0.05), (0.0, -0.115, 0.0), (0.09, -0.098, 0.05), (0.15, -0.055, 0.09)
    ]:
        pts = [
            (lx * 0.65, 1.98, lz),
            (lx * 1.15, 1.84, lz - 0.025),
            (lx * 1.45 + flare, 1.72, lz - 0.015),
            (lx * 1.60 + flare * 1.4, 1.65, lz + 0.010),
        ]
        rads = [(0.040, 0.032), (0.048, 0.034), (0.042, 0.026), (0.015, 0.012)]
        mb.add_swept_tube(
            1, pts, rads, (0.05, 0.05, 0.95, 0.95),
            lambda p, *_: [(b_idx["Head"], 0.65), (b_idx["UpperChest"], 0.35)] if p[1] < 1.78 else [(b_idx["Head"], 1.0)],
            n_seg=8,
        )
    # Thick Curled Handlebar Mustache
    for sign in (-1, 1):
        m_pts = [
            (sign * 0.015, 1.915, 0.122),
            (sign * 0.055, 1.908, 0.115),
            (sign * 0.095, 1.900, 0.092),
            (sign * 0.125, 1.922, 0.075),
        ]
        mb.add_swept_tube(1, m_pts, [(0.014, 0.012), (0.018, 0.014), (0.016, 0.012), (0.008, 0.008)], (0.1, 0.1, 0.9, 0.9), w_head, n_seg=7)
    # Pointed Warrior Beard
    mb.add_swept_tube(
        1,
        [(0.0, 1.865, 0.098), (0.0, 1.815, 0.102), (0.0, 1.755, 0.088)],
        [(0.068, 0.038), (0.052, 0.032), (0.018, 0.015)],
        (0.1, 0.1, 0.9, 0.9), w_head, n_seg=10,
    )

    # --- 6. CRIMSON BATTLE DHOTI, FRONT PATKA & FLOWING SASH TAILS (Cloth: Submesh 2) ---
    # Waist wrap & upper hip cloth
    w_rings, w_uvs = [], []
    for li, (y, rx, rz) in enumerate([(0.90, 0.235, 0.185), (1.02, 0.220, 0.172), (1.13, 0.212, 0.160)]):
        ring = [((rx + 0.008 * math.sin(2 * math.pi * s / 20 * 6)) * math.cos(2 * math.pi * s / 20), y, (rz + 0.008 * math.sin(2 * math.pi * s / 20 * 6)) * math.sin(2 * math.pi * s / 20)) for s in range(20)]
        uv_row = [(0.05 + 0.62 * (s / 20.0), 0.1 + 0.8 * (li / 2.0)) for s in range(20)]
        w_rings.append(ring)
        w_uvs.append(uv_row)
    mb.add_tube(2, w_rings, w_uvs, lambda *_: [(b_idx["Hips"], 0.85), (b_idx["Spine"], 0.15)], closed_loop=True, cap_start=True, cap_end=True)

    # Left & Right draped short battle dhoti thigh wraps (exposing muscular lower quads/knees like reference image!)
    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        leg_wf = w_leg(side)
        cx = sign * 0.125
        d_rings, d_uvs = [], []
        for li, (y, rx, rz) in enumerate([(0.70, 0.125, 0.135), (0.85, 0.135, 0.145), (1.00, 0.130, 0.142)]):
            ring = [(cx + rx * math.cos(2 * math.pi * s / 14), y, rz * math.sin(2 * math.pi * s / 14)) for s in range(14)]
            u_row = [(0.74 + 0.22 * (s / 14.0), 0.1 + 0.8 * (li / 2.0)) if li == 0 else (0.06 + 0.60 * (s / 14.0), li / 2.0) for s in range(14)]
            d_rings.append(ring)
            d_uvs.append(u_row)
        mb.add_tube(2, d_rings, d_uvs, leg_wf, closed_loop=True, cap_start=True, cap_end=True)

    # Central Front Hanging Crimson & Gold Patka Banner
    p_rings, p_uvs = [], []
    for li, (py, hw, pz) in enumerate([(0.56, 0.088, 0.175), (0.76, 0.092, 0.182), (0.94, 0.095, 0.178), (1.09, 0.098, 0.165)]):
        tz = 0.014
        p_rings.append([(-hw, py, pz + tz), (0.0, py, pz + tz + 0.005), (hw, py, pz + tz), (hw, py, pz - tz), (0.0, py, pz - tz), (-hw, py, pz - tz)])
        vc = 0.05 + 0.90 * (li / 3.0)
        p_uvs.append([(0.74, vc), (0.86, vc), (0.98, vc), (0.98, vc), (0.86, vc), (0.74, vc)])
    mb.add_tube(2, p_rings, p_uvs, lambda p, *_: [(b_idx["Hips"], 0.65), (b_idx["LeftUpperLeg"], 0.175), (b_idx["RightUpperLeg"], 0.175)], closed_loop=True, cap_start=True, cap_end=True)

    # Flared Crimson & Gold Side Sash Tails (crimson silk with gentle outward drape)
    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        sb = b_idx[f"SashTail{side}"]
        s_pts = [
            (sign * 0.20, 1.02, 0.00),
            (sign * 0.26, 0.86, -0.02),
            (sign * 0.31, 0.70, -0.04),
            (sign * 0.35, 0.56, -0.05),
        ]
        s_rad = [(0.042, 0.014), (0.056, 0.015), (0.068, 0.015), (0.052, 0.012)]
        mb.add_swept_tube(2, s_pts, s_rad, (0.08, 0.05, 0.68, 0.95), lambda *_: [(sb, 0.85), (b_idx["Hips"], 0.15)], n_seg=8)

    # --- 7. ORNATE GOLD WAR CROWN, HORNS, CHESTPLATE, BRACERS & GREAVES (GoldArmor: Submesh 3) ---
    # Gold War Helmet / Mukut Dome + Rim
    cr_pts = [(0.0, 2.025, 0.004), (0.0, 2.085, 0.002), (0.0, 2.155, -0.005), (0.0, 2.20, -0.010)]
    cr_rad = [(0.112, 0.122), (0.098, 0.106), (0.065, 0.070), (0.028, 0.030)]
    mb.add_swept_tube(3, cr_pts, cr_rad, (0.05, 0.05, 0.58, 0.95), w_head, n_seg=14)
    # Ruby Gem on Front of War Crown
    mb.add_ellipsoid(3, (0.0, 2.065, 0.122), (0.020, 0.024, 0.010), (0.70, 0.70, 0.95, 0.95), w_head, lat_segs=6, lon_segs=8)

    # Massive Curved Golden Horns (Left & Right sweeping out & up!)
    for sign in (-1, 1):
        horn_pts = [
            (sign * 0.092, 2.045, 0.00),
            (sign * 0.175, 2.075, -0.005),
            (sign * 0.225, 2.145, 0.005),
            (sign * 0.220, 2.235, 0.020),
            (sign * 0.185, 2.310, 0.032),
        ]
        horn_rad = [(0.032, 0.032), (0.028, 0.028), (0.022, 0.022), (0.014, 0.014), (0.005, 0.005)]
        mb.add_swept_tube(3, horn_pts, horn_rad, (0.05, 0.05, 0.58, 0.95), w_head, n_seg=10)

    # Wide Ornate Gold Collar Chestplate (Kavacha) cleanly over upper chest & shoulders
    col_rings, col_uvs = [], []
    for li, (y, rx, rzf, rzb) in enumerate([(1.54, 0.220, 0.214, 0.180), (1.63, 0.265, 0.216, 0.186), (1.71, 0.195, 0.160, 0.156)]):
        ring = [(rx * math.cos(2 * math.pi * s / 20), y, 0.010 + (rzf if math.sin(2 * math.pi * s / 20) >= 0 else rzb) * math.sin(2 * math.pi * s / 20)) for s in range(20)]
        uv_row = [(0.05 + 0.52 * (s / 20.0), li / 2.0) for s in range(20)]
        col_rings.append(ring)
        col_uvs.append(uv_row)
    mb.add_tube(3, col_rings, col_uvs, lambda *_: [(b_idx["UpperChest"], 0.8), (b_idx["Chest"], 0.2)], closed_loop=True, cap_start=True, cap_end=True)
    # Central Pendant Medallion on Collar
    mb.add_ellipsoid(3, (0.0, 1.50, 0.218), (0.038, 0.046, 0.018), (0.05, 0.05, 0.58, 0.95), lambda *_: [(b_idx["Chest"], 1.0)], lat_segs=6, lon_segs=8)

    # Gold Belt & Large Embossed Waist Buckle
    b_rings, b_uvs = [], []
    for li, (y, rx, rz) in enumerate([(1.06, 0.226, 0.178), (1.13, 0.218, 0.170)]):
        ring = [(rx * math.cos(2 * math.pi * s / 20), y, rz * math.sin(2 * math.pi * s / 20)) for s in range(20)]
        uv_row = [(0.05 + 0.52 * (s / 20.0), li) for s in range(20)]
        b_rings.append(ring)
        b_uvs.append(uv_row)
    mb.add_tube(3, b_rings, b_uvs, lambda *_: [(b_idx["Hips"], 1.0)], closed_loop=True, cap_start=True, cap_end=True)
    mb.add_ellipsoid(3, (0.0, 1.095, 0.180), (0.062, 0.058, 0.022), (0.05, 0.05, 0.58, 0.95), lambda *_: [(b_idx["Hips"], 1.0)], lat_segs=8, lon_segs=10)

    # Bicep Armlets & Heavy Flared Gold Forearm Bracers
    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        ua_b = b_idx[f"{side}UpperArm"]
        la_b = b_idx[f"{side}LowerArm"]
        ha_b = b_idx[f"{side}Hand"]
        mb.add_swept_tube(3, [(sign * 0.34, 1.68, 0.0), (sign * 0.38, 1.68, 0.0)], [(0.080, 0.082), (0.080, 0.082)], (0.05, 0.05, 0.58, 0.95), lambda *_: [(ua_b, 1.0)], n_seg=10)
        # Heavy forearm gauntlet bracer with flared elbow rim
        mb.add_swept_tube(
            3,
            [(sign * 0.61, 1.68, 0.0), (sign * 0.72, 1.68, 0.0), (sign * 0.82, 1.68, 0.0)],
            [(0.072, 0.074), (0.068, 0.070), (0.054, 0.056)],
            (0.05, 0.05, 0.58, 0.95), lambda *_: [(la_b, 0.8), (ha_b, 0.2)], n_seg=12,
        )

    # Heavy Ornate Gold Shin Greaves
    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        ll_b = b_idx[f"{side}LowerLeg"]
        ft_b = b_idx[f"{side}Foot"]
        cx = sign * 0.125
        mb.add_swept_tube(
            3,
            [(cx, 0.095, 0.0), (cx, 0.220, 0.0), (cx, 0.310, 0.0)],
            [(0.054, 0.058), (0.068, 0.072), (0.078, 0.082)],
            (0.05, 0.05, 0.58, 0.95), lambda *_: [(ll_b, 0.8), (ft_b, 0.2)], n_seg=12,
        )

    mb.compute_normals()
    return mb


# ---------------------------------------------------------------------------
# Separate 3D Weapon Object: Ornate Golden Trishul (Trident Spear)
# ---------------------------------------------------------------------------

def build_trishul_mesh() -> MeshBuilder:
    mb = MeshBuilder("RakshasaTrishul_Mesh", ["Rakshasa_Weapon"])
    w_root = lambda *_: [(0, 1.0)]

    # Long dark iron shaft (y = -1.15 .. +0.76, grip at y = 0)
    mb.add_swept_tube(
        0,
        [(0.0, -1.15, 0.0), (0.0, 0.0, 0.0), (0.0, 0.76, 0.0)],
        [(0.020, 0.020), (0.022, 0.022), (0.024, 0.024)],
        (0.56, 0.05, 0.94, 0.95), w_root, n_seg=10,
    )
    # Ornate Gold Neck Collar & Base Guard
    mb.add_swept_tube(
        0,
        [(0.0, 0.72, 0.0), (0.0, 0.80, 0.0), (0.0, 0.88, 0.0), (0.0, 0.94, 0.0)],
        [(0.036, 0.036), (0.048, 0.044), (0.058, 0.034), (0.044, 0.026)],
        (0.05, 0.05, 0.45, 0.95), w_root, n_seg=12,
    )
    # Tall Central Spear Blade (y = 0.92 .. 1.48)
    mb.add_swept_tube(
        0,
        [(0.0, 0.92, 0.0), (0.0, 1.05, 0.0), (0.0, 1.24, 0.0), (0.0, 1.48, 0.0)],
        [(0.038, 0.018), (0.056, 0.020), (0.036, 0.014), (0.002, 0.002)],
        (0.05, 0.05, 0.45, 0.95), w_root, n_seg=8,
    )
    # Sweeping Left & Right Outer Trident Prongs
    for sign in (-1.0, 1.0):
        prong_pts = [
            (sign * 0.035, 0.89, 0.0),
            (sign * 0.135, 0.94, 0.0),
            (sign * 0.185, 1.06, 0.0),
            (sign * 0.165, 1.20, 0.0),
            (sign * 0.105, 1.32, 0.0),
        ]
        prong_rad = [(0.022, 0.018), (0.026, 0.016), (0.024, 0.014), (0.016, 0.010), (0.003, 0.003)]
        mb.add_swept_tube(0, prong_pts, prong_rad, (0.05, 0.05, 0.45, 0.95), w_root, n_seg=8)

    mb.compute_normals()
    return mb


# ---------------------------------------------------------------------------
# All 8 Enemy Animations (Idle, Patrol, Walk, Run, Attack, Defense, Die, Win)
# ---------------------------------------------------------------------------

def build_rakshasa_animations(bones: List[Dict]) -> List[Dict]:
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

    # --- 1. IDLE (2.2s loop — Heavy menacing stance, Trishul upright in Right hand) ---
    def pose_idle(u, _t):
        s = math.sin(u * 2.0 * math.pi)
        rot = {
            "Hips": (0.0, -4.0, 0.0),
            "Spine": (4.0 + s * 1.5, 2.0, 0.0),
            "Chest": (3.0 + s * 1.8, 2.0, 0.0),
            "UpperChest": (2.0 + s * 1.2, 0.0, 0.0),
            "Head": (-4.0 - s * 1.5, 0.0, 0.0),
            # Left arm clenched & ready (rx < 0 forward, ry > 0 elbow forward)
            "LeftShoulder": (0.0, 0.0, 6.0),
            "LeftUpperArm": (-8.0, 0.0, 56.0 + s * 1.5),
            "LeftLowerArm": (0.0, 32.0, 10.0),
            "LeftHand": (0.0, 0.0, -8.0),
            # Right arm holds Trishul planted upright at side (ry < 0 elbow forward)
            "RightShoulder": (0.0, 0.0, -6.0),
            "RightUpperArm": (-6.0, 0.0, -58.0 - s * 1.5),
            "RightLowerArm": (0.0, -34.0, -8.0),
            "RightHand": (0.0, 0.0, 62.0),
            "LeftUpperLeg": (-4.0, -8.0, -6.0),
            "LeftLowerLeg": (8.0, 0.0, 0.0),
            "RightUpperLeg": (4.0, 8.0, 6.0),
            "RightLowerLeg": (8.0, 0.0, 0.0),
            "SashTailLeft": (0.0, 0.0, -6.0 + s * 3.0),
            "SashTailRight": (0.0, 0.0, 6.0 - s * 3.0),
        }
        return rot, {"Hips": (0.0, -0.015 + s * 0.008, 0.0)}

    # --- 2. PATROL (1.3s loop — Alert prowling walk scanning left/right, Trishul ready) ---
    def pose_patrol(u, _t):
        ph = u * 2.0 * math.pi
        s = math.sin(ph)
        c = math.cos(ph)
        bob = abs(c) * 0.025 - 0.018
        rot = {
            "Hips": (4.0, s * 5.0, -s * 3.0),
            "Spine": (6.0, -s * 4.0, 0.0),
            "Chest": (4.0, -s * 4.0, 0.0),
            "Head": (-6.0, s * 14.0, 0.0),  # Scans surroundings while patrolling
            "LeftShoulder": (0.0, 0.0, 6.0),
            "LeftUpperArm": (-6.0 + s * 16.0, 0.0, 56.0),
            "LeftLowerArm": (0.0, 32.0 + max(0.0, -s) * 12.0, 8.0),
            "RightShoulder": (0.0, 0.0, -6.0),
            "RightUpperArm": (-14.0 - s * 10.0, 0.0, -54.0),
            "RightLowerArm": (0.0, -48.0, -12.0),
            "RightHand": (42.0, 0.0, 26.0),
            "LeftUpperLeg": (-s * 24.0 - 4.0, 0.0, -4.0),
            "LeftLowerLeg": (max(0.0, -c) * 38.0 + 6.0, 0.0, 0.0),
            "LeftFoot": (s * 12.0, 0.0, 0.0),
            "RightUpperLeg": (s * 24.0 - 4.0, 0.0, 4.0),
            "RightLowerLeg": (max(0.0, c) * 38.0 + 6.0, 0.0, 0.0),
            "RightFoot": (-s * 12.0, 0.0, 0.0),
            "SashTailLeft": (8.0, 0.0, -8.0 + s * 5.0),
            "SashTailRight": (8.0, 0.0, 8.0 + s * 5.0),
        }
        return rot, {"Hips": (0.0, bob, 0.0)}

    # --- 3. WALK (1.0s loop — Heavy warrior march) ---
    def pose_walk(u, _t):
        ph = u * 2.0 * math.pi
        s = math.sin(ph)
        c = math.cos(ph)
        bob = abs(c) * 0.032 - 0.020
        rot = {
            "Hips": (3.0, s * 7.0, -s * 3.5),
            "Spine": (5.0, -s * 5.0, 0.0),
            "Chest": (4.0, -s * 5.0, 0.0),
            "Head": (-5.0, s * 3.0, 0.0),
            "LeftShoulder": (0.0, 0.0, 6.0),
            "LeftUpperArm": (-4.0 + s * 22.0, 0.0, 56.0),
            "LeftLowerArm": (0.0, 28.0 + max(0.0, -s) * 14.0, 8.0),
            "RightShoulder": (0.0, 0.0, -6.0),
            "RightUpperArm": (-8.0 - s * 20.0, 0.0, -54.0),
            "RightLowerArm": (0.0, -44.0 - max(0.0, s) * 14.0, -10.0),
            "RightHand": (45.0, 0.0, 24.0),
            "LeftUpperLeg": (-s * 28.0 - 3.0, 0.0, -3.0),
            "LeftLowerLeg": (max(0.0, -c) * 44.0 + 6.0, 0.0, 0.0),
            "LeftFoot": (s * 14.0, 0.0, 0.0),
            "RightUpperLeg": (s * 28.0 - 3.0, 0.0, 3.0),
            "RightLowerLeg": (max(0.0, c) * 44.0 + 6.0, 0.0, 0.0),
            "RightFoot": (-s * 14.0, 0.0, 0.0),
            "SashTailLeft": (10.0, 0.0, -10.0 + c * 6.0),
            "SashTailRight": (10.0, 0.0, 10.0 - c * 6.0),
        }
        return rot, {"Hips": (0.0, bob, 0.0)}

    # --- 4. RUN (0.65s loop — Aggressive charging sprint) ---
    def pose_run(u, _t):
        ph = u * 2.0 * math.pi
        s = math.sin(ph)
        c = math.cos(ph)
        bob = -abs(s) * 0.055 + 0.025
        rot = {
            "Hips": (14.0, s * 10.0, -s * 4.0),
            "Spine": (10.0, -s * 8.0, 0.0),
            "Chest": (10.0, -s * 8.0, 0.0),
            "Head": (-16.0, s * 5.0, 0.0),
            "LeftShoulder": (0.0, 0.0, 8.0),
            "LeftUpperArm": (-10.0 + s * 34.0, 0.0, 52.0),
            "LeftLowerArm": (0.0, 62.0 + max(0.0, -s) * 16.0, 8.0),
            "RightShoulder": (0.0, 0.0, -8.0),
            "RightUpperArm": (-18.0 - s * 28.0, 0.0, -52.0),
            "RightLowerArm": (0.0, -72.0, -14.0),
            "RightHand": (0.0, 0.0, 38.0),
            "LeftUpperLeg": (-s * 46.0 - 6.0, 0.0, -3.0),
            "LeftLowerLeg": (max(0.0, -c) * 74.0 + 10.0, 0.0, 0.0),
            "LeftFoot": (s * 20.0, 0.0, 0.0),
            "RightUpperLeg": (s * 46.0 - 6.0, 0.0, 3.0),
            "RightLowerLeg": (max(0.0, c) * 74.0 + 10.0, 0.0, 0.0),
            "RightFoot": (-s * 20.0, 0.0, 0.0),
            "SashTailLeft": (22.0 + abs(s) * 8.0, 0.0, -14.0),
            "SashTailRight": (22.0 + abs(s) * 8.0, 0.0, 14.0),
        }
        return rot, {"Hips": (0.0, bob, 0.0)}

    # --- 5. ATTACK (0.95s non-loop — Wind-up + Heavy Trishul Thrust/Strike + Recovery) ---
    def pose_attack(u, _t):
        spine_x = sample_keyframe_track([(0.0, (4, 0, 0)), (0.30, (-14, 18, 0)), (0.55, (24, -22, 0)), (1.0, (4, 0, 0))], u)
        r_uarm = sample_keyframe_track([(0.0, (-6, 0, -58)), (0.30, (-12, 34, 16)), (0.55, (-68, -8, -18)), (1.0, (-6, 0, -58))], u)
        r_larm = sample_keyframe_track([(0.0, (0, -34, -8)), (0.30, (0, -74, -14)), (0.55, (0, -14, -6)), (1.0, (0, -34, -8))], u)
        r_hand = sample_keyframe_track([(0.0, (0, 0, 62)), (0.30, (-15, 0, 20)), (0.55, (72, 0, 12)), (1.0, (0, 0, 62))], u)
        l_uarm = sample_keyframe_track([(0.0, (-8, 0, 56)), (0.30, (-28, 0, 46)), (0.55, (14, 0, 54)), (1.0, (-8, 0, 56))], u)
        rot = {
            "Hips": (0.0, spine_x[1] * 0.4, 0.0),
            "Spine": (spine_x[0] * 0.5, spine_x[1] * 0.5, 0.0),
            "Chest": (spine_x[0] * 0.6, spine_x[1] * 0.5, 0.0),
            "Head": (-spine_x[0] * 0.6, -spine_x[1] * 0.7, 0.0),
            "LeftUpperArm": l_uarm,
            "LeftLowerArm": (0.0, 44.0, 10.0),
            "RightUpperArm": r_uarm,
            "RightLowerArm": r_larm,
            "RightHand": r_hand,
            "LeftUpperLeg": (-18.0 if 0.35 <= u <= 0.75 else -4.0, 0.0, -5.0),
            "LeftLowerLeg": (28.0 if 0.35 <= u <= 0.75 else 8.0, 0.0, 0.0),
            "RightUpperLeg": (14.0 if 0.35 <= u <= 0.75 else 4.0, 0.0, 5.0),
            "RightLowerLeg": (12.0, 0.0, 0.0),
        }
        hip_z = 0.14 * math.sin(max(0.0, min(1.0, (u - 0.25) / 0.45)) * math.pi)
        return rot, {"Hips": (0.0, -0.04, hip_z)}

    # --- 6. DEFENSE / BLOCK (1.2s loop — Braced Guard holding Trishul across body) ---
    def pose_defense(u, _t):
        s = math.sin(u * 2.0 * math.pi)
        rot = {
            "Hips": (6.0, 22.0, 0.0),
            "Spine": (6.0 + s * 1.0, 6.0, 0.0),
            "Chest": (6.0, 4.0, 0.0),
            "Head": (-10.0, -28.0, 0.0),  # Eyes locked straight forward
            # Left arm braced forward guarding
            "LeftShoulder": (0.0, 16.0, 6.0),
            "LeftUpperArm": (-36.0, 10.0, 38.0),
            "LeftLowerArm": (0.0, 96.0, 18.0),
            # Right arm pulls Trishul diagonally across chest/face like a guard bar
            "RightShoulder": (0.0, -14.0, -4.0),
            "RightUpperArm": (-42.0, -14.0, -22.0 + s * 1.5),
            "RightLowerArm": (0.0, -104.0, -28.0),
            "RightHand": (0.0, -20.0, -35.0),
            "LeftUpperLeg": (-20.0, -10.0, -8.0),
            "LeftLowerLeg": (36.0, 0.0, 0.0),
            "RightUpperLeg": (16.0, 16.0, 8.0),
            "RightLowerLeg": (28.0, 0.0, 0.0),
        }
        return rot, {"Hips": (0.0, -0.10, -0.04)}

    # --- 7. DIE (1.45s non-loop — Stagger, drop to knees, collapse) ---
    def pose_die(u, _t):
        hip_p = sample_keyframe_track([(0.0, (0, 0, 0)), (0.35, (0, -0.34, -0.06)), (0.72, (0, -0.72, -0.22)), (1.0, (0, -0.94, -0.32))], u)
        hip_r = sample_keyframe_track([(0.0, (0, 0, 0)), (0.35, (-14, 0, 0)), (0.72, (48, 0, 8)), (1.0, (86, 0, 10))], u)
        rot = {
            "Hips": hip_r,
            "Spine": (18.0 * u, 0.0, 0.0),
            "Chest": (14.0 * u, 0.0, 0.0),
            "Head": (22.0 * u, 0.0, 0.0),
            "LeftUpperArm": (-4.0, 0.0, 56.0 - 24.0 * u),
            "LeftLowerArm": (0.0, 32.0, 10.0),
            "RightUpperArm": (-8.0, 0.0, -54.0 + 26.0 * u),
            "RightLowerArm": (0.0, -44.0, -10.0),
            "LeftUpperLeg": (-38.0 * min(1.0, u * 1.5), 0.0, -5.0),
            "LeftLowerLeg": (76.0 * min(1.0, u * 1.5), 0.0, 0.0),
            "RightUpperLeg": (-18.0 * u, 0.0, 6.0),
            "RightLowerLeg": (42.0 * u, 0.0, 0.0),
        }
        return rot, {"Hips": hip_p}

    # --- 8. WIN / VICTORY (1.60s non-loop — Triumphant Roar thrusting Trishul skyward!) ---
    def pose_win(u, _t):
        k = sample_keyframe_track([(0.0, (0, 0, 0)), (0.30, (1.0, 0, 0)), (0.75, (1.0, 0, 0)), (1.0, (0.85, 0, 0))], u)[0]
        shake = math.sin(u * 10.0 * math.pi) * 3.0 * k
        rot = {
            "Hips": (-4.0 * k, 0.0, 0.0),
            "Spine": (-8.0 * k, 0.0, 0.0),
            "Chest": (-10.0 * k, 0.0, 0.0),
            "Head": (-18.0 * k, shake, 0.0),  # Head thrown back roaring!
            "LeftShoulder": (0.0, 0.0, -14.0 * k),
            "LeftUpperArm": (-24.0 * k, 0.0, 56.0 - 70.0 * k),
            "LeftLowerArm": (0.0, 48.0, 12.0),
            "RightShoulder": (0.0, 0.0, 16.0 * k),
            "RightUpperArm": (-28.0 * k, 0.0, -54.0 + 104.0 * k),  # Right arm raised high!
            "RightLowerArm": (0.0, -24.0, -10.0),
            "RightHand": (0.0, 0.0, 62.0 - 110.0 * k),  # Trishul thrust straight skyward!
            "LeftUpperLeg": (-6.0, -8.0, -6.0),
            "LeftLowerLeg": (10.0, 0.0, 0.0),
            "RightUpperLeg": (6.0, 8.0, 6.0),
            "RightLowerLeg": (10.0, 0.0, 0.0),
            "SashTailLeft": (12.0 * k, 0.0, -14.0 * k),
            "SashTailRight": (12.0 * k, 0.0, 14.0 * k),
        }
        return rot, {"Hips": (0.0, 0.02 * k, 0.0)}

    return [
        make_clip("Rakshasa_Idle", 2.20, True, 24, pose_idle),
        make_clip("Rakshasa_Patrol", 1.30, True, 30, pose_patrol),
        make_clip("Rakshasa_Walk", 1.00, True, 30, pose_walk),
        make_clip("Rakshasa_Run", 0.65, True, 30, pose_run),
        make_clip("Rakshasa_Attack", 0.95, False, 30, pose_attack),
        make_clip("Rakshasa_Defense", 1.20, True, 24, pose_defense),
        make_clip("Rakshasa_Die", 1.45, False, 24, pose_die),
        make_clip("Rakshasa_Win", 1.60, False, 24, pose_win),
    ]


def write_rakshasa_binary_data(
    out_path: str,
    rak_mb: MeshBuilder,
    rak_bones: List[Dict],
    trishul_mb: MeshBuilder,
    trishul_bones: List[Dict],
    animations: List[Dict],
) -> None:
    buf = bytearray(b"RAKS3D01")
    _write_mesh_bin(buf, rak_mb, rak_bones)
    _write_mesh_bin(buf, trishul_mb, trishul_bones)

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

    rak_bones = build_rakshasa_skeleton()
    root_bone = [{"name": "Root", "parent": -1, "localPos": [0, 0, 0], "localRot": [0, 0, 0, 1], "worldPos": [0, 0, 0], "invBindPose": [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1]}]

    rak_mb = build_rakshasa_mesh(rak_bones)
    trishul_mb = build_trishul_mesh()

    validate_mesh(rak_mb, rak_bones)
    validate_mesh(trishul_mb, root_bone)

    animations = build_rakshasa_animations(rak_bones)
    print(f"Generated {len(animations)} Rakshasa animations:", [a["name"] for a in animations])

    bytes_path = os.path.join(DATA_DIR, "Rakshasa3DData.bytes")
    write_rakshasa_binary_data(bytes_path, rak_mb, rak_bones, trishul_mb, root_bone, animations)
    print(f"Saved Unity 3D binary data -> {bytes_path} ({os.path.getsize(bytes_path) / 1024:.1f} KB)")

    rak_tex_files = [
        os.path.join(TEX_DIR, "Rakshasa_Skin.png"),
        os.path.join(TEX_DIR, "Rakshasa_Hair.png"),
        os.path.join(TEX_DIR, "Rakshasa_Cloth.png"),
        os.path.join(TEX_DIR, "Rakshasa_GoldArmor.png"),
    ]
    trishul_tex_file = os.path.join(TEX_DIR, "Rakshasa_Weapon.png")

    export_glb(
        os.path.join(EXPORT_DIR, "Rakshasa.glb"),
        rak_mb, rak_bones, rak_tex_files,
        [0.05, 0.0, 0.05, 0.80], [0.58, 0.72, 0.55, 0.30],
        animations=animations,
    )
    export_glb(os.path.join(EXPORT_DIR, "RakshasaTrishul.glb"), trishul_mb, root_bone, [trishul_tex_file], [0.75], [0.30])
    print("Exported portable GLB models ->", EXPORT_DIR)

    rak_tex_imgs = [np.array(Image.open(p).convert("RGB")) for p in rak_tex_files]
    trishul_tex_img = [np.array(Image.open(trishul_tex_file).convert("RGB"))]
    rak_idx = {b["name"]: i for i, b in enumerate(rak_bones)}
    anim_map = {a["name"]: a for a in animations}

    def render_rak_pose(filename: str, anim_obj: Dict = None, norm_t: float = 0.0, cam_pos=(0.35, 1.25, 3.85), look=(0.0, 1.15, 0.0)):
        mats = eval_skeleton_world_mats(rak_bones, anim_obj, norm_t)
        pts = skin_mesh_positions(rak_mb, rak_bones, mats)
        ws_m = mats[rak_idx["WeaponHandSocket"]]
        t_pts = (ws_m @ np.column_stack([np.array(trishul_mb.positions), np.ones(len(trishul_mb.positions))]).T).T[:, :3]
        render_preview(
            os.path.join(PREVIEW_DIR, filename),
            [(rak_mb, pts, rak_tex_imgs), (trishul_mb, t_pts, trishul_tex_img)],
            cam_pos, look,
        )

    render_rak_pose("rakshasa_01_idle_front.png", anim_map["Rakshasa_Idle"], 0.25, cam_pos=(0.25, 1.25, 3.85), look=(0.0, 1.15, 0.0))
    render_rak_pose("rakshasa_02_face_closeup.png", anim_map["Rakshasa_Idle"], 0.25, cam_pos=(0.12, 1.98, 0.82), look=(0.0, 1.95, 0.0))
    render_rak_pose("rakshasa_03_attack.png", anim_map["Rakshasa_Attack"], 0.55, cam_pos=(2.2, 1.35, 3.1), look=(0.0, 1.20, 0.2))
    render_rak_pose("rakshasa_04_defense.png", anim_map["Rakshasa_Defense"], 0.25, cam_pos=(1.4, 1.30, 3.2), look=(0.0, 1.15, 0.0))
    render_rak_pose("rakshasa_05_win.png", anim_map["Rakshasa_Win"], 0.50, cam_pos=(0.8, 1.45, 3.8), look=(0.0, 1.30, 0.0))
    render_rak_pose("rakshasa_06_walk.png", anim_map["Rakshasa_Walk"], 0.25, cam_pos=(2.6, 1.25, 2.5), look=(0.0, 1.15, 0.0))
    print("Rendered Rakshasa verification previews ->", PREVIEW_DIR)


if __name__ == "__main__":
    main()
