#!/usr/bin/env python3
"""
Procedural 3D Sculpting, Rigging, Skinning, Animation, and Export Pipeline
for Chapter 1 Ayodhya NPCs:
  1. King Dasharatha (Seated on Throne, Royal Red/Cream/Gold, Crown, Silver Beard)
  2. Guru Vashishtha (Cream/White Robes, Long Silver Beard, Blessing Mudra, Staff)
  3. Sage Vishvamitra (Saffron Ascetic Robes, Topknot, Muscular Posture, Tall Staff)

Outputs:
  1. Assets/Art/Characters/Chapter1NPCs/Data/Ch1NPCs3DData.bytes (CH1N3D01)
  2. 3DExports/Chapter1NPCs/*.glb
  3. Tools/previews/ch1_*.png
"""

import math
import os
import struct
import sys
from typing import Dict, List, Tuple
import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from generate_rama_3d import (
    MeshBuilder,
    quat_from_euler_xyz,
    mat4_from_trs,
    eval_skeleton_world_mats,
    skin_mesh_positions,
    render_preview,
    validate_mesh,
    export_glb,
    _write_str,
    _write_mesh_bin,
)


ROOT_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TEX_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Characters", "Chapter1NPCs", "Textures")
DATA_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Characters", "Chapter1NPCs", "Data")
EXPORT_DIR = os.path.join(ROOT_DIR, "3DExports", "Chapter1NPCs")
PREVIEW_DIR = os.path.join(ROOT_DIR, "Tools", "previews")


# ---------------------------------------------------------------------------
# Shared Humanoid Skeleton (25 Bones, Matches Rama/Sita LH Conventions)
# ---------------------------------------------------------------------------

def build_npc_skeleton(height_scale: float = 1.0, shoulder_w: float = 0.21) -> List[Dict]:
    s = height_scale
    raw = [
        ("Hips", None, (0.0, 0.96 * s, 0.0), (0, 0, 0)),
        ("Spine", "Hips", (0.0, 1.11 * s, 0.0), (0, 0, 0)),
        ("Chest", "Spine", (0.0, 1.27 * s, 0.0), (0, 0, 0)),
        ("UpperChest", "Chest", (0.0, 1.43 * s, 0.0), (0, 0, 0)),
        ("Neck", "UpperChest", (0.0, 1.56 * s, 0.0), (0, 0, 0)),
        ("Head", "Neck", (0.0, 1.65 * s, 0.0), (0, 0, 0)),

        # Left Arm (-X)
        ("LeftShoulder", "UpperChest", (-0.07, 1.48 * s, 0.0), (0, 0, 0)),
        ("LeftUpperArm", "LeftShoulder", (-shoulder_w, 1.48 * s, 0.0), (0, 0, 0)),
        ("LeftLowerArm", "LeftUpperArm", (-(shoulder_w + 0.27), 1.48 * s, 0.0), (0, 0, 0)),
        ("LeftHand", "LeftLowerArm", (-(shoulder_w + 0.52), 1.48 * s, 0.0), (0, 0, 0)),
        ("LeftHandSocket", "LeftHand", (-(shoulder_w + 0.57), 1.475 * s, 0.015), (0, 0, 0)),

        # Right Arm (+X)
        ("RightShoulder", "UpperChest", (0.07, 1.48 * s, 0.0), (0, 0, 0)),
        ("RightUpperArm", "RightShoulder", (shoulder_w, 1.48 * s, 0.0), (0, 0, 0)),
        ("RightLowerArm", "RightUpperArm", (shoulder_w + 0.27, 1.48 * s, 0.0), (0, 0, 0)),
        ("RightHand", "RightLowerArm", (shoulder_w + 0.52, 1.48 * s, 0.0), (0, 0, 0)),
        ("RightHandSocket", "RightHand", (shoulder_w + 0.57, 1.475 * s, 0.015), (0, 0, 0)),

        # Left Leg (-X)
        ("LeftUpperLeg", "Hips", (-0.105, 0.92 * s, 0.0), (0, 0, 0)),
        ("LeftLowerLeg", "LeftUpperLeg", (-0.11, 0.50 * s, 0.0), (0, 0, 0)),
        ("LeftFoot", "LeftLowerLeg", (-0.11, 0.08 * s, 0.0), (0, 0, 0)),
        ("LeftToes", "LeftFoot", (-0.11, 0.02 * s, 0.10), (0, 0, 0)),

        # Right Leg (+X)
        ("RightUpperLeg", "Hips", (0.105, 0.92 * s, 0.0), (0, 0, 0)),
        ("RightLowerLeg", "RightUpperLeg", (0.11, 0.50 * s, 0.0), (0, 0, 0)),
        ("RightFoot", "RightLowerLeg", (0.11, 0.08 * s, 0.0), (0, 0, 0)),
        ("RightToes", "RightFoot", (0.11, 0.02 * s, 0.10), (0, 0, 0)),
    ]

    name_to_idx = {r[0]: i for i, r in enumerate(raw)}
    bones = []
    world_mats = []
    for name, parent_name, wpos, erot in raw:
        pidx = name_to_idx[parent_name] if parent_name is not None else -1
        pwpos = raw[pidx][2] if pidx >= 0 else (0.0, 0.0, 0.0)
        lpos = [wpos[0] - pwpos[0], wpos[1] - pwpos[1], wpos[2] - pwpos[2]]
        lrot = list(quat_from_euler_xyz(*erot))
        lm = mat4_from_trs(tuple(lpos), tuple(lrot))
        wm = lm if pidx < 0 else (world_mats[pidx] @ lm)
        world_mats.append(wm)
        inv_bind = [float(v) for v in np.linalg.inv(wm).T.flatten()]
        bones.append({
            "name": name,
            "parent": pidx,
            "localPos": lpos,
            "localRot": lrot,
            "worldPos": [float(wm[0, 3]), float(wm[1, 3]), float(wm[2, 3])],
            "invBindPose": inv_bind,
        })
    return bones


# ---------------------------------------------------------------------------
# Symmetrical Detailed Human Facial Geometry (Non-Oval Sculpted Planes)
# ---------------------------------------------------------------------------

