#!/usr/bin/env python3
"""
Procedural 3D Character, Rig, Ten-Head Dashanan Morphable Rig, Chandrahas Sword,
and 10 Animations for Ravana — King of Lanka (Project Ayodhya).

Outputs:
  1. Assets/Art/Characters/Ravana/Data/Ravana3DData.bytes  (Magic: RAVN3D01)
  2. 3DExports/Ravana/Ravana.glb & Chandrahas.glb
  3. Tools/previews/ravana_*.png
"""

import math
import os
import struct
from typing import Dict, List, Tuple
import numpy as np
from PIL import Image

from generate_rama_3d import quat_mul
from generate_lakshmana_3d import (
    MeshBuilder,
    quat_from_euler_xyz,
    mat4_from_trs,
    smoothstep,
    render_preview,
    export_glb,
    _write_str,
)

ROOT_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TEX_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Characters", "Ravana", "Textures")
DATA_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Characters", "Ravana", "Data")
EXPORT_DIR = os.path.join(ROOT_DIR, "3DExports", "Ravana")
PREVIEW_DIR = os.path.join(ROOT_DIR, "Tools", "previews")

AUX_HEAD_SPECS = [
    # (bone_name, offset_from_main_head, yaw_deg, scale_mult)
    ("Head_L1", (-0.175, -0.008, -0.014), -7.0, 0.88),
    ("Head_L2", (-0.335, -0.020, -0.044), -15.0, 0.82),
    ("Head_L3", (-0.480, -0.036, -0.092), -24.0, 0.76),
    ("Head_L4", (-0.605, -0.055, -0.155), -34.0, 0.70),
    ("Head_R1", (0.175, -0.008, -0.014), 7.0, 0.88),
    ("Head_R2", (0.335, -0.020, -0.044), 15.0, 0.82),
    ("Head_R3", (0.480, -0.036, -0.092), 24.0, 0.76),
    ("Head_R4", (0.605, -0.055, -0.155), 34.0, 0.70),
    ("Head_Rear", (0.000, 0.010, -0.175), 180.0, 0.86),
]

MAIN_HEAD_POS = (0.0, 1.885, 0.010)


def build_ravana_skeleton() -> List[Dict]:
    raw = [
        ("Hips", -1, (0.0, 1.06, 0.0), (0, 0, 0)),
        ("Spine", 0, (0.0, 0.14, 0.0), (0, 0, 0)),
        ("Chest", 1, (0.0, 0.19, 0.0), (0, 0, 0)),
        ("UpperChest", 2, (0.0, 0.19, 0.0), (0, 0, 0)),
        ("Neck", 3, (0.0, 0.21, 0.0), (0, 0, 0)),
        ("Head", 4, (0.0, 0.095, 0.010), (0, 0, 0)),

        # 9 Auxiliary Head Bones parented cleanly under Head (#5) for 1 <-> 10 transformation!
        ("Head_L1", 5, AUX_HEAD_SPECS[0][1], (0, AUX_HEAD_SPECS[0][2], 0)),
        ("Head_L2", 5, AUX_HEAD_SPECS[1][1], (0, AUX_HEAD_SPECS[1][2], 0)),
        ("Head_L3", 5, AUX_HEAD_SPECS[2][1], (0, AUX_HEAD_SPECS[2][2], 0)),
        ("Head_L4", 5, AUX_HEAD_SPECS[3][1], (0, AUX_HEAD_SPECS[3][2], 0)),
        ("Head_R1", 5, AUX_HEAD_SPECS[4][1], (0, AUX_HEAD_SPECS[4][2], 0)),
        ("Head_R2", 5, AUX_HEAD_SPECS[5][1], (0, AUX_HEAD_SPECS[5][2], 0)),
        ("Head_R3", 5, AUX_HEAD_SPECS[6][1], (0, AUX_HEAD_SPECS[6][2], 0)),
        ("Head_R4", 5, AUX_HEAD_SPECS[7][1], (0, AUX_HEAD_SPECS[7][2], 0)),
        ("Head_Rear", 5, AUX_HEAD_SPECS[8][1], (0, AUX_HEAD_SPECS[8][2], 0)),

        ("LeftShoulder", 3, (-0.09, -0.02, 0.0), (0, 0, 0)),       # 15
        ("LeftUpperArm", 15, (-0.15, 0.0, 0.0), (0, 0, 0)),       # 16
        ("LeftLowerArm", 16, (-0.30, 0.0, 0.0), (0, 0, 0)),       # 17
        ("LeftHand", 17, (-0.27, 0.0, 0.0), (0, 0, 0)),           # 18
        ("LeftThumb1", 18, (-0.04, -0.015, 0.03), (0, 0, 0)),     # 19
        ("LeftIndex1", 18, (-0.08, 0.0, 0.018), (0, 0, 0)),       # 20

        ("RightShoulder", 3, (0.09, -0.02, 0.0), (0, 0, 0)),       # 21
        ("RightUpperArm", 21, (0.15, 0.0, 0.0), (0, 0, 0)),       # 22
        ("RightLowerArm", 22, (0.30, 0.0, 0.0), (0, 0, 0)),       # 23
        ("RightHand", 23, (0.27, 0.0, 0.0), (0, 0, 0)),           # 24
        ("RightThumb1", 24, (0.04, -0.015, 0.03), (0, 0, 0)),     # 25
        ("RightIndex1", 24, (0.08, 0.0, 0.018), (0, 0, 0)),       # 26
        ("SwordHandSocket", 24, (0.075, -0.038, 0.008), (0, 105, 85)), # 27

        ("LeftUpperLeg", 0, (-0.125, -0.08, 0.0), (0, 0, 0)),     # 28
        ("LeftLowerLeg", 28, (0.0, -0.48, 0.0), (0, 0, 0)),       # 29
        ("LeftFoot", 29, (0.0, -0.45, 0.0), (0, 0, 0)),           # 30

        ("RightUpperLeg", 0, (0.125, -0.08, 0.0), (0, 0, 0)),     # 31
        ("RightLowerLeg", 31, (0.0, -0.48, 0.0), (0, 0, 0)),      # 32
        ("RightFoot", 32, (0.0, -0.45, 0.0), (0, 0, 0)),          # 33

        ("CapeUpper", 3, (0.0, 0.16, -0.155), (0, 0, 0)),         # 34
        ("CapeMid", 34, (0.0, -0.42, -0.035), (0, 0, 0)),         # 35
        ("CapeLower", 35, (0.0, -0.46, -0.025), (0, 0, 0)),       # 36
    ]

    bones: List[Dict] = []
    world_mats: List[np.ndarray] = []
    for name, p_idx, lpos, leul in raw:
        q = quat_from_euler_xyz(*leul)
        lm = mat4_from_trs(lpos, q)
        wm = lm if p_idx < 0 else (world_mats[p_idx] @ lm)
        world_mats.append(wm)
        inv_b = np.linalg.inv(wm)
        bones.append({
            "name": name,
            "parent": p_idx,
            "localPos": list(lpos),
            "localRot": list(q),
            "worldPos": wm[:3, 3].tolist(),
            "invBindPose": inv_b.T.reshape(-1).tolist(),
            "worldMat": wm,
        })
    return bones


