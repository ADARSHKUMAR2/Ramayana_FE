#!/usr/bin/env python3
"""
Procedural 3D Sculpting, Rigging, Skinning, Animation, and Export Pipeline
for Lord Lakshmana, Bow, Arrow, and Quiver (Project Ayodhya).

Outputs:
  1. Assets/Art/Characters/Lakshmana/Data/Lakshmana3DData.bytes  (consumed by Unity Editor builder)
  2. 3DExports/Lakshmana/{Lakshmana,LakshmanaBow,LakshmanaArrow,LakshmanaQuiver}.glb (portable glTF 2.0)
  3. Tools/previews/lakshmana_*.png (multi-angle & pose visual verification renders)
"""

import json
import math
import os
import struct
from typing import Dict, List, Tuple
import numpy as np
from PIL import Image


ROOT_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TEX_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Characters", "Lakshmana", "Textures")
DATA_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Characters", "Lakshmana", "Data")
EXPORT_DIR = os.path.join(ROOT_DIR, "3DExports", "Lakshmana")
PREVIEW_DIR = os.path.join(ROOT_DIR, "Tools", "previews")


# ---------------------------------------------------------------------------
# Math helpers (Unity Left-Handed: +X Right, +Y Up, +Z Forward)
# ---------------------------------------------------------------------------

def quat_from_euler_xyz(rx_deg: float, ry_deg: float, rz_deg: float) -> Tuple[float, float, float, float]:
    """Quaternion (x, y, z, w) matching Unity Transform.localEulerAngles (Y*X*Z)."""
    rx = math.radians(rx_deg) * 0.5
    ry = math.radians(ry_deg) * 0.5
    rz = math.radians(rz_deg) * 0.5
    cx, sx = math.cos(rx), math.sin(rx)
    cy, sy = math.cos(ry), math.sin(ry)
    cz, sz = math.cos(rz), math.sin(rz)
    w = cy * cx * cz + sy * sx * sz
    x = cy * sx * cz + sy * cx * sz
    y = sy * cx * cz - cy * sx * sz
    z = cy * cx * sz - sy * sx * cz
    n = math.sqrt(x * x + y * y + z * z + w * w)
    return (x / n, y / n, z / n, w / n)


def mat4_from_trs(pos: Tuple[float, float, float], quat: Tuple[float, float, float, float]) -> np.ndarray:
    x, y, z, w = quat
    xx, yy, zz = x * x, y * y, z * z
    xy, xz, yz = x * y, x * z, y * z
    wx, wy, wz = w * x, w * y, w * z
    m = np.eye(4, dtype=np.float64)
    m[0, 0] = 1.0 - 2.0 * (yy + zz)
    m[0, 1] = 2.0 * (xy - wz)
    m[0, 2] = 2.0 * (xz + wy)
    m[1, 0] = 2.0 * (xy + wz)
    m[1, 1] = 1.0 - 2.0 * (xx + zz)
    m[1, 2] = 2.0 * (yz - wx)
    m[2, 0] = 2.0 * (xz - wy)
    m[2, 1] = 2.0 * (yz + wx)
    m[2, 2] = 1.0 - 2.0 * (xx + yy)
    m[0, 3], m[1, 3], m[2, 3] = pos
    return m


# ---------------------------------------------------------------------------
# Mesh Builder (Left-Handed Unity Winding + Mirrored Symmetry Quad Triangulation)
# ---------------------------------------------------------------------------