def eval_elder_head_point(v_lat: float, theta: float, head_cy: float, jaw_strength: float = 0.012) -> Tuple[float, float, float]:
    phi = (v_lat - 0.5) * math.pi
    cphi = max(0.02, math.cos(phi))
    sphi = math.sin(phi)
    ca = math.cos(theta)
    sa = math.sin(theta)
    ax = abs(ca)

    rx, ry, rz = 0.090, 0.114, 0.098
    hx = rx * cphi * ca
    hy = head_cy + ry * sphi
    hz = 0.010 + rz * cphi * sa

    # Zygomatic cheekbones + square jaw + flattened chin
    cheek_v = math.exp(-((v_lat - 0.46) ** 2) / 0.005)
    cheek_lat = math.exp(-((ax - 0.62) ** 2) / 0.07) * max(0.0, sa * 0.7 + 0.35)
    if ca != 0:
        hx += math.copysign(0.011 * cheek_v * cheek_lat, ca)
    hz += 0.009 * cheek_v * cheek_lat * max(0.0, sa)

    jaw_v = math.exp(-((v_lat - 0.21) ** 2) / 0.007)
    jaw_lat = math.exp(-((ax - 0.60) ** 2) / 0.09) * max(0.0, sa * 0.5 + 0.55)
    if ca != 0:
        hx += math.copysign(jaw_strength * jaw_v * jaw_lat, ca)
    if v_lat < 0.14:
        hy += 0.009 * (((0.14 - v_lat) / 0.14) ** 1.6)

    if sa > 0.0:
        # Brow ridge & orbital eye sockets
        brow_v = math.exp(-((v_lat - 0.565) ** 2) / 0.0022)
        hz += 0.013 * brow_v * math.exp(-((ax) ** 2) / 0.42) * sa
        sock_v = math.exp(-((v_lat - 0.50) ** 2) / 0.0016)
        hz -= 0.010 * sock_v * math.exp(-((ax - 0.33) ** 2) / 0.028) * sa
        # Integrated noble nose bridge & tip
        nose_v = math.exp(-((v_lat - 0.425) ** 2) / 0.011)
        hz += 0.016 * nose_v * math.exp(-((ax) ** 2) / 0.016) * sa
        tip_v = math.exp(-((v_lat - 0.36) ** 2) / 0.0018)
        hz += 0.018 * tip_v * math.exp(-((ax) ** 2) / 0.020) * sa
        # Upper/lower mouth & chin boss
        lip_v = math.exp(-((v_lat - 0.26) ** 2) / 0.003)
        hz += 0.009 * lip_v * math.exp(-((ax) ** 2) / 0.12) * sa
        chin_v = math.exp(-((v_lat - 0.15) ** 2) / 0.0028)
        hz += 0.012 * chin_v * math.exp(-((ax) ** 2) / 0.10) * sa

    return (hx, hy, hz)


# ---------------------------------------------------------------------------
# Shared Character Builder Helpers
# ---------------------------------------------------------------------------