def build_sculpted_head_and_crown(
    mb: MeshBuilder,
    center: Tuple[float, float, float],
    yaw_deg: float,
    scale: float,
    bone_idx: int,
    is_main: bool = False,
) -> None:
    """Build 1 chiseled, symmetrical warrior head + hair + golden Lanka Mukut crown skinned 100% to bone_idx."""
    wf = lambda *_: [(bone_idx, 1.0)]
    q_rot = quat_from_euler_xyz(0.0, yaw_deg, 0.0)
    rot_m = mat4_from_trs((0, 0, 0), q_rot)[:3, :3]
    c_arr = np.array(center, dtype=np.float64)

    def xform(lp: Tuple[float, float, float]) -> Tuple[float, float, float]:
        wp = c_arr + (rot_m @ (np.array(lp, dtype=np.float64) * scale))
        return (float(wp[0]), float(wp[1]), float(wp[2]))

    def head_half_width(v_lat: float) -> float:
        pts = [
            (0.00, 0.008), (0.03, 0.024), (0.07, 0.038), (0.14, 0.056),
            (0.23, 0.072), (0.33, 0.080), (0.43, 0.084), (0.57, 0.083),
            (0.71, 0.079), (0.85, 0.068), (0.95, 0.042), (1.00, 0.008),
        ]
        for k in range(len(pts) - 1):
            v0, w0 = pts[k]
            v1, w1 = pts[k + 1]
            if v0 <= v_lat <= v1:
                t = (v_lat - v0) / max(1e-6, v1 - v0)
                return w0 + (w1 - w0) * (t * t * (3.0 - 2.0 * t))
        return 0.008

    def head_depth_front(v_lat: float) -> float:
        pts = [
            (0.00, 0.014), (0.04, 0.064), (0.09, 0.084), (0.20, 0.088),
            (0.34, 0.093), (0.48, 0.095), (0.64, 0.092), (0.78, 0.083),
            (0.92, 0.056), (1.00, 0.014),
        ]
        for k in range(len(pts) - 1):
            v0, d0 = pts[k]
            v1, d1 = pts[k + 1]
            if v0 <= v_lat <= v1:
                t = (v_lat - v0) / max(1e-6, v1 - v0)
                return d0 + (d1 - d0) * (t * t * (3.0 - 2.0 * t))
        return 0.014

    def eval_local_head(v_lat: float, theta: float) -> Tuple[float, float, float]:
        ca, sa = math.cos(theta), math.sin(theta)
        aca = abs(ca)

        if 0.08 <= v_lat <= 0.72 and sa >= -0.1:
            sq_factor = 0.78 + 0.22 * (1.0 - smoothstep(0.10, 0.35, v_lat) * (1.0 - smoothstep(0.50, 0.72, v_lat)))
            cx_shape = math.copysign(max(0.0, aca) ** sq_factor, ca)
            cz_shape = math.copysign(max(0.0, abs(sa)) ** 0.88, sa)
        else:
            cx_shape, cz_shape = ca, sa

        y_norm = -1.0 + 2.0 * v_lat
        hy = 0.106 * math.sin(y_norm * math.pi * 0.465)

        hx = head_half_width(v_lat) * cx_shape
        d_front = head_depth_front(v_lat)
        d_back = 0.096 * math.cos(y_norm * math.pi * 0.46)
        hz = (d_front if sa >= 0.0 else d_back) * cz_shape

        if sa < -0.15 and v_lat < 0.32:
            hz *= (1.0 - 0.18 * ((0.32 - v_lat) / 0.32))

        if sa > 0.35:
            # Square commanding chin + beard mass
            chin_w = math.exp(-((aca / 0.30) ** 2)) * math.exp(-(((v_lat - 0.10) / 0.06) ** 2))
            hz += 0.009 * chin_w
            gonion_w = math.exp(-(((aca - 0.76) / 0.18) ** 2)) * math.exp(-(((v_lat - 0.23) / 0.07) ** 2))
            hx += math.copysign(0.004 * gonion_w, ca)
            cheek_w = math.exp(-(((aca - 0.48) / 0.20) ** 2)) * math.exp(-(((v_lat - 0.39) / 0.07) ** 2))
            hz += 0.0045 * cheek_w
            eye_v = math.exp(-(((aca - 0.32) / 0.16) ** 2)) * math.exp(-(((v_lat - 0.475) / 0.056) ** 2))
            hz -= 0.005 * eye_v
            brow_w = math.exp(-((aca / 0.54) ** 2)) * math.exp(-(((v_lat - 0.535) / 0.042) ** 2))
            hz += 0.0048 * brow_w
            if 0.29 <= v_lat <= 0.535:
                nose_lat = math.exp(-((aca / 0.125) ** 2))
                nose_prof = smoothstep(0.535, 0.365, v_lat) ** 0.88 if v_lat >= 0.365 else 0.32 + 0.68 * smoothstep(0.29, 0.365, v_lat)
                hz += 0.015 * nose_lat * nose_prof
            lip_w = math.exp(-((aca / 0.22) ** 2)) * math.exp(-(((v_lat - 0.242) / 0.044) ** 2))
            hz += 0.0055 * lip_w
        return (hx, hy, hz)

    # Symmetrical Head Skin Mesh (Submesh 0)
    lat_n, lon_n = (26, 36) if is_main else (16, 24)
    head_rings, head_uvs = [], []
    for i in range(lat_n + 1):
        v_lat = i / float(lat_n)
        ring, uv_row = [], []
        for j in range(lon_n):
            theta = 2.0 * math.pi * (j / float(lon_n))
            ca, sa = math.cos(theta), math.sin(theta)
            ring.append(xform(eval_local_head(v_lat, theta)))
            if sa >= 0.0:
                u = 0.75 + 0.21 * ca
            elif ca >= 0.0:
                u = 0.96 + 0.03 * (1.0 - ca)
            else:
                u = 0.54 - 0.03 * (1.0 + ca)
            uv_row.append((u, 0.08 + 0.84 * v_lat))
        head_rings.append(ring)
        head_uvs.append(uv_row)
    mb.add_tube(0, head_rings, head_uvs, wf, closed_loop=True, cap_start=True, cap_end=True, mirror_symmetry=True)

    # Symmetrical Dark Hair Cap framing crown & back (Submesh 1)
    h_rings, h_uvs = [], []
    h_lat_n, h_lon_n = 10, (24 if is_main else 16)
    for i in range(h_lat_n + 1):
        t_h = i / float(h_lat_n)
        ring, uv_row = [], []
        for j in range(h_lon_n):
            theta = 2.0 * math.pi * (j / float(h_lon_n))
            sa = math.sin(theta)
            v_start = 0.60 + 0.14 * (sa ** 0.85) if sa >= 0 else 0.60 - 0.34 * ((-sa) ** 0.78)
            v_lat = v_start + (0.985 - v_start) * t_h
            lp = np.array(eval_local_head(v_lat, theta))
            n_out = lp / max(1e-6, np.linalg.norm(lp))
            hp = lp + n_out * (0.010 * math.sin(min(1.0, t_h * 1.4) * math.pi * 0.5))
            ring.append(xform((float(hp[0]), float(hp[1]), float(hp[2]))))
            uv_row.append((j / float(h_lon_n), t_h))
        h_rings.append(ring)
        h_uvs.append(uv_row)
    mb.add_tube(1, h_rings, h_uvs, wf, closed_loop=True, cap_start=False, cap_end=True, mirror_symmetry=True)

    # Symmetrical 3D Handlebar Mustache & Long Dense Layered Beard (Submesh 1: Hair)
    for sign in (-1.0, 1.0):
        # Bold handlebar mustache curving clearly above the roaring fanged mouth
        m_pts = [
            xform((sign * 0.008, -0.056, 0.097)),
            xform((sign * 0.032, -0.059, 0.093)),
            xform((sign * 0.058, -0.062, 0.079)),
            xform((sign * 0.076, -0.052, 0.064)),
        ]
        m_r = [(0.0085, 0.0075), (0.0105, 0.0085), (0.0090, 0.0075), (0.0045, 0.0045)]
        mb.add_swept_tube(1, m_pts, m_r, (0.08, 0.08, 0.92, 0.92), wf, n_seg=7, cap_start=True, cap_end=True)

        # Cheek-to-jaw sideburn wrap framing the lower face & jawline
        jaw_pts = [
            xform((sign * 0.077, -0.015, 0.026)),
            xform((sign * 0.073, -0.050, 0.048)),
            xform((sign * 0.058, -0.079, 0.068)),
            xform((sign * 0.032, -0.096, 0.084)),
            xform((sign * 0.004, -0.100, 0.088)),
        ]
        jaw_r = [(0.013, 0.014), (0.018, 0.018), (0.022, 0.020), (0.024, 0.022), (0.022, 0.020)]
        mb.add_swept_tube(1, jaw_pts, jaw_r, (0.05, 0.05, 0.95, 0.95), wf, n_seg=8, cap_start=True, cap_end=True)

    # Long Dense Layered Beard Cascade (extra chest-length on central face; full dense warrior beard on side faces)
    b_len = 1.0 if is_main else 0.54
    center_pts = [
        xform((0.0, -0.088, 0.084)),
        xform((0.0, -0.096 - 0.038 * b_len, 0.095)),
        xform((0.0, -0.102 - 0.088 * b_len, 0.097)),
        xform((0.0, -0.106 - 0.139 * b_len, 0.089)),
    ]
    center_r = [
        (0.050, 0.030),
        (0.056, 0.036),
        (0.048, 0.030) if is_main else (0.042, 0.026),
        (0.028, 0.018) if is_main else (0.022, 0.015),
    ]
    mb.add_swept_tube(1, center_pts, center_r, (0.05, 0.05, 0.95, 0.95), wf, n_seg=12, cap_start=True, cap_end=True)

    # Under-chin dense beard volume fill so side & low angles look completely solid
    mb.add_ellipsoid(
        1, xform((0.0, -0.102, 0.056)),
        (0.056 * scale, 0.028 * scale, 0.048 * scale),
        (0.05, 0.05, 0.95, 0.95), wf, lat_segs=6, lon_segs=10,
    )

    # Flanking inner & outer layered beard locks for thick, sculptural hair mass
    for sign in (-1.0, 1.0):
        inner_pts = [
            xform((sign * 0.032, -0.084, 0.075)),
            xform((sign * 0.036, -0.092 - 0.042 * b_len, 0.086)),
            xform((sign * 0.030, -0.098 - 0.088 * b_len, 0.086)),
            xform((sign * 0.020, -0.102 - 0.126 * b_len, 0.078)),
        ]
        inner_r = [(0.026, 0.022), (0.028, 0.024), (0.024, 0.020), (0.014, 0.012)]
        mb.add_swept_tube(1, inner_pts, inner_r, (0.08, 0.05, 0.92, 0.95), wf, n_seg=8, cap_start=True, cap_end=True)

        outer_pts = [
            xform((sign * 0.056, -0.074, 0.056)),
            xform((sign * 0.054, -0.084 - 0.036 * b_len, 0.068)),
            xform((sign * 0.044, -0.092 - 0.074 * b_len, 0.072)),
            xform((sign * 0.032, -0.096 - 0.106 * b_len, 0.068)),
        ]
        outer_r = [(0.022, 0.020), (0.024, 0.022), (0.020, 0.018), (0.012, 0.010)]
        mb.add_swept_tube(1, outer_pts, outer_r, (0.08, 0.05, 0.92, 0.95), wf, n_seg=8, cap_start=True, cap_end=True)

    # Tiered Golden Lanka Mukut Crown (Submesh 4: GoldArmor) resting tightly on head
    crown_rings, crown_uvs = [], []
    crown_levels = [
        (0.068, 0.090, 0.088),
        (0.096, 0.094, 0.092),
        (0.125, 0.082, 0.080),
        (0.158, 0.066, 0.064),
        (0.195, 0.044, 0.044),
        (0.228, 0.018, 0.018),
        (0.258, 0.003, 0.003),
    ]
    c_seg = 16 if is_main else 12
    for lv_i, (cy_l, rx_c, rz_c) in enumerate(crown_levels):
        ring, uv_row = [], []
        for j in range(c_seg):
            ang = 2.0 * math.pi * (j / float(c_seg))
            # Front crown crest taller/ornate
            crest = 0.015 * max(0.0, math.sin(ang)) if lv_i in (1, 2) else 0.0
            ring.append(xform((math.cos(ang) * rx_c, cy_l + crest, math.sin(ang) * rz_c)))
            uv_row.append((0.05 + 0.40 * (j / float(c_seg)), 0.05 + 0.90 * (lv_i / 6.0)))
        crown_rings.append(ring)
        crown_uvs.append(uv_row)
    mb.add_tube(4, crown_rings, crown_uvs, wf, closed_loop=True, cap_start=True, cap_end=True, mirror_symmetry=True)

    # Ruby Jewel Crest on front of crown + Ear Kundalas (Submesh 4)
    if is_main:
        mb.add_ellipsoid(4, xform((0.0, 0.118, 0.090)), (0.016 * scale, 0.024 * scale, 0.010 * scale),
                         (0.55, 0.2, 0.95, 0.8), wf, lat_segs=5, lon_segs=6)
        for sign in (-1, 1):
            mb.add_ellipsoid(4, xform((sign * 0.094, -0.020, 0.0)), (0.013 * scale, 0.025 * scale, 0.013 * scale),
                             (0.05, 0.1, 0.45, 0.9), wf, lat_segs=5, lon_segs=6)