class MeshBuilder:
    """Multi-submesh builder with skin weights (up to 4 bone influences per vertex)."""

    def __init__(self, name: str, submesh_names: List[str]):
        self.name = name
        self.submesh_names = submesh_names
        self.positions: List[Tuple[float, float, float]] = []
        self.normals: List[Tuple[float, float, float]] = []
        self.uvs: List[Tuple[float, float]] = []
        self.weights: List[List[Tuple[int, float]]] = []
        self.submeshes: List[List[int]] = [[] for _ in submesh_names]

    def add_vertex(
        self,
        pos: Tuple[float, float, float],
        uv: Tuple[float, float],
        bone_weights: List[Tuple[int, float]],
        normal: Tuple[float, float, float] = (0.0, 1.0, 0.0),
    ) -> int:
        idx = len(self.positions)
        self.positions.append((float(pos[0]), float(pos[1]), float(pos[2])))
        self.normals.append((float(normal[0]), float(normal[1]), float(normal[2])))
        self.uvs.append((float(uv[0]), float(uv[1])))
        clean = [(int(b), float(w)) for b, w in bone_weights if w > 1e-5]
        if not clean:
            clean = [(0, 1.0)]
        clean.sort(key=lambda x: -x[1])
        clean = clean[:4]
        total = sum(w for _, w in clean)
        clean = [(b, w / total) for b, w in clean]
        self.weights.append(clean)
        return idx

    def add_tri(self, submesh: int, i0: int, i1: int, i2: int) -> None:
        self.submeshes[submesh].extend([i0, i1, i2])

    def add_quad(self, submesh: int, i0: int, i1: int, i2: int, i3: int, alt_diag: bool = False) -> None:
        if not alt_diag:
            self.submeshes[submesh].extend([i0, i1, i2, i0, i2, i3])
        else:
            self.submeshes[submesh].extend([i0, i1, i3, i1, i2, i3])

    def add_tube(
        self,
        submesh: int,
        rings: List[List[Tuple[float, float, float]]],
        ring_uvs: List[List[Tuple[float, float]]],
        weight_fn,
        closed_loop: bool = True,
        cap_start: bool = False,
        cap_end: bool = False,
        mirror_symmetry: bool = False,
    ) -> None:
        ring_indices: List[List[int]] = []
        n_rings = len(rings)
        n_seg = len(rings[0])
        for r_idx in range(n_rings):
            row = []
            for s_idx in range(n_seg):
                p = rings[r_idx][s_idx]
                uv = ring_uvs[r_idx][s_idx]
                bw = weight_fn(p, r_idx, s_idx)
                row.append(self.add_vertex(p, uv, bw))
            ring_indices.append(row)

        p00 = np.array(rings[0][0])
        p10 = np.array(rings[0][1 % n_seg])
        p01 = np.array(rings[1][0])
        # Compute center radially from ring 0 + ring 1 so long tubes never flip from axial center offset
        ring_center = 0.5 * (np.mean(rings[0], axis=0) + np.mean(rings[1], axis=0))
        outward_est = ((p00 + p10 + p01) / 3.0) - ring_center
        cross_a = np.cross(p01 - p00, p10 - p00)
        flip = np.dot(cross_a, outward_est) < 0.0

        seg_count = n_seg if closed_loop else n_seg - 1
        for r in range(n_rings - 1):
            for s in range(seg_count):
                s_next = (s + 1) % n_seg
                a = ring_indices[r][s]
                b = ring_indices[r + 1][s]
                c = ring_indices[r + 1][s_next]
                d = ring_indices[r][s_next]
                alt = False
                if mirror_symmetry:
                    mid_x = 0.5 * (rings[r][s][0] + rings[r][s_next][0])
                    alt = mid_x < 0.0
                if not flip:
                    self.add_quad(submesh, a, b, c, d, alt_diag=alt)
                else:
                    self.add_quad(submesh, a, d, c, b, alt_diag=alt)

        if cap_start and closed_loop:
            c_pos = tuple(np.mean(rings[0], axis=0))
            c_uv = ring_uvs[0][len(ring_uvs[0]) // 4]
            c_idx = self.add_vertex(c_pos, c_uv, weight_fn(c_pos, 0, 0))
            for s in range(n_seg):
                s_next = (s + 1) % n_seg
                if not flip:
                    self.add_tri(submesh, c_idx, ring_indices[0][s], ring_indices[0][s_next])
                else:
                    self.add_tri(submesh, c_idx, ring_indices[0][s_next], ring_indices[0][s])

        if cap_end and closed_loop:
            last = n_rings - 1
            c_pos = tuple(np.mean(rings[last], axis=0))
            c_uv = ring_uvs[last][len(ring_uvs[last]) // 4]
            c_idx = self.add_vertex(c_pos, c_uv, weight_fn(c_pos, last, 0))
            for s in range(n_seg):
                s_next = (s + 1) % n_seg
                if not flip:
                    self.add_tri(submesh, c_idx, ring_indices[last][s_next], ring_indices[last][s])
                else:
                    self.add_tri(submesh, c_idx, ring_indices[last][s], ring_indices[last][s_next])

    def add_ellipsoid(
        self,
        submesh: int,
        center: Tuple[float, float, float],
        radii: Tuple[float, float, float],
        uv_box: Tuple[float, float, float, float],
        weight_fn,
        lat_segs: int = 10,
        lon_segs: int = 14,
        rot_euler: Tuple[float, float, float] = (0.0, 0.0, 0.0),
    ) -> None:
        cx, cy, cz = center
        rx, ry, rz = radii
        u0, v0, u1, v1 = uv_box
        rot_m = mat4_from_trs((0, 0, 0), quat_from_euler_xyz(*rot_euler))[:3, :3]
        rings = []
        ring_uvs = []
        for i in range(lat_segs + 1):
            phi = -math.pi * 0.5 + math.pi * (i / float(lat_segs))
            if i == 0:
                phi += 0.02
            elif i == lat_segs:
                phi -= 0.02
            cp, sp = math.cos(phi), math.sin(phi)
            ring = []
            uv_row = []
            for j in range(lon_segs):
                theta = 2.0 * math.pi * (j / float(lon_segs))
                lx = rx * cp * math.cos(theta)
                ly = ry * sp
                lz = rz * cp * math.sin(theta)
                pt = rot_m @ np.array([lx, ly, lz])
                ring.append((cx + pt[0], cy + pt[1], cz + pt[2]))
                u = u0 + (u1 - u0) * (j / float(lon_segs))
                v = v0 + (v1 - v0) * (i / float(lat_segs))
                uv_row.append((u, v))
            rings.append(ring)
            ring_uvs.append(uv_row)
        self.add_tube(submesh, rings, ring_uvs, weight_fn, closed_loop=True, cap_start=True, cap_end=True)

    def add_swept_tube(
        self,
        submesh: int,
        spine_pts: List[Tuple[float, float, float]],
        radii_xy: List[Tuple[float, float]],
        uv_box: Tuple[float, float, float, float],
        weight_fn,
        n_seg: int = 10,
        cap_start: bool = True,
        cap_end: bool = True,
    ) -> None:
        u0, v0, u1, v1 = uv_box
        rings = []
        ring_uvs = []
        n_pts = len(spine_pts)
        prev_n = np.array([0.0, 0.0, 1.0])
        for i, p in enumerate(spine_pts):
            if i == 0:
                t = np.array(spine_pts[1]) - np.array(spine_pts[0])
            elif i == n_pts - 1:
                t = np.array(spine_pts[-1]) - np.array(spine_pts[-2])
            else:
                t = np.array(spine_pts[i + 1]) - np.array(spine_pts[i - 1])
            tn = np.linalg.norm(t)
            t = t / tn if tn > 1e-6 else np.array([0.0, 1.0, 0.0])

            ref = np.array([0.0, 0.0, 1.0]) if abs(t[2]) < 0.85 else np.array([1.0, 0.0, 0.0])
            b = np.cross(t, ref)
            bn = np.linalg.norm(b)
            b = b / bn if bn > 1e-6 else prev_n
            n = np.cross(b, t)
            n = n / np.linalg.norm(n)
            prev_n = n

            rx, ry = radii_xy[i]
            ring = []
            uv_row = []
            v = v0 + (v1 - v0) * (i / float(max(1, n_pts - 1)))
            for j in range(n_seg):
                ang = 2.0 * math.pi * (j / float(n_seg))
                offset = b * (rx * math.cos(ang)) + n * (ry * math.sin(ang))
                ring.append((p[0] + offset[0], p[1] + offset[1], p[2] + offset[2]))
                u = u0 + (u1 - u0) * (j / float(n_seg))
                uv_row.append((u, v))
            rings.append(ring)
            ring_uvs.append(uv_row)

        self.add_tube(submesh, rings, ring_uvs, weight_fn, closed_loop=True, cap_start=cap_start, cap_end=cap_end)

    def add_box(
        self,
        submesh: int,
        center: Tuple[float, float, float],
        size: Tuple[float, float, float],
        uv_box: Tuple[float, float, float, float],
        weight_fn,
        rot_euler: Tuple[float, float, float] = (0.0, 0.0, 0.0),
    ) -> None:
        hx, hy, hz = size[0] * 0.5, size[1] * 0.5, size[2] * 0.5
        rot_m = mat4_from_trs((0, 0, 0), quat_from_euler_xyz(*rot_euler))[:3, :3]
        u0, v0, u1, v1 = uv_box
        faces = [
            ((-hx, -hy, hz), (-hx, hy, hz), (hx, hy, hz), (hx, -hy, hz)),
            ((hx, -hy, -hz), (hx, hy, -hz), (-hx, hy, -hz), (-hx, -hy, -hz)),
            ((hx, -hy, hz), (hx, hy, hz), (hx, hy, -hz), (hx, -hy, -hz)),
            ((-hx, -hy, -hz), (-hx, hy, -hz), (-hx, hy, hz), (-hx, -hy, hz)),
            ((-hx, hy, hz), (-hx, hy, -hz), (hx, hy, -hz), (hx, hy, hz)),
            ((-hx, -hy, -hz), (-hx, -hy, hz), (hx, -hy, hz), (hx, -hy, -hz)),
        ]
        face_normals = [(0, 0, 1), (0, 0, -1), (1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0)]
        for f_pts, f_n in zip(faces, face_normals):
            p0 = np.array(f_pts[0])
            p1 = np.array(f_pts[1])
            p2 = np.array(f_pts[2])
            if np.dot(np.cross(p1 - p0, p2 - p0), np.array(f_n)) < 0:
                f_pts = (f_pts[0], f_pts[3], f_pts[2], f_pts[1])
            uvs = [(u0, v0), (u0, v1), (u1, v1), (u1, v0)]
            idxs = []
            for lp, uv in zip(f_pts, uvs):
                wp = rot_m @ np.array(lp) + np.array(center)
                wp_t = (float(wp[0]), float(wp[1]), float(wp[2]))
                idxs.append(self.add_vertex(wp_t, uv, weight_fn(wp_t)))
            self.add_quad(submesh, *idxs)

    def compute_normals(self) -> None:
        acc = np.zeros((len(self.positions), 3), dtype=np.float64)
        pos = np.array(self.positions, dtype=np.float64)
        for tris in self.submeshes:
            for i in range(0, len(tris), 3):
                i0, i1, i2 = tris[i], tris[i + 1], tris[i + 2]
                v0, v1, v2 = pos[i0], pos[i1], pos[i2]
                n = np.cross(v1 - v0, v2 - v0)
                acc[i0] += n
                acc[i1] += n
                acc[i2] += n
        lens = np.linalg.norm(acc, axis=1, keepdims=True)
        lens = np.where(lens < 1e-8, 1.0, lens)
        acc = acc / lens
        self.normals = [(float(n[0]), float(n[1]), float(n[2])) for n in acc]

    def total_triangles(self) -> int:
        return sum(len(s) // 3 for s in self.submeshes)


# ---------------------------------------------------------------------------
# Skeleton Definitions (Identical 27-Bone Humanoid + Weapon Rig to Lord Rama)
# ---------------------------------------------------------------------------

def build_lakshmana_skeleton() -> List[Dict]:
    """27-bone Humanoid-compatible skeleton matching Lord Rama 1:1 so all animations work identically."""
    raw = [
        ("Hips", None, (0.0, 0.94, 0.0), (0, 0, 0)),
        ("Spine", "Hips", (0.0, 1.07, 0.0), (0, 0, 0)),
        ("Chest", "Spine", (0.0, 1.23, 0.0), (0, 0, 0)),
        ("UpperChest", "Chest", (0.0, 1.38, 0.0), (0, 0, 0)),
        ("Neck", "UpperChest", (0.0, 1.50, 0.0), (0, 0, 0)),
        ("Head", "Neck", (0.0, 1.58, 0.0), (0, 0, 0)),

        # Left Arm (-X)
        ("LeftShoulder", "UpperChest", (-0.07, 1.42, 0.0), (0, 0, 0)),
        ("LeftUpperArm", "LeftShoulder", (-0.18, 1.42, 0.0), (0, 0, 0)),
        ("LeftLowerArm", "LeftUpperArm", (-0.44, 1.42, 0.0), (0, 0, 0)),
        ("LeftHand", "LeftLowerArm", (-0.68, 1.42, 0.0), (0, 0, 0)),
        ("LeftThumb1", "LeftHand", (-0.70, 1.41, 0.03), (0, 0, 0)),
        ("LeftIndex1", "LeftHand", (-0.75, 1.42, 0.02), (0, 0, 0)),
        ("BowHandSocket", "LeftHand", (-0.735, 1.415, 0.015), (0, -90, 0)),

        # Right Arm (+X)
        ("RightShoulder", "UpperChest", (0.07, 1.42, 0.0), (0, 0, 0)),
        ("RightUpperArm", "RightShoulder", (0.18, 1.42, 0.0), (0, 0, 0)),
        ("RightLowerArm", "RightUpperArm", (0.44, 1.42, 0.0), (0, 0, 0)),
        ("RightHand", "RightLowerArm", (0.68, 1.42, 0.0), (0, 0, 0)),
        ("RightThumb1", "RightHand", (0.70, 1.41, 0.03), (0, 0, 0)),
        ("RightIndex1", "RightHand", (0.75, 1.42, 0.02), (0, 0, 0)),
        ("ArrowDrawSocket", "RightHand", (0.735, 1.415, 0.015), (0, 0, 0)),

        # Back Quiver & Secondary Cloth Hierarchy (matches Rama's exact bone paths)
        ("QuiverBackSocket", "UpperChest", (0.10, 1.32, -0.170), (14, 175, -26)),
        ("CapeUpper", "UpperChest", (0.0, 1.38, -0.13), (0, 0, 0)),
        ("CapeMid", "CapeUpper", (0.0, 1.05, -0.16), (0, 0, 0)),
        ("CapeLower", "CapeMid", (0.0, 0.68, -0.18), (0, 0, 0)),

        # Left Leg (-X)
        ("LeftUpperLeg", "Hips", (-0.095, 0.90, 0.0), (0, 0, 0)),
        ("LeftLowerLeg", "LeftUpperLeg", (-0.095, 0.49, 0.0), (0, 0, 0)),
        ("LeftFoot", "LeftLowerLeg", (-0.095, 0.07, 0.0), (0, 0, 0)),
        ("LeftToes", "LeftFoot", (-0.095, 0.02, 0.11), (0, 0, 0)),

        # Right Leg (+X)
        ("RightUpperLeg", "Hips", (0.095, 0.90, 0.0), (0, 0, 0)),
        ("RightLowerLeg", "RightUpperLeg", (0.095, 0.49, 0.0), (0, 0, 0)),
        ("RightFoot", "RightLowerLeg", (0.095, 0.07, 0.0), (0, 0, 0)),
        ("RightToes", "RightFoot", (0.095, 0.02, 0.11), (0, 0, 0)),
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


def build_bow_skeleton() -> List[Dict]:
    """4-bone composite bow rig matching Lord Rama 1:1."""
    raw = [
        ("Bow_Root", None, (0.0, 0.0, 0.0)),
        ("Bow_UpperLimb", "Bow_Root", (0.0, 0.16, 0.0)),
        ("Bow_LowerLimb", "Bow_Root", (0.0, -0.16, 0.0)),
        ("Bow_StringMid", "Bow_Root", (0.0, 0.0, -0.165)),
    ]
    bones = []
    idx_map = {}
    for idx, (name, parent, wpos) in enumerate(raw):
        idx_map[name] = idx
        p_idx = idx_map[parent] if parent is not None else -1
        lpos = wpos if parent is None else tuple(wpos[k] - bones[p_idx]["worldPos"][k] for k in range(3))
        inv_bind = np.linalg.inv(mat4_from_trs(wpos, (0, 0, 0, 1)))
        bones.append({
            "name": name,
            "parent": p_idx,
            "localPos": [float(v) for v in lpos],
            "localRot": [0.0, 0.0, 0.0, 1.0],
            "worldPos": [float(v) for v in wpos],
            "invBindPose": [float(v) for v in inv_bind.T.flatten()],
        })
    return bones


# ---------------------------------------------------------------------------
# Sculpt Lord Lakshmana Mesh (Symmetrical Non-Oval Face + Reference Outfit)
# ---------------------------------------------------------------------------

def smoothstep(edge0: float, edge1: float, x: float) -> float:
    t = max(0.0, min(1.0, (x - edge0) / max(1e-6, edge1 - edge0)))
    return t * t * (3.0 - 2.0 * t)


def build_lakshmana_mesh(bones: List[Dict]) -> MeshBuilder:
    b_idx = {b["name"]: i for i, b in enumerate(bones)}
    # Submeshes: 0=Skin, 1=Hair, 2=Dhoti, 3=Angavastram, 4=Ornaments
    mb = MeshBuilder(
        "Lakshmana_Mesh",
        ["Lakshmana_Skin", "Lakshmana_Hair", "Lakshmana_Dhoti", "Lakshmana_Angavastram", "Lakshmana_Ornaments"],
    )

    def w_torso(p, *_):
        y = p[1]
        if y < 1.02:
            return [(b_idx["Hips"], 0.7), (b_idx["Spine"], 0.3)]
        if y < 1.16:
            t = (y - 1.02) / 0.14
            return [(b_idx["Hips"], (1 - t) * 0.4), (b_idx["Spine"], 0.6)]
        if y < 1.32:
            t = (y - 1.16) / 0.16
            return [(b_idx["Spine"], 1 - t), (b_idx["Chest"], t)]
        if y < 1.46:
            t = (y - 1.32) / 0.14
            return [(b_idx["Chest"], 1 - t), (b_idx["UpperChest"], t)]
        return [(b_idx["UpperChest"], 0.7), (b_idx["Neck"], 0.3)]

    def w_head(p, *_):
        if p[1] < 1.56:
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
            if ax < 0.16:
                return [(b_idx["UpperChest"], 0.35), (sh, 0.65)]
            if ax < 0.24:
                t = (ax - 0.16) / 0.08
                return [(sh, 1 - t), (ua, t)]
            if ax < 0.41:
                return [(ua, 1.0)]
            if ax < 0.47:
                t = (ax - 0.41) / 0.06
                return [(ua, 1 - t), (la, t)]
            if ax < 0.66:
                return [(la, 1.0)]
            if ax < 0.71:
                t = (ax - 0.66) / 0.05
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
            if y > 0.88:
                return [(b_idx["Hips"], 0.5), (ul, 0.5)]
            if y > 0.54:
                return [(ul, 1.0)]
            if y > 0.44:
                t = (0.54 - y) / 0.10
                return [(ul, 1 - t), (ll, t)]
            if y > 0.11:
                return [(ll, 1.0)]
            if y > 0.05:
                t = (0.11 - y) / 0.06
                return [(ll, 1 - t), (ft, t)]
            if p[2] > 0.09:
                return [(ft, 0.3), (to, 0.7)]
            return [(ft, 1.0)]

        return fn

    # --- 1. ATHLETIC SCULPTED TORSO & NECK (Skin: Submesh 0) ---
    torso_levels = [
        # (y, rx, rz_front, rz_back, z_shift)
        (0.92, 0.156, 0.114, 0.118, 0.000),
        (1.02, 0.146, 0.106, 0.108, 0.002),
        (1.13, 0.154, 0.116, 0.112, 0.006),
        (1.25, 0.182, 0.132, 0.122, 0.010),
        (1.36, 0.204, 0.136, 0.124, 0.008),  # broad heroic chest
        (1.44, 0.178, 0.106, 0.106, 0.000),  # strong trapezius/collarbone
        (1.495, 0.058, 0.054, 0.058, -0.010),
        (1.575, 0.047, 0.044, 0.048, -0.012),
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
            chest_bump = 0.014 if (1.28 <= y <= 1.40 and sa > 0.35 and aca > 0.15) else 0.0
            abs_sculpt = 0.007 * (1.0 - abs(aca - 0.22) * 3.0) if (1.04 <= y <= 1.24 and sa > 0.55 and aca < 0.48) else 0.0
            spine_dip = -0.012 if (sa < -0.75 and aca < 0.25 and 1.08 <= y <= 1.42) else 0.0
            px = rx * ca
            pz = zs + (rz + chest_bump + abs_sculpt + spine_dip) * sa
            ring.append((px, y, pz))
            uv_row.append((0.06 + 0.38 * (s / float(n_tseg)), 0.08 + 0.84 * (li / float(len(torso_levels) - 1))))
        t_rings.append(ring)
        t_uvs.append(uv_row)
    mb.add_tube(0, t_rings, t_uvs, w_torso, closed_loop=True, cap_start=True, cap_end=True, mirror_symmetry=True)

    # --- 2. HIGHLY SYMMETRICAL, NON-OVAL SCULPTED WARRIOR HEAD & FACE (Skin: Submesh 0) ---
    # Width profile explicitly defined so temples, cheekbones, and jaw angles form a chiseled masculine
    # warrior silhouette (straight temples + strong gonion jaw angles + square chin) rather than an oval!
    def head_half_width(v_lat: float) -> float:
        # Smooth heroic non-oval silhouette: flat vertical temples -> cheekbones -> crisp jaw angles -> chiseled tapered chin
        pts = [
            (0.00, 0.008),
            (0.03, 0.022),
            (0.07, 0.033),  # firm square-chiseled chin (not blocky brick, not egg point)
            (0.14, 0.052),  # crisp angular mandible line
            (0.23, 0.068),  # defined masculine jaw angle (gonion)
            (0.33, 0.076),  # lower cheek plane
            (0.43, 0.081),  # zygomatic cheekbone
            (0.57, 0.080),  # vertical temples
            (0.71, 0.076),  # forehead breadth
            (0.85, 0.066),  # cranium
            (0.95, 0.040),
            (1.00, 0.008),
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
            (0.00, 0.014),
            (0.04, 0.062),
            (0.09, 0.082),
            (0.20, 0.086),
            (0.34, 0.091),
            (0.48, 0.093),
            (0.64, 0.091),
            (0.78, 0.082),
            (0.92, 0.056),
            (1.00, 0.014),
        ]
        for k in range(len(pts) - 1):
            v0, d0 = pts[k]
            v1, d1 = pts[k + 1]
            if v0 <= v_lat <= v1:
                t = (v_lat - v0) / max(1e-6, v1 - v0)
                return d0 + (d1 - d0) * (t * t * (3.0 - 2.0 * t))
        return 0.014

    def eval_head_point(v_lat: float, theta: float) -> Tuple[float, float, float]:
        ca = math.cos(theta)
        sa = math.sin(theta)
        aca = abs(ca)

        if 0.08 <= v_lat <= 0.72 and sa >= -0.1:
            sq_factor = 0.80 + 0.20 * (1.0 - smoothstep(0.10, 0.35, v_lat) * (1.0 - smoothstep(0.50, 0.72, v_lat)))
            cx_shape = math.copysign(max(0.0, aca) ** sq_factor, ca)
            cz_shape = math.copysign(max(0.0, abs(sa)) ** 0.90, sa)
        else:
            cx_shape = ca
            cz_shape = sa

        y_norm = -1.0 + 2.0 * v_lat
        y_curve = math.sin(y_norm * math.pi * 0.465)
        hy = 1.652 + 0.103 * y_curve

        w_lat = head_half_width(v_lat)
        d_front = head_depth_front(v_lat)
        d_back = 0.095 * math.cos(y_norm * math.pi * 0.46)

        hx = w_lat * cx_shape
        hz_base = (d_front if sa >= 0.0 else d_back) * cz_shape

        if sa < -0.15 and v_lat < 0.32:
            neck_t = (0.32 - v_lat) / 0.32
            hz_base *= (1.0 - 0.18 * neck_t)

        hz = 0.004 + hz_base

        if sa > 0.35:
            # Square chin shelf
            chin_w = math.exp(-((aca / 0.28) ** 2)) * math.exp(-(((v_lat - 0.105) / 0.055) ** 2))
            hz += 0.007 * chin_w
            mento_dip = math.exp(-((aca / 0.22) ** 2)) * math.exp(-(((v_lat - 0.175) / 0.028) ** 2))
            hz -= 0.0022 * mento_dip

            # Subtle mandibular jaw angle accent
            gonion_w = math.exp(-(((aca - 0.75) / 0.18) ** 2)) * math.exp(-(((v_lat - 0.23) / 0.07) ** 2))
            hx += math.copysign(0.003 * gonion_w, ca)

            # Subtle cheekbones
            cheek_w = math.exp(-(((aca - 0.48) / 0.20) ** 2)) * math.exp(-(((v_lat - 0.39) / 0.07) ** 2))
            hz += 0.004 * cheek_w

            # Recessed Eye Sockets (v_lat = 0.475)
            eye_side = math.exp(-(((aca - 0.32) / 0.16) ** 2))
            eye_vert = math.exp(-(((v_lat - 0.475) / 0.058) ** 2))
            hz -= 0.0045 * eye_side * eye_vert

            # Supraorbital Brow Ridge (v_lat = 0.535)
            brow_w = math.exp(-((aca / 0.54) ** 2)) * math.exp(-(((v_lat - 0.535) / 0.042) ** 2))
            hz += 0.0042 * brow_w

            # Noble Straight Nose with smooth blend to philtrum (zero dark under-nose bar!)
            if 0.29 <= v_lat <= 0.535:
                nose_lat = math.exp(-((aca / 0.118) ** 2))
                if v_lat >= 0.365:
                    nose_prof = smoothstep(0.535, 0.365, v_lat) ** 0.88
                else:
                    nose_prof = 0.30 + 0.70 * smoothstep(0.29, 0.365, v_lat) ** 1.1
                hz += 0.0135 * nose_lat * nose_prof

            # Smooth philtrum & lips (v_lat = 0.22..0.30)
            lip_w = math.exp(-((aca / 0.21) ** 2)) * math.exp(-(((v_lat - 0.242) / 0.044) ** 2))
            hz += 0.0048 * lip_w

        return (hx, hy, hz)

    head_rings, head_uvs = [], []
    # Divisible by 4 => exact symmetry columns at j=12 (+Z center) and j=36 (-Z center)
    lat_n, lon_n = 34, 48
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
    mb.add_tube(0, head_rings, head_uvs, w_head, closed_loop=True, cap_start=True, cap_end=True, mirror_symmetry=True)

    # Symmetrical Ears
    for sign in (-1, 1):
        mb.add_ellipsoid(
            0, (sign * 0.084, 1.648, -0.006), (0.013, 0.026, 0.017),
            (0.10, 0.25, 0.35, 0.65), w_head, lat_segs=6, lon_segs=8
        )

    # --- 3. MUSCULAR ARMS & HANDS (Skin: Submesh 0) ---
    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        arm_wf = w_arm(side)
        arm_pts = [
            (sign * 0.130, 1.402, 0.002),
            (sign * 0.195, 1.418, 0.00),
            (sign * 0.305, 1.42, 0.00),
            (sign * 0.435, 1.42, -0.005),
            (sign * 0.550, 1.42, 0.00),
            (sign * 0.665, 1.42, 0.00),
            (sign * 0.720, 1.42, 0.005),
            (sign * 0.775, 1.42, 0.008),
        ]
        arm_radii = [
            (0.056, 0.058),
            (0.058, 0.060),
            (0.052, 0.054),
            (0.043, 0.044),
            (0.044, 0.044),
            (0.031, 0.033),
            (0.022, 0.042),
            (0.015, 0.034),
        ]
        mb.add_swept_tube(0, arm_pts, arm_radii, (0.08, 0.15, 0.40, 0.85), arm_wf, n_seg=12, cap_start=True, cap_end=True)

        hand_b = b_idx[f"{side}Hand"]
        th_b = b_idx[f"{side}Thumb1"]
        in_b = b_idx[f"{side}Index1"]
        mb.add_swept_tube(
            0,
            [(sign * 0.70, 1.41, 0.032), (sign * 0.735, 1.40, 0.052), (sign * 0.76, 1.395, 0.065)],
            [(0.013, 0.013), (0.011, 0.011), (0.009, 0.009)],
            (0.10, 0.20, 0.30, 0.50),
            lambda *_: [(th_b, 0.8), (hand_b, 0.2)],
            n_seg=6,
        )
        for fi, z_off in enumerate([0.026, 0.008, -0.010, -0.026]):
            flen = 0.062 if fi in (1, 2) else 0.054
            mb.add_swept_tube(
                0,
                [(sign * 0.77, 1.42, z_off), (sign * (0.77 + flen * 0.55), 1.418, z_off), (sign * (0.77 + flen), 1.412, z_off)],
                [(0.010, 0.010), (0.009, 0.009), (0.007, 0.007)],
                (0.10, 0.20, 0.30, 0.50),
                lambda *_: [(in_b, 0.75), (hand_b, 0.25)],
                n_seg=6,
            )

    # --- 4. LOWER LEGS, ANKLES & BARE FEET FOR STRAPPED SANDALS (Skin: Submesh 0) ---
    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        leg_wf = w_leg(side)
        cx = sign * 0.095
        leg_pts = [
            (cx, 0.88, 0.0),
            (cx, 0.65, 0.0),
            (cx, 0.48, 0.0),
            (cx, 0.29, -0.005),
            (cx, 0.17, 0.0),
            (cx, 0.08, 0.0),
            (cx, 0.036, 0.01),
        ]
        leg_radii = [
            (0.068, 0.070),
            (0.056, 0.058),
            (0.048, 0.050),
            (0.051, 0.055),  # sculpted calf muscle below dhoti hem
            (0.037, 0.039),
            (0.033, 0.035),
            (0.034, 0.045),
        ]
        mb.add_swept_tube(0, leg_pts, leg_radii, (0.08, 0.15, 0.40, 0.85), leg_wf, n_seg=10)
        # Bare foot resting cleanly on top of sandal footbed (y = 0.017..0.052)
        # Note: along +Z tangent, add_swept_tube local b is vertical (Y) and n is horizontal (X), so radii=(ry_vert, rx_horiz)
        foot_pts = [
            (cx, 0.042, -0.024),
            (cx, 0.039, 0.035),
            (cx, 0.033, 0.105),
            (cx, 0.026, 0.165),
        ]
        foot_radii = [
            (0.022, 0.034),
            (0.018, 0.038),
            (0.015, 0.040),
            (0.009, 0.034),
        ]
        mb.add_swept_tube(0, foot_pts, foot_radii, (0.10, 0.15, 0.35, 0.55), leg_wf, n_seg=12)

    # --- 5. SYMMETRICAL HAIRLINE, TEMPLE LOCKS, ROUND JATA TOPKNOT & WAVY BACK LOCKS (Hair: Submesh 1) ---
    def hairline_v_at(theta: float) -> float:
        sa = math.sin(theta)
        ca = math.cos(theta)
        aca = abs(ca)
        # Balanced lower hairline around forehead (0.68 center, framing temple curves symmetrically!)
        center_dip = 0.014 * math.exp(-((aca / 0.16) ** 2)) if sa > 0.45 else 0.0
        temple_scoop = 0.028 * math.exp(-(((aca - 0.55) / 0.22) ** 2)) if sa > 0.2 else 0.0
        if sa >= 0.0:
            base_v = 0.52 + 0.175 * (sa ** 0.85) - center_dip + temple_scoop
        else:
            base_v = 0.52 - 0.31 * ((-sa) ** 0.78)
        return max(0.20, min(0.80, base_v))

    h_rings, h_uvs = [], []
    h_lat_n, h_lon_n = 18, 48
    head_c = np.array([0.0, 1.652, 0.004])
    for i in range(h_lat_n + 1):
        t_h = i / float(h_lat_n)
        ring, uv_row = [], []
        for j in range(h_lon_n):
            theta = 2.0 * math.pi * (j / float(h_lon_n))
            v_start = hairline_v_at(theta)
            v_lat = v_start + (0.988 - v_start) * t_h
            sx, sy, sz = eval_head_point(v_lat, theta)
            p_vec = np.array([sx, sy, sz])
            out_dir = p_vec - head_c
            out_dir /= max(1e-6, np.linalg.norm(out_dir))
            # Natural thick hair volume along crown and sides
            thick = -0.001 + 0.018 * (math.sin(min(1.0, t_h * 1.35) * math.pi * 0.5))
            if math.sin(theta) < -0.15:
                thick += 0.008 * t_h
            hp = p_vec + out_dir * thick
            ring.append((float(hp[0]), float(hp[1]), float(hp[2])))
            uv_row.append((0.05 + 0.90 * (j / float(h_lon_n)), 0.05 + 0.90 * t_h))
        h_rings.append(ring)
        h_uvs.append(uv_row)
    mb.add_tube(1, h_rings, h_uvs, w_head, closed_loop=True, cap_start=False, cap_end=True, mirror_symmetry=True)

    # Round sculpted Topknot Bun (Jata) sitting proudly above crown hair (NO crescent moon)
    mb.add_ellipsoid(
        1, (0.0, 1.802, -0.020), (0.043, 0.048, 0.043),
        (0.05, 0.05, 0.95, 0.95), w_head, lat_segs=10, lon_segs=14, rot_euler=(-8, 0, 0)
    )

    # Symmetrical temple/sideburn curly locks tucked smoothly behind temples & ears
    for sign in (-1, 1):
        mb.add_swept_tube(
            1,
            [(sign * 0.072, 1.692, 0.016), (sign * 0.085, 1.652, -0.014), (sign * 0.086, 1.608, -0.034), (sign * 0.082, 1.560, -0.052)],
            [(0.005, 0.007), (0.015, 0.016), (0.018, 0.019), (0.012, 0.013)],
            (0.05, 0.05, 0.95, 0.95),
            w_head, n_seg=8,
        )

    # Rich shoulder-length curly back hair locks (exact match to back & side reference!)
    for lock_x, lock_z, start_y, end_y in [
        (-0.080, -0.045, 1.63, 1.44),
        (-0.054, -0.076, 1.64, 1.41),
        (-0.026, -0.092, 1.65, 1.40),
        (0.000, -0.098, 1.65, 1.39),
        (0.026, -0.092, 1.65, 1.40),
        (0.054, -0.076, 1.64, 1.41),
        (0.080, -0.045, 1.63, 1.44),
    ]:
        lock_pts = [
            (lock_x * 0.88, start_y, lock_z),
            (lock_x * 1.06, 1.56, lock_z - 0.018),
            (lock_x * 1.18, 1.48, lock_z - 0.010),
            (lock_x * 1.24, end_y, lock_z + 0.006),
        ]
        lock_rad = [(0.022, 0.020), (0.030, 0.024), (0.025, 0.020), (0.011, 0.010)]
        mb.add_swept_tube(
            1, lock_pts, lock_rad, (0.05, 0.05, 0.95, 0.95),
            lambda p, *_: [(b_idx["Head"], 0.65), (b_idx["UpperChest"], 0.35)] if p[1] < 1.50 else [(b_idx["Head"], 1.0)],
            n_seg=8,
        )

    # --- 6. GOLDEN-SAFFRON PLEATED DHOTI, VERMILION SASH & TIERED PATKA FOLDS (Submesh 2) ---
    # Golden-amber waist wrap (UV u in [0.04..0.55] -> Saffron-amber silk zone!)
    waist_rings, waist_uvs = [], []
    waist_levels = [
        (0.84, 0.190, 0.146),
        (0.90, 0.180, 0.140),
        (0.96, 0.172, 0.132),
        (1.00, 0.162, 0.122),
    ]
    for li, (y, rx, rz) in enumerate(waist_levels):
        ring, uv_row = [], []
        for s in range(22):
            ang = 2.0 * math.pi * (s / 22.0)
            pleat = 0.007 * math.sin(ang * 10.0)
            ring.append(((rx + pleat) * math.cos(ang), y, (rz + pleat) * math.sin(ang)))
            uv_row.append((0.04 + 0.50 * (s / 22.0), 0.2 + 0.6 * (li / 3.0)))
        waist_rings.append(ring)
        waist_uvs.append(uv_row)
    mb.add_tube(2, waist_rings, waist_uvs, lambda *_: [(b_idx["Hips"], 0.85), (b_idx["Spine"], 0.15)], closed_loop=True, cap_start=True, cap_end=True)

    # Left & Right Golden-Saffron Pleated Dhoti Leg Drapes (down to upper ankle y=0.25)
    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        leg_wf = w_leg(side)
        cx = sign * 0.095
        dhoti_levels = [
            (0.25, 0.049, 0.051),  # calf/ankle cuff (gold brocade border!)
            (0.31, 0.068, 0.070),
            (0.44, 0.092, 0.096),
            (0.58, 0.098, 0.106),
            (0.74, 0.106, 0.118),
            (0.88, 0.104, 0.122),
        ]
        d_rings, d_uvs = [], []
        for li, (y, rx, rz) in enumerate(dhoti_levels):
            ring, uv_row = [], []
            for s in range(18):
                ang = 2.0 * math.pi * (s / 18.0)
                pleat = (0.010 if li > 0 else 0.002) * math.sin(ang * 8.0 + li * 0.4)
                px = cx + (rx + pleat) * math.cos(ang)
                pz = (rz + pleat) * math.sin(ang)
                ring.append((px, y, pz))
                # Ornate gold/red brocade strip (u: 0.82..0.98) at bottom hem
                u = (0.82 + 0.16 * (s / 18.0)) if li == 0 else (0.04 + 0.52 * (s / 18.0))
                uv_row.append((u, 0.1 + 0.8 * (li / 5.0)))
            d_rings.append(ring)
            d_uvs.append(uv_row)
        mb.add_tube(2, d_rings, d_uvs, leg_wf, closed_loop=True, cap_start=True, cap_end=True)

    # Deep Vermilion/Terracotta-Red Waist Sash (Kamarbandh) cleanly outside dhoti waist (UV u in [0.60..0.79])
    sash_rings, sash_uvs = [], []
    for li, (y, rx, rz) in enumerate([(0.84, 0.206, 0.166), (0.89, 0.200, 0.162), (0.945, 0.194, 0.156)]):
        ring, uv_row = [], []
        for s in range(22):
            ang = 2.0 * math.pi * (s / 22.0)
            fold = 0.003 * math.sin(ang * 12.0 + li)
            ring.append(((rx + fold) * math.cos(ang), y, (rz + fold) * math.sin(ang)))
            uv_row.append((0.61 + 0.17 * (s / 22.0), 0.15 + 0.70 * (li / 2.0)))
        sash_rings.append(ring)
        sash_uvs.append(uv_row)
    mb.add_tube(2, sash_rings, sash_uvs, lambda *_: [(b_idx["Hips"], 1.0)], closed_loop=True, cap_start=True, cap_end=True)

    # Gold-Embroidered Border Ribbons along top/bottom of Vermilion Waist Sash (UV u in [0.82..0.98])
    for y_trim, rx_t, rz_t in [(0.842, 0.202, 0.160), (0.942, 0.190, 0.150)]:
        trim_pts = [((rx_t * math.cos(2 * math.pi * k / 24.0)), y_trim, (rz_t * math.sin(2 * math.pi * k / 24.0))) for k in range(25)]
        mb.add_swept_tube(2, trim_pts, [(0.008, 0.008)] * 25, (0.82, 0.10, 0.98, 0.90), lambda *_: [(b_idx["Hips"], 1.0)], n_seg=6, cap_start=False, cap_end=False)

    def w_patka(p, *_):
        if p[1] > 0.78:
            return [(b_idx["Hips"], 1.0)]
        return [(b_idx["Hips"], 0.6), (b_idx["LeftUpperLeg"], 0.2), (b_idx["RightUpperLeg"], 0.2)]

    # Tiered Front Center Pleated Saffron-Gold Patka (pointed drape cascading down front center!)
    front_patka = [
        (0.32, 0.022, 0.132),  # pointed lower tip
        (0.46, 0.056, 0.142),
        (0.68, 0.064, 0.148),
        (0.86, 0.068, 0.148),
        (0.95, 0.066, 0.140),
    ]
    fp_rings, fp_uvs = [], []
    for li, (py, hw, pz) in enumerate(front_patka):
        t_z = 0.011
        ring = [(-hw, py, pz + t_z), (0.0, py, pz + t_z + 0.005), (hw, py, pz + t_z), (hw, py, pz - t_z), (0.0, py, pz - t_z), (-hw, py, pz - t_z)]
        vc = 0.06 + 0.88 * (li / float(len(front_patka) - 1))
        # Center saffron pleated fabric (u: 0.1..0.48) with brocade border look on outer edge
        uv_row = [(0.83, vc), (0.28, vc), (0.97, vc), (0.97, vc), (0.28, vc), (0.83, vc)]
        fp_rings.append(ring)
        fp_uvs.append(uv_row)
    mb.add_tube(2, fp_rings, fp_uvs, w_patka, closed_loop=True, cap_start=True, cap_end=True)

    # Flanking Tiered Crimson-Vermilion Waist Folds (Left & Right of front center Patka + Back tiered tail!)
    for side_sign in (-1.0, 1.0):
        side_fold = [
            (0.48, 0.014, side_sign * 0.062, 0.128),
            (0.66, 0.042, side_sign * 0.072, 0.136),
            (0.82, 0.054, side_sign * 0.078, 0.140),
            (0.93, 0.058, side_sign * 0.070, 0.138),
        ]
        sf_rings, sf_uvs = [], []
        for li, (py, hw, xc, pz) in enumerate(side_fold):
            t_z = 0.009
            ring = [(xc - hw, py, pz + t_z), (xc, py, pz + t_z + 0.004), (xc + hw, py, pz + t_z),
                    (xc + hw, py, pz - t_z), (xc, py, pz - t_z), (xc - hw, py, pz - t_z)]
            vc = 0.06 + 0.88 * (li / 3.0)
            # Outer gold brocade + red center (u: 0.62..0.76)
            uv_row = [(0.83, vc), (0.68, vc), (0.96, vc), (0.96, vc), (0.68, vc), (0.83, vc)]
            sf_rings.append(ring)
            sf_uvs.append(uv_row)
        mb.add_tube(2, sf_rings, sf_uvs, w_patka, closed_loop=True, cap_start=True, cap_end=True)

    # Back Tiered Pleated Tail (exact match to Back View!)
    back_patka = [
        (0.42, 0.020, -0.126),
        (0.58, 0.058, -0.136),
        (0.76, 0.074, -0.140),
        (0.92, 0.080, -0.136),
    ]
    bp_rings, bp_uvs = [], []
    for li, (py, hw, pz) in enumerate(back_patka):
        t_z = 0.010
        ring = [(-hw, py, pz - t_z), (0.0, py, pz - t_z - 0.004), (hw, py, pz - t_z),
                (hw, py, pz + t_z), (0.0, py, pz + t_z), (-hw, py, pz + t_z)]
        vc = 0.06 + 0.88 * (li / 3.0)
        uv_row = [(0.83, vc), (0.28, vc), (0.97, vc), (0.97, vc), (0.28, vc), (0.83, vc)]
        bp_rings.append(ring)
        bp_uvs.append(uv_row)
    mb.add_tube(2, bp_rings, bp_uvs, w_patka, closed_loop=True, cap_start=True, cap_end=True)

    # --- 7. CREAM-IVORY & SAFFRON ANGAVASTRAM SHAWL (Submesh 3, Smooth Shoulder Slope!) ---
    shawl_path = [
        # (cx, cy, cz, hw, ryd, rxd, rzd)
        (-0.082, 0.975, -0.146, 0.064, 0.0, 5.0, 0.0),
        (-0.104, 1.135, -0.152, 0.072, 0.0, -4.0, 4.0),
        (-0.120, 1.295, -0.154, 0.074, 0.0, -12.0, 8.0),
        (-0.134, 1.425, -0.114, 0.064, 0.0, -45.0, 14.0),
        (-0.132, 1.470, -0.015, 0.056, 0.0, -90.0, 16.0),  # tilted cleanly along natural trapezius slope!
        (-0.122, 1.452, 0.056, 0.056, -4.0, -124.0, 14.0),
        (-0.110, 1.415, 0.118, 0.058, -8.0, -152.0, 10.0),
        (-0.090, 1.325, 0.160, 0.064, -10.0, -172.0, 6.0),
        (-0.054, 1.180, 0.156, 0.060, -12.0, -178.0, 4.0),
        (-0.008, 0.995, 0.148, 0.050, -10.0, -180.0, 0.0),
    ]
    sh_rings, sh_uvs = [], []
    n_sh = 12
    thick_sh = 0.010
    for li, (cx, cy, cz, hw, ryd, rxd, rzd) in enumerate(shawl_path):
        rm = mat4_from_trs((cx, cy, cz), quat_from_euler_xyz(rxd, ryd, rzd))[:3, :3]
        ring, uv_row = [], []
        vc = 0.05 + 0.90 * (li / float(len(shawl_path) - 1))
        for s in range(n_sh):
            ang = 2.0 * math.pi * (s / float(n_sh))
            lp = np.array([hw * math.cos(ang), 0.0, thick_sh * math.sin(ang)])
            wp = rm @ lp + np.array([cx, cy, cz])
            ring.append((float(wp[0]), float(wp[1]), float(wp[2])))
            uv_row.append((0.05 + 0.56 * (s / float(n_sh)), vc))
        sh_rings.append(ring)
        sh_uvs.append(uv_row)
    mb.add_tube(3, sh_rings, sh_uvs, w_torso, closed_loop=True, cap_start=True, cap_end=True)

    # Inner golden-saffron Angavastram border visibly peeking alongside inner cream edge (matches bottom-left closeup!)
    saff_path = [
        (-0.072, 1.432, 0.114, 0.022, -6.0, -148.0, 10.0),
        (-0.042, 1.320, 0.160, 0.024, -10.0, -172.0, 6.0),
        (-0.004, 1.175, 0.156, 0.024, -12.0, -178.0, 4.0),
        (0.034, 0.992, 0.148, 0.020, -10.0, -180.0, 0.0),
    ]
    sf_sh_rings, sf_sh_uvs = [], []
    for li, (cx, cy, cz, hw, ryd, rxd, rzd) in enumerate(saff_path):
        rm = mat4_from_trs((cx, cy, cz), quat_from_euler_xyz(rxd, ryd, rzd))[:3, :3]
        ring, uv_row = [], []
        vc = 0.08 + 0.84 * (li / float(len(saff_path) - 1))
        for s in range(n_sh):
            ang = 2.0 * math.pi * (s / float(n_sh))
            lp = np.array([hw * math.cos(ang), 0.0, 0.008 * math.sin(ang)])
            wp = rm @ lp + np.array([cx, cy, cz])
            ring.append((float(wp[0]), float(wp[1]), float(wp[2])))
            uv_row.append((0.70 + 0.25 * (s / float(n_sh)), vc))
        sf_sh_rings.append(ring)
        sf_sh_uvs.append(uv_row)
    mb.add_tube(3, sf_sh_rings, sf_sh_uvs, w_torso, closed_loop=True, cap_start=True, cap_end=True)

    # --- 8. GOLD ORNAMENTS, RUDRAKSHA MALA, LEATHER STRAP, BRACERS & SANDALS (Submesh 4) ---
    bun_ring_pts = [
        (0.047 * math.cos(2 * math.pi * k / 20.0), 1.768, -0.018 + 0.047 * math.sin(2 * math.pi * k / 20.0))
        for k in range(21)
    ]
    mb.add_swept_tube(4, bun_ring_pts, [(0.009, 0.008)] * 21, (0.05, 0.55, 0.45, 0.95), w_head, n_seg=8, cap_start=False, cap_end=False)

    for sign in (-1, 1):
        mb.add_ellipsoid(4, (sign * 0.090, 1.608, -0.006), (0.009, 0.019, 0.009), (0.05, 0.55, 0.45, 0.95), w_head, lat_segs=6, lon_segs=8)

    kanthi_pts = [
        (0.068 * math.cos(2 * math.pi * k / 24.0), 1.495 - 0.022 * max(0.0, math.sin(2 * math.pi * k / 24.0)), 0.068 * math.sin(2 * math.pi * k / 24.0))
        for k in range(25)
    ]
    mb.add_swept_tube(4, kanthi_pts, [(0.0065, 0.0065)] * 25, (0.05, 0.55, 0.45, 0.95), lambda *_: [(b_idx["UpperChest"], 0.7), (b_idx["Neck"], 0.3)], n_seg=6, cap_start=False, cap_end=False)
    mb.add_ellipsoid(4, (0.0, 1.454, 0.095), (0.010, 0.013, 0.007), (0.05, 0.55, 0.45, 0.95), lambda *_: [(b_idx["UpperChest"], 1.0)], lat_segs=6, lon_segs=6)

    # Smooth Dual-Strand Wooden/Rudraksha Bead Mala Necklace looping cleanly around neck & sternum
    for drop_y, z_front in [(1.33, 0.156), (1.27, 0.160)]:
        mala_pts = []
        n_m = 17
        for m in range(n_m):
            u = (m / float(n_m - 1)) * 2.0 - 1.0
            ca_m = math.cos(u * math.pi * 0.5)
            mx = 0.056 * math.sin(u * math.pi * 0.5)
            my = 1.480 - (1.480 - drop_y) * (ca_m ** 0.90)
            mz = 0.005 + (z_front - 0.005) * (ca_m ** 0.55)
            mala_pts.append((mx, my, mz))
        mb.add_swept_tube(4, mala_pts, [(0.0055, 0.0055)] * n_m, (0.55, 0.55, 0.95, 0.95), w_torso, n_seg=6)

    # Dark Tooled Leather Quiver Cross-Strap cleanly outside chest AND outside shawl across waist!
    leather_strap_pts = [
        (0.095, 1.410, -0.142),
        (0.105, 1.474, -0.010),
        (0.088, 1.418, 0.142),
        (0.044, 1.325, 0.176),
        (-0.018, 1.200, 0.178),
        (-0.082, 1.075, 0.170),
        (-0.135, 0.978, 0.136),
    ]
    mb.add_swept_tube(4, leather_strap_pts, [(0.016, 0.006)] * len(leather_strap_pts), (0.05, 0.05, 0.45, 0.45), w_torso, n_seg=8)
    mb.add_ellipsoid(4, (0.046, 1.340, 0.175), (0.014, 0.017, 0.008), (0.05, 0.55, 0.45, 0.95), w_torso, lat_segs=6, lon_segs=8)

    # Ornate Brown Leather Waist Belt + Circular Solar Gold Buckle
    belt_rings, belt_uvs = [], []
    for li, (y, rx, rz) in enumerate([(0.935, 0.198, 0.158), (0.982, 0.190, 0.150)]):
        ring, uv_row = [], []
        for s in range(20):
            ang = 2.0 * math.pi * (s / 20.0)
            ring.append((rx * math.cos(ang), y, rz * math.sin(ang)))
            uv_row.append((0.05 + 0.40 * (s / 20.0), 0.05 + 0.40 * li))
        belt_rings.append(ring)
        belt_uvs.append(uv_row)
    mb.add_tube(4, belt_rings, belt_uvs, lambda *_: [(b_idx["Hips"], 1.0)], closed_loop=True, cap_start=True, cap_end=True)

    # Ornate Circular Carved Gold Belt Buckle (bottom-center closeup!)
    mb.add_ellipsoid(4, (0.0, 0.958, 0.148), (0.045, 0.045, 0.015), (0.05, 0.55, 0.45, 0.95), lambda *_: [(b_idx["Hips"], 1.0)], lat_segs=8, lon_segs=12)
    mb.add_ellipsoid(4, (0.0, 0.958, 0.161), (0.015, 0.015, 0.007), (0.55, 0.05, 0.95, 0.45), lambda *_: [(b_idx["Hips"], 1.0)], lat_segs=6, lon_segs=8)

    # Right hip leather & gold quiver/belt loop accent (+X hip)
    mb.add_box(4, (0.184, 0.915, 0.015), (0.024, 0.095, 0.046), (0.05, 0.05, 0.45, 0.45), lambda *_: [(b_idx["Hips"], 1.0)], rot_euler=(0, 0, -6))

    # Carved Gold Diamond Upper Armlets (Keyura) + Tall Leather & Gold Wrist Bracers on Both Arms
    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        ua_b = b_idx[f"{side}UpperArm"]
        ha_b = b_idx[f"{side}Hand"]
        la_b = b_idx[f"{side}LowerArm"]

        # Upper armlet band + diamond gold medallion
        mb.add_swept_tube(4, [(sign * 0.270, 1.42, 0.0), (sign * 0.295, 1.42, 0.0)], [(0.057, 0.058), (0.057, 0.058)], (0.05, 0.55, 0.45, 0.95), lambda *_: [(ua_b, 1.0)], n_seg=10)
        mb.add_ellipsoid(4, (sign * 0.282, 1.472, 0.016), (0.016, 0.022, 0.016), (0.05, 0.55, 0.45, 0.95), lambda *_: [(ua_b, 1.0)], lat_segs=6, lon_segs=8)

        # Tall dark-leather archer wrist bracer (clean clearance over forearm x = 0.545 .. 0.655)
        bracer_pts = [(sign * 0.545, 1.42, 0.0), (sign * 0.600, 1.42, 0.0), (sign * 0.655, 1.42, 0.0)]
        bracer_rad = [(0.051, 0.051), (0.045, 0.045), (0.039, 0.040)]
        mb.add_swept_tube(4, bracer_pts, bracer_rad, (0.05, 0.05, 0.45, 0.45), lambda *_: [(la_b, 0.75), (ha_b, 0.25)], n_seg=12)
        # Gold cuffs at both ends of leather wrist bracer
        for gx, gr in [(0.545, 0.054), (0.655, 0.042)]:
            mb.add_swept_tube(4, [(sign * (gx - 0.010), 1.42, 0.0), (sign * (gx + 0.010), 1.42, 0.0)], [(gr, gr), (gr, gr)], (0.05, 0.55, 0.45, 0.95), lambda *_: [(la_b, 0.6), (ha_b, 0.4)], n_seg=12)

    # Carved Gold Anklet Cuffs & Strapped Leather Warrior Sandals (clean flat sole + instep straps!)
    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        ll_b = b_idx[f"{side}LowerLeg"]
        ft_b = b_idx[f"{side}Foot"]
        to_b = b_idx[f"{side}Toes"]
        cx = sign * 0.095

        def w_sandal_sole(p, *_):
            return [(ft_b, 0.35), (to_b, 0.65)] if p[2] > 0.09 else [(ft_b, 1.0)]

        # Gold Anklet Cuff above ankle
        mb.add_swept_tube(
            4, [(cx, 0.092, 0.0), (cx, 0.122, 0.0)], [(0.042, 0.044), (0.042, 0.044)],
            (0.05, 0.55, 0.45, 0.95), lambda *_: [(ll_b, 0.5), (ft_b, 0.5)], n_seg=10
        )

        # Flat sculpted dark-brown leather sandal sole resting on y=0.0..0.017
        mb.add_box(4, (cx, 0.0085, 0.068), (0.088, 0.017, 0.236), (0.05, 0.05, 0.45, 0.45), w_sandal_sole)

        # Leather ankle-heel strap ring
        mb.add_swept_tube(
            4, [(cx, 0.048, -0.036), (cx, 0.052, 0.025)], [(0.041, 0.010), (0.041, 0.010)],
            (0.05, 0.05, 0.45, 0.45), lambda *_: [(ft_b, 1.0)], n_seg=8
        )
        # 5-point contoured leather instep straps arcing cleanly OVER bare foot (zero chord clipping!)
        mb.add_swept_tube(
            4,
            [
                (cx - 0.044, 0.017, 0.045),
                (cx - 0.036, 0.046, 0.062),
                (cx,         0.063, 0.082),
                (cx + 0.036, 0.044, 0.100),
                (cx + 0.044, 0.017, 0.115),
            ],
            [(0.0045, 0.009)] * 5,
            (0.05, 0.05, 0.45, 0.45), lambda *_: [(ft_b, 0.6), (to_b, 0.4)], n_seg=6,
        )
        mb.add_swept_tube(
            4,
            [
                (cx + 0.044, 0.017, 0.045),
                (cx + 0.036, 0.046, 0.062),
                (cx,         0.063, 0.082),
                (cx - 0.036, 0.044, 0.100),
                (cx - 0.044, 0.017, 0.115),
            ],
            [(0.0045, 0.009)] * 5,
            (0.05, 0.05, 0.45, 0.45), lambda *_: [(ft_b, 0.6), (to_b, 0.4)], n_seg=6,
        )
        # 5-point contoured toe-bridge strap cleanly above bare forefoot
        mb.add_swept_tube(
            4,
            [
                (cx - 0.043, 0.017, 0.116),
                (cx - 0.032, 0.042, 0.123),
                (cx,         0.052, 0.128),
                (cx + 0.032, 0.042, 0.123),
                (cx + 0.043, 0.017, 0.116),
            ],
            [(0.0045, 0.0085)] * 5,
            (0.05, 0.05, 0.45, 0.45), lambda *_: [(to_b, 0.8), (ft_b, 0.2)], n_seg=6,
        )
        # Gold instep medallion plate on top of sandal!
        mb.add_ellipsoid(
            4, (cx, 0.067, 0.084), (0.018, 0.006, 0.022),
            (0.05, 0.55, 0.45, 0.95), lambda *_: [(ft_b, 0.6), (to_b, 0.4)], lat_segs=6, lon_segs=8
        )

    mb.compute_normals()
    return mb


# ---------------------------------------------------------------------------
# Separate 3D Weapons: Ornate Bow, Arrow, Leather & Gold Quiver
# ---------------------------------------------------------------------------

def build_lakshmana_bow_mesh(bow_bones: List[Dict]) -> MeshBuilder:
    b_idx = {b["name"]: i for i, b in enumerate(bow_bones)}
    mb = MeshBuilder("LakshmanaBow_Mesh", ["Lakshmana_Props"])

    def w_bow(p, *_):
        y = p[1]
        if y > 0.14:
            return [(b_idx["Bow_UpperLimb"], 1.0)]
        if y < -0.14:
            return [(b_idx["Bow_LowerLimb"], 1.0)]
        if y > 0.07:
            t = (y - 0.07) / 0.07
            return [(b_idx["Bow_Root"], 1 - t), (b_idx["Bow_UpperLimb"], t)]
        if y < -0.07:
            t = (-0.07 - y) / 0.07
            return [(b_idx["Bow_Root"], 1 - t), (b_idx["Bow_LowerLimb"], t)]
        return [(b_idx["Bow_Root"], 1.0)]

    # Tooled brown leather grip
    mb.add_swept_tube(0, [(0.0, -0.085, 0.0), (0.0, 0.0, 0.0), (0.0, 0.085, 0.0)], [(0.020, 0.023), (0.022, 0.025), (0.020, 0.023)], (0.55, 0.55, 0.95, 0.95), w_bow, n_seg=10)

    # Ornate carved golden recurve limbs with curled volute tips (matching bow closeup!)
    for sign in (1.0, -1.0):
        collar_pts = [(0.0, sign * 0.085, 0.0), (0.0, sign * 0.125, 0.005), (0.0, sign * 0.165, 0.015)]
        collar_rad = [(0.028, 0.030), (0.034, 0.038), (0.026, 0.030)]
        mb.add_swept_tube(0, collar_pts, collar_rad, (0.05, 0.55, 0.45, 0.95), w_bow, n_seg=10)

        limb_pts = [
            (0.0, sign * 0.160, 0.015),
            (0.0, sign * 0.265, 0.075),
            (0.0, sign * 0.395, 0.102),
            (0.0, sign * 0.520, 0.052),
            (0.0, sign * 0.615, -0.045),
            (0.0, sign * 0.680, -0.140),
            (0.0, sign * 0.710, -0.185),
            (0.0, sign * 0.680, -0.215),
        ]
        limb_rad = [(0.026, 0.034), (0.024, 0.036), (0.020, 0.028), (0.016, 0.021), (0.013, 0.017), (0.010, 0.014), (0.009, 0.011), (0.007, 0.009)]
        mb.add_swept_tube(0, limb_pts, limb_rad, (0.05, 0.55, 0.45, 0.95), w_bow, n_seg=10)

    str_pts = [(0.0, 0.700, -0.185), (0.0, 0.350, -0.185), (0.0, 0.000, -0.185), (0.0, -0.350, -0.185), (0.0, -0.700, -0.185)]

    def w_string(p, *_):
        y = p[1]
        if y > 0.50:
            return [(b_idx["Bow_UpperLimb"], 1.0)]
        if y > 0.15:
            return [(b_idx["Bow_UpperLimb"], 0.4), (b_idx["Bow_StringMid"], 0.6)]
        if y < -0.50:
            return [(b_idx["Bow_LowerLimb"], 1.0)]
        if y < -0.15:
            return [(b_idx["Bow_LowerLimb"], 0.4), (b_idx["Bow_StringMid"], 0.6)]
        return [(b_idx["Bow_StringMid"], 1.0)]

    mb.add_swept_tube(0, str_pts, [(0.004, 0.004)] * 5, (0.28, 0.05, 0.46, 0.45), w_string, n_seg=6)
    mb.compute_normals()
    return mb


def build_arrow_mesh() -> MeshBuilder:
    mb = MeshBuilder("LakshmanaArrow_Mesh", ["Lakshmana_Props"])
    w_root = lambda *_: [(0, 1.0)]

    mb.add_swept_tube(0, [(0.0, 0.0, -0.42), (0.0, 0.0, -0.10), (0.0, 0.0, 0.34)], [(0.0065, 0.0065)] * 3, (0.04, 0.05, 0.22, 0.45), w_root, n_seg=8)
    mb.add_swept_tube(0, [(0.0, 0.0, -0.44), (0.0, 0.0, -0.415)], [(0.008, 0.008), (0.007, 0.007)], (0.05, 0.55, 0.45, 0.95), w_root, n_seg=8)
    mb.add_swept_tube(0, [(0.0, 0.0, 0.33), (0.0, 0.0, 0.36)], [(0.009, 0.009), (0.011, 0.011)], (0.05, 0.55, 0.45, 0.95), w_root, n_seg=8)

    head_pts = [(0.0, 0.0, 0.355), (0.0, 0.0, 0.385), (0.0, 0.0, 0.425), (0.0, 0.0, 0.465)]
    head_rad = [(0.011, 0.004), (0.018, 0.005), (0.010, 0.003), (0.001, 0.001)]
    mb.add_swept_tube(0, head_pts, head_rad, (0.78, 0.05, 0.96, 0.45), w_root, n_seg=6)

    for k in range(3):
        ang = math.radians(k * 120.0 + 30.0)
        mb.add_box(
            0, (math.cos(ang) * 0.019, math.sin(ang) * 0.019, -0.32), (0.028, 0.0025, 0.145),
            (0.54, 0.05, 0.72, 0.45), w_root, rot_euler=(0.0, 0.0, math.degrees(ang)),
        )
    mb.compute_normals()
    return mb


def build_quiver_mesh() -> MeshBuilder:
    mb = MeshBuilder("LakshmanaQuiver_Mesh", ["Lakshmana_Props"])
    w_root = lambda *_: [(0, 1.0)]

    q_pts = [(0.0, -0.25, 0.0), (0.0, -0.10, 0.0), (0.0, 0.06, 0.0), (0.0, 0.20, 0.0)]
    q_rad = [(0.040, 0.034), (0.052, 0.044), (0.062, 0.052), (0.068, 0.058)]
    mb.add_swept_tube(0, q_pts, q_rad, (0.55, 0.55, 0.95, 0.95), w_root, n_seg=14)

    for y_band, r_band in [(0.20, (0.072, 0.062)), (0.03, (0.064, 0.054)), (-0.23, (0.044, 0.038))]:
        mb.add_swept_tube(0, [(0.0, y_band - 0.020, 0.0), (0.0, y_band + 0.020, 0.0)], [r_band, r_band], (0.05, 0.55, 0.45, 0.95), w_root, n_seg=14)

    arrow_configs = [
        (-0.024, 0.014, 7.0, -5.0),
        (0.000, -0.020, -5.0, 2.0),
        (0.025, 0.012, 4.0, 8.0),
        (-0.010, -0.024, -7.0, -4.0),
        (0.012, 0.024, 5.0, -2.0),
    ]
    for ax, az, rx, rz in arrow_configs:
        rm = mat4_from_trs((ax, 0.25, az), quat_from_euler_xyz(rx, 0, rz))[:3, :3]
        base = np.array([ax, 0.16, az])
        p_bot = tuple(base)
        p_top = tuple(base + rm @ np.array([0.0, 0.27, 0.0]))
        mb.add_swept_tube(0, [p_bot, p_top], [(0.0055, 0.0055), (0.0055, 0.0055)], (0.04, 0.05, 0.22, 0.45), w_root, n_seg=6)
        for k in range(3):
            vang = math.radians(k * 120.0)
            f_center = base + rm @ np.array([math.cos(vang) * 0.018, 0.22, math.sin(vang) * 0.018])
            mb.add_box(0, tuple(f_center), (0.028, 0.115, 0.0025), (0.54, 0.05, 0.72, 0.45), w_root, rot_euler=(rx, math.degrees(vang), rz))

    mb.compute_normals()
    return mb


# ---------------------------------------------------------------------------
# Same 8 Handcrafted Animations as Lord Rama
# ---------------------------------------------------------------------------

def sample_keyframe_track(keyframes: List[Tuple[float, Tuple[float, float, float]]], t: float) -> Tuple[float, float, float]:
    if t <= keyframes[0][0]:
        return keyframes[0][1]
    if t >= keyframes[-1][0]:
        return keyframes[-1][1]
    for i in range(len(keyframes) - 1):
        t0, v0 = keyframes[i]
        t1, v1 = keyframes[i + 1]
        if t0 <= t <= t1:
            u = (t - t0) / max(1e-6, t1 - t0)
            u = u * u * (3.0 - 2.0 * u)
            return (
                v0[0] + (v1[0] - v0[0]) * u,
                v0[1] + (v1[1] - v0[1]) * u,
                v0[2] + (v1[2] - v0[2]) * u,
            )
    return keyframes[-1][1]


def build_animations(char_bones: List[Dict], bow_bones: List[Dict]) -> List[Dict]:
    """Generate the exact same 8 smooth keyframed clips as Lord Rama."""
    parent_map = {b["name"]: (char_bones[b["parent"]]["name"] if b["parent"] >= 0 else None) for b in char_bones}
    base_pos_map = {b["name"]: b["localPos"] for b in char_bones}
    bow_parent_map = {b["name"]: (bow_bones[b["parent"]]["name"] if b["parent"] >= 0 else None) for b in bow_bones}
    bow_base_pos = {b["name"]: b["localPos"] for b in bow_bones}

    def char_path(bone_name: str) -> str:
        parts = []
        cur = bone_name
        while cur is not None:
            parts.append(cur)
            cur = parent_map[cur]
        return "/".join(reversed(parts))

    def bow_path(bone_name: str) -> str:
        parts = []
        cur = bone_name
        while cur is not None:
            parts.append(cur)
            cur = bow_parent_map[cur]
        return char_path("BowHandSocket") + "/Lakshmana_Bow/" + "/".join(reversed(parts))

    def make_clip(name: str, duration: float, loop: bool, fps: int, pose_fn) -> Dict:
        n_frames = max(2, int(round(duration * fps)) + 1)
        times = [duration * (i / float(n_frames - 1)) for i in range(n_frames)]
        rot_tracks: Dict[str, List[List[float]]] = {}
        pos_tracks: Dict[str, List[List[float]]] = {}

        for t in times:
            rot_dict, pos_dict = pose_fn(t / duration, t)
            for bname, euler in rot_dict.items():
                path = bow_path(bname) if bname.startswith("Bow_") else char_path(bname)
                if path not in rot_tracks:
                    rot_tracks[path] = []
                q = quat_from_euler_xyz(*euler)
                rot_tracks[path].append([float(q[0]), float(q[1]), float(q[2]), float(q[3])])
            for bname, offset in pos_dict.items():
                path = bow_path(bname) if bname.startswith("Bow_") else char_path(bname)
                base = bow_base_pos[bname] if bname.startswith("Bow_") else base_pos_map[bname]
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

    def pose_idle(u, _t):
        s = math.sin(u * 2.0 * math.pi)
        s2 = math.sin(u * 4.0 * math.pi)
        rot = {
            "Hips": (0.0, -4.0, 0.0),
            "Spine": (2.0 + s * 1.2, 2.0, 0.0),
            "Chest": (1.5 + s * 1.4, 2.0, 0.0),
            "UpperChest": (1.0 + s * 1.0, 0.0, 0.0),
            "Head": (-2.0 - s * 1.2, 0.0, 0.0),
            "LeftShoulder": (0.0, 0.0, 8.0),
            "LeftUpperArm": (-4.0, 0.0, 58.0 + s * 1.5),
            "LeftLowerArm": (0.0, 24.0, 8.0),
            "LeftHand": (6.0, 8.0, -56.0),
            "RightShoulder": (0.0, 0.0, -8.0),
            "RightUpperArm": (-2.0, 0.0, -68.0 - s * 1.5),
            "RightLowerArm": (0.0, -20.0, -6.0),
            "RightHand": (0.0, 0.0, 8.0),
            "LeftUpperLeg": (-2.0, -6.0, -4.0),
            "LeftLowerLeg": (4.0, 0.0, 0.0),
            "RightUpperLeg": (3.0, 8.0, 4.0),
            "RightLowerLeg": (5.0, 0.0, 0.0),
            "CapeUpper": (6.0 + s * 2.5, 0.0, 0.0),
            "CapeMid": (4.0 + s2 * 2.5, 0.0, 0.0),
            "CapeLower": (3.0 - s * 3.0, 0.0, 0.0),
            "Bow_UpperLimb": (0.0, 0.0, 0.0),
            "Bow_LowerLimb": (0.0, 0.0, 0.0),
        }
        pos = {"Hips": (0.0, -0.008 + s * 0.006, 0.0), "Bow_StringMid": (0.0, 0.0, 0.0)}
        return rot, pos

    def pose_walk(u, _t):
        ph = u * 2.0 * math.pi
        s = math.sin(ph)
        c = math.cos(ph)
        bob = abs(math.cos(ph)) * 0.032 - 0.018
        rot = {
            "Hips": (2.0, s * 6.0, -s * 3.0),
            "Spine": (4.0, -s * 4.0, s * 1.5),
            "Chest": (3.0, -s * 5.0, 0.0),
            "Head": (-4.0, s * 3.0, 0.0),
            "LeftShoulder": (0.0, 0.0, 6.0),
            "LeftUpperArm": (-4.0 + s * 18.0, 0.0, 58.0),
            "LeftLowerArm": (0.0, 24.0 + max(0.0, -s) * 12.0, 6.0),
            "LeftHand": (4.0, 8.0, -54.0),
            "RightShoulder": (0.0, 0.0, -6.0),
            "RightUpperArm": (-4.0 - s * 24.0, 0.0, -66.0),
            "RightLowerArm": (0.0, -22.0 - max(0.0, s) * 16.0, -6.0),
            "RightHand": (0.0, 0.0, 8.0),
            "LeftUpperLeg": (-s * 28.0 - 2.0, 0.0, -2.0),
            "LeftLowerLeg": (max(0.0, -c) * 44.0 + 4.0, 0.0, 0.0),
            "LeftFoot": (s * 14.0, 0.0, 0.0),
            "RightUpperLeg": (s * 28.0 - 2.0, 0.0, 2.0),
            "RightLowerLeg": (max(0.0, c) * 44.0 + 4.0, 0.0, 0.0),
            "RightFoot": (-s * 14.0, 0.0, 0.0),
            "CapeUpper": (12.0 + abs(s) * 4.0, 0.0, 0.0),
            "CapeMid": (8.0 + c * 4.0, 0.0, 0.0),
            "CapeLower": (6.0 - s * 5.0, 0.0, 0.0),
            "Bow_UpperLimb": (0.0, 0.0, 0.0),
            "Bow_LowerLimb": (0.0, 0.0, 0.0),
        }
        pos = {"Hips": (0.0, bob, 0.0), "Bow_StringMid": (0.0, 0.0, 0.0)}
        return rot, pos

    def pose_run(u, _t):
        ph = u * 2.0 * math.pi
        s = math.sin(ph)
        c = math.cos(ph)
        bob = -abs(s) * 0.055 + 0.025
        rot = {
            "Hips": (10.0, s * 10.0, -s * 4.0),
            "Spine": (8.0, -s * 7.0, 0.0),
            "Chest": (8.0, -s * 8.0, 0.0),
            "Head": (-12.0, s * 5.0, 0.0),
            "LeftShoulder": (0.0, 0.0, 8.0),
            "LeftUpperArm": (-8.0 + s * 26.0, 0.0, 52.0),
            "LeftLowerArm": (0.0, 54.0 + max(0.0, -s) * 14.0, 8.0),
            "LeftHand": (6.0, 10.0, -48.0),
            "RightShoulder": (0.0, 0.0, -8.0),
            "RightUpperArm": (-10.0 - s * 38.0, 0.0, -60.0),
            "RightLowerArm": (0.0, -62.0 - max(0.0, s) * 18.0, -8.0),
            "RightHand": (0.0, 0.0, 8.0),
            "LeftUpperLeg": (-s * 48.0 - 6.0, 0.0, -2.0),
            "LeftLowerLeg": (max(0.0, -c) * 76.0 + 10.0, 0.0, 0.0),
            "LeftFoot": (s * 22.0, 0.0, 0.0),
            "RightUpperLeg": (s * 48.0 - 6.0, 0.0, 2.0),
            "RightLowerLeg": (max(0.0, c) * 76.0 + 10.0, 0.0, 0.0),
            "RightFoot": (-s * 22.0, 0.0, 0.0),
            "CapeUpper": (28.0 + abs(s) * 8.0, 0.0, 0.0),
            "CapeMid": (18.0 + c * 8.0, 0.0, 0.0),
            "CapeLower": (12.0 - s * 10.0, 0.0, 0.0),
            "Bow_UpperLimb": (0.0, 0.0, 0.0),
            "Bow_LowerLimb": (0.0, 0.0, 0.0),
        }
        pos = {"Hips": (0.0, bob, 0.0), "Bow_StringMid": (0.0, 0.0, 0.0)}
        return rot, pos

    def pose_jump(u, _t):
        hip_y = sample_keyframe_track(
            [(0.0, (0, -0.04, 0)), (0.18, (0, -0.14, 0)), (0.45, (0, 0.08, 0)), (0.78, (0, 0.02, 0)), (1.0, (0, -0.02, 0))], u
        )
        lu_leg = sample_keyframe_track([(0.0, (-8, 0, -4)), (0.18, (-42, 0, -4)), (0.45, (-34, 0, -6)), (0.78, (-18, 0, -4)), (1.0, (-4, 0, -4))], u)
        ll_leg = sample_keyframe_track([(0.0, (12, 0, 0)), (0.18, (76, 0, 0)), (0.45, (64, 0, 0)), (0.78, (28, 0, 0)), (1.0, (8, 0, 0))], u)
        ru_leg = sample_keyframe_track([(0.0, (4, 0, 4)), (0.18, (-28, 0, 4)), (0.45, (14, 0, 6)), (0.78, (-10, 0, 4)), (1.0, (2, 0, 4))], u)
        rl_leg = sample_keyframe_track([(0.0, (10, 0, 0)), (0.18, (60, 0, 0)), (0.45, (28, 0, 0)), (0.78, (22, 0, 0)), (1.0, (6, 0, 0))], u)
        l_arm = sample_keyframe_track([(0.0, (-6, 0, 56)), (0.18, (18, 0, 46)), (0.45, (-32, 0, 28)), (0.8, (-10, 0, 52)), (1.0, (-4, 0, 58))], u)
        r_arm = sample_keyframe_track([(0.0, (-4, 0, -64)), (0.18, (20, 0, -52)), (0.45, (-28, 0, -24)), (0.8, (-8, 0, -56)), (1.0, (-2, 0, -68))], u)
        spine_r = sample_keyframe_track([(0.0, (4, 0, 0)), (0.18, (16, 0, 0)), (0.45, (-4, 0, 0)), (0.8, (6, 0, 0)), (1.0, (2, 0, 0))], u)
        rot = {
            "Hips": (0.0, 0.0, 0.0),
            "Spine": spine_r,
            "Chest": (spine_r[0] * 0.6, 0.0, 0.0),
            "Head": (-spine_r[0] * 0.8, 0.0, 0.0),
            "LeftUpperArm": l_arm,
            "LeftLowerArm": (0.0, 36.0, 8.0),
            "LeftHand": (6.0, 8.0, -54.0),
            "RightUpperArm": r_arm,
            "RightLowerArm": (0.0, -38.0, -8.0),
            "RightHand": (0.0, 0.0, 8.0),
            "LeftUpperLeg": lu_leg,
            "LeftLowerLeg": ll_leg,
            "RightUpperLeg": ru_leg,
            "RightLowerLeg": rl_leg,
            "CapeUpper": (22.0, 0.0, 0.0),
            "CapeMid": (24.0, 0.0, 0.0),
            "CapeLower": (20.0, 0.0, 0.0),
            "Bow_UpperLimb": (0.0, 0.0, 0.0),
            "Bow_LowerLimb": (0.0, 0.0, 0.0),
        }
        return rot, {"Hips": hip_y, "Bow_StringMid": (0.0, 0.0, 0.0)}

    def pose_aim(u, _t):
        s = math.sin(u * 2.0 * math.pi)
        rot = {
            "Hips": (2.0, 44.0, 0.0),
            "Spine": (2.0, 8.0, 0.0),
            "Chest": (2.0, 8.0, 0.0),
            "UpperChest": (1.0, 6.0, 0.0),
            "Neck": (0.0, -32.0, 0.0),
            "Head": (-2.0, -34.0, 0.0),
            "LeftShoulder": (0.0, 8.0, 4.0),
            "LeftUpperArm": (2.0, 18.0, 2.0 + s * 0.6),
            "LeftLowerArm": (0.0, 8.0, 0.0),
            "LeftHand": (0.0, -8.0, 0.0),
            "RightShoulder": (0.0, -24.0, 6.0),
            "RightUpperArm": (14.0, -46.0, 12.0 + s * 0.6),
            "RightLowerArm": (-12.0, -104.0, 6.0),
            "RightHand": (0.0, -12.0, 4.0),
            "LeftUpperLeg": (-10.0, -18.0, -8.0),
            "LeftLowerLeg": (18.0, 0.0, 0.0),
            "LeftFoot": (-8.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, -28.0, 10.0),
            "RightLowerLeg": (14.0, 0.0, 0.0),
            "RightFoot": (-14.0, 0.0, 0.0),
            "CapeUpper": (8.0 + s * 1.5, 0.0, 0.0),
            "CapeMid": (6.0 + s * 2.0, 0.0, 0.0),
            "CapeLower": (4.0 - s * 2.0, 0.0, 0.0),
            "Bow_UpperLimb": (-11.0, 0.0, 0.0),
            "Bow_LowerLimb": (11.0, 0.0, 0.0),
        }
        pos = {"Hips": (0.0, -0.025 + s * 0.004, 0.0), "Bow_StringMid": (0.0, 0.0, -0.34)}
        return rot, pos

    def pose_shoot(u, _t):
        str_pull = sample_keyframe_track([(0.0, (0, 0, -0.34)), (0.10, (0, 0, 0.04)), (0.24, (0, 0, -0.03)), (0.42, (0, 0, 0.0)), (1.0, (0, 0, -0.30))], u)
        limb_flex = sample_keyframe_track([(0.0, (-11.0, 0, 0)), (0.12, (3.0, 0, 0)), (0.28, (-2.0, 0, 0)), (0.45, (0.0, 0, 0)), (1.0, (-9.0, 0, 0))], u)
        r_elbow = sample_keyframe_track([(0.0, (-12, -104, 6)), (0.16, (-14, -120, 10)), (0.50, (-12, -112, 8)), (1.0, (-12, -104, 6))], u)
        l_arm_recoil = sample_keyframe_track([(0.0, (2, 18, 2)), (0.15, (0, 14, -4)), (0.50, (2, 18, 2)), (1.0, (2, 18, 2))], u)
        rot = {
            "Hips": (2.0, 44.0, 0.0),
            "Spine": (2.0, 8.0, 0.0),
            "Chest": (2.0, 8.0, 0.0),
            "UpperChest": (1.0, 6.0, 0.0),
            "Neck": (0.0, -32.0, 0.0),
            "Head": (-2.0, -34.0, 0.0),
            "LeftShoulder": (0.0, 8.0, 4.0),
            "LeftUpperArm": l_arm_recoil,
            "LeftLowerArm": (0.0, 8.0, 0.0),
            "LeftHand": (0.0, -8.0, 0.0),
            "RightShoulder": (0.0, -24.0, 6.0),
            "RightUpperArm": (14.0, -46.0, 12.0),
            "RightLowerArm": r_elbow,
            "RightHand": (0.0, -12.0, 4.0),
            "LeftUpperLeg": (-10.0, -18.0, -8.0),
            "LeftLowerLeg": (18.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, -28.0, 10.0),
            "RightLowerLeg": (14.0, 0.0, 0.0),
            "CapeUpper": (10.0, 0.0, 0.0),
            "CapeMid": (8.0, 0.0, 0.0),
            "CapeLower": (6.0, 0.0, 0.0),
            "Bow_UpperLimb": limb_flex,
            "Bow_LowerLimb": (-limb_flex[0], 0.0, 0.0),
        }
        return rot, {"Hips": (0.0, -0.025, 0.0), "Bow_StringMid": str_pull}

    def pose_hit(u, _t):
        recoil = sample_keyframe_track([(0.0, (0, 0, 0)), (0.25, (-20, 10, -8)), (0.65, (-10, 4, -4)), (1.0, (0, 0, 0))], u)
        rot = {
            "Hips": (recoil[0] * 0.3, recoil[1] * 0.5, 0.0),
            "Spine": recoil,
            "Chest": (recoil[0] * 0.7, 0.0, 0.0),
            "Head": (recoil[0] * 0.8, -recoil[1] * 0.5, 0.0),
            "LeftUpperArm": (-4.0, 0.0, 56.0),
            "LeftLowerArm": (0.0, 28.0, 8.0),
            "LeftHand": (6.0, 8.0, -54.0),
            "RightUpperArm": (-4.0, 0.0, -58.0),
            "RightLowerArm": (0.0, -28.0, -8.0),
            "RightHand": (0.0, 0.0, 8.0),
            "LeftUpperLeg": (-6.0, 0.0, -4.0),
            "LeftLowerLeg": (10.0, 0.0, 0.0),
            "RightUpperLeg": (6.0, 0.0, 4.0),
            "RightLowerLeg": (8.0, 0.0, 0.0),
            "Bow_UpperLimb": (0.0, 0.0, 0.0),
            "Bow_LowerLimb": (0.0, 0.0, 0.0),
        }
        return rot, {"Hips": (0.0, -0.02, -0.04 * math.sin(u * math.pi)), "Bow_StringMid": (0.0, 0.0, 0.0)}

    def pose_defeat(u, _t):
        hip_p = sample_keyframe_track([(0.0, (0, 0, 0)), (0.35, (0, -0.28, -0.05)), (0.75, (0, -0.58, -0.18)), (1.0, (0, -0.78, -0.25))], u)
        hip_r = sample_keyframe_track([(0.0, (0, 0, 0)), (0.35, (18, 0, 0)), (0.75, (55, 0, 6)), (1.0, (82, 0, 8))], u)
        l_leg = sample_keyframe_track([(0.0, (-2, 0, -4)), (0.4, (-45, 0, -4)), (1.0, (-20, 0, -6))], u)
        l_knee = sample_keyframe_track([(0.0, (4, 0, 0)), (0.4, (92, 0, 0)), (1.0, (32, 0, 0))], u)
        r_leg = sample_keyframe_track([(0.0, (3, 0, 4)), (0.4, (-20, 0, 4)), (1.0, (-8, 0, 8))], u)
        r_knee = sample_keyframe_track([(0.0, (5, 0, 0)), (0.4, (78, 0, 0)), (1.0, (18, 0, 0))], u)
        rot = {
            "Hips": hip_r,
            "Spine": (14.0 * u, 0.0, 0.0),
            "Chest": (12.0 * u, 0.0, 0.0),
            "Head": (18.0 * u, 0.0, 0.0),
            "LeftUpperArm": (-4.0, 0.0, 62.0 - 20.0 * u),
            "LeftLowerArm": (0.0, 32.0, 8.0),
            "LeftHand": (6.0, 8.0, -54.0),
            "RightUpperArm": (-4.0, 0.0, -68.0 + 25.0 * u),
            "RightLowerArm": (0.0, -28.0, -8.0),
            "RightHand": (0.0, 0.0, 8.0),
            "LeftUpperLeg": l_leg,
            "LeftLowerLeg": l_knee,
            "RightUpperLeg": r_leg,
            "RightLowerLeg": r_knee,
            "CapeUpper": (16.0 * u, 0.0, 0.0),
            "CapeMid": (10.0 * u, 0.0, 0.0),
            "Bow_UpperLimb": (0.0, 0.0, 0.0),
            "Bow_LowerLimb": (0.0, 0.0, 0.0),
        }
        return rot, {"Hips": hip_p, "Bow_StringMid": (0.0, 0.0, 0.0)}

    def pose_namaste(u, _t):
        s = math.sin(u * 2.0 * math.pi)
        rot = {
            "Hips": (0.0, 0.0, 0.0),
            "Spine": (4.0 + s * 0.8, 0.0, 0.0),
            "Chest": (4.0 + s * 0.8, 0.0, 0.0),
            "UpperChest": (2.0 + s * 0.6, 0.0, 0.0),
            "Head": (10.0 + s * 1.2, 0.0, 0.0),
            "LeftShoulder": (0.0, 14.0, 4.0),
            "LeftUpperArm": (-28.0, 14.0, 46.0),
            "LeftLowerArm": (0.0, 96.0, 26.0),
            "LeftHand": (-76.0, 12.0, 10.0),
            "RightShoulder": (0.0, -14.0, -4.0),
            "RightUpperArm": (-28.0, -14.0, -46.0),
            "RightLowerArm": (0.0, -96.0, -26.0),
            "RightHand": (-76.0, -12.0, -10.0),
            "LeftUpperLeg": (-1.5, -4.0, -2.5),
            "LeftLowerLeg": (3.0, 0.0, 0.0),
            "RightUpperLeg": (1.5, 4.0, 2.5),
            "RightLowerLeg": (3.0, 0.0, 0.0),
            "CapeUpper": (6.0 + s * 1.5, 0.0, 0.0),
            "CapeMid": (4.0 + s * 1.5, 0.0, 0.0),
            "CapeLower": (3.0 - s * 1.5, 0.0, 0.0),
            "Bow_UpperLimb": (0.0, 0.0, 0.0),
            "Bow_LowerLimb": (0.0, 0.0, 0.0),
        }
        return rot, {"Hips": (0.0, -0.008, 0.0), "Bow_StringMid": (0.0, 0.0, 0.0)}

    return [
        make_clip("Lakshmana_Idle", 2.40, True, 24, pose_idle),
        make_clip("Lakshmana_Walk", 1.00, True, 30, pose_walk),
        make_clip("Lakshmana_Run", 0.65, True, 30, pose_run),
        make_clip("Lakshmana_Jump", 0.90, False, 30, pose_jump),
        make_clip("Lakshmana_Aim", 1.60, True, 24, pose_aim),
        make_clip("Lakshmana_Shoot", 0.45, False, 30, pose_shoot),
        make_clip("Lakshmana_Hit", 0.45, False, 30, pose_hit),
        make_clip("Lakshmana_Defeat", 1.40, False, 24, pose_defeat),
        make_clip("Lakshmana_Namaste", 2.00, True, 24, pose_namaste),
    ]


# ---------------------------------------------------------------------------
# Export GLB, Binary .bytes & Software Rasterizer Previews
# ---------------------------------------------------------------------------

def export_glb(out_path: str, mb: MeshBuilder, bones: List[Dict], tex_paths: List[str], metallic_flags: List[float], roughness_flags: List[float], animations: List[Dict] = None) -> None:
    bin_chunks = bytearray()
    buffer_views = []
    accessors = []

    def append_bytes(raw_bytes: bytes, target: int = None) -> int:
        while len(bin_chunks) % 4 != 0:
            bin_chunks.append(0)
        offset = len(bin_chunks)
        bin_chunks.extend(raw_bytes)
        bv = {"buffer": 0, "byteOffset": offset, "byteLength": len(raw_bytes)}
        if target is not None:
            bv["target"] = target
        buffer_views.append(bv)
        return len(buffer_views) - 1

    def add_accessor(bv_idx: int, comp_type: int, count: int, acc_type: str, min_v=None, max_v=None) -> int:
        acc = {"bufferView": bv_idx, "componentType": comp_type, "count": count, "type": acc_type}
        if min_v is not None:
            acc["min"] = min_v
        if max_v is not None:
            acc["max"] = max_v
        accessors.append(acc)
        return len(accessors) - 1

    pos_arr = np.array([[-p[0], p[1], p[2]] for p in mb.positions], dtype=np.float32)
    nrm_arr = np.array([[-n[0], n[1], n[2]] for n in mb.normals], dtype=np.float32)
    uv_arr = np.array([[uv[0], 1.0 - uv[1]] for uv in mb.uvs], dtype=np.float32)

    joints_arr = np.zeros((len(mb.positions), 4), dtype=np.uint16)
    weights_arr = np.zeros((len(mb.positions), 4), dtype=np.float32)
    for vi, bw in enumerate(mb.weights):
        for k, (bi, w) in enumerate(bw[:4]):
            joints_arr[vi, k] = bi
            weights_arr[vi, k] = w

    pos_bv = append_bytes(pos_arr.tobytes(), 34962)
    nrm_bv = append_bytes(nrm_arr.tobytes(), 34962)
    uv_bv = append_bytes(uv_arr.tobytes(), 34962)
    jnt_bv = append_bytes(joints_arr.tobytes(), 34962)
    wgt_bv = append_bytes(weights_arr.tobytes(), 34962)

    pos_acc = add_accessor(pos_bv, 5126, len(pos_arr), "VEC3", pos_arr.min(axis=0).tolist(), pos_arr.max(axis=0).tolist())
    nrm_acc = add_accessor(nrm_bv, 5126, len(nrm_arr), "VEC3")
    uv_acc = add_accessor(uv_bv, 5126, len(uv_arr), "VEC2")
    jnt_acc = add_accessor(jnt_bv, 5123, len(joints_arr), "VEC4")
    wgt_acc = add_accessor(wgt_bv, 5126, len(weights_arr), "VEC4")

    primitives = []
    for si, tris in enumerate(mb.submeshes):
        flipped = []
        for k in range(0, len(tris), 3):
            flipped.extend([tris[k], tris[k + 2], tris[k + 1]])
        idx_arr = np.array(flipped, dtype=np.uint32)
        idx_bv = append_bytes(idx_arr.tobytes(), 34963)
        idx_acc = add_accessor(idx_bv, 5125, len(idx_arr), "SCALAR")
        attrs = {"POSITION": pos_acc, "NORMAL": nrm_acc, "TEXCOORD_0": uv_acc}
        if len(bones) > 1:
            attrs["JOINTS_0"] = jnt_acc
            attrs["WEIGHTS_0"] = wgt_acc
        primitives.append({"attributes": attrs, "indices": idx_acc, "material": si})

    images, textures, materials = [], [], []
    for si, tpath in enumerate(tex_paths):
        with open(tpath, "rb") as f:
            img_bytes = f.read()
        img_bv = append_bytes(img_bytes)
        images.append({"bufferView": img_bv, "mimeType": "image/png"})
        textures.append({"source": si})
        materials.append({
            "name": mb.submesh_names[si],
            "pbrMetallicRoughness": {
                "baseColorTexture": {"index": si},
                "metallicFactor": metallic_flags[si],
                "roughnessFactor": roughness_flags[si],
            },
            "doubleSided": True,
        })

    nodes = []
    bone_children: Dict[int, List[int]] = {i: [] for i in range(len(bones))}
    root_bones = []
    for i, b in enumerate(bones):
        if b["parent"] >= 0:
            bone_children[b["parent"]].append(i)
        else:
            root_bones.append(i)

    inv_binds_rh = []
    for i, b in enumerate(bones):
        lp = b["localPos"]
        lr = b["localRot"]
        node = {"name": b["name"], "translation": [-lp[0], lp[1], lp[2]], "rotation": [lr[0], -lr[1], -lr[2], lr[3]]}
        if bone_children[i]:
            node["children"] = bone_children[i]
        nodes.append(node)
        m_lh = np.array(b["invBindPose"], dtype=np.float32).reshape((4, 4)).T
        S = np.diag([-1.0, 1.0, 1.0, 1.0]).astype(np.float32)
        m_rh = S @ m_lh @ S
        inv_binds_rh.append(m_rh.T.flatten())

    mesh_node_idx = len(nodes)
    mesh_node = {"name": mb.name, "mesh": 0}
    skins = []
    if len(bones) > 1:
        ibm_arr = np.concatenate(inv_binds_rh).astype(np.float32)
        ibm_bv = append_bytes(ibm_arr.tobytes())
        ibm_acc = add_accessor(ibm_bv, 5126, len(bones), "MAT4")
        mesh_node["skin"] = 0
        skins.append({"inverseBindMatrices": ibm_acc, "joints": list(range(len(bones)))})
    nodes.append(mesh_node)
    scene_children = root_bones + [mesh_node_idx]

    gltf_anims = []
    if animations:
        bone_path_to_idx = {}
        for i, b in enumerate(bones):
            parts = []
            cur = i
            while cur >= 0:
                parts.append(bones[cur]["name"])
                cur = bones[cur]["parent"]
            bone_path_to_idx["/".join(reversed(parts))] = i

        for anim in animations:
            samplers, channels = [], []
            times_arr = np.array(anim["times"], dtype=np.float32)
            t_bv = append_bytes(times_arr.tobytes())
            t_acc = add_accessor(t_bv, 5126, len(times_arr), "SCALAR", [float(times_arr.min())], [float(times_arr.max())])

            for path, quats in anim["rotTracks"].items():
                if path not in bone_path_to_idx:
                    continue
                b_node = bone_path_to_idx[path]
                q_rh = np.array([[q[0], -q[1], -q[2], q[3]] for q in quats], dtype=np.float32)
                q_bv = append_bytes(q_rh.tobytes())
                q_acc = add_accessor(q_bv, 5126, len(q_rh), "VEC4")
                s_idx = len(samplers)
                samplers.append({"input": t_acc, "interpolation": "LINEAR", "output": q_acc})
                channels.append({"sampler": s_idx, "target": {"node": b_node, "path": "rotation"}})

            for path, poss in anim["posTracks"].items():
                if path not in bone_path_to_idx:
                    continue
                b_node = bone_path_to_idx[path]
                p_rh = np.array([[-p[0], p[1], p[2]] for p in poss], dtype=np.float32)
                p_bv = append_bytes(p_rh.tobytes())
                p_acc = add_accessor(p_bv, 5126, len(p_rh), "VEC3")
                s_idx = len(samplers)
                samplers.append({"input": t_acc, "interpolation": "LINEAR", "output": p_acc})
                channels.append({"sampler": s_idx, "target": {"node": b_node, "path": "translation"}})

            if channels:
                gltf_anims.append({"name": anim["name"], "samplers": samplers, "channels": channels})

    while len(bin_chunks) % 4 != 0:
        bin_chunks.append(0)

    gltf_doc = {
        "asset": {"version": "2.0", "generator": "ProjectAyodhya_LakshmanaGenerator"},
        "scene": 0,
        "scenes": [{"nodes": scene_children}],
        "nodes": nodes,
        "meshes": [{"name": mb.name, "primitives": primitives}],
        "materials": materials,
        "textures": textures,
        "images": images,
        "bufferViews": buffer_views,
        "accessors": accessors,
        "buffers": [{"byteLength": len(bin_chunks)}],
    }
    if skins:
        gltf_doc["skins"] = skins
    if gltf_anims:
        gltf_doc["animations"] = gltf_anims

    json_bytes = json.dumps(gltf_doc, separators=(",", ":")).encode("utf-8")
    while len(json_bytes) % 4 != 0:
        json_bytes += b" "

    total_len = 12 + 8 + len(json_bytes) + 8 + len(bin_chunks)
    with open(out_path, "wb") as f:
        f.write(struct.pack("<III", 0x46546C67, 2, total_len))
        f.write(struct.pack("<II", len(json_bytes), 0x4E4F534A))
        f.write(json_bytes)
        f.write(struct.pack("<II", len(bin_chunks), 0x004E4942))
        f.write(bin_chunks)


def eval_skeleton_world_mats(bones: List[Dict], anim: Dict = None, norm_time: float = 0.0, prefix: str = "") -> List[np.ndarray]:
    parent_map = {b["name"]: (bones[b["parent"]]["name"] if b["parent"] >= 0 else None) for b in bones}

    def full_path(bname):
        parts = []
        cur = bname
        while cur is not None:
            parts.append(cur)
            cur = parent_map[cur]
        return prefix + "/".join(reversed(parts))

    frame_idx = 0
    if anim is not None:
        frame_idx = min(len(anim["times"]) - 1, max(0, int(round(norm_time * (len(anim["times"]) - 1)))))

    world_mats = []
    for b in bones:
        lp = list(b["localPos"])
        lr = list(b["localRot"])
        if anim is not None:
            p = full_path(b["name"])
            if p in anim["rotTracks"]:
                lr = anim["rotTracks"][p][frame_idx]
            if p in anim["posTracks"]:
                lp = anim["posTracks"][p][frame_idx]
        lm = mat4_from_trs(tuple(lp), tuple(lr))
        wm = lm if b["parent"] < 0 else (world_mats[b["parent"]] @ lm)
        world_mats.append(wm)
    return world_mats


def skin_mesh_positions(mb: MeshBuilder, bones: List[Dict], world_mats: List[np.ndarray]) -> np.ndarray:
    skin_mats = []
    for i, b in enumerate(bones):
        inv_b = np.array(b["invBindPose"], dtype=np.float64).reshape((4, 4)).T
        skin_mats.append(world_mats[i] @ inv_b)

    pts = np.array(mb.positions, dtype=np.float64)
    out = np.zeros_like(pts)
    for vi, p in enumerate(pts):
        p4 = np.array([p[0], p[1], p[2], 1.0])
        res = np.zeros(4, dtype=np.float64)
        for bi, w in mb.weights[vi]:
            res += w * (skin_mats[bi] @ p4)
        out[vi] = res[:3]
    return out


def render_preview(out_path: str, mesh_batches: List[Tuple[MeshBuilder, np.ndarray, List[np.ndarray]]], cam_pos: Tuple[float, float, float], look_at: Tuple[float, float, float], width: int = 560, height: int = 720, fov_deg: float = 34.0) -> None:
    color_buf = np.full((height, width, 3), 245, dtype=np.uint8)
    z_buf = np.full((height, width), 1e9, dtype=np.float32)

    cam = np.array(cam_pos, dtype=np.float64)
    tgt = np.array(look_at, dtype=np.float64)
    fwd = tgt - cam
    fwd /= np.linalg.norm(fwd)
    right = np.cross(np.array([0.0, 1.0, 0.0]), fwd)
    right /= np.linalg.norm(right)
    up = np.cross(fwd, right)

    f = 1.0 / math.tan(math.radians(fov_deg) * 0.5)
    aspect = width / float(height)
    # Symmetric front-top key light so face lighting symmetry is easy to inspect
    light_dir = np.array([0.0, 0.55, 0.84])
    light_dir /= np.linalg.norm(light_dir)

    for mb, pts, tex_imgs in mesh_batches:
        uvs = np.array(mb.uvs, dtype=np.float64)
        # Compute smooth vertex normals for realistic preview shading matching URP Lit!
        v_acc = np.zeros_like(pts)
        for tris in mb.submeshes:
            for k in range(0, len(tris), 3):
                i0, i1, i2 = tris[k], tris[k + 1], tris[k + 2]
                fn = np.cross(pts[i1] - pts[i0], pts[i2] - pts[i0])
                v_acc[i0] += fn
                v_acc[i1] += fn
                v_acc[i2] += fn
        v_lens = np.linalg.norm(v_acc, axis=1, keepdims=True)
        v_nrms = v_acc / np.where(v_lens < 1e-8, 1.0, v_lens)

        for si, tris in enumerate(mb.submeshes):
            tex = tex_imgs[si]
            th, tw = tex.shape[0], tex.shape[1]
            for k in range(0, len(tris), 3):
                i0, i1, i2 = tris[k], tris[k + 1], tris[k + 2]
                v0, v1, v2 = pts[i0], pts[i1], pts[i2]
                fn = np.cross(v1 - v0, v2 - v0)
                fn_len = np.linalg.norm(fn)
                if fn_len < 1e-8:
                    continue
                n0_l = max(0.34, 0.46 + 0.54 * max(0.0, float(np.dot(v_nrms[i0], light_dir))))
                n1_l = max(0.34, 0.46 + 0.54 * max(0.0, float(np.dot(v_nrms[i1], light_dir))))
                n2_l = max(0.34, 0.46 + 0.54 * max(0.0, float(np.dot(v_nrms[i2], light_dir))))

                proj = []
                skip = False
                for v in (v0, v1, v2):
                    d = v - cam
                    cz = float(np.dot(d, fwd))
                    if cz <= 0.1:
                        skip = True
                        break
                    cx = float(np.dot(d, right)) * f / (aspect * cz)
                    cy = float(np.dot(d, up)) * f / cz
                    sx = (cx * 0.5 + 0.5) * width
                    sy = (0.5 - cy * 0.5) * height
                    proj.append((sx, sy, cz))
                if skip:
                    continue

                (x0, y0, z0), (x1, y1, z1), (x2, y2, z2) = proj
                area = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0)
                if abs(area) < 0.05:
                    continue

                minx = max(0, int(math.floor(min(x0, x1, x2))))
                maxx = min(width - 1, int(math.ceil(max(x0, x1, x2))))
                miny = max(0, int(math.floor(min(y0, y1, y2))))
                maxy = min(height - 1, int(math.ceil(max(y0, y1, y2))))
                if minx > maxx or miny > maxy:
                    continue

                px = np.arange(minx, maxx + 1, dtype=np.float32) + 0.5
                py = np.arange(miny, maxy + 1, dtype=np.float32) + 0.5
                gxx, gyy = np.meshgrid(px, py)

                w0 = ((x1 - gxx) * (y2 - gyy) - (x2 - gxx) * (y1 - gyy)) / area
                w1 = ((x2 - gxx) * (y0 - gyy) - (x0 - gxx) * (y2 - gyy)) / area
                w2 = 1.0 - w0 - w1
                inside = (w0 >= -1e-4) & (w1 >= -1e-4) & (w2 >= -1e-4)
                if not np.any(inside):
                    continue

                zz = w0 * z0 + w1 * z1 + w2 * z2
                sub_z = z_buf[miny:maxy + 1, minx:maxx + 1]
                vis = inside & (zz < sub_z)
                if not np.any(vis):
                    continue

                sub_z[vis] = zz[vis]
                uu = np.mod(w0[vis] * uvs[i0, 0] + w1[vis] * uvs[i1, 0] + w2[vis] * uvs[i2, 0], 1.0)
                vv = np.mod(w0[vis] * uvs[i0, 1] + w1[vis] * uvs[i1, 1] + w2[vis] * uvs[i2, 1], 1.0)
                ndotl_px = (w0[vis] * n0_l + w1[vis] * n1_l + w2[vis] * n2_l)[:, None]
                tx = (uu * (tw - 1)).astype(np.int32)
                ty = ((1.0 - vv) * (th - 1)).astype(np.int32)
                rgb = np.clip(tex[ty, tx, :3].astype(np.float32) * ndotl_px, 0, 255).astype(np.uint8)
                sub_c = color_buf[miny:maxy + 1, minx:maxx + 1]
                sub_c[vis] = rgb

    Image.fromarray(color_buf, "RGB").save(out_path)


def validate_mesh(mb: MeshBuilder, bones: List[Dict]) -> None:
    assert len(mb.positions) == len(mb.normals) == len(mb.uvs) == len(mb.weights)
    for vi, bw in enumerate(mb.weights):
        s = sum(w for _, w in bw)
        assert abs(s - 1.0) < 1e-4, f"{mb.name} vertex {vi} weights sum={s}"
        for bi, _ in bw:
            assert 0 <= bi < len(bones), f"{mb.name} invalid bone idx {bi}"
    rest_mats = eval_skeleton_world_mats(bones)
    rest_pts = skin_mesh_positions(mb, bones, rest_mats)
    err = np.max(np.abs(rest_pts - np.array(mb.positions)))
    assert err < 1e-5, f"{mb.name} rest skinning error={err}"
    print(f"Verified {mb.name}: {len(mb.positions)} verts, {mb.total_triangles()} tris, {len(bones)} bones, rest_err={err:.2e}")


def _write_str(buf: bytearray, text: str) -> None:
    raw = text.encode("utf-8")
    buf.extend(struct.pack("<H", len(raw)))
    buf.extend(raw)


def _write_mesh_bin(buf: bytearray, mb: MeshBuilder, bones: List[Dict]) -> None:
    _write_str(buf, mb.name)
    buf.extend(struct.pack("<H", len(mb.submesh_names)))
    for sname in mb.submesh_names:
        _write_str(buf, sname)

    buf.extend(struct.pack("<I", len(mb.positions)))
    for vi in range(len(mb.positions)):
        p = mb.positions[vi]
        n = mb.normals[vi]
        uv = mb.uvs[vi]
        bw = mb.weights[vi]
        buf.extend(struct.pack("<8fB", p[0], p[1], p[2], n[0], n[1], n[2], uv[0], uv[1], len(bw)))
        for bi, w in bw:
            buf.extend(struct.pack("<Hf", bi, w))

    for tris in mb.submeshes:
        buf.extend(struct.pack("<I", len(tris)))
        if tris:
            buf.extend(struct.pack(f"<{len(tris)}I", *tris))

    buf.extend(struct.pack("<H", len(bones)))
    for b in bones:
        _write_str(buf, b["name"])
        buf.extend(struct.pack("<h", b["parent"]))
        buf.extend(struct.pack("<3f", *b["localPos"]))
        buf.extend(struct.pack("<4f", *b["localRot"]))
        buf.extend(struct.pack("<16f", *b["invBindPose"]))


def write_binary_data(
    out_path: str,
    char_mb: MeshBuilder,
    char_bones: List[Dict],
    bow_mb: MeshBuilder,
    bow_bones: List[Dict],
    arrow_mb: MeshBuilder,
    arrow_bones: List[Dict],
    quiver_mb: MeshBuilder,
    quiver_bones: List[Dict],
    animations: List[Dict],
) -> None:
    buf = bytearray(b"LAKS3D01")
    _write_mesh_bin(buf, char_mb, char_bones)
    _write_mesh_bin(buf, bow_mb, bow_bones)
    _write_mesh_bin(buf, arrow_mb, arrow_bones)
    _write_mesh_bin(buf, quiver_mb, quiver_bones)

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

    char_bones = build_lakshmana_skeleton()
    bow_bones = build_bow_skeleton()
    root_bone = [{"name": "Root", "parent": -1, "localPos": [0, 0, 0], "localRot": [0, 0, 0, 1], "worldPos": [0, 0, 0], "invBindPose": [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1]}]

    char_mb = build_lakshmana_mesh(char_bones)
    bow_mb = build_lakshmana_bow_mesh(bow_bones)
    arrow_mb = build_arrow_mesh()
    quiver_mb = build_quiver_mesh()

    validate_mesh(char_mb, char_bones)
    validate_mesh(bow_mb, bow_bones)
    validate_mesh(arrow_mb, root_bone)
    validate_mesh(quiver_mb, root_bone)

    animations = build_animations(char_bones, bow_bones)
    print(f"Generated {len(animations)} animations:", [a["name"] for a in animations])

    bytes_path = os.path.join(DATA_DIR, "Lakshmana3DData.bytes")
    write_binary_data(bytes_path, char_mb, char_bones, bow_mb, bow_bones, arrow_mb, root_bone, quiver_mb, root_bone, animations)
    print(f"Saved Unity 3D binary data -> {bytes_path} ({os.path.getsize(bytes_path) / 1024:.1f} KB)")

    tex_files = [
        os.path.join(TEX_DIR, "Lakshmana_Skin.png"),
        os.path.join(TEX_DIR, "Lakshmana_Hair.png"),
        os.path.join(TEX_DIR, "Lakshmana_Dhoti.png"),
        os.path.join(TEX_DIR, "Lakshmana_Angavastram.png"),
        os.path.join(TEX_DIR, "Lakshmana_Ornaments.png"),
    ]
    props_tex_file = os.path.join(TEX_DIR, "Lakshmana_Props.png")

    export_glb(
        os.path.join(EXPORT_DIR, "Lakshmana.glb"),
        char_mb, char_bones, tex_files,
        [0.0, 0.0, 0.05, 0.0, 0.45], [0.55, 0.70, 0.48, 0.70, 0.40],
        animations=animations,
    )
    export_glb(os.path.join(EXPORT_DIR, "LakshmanaBow.glb"), bow_mb, bow_bones, [props_tex_file], [0.65], [0.35])
    export_glb(os.path.join(EXPORT_DIR, "LakshmanaArrow.glb"), arrow_mb, root_bone, [props_tex_file], [0.35], [0.45])
    export_glb(os.path.join(EXPORT_DIR, "LakshmanaQuiver.glb"), quiver_mb, root_bone, [props_tex_file], [0.25], [0.60])
    print("Exported portable GLB models ->", EXPORT_DIR)

    tex_imgs = [np.array(Image.open(p).convert("RGB")) for p in tex_files]
    props_img = [np.array(Image.open(props_tex_file).convert("RGB"))]

    def render_pose(filename: str, anim_obj: Dict = None, norm_t: float = 0.0, cam_pos=(0.35, 1.05, 3.35), look=(0.0, 0.95, 0.0)):
        c_mats = eval_skeleton_world_mats(char_bones, anim_obj, norm_t)
        c_pts = skin_mesh_positions(char_mb, char_bones, c_mats)

        idx_map = {b["name"]: i for i, b in enumerate(char_bones)}
        bow_socket_m = c_mats[idx_map["BowHandSocket"]]
        b_local_mats = eval_skeleton_world_mats(bow_bones, anim_obj, norm_t, prefix="Hips/Spine/Chest/UpperChest/LeftShoulder/LeftUpperArm/LeftLowerArm/LeftHand/BowHandSocket/Lakshmana_Bow/")
        b_world_mats = [bow_socket_m @ m for m in b_local_mats]
        b_pts = skin_mesh_positions(bow_mb, bow_bones, b_world_mats)

        q_socket_m = c_mats[idx_map["QuiverBackSocket"]]
        q_pts = (q_socket_m @ np.column_stack([np.array(quiver_mb.positions), np.ones(len(quiver_mb.positions))]).T).T[:, :3]

        batches = [(char_mb, c_pts, tex_imgs), (bow_mb, b_pts, props_img), (quiver_mb, q_pts, props_img)]
        if anim_obj and anim_obj["name"] in ("Lakshmana_Aim", "Lakshmana_Shoot"):
            bow_root_p = b_world_mats[0][:3, 3]
            bow_str_p = b_world_mats[3][:3, 3]
            fwd_v = bow_root_p - bow_str_p
            fwd_v /= max(1e-6, np.linalg.norm(fwd_v))
            up_v = b_world_mats[0][:3, 1]
            right_v = np.cross(up_v, fwd_v)
            right_v /= max(1e-6, np.linalg.norm(right_v))
            up_v = np.cross(fwd_v, right_v)
            arr_m = np.eye(4)
            arr_m[:3, 0] = right_v
            arr_m[:3, 1] = up_v
            arr_m[:3, 2] = fwd_v
            arr_m[:3, 3] = bow_str_p + fwd_v * 0.44
            a_pts = (arr_m @ np.column_stack([np.array(arrow_mb.positions), np.ones(len(arrow_mb.positions))]).T).T[:, :3]
            batches.append((arrow_mb, a_pts, props_img))

        render_preview(os.path.join(PREVIEW_DIR, filename), batches, cam_pos, look)

    anim_map = {a["name"]: a for a in animations}
    render_pose("lakshmana_01_front_idle.png", anim_map["Lakshmana_Idle"], 0.25, cam_pos=(0.0, 1.02, 3.35), look=(0.0, 0.94, 0.0))
    render_pose("lakshmana_02_side_idle.png", anim_map["Lakshmana_Idle"], 0.25, cam_pos=(3.2, 1.02, 0.15), look=(0.0, 0.94, 0.0))
    render_pose("lakshmana_03_back_idle.png", anim_map["Lakshmana_Idle"], 0.25, cam_pos=(0.0, 1.08, -3.35), look=(0.0, 0.94, 0.0))
    render_pose("lakshmana_04_walk.png", anim_map["Lakshmana_Walk"], 0.25, cam_pos=(2.2, 1.08, 2.3), look=(0.0, 0.95, 0.0))
    render_pose("lakshmana_05_aim.png", anim_map["Lakshmana_Aim"], 0.25, cam_pos=(2.2, 1.25, 2.2), look=(0.0, 1.15, 0.25))
    render_pose("lakshmana_06_face_front.png", None, 0.0, cam_pos=(0.0, 1.66, 0.68), look=(0.0, 1.65, 0.0))
    render_pose("lakshmana_07_face_3quarter.png", None, 0.0, cam_pos=(0.45, 1.67, 0.52), look=(0.0, 1.65, 0.0))
    render_pose("lakshmana_08_face_side.png", None, 0.0, cam_pos=(0.66, 1.66, 0.04), look=(0.0, 1.65, 0.0))
    render_pose("lakshmana_09_sandals.png", None, 0.0, cam_pos=(0.38, 0.24, 0.55), look=(0.0, 0.06, 0.05))
    print("Rendered verification previews ->", PREVIEW_DIR)


if __name__ == "__main__":
    main()