def _build_shared_body(
    mb: MeshBuilder,
    bones: List[Dict],
    height_scale: float,
    shoulder_w: float,
    muscular: bool,
    upper_clothed: bool,
    skirt_dhoti: bool,
) -> None:
    bidx = {b["name"]: i for i, b in enumerate(bones)}
    s = height_scale
    head_cy = 1.75 * s

    def bw_single(name: str):
        i = bidx[name]
        return lambda _p, *_: [(i, 1.0)]

    def bw_torso(pos, *_):
        y = pos[1]
        anchors = [
            (0.92 * s, bidx["Hips"]),
            (1.11 * s, bidx["Spine"]),
            (1.27 * s, bidx["Chest"]),
            (1.43 * s, bidx["UpperChest"]),
            (1.56 * s, bidx["Neck"]),
        ]
        if y <= anchors[0][0]:
            return [(anchors[0][1], 1.0)]
        if y >= anchors[-1][0]:
            return [(anchors[-1][1], 1.0)]
        for k in range(len(anchors) - 1):
            y0, i0 = anchors[k]
            y1, i1 = anchors[k + 1]
            if y0 <= y <= y1:
                t = (y - y0) / (y1 - y0)
                return [(i0, 1.0 - t), (i1, t)]
        return [(bidx["Hips"], 1.0)]

    def bw_head(pos, *_):
        if pos[1] >= 1.63 * s:
            return [(bidx["Head"], 1.0)]
        t = max(0.0, min(1.0, (pos[1] - 1.56 * s) / (0.07 * s)))
        return [(bidx["Neck"], 1.0 - t), (bidx["Head"], t)]

    # 1. Torso (Submesh 2 Robes if upper_clothed else Submesh 0 Skin)
    torso_sm = 2 if upper_clothed else 0
    bulk = 1.10 if muscular else 1.02
    torso_profiles = [
        (0.92 * s, 0.168 * bulk, 0.122 * bulk, 0.002),
        (1.06 * s, 0.162 * bulk, 0.118 * bulk, 0.008),
        (1.22 * s, 0.188 * bulk, 0.136 * bulk, 0.015),
        (1.38 * s, 0.218 * bulk, 0.148 * bulk, 0.020),
        (1.49 * s, 0.212 * bulk, 0.134 * bulk, 0.014),
        (1.56 * s, 0.112, 0.094, 0.008),
    ]
    t_rings, t_uvs = [], []
    n_t = 22
    for ri, (py, rx, rz, zoff) in enumerate(torso_profiles):
        v = 0.10 + 0.80 * (ri / (len(torso_profiles) - 1))
        ring, uvs = [], []
        for j in range(n_t):
            ang = 2.0 * math.pi * (j / float(n_t))
            ring.append((rx * math.cos(ang), py, zoff + rz * math.sin(ang)))
            u_coord = (0.06 + 0.44 * (j / float(n_t))) if upper_clothed else (0.06 + 0.38 * (j / float(n_t)))
            uvs.append((u_coord, v))
        t_rings.append(ring)
        t_uvs.append(uvs)
    mb.add_tube(torso_sm, t_rings, t_uvs, bw_torso, closed_loop=True, cap_start=True, cap_end=True)

    # Neck Cylinder (always Skin submesh 0)
    mb.add_swept_tube(
        0,
        [(0.0, 1.54 * s, 0.006), (0.0, 1.66 * s, 0.008)],
        [(0.072, 0.072), (0.064, 0.066)],
        (0.08, 0.20, 0.42, 0.70), bw_head, n_seg=12,
    )

    # 2. Symmetrical Sculpted Face & Head (Submesh 0 - Skin, u in 0.50..1.00)
    h_lat, h_lon = 30, 40
    h_rings, h_uvs = [], []
    jaw_s = 0.015 if muscular else 0.012
    for i in range(h_lat + 1):
        vl = i / float(h_lat)
        ring, uvs = [], []
        for j in range(h_lon):
            th = 2.0 * math.pi * (j / float(h_lon))
            pt = eval_elder_head_point(vl, th, head_cy, jaw_s)
            ca, sa = math.cos(th), math.sin(th)
            u = (0.75 + 0.21 * ca) if sa >= 0.0 else (0.965 if ca >= 0.0 else 0.535)
            ring.append(pt)
            uvs.append((u, 0.04 + 0.92 * vl))
        h_rings.append(ring)
        h_uvs.append(uvs)
    mb.add_tube(0, h_rings, h_uvs, bw_head, closed_loop=True, cap_start=True, cap_end=True)

    # Symmetrical Ears
    for sgn in (-1.0, 1.0):
        mb.add_ellipsoid(
            0, (sgn * 0.095, head_cy - 0.004, -0.004), (0.012, 0.024, 0.018),
            (0.56, 0.42, 0.62, 0.56), bw_single("Head"), lat_segs=6, lon_segs=8,
        )

    # 3. Arms & Hands (Skin, or Sleeves for King Dasharatha)
    for side in (-1.0, 1.0):
        prefix = "Left" if side < 0 else "Right"
        b_sh = bidx[f"{prefix}Shoulder"]
        b_ua = bidx[f"{prefix}UpperArm"]
        b_la = bidx[f"{prefix}LowerArm"]
        b_ha = bidx[f"{prefix}Hand"]

        def make_arm_bw(sh_i=b_sh, ua_i=b_ua, la_i=b_la, ha_i=b_ha, sw=shoulder_w):
            def _fn(pos, *_):
                ax = abs(pos[0])
                if ax < sw + 0.02:
                    t = max(0.0, min(1.0, (ax - (sw - 0.08)) / 0.10))
                    return [(sh_i, 1.0 - t), (ua_i, t)]
                if ax < sw + 0.27:
                    t = max(0.0, min(1.0, (ax - (sw + 0.18)) / 0.12))
                    return [(ua_i, 1.0 - t), (la_i, t)]
                if ax < sw + 0.52:
                    t = max(0.0, min(1.0, (ax - (sw + 0.44)) / 0.10))
                    return [(la_i, 1.0 - t), (ha_i, t)]
                return [(ha_i, 1.0)]
            return _fn

        arm_bw = make_arm_bw()
        arm_sm = 2 if upper_clothed else 0
        arm_u = (0.06, 0.48) if upper_clothed else (0.06, 0.42)
        arm_r_scale = 1.12 if muscular else 1.0
        arm_pts = [
            (side * (shoulder_w - 0.05), 1.48 * s, 0.0),
            (side * shoulder_w, 1.48 * s, 0.0),
            (side * (shoulder_w + 0.14), 1.48 * s, 0.0),
            (side * (shoulder_w + 0.27), 1.48 * s, 0.0),
            (side * (shoulder_w + 0.40), 1.48 * s, 0.0),
            (side * (shoulder_w + 0.50), 1.48 * s, 0.0),
        ]
        arm_rads = [
            (0.065 * arm_r_scale, 0.062 * arm_r_scale),
            (0.068 * arm_r_scale, 0.065 * arm_r_scale),
            (0.058 * arm_r_scale, 0.056 * arm_r_scale),
            (0.048 * arm_r_scale, 0.046 * arm_r_scale),
            (0.045 * arm_r_scale, 0.044 * arm_r_scale),
            (0.032, 0.032),
        ]
        mb.add_swept_tube(arm_sm, arm_pts, arm_rads, (arm_u[0], 0.15, arm_u[1], 0.85), arm_bw, n_seg=10)

        # Smooth Deltoid Shoulder Cap blending arm seamlessly into torso
        mb.add_ellipsoid(
            arm_sm, (side * (shoulder_w - 0.01), 1.475 * s, 0.004),
            (0.078 * arm_r_scale, 0.072 * arm_r_scale, 0.072 * arm_r_scale),
            (arm_u[0], 0.20, arm_u[1], 0.80), bw_single(f"{prefix}Shoulder"), lat_segs=6, lon_segs=8,
        )

        # Bare Hand & Fingers (Submesh 0 - Skin)
        hx = side * (shoulder_w + 0.54)
        mb.add_ellipsoid(0, (hx, 1.478 * s, 0.004), (0.044, 0.020, 0.038), (0.14, 0.25, 0.36, 0.55), bw_single(f"{prefix}Hand"), lat_segs=6, lon_segs=8)

    # Dhoti Waist Wrap & Central Pleated Front Panel (seamless hip-to-leg transition!)
    w_rings, w_uvs = [], []
    w_u0, w_u1 = (0.58, 0.96) if not skirt_dhoti else (0.08, 0.92)
    for ri, (wy, wrx, wrz, wvc) in enumerate([
        (0.97 * s, 0.178 * bulk, 0.130 * bulk, 0.95),
        (0.88 * s, 0.186 * bulk, 0.138 * bulk, 0.65),
        (0.76 * s, 0.190 * bulk, 0.140 * bulk, 0.20),
    ]):
        ring, uvs = [], []
        for j in range(18):
            ang = 2.0 * math.pi * (j / 18.0)
            ring.append((wrx * math.cos(ang), wy, 0.005 + wrz * math.sin(ang)))
            uvs.append((w_u0 + (w_u1 - w_u0) * (j / 18.0), wvc))
        w_rings.append(ring)
        w_uvs.append(uvs)
    mb.add_tube(2, w_rings, w_uvs, bw_single("Hips"), closed_loop=True, cap_start=True, cap_end=True)

    # 4. Pleated Dhoti Legs (Submesh 2 - Robes) + Ankles + Bare Feet (Submesh 0 - Skin)
    for side in (-1.0, 1.0):
        prefix = "Left" if side < 0 else "Right"
        cx_l = side * 0.108
        b_ul = bidx[f"{prefix}UpperLeg"]
        b_ll = bidx[f"{prefix}LowerLeg"]
        b_ft = bidx[f"{prefix}Foot"]

        def make_leg_bw(ul=b_ul, ll=b_ll, ft=b_ft):
            def _fn(pos, *_):
                y = pos[1]
                if y > 0.84 * s:
                    t = max(0.0, min(1.0, (y - 0.84 * s) / (0.10 * s)))
                    return [(ul, 1.0 - t), (bidx["Hips"], t)]
                if y > 0.46 * s:
                    t = max(0.0, min(1.0, (0.56 * s - y) / (0.10 * s)))
                    return [(ul, 1.0 - t), (ll, t)] if y < 0.56 * s else [(ul, 1.0)]
                if y > 0.12 * s:
                    t = max(0.0, min(1.0, (0.18 * s - y) / (0.06 * s)))
                    return [(ll, 1.0 - t), (ft, t)] if y < 0.18 * s else [(ll, 1.0)]
                return [(ft, 1.0)]
            return _fn

        leg_bw = make_leg_bw()
        d_u0, d_u1 = (0.58, 0.96) if not skirt_dhoti else (0.08, 0.92)
        dhoti_levels = [
            (0.92 * s, 0.082, 0.092, 0.96),
            (0.72 * s, 0.106, 0.116, 0.72),
            (0.50 * s, 0.098, 0.106, 0.48),
            (0.28 * s, 0.082, 0.086, 0.22),
            (0.18 * s, 0.066, 0.070, 0.03),
        ]
        d_rings, d_uvs = [], []
        for py, rxd, rzd, vc in dhoti_levels:
            ring, uvs = [], []
            for j in range(16):
                ang = 2.0 * math.pi * (j / 16.0)
                pleat = 1.0 + 0.06 * math.sin(ang * 7.0)
                ring.append((cx_l + rxd * pleat * math.cos(ang), py, rzd * pleat * math.sin(ang)))
                uvs.append((d_u0 + (d_u1 - d_u0) * (j / 16.0), vc))
            d_rings.append(ring)
            d_uvs.append(uvs)
        mb.add_tube(2, d_rings, d_uvs, leg_bw, closed_loop=True, cap_start=True, cap_end=True)

        # Bare Ankle & Foot (Submesh 0 - Skin)
        mb.add_swept_tube(0, [(cx_l, 0.22 * s, 0.0), (cx_l, 0.05 * s, 0.0)], [(0.044, 0.046), (0.038, 0.044)], (0.10, 0.20, 0.40, 0.65), leg_bw, n_seg=10)
        mb.add_ellipsoid(0, (cx_l, 0.032 * s, 0.044), (0.044, 0.032, 0.092), (0.12, 0.20, 0.36, 0.55), bw_single(f"{prefix}Foot"), lat_segs=6, lon_segs=10)