def build_ravana_mesh(bones: List[Dict]) -> MeshBuilder:
    # Submeshes: 0=Skin, 1=Hair, 2=Dhoti(Purple+CrimsonSash), 3=Cape(CrimsonPurple), 4=GoldArmor
    mb = MeshBuilder("Ravana_Mesh", ["Ravana_Skin", "Ravana_Hair", "Ravana_Dhoti", "Ravana_Cape", "Ravana_GoldArmor"])
    b_idx = {b["name"]: i for i, b in enumerate(bones)}

    def w_torso(p, *_):
        y = p[1]
        if y < 1.12:
            return [(b_idx["Hips"], 0.85), (b_idx["Spine"], 0.15)]
        if y < 1.32:
            return [(b_idx["Spine"], 0.70), (b_idx["Chest"], 0.30)]
        if y < 1.54:
            return [(b_idx["Chest"], 0.65), (b_idx["UpperChest"], 0.35)]
        if y < 1.72:
            return [(b_idx["UpperChest"], 0.80), (b_idx["Neck"], 0.20)]
        return [(b_idx["Neck"], 0.70), (b_idx["Head"], 0.30)]

    def w_arm(side: str):
        s_b, ua_b, la_b, h_b = b_idx[f"{side}Shoulder"], b_idx[f"{side}UpperArm"], b_idx[f"{side}LowerArm"], b_idx[f"{side}Hand"]
        def wf(p, *_):
            ax = abs(p[0])
            if ax < 0.18: return [(b_idx["UpperChest"], 0.5), (s_b, 0.5)]
            if ax < 0.34: return [(ua_b, 0.85), (s_b, 0.15)]
            if ax < 0.54: return [(ua_b, 0.6), (la_b, 0.4)]
            if ax < 0.78: return [(la_b, 0.85), (h_b, 0.15)]
            return [(h_b, 1.0)]
        return wf

    def w_leg(side: str):
        ul, ll, ft = b_idx[f"{side}UpperLeg"], b_idx[f"{side}LowerLeg"], b_idx[f"{side}Foot"]
        def wf(p, *_):
            y = p[1]
            if y > 0.94: return [(b_idx["Hips"], 0.45), (ul, 0.55)]
            if y > 0.56: return [(ul, 0.88), (ll, 0.12)]
            if y > 0.14: return [(ll, 0.88), (ft, 0.12)]
            return [(ft, 1.0)]
        return wf

    w_head = lambda *_: [(b_idx["Head"], 1.0)]

    # --- 1. BROAD MUSCULAR TORSO & NECK (Submesh 0: Skin) ---
    torso_levels = [
        (1.04, 0.172, 0.125, 0.125, 0.0),
        (1.16, 0.165, 0.118, 0.118, 0.004),
        (1.30, 0.182, 0.132, 0.126, 0.008),
        (1.44, 0.218, 0.156, 0.140, 0.012),
        (1.56, 0.242, 0.162, 0.142, 0.010),
        (1.64, 0.195, 0.130, 0.122, 0.005),
        (1.70, 0.088, 0.086, 0.086, 0.0),
        (1.80, 0.072, 0.074, 0.074, 0.004),
    ]
    n_tseg = 24
    t_rings, t_uvs = [], []
    for li, (y, rx, rzf, rzb, zs) in enumerate(torso_levels):
        ring, uv_row = [], []
        for s in range(n_tseg):
            ang = 2.0 * math.pi * (s / float(n_tseg))
            ca, sa = math.cos(ang), math.sin(ang)
            aca = abs(ca)
            rz = rzf if sa >= 0 else rzb
            chest = 0.018 if (1.42 <= y <= 1.58 and sa > 0.35 and aca > 0.15) else 0.0
            abs_b = 0.009 * (1.0 - abs(aca - 0.22) * 3.0) if (1.14 <= y <= 1.38 and sa > 0.55 and aca < 0.48) else 0.0
            ring.append((rx * ca, y, zs + (rz + chest + abs_b) * sa))
            uv_row.append((0.06 + 0.38 * (s / float(n_tseg)), 0.08 + 0.84 * (li / 7.0)))
        t_rings.append(ring)
        t_uvs.append(uv_row)
    mb.add_tube(0, t_rings, t_uvs, w_torso, closed_loop=True, cap_start=True, cap_end=True, mirror_symmetry=True)

    # --- 2. 10 SYMMETRICAL CROWNED HEADS (1 Central + 8 Side Arc + 1 Rear) ---
    build_sculpted_head_and_crown(mb, MAIN_HEAD_POS, 0.0, 1.08, b_idx["Head"], is_main=True)
    for aux_name, rel_off, yaw_deg, sc in AUX_HEAD_SPECS:
        wc = (MAIN_HEAD_POS[0] + rel_off[0], MAIN_HEAD_POS[1] + rel_off[1], MAIN_HEAD_POS[2] + rel_off[2])
        build_sculpted_head_and_crown(mb, wc, yaw_deg, sc, b_idx[aux_name], is_main=False)

    # --- 3. MUSCULAR ARMS & HANDS + GOLDEN GAUNTLETS & PAULDRONS ---
    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        arm_wf = w_arm(side)
        arm_pts = [
            (sign * 0.16, 1.56, 0.00), (sign * 0.25, 1.56, 0.00),
            (sign * 0.38, 1.56, 0.00), (sign * 0.53, 1.56, -0.005),
            (sign * 0.67, 1.56, 0.00), (sign * 0.80, 1.56, 0.00),
            (sign * 0.86, 1.56, 0.005), (sign * 0.92, 1.56, 0.008),
        ]
        arm_r = [
            (0.072, 0.074), (0.074, 0.076), (0.064, 0.066), (0.052, 0.054),
            (0.055, 0.055), (0.038, 0.040), (0.025, 0.046), (0.017, 0.036),
        ]
        mb.add_swept_tube(0, arm_pts, arm_r, (0.08, 0.15, 0.40, 0.85), arm_wf, n_seg=12, cap_start=True, cap_end=True)

        # Heavy Golden Shoulder Pauldron + Armlet + Ornate Gauntlet (Submesh 4: GoldArmor)
        s_b, ua_b, la_b = b_idx[f"{side}Shoulder"], b_idx[f"{side}UpperArm"], b_idx[f"{side}LowerArm"]
        mb.add_ellipsoid(4, (sign * 0.245, 1.615, 0.0), (0.088, 0.068, 0.088),
                         (0.05, 0.1, 0.45, 0.9), lambda *_: [(s_b, 0.7), (ua_b, 0.3)], lat_segs=8, lon_segs=10)
        mb.add_swept_tube(4, [(sign * 0.37, 1.56, 0.0), (sign * 0.42, 1.56, 0.0)], [(0.070, 0.070), (0.070, 0.070)],
                          (0.05, 0.1, 0.45, 0.9), lambda *_: [(ua_b, 1.0)], n_seg=10)
        mb.add_swept_tube(4, [(sign * 0.68, 1.56, 0.0), (sign * 0.80, 1.56, 0.0)], [(0.054, 0.054), (0.044, 0.044)],
                          (0.05, 0.1, 0.45, 0.9), lambda *_: [(la_b, 1.0)], n_seg=10)

        # Fingers (Right hand curled cleanly around Chandrahas hilt; Left hand open)
        hand_b, th_b, in_b = b_idx[f"{side}Hand"], b_idx[f"{side}Thumb1"], b_idx[f"{side}Index1"]
        if side == "Right":
            mb.add_swept_tube(0, [(0.85, 1.55, 0.034), (0.886, 1.540, 0.046), (0.912, 1.522, 0.042)],
                              [(0.015, 0.015), (0.013, 0.013), (0.010, 0.010)], (0.1, 0.2, 0.3, 0.5),
                              lambda *_: [(th_b, 0.8), (hand_b, 0.2)], n_seg=6)
            for fi, z_off in enumerate([0.028, 0.009, -0.010, -0.028]):
                mb.add_swept_tube(0, [(0.92, 1.558, z_off), (0.924, 1.522, z_off), (0.892, 1.498, z_off), (0.866, 1.510, z_off)],
                                  [(0.012, 0.012), (0.010, 0.010), (0.009, 0.009), (0.008, 0.008)], (0.1, 0.2, 0.3, 0.5),
                                  lambda *_: [(in_b, 0.75), (hand_b, 0.25)], n_seg=6)
        else:
            mb.add_swept_tube(0, [(sign * 0.85, 1.55, 0.034), (sign * 0.89, 1.54, 0.056), (sign * 0.92, 1.535, 0.070)],
                              [(0.015, 0.015), (0.013, 0.013), (0.010, 0.010)], (0.1, 0.2, 0.3, 0.5),
                              lambda *_: [(th_b, 0.8), (hand_b, 0.2)], n_seg=6)
            for fi, z_off in enumerate([0.028, 0.009, -0.010, -0.028]):
                flen = 0.068 if fi in (1, 2) else 0.058
                mb.add_swept_tube(0, [(sign * 0.92, 1.56, z_off), (sign * (0.92 + flen * 0.55), 1.558, z_off), (sign * (0.92 + flen), 1.550, z_off)],
                                  [(0.012, 0.012), (0.010, 0.010), (0.008, 0.008)], (0.1, 0.2, 0.3, 0.5),
                                  lambda *_: [(in_b, 0.75), (hand_b, 0.25)], n_seg=6)

    # --- 4. ROYAL PURPLE DHOTI + CRIMSON PATKA + SKULL GOLD BELT (Submesh 2 & 4) ---
    d_levels = [
        (1.09, 0.195, 0.145),
        (0.94, 0.228, 0.168),
        (0.76, 0.242, 0.175),
        (0.56, 0.258, 0.185),
    ]
    d_rings, d_uvs = [], []
    for li, (y, rx, rz) in enumerate(d_levels):
        ring, uv_row = [], []
        for s in range(24):
            ang = 2.0 * math.pi * (s / 24.0)
            ring.append((math.cos(ang) * rx, y, math.sin(ang) * rz))
            uv_row.append((0.05 + 0.52 * (s / 24.0), 0.10 + 0.80 * (li / 3.0)))
        d_rings.append(ring)
        d_uvs.append(uv_row)
    mb.add_tube(2, d_rings, d_uvs, w_torso, closed_loop=True, cap_start=True, cap_end=False, mirror_symmetry=True)

    # Crimson-Gold Royal Waist Sash & Front Embroidered Patka Panel (Submesh 2, right side x>=640)
    mb.add_box(2, (0.0, 0.82, 0.175), (0.14, 0.54, 0.03), (0.66, 0.05, 0.96, 0.95), w_torso)
    mb.add_box(4, (0.0, 1.07, 0.0), (0.41, 0.075, 0.31), (0.05, 0.1, 0.45, 0.9), lambda *_: [(b_idx["Hips"], 1.0)])
    # Iconic Central Golden Skull Belt Buckle!
    mb.add_ellipsoid(4, (0.0, 1.07, 0.165), (0.062, 0.068, 0.025), (0.55, 0.1, 0.95, 0.9), lambda *_: [(b_idx["Hips"], 1.0)], lat_segs=8, lon_segs=10)

    # --- 5. MUSCULAR LOWER LEGS, GOLDEN SHIN GREAVES & FEET ---
    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        leg_wf = w_leg(side)
        cx = sign * 0.125
        leg_pts = [(cx, 0.96, 0), (cx, 0.62, 0), (cx, 0.38, -0.005), (cx, 0.16, 0), (cx, 0.05, 0.02)]
        leg_r = [(0.095, 0.098), (0.070, 0.072), (0.064, 0.066), (0.044, 0.046), (0.042, 0.060)]
        mb.add_swept_tube(0, leg_pts, leg_r, (0.08, 0.15, 0.40, 0.85), leg_wf, n_seg=10)

        # Purple pleated dhoti leg trouser down to knee + Golden Shin Armor Greaves below knee
        mb.add_swept_tube(2, [(cx, 0.94, 0), (cx, 0.54, 0)], [(0.118, 0.118), (0.092, 0.092)],
                          (0.05, 0.10, 0.56, 0.90), lambda *_: [(b_idx[f"{side}UpperLeg"], 1.0)], n_seg=12)
        mb.add_swept_tube(4, [(cx, 0.52, 0.005), (cx, 0.14, 0.005)], [(0.076, 0.076), (0.052, 0.052)],
                          (0.05, 0.10, 0.45, 0.90), lambda *_: [(b_idx[f"{side}LowerLeg"], 1.0)], n_seg=10)
        mb.add_box(4, (cx, 0.025, 0.065), (0.096, 0.045, 0.22), (0.05, 0.1, 0.45, 0.9), lambda *_: [(b_idx[f"{side}Foot"], 1.0)])

    # --- 6. HEAVY ROYAL LANKA GOLD CHEST NECKLACES (Submesh 4) ---
    for ny, nz, rx_n, rz_n in [(1.66, 0.02, 0.125, 0.132), (1.56, 0.05, 0.168, 0.172), (1.44, 0.065, 0.182, 0.182)]:
        pts = [(math.cos(a) * rx_n, ny - max(0.0, math.sin(a)) * 0.09, nz + math.sin(a) * rz_n)
               for a in [2.0 * math.pi * k / 16.0 for k in range(17)]]
        mb.add_swept_tube(4, pts, [(0.018, 0.018)] * len(pts), (0.05, 0.1, 0.45, 0.9),
                          lambda *_: [(b_idx["Chest"], 0.6), (b_idx["UpperChest"], 0.4)], n_seg=6)

    # --- 7. FLOWING CRIMSON-PURPLE BACK CAPE (Submesh 3) ---
    def w_cape(p, *_):
        y = p[1]
        if y > 1.38: return [(b_idx["CapeUpper"], 0.8), (b_idx["UpperChest"], 0.2)]
        if y > 0.88: return [(b_idx["CapeMid"], 0.75), (b_idx["CapeUpper"], 0.25)]
        return [(b_idx["CapeLower"], 0.85), (b_idx["CapeMid"], 0.15)]

    c_levels = [(1.66, 0.26, -0.155), (1.28, 0.34, -0.195), (0.82, 0.44, -0.245), (0.34, 0.56, -0.295)]
    for li in range(len(c_levels) - 1):
        y0, hw0, z0 = c_levels[li]
        y1, hw1, z1 = c_levels[li + 1]
        v0, v1 = li / 3.0, (li + 1) / 3.0
        for s in range(6):
            u0, u1 = s / 6.0, (s + 1) / 6.0
            x00, x01 = -hw0 + 2 * hw0 * u0, -hw0 + 2 * hw0 * u1
            x10, x11 = -hw1 + 2 * hw1 * u0, -hw1 + 2 * hw1 * u1
            p00, p01 = (x00, y0, z0), (x01, y0, z0)
            p10, p11 = (x10, y1, z1), (x11, y1, z1)
            i0 = mb.add_vertex(p00, (u0, 1.0 - v0), w_cape(p00))
            i1 = mb.add_vertex(p10, (u0, 1.0 - v1), w_cape(p10))
            i2 = mb.add_vertex(p11, (u1, 1.0 - v1), w_cape(p11))
            i3 = mb.add_vertex(p01, (u1, 1.0 - v0), w_cape(p01))
            mb.add_quad(3, i0, i1, i2, i3)
            mb.add_quad(3, i0, i3, i2, i1)

    mb.compute_normals()
    return mb


