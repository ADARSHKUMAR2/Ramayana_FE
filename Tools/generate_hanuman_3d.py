#!/usr/bin/env python3
"""
Procedural 3D Sculpting, Rigging, Skinning, Animation, and Export Pipeline
for Lord Hanuman ji and Separate Golden Gada (Mace) (Project Ayodhya).

Outputs:
  1. Assets/Art/Characters/Hanuman/Data/Hanuman3DData.bytes
  2. 3DExports/Hanuman/{Hanuman,HanumanGada}.glb
  3. Tools/previews/hanuman_*.png (Face closeups, Front, Back, Side, Namaste+Gada, Idle, Walk, Attack, Victory)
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
TEX_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Characters", "Hanuman", "Textures")
DATA_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Characters", "Hanuman", "Data")
EXPORT_DIR = os.path.join(ROOT_DIR, "3DExports", "Hanuman")
PREVIEW_DIR = os.path.join(ROOT_DIR, "Tools", "previews")


# ---------------------------------------------------------------------------
# Skeleton Definition (Heroic Muscular Vanara Humanoid + Tail + Gada Sockets)
# ---------------------------------------------------------------------------

def build_hanuman_skeleton() -> List[Dict]:
    raw = [
        ("Hips", None, (0.0, 1.00, 0.0), (0, 0, 0)),
        ("Spine", "Hips", (0.0, 1.15, 0.0), (0, 0, 0)),
        ("Chest", "Spine", (0.0, 1.32, 0.0), (0, 0, 0)),
        ("UpperChest", "Chest", (0.0, 1.49, 0.0), (0, 0, 0)),
        ("Neck", "UpperChest", (0.0, 1.62, 0.0), (0, 0, 0)),
        ("Head", "Neck", (0.0, 1.71, 0.0), (0, 0, 0)),

        # Left Arm (-X)
        ("LeftShoulder", "UpperChest", (-0.08, 1.54, 0.0), (0, 0, 0)),
        ("LeftUpperArm", "LeftShoulder", (-0.23, 1.54, 0.0), (0, 0, 0)),
        ("LeftLowerArm", "LeftUpperArm", (-0.52, 1.54, 0.0), (0, 0, 0)),
        ("LeftHand", "LeftLowerArm", (-0.79, 1.54, 0.0), (0, 0, 0)),
        ("LeftThumb1", "LeftHand", (-0.81, 1.53, 0.03), (0, 0, 0)),
        ("LeftIndex1", "LeftHand", (-0.86, 1.54, 0.02), (0, 0, 0)),
        ("LeftHandSocket", "LeftHand", (-0.84, 1.535, 0.015), (0, 0, 0)),

        # Right Arm (+X)
        ("RightShoulder", "UpperChest", (0.08, 1.54, 0.0), (0, 0, 0)),
        ("RightUpperArm", "RightShoulder", (0.23, 1.54, 0.0), (0, 0, 0)),
        ("RightLowerArm", "RightUpperArm", (0.52, 1.54, 0.0), (0, 0, 0)),
        ("RightHand", "RightLowerArm", (0.79, 1.54, 0.0), (0, 0, 0)),
        ("RightThumb1", "RightHand", (0.81, 1.53, 0.03), (0, 0, 0)),
        ("RightIndex1", "RightHand", (0.86, 1.54, 0.02), (0, 0, 0)),
        ("RightHandSocket", "RightHand", (0.84, 1.535, 0.015), (0, 0, 0)),

        # Shoulder socket for Gada resting against left shoulder/chest during Namaste
        ("ShoulderGadaSocket", "UpperChest", (-0.17, 1.48, 0.20), (8, -4, 22)),

        # Prehensile Curved Tail
        ("Tail1", "Hips", (0.0, 0.96, -0.14), (0, 0, 0)),
        ("Tail2", "Tail1", (-0.10, 0.92, -0.34), (0, 0, 0)),
        ("Tail3", "Tail2", (-0.22, 1.10, -0.48), (0, 0, 0)),
        ("Tail4", "Tail3", (-0.26, 1.40, -0.44), (0, 0, 0)),

        # Left Leg (-X)
        ("LeftUpperLeg", "Hips", (-0.115, 0.95, 0.0), (0, 0, 0)),
        ("LeftLowerLeg", "LeftUpperLeg", (-0.12, 0.52, 0.0), (0, 0, 0)),
        ("LeftFoot", "LeftLowerLeg", (-0.12, 0.085, 0.0), (0, 0, 0)),
        ("LeftToes", "LeftFoot", (-0.12, 0.02, 0.11), (0, 0, 0)),

        # Right Leg (+X)
        ("RightUpperLeg", "Hips", (0.115, 0.95, 0.0), (0, 0, 0)),
        ("RightLowerLeg", "RightUpperLeg", (0.12, 0.52, 0.0), (0, 0, 0)),
        ("RightFoot", "RightLowerLeg", (0.12, 0.085, 0.0), (0, 0, 0)),
        ("RightToes", "RightFoot", (0.12, 0.02, 0.11), (0, 0, 0)),
    ]

    name_to_idx = {r[0]: i for i, r in enumerate(raw)}
    bones = []
    world_mats = []
    for idx, (name, parent_name, wpos, erot) in enumerate(raw):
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
# Symmetrical Anatomical Non-Oval Vanara Head Evaluator
# ---------------------------------------------------------------------------

def eval_hanuman_head_point(v_lat: float, theta: float) -> Tuple[float, float, float]:
    """
    Strictly L/R symmetrical sculpted Vanara head (NOT oval!).
    theta = pi/2 (+Z front face center), ca = cos(theta), sa = sin(theta).
    All lateral shaping depends ONLY on ax = abs(ca), ensuring exact (-x, y, z) mirror symmetry.
    """
    cx, cy, cz = 0.0, 1.808, 0.010
    phi = (v_lat - 0.5) * math.pi
    cphi = max(0.02, math.cos(phi))
    sphi = math.sin(phi)

    ca = math.cos(theta)
    sa = math.sin(theta)
    ax = abs(ca)

    # Broad heroic cranial/cheek proportions (explicitly wide, NOT oval/egg!)
    rx = 0.096
    ry = 0.114
    rz = 0.098

    # Base position before anatomical planar sculpting
    hx = rx * cphi * ca
    hy = cy + ry * sphi
    hz = cz + rz * cphi * sa

    # --- Planar Non-Oval Anatomical Sculpting (using ax = abs(ca)) ---

    # 1. Square broad cranium crown top
    if v_lat > 0.72:
        hy -= 0.008 * ((v_lat - 0.72) / 0.28) ** 2

    # 2. Temple inward bevel (v_lat ~ 0.57..0.72, sides)
    temple_w = math.exp(-((v_lat - 0.63) ** 2) / 0.006) * math.exp(-((ax - 0.84) ** 2) / 0.07)
    hx -= math.copysign(0.006 * temple_w, ca) if ca != 0 else 0.0

    # 3. Prominent Wide Zygomatic Cheekbones (v_lat ~ 0.43..0.54)
    cheek_v = math.exp(-((v_lat - 0.47) ** 2) / 0.005)
    cheek_lat = math.exp(-((ax - 0.62) ** 2) / 0.07) * max(0.0, sa * 0.7 + 0.35)
    if ca != 0:
        hx += math.copysign(0.014 * cheek_v * cheek_lat, ca)
    hz += 0.011 * cheek_v * cheek_lat * max(0.0, sa)

    # 4. Sub-Malar Hollowing between cheekbone & jaw (v_lat ~ 0.31..0.38)
    hollow_v = math.exp(-((v_lat - 0.34) ** 2) / 0.003) * math.exp(-((ax - 0.68) ** 2) / 0.05) * max(0.0, sa)
    if ca != 0:
        hx -= math.copysign(0.006 * hollow_v, ca)

    # 5. Square Broad Jawline & Flattened Chin Baseline (prevents oval taper!)
    jaw_v = math.exp(-((v_lat - 0.21) ** 2) / 0.007)
    jaw_lat = math.exp(-((ax - 0.62) ** 2) / 0.09) * max(0.0, sa * 0.5 + 0.55)
    if ca != 0:
        hx += math.copysign(0.014 * jaw_v * jaw_lat, ca)
    if v_lat < 0.14:
        chin_flat = (0.14 - v_lat) / 0.14
        hy += 0.010 * (chin_flat ** 1.6)
        if sa > 0.0:
            hz += 0.014 * chin_flat * math.exp(-((ax) ** 2) / 0.18)

    if sa > 0.0:
        # 6. Strong Heroic Brow Ridge overhanging recessed eye sockets (v_lat ~ 0.54..0.61)
        brow_v = math.exp(-((v_lat - 0.565) ** 2) / 0.0022)
        brow_a = math.exp(-((ax) ** 2) / 0.42)
        hz += 0.016 * brow_v * brow_a * sa
        hy += 0.003 * brow_v * brow_a

        # 7. Deeply Recessed Orbital Eye Sockets (v_lat ~ 0.46..0.53)
        sock_v = math.exp(-((v_lat - 0.498) ** 2) / 0.0016)
        sock_a = math.exp(-((ax - 0.33) ** 2) / 0.028)
        hz -= 0.011 * sock_v * sock_a * sa

        # 8. Eyeball Subtle Convexity inside socket
        eye_v = math.exp(-((v_lat - 0.495) ** 2) / 0.0007)
        eye_a = math.exp(-((ax - 0.32) ** 2) / 0.012)
        hz += 0.006 * eye_v * eye_a * sa

        # 9. Sculpted Projecting Broad Vanara Muzzle / Snout (v_lat ~ 0.18..0.41)
        muz_v = math.exp(-((v_lat - 0.285) ** 2) / 0.009)
        muz_a = math.exp(-((ax) ** 2) / 0.22)
        hz += 0.032 * muz_v * muz_a * (sa ** 0.7)
        upper_muz = math.exp(-((v_lat - 0.305) ** 2) / 0.0022) * math.exp(-((ax) ** 2) / 0.16)
        lip_groove = math.exp(-((v_lat - 0.252) ** 2) / 0.0005) * math.exp(-((ax) ** 2) / 0.14)
        lower_lip = math.exp(-((v_lat - 0.215) ** 2) / 0.0015) * math.exp(-((ax) ** 2) / 0.10)
        hz += (0.007 * upper_muz - 0.005 * lip_groove + 0.005 * lower_lip) * sa
        if ca != 0:
            hx += math.copysign(0.008 * muz_v * math.exp(-((ax - 0.38) ** 2) / 0.06), ca)

        # 10. Clean Integrated Broad Vanara Nasal Bridge, Tip & Flared Nostrils (NO intersecting spheres!)
        nose_v = math.exp(-((v_lat - 0.435) ** 2) / 0.011)
        nose_a = math.exp(-((ax) ** 2) / 0.018)
        hz += 0.017 * nose_v * nose_a * sa
        tip_v = math.exp(-((v_lat - 0.365) ** 2) / 0.0018)
        hz += 0.022 * tip_v * math.exp(-((ax) ** 2) / 0.024) * sa
        nostril_v = math.exp(-((v_lat - 0.362) ** 2) / 0.0012)
        nostril_a = math.exp(-((ax - 0.115) ** 2) / 0.004)
        hz += 0.010 * nostril_v * nostril_a * sa
        if ca != 0:
            hx += math.copysign(0.004 * nostril_v * nostril_a, ca)

        # 11. Heroic Chin Boss
        chin_v = math.exp(-((v_lat - 0.15) ** 2) / 0.0028) * math.exp(-((ax) ** 2) / 0.12)
        hz += 0.013 * chin_v * sa

    # Back skull occiput contour
    if sa < -0.25:
        occ = math.exp(-((v_lat - 0.56) ** 2) / 0.04) * (-sa - 0.25)
        hz -= 0.014 * occ

    return (hx, hy, hz)


# ---------------------------------------------------------------------------
# Detailed Hanuman Mesh Construction (5 Submeshes: FurSkin, HairBeard, Dhoti, Gold, Garland)
# ---------------------------------------------------------------------------

def build_hanuman_mesh(bones: List[Dict]) -> MeshBuilder:
    mb = MeshBuilder("Hanuman_Mesh", ["FurSkin", "HairBeard", "Dhoti", "Gold", "Garland"])
    bidx = {b["name"]: i for i, b in enumerate(bones)}

    def bw_single(name: str):
        i = bidx[name]
        return lambda _p, *_: [(i, 1.0)]

    def bw_torso(pos, *_):
        y = pos[1]
        anchors = [
            (0.95, bidx["Hips"]),
            (1.15, bidx["Spine"]),
            (1.32, bidx["Chest"]),
            (1.49, bidx["UpperChest"]),
            (1.62, bidx["Neck"]),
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
                w = [(i0, 1.0 - t), (i1, t)]
                # Broad shoulder pectoral blend
                if i1 == bidx["UpperChest"] and abs(pos[0]) > 0.14:
                    side_b = bidx["LeftShoulder"] if pos[0] < 0 else bidx["RightShoulder"]
                    sh_t = min(0.42, (abs(pos[0]) - 0.14) * 3.0)
                    return [(i0, (1.0 - t) * (1.0 - sh_t)), (i1, t * (1.0 - sh_t)), (side_b, sh_t)]
                return w
        return [(bidx["Hips"], 1.0)]

    # ------------------------------------------------------------------
    # 1. Muscular Vanara Torso & Neck (Submesh 0 - FurSkin, u in 0.04..0.46)
    # ------------------------------------------------------------------
    torso_profiles = [
        # (y, rx, rz, z_off)
        (0.94, 0.175, 0.125, 0.002),  # Hips
        (1.05, 0.168, 0.118, 0.008),  # Trim muscular waist
        (1.16, 0.178, 0.126, 0.012),  # Lower abs / obliques
        (1.28, 0.212, 0.146, 0.020),  # Ribcage expand
        (1.41, 0.242, 0.164, 0.026),  # Massive heroic pectorals & lats
        (1.52, 0.236, 0.146, 0.018),  # Broad shoulders / traps
        (1.59, 0.156, 0.112, 0.012),  # Thick muscular trapezius collar
        (1.64, 0.092, 0.088, 0.008),  # Neck base
        (1.72, 0.076, 0.078, 0.008),  # Neck top inside head
    ]
    torso_rings = []
    torso_uvs = []
    n_tor = 24
    for r_i, (py, rx, rz, zoff) in enumerate(torso_profiles):
        v = 0.12 + 0.78 * (r_i / (len(torso_profiles) - 1))
        ring = []
        uvs = []
        for j in range(n_tor):
            u_f = j / float(n_tor)
            ang = 2.0 * math.pi * u_f
            ca, sa = math.cos(ang), math.sin(ang)
            ax = abs(ca)
            # Pectoral & abdominal sculpting
            pec = 0.0
            if 1.32 <= py <= 1.50 and sa > 0.1:
                pec = 0.018 * sa * math.sin(min(1.0, ax * 1.4) * math.pi)
            if 1.08 <= py <= 1.28 and sa > 0.35:
                pec += 0.009 * sa * (0.6 + 0.4 * math.cos(ax * math.pi * 2.0))
            px = rx * ca
            pz = zoff + (rz + pec) * sa
            ring.append((px, py, pz))
            uvs.append((0.05 + 0.40 * abs(2.0 * u_f - 1.0), v))
        torso_rings.append(ring)
        torso_uvs.append(uvs)
    mb.add_tube(0, torso_rings, torso_uvs, bw_torso, closed_loop=True, cap_start=True, cap_end=False)

    # ------------------------------------------------------------------
    # 2. Symmetrical Non-Oval Vanara Head & Facial Sculpt (Submesh 0 - FurSkin, u in 0.50..1.00)
    # ------------------------------------------------------------------
    head_lat = 34
    head_lon = 48  # Divisible by 4 -> front center theta = pi/2 sits on exact j = 12!
    head_rings = []
    head_uvs = []
    for i in range(head_lat + 1):
        v_lat = i / float(head_lat)
        ring = []
        uvs = []
        for j in range(head_lon):
            theta = 2.0 * math.pi * (j / float(head_lon))
            pt = eval_hanuman_head_point(v_lat, theta)
            ca = math.cos(theta)
            sa = math.sin(theta)
            if sa >= 0.0:
                u = 0.75 + 0.21 * ca
            else:
                u = 0.965 if ca >= 0.0 else 0.535
            ring.append(pt)
            uvs.append((u, 0.04 + 0.92 * v_lat))
        head_rings.append(ring)
        head_uvs.append(uvs)

    def bw_head(pos, *_):
        if pos[1] >= 1.69:
            return [(bidx["Head"], 1.0)]
        t = max(0.0, min(1.0, (pos[1] - 1.63) / 0.06))
        return [(bidx["Neck"], 1.0 - t), (bidx["Head"], t)]

    mb.add_tube(0, head_rings, head_uvs, bw_head, closed_loop=True, cap_start=True, cap_end=True)

    # Symmetrical Detailed Vanara Ears (integrated outer pinna & lower lobe cleanly flanking head!)
    for sgn in (-1.0, 1.0):
        ear_x = sgn * 0.103
        mb.add_ellipsoid(
            0,
            (ear_x, 1.805, -0.004),
            (0.014, 0.026, 0.020),
            (0.56, 0.42, 0.62, 0.56),
            bw_single("Head"),
            lat_segs=8, lon_segs=10,
            rot_euler=(0.0, sgn * 16.0, sgn * -8.0),
        )
        mb.add_ellipsoid(
            0,
            (sgn * 0.106, 1.780, -0.002),
            (0.009, 0.010, 0.010),
            (0.56, 0.42, 0.62, 0.56),
            bw_single("Head"),
            lat_segs=6, lon_segs=8,
        )

    # ------------------------------------------------------------------
    # 3. Symmetrical Organic Curved Beard, Sideburns & Flowing Hair (Submesh 1 - HairBeard)
    # ------------------------------------------------------------------
    # Curved parametric horseshoe beard grid: r in [0..1] sweeps smoothly from inner cheek/chin border outward along jawline!
    beard_rings = []
    beard_uvs = []
    n_b_u = 28  # Around jaw from left temple -> chin -> right temple
    n_b_r = 7   # Radial depth from cheek/chin inner trim line -> outer jaw/underchin
    for ri in range(n_b_r):
        t_r = ri / float(n_b_r - 1)  # 0 = inner curved cheek edge, 1 = outer lower jawline & neck ruff
        ring = []
        uvs = []
        for j in range(n_b_u + 1):
            t_j = j / float(n_b_u)
            theta = math.pi * (1.06 - 1.12 * t_j)
            ax = abs(math.cos(theta))
            # Smooth U-shaped inner border of the beard:
            # At front chin center (ax=0): v_inner = 0.175 (right below lower lip).
            # Sweeping smoothly along cheek sideburn curve up to v_inner = 0.54 at ear (ax=1.0)!
            v_inner = 0.175 + 0.365 * (ax ** 1.45)
            v_outer = 0.045 + 0.145 * (ax ** 1.8)
            v_lat = v_inner * (1.0 - t_r) + v_outer * t_r

            pt = eval_hanuman_head_point(v_lat, theta)
            dx, dy, dz = pt[0], pt[1] - 1.808, pt[2] - 0.010
            dlen = max(1e-5, math.sqrt(dx * dx + dy * dy + dz * dz))
            # Flush bevel at inner hairline edge (0.002m), fuller plush beard along mid-jaw & chin (0.009..0.011m)
            plump = 0.002 + 0.0085 * math.sin(t_r * math.pi * 0.85)
            chin_taper = 0.008 * math.exp(-((ax) ** 2) / 0.16) * (t_r ** 1.5)
            bx = pt[0] + (dx / dlen) * plump
            by = pt[1] + (dy / dlen) * plump - chin_taper
            bz = pt[2] + (dz / dlen) * plump
            ring.append((bx, by, bz))
            uvs.append((t_j, t_r))
        beard_rings.append(ring)
        beard_uvs.append(uvs)
    mb.add_tube(1, beard_rings, beard_uvs, bw_head, closed_loop=False, cap_start=False, cap_end=False)

    # Flowing symmetrical chin beard thickness & sideburn locks
    for sgn in (-1.0, 1.0):
        # Sideburn & shoulder-draping wavy back locks
        mb.add_swept_tube(
            1,
            [
                (sgn * 0.088, 1.83, -0.025),
                (sgn * 0.102, 1.72, -0.048),
                (sgn * 0.118, 1.62, -0.068),
                (sgn * 0.132, 1.51, -0.072),
            ],
            [(0.028, 0.028), (0.036, 0.032), (0.042, 0.034), (0.024, 0.020)],
            (0.1, 0.1, 0.9, 0.9),
            lambda p, *_: [(bidx["Head"], 1.0)] if p[1] > 1.69 else (
                [(bidx["Neck"], 0.65), (bidx["Head"], 0.35)] if p[1] > 1.58 else [(bidx["UpperChest"], 0.7), (bidx["Neck"], 0.3)]
            ),
            n_seg=10, cap_start=True, cap_end=True,
        )

    # Symmetrical Back Hair Dome & Flowing Back Curtain
    back_hair_rings = []
    back_hair_uvs = []
    bh_levels = [
        (1.88, 0.088, 0.092, -0.015),
        (1.78, 0.098, 0.096, -0.028),
        (1.66, 0.106, 0.082, -0.056),
        (1.54, 0.128, 0.065, -0.082),
        (1.44, 0.112, 0.042, -0.096),
    ]
    for ri, (by, rx, rz, bz) in enumerate(bh_levels):
        ring = []
        uvs = []
        n_bh = 14
        for j in range(n_bh + 1):
            t_j = j / float(n_bh)
            # Back semicircle centered around theta = -pi/2 (-Z back): from -0.92*pi to -0.08*pi
            theta = math.pi * (-0.92 + 0.84 * t_j)
            ring.append((rx * math.cos(theta), by, bz + rz * math.sin(theta)))
            uvs.append((t_j, ri / (len(bh_levels) - 1)))
        back_hair_rings.append(ring)
        back_hair_uvs.append(uvs)
    mb.add_tube(
        1, back_hair_rings, back_hair_uvs,
        lambda p, *_: [(bidx["Head"], 1.0)] if p[1] > 1.68 else (
            [(bidx["Neck"], 0.7), (bidx["Head"], 0.3)] if p[1] > 1.58 else [(bidx["UpperChest"], 0.8), (bidx["Neck"], 0.2)]
        ),
        closed_loop=False, cap_start=False, cap_end=True,
    )

    # Forehead contoured dark hairline cuff cleanly above tilak (no z-fighting!)
    hl_rings = []
    hl_uvs = []
    for ri, (vy, r_off) in enumerate([(0.68, 0.008), (0.76, 0.011), (0.85, 0.010)]):
        ring = []
        uvs = []
        for j in range(17):
            t_j = j / 16.0
            theta = math.pi * (1.0 - t_j)
            pt = eval_hanuman_head_point(vy, theta)
            dx, dy, dz = pt[0], pt[1] - 1.815, pt[2] - 0.010
            dlen = max(1e-5, math.sqrt(dx * dx + dy * dy + dz * dz))
            # Subtle widow's peak dip in front center
            dip = -0.008 * math.exp(-((math.cos(theta)) ** 2) / 0.05) if ri == 0 else 0.0
            ring.append((pt[0] + dx / dlen * r_off, pt[1] + dy / dlen * r_off + dip, pt[2] + dz / dlen * r_off))
            uvs.append((t_j, ri * 0.5))
        hl_rings.append(ring)
        hl_uvs.append(uvs)
    mb.add_tube(1, hl_rings, hl_uvs, bw_single("Head"), closed_loop=False, cap_start=False, cap_end=False)

    # ------------------------------------------------------------------
    # 4. Ornate Golden Mukut Crown, Radial Halo & Kundala Earrings (Submesh 3 - Gold)
    # ------------------------------------------------------------------
    # Multi-tiered carved Mukut seated cleanly right above forehead Tilak (y = 1.855)
    crown_profiles = [
        (1.856, 0.098, 0.104, 0.010),
        (1.878, 0.106, 0.110, 0.010),
        (1.914, 0.090, 0.094, 0.010),
        (1.952, 0.074, 0.076, 0.010),
        (1.992, 0.056, 0.058, 0.010),
        (2.026, 0.026, 0.028, 0.010),
        (2.062, 0.032, 0.032, 0.010),  # Kalasha lotus pot bulge
        (2.100, 0.008, 0.008, 0.010),
        (2.132, 0.002, 0.002, 0.010),  # Spire tip
    ]
    c_rings = []
    c_uvs = []
    n_cr = 32
    for ri, (cy_p, rx, rz, cz_p) in enumerate(crown_profiles):
        ring = []
        uvs = []
        for j in range(n_cr):
            ang = 2.0 * math.pi * (j / float(n_cr))
            flute = 1.0 + 0.045 * math.cos(ang * 16.0) if 1 <= ri <= 5 else 1.0
            brow_arch = 0.012 * max(0.0, math.sin(ang)) if ri == 0 else 0.0
            ring.append((rx * flute * math.cos(ang), cy_p + brow_arch, cz_p + rz * flute * math.sin(ang)))
            uvs.append((0.15 + 0.45 * (j / float(n_cr)), 0.15 + 0.45 * (ri / (len(crown_profiles) - 1))))
        c_rings.append(ring)
        c_uvs.append(uvs)
    mb.add_tube(3, c_rings, c_uvs, bw_single("Head"), closed_loop=True, cap_start=True, cap_end=True)

    # Central ruby jewel medallion on front of crown
    mb.add_ellipsoid(
        3, (0.0, 1.902, 0.118), (0.018, 0.023, 0.012),
        (0.70, 0.70, 0.95, 0.95), bw_single("Head"), lat_segs=8, lon_segs=10,
    )
    # Flanking emerald/gold embossed bosses around crown
    for sgn in (-1.0, 1.0):
        mb.add_ellipsoid(
            3, (sgn * 0.056, 1.896, 0.104), (0.012, 0.015, 0.010),
            (0.20, 0.20, 0.50, 0.50), bw_single("Head"), lat_segs=6, lon_segs=8,
        )

    # Iconic Radial Golden Sun-Halo Ring behind Mukut crown
    halo_cx, halo_cy, halo_cz = 0.0, 1.908, -0.038
    halo_r_in, halo_r_out = 0.122, 0.144
    n_halo = 32
    halo_rings = [[], [], [], []]
    halo_uvs = [[], [], [], []]
    for j in range(n_halo):
        ang = 2.0 * math.pi * (j / float(n_halo))
        ca, sa = math.cos(ang), math.sin(ang)
        # Skip bottom ~80 deg where halo merges behind shoulders/neck
        ring_pts = [
            (halo_r_in * ca, halo_cy + halo_r_in * sa, halo_cz + 0.008),
            (halo_r_out * ca, halo_cy + halo_r_out * sa, halo_cz + 0.008),
            (halo_r_out * ca, halo_cy + halo_r_out * sa, halo_cz - 0.010),
            (halo_r_in * ca, halo_cy + halo_r_in * sa, halo_cz - 0.010),
        ]
        for k in range(4):
            halo_rings[k].append(ring_pts[k])
            halo_uvs[k].append((0.15 + 0.4 * (j / float(n_halo)), 0.15 + 0.1 * k))
    mb.add_tube(3, halo_rings, halo_uvs, bw_single("Head"), closed_loop=True, cap_start=False, cap_end=False)

    # 20 symmetrical golden sun-rays radiating around upper 270 deg of halo
    for k in range(21):
        ang = math.radians(-30.0 + 240.0 * (k / 20.0))
        ca, sa = math.cos(ang), math.sin(ang)
        p_base = (halo_r_out * ca, halo_cy + halo_r_out * sa, halo_cz - 0.001)
        p_tip = ((halo_r_out + 0.028) * ca, halo_cy + (halo_r_out + 0.028) * sa, halo_cz - 0.001)
        mb.add_swept_tube(
            3, [p_base, p_tip], [(0.008, 0.006), (0.002, 0.002)],
            (0.15, 0.15, 0.50, 0.50), bw_single("Head"), n_seg=5, cap_start=True, cap_end=True,
        )

    # Kundala Gold Earrings hanging symmetrically below both ears
    for sgn in (-1.0, 1.0):
        ex = sgn * 0.104
        mb.add_ellipsoid(
            3, (ex, 1.768, -0.002), (0.014, 0.018, 0.014),
            (0.12, 0.12, 0.52, 0.52), bw_single("Head"), lat_segs=6, lon_segs=8,
        )
        mb.add_ellipsoid(
            3, (ex, 1.744, -0.002), (0.010, 0.010, 0.010),
            (0.72, 0.72, 0.90, 0.90), bw_single("Head"), lat_segs=6, lon_segs=8,
        )

    # ------------------------------------------------------------------
    # 5. Muscular Furred Arms, Hands & Gold Armlets/Wristlets
    # ------------------------------------------------------------------
    for side in (-1.0, 1.0):
        prefix = "Left" if side < 0 else "Right"
        b_sh = bidx[f"{prefix}Shoulder"]
        b_ua = bidx[f"{prefix}UpperArm"]
        b_la = bidx[f"{prefix}LowerArm"]
        b_ha = bidx[f"{prefix}Hand"]
        b_th = bidx[f"{prefix}Thumb1"]
        b_in = bidx[f"{prefix}Index1"]

        def make_arm_bw(sh_i=b_sh, ua_i=b_ua, la_i=b_la, ha_i=b_ha):
            def _fn(pos, *_):
                ax = abs(pos[0])
                if ax < 0.24:
                    t = max(0.0, min(1.0, (ax - 0.14) / 0.10))
                    return [(sh_i, 1.0 - t), (ua_i, t)]
                if ax < 0.52:
                    t = max(0.0, min(1.0, (ax - 0.44) / 0.12))
                    return [(ua_i, 1.0 - t), (la_i, t)]
                if ax < 0.79:
                    t = max(0.0, min(1.0, (ax - 0.72) / 0.09))
                    return [(la_i, 1.0 - t), (ha_i, t)]
                return [(ha_i, 1.0)]
            return _fn

        arm_bw = make_arm_bw()
        # Muscular heroic arm tube from deltoid cap to palm wrist (along X axis)
        arm_stations = [
            # (ax, ry, rz)
            (0.15, 0.072, 0.068),  # Shoulder join
            (0.24, 0.082, 0.078),  # Massive rounded deltoid cap
            (0.37, 0.068, 0.066),  # Thick muscular bicep/tricep
            (0.49, 0.054, 0.052),  # Elbow joint
            (0.60, 0.058, 0.056),  # Forearm muscle bulge
            (0.74, 0.038, 0.036),  # Muscular wrist
            (0.80, 0.032, 0.042),  # Palm base
        ]
        arm_rings = []
        arm_uvs = []
        n_ar = 14
        for si, (ax_p, ry_a, rz_a) in enumerate(arm_stations):
            ring = []
            uvs = []
            for j in range(n_ar):
                ang = 2.0 * math.pi * (j / float(n_ar))
                ring.append((side * ax_p, 1.54 + ry_a * math.sin(ang), rz_a * math.cos(ang)))
                uvs.append((0.06 + 0.36 * (j / float(n_ar)), 0.15 + 0.70 * (si / (len(arm_stations) - 1))))
            arm_rings.append(ring)
            arm_uvs.append(uvs)
        mb.add_tube(0, arm_rings, arm_uvs, arm_bw, closed_loop=True, cap_start=True, cap_end=True)

        # Gold Gem-Studded Keyura Armlet around Bicep (ax = 0.33)
        mb.add_swept_tube(
            3,
            [(side * 0.305, 1.54, 0.0), (side * 0.355, 1.54, 0.0)],
            [(0.076, 0.074), (0.073, 0.071)],
            (0.10, 0.10, 0.55, 0.55), bw_single(f"{prefix}UpperArm"), n_seg=14,
        )
        # Central ruby crest on outer armlet
        mb.add_ellipsoid(
            3, (side * 0.33, 1.54, 0.076), (0.018, 0.022, 0.010),
            (0.70, 0.70, 0.92, 0.92), bw_single(f"{prefix}UpperArm"), lat_segs=6, lon_segs=8,
        )

        # Ornate Gold Wristlets / Bracelets (ax = 0.73..0.785)
        mb.add_swept_tube(
            3,
            [(side * 0.725, 1.54, 0.0), (side * 0.785, 1.54, 0.0)],
            [(0.044, 0.042), (0.042, 0.042)],
            (0.10, 0.10, 0.55, 0.55), bw_single(f"{prefix}Hand"), n_seg=12,
        )
        mb.add_ellipsoid(
            3, (side * 0.755, 1.54, 0.045), (0.012, 0.016, 0.008),
            (0.70, 0.70, 0.90, 0.90), bw_single(f"{prefix}Hand"), lat_segs=6, lon_segs=8,
        )

        # Palm & Sculpted 5 Fingers (Submesh 0 - FurSkin, warm hand skin)
        mb.add_ellipsoid(
            0, (side * 0.825, 1.538, 0.004), (0.042, 0.022, 0.044),
            (0.22, 0.40, 0.36, 0.55), bw_single(f"{prefix}Hand"), lat_segs=8, lon_segs=10,
        )
        # Thumb (+Z forward edge of palm)
        mb.add_swept_tube(
            0,
            [(side * 0.805, 1.530, 0.032), (side * 0.840, 1.522, 0.054), (side * 0.865, 1.518, 0.068)],
            [(0.013, 0.013), (0.011, 0.011), (0.008, 0.008)],
            (0.22, 0.40, 0.36, 0.55), bw_single(f"{prefix}Thumb1"), n_seg=6,
        )
        # 4 sculpted fingers along palm edge
        for f_k, f_z in enumerate([0.028, 0.009, -0.010, -0.028]):
            flen = 0.056 - 0.005 * abs(f_k - 1)
            fbone = f"{prefix}Index1" if f_k < 2 else f"{prefix}Hand"
            mb.add_swept_tube(
                0,
                [(side * 0.858, 1.538, f_z), (side * (0.858 + flen), 1.534, f_z)],
                [(0.010, 0.010), (0.007, 0.007)],
                (0.22, 0.40, 0.36, 0.55), bw_single(fbone), n_seg=6,
            )

    # ------------------------------------------------------------------
    # 6. Ornate Collar Necklace, Belt Buckle, Mala Garland & Sacred Janeu
    # ------------------------------------------------------------------
    # Multi-tiered Ornate Gold Layered Necklace (Kantha Haram) around traps/collarbone
    for ring_y, ring_rx, ring_rz, ring_r in [
        (1.622, 0.108, 0.104, 0.014),
        (1.586, 0.132, 0.124, 0.016),
    ]:
        neck_pts = []
        for k in range(21):
            ang = 2.0 * math.pi * (k / 20.0)
            dip = -0.028 * max(0.0, math.sin(ang)) ** 1.4
            neck_pts.append((ring_rx * math.cos(ang), ring_y + dip, 0.014 + ring_rz * math.sin(ang)))
        mb.add_swept_tube(
            3, neck_pts, [(ring_r, ring_r)] * len(neck_pts),
            (0.15, 0.15, 0.55, 0.55), bw_single("UpperChest"), n_seg=8, cap_start=False, cap_end=False,
        )
    mb.add_ellipsoid(
        3, (0.0, 1.528, 0.168), (0.024, 0.030, 0.012),
        (0.70, 0.70, 0.94, 0.94), bw_single("UpperChest"), lat_segs=8, lon_segs=10,
    )

    # Smooth White Sacred Thread (Janeu) hugging torso surface seamlessly
    janeu_pts = [
        (-0.130, 1.555, 0.03),
        (-0.065, 1.495, 0.165),
        (-0.005, 1.40, 0.194),
        (0.055, 1.27, 0.166),
        (0.110, 1.14, 0.128),
        (0.162, 1.02, 0.052),
        (0.168, 1.00, -0.045),
        (0.115, 1.08, -0.108),
        (0.035, 1.24, -0.124),
        (-0.045, 1.41, -0.138),
        (-0.095, 1.525, -0.092),
        (-0.130, 1.555, 0.03),
    ]
    mb.add_swept_tube(
        4, janeu_pts, [(0.007, 0.007)] * len(janeu_pts),
        (0.72, 0.10, 0.92, 0.90), bw_torso, n_seg=6, cap_start=False, cap_end=False,
    )

    # Lush 22-pt Smooth Curved Jasmine & Marigold Garland (Mala) clearing pectorals cleanly
    mala_spine = [
        (-0.112, 1.605, 0.000),
        (-0.132, 1.555, 0.108),
        (-0.138, 1.475, 0.178),
        (-0.128, 1.385, 0.198),
        (-0.108, 1.285, 0.186),
        (-0.084, 1.185, 0.172),
        (-0.058, 1.085, 0.162),
        (-0.032, 0.990, 0.158),
        (-0.012, 0.920, 0.160),
        (0.000, 0.895, 0.162),
        (0.012, 0.920, 0.160),
        (0.032, 0.990, 0.158),
        (0.058, 1.085, 0.162),
        (0.084, 1.185, 0.172),
        (0.108, 1.285, 0.186),
        (0.128, 1.385, 0.198),
        (0.138, 1.475, 0.178),
        (0.132, 1.555, 0.108),
        (0.112, 1.605, 0.000),
        (0.072, 1.612, -0.095),
        (0.000, 1.615, -0.114),
        (-0.072, 1.612, -0.095),
    ]
    n_m = len(mala_spine)
    m_rings, m_uvs = [], []
    n_ms = 10
    for mi in range(n_m + 1):
        p_cur = np.array(mala_spine[mi % n_m], dtype=np.float64)
        p_prv = np.array(mala_spine[(mi - 1) % n_m], dtype=np.float64)
        p_nxt = np.array(mala_spine[(mi + 1) % n_m], dtype=np.float64)
        tang = p_nxt - p_prv
        tang /= max(1e-6, np.linalg.norm(tang))
        up_ref = np.array([0.0, 0.0, 1.0]) if abs(tang[2]) < 0.85 else np.array([1.0, 0.0, 0.0])
        nrm = np.cross(up_ref, tang)
        nrm /= max(1e-6, np.linalg.norm(nrm))
        binrm = np.cross(tang, nrm)
        r_m = 0.025 + 0.004 * math.sin(mi * 1.8)
        ring, uvs = [], []
        for j in range(n_ms):
            ang = 2.0 * math.pi * (j / float(n_ms))
            pt_m = p_cur + (nrm * math.cos(ang) + binrm * math.sin(ang)) * r_m
            ring.append((float(pt_m[0]), float(pt_m[1]), float(pt_m[2])))
            uvs.append((0.05 + 0.50 * (j / float(n_ms)), (mi / float(n_m)) * 3.0))
        m_rings.append(ring)
        m_uvs.append(uvs)
    mb.add_tube(4, m_rings, m_uvs, bw_torso, closed_loop=True, cap_start=False, cap_end=False)
    # Bottom ceremonial flower tassel below waist loop of garland
    mb.add_ellipsoid(
        4, (0.0, 0.855, 0.168), (0.026, 0.036, 0.024),
        (0.05, 0.58, 0.55, 0.84), bw_single("Hips"), lat_segs=8, lon_segs=10,
    )
    mb.add_ellipsoid(
        4, (0.0, 0.805, 0.168), (0.022, 0.024, 0.022),
        (0.05, 0.10, 0.55, 0.45), bw_single("Hips"), lat_segs=8, lon_segs=10,
    )

    # Ornate Gold Belt & Embossed Central Buckle at Hips (y ~ 0.99)
    belt_pts = []
    for k in range(25):
        ang = 2.0 * math.pi * (k / 24.0)
        belt_pts.append((0.184 * math.cos(ang), 0.995, 0.008 + 0.132 * math.sin(ang)))
    mb.add_swept_tube(
        3, belt_pts, [(0.020, 0.022)] * len(belt_pts),
        (0.15, 0.15, 0.55, 0.55), bw_single("Hips"), n_seg=8, cap_start=False, cap_end=False,
    )
    mb.add_ellipsoid(
        3, (0.0, 0.988, 0.145), (0.036, 0.042, 0.016),
        (0.70, 0.70, 0.94, 0.94), bw_single("Hips"), lat_segs=8, lon_segs=10,
    )

    # ------------------------------------------------------------------
    # 7. Crimson Waist Sash, Saffron-Gold Pleated Dhoti & Muscular Legs/Feet
    # ------------------------------------------------------------------
    # Upper Crimson Waist Wrap (`Dhoti` submesh, u in 0.72..0.98)
    sash_levels = [
        (0.98, 0.186, 0.135),
        (0.90, 0.194, 0.142),
        (0.81, 0.200, 0.146),
        (0.74, 0.195, 0.140),
    ]
    s_rings, s_uvs = [], []
    n_sa = 24
    for ri, (sy, srx, srz) in enumerate(sash_levels):
        ring, uvs = [], []
        for j in range(n_sa):
            ang = 2.0 * math.pi * (j / float(n_sa))
            ring.append((srx * math.cos(ang), sy, 0.006 + srz * math.sin(ang)))
            uvs.append((0.72 + 0.26 * (j / float(n_sa)), 0.12 + 0.76 * (ri / (len(sash_levels) - 1))))
        s_rings.append(ring)
        s_uvs.append(uvs)
    mb.add_tube(2, s_rings, s_uvs, bw_single("Hips"), closed_loop=True, cap_start=True, cap_end=False)

    # Crimson central pleated front drape hanging between legs
    mb.add_swept_tube(
        2,
        [(0.0, 0.96, 0.134), (0.0, 0.80, 0.144), (0.0, 0.64, 0.128), (0.0, 0.56, 0.118)],
        [(0.056, 0.022), (0.068, 0.024), (0.074, 0.020), (0.066, 0.015)],
        (0.74, 0.12, 0.96, 0.88), bw_single("Hips"), n_seg=10,
    )

    # Golden-Yellow Pleated Dhoti Legs (from hip down to below calves, zari trim at bottom!) + Furred Ankles + Bare Feet
    for side in (-1.0, 1.0):
        prefix = "Left" if side < 0 else "Right"
        cx_leg = side * 0.118
        b_ul = bidx[f"{prefix}UpperLeg"]
        b_ll = bidx[f"{prefix}LowerLeg"]
        b_ft = bidx[f"{prefix}Foot"]

        def make_leg_bw(ul=b_ul, ll=b_ll, ft=b_ft):
            def _fn(pos, *_):
                y = pos[1]
                if y > 0.86:
                    t = max(0.0, min(1.0, (y - 0.86) / 0.10))
                    return [(ul, 1.0 - t), (bidx["Hips"], t)]
                if y > 0.48:
                    t = max(0.0, min(1.0, (0.58 - y) / 0.10))
                    return [(ul, 1.0 - t), (ll, t)] if y < 0.58 else [(ul, 1.0)]
                if y > 0.12:
                    t = max(0.0, min(1.0, (0.18 - y) / 0.06))
                    return [(ll, 1.0 - t), (ft, t)] if y < 0.18 else [(ll, 1.0)]
                return [(ft, 1.0)]
            return _fn

        leg_bw = make_leg_bw()

        # Pleated Saffron-Gold Dhoti trouser drape (tucked cleanly inside crimson waist sash even mid-stride)
        dhoti_levels = [
            (0.94, 0.070, 0.082, 0.98),
            (0.84, 0.088, 0.104, 0.88),
            (0.70, 0.104, 0.118, 0.68),
            (0.54, 0.102, 0.112, 0.46),
            (0.38, 0.088, 0.096, 0.24),
            (0.24, 0.070, 0.074, 0.03),  # Zari border at v < 0.13!
        ]
        d_rings, d_uvs = [], []
        n_dh = 18
        for py, rx_d, rz_d, v_c in dhoti_levels:
            ring, uvs = [], []
            for j in range(n_dh):
                ang = 2.0 * math.pi * (j / float(n_dh))
                pleat = 1.0 + 0.075 * math.sin(ang * 7.0)
                ring.append((cx_leg + rx_d * pleat * math.cos(ang), py, 0.008 + rz_d * pleat * math.sin(ang)))
                uvs.append((0.04 + 0.62 * (j / float(n_dh)), v_c))
            d_rings.append(ring)
            d_uvs.append(uvs)
        mb.add_tube(2, d_rings, d_uvs, leg_bw, closed_loop=True, cap_start=True, cap_end=True)

        # Furred Lower Ankle Shin overlapping foot top cleanly (y = 0.28 down to 0.052)
        ankle_levels = [
            (0.28, 0.056, 0.058),
            (0.18, 0.046, 0.048),
            (0.052, 0.042, 0.052),
        ]
        a_rings, a_uvs = [], []
        n_ak = 12
        for ai, (ay, arx, arz) in enumerate(ankle_levels):
            ring, uvs = [], []
            for j in range(n_ak):
                ang = 2.0 * math.pi * (j / float(n_ak))
                ring.append((cx_leg + arx * math.cos(ang), ay, arz * math.sin(ang)))
                uvs.append((0.06 + 0.36 * (j / float(n_ak)), 0.15 + 0.35 * ai))
            a_rings.append(ring)
            a_uvs.append(uvs)
        mb.add_tube(0, a_rings, a_uvs, leg_bw, closed_loop=True, cap_start=True, cap_end=True)

        # Golden Anklets (Nupura) at y = 0.145
        mb.add_swept_tube(
            3,
            [(cx_leg, 0.132, 0.0), (cx_leg, 0.165, 0.0)],
            [(0.052, 0.054), (0.053, 0.055)],
            (0.12, 0.12, 0.55, 0.55), bw_single(f"{prefix}Foot"), n_seg=12,
        )

        # Bare Muscular Foot & 5 Toes resting cleanly at y = 0.0
        mb.add_ellipsoid(
            0, (cx_leg, 0.036, 0.044), (0.048, 0.036, 0.095),
            (0.12, 0.20, 0.38, 0.55), bw_single(f"{prefix}Foot"), lat_segs=8, lon_segs=12,
        )
        # 5 distinct toes along forefoot front
        for tk in range(5):
            tx = cx_leg + side * (-0.032 + 0.016 * tk)
            tlen = 0.034 - 0.003 * tk
            mb.add_swept_tube(
                0,
                [(tx, 0.020, 0.120), (tx, 0.015, 0.120 + tlen)],
                [(0.011, 0.011), (0.008, 0.008)],
                (0.14, 0.22, 0.36, 0.50), bw_single(f"{prefix}Toes"), n_seg=6,
            )

    # ------------------------------------------------------------------
    # 8. Heroic Curved Tail (`Tail1 -> Tail2 -> Tail3 -> Tail4`, Submesh 0 - FurSkin)
    # ------------------------------------------------------------------
    tail_pts = [
        (0.0, 0.96, -0.12),
        (-0.04, 0.92, -0.22),
        (-0.11, 0.91, -0.35),
        (-0.18, 1.00, -0.45),
        (-0.23, 1.15, -0.49),
        (-0.26, 1.32, -0.46),
        (-0.25, 1.48, -0.38),
    ]
    tail_rad = [(0.030, 0.030), (0.028, 0.028), (0.026, 0.026), (0.024, 0.024), (0.022, 0.022), (0.020, 0.020), (0.024, 0.024)]

    def bw_tail(pos, *_):
        pz = pos[2]
        py = pos[1]
        if pz > -0.24:
            return [(bidx["Tail1"], 1.0)]
        if pz > -0.41 and py < 1.02:
            t = max(0.0, min(1.0, (-0.24 - pz) / 0.17))
            return [(bidx["Tail1"], 1.0 - t), (bidx["Tail2"], t)]
        if py < 1.24:
            t = max(0.0, min(1.0, (py - 0.94) / 0.30))
            return [(bidx["Tail2"], 1.0 - t), (bidx["Tail3"], t)]
        t = max(0.0, min(1.0, (py - 1.24) / 0.22))
        return [(bidx["Tail3"], 1.0 - t), (bidx["Tail4"], t)]

    mb.add_swept_tube(0, tail_pts, tail_rad, (0.08, 0.10, 0.42, 0.90), bw_tail, n_seg=10, cap_start=True, cap_end=True)
    # Plush furred tail tuft at tip
    mb.add_ellipsoid(
        0, (-0.25, 1.49, -0.37), (0.032, 0.036, 0.032),
        (0.08, 0.20, 0.40, 0.70), bw_single("Tail4"), lat_segs=8, lon_segs=10,
    )

    mb.compute_normals()
    return mb


# ---------------------------------------------------------------------------
# Separate Ornate Golden Gada (Mace) Mesh (Origin at Grip Center (0,0,0))
# ---------------------------------------------------------------------------

def build_gada_mesh() -> MeshBuilder:
    mb = MeshBuilder("HanumanGada_Mesh", ["GadaGold"])
    bw_root = lambda _p, *_: [(0, 1.0)]

    # 1. Fluted Golden Handle Shaft (y = -0.18 to +0.34) -> mapped to u < 0.45
    shaft_pts = [
        (-0.18, 0.011),
        (-0.16, 0.024),
        (-0.12, 0.017),
        (-0.07, 0.020),
        (0.00, 0.019),
        (0.09, 0.021),
        (0.19, 0.024),
        (0.28, 0.029),
        (0.32, 0.048),
        (0.36, 0.038),
    ]
    s_rings, s_uvs = [], []
    n_sh = 16
    for si, (sy, sr) in enumerate(shaft_pts):
        ring, uvs = [], []
        for j in range(n_sh):
            ang = 2.0 * math.pi * (j / float(n_sh))
            ring.append((sr * math.cos(ang), sy, sr * math.sin(ang)))
            uvs.append((0.05 + 0.36 * (j / float(n_sh)), 0.05 + 0.90 * (si / (len(shaft_pts) - 1))))
        s_rings.append(ring)
        s_uvs.append(uvs)
    mb.add_tube(0, s_rings, s_uvs, bw_root, closed_loop=True, cap_start=True, cap_end=True)

    # Raised decorative golden grip rings along shaft
    for ry, rr in [(-0.125, 0.022), (-0.05, 0.023), (0.06, 0.024), (0.24, 0.033)]:
        mb.add_swept_tube(
            0, [(0.0, ry - 0.009, 0.0), (0.0, ry + 0.009, 0.0)],
            [(rr, rr), (rr, rr)], (0.50, 0.20, 0.85, 0.45), bw_root, n_seg=14,
        )

    # 2. Balanced Heroic Melon-Fluted Spherical Golden Gada Head (y = +0.36 to +0.62) -> u >= 0.48
    head_cy = 0.485
    head_r_h = 0.114
    head_r_v = 0.124
    n_lat_g = 18
    n_lon_g = 24
    g_rings, g_uvs = [], []
    for i in range(n_lat_g + 1):
        v_g = i / float(n_lat_g)
        phi = (v_g - 0.5) * math.pi
        cphi, sphi = max(0.01, math.cos(phi)), math.sin(phi)
        ring, uvs = [], []
        for j in range(n_lon_g):
            ang = 2.0 * math.pi * (j / float(n_lon_g))
            rib = 1.0 + 0.075 * abs(math.cos(ang * 6.0)) * (cphi ** 0.7)
            eq_band = 0.010 if abs(v_g - 0.50) < 0.09 else 0.0
            r_cur = (head_r_h * cphi * rib) + eq_band * cphi
            ring.append((r_cur * math.cos(ang), head_cy + head_r_v * sphi, r_cur * math.sin(ang)))
            uvs.append((0.50 + 0.46 * (j / float(n_lon_g)), 0.06 + 0.88 * v_g))
        g_rings.append(ring)
        g_uvs.append(uvs)
    mb.add_tube(0, g_rings, g_uvs, bw_root, closed_loop=True, cap_start=True, cap_end=True)

    # 3. Crowned Lotus Kalasha Spire Top Finial (y = +0.60 to +0.73)
    fin_pts = [
        (0.60, 0.044),
        (0.625, 0.052),
        (0.645, 0.024),
        (0.672, 0.030),
        (0.698, 0.012),
        (0.730, 0.002),
    ]
    f_rings, f_uvs = [], []
    for fi, (fy, fr) in enumerate(fin_pts):
        ring, uvs = [], []
        for j in range(16):
            ang = 2.0 * math.pi * (j / 16.0)
            ring.append((fr * math.cos(ang), fy, fr * math.sin(ang)))
            uvs.append((0.52 + 0.40 * (j / 16.0), 0.15 + 0.70 * (fi / (len(fin_pts) - 1))))
        f_rings.append(ring)
        f_uvs.append(uvs)
    mb.add_tube(0, f_rings, f_uvs, bw_root, closed_loop=True, cap_start=True, cap_end=True)

    mb.compute_normals()
    return mb


# ---------------------------------------------------------------------------
# Animation Authoring (9 Clips Using Verified Unity LH Bone Conventions)
# ---------------------------------------------------------------------------

def build_hanuman_animations(bones: List[Dict]) -> List[Dict]:
    idx = {b["name"]: i for i, b in enumerate(bones)}
    parent_map = {b["name"]: (bones[b["parent"]]["name"] if b["parent"] >= 0 else None) for b in bones}
    full_path_map: Dict[str, str] = {}
    for b in bones:
        parts = []
        cur = b["name"]
        while cur is not None:
            parts.append(cur)
            cur = parent_map[cur]
        full_path_map[b["name"]] = "/".join(reversed(parts))

    def bake_clip(name: str, duration: float, loop: bool, n_samples: int, pose_fn) -> Dict:
        times = [duration * (i / float(n_samples - 1)) for i in range(n_samples)]
        rot_tracks_Euler: Dict[str, List[Tuple[float, float, float]]] = {}
        pos_tracks: Dict[str, List[Tuple[float, float, float]]] = {}

        for s_i in range(n_samples):
            nt = s_i / float(n_samples - 1)
            euler_map, pos_map = pose_fn(nt)
            for bname, erot in euler_map.items():
                rot_tracks_Euler.setdefault(bname, []).append(erot)
            for bname, dpos in pos_map.items():
                pos_tracks.setdefault(bname, []).append(dpos)

        rot_tracks_Quat = {}
        for bname, erots in rot_tracks_Euler.items():
            quats = [list(quat_from_euler_xyz(*e)) for e in erots]
            for k in range(1, len(quats)):
                dot = sum(quats[k - 1][c] * quats[k][c] for c in range(4))
                if dot < 0.0:
                    quats[k] = [-c for c in quats[k]]
            rot_tracks_Quat[full_path_map[bname]] = quats

        abs_pos_tracks = {}
        for bname, deltas in pos_tracks.items():
            base = bones[idx[bname]]["localPos"]
            abs_pos_tracks[full_path_map[bname]] = [
                [base[0] + d[0], base[1] + d[1], base[2] + d[2]] for d in deltas
            ]

        return {
            "name": name,
            "duration": duration,
            "loop": loop,
            "times": times,
            "rotTracks": rot_tracks_Quat,
            "posTracks": abs_pos_tracks,
        }

    # Note on Unity LH arm conventions:
    # Lower arm down: LeftUpperArm rz > 0 (+58), RightUpperArm rz < 0 (-58).
    # Swing lowered arm forward (+Z): rx < 0. Swing back (-Z): rx > 0.
    # Bend elbow forward: LeftLowerArm ry > 0, RightLowerArm ry < 0.

    # 1. Hanuman_Idle (heroic breathing stance, Gada in right hand resting down/angled, tail gently swaying)
    def pose_idle(t: float):
        br = math.sin(2.0 * math.pi * t)
        sw = math.sin(2.0 * math.pi * t + 0.7)
        e = {
            "Hips": (1.5, 0.0, 0.0),
            "Spine": (-1.0 + 1.0 * br, 0.0, 0.0),
            "Chest": (1.5 + 1.2 * br, 0.0, 0.0),
            "UpperChest": (-1.5 + 1.0 * br, 0.0, 0.0),
            "Neck": (1.5 - 0.8 * br, 0.0, 0.0),
            "Head": (1.0 - 0.8 * br, 2.0 * sw, 0.0),
            "LeftShoulder": (0.0, 2.0, 6.0),
            "LeftUpperArm": (-6.0, 6.0, 68.0 + 1.5 * br),
            "LeftLowerArm": (0.0, 24.0 + 3.0 * br, 0.0),
            "LeftHand": (0.0, 6.0, -8.0),
            "RightShoulder": (0.0, -2.0, -6.0),
            "RightUpperArm": (-14.0, -8.0, -64.0 - 1.5 * br),
            "RightLowerArm": (0.0, -36.0 - 3.0 * br, 0.0),
            "RightHand": (-8.0, -6.0, 12.0),
            "LeftUpperLeg": (-2.0, 2.0, -1.5),
            "LeftLowerLeg": (4.0, 0.0, 0.0),
            "RightUpperLeg": (-2.0, -2.0, 1.5),
            "RightLowerLeg": (4.0, 0.0, 0.0),
            "Tail1": (2.0 * sw, 8.0 * sw, 0.0),
            "Tail2": (3.0 * sw, 6.0 * sw, 0.0),
            "Tail3": (4.0 * br, 4.0 * sw, 0.0),
            "Tail4": (5.0 * br, 0.0, 0.0),
        }
        p = {"Hips": (0.0, 0.006 * br, 0.0)}
        return e, p

    # 2. Hanuman_Namaste (Devotional Anjali Mudra with vertical palms at heart, serene slight bow, matches reference image!)
    def pose_namaste(t: float):
        br = math.sin(2.0 * math.pi * t)
        e = {
            "Hips": (2.0, 0.0, 0.0),
            "Spine": (2.0 + 0.8 * br, 0.0, 0.0),
            "Chest": (3.0 + 1.0 * br, 0.0, 0.0),
            "UpperChest": (2.0 + 0.8 * br, 0.0, 0.0),
            "Neck": (4.0, 0.0, 0.0),
            "Head": (7.0 + 1.2 * br, 0.0, 0.0),
            # Symmetrical vertical Anjali Mudra palms pressed cleanly together at heart center (FK-solved)
            "LeftShoulder": (0.0, 22.0, 10.0),
            "LeftUpperArm": (-12.0, 40.0, 62.0),
            "LeftLowerArm": (0.0, 112.0, -8.0),
            "LeftHand": (60.0, -5.0, -45.0),
            "RightShoulder": (0.0, -22.0, -10.0),
            "RightUpperArm": (-12.0, -40.0, -62.0),
            "RightLowerArm": (0.0, -112.0, 8.0),
            "RightHand": (60.0, 5.0, 45.0),
            "LeftUpperLeg": (-2.0, 2.0, -1.0),
            "LeftLowerLeg": (4.0, 0.0, 0.0),
            "RightUpperLeg": (-2.0, -2.0, 1.0),
            "RightLowerLeg": (4.0, 0.0, 0.0),
            "Tail1": (2.0 * br, 4.0 * br, 0.0),
            "Tail2": (2.0 * br, 3.0 * br, 0.0),
            "Tail3": (3.0 * br, 0.0, 0.0),
            "Tail4": (4.0 * br, 0.0, 0.0),
        }
        p = {"Hips": (0.0, 0.005 * br, 0.0)}
        return e, p

    # 3. Hanuman_Walk (Heroic grounded stride with counter-rotating chest, swinging arms + swaying tail)
    def pose_walk(t: float):
        ang = 2.0 * math.pi * t
        s = math.sin(ang)
        c = math.cos(ang)
        e = {
            "Hips": (2.0, 5.0 * s, -2.5 * c),
            "Spine": (2.0, -4.0 * s, 2.0 * c),
            "Chest": (2.0, -5.0 * s, 0.0),
            "UpperChest": (1.0, -4.0 * s, 0.0),
            "Neck": (-2.0, 4.0 * s, 0.0),
            "Head": (-2.0, 4.0 * s, 0.0),
            "LeftUpperArm": (22.0 * s - 4.0, 4.0, 58.0),
            "LeftLowerArm": (0.0, 26.0 - 12.0 * min(0.0, s), 0.0),
            "LeftHand": (0.0, 6.0, 0.0),
            "RightUpperArm": (-20.0 * s - 12.0, -6.0, -54.0),
            "RightLowerArm": (0.0, -34.0 + 10.0 * max(0.0, s), 0.0),
            "RightHand": (-6.0, -6.0, 10.0),
            # Left leg forward when s > 0, right leg forward when s < 0
            "LeftUpperLeg": (-28.0 * s, 0.0, -1.0),
            "LeftLowerLeg": (max(2.0, 34.0 * c + 12.0) if s < 0 else max(2.0, 16.0 * (1.0 - c)), 0.0, 0.0),
            "LeftFoot": (12.0 * s, 0.0, 0.0),
            "RightUpperLeg": (28.0 * s, 0.0, 1.0),
            "RightLowerLeg": (max(2.0, -34.0 * c + 12.0) if s > 0 else max(2.0, 16.0 * (1.0 + c)), 0.0, 0.0),
            "RightFoot": (-12.0 * s, 0.0, 0.0),
            "Tail1": (6.0 * c, 12.0 * s, 0.0),
            "Tail2": (5.0 * s, 10.0 * c, 0.0),
            "Tail3": (8.0 * c, 0.0, 0.0),
            "Tail4": (8.0 * s, 0.0, 0.0),
        }
        p = {"Hips": (0.0, 0.022 * abs(c) - 0.015, 0.0)}
        return e, p

    # 4. Hanuman_Run (Powerful charging sprint leaning forward)
    def pose_run(t: float):
        ang = 2.0 * math.pi * t
        s = math.sin(ang)
        c = math.cos(ang)
        e = {
            "Hips": (10.0, 8.0 * s, -4.0 * c),
            "Spine": (8.0, -7.0 * s, 3.0 * c),
            "Chest": (8.0, -8.0 * s, 0.0),
            "UpperChest": (4.0, -6.0 * s, 0.0),
            "Neck": (-8.0, 6.0 * s, 0.0),
            "Head": (-10.0, 7.0 * s, 0.0),
            "LeftUpperArm": (38.0 * s - 10.0, 6.0, 52.0),
            "LeftLowerArm": (0.0, 68.0 - 18.0 * s, 0.0),
            "LeftHand": (0.0, 8.0, 0.0),
            "RightUpperArm": (-34.0 * s - 18.0, -6.0, -50.0),
            "RightLowerArm": (0.0, -52.0 + 16.0 * s, 0.0),
            "RightHand": (-8.0, -8.0, 14.0),
            "LeftUpperLeg": (-46.0 * s - 6.0, 0.0, -1.5),
            "LeftLowerLeg": (max(6.0, 56.0 * c + 24.0), 0.0, 0.0),
            "LeftFoot": (16.0 * s, 0.0, 0.0),
            "RightUpperLeg": (46.0 * s - 6.0, 0.0, 1.5),
            "RightLowerLeg": (max(6.0, -56.0 * c + 24.0), 0.0, 0.0),
            "RightFoot": (-16.0 * s, 0.0, 0.0),
            "Tail1": (-16.0 + 10.0 * c, 14.0 * s, 0.0),
            "Tail2": (-8.0 + 8.0 * s, 12.0 * c, 0.0),
            "Tail3": (10.0 * c, 0.0, 0.0),
            "Tail4": (12.0 * s, 0.0, 0.0),
        }
        p = {"Hips": (0.0, 0.045 * abs(c) - 0.032, 0.0)}
        return e, p

    # 5. Hanuman_Jump (Soaring Bajrangbali leap pose — one arm raised upward, chest proud, tucked knee)
    def pose_jump(t: float):
        arc = math.sin(math.pi * t)
        e = {
            "Hips": (4.0 * arc, 0.0, 0.0),
            "Spine": (-4.0 * arc, 0.0, 0.0),
            "Chest": (-6.0 * arc, 0.0, 0.0),
            "UpperChest": (-4.0 * arc, 0.0, 0.0),
            "Neck": (4.0 * arc, 0.0, 0.0),
            "Head": (4.0 * arc, 0.0, 0.0),
            # Left arm reaches forward/up in flight
            "LeftUpperArm": (-48.0 * arc - 6.0, 8.0, 44.0 - 24.0 * arc),
            "LeftLowerArm": (0.0, 32.0 + 28.0 * arc, 0.0),
            "LeftHand": (0.0, 0.0, 0.0),
            # Right arm holds Gada raised strongly
            "RightUpperArm": (-56.0 * arc - 10.0, -10.0, -48.0 + 18.0 * arc),
            "RightLowerArm": (0.0, -48.0 - 20.0 * arc, 0.0),
            "RightHand": (-10.0, -8.0, 12.0),
            "LeftUpperLeg": (-46.0 * arc, 0.0, -2.0),
            "LeftLowerLeg": (74.0 * arc, 0.0, 0.0),
            "LeftFoot": (22.0 * arc, 0.0, 0.0),
            "RightUpperLeg": (18.0 * arc, 0.0, 2.0),
            "RightLowerLeg": (24.0 * arc, 0.0, 0.0),
            "RightFoot": (16.0 * arc, 0.0, 0.0),
            "Tail1": (-18.0 * arc, 0.0, 0.0),
            "Tail2": (-14.0 * arc, 0.0, 0.0),
            "Tail3": (-8.0 * arc, 0.0, 0.0),
            "Tail4": (8.0 * arc, 0.0, 0.0),
        }
        p = {"Hips": (0.0, 0.06 * arc, 0.0)}
        return e, p

    # 6. Hanuman_Attack (Mighty overhead-to-ground Gada Smash!)
    def pose_attack(t: float):
        # Wind-up (0..0.38) -> Overhead Strike (0.38..0.64) -> Impact Follow-through (0.64..1.0)
        if t < 0.38:
            u = math.sin((t / 0.38) * 0.5 * math.pi)
            twist = -28.0 * u
            lean = -10.0 * u
            rua_rx = -112.0 * u
            rua_rz = -36.0 + 28.0 * u
            rla_ry = -54.0 * u
        elif t < 0.64:
            u = (t - 0.38) / 0.26
            u = u * u * (3.0 - 2.0 * u)
            twist = -28.0 + 54.0 * u
            lean = -10.0 + 28.0 * u
            rua_rx = -112.0 + 96.0 * u
            rua_rz = -8.0 - 44.0 * u
            rla_ry = -54.0 + 34.0 * u
        else:
            u = (t - 0.64) / 0.36
            twist = 26.0 * (1.0 - u)
            lean = 18.0 * (1.0 - u)
            rua_rx = -16.0 - 4.0 * u
            rua_rz = -52.0
            rla_ry = -20.0 - 14.0 * u

        e = {
            "Hips": (4.0, twist * 0.4, 0.0),
            "Spine": (lean * 0.4, twist * 0.4, 0.0),
            "Chest": (lean * 0.4, twist * 0.5, 0.0),
            "UpperChest": (lean * 0.3, twist * 0.3, 0.0),
            "Neck": (-lean * 0.4, -twist * 0.4, 0.0),
            "Head": (-lean * 0.4, -twist * 0.6, 0.0),
            "LeftUpperArm": (14.0, 10.0, 56.0),
            "LeftLowerArm": (0.0, 42.0, 0.0),
            "LeftHand": (0.0, 0.0, 0.0),
            "RightUpperArm": (rua_rx, -8.0, rua_rz),
            "RightLowerArm": (0.0, rla_ry, 0.0),
            "RightHand": (-14.0, -8.0, 12.0),
            "LeftUpperLeg": (-22.0, 4.0, -3.0),
            "LeftLowerLeg": (28.0, 0.0, 0.0),
            "RightUpperLeg": (18.0, -4.0, 3.0),
            "RightLowerLeg": (16.0, 0.0, 0.0),
            "Tail1": (-10.0, -14.0 * math.sin(t * math.pi), 0.0),
            "Tail2": (-8.0, 0.0, 0.0),
            "Tail3": (6.0, 0.0, 0.0),
            "Tail4": (8.0, 0.0, 0.0),
        }
        drop = -0.05 * math.sin(max(0.0, t - 0.35) / 0.65 * math.pi)
        p = {"Hips": (0.0, drop, 0.0)}
        return e, p

    # 7. Hanuman_Hit (Brief stagger recoil, quickly recovers)
    def pose_hit(t: float):
        st = math.sin(math.pi * t)
        e = {
            "Hips": (-4.0 * st, -8.0 * st, 0.0),
            "Spine": (-8.0 * st, -6.0 * st, 0.0),
            "Chest": (-10.0 * st, 0.0, 0.0),
            "UpperChest": (-6.0 * st, 0.0, 0.0),
            "Neck": (10.0 * st, 0.0, 0.0),
            "Head": (12.0 * st, 8.0 * st, 0.0),
            "LeftUpperArm": (-28.0 * st, 6.0, 56.0 - 12.0 * st),
            "LeftLowerArm": (0.0, 46.0 * st + 20.0, 0.0),
            "RightUpperArm": (-18.0 * st - 8.0, -6.0, -56.0),
            "RightLowerArm": (0.0, -34.0 - 14.0 * st, 0.0),
            "LeftUpperLeg": (-12.0 * st, 0.0, -2.0),
            "LeftLowerLeg": (18.0 * st, 0.0, 0.0),
            "RightUpperLeg": (8.0 * st, 0.0, 2.0),
            "RightLowerLeg": (14.0 * st, 0.0, 0.0),
            "Tail1": (12.0 * st, 0.0, 0.0),
            "Tail2": (8.0 * st, 0.0, 0.0),
            "Tail3": (0.0, 0.0, 0.0),
            "Tail4": (0.0, 0.0, 0.0),
        }
        p = {"Hips": (0.0, -0.04 * st, -0.04 * st)}
        return e, p

    # 8. Hanuman_Defeat (One-knee heroic kneel resting on Gada, reverent bowed head)
    def pose_defeat(t: float):
        u = min(1.0, t / 0.72)
        u = u * u * (3.0 - 2.0 * u)
        e = {
            "Hips": (10.0 * u, 0.0, 0.0),
            "Spine": (14.0 * u, 0.0, 0.0),
            "Chest": (12.0 * u, 0.0, 0.0),
            "UpperChest": (8.0 * u, 0.0, 0.0),
            "Neck": (12.0 * u, 0.0, 0.0),
            "Head": (18.0 * u, 0.0, 0.0),
            "LeftUpperArm": (-38.0 * u, 10.0, 52.0),
            "LeftLowerArm": (0.0, 68.0 * u + 20.0, 0.0),
            "RightUpperArm": (-28.0 * u - 10.0, -6.0, -50.0),
            "RightLowerArm": (0.0, -34.0, 0.0),
            "LeftUpperLeg": (-62.0 * u, 0.0, -3.0),
            "LeftLowerLeg": (82.0 * u, 0.0, 0.0),
            "RightUpperLeg": (28.0 * u, 0.0, 3.0),
            "RightLowerLeg": (74.0 * u, 0.0, 0.0),
            "Tail1": (10.0 * u, 0.0, 0.0),
            "Tail2": (8.0 * u, 0.0, 0.0),
            "Tail3": (0.0, 0.0, 0.0),
            "Tail4": (0.0, 0.0, 0.0),
        }
        p = {"Hips": (0.0, -0.34 * u, 0.0)}
        return e, p

    # 9. Hanuman_Victory (Triumphant Bajrangbali salute — Gada thrust skyward with chest raised!)
    def pose_victory(t: float):
        br = math.sin(2.0 * math.pi * t)
        e = {
            "Hips": (-2.0, 0.0, 0.0),
            "Spine": (-4.0, 0.0, 0.0),
            "Chest": (-5.0 + 1.5 * br, 0.0, 0.0),
            "UpperChest": (-4.0 + 1.0 * br, 0.0, 0.0),
            "Neck": (-3.0, 0.0, 0.0),
            "Head": (-6.0 + 1.5 * br, 0.0, 0.0),
            "LeftUpperArm": (-12.0, 8.0, 56.0),
            "LeftLowerArm": (0.0, 44.0, 0.0),
            "LeftHand": (0.0, 0.0, 0.0),
            # Right arm lifts Golden Gada triumphantly upward
            "RightUpperArm": (-18.0, -10.0, 42.0 + 3.0 * br),
            "RightLowerArm": (0.0, -28.0, 0.0),
            "RightHand": (-8.0, -8.0, 12.0),
            "LeftUpperLeg": (-8.0, 4.0, -2.0),
            "LeftLowerLeg": (12.0, 0.0, 0.0),
            "RightUpperLeg": (6.0, -4.0, 2.0),
            "RightLowerLeg": (8.0, 0.0, 0.0),
            "Tail1": (-6.0, 8.0 * br, 0.0),
            "Tail2": (-4.0, 6.0 * br, 0.0),
            "Tail3": (4.0 * br, 0.0, 0.0),
            "Tail4": (6.0 * br, 0.0, 0.0),
        }
        p = {"Hips": (0.0, 0.015 + 0.008 * br, 0.0)}
        return e, p

    return [
        bake_clip("Hanuman_Idle", 2.4, True, 25, pose_idle),
        bake_clip("Hanuman_Namaste", 2.4, True, 25, pose_namaste),
        bake_clip("Hanuman_Walk", 1.1, True, 25, pose_walk),
        bake_clip("Hanuman_Run", 0.72, True, 25, pose_run),
        bake_clip("Hanuman_Jump", 0.85, False, 19, pose_jump),
        bake_clip("Hanuman_Attack", 0.75, False, 21, pose_attack),
        bake_clip("Hanuman_Hit", 0.45, False, 13, pose_hit),
        bake_clip("Hanuman_Defeat", 1.25, False, 21, pose_defeat),
        bake_clip("Hanuman_Victory", 1.8, True, 25, pose_victory),
    ]


# ---------------------------------------------------------------------------
# Binary Export (HANU3D01)
# ---------------------------------------------------------------------------

def write_hanuman_binary_data(
    out_path: str,
    hanuman_mb: MeshBuilder,
    hanuman_bones: List[Dict],
    gada_mb: MeshBuilder,
    root_bones: List[Dict],
    animations: List[Dict],
) -> None:
    buf = bytearray()
    buf.extend(b"HANU3D01")
    buf.extend(struct.pack("<II", 2, len(animations)))

    # Mesh 0: Hanuman_Mesh + full rig
    _write_mesh_bin(buf, hanuman_mb, hanuman_bones)
    # Mesh 1: HanumanGada_Mesh + root bone
    _write_mesh_bin(buf, gada_mb, root_bones)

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

    hanuman_bones = build_hanuman_skeleton()
    root_bone = [{
        "name": "Root",
        "parent": -1,
        "localPos": [0, 0, 0],
        "localRot": [0, 0, 0, 1],
        "worldPos": [0, 0, 0],
        "invBindPose": [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1],
    }]

    hanuman_mb = build_hanuman_mesh(hanuman_bones)
    gada_mb = build_gada_mesh()

    validate_mesh(hanuman_mb, hanuman_bones)
    validate_mesh(gada_mb, root_bone)

    animations = build_hanuman_animations(hanuman_bones)
    print(f"Generated {len(animations)} Hanuman animations:", [a["name"] for a in animations])

    bytes_path = os.path.join(DATA_DIR, "Hanuman3DData.bytes")
    write_hanuman_binary_data(bytes_path, hanuman_mb, hanuman_bones, gada_mb, root_bone, animations)
    print(f"Saved Unity 3D binary data -> {bytes_path} ({os.path.getsize(bytes_path) / 1024:.1f} KB)")

    hanuman_tex_files = [
        os.path.join(TEX_DIR, "Hanuman_FurSkin.png"),
        os.path.join(TEX_DIR, "Hanuman_HairBeard.png"),
        os.path.join(TEX_DIR, "Hanuman_Dhoti.png"),
        os.path.join(TEX_DIR, "Hanuman_Gold.png"),
        os.path.join(TEX_DIR, "Hanuman_Garland.png"),
    ]
    gada_tex_file = os.path.join(TEX_DIR, "Hanuman_Gada.png")

    export_glb(
        os.path.join(EXPORT_DIR, "Hanuman.glb"),
        hanuman_mb, hanuman_bones, hanuman_tex_files,
        [0.0, 0.0, 0.05, 0.85, 0.0],
        [0.62, 0.72, 0.45, 0.25, 0.58],
        animations=animations,
    )
    export_glb(
        os.path.join(EXPORT_DIR, "HanumanGada.glb"),
        gada_mb, root_bone, [gada_tex_file],
        [0.88], [0.22],
    )
    print("Exported portable GLB models ->", EXPORT_DIR)

    hanuman_tex_imgs = [np.array(Image.open(p).convert("RGB")) for p in hanuman_tex_files]
    gada_tex_img = [np.array(Image.open(gada_tex_file).convert("RGB"))]
    h_idx = {b["name"]: i for i, b in enumerate(hanuman_bones)}
    anim_map = {a["name"]: a for a in animations}

    def render_hanuman_pose(
        filename: str,
        anim_obj: Dict = None,
        norm_t: float = 0.0,
        cam_pos=(0.0, 1.05, 3.6),
        look=(0.0, 1.02, 0.0),
        gada_mode: str = "hand",
    ):
        mats = eval_skeleton_world_mats(hanuman_bones, anim_obj, norm_t)
        pts = skin_mesh_positions(hanuman_mb, hanuman_bones, mats)
        batches = [(hanuman_mb, pts, hanuman_tex_imgs)]
        if gada_mode == "hand":
            gm = mats[h_idx["RightHandSocket"]] @ mat4_from_trs((0.0, 0.0, 0.0), quat_from_euler_xyz(86, 0, -14))
            g_pts = (gm @ np.column_stack([np.array(gada_mb.positions), np.ones(len(gada_mb.positions))]).T).T[:, :3]
            batches.append((gada_mb, g_pts, gada_tex_img))
        elif gada_mode == "shoulder":
            gm = mats[h_idx["ShoulderGadaSocket"]] @ mat4_from_trs((0.0, 0.04, 0.0), quat_from_euler_xyz(0, 0, 0))
            g_pts = (gm @ np.column_stack([np.array(gada_mb.positions), np.ones(len(gada_mb.positions))]).T).T[:, :3]
            batches.append((gada_mb, g_pts, gada_tex_img))
        render_preview(os.path.join(PREVIEW_DIR, filename), batches, cam_pos, look)

    # Face closeups (front, 3/4, side) to audit strict symmetry & non-oval Vanara face structure
    render_hanuman_pose("hanuman_01_face_front.png", anim_map["Hanuman_Idle"], 0.25, cam_pos=(0.0, 1.82, 0.72), look=(0.0, 1.81, 0.0), gada_mode="none")
    render_hanuman_pose("hanuman_02_face_3quarter.png", anim_map["Hanuman_Idle"], 0.25, cam_pos=(0.38, 1.84, 0.62), look=(0.0, 1.81, 0.0), gada_mode="none")
    render_hanuman_pose("hanuman_03_face_side.png", anim_map["Hanuman_Idle"], 0.25, cam_pos=(0.72, 1.82, 0.06), look=(0.0, 1.81, 0.0), gada_mode="none")

    # Full-body & animation previews
    render_hanuman_pose("hanuman_04_namaste.png", anim_map["Hanuman_Namaste"], 0.25, cam_pos=(0.0, 1.08, 3.35), look=(0.0, 1.04, 0.0), gada_mode="shoulder")
    render_hanuman_pose("hanuman_05_front_idle.png", anim_map["Hanuman_Idle"], 0.25, cam_pos=(0.0, 1.08, 3.45), look=(0.0, 1.04, 0.0), gada_mode="hand")
    render_hanuman_pose("hanuman_06_back.png", anim_map["Hanuman_Idle"], 0.25, cam_pos=(0.0, 1.12, -3.45), look=(0.0, 1.04, 0.0), gada_mode="hand")
    render_hanuman_pose("hanuman_07_walk.png", anim_map["Hanuman_Walk"], 0.25, cam_pos=(2.35, 1.08, 2.35), look=(0.0, 1.02, 0.0), gada_mode="hand")
    render_hanuman_pose("hanuman_08_attack.png", anim_map["Hanuman_Attack"], 0.45, cam_pos=(2.25, 1.18, 2.50), look=(0.0, 1.08, 0.0), gada_mode="hand")
    render_hanuman_pose("hanuman_09_victory.png", anim_map["Hanuman_Victory"], 0.25, cam_pos=(1.35, 1.12, 2.95), look=(0.0, 1.12, 0.0), gada_mode="hand")
    print("Rendered Hanuman verification previews ->", PREVIEW_DIR)


if __name__ == "__main__":
    main()