def _add_beard_and_hair(
    mb: MeshBuilder,
    bones: List[Dict],
    head_cy: float,
    beard_length: float,
    topknot_height: float,
    jaw_strength: float = 0.012,
) -> None:
    bidx = {b["name"]: i for i, b in enumerate(bones)}
    bw_head = lambda pos, *_: [(bidx["Head"], 1.0)] if pos[1] >= head_cy - 0.14 else [(bidx["Neck"], 0.4), (bidx["Head"], 0.6)]

    # 1. Curved Facial Jaw Beard + Flowing Chest Beard (`Submesh 1 - HairBeard`)
    n_u, n_r = 24, 7
    b_rings, b_uvs = [], []
    for ri in range(n_r):
        t_r = ri / float(n_r - 1)
        ring, uvs = [], []
        for j in range(n_u + 1):
            t_j = j / float(n_u)
            th = math.pi * (1.05 - 1.10 * t_j)
            ax = abs(math.cos(th))
            v_inner = 0.205 + 0.34 * (ax ** 1.45)
            v_outer = 0.05 + 0.15 * (ax ** 1.8)
            v_lat = v_inner * (1.0 - t_r) + v_outer * t_r
            pt = eval_elder_head_point(v_lat, th, head_cy, jaw_strength)
            dx, dy, dz = pt[0], pt[1] - head_cy, pt[2] - 0.010
            dl = max(1e-5, math.sqrt(dx * dx + dy * dy + dz * dz))
            plump = 0.003 + 0.012 * math.sin(t_r * math.pi * 0.85)
            drop = beard_length * math.exp(-((ax) ** 2) / 0.28) * (t_r ** 1.4)
            ring.append((pt[0] + (dx / dl) * plump, pt[1] + (dy / dl) * plump - drop, pt[2] + (dz / dl) * plump + 0.012 * drop))
            uvs.append((t_j, t_r))
        b_rings.append(ring)
        b_uvs.append(uvs)
    mb.add_tube(1, b_rings, b_uvs, bw_head, closed_loop=False, cap_start=False, cap_end=False)

    # Sleek Curved Regal Mustache (`Submesh 1`) sweeping symmetrically below nose
    for sgn in (-1.0, 1.0):
        mb.add_swept_tube(
            1,
            [
                (0.0, head_cy - 0.036, 0.111),
                (sgn * 0.018, head_cy - 0.038, 0.109),
                (sgn * 0.036, head_cy - 0.044, 0.097),
                (sgn * 0.048, head_cy - 0.039, 0.084),
            ],
            [(0.008, 0.007), (0.009, 0.007), (0.006, 0.005), (0.003, 0.003)],
            (0.1, 0.1, 0.9, 0.9), lambda *_: [(bidx["Head"], 1.0)], n_seg=7,
        )

    # 2. Swept-Back Hair Cap, Flowing Back Locks & Ascetic Topknot (`Submesh 1`)
    hl_rings, hl_uvs = [], []
    for ri, (vy, off) in enumerate([(0.69, 0.007), (0.78, 0.012), (0.89, 0.013), (0.98, 0.011)]):
        ring, uvs = [], []
        for j in range(25):
            tj = j / 24.0
            th = 2.0 * math.pi * tj
            pt = eval_elder_head_point(vy, th, head_cy, jaw_strength)
            dx, dy, dz = pt[0], pt[1] - head_cy, pt[2] - 0.010
            dl = max(1e-5, math.sqrt(dx * dx + dy * dy + dz * dz))
            # Leave forehead front clean below hairline
            if ri == 0 and math.sin(th) > 0.25:
                off_eff = -0.004
            else:
                off_eff = off
            ring.append((pt[0] + dx / dl * off_eff, pt[1] + dy / dl * off_eff, pt[2] + dz / dl * off_eff))
            uvs.append((tj, ri / 3.0))
        hl_rings.append(ring)
        hl_uvs.append(uvs)
    mb.add_tube(1, hl_rings, hl_uvs, lambda *_: [(bidx["Head"], 1.0)], closed_loop=True, cap_start=False, cap_end=True)

    # Back wavy hair locks draping down to shoulders
    bh_rings, bh_uvs = [], []
    for ri, (by, rx, rz, bz) in enumerate([
        (head_cy + 0.05, 0.092, 0.096, -0.012),
        (head_cy - 0.05, 0.102, 0.098, -0.026),
        (head_cy - 0.17, 0.114, 0.072, -0.058),
        (head_cy - 0.27, 0.106, 0.044, -0.088),
    ]):
        ring, uvs = [], []
        for j in range(13):
            tj = j / 12.0
            th = math.pi * (-0.92 + 0.84 * tj)
            ring.append((rx * math.cos(th), by, bz + rz * math.sin(th)))
            uvs.append((tj, ri / 3.0))
        bh_rings.append(ring)
        bh_uvs.append(uvs)
    mb.add_tube(1, bh_rings, bh_uvs, bw_head, closed_loop=False, cap_start=False, cap_end=True)

    # Topknot Bun (`Jata`) on Crown
    mb.add_ellipsoid(
        1, (0.0, head_cy + 0.125 + topknot_height * 0.5, -0.010),
        (0.046, topknot_height * 0.65, 0.046),
        (0.1, 0.1, 0.9, 0.9), lambda *_: [(bidx["Head"], 1.0)], lat_segs=8, lon_segs=12,
    )