def build_chandrahas_sword_mesh() -> MeshBuilder:
    """Gleaming Chandrahas Curved Steel Sword with ornate Lanka Gold crossguard & pommel."""
    mb = MeshBuilder("Ravana_ChandrahasSword", ["Chandrahas_Mat"])
    w_root = lambda *_: [(0, 1.0)]

    # Gold Hilt Grip + Pommel (centered around y = 0 so SwordHandSocket sits in the grip)
    mb.add_swept_tube(0, [(0, -0.070, 0), (0, 0.070, 0)], [(0.018, 0.018), (0.020, 0.020)], (0.55, 0.1, 0.95, 0.9), w_root, n_seg=8, cap_start=True)
    mb.add_ellipsoid(0, (0, -0.085, 0), (0.032, 0.028, 0.032), (0.55, 0.1, 0.95, 0.9), w_root, lat_segs=6, lon_segs=8)
    mb.add_box(0, (0, 0.090, 0), (0.18, 0.034, 0.045), (0.55, 0.1, 0.95, 0.9), w_root)

    # Curved Chandrahas Steel Blade (left half: u < 0.45)
    blade_pts = [(0, 0.110, 0), (0.012, 0.410, 0), (0.045, 0.730, 0), (0.095, 1.010, 0)]
    blade_r = [(0.034, 0.010), (0.038, 0.009), (0.042, 0.008), (0.006, 0.004)]
    mb.add_swept_tube(0, blade_pts, blade_r, (0.05, 0.05, 0.45, 0.95), w_root, n_seg=6, cap_end=True)

    mb.compute_normals()
    return mb