def _add_closed_drape_loop(
    mb: MeshBuilder,
    submesh: int,
    spine: List[Tuple[float, float, float]],
    radius_a: float,
    radius_b: float,
    uv_box: Tuple[float, float, float, float],
    weight_fn,
    n_seg: int = 8,
) -> None:
    """Create a smooth closed twist-free draped loop (shawl, mala, or necklace) around torso."""
    n_m = len(spine)
    u0, v0, u1, v1 = uv_box
    rings, uvs = [], []
    for mi in range(n_m + 1):
        p_cur = np.array(spine[mi % n_m], dtype=np.float64)
        p_prv = np.array(spine[(mi - 1) % n_m], dtype=np.float64)
        p_nxt = np.array(spine[(mi + 1) % n_m], dtype=np.float64)
        tang = p_nxt - p_prv
        tang /= max(1e-6, np.linalg.norm(tang))
        up_ref = np.array([0.0, 0.0, 1.0]) if abs(tang[2]) < 0.85 else np.array([1.0, 0.0, 0.0])
        nrm = np.cross(up_ref, tang)
        nrm /= max(1e-6, np.linalg.norm(nrm))
        binrm = np.cross(tang, nrm)
        ring, ruv = [], []
        for j in range(n_seg):
            ang = 2.0 * math.pi * (j / float(n_seg))
            pt = p_cur + nrm * (radius_a * math.cos(ang)) + binrm * (radius_b * math.sin(ang))
            ring.append((float(pt[0]), float(pt[1]), float(pt[2])))
            ruv.append((u0 + (u1 - u0) * (j / float(n_seg)), v0 + (v1 - v0) * ((mi % n_m) / float(n_m))))
        rings.append(ring)
        uvs.append(ruv)
    mb.add_tube(submesh, rings, uvs, weight_fn, closed_loop=True, cap_start=False, cap_end=False)


# ---------------------------------------------------------------------------
# Build Each Character Mesh
# ---------------------------------------------------------------------------

def build_dasharatha_mesh(bones: List[Dict]) -> MeshBuilder:
    mb = MeshBuilder("Dasharatha_Mesh", ["Skin", "HairBeard", "Robes", "Ornaments"])
    bidx = {b["name"]: i for i, b in enumerate(bones)}
    s = 1.01
    head_cy = 1.75 * s

    _build_shared_body(mb, bones, s, 0.215, muscular=False, upper_clothed=True, skirt_dhoti=False)
    _add_beard_and_hair(mb, bones, head_cy, beard_length=0.145, topknot_height=0.055, jaw_strength=0.012)

    # Royal Crimson-Gold Diagonal Uttariya Sash clearing chest surface cleanly
    sash_pts = [
        (-0.145, 1.52 * s, 0.03), (-0.115, 1.48 * s, 0.145), (-0.055, 1.40 * s, 0.182),
        (0.035, 1.25 * s, 0.175), (0.125, 1.09 * s, 0.145), (0.185, 1.00 * s, 0.02),
        (0.13, 1.06 * s, -0.138), (0.02, 1.26 * s, -0.158), (-0.09, 1.45 * s, -0.128),
    ]
    _add_closed_drape_loop(mb, 2, sash_pts, 0.038, 0.017, (0.06, 0.10, 0.50, 0.90), lambda p, *_: [(bidx["Chest"], 0.6), (bidx["Spine"], 0.4)])

    # Ornate Gold Crown Diadem seated cleanly across silver hair front (`Submesh 3 - Ornaments`, gold u < 0.42)
    crown_pts = []
    for k in range(15):
        tj = k / 14.0
        ang = math.pi * (0.08 + 0.84 * tj)
        arch = 0.024 * math.sin(ang)
        crown_pts.append((0.064 * math.cos(ang), head_cy + 0.108 + arch, -0.002 + 0.064 * math.sin(ang)))
    mb.add_swept_tube(3, crown_pts, [(0.016, 0.018)] * len(crown_pts), (0.05, 0.10, 0.40, 0.85), lambda *_: [(bidx["Head"], 1.0)], n_seg=8)
    mb.add_ellipsoid(3, (0.0, head_cy + 0.136, 0.062), (0.014, 0.018, 0.010), (0.75, 0.75, 0.95, 0.95), lambda *_: [(bidx["Head"], 1.0)], lat_segs=6, lon_segs=8)

    # Gold Necklace Collar + Ruby Medallion + Closed Double Pearl Mala clearing chest cleanly
    neck_pts = [(0.135 * math.cos(2 * math.pi * k / 16.0), 1.49 * s - 0.03 * max(0, math.sin(2 * math.pi * k / 16.0)), 0.015 + 0.128 * math.sin(2 * math.pi * k / 16.0)) for k in range(17)]
    mb.add_swept_tube(3, neck_pts, [(0.022, 0.018)] * len(neck_pts), (0.05, 0.10, 0.40, 0.85), lambda *_: [(bidx["UpperChest"], 1.0)], n_seg=8)
    mb.add_ellipsoid(3, (0.0, 1.43 * s, 0.172), (0.028, 0.034, 0.014), (0.75, 0.75, 0.95, 0.95), lambda *_: [(bidx["UpperChest"], 1.0)], lat_segs=6, lon_segs=8)

    pearl_pts = [
        (-0.105, 1.53 * s, 0.02), (-0.115, 1.48 * s, 0.135), (-0.105, 1.38 * s, 0.182),
        (-0.075, 1.24 * s, 0.176), (-0.035, 1.10 * s, 0.165), (0.0, 1.04 * s, 0.160),
        (0.035, 1.10 * s, 0.165), (0.075, 1.24 * s, 0.176), (0.105, 1.38 * s, 0.182),
        (0.115, 1.48 * s, 0.135), (0.105, 1.53 * s, 0.02), (0.0, 1.54 * s, -0.118),
    ]
    _add_closed_drape_loop(mb, 3, pearl_pts, 0.014, 0.014, (0.48, 0.52, 0.68, 0.92), lambda p, *_: [(bidx["Chest"], 0.6), (bidx["Spine"], 0.4)])

    for sgn in (-1.0, 1.0):
        mb.add_ellipsoid(3, (sgn * 0.102, head_cy - 0.035, 0.0), (0.010, 0.014, 0.010), (0.05, 0.10, 0.40, 0.85), lambda *_: [(bidx["Head"], 1.0)], lat_segs=6, lon_segs=8)

    mb.compute_normals()
    return mb


def build_vashishtha_mesh(bones: List[Dict]) -> MeshBuilder:
    mb = MeshBuilder("Vashishtha_Mesh", ["Skin", "HairBeard", "Robes", "Ornaments"])
    bidx = {b["name"]: i for i, b in enumerate(bones)}
    s = 0.98
    head_cy = 1.75 * s

    _build_shared_body(mb, bones, s, 0.20, muscular=False, upper_clothed=False, skirt_dhoti=True)
    _add_beard_and_hair(mb, bones, head_cy, beard_length=0.185, topknot_height=0.068, jaw_strength=0.010)

    # Cream/White Left-Shoulder Uttariya Shawl draping smoothly outside chest (`media_1796632540203_6e396714.jpg`)
    shawl_pts = [
        (-0.135, 1.52 * s, 0.02), (-0.115, 1.47 * s, 0.145), (-0.080, 1.37 * s, 0.180),
        (-0.015, 1.24 * s, 0.172), (0.090, 1.09 * s, 0.145), (0.175, 1.01 * s, 0.02),
        (0.115, 1.08 * s, -0.132), (0.01, 1.26 * s, -0.152), (-0.09, 1.44 * s, -0.128),
    ]
    _add_closed_drape_loop(mb, 2, shawl_pts, 0.056, 0.020, (0.08, 0.12, 0.90, 0.88), lambda p, *_: [(bidx["Chest"], 0.6), (bidx["Spine"], 0.4)])

    # Rudraksha & Pearl Malas wrapping cleanly around neck & chest
    rudra_pts = [
        (-0.095, 1.53 * s, 0.02), (-0.095, 1.47 * s, 0.140), (-0.075, 1.38 * s, 0.178),
        (0.0, 1.30 * s, 0.176), (0.075, 1.38 * s, 0.178), (0.095, 1.47 * s, 0.140),
        (0.095, 1.53 * s, 0.02), (0.0, 1.54 * s, -0.115),
    ]
    _add_closed_drape_loop(mb, 3, rudra_pts, 0.013, 0.013, (0.48, 0.06, 0.68, 0.40), lambda *_: [(bidx["UpperChest"], 1.0)])
    pearl_pts = [
        (-0.105, 1.53 * s, 0.02), (-0.105, 1.46 * s, 0.142), (-0.080, 1.31 * s, 0.178),
        (0.0, 1.17 * s, 0.170), (0.080, 1.31 * s, 0.178), (0.105, 1.46 * s, 0.142),
        (0.105, 1.53 * s, 0.02), (0.0, 1.54 * s, -0.118),
    ]
    _add_closed_drape_loop(mb, 3, pearl_pts, 0.010, 0.010, (0.48, 0.55, 0.68, 0.92), lambda p, *_: [(bidx["Chest"], 0.6), (bidx["Spine"], 0.4)])

    for side, prefix in ((-1.0, "Left"), (1.0, "Right")):
        wx = side * (0.20 + 0.49)
        mb.add_swept_tube(3, [(wx - side * 0.02, 1.48 * s, 0.0), (wx + side * 0.02, 1.48 * s, 0.0)], [(0.040, 0.038), (0.040, 0.038)], (0.05, 0.10, 0.40, 0.85), lambda _p, *_, b=bidx[f"{prefix}Hand"]: [(b, 1.0)], n_seg=10)

    mb.compute_normals()
    return mb


def build_vishvamitra_mesh(bones: List[Dict]) -> MeshBuilder:
    mb = MeshBuilder("Vishvamitra_Mesh", ["Skin", "HairBeard", "Robes", "Ornaments"])
    bidx = {b["name"]: i for i, b in enumerate(bones)}
    s = 1.03
    head_cy = 1.75 * s

    _build_shared_body(mb, bones, s, 0.225, muscular=True, upper_clothed=False, skirt_dhoti=True)
    _add_beard_and_hair(mb, bones, head_cy, beard_length=0.155, topknot_height=0.075, jaw_strength=0.015)

    # Deep Saffron-Terracotta Draped Ascetic Uttariya clearing muscular chest (`media_1796632551954_0533e6c9.jpg`)
    ut_pts = [
        (-0.150, 1.52 * s, 0.02), (-0.130, 1.47 * s, 0.155), (-0.095, 1.37 * s, 0.194),
        (-0.010, 1.24 * s, 0.188), (0.115, 1.08 * s, 0.158), (0.195, 1.00 * s, 0.02),
        (0.135, 1.06 * s, -0.142), (0.02, 1.25 * s, -0.162), (-0.10, 1.44 * s, -0.142),
    ]
    _add_closed_drape_loop(mb, 2, ut_pts, 0.072, 0.022, (0.06, 0.12, 0.92, 0.88), lambda p, *_: [(bidx["Chest"], 0.6), (bidx["Spine"], 0.4)])

    rudra_pts = [
        (-0.095, 1.54 * s, 0.02), (-0.098, 1.47 * s, 0.150), (-0.080, 1.36 * s, 0.192),
        (0.0, 1.25 * s, 0.186), (0.080, 1.36 * s, 0.192), (0.098, 1.47 * s, 0.150),
        (0.095, 1.54 * s, 0.02), (0.0, 1.55 * s, -0.118),
    ]
    _add_closed_drape_loop(mb, 3, rudra_pts, 0.013, 0.013, (0.48, 0.06, 0.68, 0.40), lambda *_: [(bidx["UpperChest"], 1.0)])
    for side, prefix in ((-1.0, "Left"), (1.0, "Right")):
        wx = side * (0.225 + 0.48)
        mb.add_swept_tube(3, [(wx - side * 0.03, 1.48 * s, 0.0), (wx + side * 0.03, 1.48 * s, 0.0)], [(0.042, 0.040), (0.042, 0.040)], (0.74, 0.08, 0.96, 0.65), lambda _p, *_, b=bidx[f"{prefix}Hand"]: [(b, 1.0)], n_seg=10)

    mb.compute_normals()
    return mb


def build_staff_mesh(name: str, height_below: float = 1.05, height_above: float = 0.62) -> MeshBuilder:
    """Natural gnarled wooden Sage Staff (`Danda`), origin at hand grip (0,0,0), using wood region u >= 0.74."""
    mb = MeshBuilder(name, ["OrnamentsStaff"])
    pts = [
        (0.0, -height_below, 0.0),
        (0.012, -height_below * 0.5, 0.008),
        (0.0, 0.0, 0.0),
        (-0.010, height_above * 0.55, 0.010),
        (0.006, height_above, -0.006),
    ]
    rads = [(0.018, 0.018), (0.022, 0.022), (0.024, 0.024), (0.022, 0.022), (0.016, 0.016)]
    mb.add_swept_tube(0, pts, rads, (0.74, 0.05, 0.96, 0.68), lambda *_: [(0, 1.0)], n_seg=10)
    mb.compute_normals()
    return mb