def sample_track(kfs: List[Tuple[float, Tuple[float, float, float]]], u: float) -> Tuple[float, float, float]:
    if u <= kfs[0][0]:
        return kfs[0][1]
    if u >= kfs[-1][0]:
        return kfs[-1][1]
    for i in range(len(kfs) - 1):
        t0, v0 = kfs[i]
        t1, v1 = kfs[i + 1]
        if t0 <= u <= t1:
            a = smoothstep(t0, t1, u)
            return tuple(v0[c] + (v1[c] - v0[c]) * a for c in range(3))
    return kfs[-1][1]


def build_ravana_animations(bones: List[Dict]) -> List[Dict]:
    bone_by_name = {b["name"]: b for b in bones}
    bone_names = [b["name"] for b in bones]

    def bone_path(bname: str) -> str:
        chain = []
        cur = bone_by_name[bname]
        while cur is not None:
            chain.append(cur["name"])
            cur = bones[cur["parent"]] if cur["parent"] >= 0 else None
        chain.reverse()
        return "/".join(chain)

    paths = {b: bone_path(b) for b in bone_names}

    def head_state_tracks(scale_val: float, pos_alpha: float) -> Tuple[Dict, Dict]:
        """Compute local pos & scale overrides for all 9 auxiliary heads (0=Single face, 1=All 10 faces)."""
        pos_o, scl_o = {}, {}
        s = max(0.001, scale_val)
        for aux_name, rel_off, _, _ in AUX_HEAD_SPECS:
            pos_o[aux_name] = (rel_off[0] * pos_alpha, rel_off[1] * pos_alpha, rel_off[2] * pos_alpha)
            scl_o[aux_name] = (s, s, s)
        return pos_o, scl_o

    def make_clip(name: str, duration: float, loop: bool, fps: int, pose_fn) -> Dict:
        n_frames = max(2, int(round(duration * fps)) + 1)
        times = [i * duration / (n_frames - 1) for i in range(n_frames)]
        rot_tracks: Dict[str, List] = {paths[b]: [] for b in bone_names}
        pos_tracks: Dict[str, List] = {paths[b]: [] for b in bone_names}
        scl_tracks: Dict[str, List] = {paths[b]: [] for b in bone_names}

        for t in times:
            u = t / duration
            rot_ovr, pos_ovr, scl_ovr = pose_fn(u)
            for b in bones:
                bn = b["name"]
                p = paths[bn]
                base_q = tuple(b["localRot"])
                q = quat_mul(base_q, quat_from_euler_xyz(*rot_ovr[bn])) if bn in rot_ovr else base_q
                rot_tracks[p].append(q)

                if bn in pos_ovr:
                    if bn.startswith("Head_"):
                        pos_tracks[p].append(pos_ovr[bn])
                    else:
                        lp = b["localPos"]
                        dp = pos_ovr[bn]
                        pos_tracks[p].append((lp[0] + dp[0], lp[1] + dp[1], lp[2] + dp[2]))
                else:
                    pos_tracks[p].append(tuple(b["localPos"]))

                scl_tracks[p].append(scl_ovr.get(bn, (1.0, 1.0, 1.0)))

        return {
            "name": name, "duration": duration, "loop": loop, "times": times,
            "rotTracks": rot_tracks, "posTracks": pos_tracks, "scaleTracks": scl_tracks,
        }

    def relaxed_arms(bob_s: float = 0.0) -> Dict:
        return {
            "LeftUpperArm": (6.0, 8.0, 62.0 + bob_s * 2.0),
            "LeftLowerArm": (0.0, 22.0, 12.0),
            "RightUpperArm": (6.0, -8.0, -60.0 - bob_s * 2.0),
            "RightLowerArm": (0.0, -28.0, -14.0),
            "RightHand": (0.0, 20.0, 0.0),
        }

    def pose_idle(head_alpha: float):
        def fn(u: float):
            s = math.sin(u * 2.0 * math.pi)
            rot = {"Chest": (2.0 + s * 1.5, 0, 0), "CapeUpper": (8 + s * 2, 0, 0), "CapeMid": (5 - s * 2, 0, 0)}
            rot.update(relaxed_arms(s))
            pos_h, scl_h = head_state_tracks(head_alpha, head_alpha)
            pos_h["Hips"] = (0, s * 0.014, 0)
            return rot, pos_h, scl_h
        return fn

    def pose_walk(u: float):
        ph = u * 2.0 * math.pi
        s, c = math.sin(ph), math.cos(ph)
        rot = {
            "Hips": (3, s * 5, -s * 2.5), "Chest": (4, -s * 4, 0),
            "LeftUpperArm": (4 + s * 18, 0, 60), "LeftLowerArm": (0, 22, 8),
            "RightUpperArm": (4 - s * 18, 0, -58), "RightLowerArm": (0, -26, -10),
            "RightHand": (0, 20, 0),
            "LeftUpperLeg": (-s * 26, 0, -2), "LeftLowerLeg": (max(0.0, c) * 42 + 4, 0, 0),
            "RightUpperLeg": (s * 26, 0, 2), "RightLowerLeg": (max(0.0, -c) * 42 + 4, 0, 0),
            "CapeUpper": (16 + abs(s) * 5, 0, 0), "CapeMid": (10 + c * 4, 0, 0),
        }
        pos_h, scl_h = head_state_tracks(0.0, 0.0)
        pos_h["Hips"] = (0, abs(c) * 0.025 - 0.015, 0)
        return rot, pos_h, scl_h

    def pose_run(u: float):
        ph = u * 2.0 * math.pi
        s, c = math.sin(ph), math.cos(ph)
        rot = {
            "Hips": (10, s * 8, -s * 3.5), "Chest": (10, -s * 6, 0),
            "LeftUpperArm": (-4 + s * 28, 0, 56), "LeftLowerArm": (0, 48, 8),
            "RightUpperArm": (-4 - s * 28, 0, -56), "RightLowerArm": (0, -52, -10),
            "LeftUpperLeg": (-s * 44 - 4, 0, -2), "LeftLowerLeg": (max(0.0, c) * 68 + 8, 0, 0),
            "RightUpperLeg": (s * 44 - 4, 0, 2), "RightLowerLeg": (max(0.0, -c) * 68 + 8, 0, 0),
            "CapeUpper": (30 + abs(s) * 8, 0, 0), "CapeMid": (20 + c * 8, 0, 0),
        }
        pos_h, scl_h = head_state_tracks(0.0, 0.0)
        pos_h["Hips"] = (0, -abs(s) * 0.045 + 0.02, 0)
        return rot, pos_h, scl_h

    def pose_attack_sword(u: float):
        ru = sample_track([(0.0, (6, -8, -60)), (0.35, (-18, 45, 22)), (0.65, (32, -55, -28)), (1.0, (6, -8, -60))], u)
        rl = sample_track([(0.0, (0, -28, -14)), (0.35, (0, -55, -18)), (0.65, (0, -14, -8)), (1.0, (0, -28, -14))], u)
        ch = sample_track([(0.0, (2, 0, 0)), (0.35, (-8, -18, 0)), (0.65, (18, 22, 0)), (1.0, (2, 0, 0))], u)
        rot = {"Chest": ch, "RightUpperArm": ru, "RightLowerArm": rl, "LeftUpperArm": (10, 18, 54)}
        pos_h, scl_h = head_state_tracks(1.0, 1.0)
        return rot, pos_h, scl_h

    def pose_attack_magic(u: float):
        lu = sample_track([(0.0, (6, 8, 62)), (0.40, (-8, 65, 16)), (0.75, (-12, 74, 10)), (1.0, (6, 8, 62))], u)
        ll = sample_track([(0.0, (0, 22, 12)), (0.40, (0, 14, 4)), (0.75, (0, 8, 0)), (1.0, (0, 22, 12))], u)
        rot = {"Chest": (4, 14, 0), "LeftUpperArm": lu, "LeftLowerArm": ll, "RightUpperArm": (14, -18, -54)}
        pos_h, scl_h = head_state_tracks(1.0, 1.0)
        return rot, pos_h, scl_h

    def pose_hit(u: float):
        ch = sample_track([(0.0, (0, 0, 0)), (0.30, (-20, 8, 0)), (1.0, (2, 0, 0))], u)
        pos_h, scl_h = head_state_tracks(0.0, 0.0)
        return {"Chest": ch, "LeftUpperArm": (14, -10, 52), "RightUpperArm": (14, 10, -52)}, pos_h, scl_h

    def pose_die(u: float):
        hp = sample_track([(0.0, (0, 0, 0)), (0.45, (0, -0.35, -0.15)), (1.0, (0, -0.92, -0.30))], u)
        h_rot = sample_track([(0.0, (0, 0, 0)), (0.45, (42, 0, 0)), (1.0, (84, 0, 0))], u)
        pos_h, scl_h = head_state_tracks(0.0, 0.0)
        pos_h["Hips"] = hp
        return {"Hips": h_rot, "LeftUpperArm": (10, 0, 48), "RightUpperArm": (10, 0, -48)}, pos_h, scl_h

    def pose_single_to_ten(u: float):
        # 1 face -> 10 faces power eruption!
        head_alpha = smoothstep(0.24, 0.72, u)
        pos_h, scl_h = head_state_tracks(head_alpha, head_alpha)
        pos_h["Hips"] = (0.0, -0.06 * math.sin(min(1.0, u / 0.5) * math.pi), 0.0)
        lu = sample_track([(0.0, (6, 8, 62)), (0.30, (-12, 30, 32)), (0.65, (-16, 48, 8)), (1.0, (6, 8, 62))], u)
        ru = sample_track([(0.0, (6, -8, -60)), (0.30, (-12, -30, -32)), (0.65, (-16, -48, -8)), (1.0, (6, -8, -60))], u)
        ch = sample_track([(0.0, (2, 0, 0)), (0.30, (12, 0, 0)), (0.65, (-14, 0, 0)), (1.0, (2, 0, 0))], u)
        return {"Chest": ch, "LeftUpperArm": lu, "RightUpperArm": ru, "CapeUpper": (16 + head_alpha * 14, 0, 0)}, pos_h, scl_h

    def pose_ten_to_single(u: float):
        # 10 faces -> 1 face smooth inward retraction!
        head_alpha = 1.0 - smoothstep(0.18, 0.76, u)
        pos_h, scl_h = head_state_tracks(head_alpha, head_alpha)
        ch = sample_track([(0.0, (2, 0, 0)), (0.45, (10, 0, 0)), (1.0, (2, 0, 0))], u)
        lu = sample_track([(0.0, (6, 8, 62)), (0.45, (4, 34, 42)), (1.0, (6, 8, 62))], u)
        ru = sample_track([(0.0, (6, -8, -60)), (0.45, (4, -34, -42)), (1.0, (6, -8, -60))], u)
        return {"Chest": ch, "LeftUpperArm": lu, "RightUpperArm": ru, "CapeUpper": (18 * head_alpha + 8, 0, 0)}, pos_h, scl_h

    return [
        make_clip("Ravana_Idle", 2.2, True, 25, pose_idle(0.0)),
        make_clip("Ravana_Idle_TenHeads", 2.2, True, 25, pose_idle(1.0)),
        make_clip("Ravana_Walk", 1.05, True, 30, pose_walk),
        make_clip("Ravana_Run", 0.68, True, 30, pose_run),
        make_clip("Ravana_Attack_Sword", 0.95, False, 30, pose_attack_sword),
        make_clip("Ravana_Attack_Magic", 1.10, False, 30, pose_attack_magic),
        make_clip("Ravana_Hit", 0.50, False, 25, pose_hit),
        make_clip("Ravana_Die", 1.65, False, 25, pose_die),
        make_clip("Ravana_SingleToTen", 1.60, False, 30, pose_single_to_ten),
        make_clip("Ravana_TenToSingle", 1.40, False, 30, pose_ten_to_single),
    ]


def eval_ravana_mats(bones: List[Dict], anim: Dict = None, norm_time: float = 0.0) -> List[np.ndarray]:
    rot_ovr, pos_ovr, scl_ovr = {}, {}, {}
    if anim is not None:
        times = anim["times"]
        target_t = norm_time * anim["duration"]
        idx0 = max(0, min(len(times) - 2, sum(1 for t in times if t <= target_t) - 1))
        idx1 = idx0 + 1
        a = max(0.0, min(1.0, (target_t - times[idx0]) / max(1e-6, times[idx1] - times[idx0])))

        def chain_path(bi: int) -> str:
            ch = []
            while bi >= 0:
                ch.append(bones[bi]["name"])
                bi = bones[bi]["parent"]
            ch.reverse()
            return "/".join(ch)

        for bi, b in enumerate(bones):
            p = chain_path(bi)
            if p in anim["rotTracks"]:
                q0, q1 = anim["rotTracks"][p][idx0], anim["rotTracks"][p][idx1]
                dot = sum(q0[c] * q1[c] for c in range(4))
                if dot < 0: q1 = tuple(-c for c in q1)
                q = tuple((1 - a) * q0[c] + a * q1[c] for c in range(4))
                nrm = math.sqrt(sum(c * c for c in q))
                rot_ovr[bi] = tuple(c / nrm for c in q)
            if p in anim["posTracks"]:
                p0, p1 = anim["posTracks"][p][idx0], anim["posTracks"][p][idx1]
                pos_ovr[bi] = tuple((1 - a) * p0[c] + a * p1[c] for c in range(3))
            if p in anim.get("scaleTracks", {}):
                s0, s1 = anim["scaleTracks"][p][idx0], anim["scaleTracks"][p][idx1]
                scl_ovr[bi] = tuple((1 - a) * s0[c] + a * s1[c] for c in range(3))

    mats = []
    for bi, b in enumerate(bones):
        lp = pos_ovr.get(bi, tuple(b["localPos"]))
        lq = rot_ovr.get(bi, tuple(b["localRot"]))
        ls = scl_ovr.get(bi, (1.0, 1.0, 1.0))
        lm = mat4_from_trs(lp, lq)
        lm[:3, 0] *= ls[0]
        lm[:3, 1] *= ls[1]
        lm[:3, 2] *= ls[2]
        wm = lm if b["parent"] < 0 else (mats[b["parent"]] @ lm)
        mats.append(wm)
    return mats