# ---------------------------------------------------------------------------
# Idle / Seated Pose Animations
# ---------------------------------------------------------------------------

def _bake_anim(bones: List[Dict], name: str, duration: float, pose_fn) -> Dict:
    idx = {b["name"]: i for i, b in enumerate(bones)}
    parent_map = {b["name"]: (bones[b["parent"]]["name"] if b["parent"] >= 0 else None) for b in bones}
    full_path = {}
    for b in bones:
        parts, cur = [], b["name"]
        while cur is not None:
            parts.append(cur)
            cur = parent_map[cur]
        full_path[b["name"]] = "/".join(reversed(parts))

    n_samples = 21
    times = [duration * (i / float(n_samples - 1)) for i in range(n_samples)]
    rot_e, pos_d = {}, {}
    for si in range(n_samples):
        em, pm = pose_fn(si / float(n_samples - 1))
        for k, v in em.items():
            rot_e.setdefault(k, []).append(v)
        for k, v in pm.items():
            pos_d.setdefault(k, []).append(v)

    rot_q = {}
    for bn, erots in rot_e.items():
        qs = [list(quat_from_euler_xyz(*e)) for e in erots]
        for k in range(1, len(qs)):
            if sum(qs[k - 1][c] * qs[k][c] for c in range(4)) < 0.0:
                qs[k] = [-c for c in qs[k]]
        rot_q[full_path[bn]] = qs

    abs_p = {}
    for bn, dels in pos_d.items():
        base = bones[idx[bn]]["localPos"]
        abs_p[full_path[bn]] = [[base[0] + d[0], base[1] + d[1], base[2] + d[2]] for d in dels]

    return {"name": name, "duration": duration, "loop": True, "times": times, "rotTracks": rot_q, "posTracks": abs_p}


def build_dasharatha_anim(bones: List[Dict]) -> Dict:
    """Seated Idle on Golden Lion Throne (`SitAnchor` = seat cushion level)."""
    def pose(t: float):
        br = math.sin(2.0 * math.pi * t)
        e = {
            "Hips": (-4.0, 0.0, 0.0),
            "Spine": (4.0 + 1.0 * br, 0.0, 0.0),
            "Chest": (2.0 + 1.2 * br, 0.0, 0.0),
            "UpperChest": (-2.0, 0.0, 0.0),
            "Neck": (2.0, 0.0, 0.0),
            "Head": (4.0 + 1.5 * br, 3.0 * math.sin(2.0 * math.pi * t + 0.5), 0.0),
            # Arms resting calmly on throne armrests / lap
            "LeftUpperArm": (-18.0, 14.0, 56.0),
            "LeftLowerArm": (0.0, 58.0, 0.0),
            "LeftHand": (0.0, 0.0, -10.0),
            "RightUpperArm": (-18.0, -14.0, -56.0),
            "RightLowerArm": (0.0, -58.0, 0.0),
            "RightHand": (0.0, 0.0, 10.0),
            # Seated 90-degree bent thighs & shins
            "LeftUpperLeg": (-88.0, -4.0, -3.0),
            "LeftLowerLeg": (86.0, 0.0, 0.0),
            "LeftFoot": (2.0, 0.0, 0.0),
            "RightUpperLeg": (-88.0, 4.0, 3.0),
            "RightLowerLeg": (86.0, 0.0, 0.0),
            "RightFoot": (2.0, 0.0, 0.0),
        }
        p = {"Hips": (0.0, -0.44 + 0.004 * br, -0.04)}
        return e, p
    return _bake_anim(bones, "Dasharatha_SeatedIdle", 3.0, pose)


def build_vashishtha_anim(bones: List[Dict]) -> Dict:
    """Standing serene elder: Right hand raised in blessing Mudra, Left hand holding Staff."""
    def pose(t: float):
        br = math.sin(2.0 * math.pi * t)
        e = {
            "Hips": (1.5, 0.0, 0.0),
            "Spine": (-1.0 + 0.8 * br, 0.0, 0.0),
            "Chest": (1.0 + 1.0 * br, 0.0, 0.0),
            "UpperChest": (-1.0, 0.0, 0.0),
            "Neck": (1.5, 0.0, 0.0),
            "Head": (2.0 - 1.0 * br, 2.5 * math.sin(2.0 * math.pi * t), 0.0),
            "LeftUpperArm": (-16.0, 14.0, 58.0),
            "LeftLowerArm": (0.0, 52.0, 0.0),
            "LeftHand": (0.0, 0.0, 0.0),
            # Right hand raised in Abhaya / Blessing Mudra
            "RightUpperArm": (-36.0, -24.0, -48.0),
            "RightLowerArm": (0.0, -88.0 + 3.0 * br, 16.0),
            "RightHand": (-62.0, 0.0, -18.0),
            "LeftUpperLeg": (-2.0, 2.0, -1.5),
            "LeftLowerLeg": (4.0, 0.0, 0.0),
            "RightUpperLeg": (-2.0, -2.0, 1.5),
            "RightLowerLeg": (4.0, 0.0, 0.0),
        }
        return e, {"Hips": (0.0, 0.004 * br, 0.0)}
    return _bake_anim(bones, "Vashishtha_Idle", 2.8, pose)


def build_vishvamitra_anim(bones: List[Dict]) -> Dict:
    """Heroic upright Rishi posture: Right hand gripping tall Staff, Left arm relaxed."""
    def pose(t: float):
        br = math.sin(2.0 * math.pi * t)
        e = {
            "Hips": (1.0, 0.0, 0.0),
            "Spine": (-1.5 + 0.8 * br, 0.0, 0.0),
            "Chest": (1.5 + 1.2 * br, 0.0, 0.0),
            "UpperChest": (-1.5, 0.0, 0.0),
            "Neck": (1.0, 0.0, 0.0),
            "Head": (1.0 - 0.8 * br, 2.0 * math.sin(2.0 * math.pi * t), 0.0),
            "LeftUpperArm": (-6.0, 6.0, 66.0 + 1.5 * br),
            "LeftLowerArm": (0.0, 24.0, 0.0),
            "LeftHand": (0.0, 6.0, -6.0),
            # Right hand gripping tall Rishi Staff planted upright
            "RightUpperArm": (-24.0, -18.0, -56.0),
            "RightLowerArm": (0.0, -68.0, 0.0),
            "RightHand": (-6.0, 0.0, 0.0),
            "LeftUpperLeg": (-2.0, 3.0, -1.5),
            "LeftLowerLeg": (4.0, 0.0, 0.0),
            "RightUpperLeg": (-2.0, -3.0, 1.5),
            "RightLowerLeg": (4.0, 0.0, 0.0),
        }
        return e, {"Hips": (0.0, 0.005 * br, 0.0)}
    return _bake_anim(bones, "Vishvamitra_Idle", 2.6, pose)