def skin_pts(mb: MeshBuilder, bones: List[Dict], world_mats: List[np.ndarray]) -> np.ndarray:
    skin_m = [world_mats[i] @ bones[i]["worldMat"].__array__() * 0 + world_mats[i] @ np.linalg.inv(bones[i]["worldMat"])
              for i in range(len(bones))]
    out = np.zeros((len(mb.positions), 3), dtype=np.float64)
    for vi, p in enumerate(mb.positions):
        p4 = np.array([p[0], p[1], p[2], 1.0])
        res = np.zeros(4)
        for bi, w in mb.weights[vi]:
            res += w * (skin_m[bi] @ p4)
        out[vi] = res[:3]
    return out


def _write_mesh(buf: bytearray, mb: MeshBuilder, bones: List[Dict]) -> None:
    _write_str(buf, mb.name)
    buf.extend(struct.pack("<H", len(mb.submesh_names)))
    for s in mb.submesh_names: _write_str(buf, s)
    buf.extend(struct.pack("<I", len(mb.positions)))
    for vi in range(len(mb.positions)):
        p, n, uv, bw = mb.positions[vi], mb.normals[vi], mb.uvs[vi], mb.weights[vi]
        buf.extend(struct.pack("<8fB", p[0], p[1], p[2], n[0], n[1], n[2], uv[0], uv[1], len(bw)))
        for bi, w in bw: buf.extend(struct.pack("<Hf", bi, w))
    for tris in mb.submeshes:
        buf.extend(struct.pack("<I", len(tris)))
        if tris: buf.extend(struct.pack(f"<{len(tris)}I", *tris))
    buf.extend(struct.pack("<H", len(bones)))
    for b in bones:
        _write_str(buf, b["name"])
        buf.extend(struct.pack("<h", b["parent"]))
        buf.extend(struct.pack("<3f", *b["localPos"]))
        buf.extend(struct.pack("<4f", *b["localRot"]))
        buf.extend(struct.pack("<16f", *b["invBindPose"]))


def write_ravana_bytes(out_path: str, char_mb: MeshBuilder, char_bones: List[Dict],
                       sword_mb: MeshBuilder, animations: List[Dict]) -> None:
    buf = bytearray(b"RAVN3D01")
    root_b = [{"name": "Root", "parent": -1, "localPos": [0, 0, 0], "localRot": [0, 0, 0, 1], "invBindPose": [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1]}]
    _write_mesh(buf, char_mb, char_bones)
    _write_mesh(buf, sword_mb, root_b)

    buf.extend(struct.pack("<H", len(animations)))
    for anim in animations:
        _write_str(buf, anim["name"])
        buf.extend(struct.pack("<fB", anim["duration"], 1 if anim["loop"] else 0))
        times = anim["times"]
        buf.extend(struct.pack("<H", len(times)))
        if times: buf.extend(struct.pack(f"<{len(times)}f", *times))

        for key in ("rotTracks", "posTracks", "scaleTracks"):
            tracks = anim[key]
            buf.extend(struct.pack("<H", len(tracks)))
            for p, vals in tracks.items():
                _write_str(buf, p)
                flat = [c for v in vals for c in v]
                buf.extend(struct.pack(f"<{len(flat)}f", *flat))

    with open(out_path, "wb") as f:
        f.write(buf)


def main() -> None:
    os.makedirs(DATA_DIR, exist_ok=True)
    os.makedirs(EXPORT_DIR, exist_ok=True)
    os.makedirs(PREVIEW_DIR, exist_ok=True)

    bones = build_ravana_skeleton()
    ravana_mb = build_ravana_mesh(bones)
    sword_mb = build_chandrahas_sword_mesh()
    animations = build_ravana_animations(bones)

    bytes_path = os.path.join(DATA_DIR, "Ravana3DData.bytes")
    write_ravana_bytes(bytes_path, ravana_mb, bones, sword_mb, animations)
    print(f"Generated Ravana 3D: verts={len(ravana_mb.positions)}, bones={len(bones)}, "
          f"anims={len(animations)} -> {bytes_path} ({os.path.getsize(bytes_path) / 1024:.1f} KB)")

    tex_files = [
        os.path.join(TEX_DIR, "Ravana_Skin.png"),
        os.path.join(TEX_DIR, "Ravana_Hair.png"),
        os.path.join(TEX_DIR, "Ravana_Dhoti.png"),
        os.path.join(TEX_DIR, "Ravana_Cape.png"),
        os.path.join(TEX_DIR, "Ravana_GoldArmor.png"),
    ]
    export_glb(os.path.join(EXPORT_DIR, "Ravana.glb"), ravana_mb, bones, tex_files,
               [0.0, 0.0, 0.05, 0.02, 0.84], [0.55, 0.70, 0.45, 0.60, 0.25], animations=animations)

    cmap = {i: np.array(Image.open(p).convert("RGBA"), dtype=np.uint8) for i, p in enumerate(tex_files)}
    cmap_sw = {0: np.array(Image.open(os.path.join(TEX_DIR, "Ravana_Chandrahas.png")).convert("RGBA"), dtype=np.uint8)}
    anim_map = {a["name"]: a for a in animations}

    def render(fname, anim, u, cam, look, with_sword=True):
        wm = eval_ravana_mats(bones, anim, u)
        pts = skin_pts(ravana_mb, bones, wm)
        batches = [(ravana_mb, pts, cmap)]
        if with_sword:
            sw_m = wm[27]
            sw_p = np.array([[p[0], p[1], p[2], 1.0] for p in sword_mb.positions]) @ sw_m.T
            batches.append((sword_mb, sw_p[:, :3], cmap_sw))
        render_preview(os.path.join(PREVIEW_DIR, fname), batches, cam, look)

    render("ravana_01_single_front.png", anim_map["Ravana_Idle"], 0.2, (0, 1.15, 3.8), (0, 1.05, 0))
    render("ravana_02_ten_front.png", anim_map["Ravana_Idle_TenHeads"], 0.2, (0, 1.15, 3.8), (0, 1.05, 0))
    render("ravana_03_ten_back.png", anim_map["Ravana_Idle_TenHeads"], 0.2, (0, 1.15, -3.8), (0, 1.05, 0))
    render("ravana_04_face_single_closeup.png", anim_map["Ravana_Idle"], 0.2, (0, 1.92, 0.95), (0, 1.92, 0), False)
    render("ravana_05_face_ten_closeup.png", anim_map["Ravana_Idle_TenHeads"], 0.2, (0, 1.92, 1.65), (0, 1.92, 0), False)
    render("ravana_06_single_to_ten_mid.png", anim_map["Ravana_SingleToTen"], 0.55, (0, 1.45, 2.4), (0, 1.50, 0))
    render("ravana_07_attack_magic.png", anim_map["Ravana_Attack_Magic"], 0.65, (2.2, 1.30, 2.5), (0, 1.15, 0))
    print("Rendered Ravana verification previews ->", PREVIEW_DIR)


if __name__ == "__main__":
    main()