# ---------------------------------------------------------------------------
# Binary Pack (`CH1N3D01`) & Verification Previews
# ---------------------------------------------------------------------------

def write_ch1_npcs_binary(
    out_path: str,
    entries: List[Tuple[MeshBuilder, List[Dict], MeshBuilder, Dict]],
) -> None:
    """Write 3 NPCs: for each -> (char_mb, char_bones, staff_mb_or_none, anim_dict)."""
    buf = bytearray()
    buf.extend(b"CH1N3D01")
    buf.extend(struct.pack("<H", len(entries)))

    root_b = [{"name": "Root", "parent": -1, "localPos": [0, 0, 0], "localRot": [0, 0, 0, 1], "worldPos": [0, 0, 0], "invBindPose": [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1]}]

    for char_mb, char_bones, staff_mb, anim in entries:
        _write_mesh_bin(buf, char_mb, char_bones)
        buf.extend(struct.pack("<B", 1 if staff_mb is not None else 0))
        if staff_mb is not None:
            _write_mesh_bin(buf, staff_mb, root_b)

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

    root_b = [{"name": "Root", "parent": -1, "localPos": [0, 0, 0], "localRot": [0, 0, 0, 1], "worldPos": [0, 0, 0], "invBindPose": [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1]}]
    orn_tex = os.path.join(TEX_DIR, "Ch1NPC_OrnamentsStaff.png")

    # 1. King Dasharatha
    d_bones = build_npc_skeleton(1.01, 0.215)
    d_mb = build_dasharatha_mesh(d_bones)
    d_anim = build_dasharatha_anim(d_bones)
    validate_mesh(d_mb, d_bones)

    # 2. Guru Vashishtha
    va_bones = build_npc_skeleton(0.98, 0.20)
    va_mb = build_vashishtha_mesh(va_bones)
    va_staff = build_staff_mesh("VashishthaStaff_Mesh", 0.88, 0.56)
    va_anim = build_vashishtha_anim(va_bones)
    validate_mesh(va_mb, va_bones)
    validate_mesh(va_staff, root_b)

    # 3. Sage Vishvamitra
    vi_bones = build_npc_skeleton(1.03, 0.225)
    vi_mb = build_vishvamitra_mesh(vi_bones)
    vi_staff = build_staff_mesh("VishvamitraStaff_Mesh", 0.96, 0.68)
    vi_anim = build_vishvamitra_anim(vi_bones)
    validate_mesh(vi_mb, vi_bones)
    validate_mesh(vi_staff, root_b)

    bytes_path = os.path.join(DATA_DIR, "Ch1NPCs3DData.bytes")
    write_ch1_npcs_binary(bytes_path, [
        (d_mb, d_bones, None, d_anim),
        (va_mb, va_bones, va_staff, va_anim),
        (vi_mb, vi_bones, vi_staff, vi_anim),
    ])
    print(f"Saved Chapter 1 NPCs binary -> {bytes_path} ({os.path.getsize(bytes_path) / 1024:.1f} KB)")

    # Export GLBs
    d_texs = [os.path.join(TEX_DIR, "Dasharatha_Skin.png"), os.path.join(TEX_DIR, "Dasharatha_HairBeard.png"), os.path.join(TEX_DIR, "Dasharatha_Robes.png"), orn_tex]
    va_texs = [os.path.join(TEX_DIR, "Vashishtha_Skin.png"), os.path.join(TEX_DIR, "Vashishtha_HairBeard.png"), os.path.join(TEX_DIR, "Vashishtha_Robes.png"), orn_tex]
    vi_texs = [os.path.join(TEX_DIR, "Vishvamitra_Skin.png"), os.path.join(TEX_DIR, "Vishvamitra_HairBeard.png"), os.path.join(TEX_DIR, "Vishvamitra_Robes.png"), orn_tex]

    export_glb(os.path.join(EXPORT_DIR, "KingDasharatha.glb"), d_mb, d_bones, d_texs, [0,0,0.1,0.75], [0.6,0.7,0.5,0.3], animations=[d_anim])
    export_glb(os.path.join(EXPORT_DIR, "GuruVashishtha.glb"), va_mb, va_bones, va_texs, [0,0,0,0.35], [0.6,0.7,0.6,0.5], animations=[va_anim])
    export_glb(os.path.join(EXPORT_DIR, "SageVishvamitra.glb"), vi_mb, vi_bones, vi_texs, [0,0,0,0.15], [0.6,0.7,0.6,0.6], animations=[vi_anim])

    # Render Verification Previews
    def render_npc(fname, mb, bones, anim, tex_files, cam, look, staff_mb=None, socket_name=None, staff_rot=(0,0,0)):
        tex_imgs = [np.array(Image.open(p).convert("RGB")) for p in tex_files]
        mats = eval_skeleton_world_mats(bones, anim, 0.25)
        pts = skin_mesh_positions(mb, bones, mats)
        batches = [(mb, pts, tex_imgs)]
        if staff_mb is not None and socket_name is not None:
            b_i = {b["name"]: i for i, b in enumerate(bones)}[socket_name]
            sm = mats[b_i] @ mat4_from_trs((0.0, 0.0, 0.0), quat_from_euler_xyz(*staff_rot))
            s_pts = (sm @ np.column_stack([np.array(staff_mb.positions), np.ones(len(staff_mb.positions))]).T).T[:, :3]
            batches.append((staff_mb, s_pts, [np.array(Image.open(orn_tex).convert("RGB"))]))
        render_preview(os.path.join(PREVIEW_DIR, fname), batches, cam, look)

    render_npc("ch1_01_dasharatha_seated.png", d_mb, d_bones, d_anim, d_texs, (0.95, 0.92, 2.55), (0.0, 0.68, 0.0))
    render_npc("ch1_02_dasharatha_face.png", d_mb, d_bones, d_anim, d_texs, (0.0, 1.32, 0.68), (0.0, 1.30, 0.0))
    render_npc("ch1_03_vashishtha.png", va_mb, va_bones, va_anim, va_texs, (0.75, 0.98, 2.95), (0.0, 0.92, 0.0), va_staff, "LeftHandSocket", (82, 0, -10))
    render_npc("ch1_04_vishvamitra.png", vi_mb, vi_bones, vi_anim, vi_texs, (-0.75, 1.04, 3.05), (0.0, 0.98, 0.0), vi_staff, "RightHandSocket", (84, 0, 10))
    print("Rendered Chapter 1 NPC verification previews ->", PREVIEW_DIR)


if __name__ == "__main__":
    main()
