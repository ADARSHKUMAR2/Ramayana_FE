#!/usr/bin/env python3
"""
Procedural 3D Sculpting, Rigging, Skinning, Animation, and Export Pipeline
for Lord Rama, Kodanda Bow, Arrow, and Quiver (Project Ayodhya).

Outputs:
  1. Assets/Art/Characters/Rama/Data/Rama3DData.json  (consumed by Unity Editor builder)
  2. 3DExports/Rama/{Rama,KodandaBow,RamaArrow,RamaQuiver}.glb (portable glTF 2.0)
  3. Tools/previews/*.png (multi-angle & pose visual verification renders)
"""

import json
import math
import os
import struct
from typing import Dict, List, Tuple
import numpy as np
from PIL import Image


ROOT_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TEX_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Characters", "Rama", "Textures")
DATA_DIR = os.path.join(ROOT_DIR, "Assets", "Art", "Characters", "Rama", "Data")
EXPORT_DIR = os.path.join(ROOT_DIR, "3DExports", "Rama")
PREVIEW_DIR = os.path.join(ROOT_DIR, "Tools", "previews")


# ---------------------------------------------------------------------------
# Math helpers (Unity Left-Handed: +X Right, +Y Up, +Z Forward)
# ---------------------------------------------------------------------------

def quat_from_euler_xyz(rx_deg: float, ry_deg: float, rz_deg: float) -> Tuple[float, float, float, float]:
    """Quaternion (x, y, z, w) matching Unity Transform.localEulerAngles (Z, X, Y intrinsic = Y*X*Z)."""
    rx = math.radians(rx_deg) * 0.5
    ry = math.radians(ry_deg) * 0.5
    rz = math.radians(rz_deg) * 0.5
    cx, sx = math.cos(rx), math.sin(rx)
    cy, sy = math.cos(ry), math.sin(ry)
    cz, sz = math.cos(rz), math.sin(rz)
    # Unity applies Z then X then Y in local space: q = qY * qX * qZ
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


def quat_mul(q1, q2):
    x1, y1, z1, w1 = q1
    x2, y2, z2, w2 = q2
    return (
        w1 * x2 + x1 * w2 + y1 * z2 - z1 * y2,
        w1 * y2 - x1 * z2 + y1 * w2 + z1 * x2,
        w1 * z2 + x1 * y2 - y1 * x2 + z1 * w2,
        w1 * w2 - x1 * x2 - y1 * y2 - z1 * z2,
    )


def quat_slerp(q1, q2, t: float):
    dot = sum(a * b for a, b in zip(q1, q2))
    if dot < 0.0:
        q2 = tuple(-b for b in q2)
        dot = -dot
    if dot > 0.9995:
        res = tuple(a + t * (b - a) for a, b in zip(q1, q2))
        n = math.sqrt(sum(c * c for c in res))
        return tuple(c / n for c in res)
    theta0 = math.acos(min(1.0, dot))
    sin0 = math.sin(theta0)
    w1 = math.sin((1.0 - t) * theta0) / sin0
    w2 = math.sin(t * theta0) / sin0
    return tuple(w1 * a + w2 * b for a, b in zip(q1, q2))


# ---------------------------------------------------------------------------
# Mesh Builder (Left-Handed Unity Winding: outward algebraic cross(v1-v0, v2-v0))
# ---------------------------------------------------------------------------

class MeshBuilder:
    """Multi-submesh builder with skin weights (up to 4 bone influences per vertex)."""

    def __init__(self, name: str, submesh_names: List[str]):
        self.name = name
        self.submesh_names = submesh_names
        self.positions: List[Tuple[float, float, float]] = []
        self.normals: List[Tuple[float, float, float]] = []
        self.uvs: List[Tuple[float, float]] = []
        self.weights: List[List[Tuple[int, float]]] = []  # [(bone_idx, weight), ...]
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
        # Normalize weights and keep top 4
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
        # i0 -> i1 -> i2 -> i3 around quad perimeter; outward cross(p1-p0, p2-p0)
        if not alt_diag:
            self.submeshes[submesh].extend([i0, i1, i2, i0, i2, i3])
        else:
            self.submeshes[submesh].extend([i1, i2, i3, i1, i3, i0])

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
        """Build a watertight tube/loft from ring cross-sections.
        Assumes each ring winds from +X toward +Z around +Y (or along a local frame where
        increasing ring index moves 'up/along', and increasing segment angle moves right-hand around axis
        so that cross(next_ring - curr, next_seg - curr) points outward).
        """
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

        # Check winding on first quad using centroid
        pts_all = np.array([p for ring in rings for p in ring], dtype=np.float64)
        center = pts_all.mean(axis=0)
        p00 = np.array(rings[0][0])
        p10 = np.array(rings[0][1 % n_seg])
        p01 = np.array(rings[1][0])
        outward_est = ((p00 + p10 + p01) / 3.0) - center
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
            c_uv = ring_uvs[0][0]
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
            c_uv = ring_uvs[last][0]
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

            # Choose stable reference vector not collinear with t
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
            # (normal, corner offsets in CW order from outside)
            ((-hx, -hy, hz), (-hx, hy, hz), (hx, hy, hz), (hx, -hy, hz)),     # +Z? Wait: check cross!
            ((hx, -hy, -hz), (hx, hy, -hz), (-hx, hy, -hz), (-hx, -hy, -hz)), # -Z
            ((hx, -hy, hz), (hx, hy, hz), (hx, hy, -hz), (hx, -hy, -hz)),     # +X
            ((-hx, -hy, -hz), (-hx, hy, -hz), (-hx, hy, hz), (-hx, -hy, hz)), # -X
            ((-hx, hy, hz), (-hx, hy, -hz), (hx, hy, -hz), (hx, hy, hz)),     # +Y
            ((-hx, -hy, -hz), (-hx, -hy, hz), (hx, -hy, hz), (hx, -hy, -hz)), # -Y
        ]
        # Verify each face's outward cross product:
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
                # Outward normal in Unity LH = cross(v1 - v0, v2 - v0)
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
# Skeleton Definitions
# ---------------------------------------------------------------------------

def build_rama_skeleton() -> List[Dict]:
    """27-bone Humanoid-compatible skeleton + Cape + Bow/Arrow/Quiver sockets."""
    # Each entry: (name, parent_name, world_pos, local_euler_deg)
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

        # Back Quiver & Flowing Angavastram Cape
        ("QuiverBackSocket", "UpperChest", (0.09, 1.33, -0.175), (14, 175, -24)),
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
            "invBindPose": [float(v) for v in inv_bind.T.flatten()],  # column-major for Unity Matrix4x4 / glTF
        })
    return bones


def build_bow_skeleton() -> List[Dict]:
    """4-bone Kodanda Bow rig so upper/lower limbs and string flex dynamically."""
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
# Sculpt Lord Rama Mesh (Matches Reference Image)
# ---------------------------------------------------------------------------

def build_rama_mesh(bones: List[Dict]) -> MeshBuilder:
    b_idx = {b["name"]: i for i, b in enumerate(bones)}
    # Submeshes: 0=Skin, 1=Hair, 2=Dhoti, 3=Angavastram, 4=GoldOrnaments
    mb = MeshBuilder("Rama_Mesh", ["Rama_Skin", "Rama_Hair", "Rama_Dhoti", "Rama_Angavastram", "Rama_GoldOrnaments"])

    # Helper weight functions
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

    # --- 1. TORSO & NECK (Skin: Submesh 0) ---
    torso_levels = [
        # (y, rx, rz_front, rz_back, z_shift)
        (0.92, 0.155, 0.115, 0.120, 0.00),
        (1.02, 0.145, 0.105, 0.110, 0.00),
        (1.13, 0.150, 0.112, 0.110, 0.005),
        (1.25, 0.175, 0.130, 0.120, 0.010),  # ribcage / lower chest
        (1.36, 0.195, 0.132, 0.122, 0.008),  # pectorals
        (1.44, 0.170, 0.105, 0.105, 0.000),  # upper shoulders/clavicle
        (1.495, 0.056, 0.052, 0.056, -0.010), # base neck
        (1.575, 0.044, 0.042, 0.046, -0.012), # upper neck (shifted slightly back for clean chin overhang)
    ]
    n_tseg = 18
    t_rings, t_uvs = [], []
    for li, (y, rx, rzf, rzb, zs) in enumerate(torso_levels):
        ring, uv_row = [], []
        for s in range(n_tseg):
            ang = 2.0 * math.pi * (s / float(n_tseg))
            ca, sa = math.cos(ang), math.sin(ang)
            rz = rzf if sa >= 0 else rzb
            # Sculpt pectoral fullness & spine furrow
            chest_bump = 0.012 if (1.28 <= y <= 1.40 and sa > 0.35 and abs(ca) > 0.15) else 0.0
            spine_dip = -0.010 if (sa < -0.75 and abs(ca) < 0.25 and 1.1 <= y <= 1.4) else 0.0
            px = rx * ca
            pz = zs + (rz + chest_bump + spine_dip) * sa
            ring.append((px, y, pz))
            uv_row.append((0.08 + 0.34 * (s / float(n_tseg)), 0.1 + 0.8 * (li / float(len(torso_levels) - 1))))
        t_rings.append(ring)
        t_uvs.append(uv_row)
    mb.add_tube(0, t_rings, t_uvs, w_torso, closed_loop=True, cap_start=True, cap_end=True)

    def smoothstep(edge0: float, edge1: float, x: float) -> float:
        t = max(0.0, min(1.0, (x - edge0) / (edge1 - edge0)))
        return t * t * (3.0 - 2.0 * t)

    # --- 2. SYMMETRICAL, NON-OVAL SCULPTED WARRIOR HEAD & FACE (Skin: Submesh 0) ---
    def head_half_width(v_lat: float) -> float:
        pts = [
            (0.00, 0.008),
            (0.03, 0.022),
            (0.07, 0.033),
            (0.14, 0.052),
            (0.23, 0.068),
            (0.33, 0.076),
            (0.43, 0.081),
            (0.57, 0.080),
            (0.71, 0.076),
            (0.85, 0.066),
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
            chin_w = math.exp(-((aca / 0.28) ** 2)) * math.exp(-(((v_lat - 0.105) / 0.055) ** 2))
            hz += 0.007 * chin_w
            mento_dip = math.exp(-((aca / 0.22) ** 2)) * math.exp(-(((v_lat - 0.175) / 0.028) ** 2))
            hz -= 0.0022 * mento_dip

            gonion_w = math.exp(-(((aca - 0.75) / 0.18) ** 2)) * math.exp(-(((v_lat - 0.23) / 0.07) ** 2))
            hx += math.copysign(0.003 * gonion_w, ca)

            cheek_w = math.exp(-(((aca - 0.48) / 0.20) ** 2)) * math.exp(-(((v_lat - 0.39) / 0.07) ** 2))
            hz += 0.004 * cheek_w

            eye_side = math.exp(-(((aca - 0.32) / 0.16) ** 2))
            eye_vert = math.exp(-(((v_lat - 0.475) / 0.058) ** 2))
            hz -= 0.0045 * eye_side * eye_vert

            brow_w = math.exp(-((aca / 0.54) ** 2)) * math.exp(-(((v_lat - 0.535) / 0.042) ** 2))
            hz += 0.0042 * brow_w

            if 0.29 <= v_lat <= 0.535:
                nose_lat = math.exp(-((aca / 0.118) ** 2))
                if v_lat >= 0.365:
                    nose_prof = smoothstep(0.535, 0.365, v_lat) ** 0.88
                else:
                    nose_prof = 0.30 + 0.70 * smoothstep(0.29, 0.365, v_lat) ** 1.1
                hz += 0.0135 * nose_lat * nose_prof

            lip_w = math.exp(-((aca / 0.21) ** 2)) * math.exp(-(((v_lat - 0.242) / 0.044) ** 2))
            hz += 0.0048 * lip_w

        return (hx, hy, hz)

    head_rings, head_uvs = [], []
    lat_n, lon_n = 34, 48
    for i in range(lat_n + 1):
        v_lat = i / float(lat_n)  # 0=chin bottom, 1=crown top
        ring, uv_row = [], []
        for j in range(lon_n):
            theta = 2.0 * math.pi * (j / float(lon_n))
            ca, sa = math.cos(theta), math.sin(theta)
            ring.append(eval_head_point(v_lat, theta))

            # Continuous UV across front hemisphere (no cheek/temple seam!)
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

    # Ears (left & right)
    for sign in (-1, 1):
        mb.add_ellipsoid(
            0, (sign * 0.085, 1.648, -0.006), (0.014, 0.028, 0.018),
            (0.10, 0.25, 0.35, 0.65), w_head, lat_segs=6, lon_segs=8
        )

    # --- 3. ARMS & HANDS (Skin: Submesh 0) ---
    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        arm_wf = w_arm(side)
        # Shoulder deltoid -> bicep -> elbow -> forearm -> wrist -> palm
        arm_pts = [
            (sign * 0.145, 1.42, 0.00),
            (sign * 0.195, 1.42, 0.00),
            (sign * 0.300, 1.42, 0.00),
            (sign * 0.435, 1.42, -0.005),
            (sign * 0.550, 1.42, 0.00),
            (sign * 0.665, 1.42, 0.00),
            (sign * 0.720, 1.42, 0.005),
            (sign * 0.775, 1.42, 0.008),
        ]
        arm_radii = [
            (0.062, 0.062),
            (0.058, 0.058),
            (0.050, 0.052),
            (0.042, 0.043),
            (0.044, 0.044),
            (0.031, 0.033),
            (0.022, 0.042),
            (0.015, 0.034),
        ]
        mb.add_swept_tube(0, arm_pts, arm_radii, (0.08, 0.15, 0.40, 0.85), arm_wf, n_seg=12, cap_start=True, cap_end=True)

        # Thumb & 4 stylized fingers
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

    # --- 4. LOWER LEGS, ANKLES & BARE FEET (Skin: Submesh 0) ---
    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        leg_wf = w_leg(side)
        cx = sign * 0.095
        # Thigh core inside dhoti (kept slender so it never pokes through dhoti) -> exposed lower shin/ankle
        leg_pts = [
            (cx, 0.88, 0.0),
            (cx, 0.65, 0.0),
            (cx, 0.48, 0.0),
            (cx, 0.28, -0.005),
            (cx, 0.16, 0.0),
            (cx, 0.07, 0.0),
            (cx, 0.025, 0.01),
        ]
        leg_radii = [
            (0.068, 0.070),
            (0.056, 0.058),
            (0.048, 0.050),
            (0.050, 0.054),
            (0.036, 0.038),
            (0.032, 0.034),
            (0.033, 0.045),
        ]
        mb.add_swept_tube(0, leg_pts, leg_radii, (0.08, 0.15, 0.40, 0.85), leg_wf, n_seg=10)
        # Foot & toes forward along +Z resting cleanly on y=0.0
        foot_pts = [
            (cx, 0.035, -0.025),
            (cx, 0.032, 0.035),
            (cx, 0.026, 0.105),
            (cx, 0.018, 0.165),
        ]
        foot_radii = [
            (0.036, 0.034),
            (0.038, 0.028),
            (0.040, 0.022),
            (0.034, 0.014),
        ]
        mb.add_swept_tube(0, foot_pts, foot_radii, (0.10, 0.15, 0.35, 0.55), leg_wf, n_seg=10)

    # --- 5. HAIR, CONTOURED HAIRLINE CAP, TOPKNOT BUN (JATA), AND FLOWING LOCKS (Hair: Submesh 1) ---
    # Smoothly contoured skull hair shell that wraps outside the head with zero zigzag intersection!
    def hairline_v_at(theta: float) -> float:
        sa = math.sin(theta)
        ca = math.cos(theta)
        aca = abs(ca)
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
        t_h = i / float(h_lat_n)  # 0=hairline edge, 1=top of crown
        ring, uv_row = [], []
        for j in range(h_lon_n):
            theta = 2.0 * math.pi * (j / float(h_lon_n))
            v_start = hairline_v_at(theta)
            v_lat = v_start + (0.988 - v_start) * t_h
            sx, sy, sz = eval_head_point(v_lat, theta)
            p_vec = np.array([sx, sy, sz])
            out_dir = p_vec - head_c
            out_dir /= max(1e-6, np.linalg.norm(out_dir))
            thick = -0.001 + 0.018 * (math.sin(min(1.0, t_h * 1.35) * math.pi * 0.5))
            if math.sin(theta) < -0.15:
                thick += 0.008 * t_h
            hp = p_vec + out_dir * thick
            ring.append((float(hp[0]), float(hp[1]), float(hp[2])))
            uv_row.append((0.05 + 0.90 * (j / float(h_lon_n)), 0.05 + 0.90 * t_h))
        h_rings.append(ring)
        h_uvs.append(uv_row)
    mb.add_tube(1, h_rings, h_uvs, w_head, closed_loop=True, cap_start=False, cap_end=True, mirror_symmetry=True)

    # High Topknot Bun (Jata) on crown
    mb.add_ellipsoid(
        1, (0.0, 1.798, -0.022), (0.048, 0.056, 0.048),
        (0.05, 0.05, 0.95, 0.95), w_head, lat_segs=10, lon_segs=14, rot_euler=(-10, 0, 0)
    )
    # Upper crown twist tier
    mb.add_ellipsoid(
        1, (0.0, 1.842, -0.028), (0.030, 0.028, 0.030),
        (0.05, 0.05, 0.95, 0.95), w_head, lat_segs=8, lon_segs=12
    )
    # Flowing wavy shoulder locks tucked smoothly from behind ears & nape down onto upper back
    for lock_x, lock_z, start_y in [
        (-0.072, -0.052, 1.65), (-0.045, -0.082, 1.66), (0.0, -0.094, 1.66), (0.045, -0.082, 1.66), (0.072, -0.052, 1.65)
    ]:
        lock_pts = [
            (lock_x * 0.88, start_y, lock_z),
            (lock_x * 1.05, 1.56, lock_z - 0.015),
            (lock_x * 1.24, 1.46, lock_z - 0.010),
            (lock_x * 1.32, 1.38, lock_z + 0.008),
        ]
        lock_rad = [(0.022, 0.020), (0.034, 0.024), (0.028, 0.020), (0.010, 0.009)]
        mb.add_swept_tube(
            1, lock_pts, lock_rad, (0.05, 0.05, 0.95, 0.95),
            lambda p, *_: [(b_idx["Head"], 0.65), (b_idx["UpperChest"], 0.35)] if p[1] < 1.50 else [(b_idx["Head"], 1.0)],
            n_seg=8,
        )

    # --- 6. GOLDEN-YELLOW PLEATED DHOTI & FRONT PATKA (Dhoti: Submesh 2) ---
    # Waist wrap (Hips)
    waist_rings, waist_uvs = [], []
    waist_levels = [
        (0.84, 0.190, 0.148),
        (0.90, 0.180, 0.142),
        (0.96, 0.172, 0.132),
        (1.00, 0.162, 0.122),
    ]
    for li, (y, rx, rz) in enumerate(waist_levels):
        ring, uv_row = [], []
        for s in range(20):
            ang = 2.0 * math.pi * (s / 20.0)
            pleat = 0.008 * math.sin(ang * 10.0)
            ring.append(((rx + pleat) * math.cos(ang), y, (rz + pleat) * math.sin(ang)))
            uv_row.append((0.05 + 0.65 * (s / 20.0), 0.2 + 0.6 * (li / 3.0)))
        waist_rings.append(ring)
        waist_uvs.append(uv_row)
    mb.add_tube(2, waist_rings, waist_uvs, lambda p, *_: [(b_idx["Hips"], 0.85), (b_idx["Spine"], 0.15)], closed_loop=True, cap_start=True, cap_end=True)

    # Left & Right draped Dhoti leg sleeves (reaching ankles y=0.18, with rich pleated ridges!)
    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        leg_wf = w_leg(side)
        cx = sign * 0.095
        dhoti_levels = [
            (0.18, 0.044, 0.046),  # ankle cuff (gold brocade border!)
            (0.24, 0.062, 0.064),
            (0.38, 0.088, 0.092),
            (0.54, 0.096, 0.104),  # calf/knee drape
            (0.72, 0.105, 0.118),
            (0.88, 0.102, 0.122),
        ]
        d_rings, d_uvs = [], []
        for li, (y, rx, rz) in enumerate(dhoti_levels):
            ring, uv_row = [], []
            for s in range(16):
                ang = 2.0 * math.pi * (s / 16.0)
                pleat = (0.009 if li > 0 else 0.002) * math.sin(ang * 7.0 + li * 0.4)
                px = cx + (rx + pleat) * math.cos(ang)
                pz = (rz + pleat) * math.sin(ang)
                ring.append((px, y, pz))
                # Use brocade border UV strip on ankle cuff (li == 0)
                u = (0.78 + 0.18 * (s / 16.0)) if li == 0 else (0.04 + 0.66 * (s / 16.0))
                uv_row.append((u, 0.1 + 0.8 * (li / 5.0)))
            d_rings.append(ring)
            d_uvs.append(uv_row)
        mb.add_tube(2, d_rings, d_uvs, leg_wf, closed_loop=True, cap_start=True, cap_end=True)

    # Central Front Hanging Embroidered Patka Sash (continuous seamless ribbon from waist belt down to y=0.22)
    patka_levels = [
        (0.22, 0.064, 0.132),
        (0.42, 0.068, 0.142),
        (0.65, 0.071, 0.148),
        (0.86, 0.074, 0.146),
        (0.97, 0.076, 0.138),
    ]
    patka_rings, patka_uvs = [], []
    for li, (py, hw, pz) in enumerate(patka_levels):
        t_z = 0.011
        ring = [
            (-hw, py, pz + t_z),
            (0.0, py, pz + t_z + 0.004),
            (hw, py, pz + t_z),
            (hw, py, pz - t_z),
            (0.0, py, pz - t_z),
            (-hw, py, pz - t_z),
        ]
        v_coord = 0.05 + 0.90 * (li / float(len(patka_levels) - 1))
        uv_row = [
            (0.77, v_coord), (0.88, v_coord), (0.99, v_coord),
            (0.99, v_coord), (0.88, v_coord), (0.77, v_coord),
        ]
        patka_rings.append(ring)
        patka_uvs.append(uv_row)

    def w_patka(p, *_):
        if p[1] > 0.78:
            return [(b_idx["Hips"], 1.0)]
        return [(b_idx["Hips"], 0.6), (b_idx["LeftUpperLeg"], 0.2), (b_idx["RightUpperLeg"], 0.2)]

    mb.add_tube(2, patka_rings, patka_uvs, w_patka, closed_loop=True, cap_start=True, cap_end=True)

    # --- 7. VERMILION RED ANGAVASTRAM SHAWL & BACK DRAPE (Submesh 3) ---
    # Diagonal shoulder drape across Left Shoulder (-X) -> chest -> Right Hip (+X)
    shawl_pts = [
        (-0.145, 1.38, -0.125),
        (-0.130, 1.475, -0.015),
        (-0.095, 1.445, 0.108),
        (-0.025, 1.30, 0.146),
        (0.060, 1.15, 0.138),
        (0.145, 1.02, 0.118),
        (0.175, 0.96, 0.015),
    ]
    shawl_rad = [
        (0.058, 0.015), (0.062, 0.016), (0.064, 0.016),
        (0.068, 0.016), (0.064, 0.016), (0.058, 0.016), (0.050, 0.016),
    ]
    mb.add_swept_tube(3, shawl_pts, shawl_rad, (0.05, 0.05, 0.98, 0.95), w_torso, n_seg=10)

    # Red Waist Sash (Kamarbandh) wrapped just beneath gold belt
    sash_rings, sash_uvs = [], []
    for li, (y, rx, rz) in enumerate([(0.88, 0.186, 0.145), (0.94, 0.182, 0.140)]):
        ring, uv_row = [], []
        for s in range(18):
            ang = 2.0 * math.pi * (s / 18.0)
            ring.append((rx * math.cos(ang), y, rz * math.sin(ang)))
            uv_row.append((0.05 + 0.90 * (s / 18.0), 0.1 + 0.8 * li))
        sash_rings.append(ring)
        sash_uvs.append(uv_row)
    mb.add_tube(3, sash_rings, sash_uvs, lambda *_: [(b_idx["Hips"], 1.0)], closed_loop=True, cap_start=True, cap_end=True)

    # Flowing Back Angavastram Cape (skinned to CapeUpper -> CapeMid -> CapeLower)
    def w_cape(p, *_):
        y = p[1]
        if y > 1.25:
            return [(b_idx["UpperChest"], 0.4), (b_idx["CapeUpper"], 0.6)]
        if y > 0.96:
            t = (1.25 - y) / 0.29
            return [(b_idx["CapeUpper"], 1 - t), (b_idx["CapeMid"], t)]
        if y > 0.65:
            t = (0.96 - y) / 0.31
            return [(b_idx["CapeMid"], 1 - t), (b_idx["CapeLower"], t)]
        return [(b_idx["CapeLower"], 1.0)]

    cape_levels = [
        (0.44, 0.23, -0.22),
        (0.68, 0.22, -0.19),
        (0.95, 0.20, -0.17),
        (1.20, 0.19, -0.155),
        (1.42, 0.18, -0.135),
    ]
    cape_rings, cape_uvs = [], []
    for li, (y, hw, zc) in enumerate(cape_levels):
        ring, uv_row = [], []
        for s in range(12):
            ang = 2.0 * math.pi * (s / 12.0)
            # Flat wide curved ribbon
            px = hw * math.cos(ang)
            pz = zc + 0.015 * math.sin(ang) - 0.025 * (math.cos(ang) ** 2)
            ring.append((px, y, pz))
            u = 0.08 + 0.88 * (s / 12.0)
            uv_row.append((u, li / 4.0))
        cape_rings.append(ring)
        cape_uvs.append(uv_row)
    mb.add_tube(3, cape_rings, cape_uvs, w_cape, closed_loop=True, cap_start=True, cap_end=True)

    # --- 8. GOLD ORNAMENTS & RUDRAKSHA MALA (Submesh 4) ---
    # Hair Crescent Moon Ornament on right side of Jata bun (matching reference image!)
    crescent_pts = [
        (-0.042, 1.775, 0.025),
        (-0.058, 1.805, 0.010),
        (-0.056, 1.840, -0.010),
        (-0.036, 1.862, -0.024),
    ]
    crescent_rad = [(0.005, 0.005), (0.012, 0.007), (0.011, 0.007), (0.004, 0.004)]
    mb.add_swept_tube(4, crescent_pts, crescent_rad, (0.04, 0.04, 0.45, 0.95), w_head, n_seg=8)

    # Dangling Gold Earrings (Kundala)
    for sign in (-1, 1):
        mb.add_ellipsoid(4, (sign * 0.092, 1.610, -0.006), (0.011, 0.022, 0.011), (0.05, 0.05, 0.45, 0.95), w_head, lat_segs=6, lon_segs=8)

    # Collar Gold Necklace (Kanthi) + Chest Medallion
    kanthi_pts = []
    for k in range(25):
        ang = 2.0 * math.pi * (k / 24.0)
        kanthi_pts.append((0.088 * math.cos(ang), 1.495 - 0.026 * max(0.0, math.sin(ang)), 0.088 * math.sin(ang)))
    mb.add_swept_tube(4, kanthi_pts, [(0.010, 0.010)] * 25, (0.05, 0.05, 0.45, 0.95), lambda *_: [(b_idx["UpperChest"], 0.7), (b_idx["Neck"], 0.3)], n_seg=8, cap_start=False, cap_end=False)
    # Diamond Gold Chest Pendant
    mb.add_ellipsoid(4, (0.0, 1.36, 0.150), (0.028, 0.038, 0.012), (0.05, 0.05, 0.45, 0.95), lambda *_: [(b_idx["UpperChest"], 1.0)], lat_segs=6, lon_segs=8)

    # Long Dark Rudraksha Mala Necklace (drapes cleanly over chest & red shawl!)
    mala_pts = [
        (-0.075, 1.48, 0.045),
        (-0.068, 1.36, 0.165),
        (-0.042, 1.22, 0.162),
        (0.000, 1.15, 0.155),
        (0.042, 1.22, 0.155),
        (0.068, 1.36, 0.155),
        (0.075, 1.48, 0.045),
    ]
    mb.add_swept_tube(4, mala_pts, [(0.011, 0.011)] * len(mala_pts), (0.55, 0.55, 0.95, 0.95), w_torso, n_seg=6)
    # Gold clasp at bottom of Rudraksha Mala
    mb.add_ellipsoid(4, (0.0, 1.14, 0.160), (0.018, 0.022, 0.012), (0.05, 0.05, 0.45, 0.95), lambda *_: [(b_idx["Chest"], 1.0)], lat_segs=6, lon_segs=8)

    # Ornate Gold Waist Belt (Mekhala) + Solar/Lotus Central Buckle
    belt_rings, belt_uvs = [], []
    for li, (y, rx, rz) in enumerate([(0.925, 0.184, 0.144), (0.985, 0.178, 0.138)]):
        ring, uv_row = [], []
        for s in range(20):
            ang = 2.0 * math.pi * (s / 20.0)
            ring.append((rx * math.cos(ang), y, rz * math.sin(ang)))
            uv_row.append((0.04 + 0.42 * (s / 20.0), 0.1 + 0.8 * li))
        belt_rings.append(ring)
        belt_uvs.append(uv_row)
    mb.add_tube(4, belt_rings, belt_uvs, lambda *_: [(b_idx["Hips"], 1.0)], closed_loop=True, cap_start=True, cap_end=True)
    # Central Solar Gold Buckle
    mb.add_ellipsoid(4, (0.0, 0.955, 0.148), (0.046, 0.044, 0.016), (0.05, 0.05, 0.45, 0.95), lambda *_: [(b_idx["Hips"], 1.0)], lat_segs=8, lon_segs=10)
    # Ruby center jewel on buckle
    mb.add_ellipsoid(4, (0.0, 0.955, 0.162), (0.016, 0.016, 0.008), (0.55, 0.05, 0.95, 0.45), lambda *_: [(b_idx["Hips"], 1.0)], lat_segs=6, lon_segs=8)

    # Upper Armlets (Keyura) & Wristlets (Kankana)
    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        ua_b = b_idx[f"{side}UpperArm"]
        ha_b = b_idx[f"{side}Hand"]
        la_b = b_idx[f"{side}LowerArm"]
        # Armlet at x = sign * 0.27
        arm_ring_pts = [(sign * 0.26, 1.42, 0.0), (sign * 0.285, 1.42, 0.0)]
        mb.add_swept_tube(4, arm_ring_pts, [(0.056, 0.058), (0.056, 0.058)], (0.05, 0.05, 0.45, 0.95), lambda *_: [(ua_b, 1.0)], n_seg=10)
        # Armlet crest jewel
        mb.add_ellipsoid(4, (sign * 0.272, 1.465, 0.025), (0.014, 0.020, 0.014), (0.05, 0.05, 0.45, 0.95), lambda *_: [(ua_b, 1.0)], lat_segs=6, lon_segs=8)
        # Wristlet at x = sign * 0.655
        wrist_pts = [(sign * 0.642, 1.42, 0.0), (sign * 0.668, 1.42, 0.0)]
        mb.add_swept_tube(4, wrist_pts, [(0.038, 0.040), (0.038, 0.040)], (0.05, 0.05, 0.45, 0.95), lambda *_: [(la_b, 0.4), (ha_b, 0.6)], n_seg=10)

    # Gold Anklets (Nupura)
    for side in ("Left", "Right"):
        sign = -1.0 if side == "Left" else 1.0
        ll_b = b_idx[f"{side}LowerLeg"]
        ft_b = b_idx[f"{side}Foot"]
        cx = sign * 0.095
        mb.add_swept_tube(
            4, [(cx, 0.088, 0.0), (cx, 0.115, 0.0)], [(0.041, 0.043), (0.041, 0.043)],
            (0.05, 0.05, 0.45, 0.95), lambda *_: [(ll_b, 0.6), (ft_b, 0.4)], n_seg=10
        )

    mb.compute_normals()
    return mb


# ---------------------------------------------------------------------------
# Separate 3D Object 1: Ornate Golden Kodanda Bow (Rigged 4 Bones)
# ---------------------------------------------------------------------------

def build_kodanda_bow_mesh(bow_bones: List[Dict]) -> MeshBuilder:
    b_idx = {b["name"]: i for i, b in enumerate(bow_bones)}
    mb = MeshBuilder("KodandaBow_Mesh", ["Rama_Props"])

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

    # Wrapped Leather Center Grip (u: 0.55..0.95, v: 0.55..0.95 -> Leather quadrant)
    grip_pts = [(0.0, -0.085, 0.0), (0.0, 0.0, 0.0), (0.0, 0.085, 0.0)]
    mb.add_swept_tube(0, grip_pts, [(0.020, 0.023), (0.022, 0.025), (0.020, 0.023)], (0.55, 0.55, 0.95, 0.95), w_bow, n_seg=10)

    # Ornate Gold Grip Guard Collars above & below grip (Gold quadrant: u 0.05..0.45, v 0.55..0.95)
    for sign in (1.0, -1.0):
        collar_pts = [(0.0, sign * 0.085, 0.0), (0.0, sign * 0.125, 0.005), (0.0, sign * 0.165, 0.015)]
        collar_rad = [(0.028, 0.030), (0.034, 0.038), (0.026, 0.030)]
        mb.add_swept_tube(0, collar_pts, collar_rad, (0.05, 0.55, 0.45, 0.95), w_bow, n_seg=10)

        # Sculpted Golden Recurve Limb + Curled Volute Tip matching reference image!
        limb_pts = [
            (0.0, sign * 0.160, 0.015),
            (0.0, sign * 0.265, 0.075),
            (0.0, sign * 0.395, 0.102),
            (0.0, sign * 0.520, 0.052),
            (0.0, sign * 0.615, -0.045),
            (0.0, sign * 0.680, -0.140),
            (0.0, sign * 0.710, -0.185),  # nock tip
            (0.0, sign * 0.680, -0.215),  # curled volute tip!
        ]
        limb_rad = [
            (0.026, 0.034),
            (0.024, 0.036),
            (0.020, 0.028),
            (0.016, 0.021),
            (0.013, 0.017),
            (0.010, 0.014),
            (0.009, 0.011),
            (0.007, 0.009),
        ]
        mb.add_swept_tube(0, limb_pts, limb_rad, (0.05, 0.55, 0.45, 0.95), w_bow, n_seg=10)

    # Bowstring: 5 points from upper nock -> Bow_StringMid -> lower nock
    # Top/bottom nock points skin to Bow_UpperLimb / Bow_LowerLimb, center skins to Bow_StringMid!
    str_pts = [
        (0.0, 0.700, -0.185),
        (0.0, 0.350, -0.185),
        (0.0, 0.000, -0.185),
        (0.0, -0.350, -0.185),
        (0.0, -0.700, -0.185),
    ]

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


# ---------------------------------------------------------------------------
# Separate 3D Object 2: Rama Arrow (Pointing along +Z for Projectile.cs)
# ---------------------------------------------------------------------------

def build_arrow_mesh() -> MeshBuilder:
    mb = MeshBuilder("RamaArrow_Mesh", ["Rama_Props"])
    w_root = lambda *_: [(0, 1.0)]

    # Wood shaft from z=-0.42 (nock) to z=+0.34 (head base)
    shaft_pts = [(0.0, 0.0, -0.42), (0.0, 0.0, -0.10), (0.0, 0.0, 0.34)]
    mb.add_swept_tube(0, shaft_pts, [(0.0065, 0.0065)] * 3, (0.04, 0.05, 0.22, 0.45), w_root, n_seg=8)

    # Gold nock & collar
    mb.add_swept_tube(0, [(0.0, 0.0, -0.44), (0.0, 0.0, -0.415)], [(0.008, 0.008), (0.007, 0.007)], (0.05, 0.55, 0.45, 0.95), w_root, n_seg=8)
    mb.add_swept_tube(0, [(0.0, 0.0, 0.33), (0.0, 0.0, 0.36)], [(0.009, 0.009), (0.011, 0.011)], (0.05, 0.55, 0.45, 0.95), w_root, n_seg=8)

    # Leaf-shaped steel/silver broadhead tip (z = +0.36 .. +0.46)
    head_pts = [
        (0.0, 0.0, 0.355),
        (0.0, 0.0, 0.385),
        (0.0, 0.0, 0.425),
        (0.0, 0.0, 0.465),
    ]
    head_rad = [(0.011, 0.004), (0.018, 0.005), (0.010, 0.003), (0.001, 0.001)]
    mb.add_swept_tube(0, head_pts, head_rad, (0.78, 0.05, 0.96, 0.45), w_root, n_seg=6)

    # 3-Vane Striped Feather Fletching (120 degrees apart near tail z=-0.40..-0.24)
    for k in range(3):
        ang = math.radians(k * 120.0 + 30.0)
        mb.add_box(
            0,
            (math.cos(ang) * 0.019, math.sin(ang) * 0.019, -0.32),
            (0.028, 0.0025, 0.145),
            (0.54, 0.05, 0.72, 0.45),
            w_root,
            rot_euler=(0.0, 0.0, math.degrees(ang)),
        )

    mb.compute_normals()
    return mb


# ---------------------------------------------------------------------------
# Separate 3D Object 3: Leather & Gold Quiver with 4 Feathered Arrows
# ---------------------------------------------------------------------------

def build_quiver_mesh() -> MeshBuilder:
    mb = MeshBuilder("RamaQuiver_Mesh", ["Rama_Props"])
    w_root = lambda *_: [(0, 1.0)]

    # Tapered cylindrical leather quiver body along Y (-0.24 .. +0.20)
    q_pts = [
        (0.0, -0.24, 0.0),
        (0.0, -0.10, 0.0),
        (0.0, 0.06, 0.0),
        (0.0, 0.19, 0.0),
    ]
    q_rad = [(0.042, 0.036), (0.052, 0.044), (0.060, 0.050), (0.066, 0.056)]
    mb.add_swept_tube(0, q_pts, q_rad, (0.55, 0.55, 0.95, 0.95), w_root, n_seg=12)

    # Ornate Gold Rim Bands (top rim, mid band, bottom cap)
    for y_band, r_band in [(0.19, (0.070, 0.060)), (0.02, (0.062, 0.052)), (-0.23, (0.046, 0.040))]:
        mb.add_swept_tube(0, [(0.0, y_band - 0.018, 0.0), (0.0, y_band + 0.018, 0.0)], [r_band, r_band], (0.05, 0.55, 0.45, 0.95), w_root, n_seg=12)

    # 4 Feathered Arrow Tails protruding from the top of the quiver (+Y)
    arrow_configs = [
        (-0.022, 0.015, 6.0, -5.0),
        (0.005, -0.018, -4.0, 3.0),
        (0.024, 0.010, 3.0, 7.0),
        (-0.008, -0.022, -6.0, -4.0),
    ]
    for ax, az, rx, rz in arrow_configs:
        rm = mat4_from_trs((ax, 0.25, az), quat_from_euler_xyz(rx, 0, rz))[:3, :3]
        base = np.array([ax, 0.16, az])
        p_bot = tuple(base)
        p_top = tuple(base + rm @ np.array([0.0, 0.26, 0.0]))
        mb.add_swept_tube(0, [p_bot, p_top], [(0.0055, 0.0055), (0.0055, 0.0055)], (0.04, 0.05, 0.22, 0.45), w_root, n_seg=6)
        # 3 feather vanes per arrow
        for k in range(3):
            vang = math.radians(k * 120.0)
            f_center = base + rm @ np.array([math.cos(vang) * 0.018, 0.21, math.sin(vang) * 0.018])
            mb.add_box(
                0, tuple(f_center), (0.028, 0.115, 0.0025),
                (0.54, 0.05, 0.72, 0.45), w_root,
                rot_euler=(rx, math.degrees(vang), rz),
            )

    mb.compute_normals()
    return mb


# ---------------------------------------------------------------------------
# Handcrafted Keyframed Animations (Idle, Walk, Run, Jump, Aim, Shoot, Hit, Defeat)
# ---------------------------------------------------------------------------

def sample_keyframe_track(keyframes: List[Tuple[float, Tuple[float, float, float]]], t: float) -> Tuple[float, float, float]:
    """Interpolate (x,y,z) keyframes linearly/smoothly."""
    if t <= keyframes[0][0]:
        return keyframes[0][1]
    if t >= keyframes[-1][0]:
        return keyframes[-1][1]
    for i in range(len(keyframes) - 1):
        t0, v0 = keyframes[i]
        t1, v1 = keyframes[i + 1]
        if t0 <= t <= t1:
            u = (t - t0) / max(1e-6, t1 - t0)
            # Smoothstep for organic ease
            u = u * u * (3.0 - 2.0 * u)
            return (
                v0[0] + (v1[0] - v0[0]) * u,
                v0[1] + (v1[1] - v0[1]) * u,
                v0[2] + (v1[2] - v0[2]) * u,
            )
    return keyframes[-1][1]


def build_animations(rama_bones: List[Dict], bow_bones: List[Dict]) -> List[Dict]:
    """Generate 8 smooth keyframed clips targeting Rama bones + attached Kodanda_Bow bones."""
    # Helper to find relative transform path from Rama root
    parent_map = {b["name"]: (rama_bones[b["parent"]]["name"] if b["parent"] >= 0 else None) for b in rama_bones}
    base_pos_map = {b["name"]: b["localPos"] for b in rama_bones}
    bow_parent_map = {b["name"]: (bow_bones[b["parent"]]["name"] if b["parent"] >= 0 else None) for b in bow_bones}
    bow_base_pos = {b["name"]: b["localPos"] for b in bow_bones}

    def rama_path(bone_name: str) -> str:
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
        return rama_path("BowHandSocket") + "/Kodanda_Bow/" + "/".join(reversed(parts))

    # NOTE on bone rotation axes in T-pose:
    # - Left Arm points along -X:
    #   * Rotating around +Z (positive) lowers Left Arm DOWN toward body!
    #   * Rotating around -Y swings Left Arm FORWARD (+Z)!
    #   * Rotating around +X twists arm/forearm!
    # - Right Arm points along +X:
    #   * Rotating around -Z (negative) lowers Right Arm DOWN toward body!
    #   * Rotating around +Y swings Right Arm FORWARD (+Z)!
    # - Legs point along -Y:
    #   * Rotating around -X swings Leg FORWARD (+Z)!
    #   * Rotating around +X swings Leg BACKWARD (-Z) / bends knee BACKWARD!
    # - Spine/Head/Chest point along +Y:
    #   * Rotating around +X leans FORWARD (+Z)!
    #   * Rotating around +Y turns RIGHT (+X)!

    def make_clip(name: str, duration: float, loop: bool, fps: int, pose_fn) -> Dict:
        n_frames = max(2, int(round(duration * fps)) + 1)
        times = [duration * (i / float(n_frames - 1)) for i in range(n_frames)]

        # Collect euler curves & position curves
        rot_tracks: Dict[str, List[List[float]]] = {}
        pos_tracks: Dict[str, List[List[float]]] = {}

        for t in times:
            rot_dict, pos_dict = pose_fn(t / duration, t)
            for bname, euler in rot_dict.items():
                path = bow_path(bname) if bname.startswith("Bow_") else rama_path(bname)
                if path not in rot_tracks:
                    rot_tracks[path] = []
                q = quat_from_euler_xyz(*euler)
                rot_tracks[path].append([float(q[0]), float(q[1]), float(q[2]), float(q[3])])
            for bname, offset in pos_dict.items():
                path = bow_path(bname) if bname.startswith("Bow_") else rama_path(bname)
                base = bow_base_pos[bname] if bname.startswith("Bow_") else base_pos_map[bname]
                if path not in pos_tracks:
                    pos_tracks[path] = []
                pos_tracks[path].append([float(base[0] + offset[0]), float(base[1] + offset[1]), float(base[2] + offset[2])])

        # Ensure quaternion continuity along each track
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

    # --- 1. IDLE (2.4s loop) ---
    def pose_idle(u, _t):
        s = math.sin(u * 2.0 * math.pi)
        s2 = math.sin(u * 4.0 * math.pi)
        rot = {
            "Hips": (0.0, -4.0, 0.0),
            "Spine": (2.0 + s * 1.2, 2.0, 0.0),
            "Chest": (1.5 + s * 1.4, 2.0, 0.0),
            "UpperChest": (1.0 + s * 1.0, 0.0, 0.0),
            "Head": (-2.0 - s * 1.2, 0.0, 0.0),
            # Left arm relaxed down holding Kodanda bow upright (ry > 0 bends elbow forward)
            "LeftShoulder": (0.0, 0.0, 8.0),
            "LeftUpperArm": (-4.0, 0.0, 58.0 + s * 1.5),
            "LeftLowerArm": (0.0, 24.0, 8.0),
            "LeftHand": (6.0, 8.0, -56.0),
            # Right arm relaxed at side (ry < 0 bends elbow forward)
            "RightShoulder": (0.0, 0.0, -8.0),
            "RightUpperArm": (-2.0, 0.0, -68.0 - s * 1.5),
            "RightLowerArm": (0.0, -20.0, -6.0),
            "RightHand": (0.0, 0.0, 8.0),
            # Subtle heroic stance legs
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
        pos = {
            "Hips": (0.0, -0.008 + s * 0.006, 0.0),
            "Bow_StringMid": (0.0, 0.0, 0.0),
        }
        return rot, pos

    # --- 2. WALK (1.0s loop) ---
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
            # Left arm swings opposite to left leg (rx < 0 = forward, rx > 0 = backward; ry > 0 = elbow bends forward)
            "LeftShoulder": (0.0, 0.0, 6.0),
            "LeftUpperArm": (-4.0 + s * 18.0, 0.0, 58.0),
            "LeftLowerArm": (0.0, 24.0 + max(0.0, -s) * 12.0, 6.0),
            "LeftHand": (4.0, 8.0, -54.0),
            # Right arm swings opposite to right leg (rx < 0 = forward, rx > 0 = backward; ry < 0 = elbow bends forward)
            "RightShoulder": (0.0, 0.0, -6.0),
            "RightUpperArm": (-4.0 - s * 24.0, 0.0, -66.0),
            "RightLowerArm": (0.0, -22.0 - max(0.0, s) * 16.0, -6.0),
            "RightHand": (0.0, 0.0, 8.0),
            # Left leg
            "LeftUpperLeg": (-s * 28.0 - 2.0, 0.0, -2.0),
            "LeftLowerLeg": (max(0.0, -c) * 44.0 + 4.0, 0.0, 0.0),
            "LeftFoot": (s * 14.0, 0.0, 0.0),
            # Right leg (180 deg offset)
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

    # --- 3. RUN (0.65s loop) ---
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
            # Left arm holds bow dynamically tucked (ry > 0 bends elbow forward)
            "LeftShoulder": (0.0, 0.0, 8.0),
            "LeftUpperArm": (-8.0 + s * 26.0, 0.0, 52.0),
            "LeftLowerArm": (0.0, 54.0 + max(0.0, -s) * 14.0, 8.0),
            "LeftHand": (6.0, 10.0, -48.0),
            # Right arm pumps briskly opposite right leg (ry < 0 bends elbow forward)
            "RightShoulder": (0.0, 0.0, -8.0),
            "RightUpperArm": (-10.0 - s * 38.0, 0.0, -60.0),
            "RightLowerArm": (0.0, -62.0 - max(0.0, s) * 18.0, -8.0),
            "RightHand": (0.0, 0.0, 8.0),
            # Legs energetic stride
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

    # --- 4. JUMP (0.90s non-loop) ---
    def pose_jump(u, _t):
        hip_y = sample_keyframe_track(
            [(0.0, (0, -0.04, 0)), (0.18, (0, -0.14, 0)), (0.45, (0, 0.08, 0)), (0.78, (0, 0.02, 0)), (1.0, (0, -0.02, 0))], u
        )
        lu_leg = sample_keyframe_track(
            [(0.0, (-8, 0, -4)), (0.18, (-42, 0, -4)), (0.45, (-34, 0, -6)), (0.78, (-18, 0, -4)), (1.0, (-4, 0, -4))], u
        )
        ll_leg = sample_keyframe_track(
            [(0.0, (12, 0, 0)), (0.18, (76, 0, 0)), (0.45, (64, 0, 0)), (0.78, (28, 0, 0)), (1.0, (8, 0, 0))], u
        )
        ru_leg = sample_keyframe_track(
            [(0.0, (4, 0, 4)), (0.18, (-28, 0, 4)), (0.45, (14, 0, 6)), (0.78, (-10, 0, 4)), (1.0, (2, 0, 4))], u
        )
        rl_leg = sample_keyframe_track(
            [(0.0, (10, 0, 0)), (0.18, (60, 0, 0)), (0.45, (28, 0, 0)), (0.78, (22, 0, 0)), (1.0, (6, 0, 0))], u
        )
        l_arm = sample_keyframe_track(
            [(0.0, (-6, 0, 56)), (0.18, (18, 0, 46)), (0.45, (-32, 0, 28)), (0.8, (-10, 0, 52)), (1.0, (-4, 0, 58))], u
        )
        r_arm = sample_keyframe_track(
            [(0.0, (-4, 0, -64)), (0.18, (20, 0, -52)), (0.45, (-28, 0, -24)), (0.8, (-8, 0, -56)), (1.0, (-2, 0, -68))], u
        )
        spine_r = sample_keyframe_track(
            [(0.0, (4, 0, 0)), (0.18, (16, 0, 0)), (0.45, (-4, 0, 0)), (0.8, (6, 0, 0)), (1.0, (2, 0, 0))], u
        )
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

    # --- 5. AIM IDLE (1.6s loop — Bow raised forward toward +Z, Right hand draws string!) ---
    def pose_aim(u, _t):
        s = math.sin(u * 2.0 * math.pi)
        rot = {
            # Turn torso +44 deg (+Y) so Left Shoulder (-X) aims toward +Z target!
            "Hips": (2.0, 44.0, 0.0),
            "Spine": (2.0, 8.0, 0.0),
            "Chest": (2.0, 8.0, 0.0),
            "UpperChest": (1.0, 6.0, 0.0),
            "Neck": (0.0, -32.0, 0.0),
            "Head": (-2.0, -34.0, 0.0),  # Head turns back -66 deg to look straight toward +Z target!
            # Left arm extends straight forward (+Z): Left (-X) rotated +Y(+90) -> +Z!
            # Parent total Y = +66, so LeftShoulder(+8) + LeftUpperArm(+18) -> +92 deg (+Z)!
            "LeftShoulder": (0.0, 8.0, 4.0),
            "LeftUpperArm": (2.0, 18.0, 2.0 + s * 0.6),
            "LeftLowerArm": (0.0, 8.0, 0.0),
            "LeftHand": (0.0, -8.0, 0.0),
            # Right arm raises & pulls bowstring back near cheek/jaw right on Bow_StringMid!
            "RightShoulder": (0.0, -24.0, 6.0),
            "RightUpperArm": (14.0, -46.0, 12.0 + s * 0.6),
            "RightLowerArm": (-12.0, -104.0, 6.0),
            "RightHand": (0.0, -12.0, 4.0),
            # Stable wide archer stance
            "LeftUpperLeg": (-10.0, -18.0, -8.0),
            "LeftLowerLeg": (18.0, 0.0, 0.0),
            "LeftFoot": (-8.0, 0.0, 0.0),
            "RightUpperLeg": (10.0, -28.0, 10.0),
            "RightLowerLeg": (14.0, 0.0, 0.0),
            "RightFoot": (-14.0, 0.0, 0.0),
            "CapeUpper": (8.0 + s * 1.5, 0.0, 0.0),
            "CapeMid": (6.0 + s * 2.0, 0.0, 0.0),
            "CapeLower": (4.0 - s * 2.0, 0.0, 0.0),
            # Flex bow limbs backward (-Z)
            "Bow_UpperLimb": (-11.0, 0.0, 0.0),
            "Bow_LowerLimb": (11.0, 0.0, 0.0),
        }
        pos = {
            "Hips": (0.0, -0.025 + s * 0.004, 0.0),
            # Pull string mid-nock backward in -Z!
            "Bow_StringMid": (0.0, 0.0, -0.34),
        }
        return rot, pos

    # --- 6. SHOOT (0.45s non-loop — Release snap + recoil + re-nock) ---
    def pose_shoot(u, _t):
        str_pull = sample_keyframe_track(
            [(0.0, (0, 0, -0.34)), (0.10, (0, 0, 0.04)), (0.24, (0, 0, -0.03)), (0.42, (0, 0, 0.0)), (1.0, (0, 0, -0.30))], u
        )
        limb_flex = sample_keyframe_track(
            [(0.0, (-11.0, 0, 0)), (0.12, (3.0, 0, 0)), (0.28, (-2.0, 0, 0)), (0.45, (0.0, 0, 0)), (1.0, (-9.0, 0, 0))], u
        )
        r_elbow = sample_keyframe_track(
            [(0.0, (-12, -104, 6)), (0.16, (-14, -120, 10)), (0.50, (-12, -112, 8)), (1.0, (-12, -104, 6))], u
        )
        l_arm_recoil = sample_keyframe_track(
            [(0.0, (2, 18, 2)), (0.15, (0, 14, -4)), (0.50, (2, 18, 2)), (1.0, (2, 18, 2))], u
        )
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

    # --- 7. HIT REACTION (0.45s non-loop) ---
    def pose_hit(u, _t):
        recoil = sample_keyframe_track(
            [(0.0, (0, 0, 0)), (0.25, (-20, 10, -8)), (0.65, (-10, 4, -4)), (1.0, (0, 0, 0))], u
        )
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

    # --- 8. DEFEAT (1.40s non-loop) ---
    def pose_defeat(u, _t):
        hip_p = sample_keyframe_track(
            [(0.0, (0, 0, 0)), (0.35, (0, -0.28, -0.05)), (0.75, (0, -0.58, -0.18)), (1.0, (0, -0.78, -0.25))], u
        )
        hip_r = sample_keyframe_track(
            [(0.0, (0, 0, 0)), (0.35, (18, 0, 0)), (0.75, (55, 0, 6)), (1.0, (82, 0, 8))], u
        )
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

    # --- 9. NAMASTE (2.0s loop — Respectful Anjali Mudra joined palms before King Dasharatha) ---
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
        make_clip("Rama_Idle", 2.40, True, 24, pose_idle),
        make_clip("Rama_Walk", 1.00, True, 30, pose_walk),
        make_clip("Rama_Run", 0.65, True, 30, pose_run),
        make_clip("Rama_Jump", 0.90, False, 30, pose_jump),
        make_clip("Rama_Aim", 1.60, True, 24, pose_aim),
        make_clip("Rama_Shoot", 0.45, False, 30, pose_shoot),
        make_clip("Rama_Hit", 0.45, False, 30, pose_hit),
        make_clip("Rama_Defeat", 1.40, False, 24, pose_defeat),
        make_clip("Rama_Namaste", 2.00, True, 24, pose_namaste),
    ]


# ---------------------------------------------------------------------------
# Portable glTF 2.0 (.glb) Exporter (for Blender / external 3D inspection)
# ---------------------------------------------------------------------------

def export_glb(
    out_path: str,
    mb: MeshBuilder,
    bones: List[Dict],
    tex_paths: List[str],
    metallic_flags: List[float],
    roughness_flags: List[float],
    animations: List[Dict] = None,
) -> None:
    """Export a standards-compliant glTF 2.0 binary (.glb) converting Unity LH (+X,+Y,+Z) -> glTF RH (-X,+Y,+Z)."""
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
        acc = {
            "bufferView": bv_idx,
            "componentType": comp_type,
            "count": count,
            "type": acc_type,
        }
        if min_v is not None:
            acc["min"] = min_v
        if max_v is not None:
            acc["max"] = max_v
        accessors.append(acc)
        return len(accessors) - 1

    # Convert positions/normals to RH glTF by negating X and flipping triangle winding
    pos_arr = np.array([[-p[0], p[1], p[2]] for p in mb.positions], dtype=np.float32)
    nrm_arr = np.array([[-n[0], n[1], n[2]] for n in mb.normals], dtype=np.float32)
    uv_arr = np.array([[uv[0], 1.0 - uv[1]] for uv in mb.uvs], dtype=np.float32)  # glTF UV v=0 is top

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
        # Flip winding (i0, i2, i1) because X was negated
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

    # Images, textures, materials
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

    # Nodes: bone nodes + mesh node
    nodes = []
    bone_children: Dict[int, List[int]] = {i: [] for i in range(len(bones))}
    root_bones = []
    for i, b in enumerate(bones):
        if b["parent"] >= 0:
            bone_children[b["parent"]].append(i)
        else:
            root_bones.append(i)

    # Convert bone local TRS LH -> RH (negate X translation, negate Y/Z quaternion components)
    inv_binds_rh = []
    for i, b in enumerate(bones):
        lp = b["localPos"]
        lr = b["localRot"]
        node = {
            "name": b["name"],
            "translation": [-lp[0], lp[1], lp[2]],
            "rotation": [lr[0], -lr[1], -lr[2], lr[3]],
        }
        if bone_children[i]:
            node["children"] = bone_children[i]
        nodes.append(node)

        # Compute RH world matrix to form exact RH inverseBindMatrix
        # Reflection S = diag(-1, 1, 1): M_rh = S * M_lh * S
        m_lh = np.array(b["invBindPose"], dtype=np.float32).reshape((4, 4)).T  # back to row-major
        S = np.diag([-1.0, 1.0, 1.0, 1.0]).astype(np.float32)
        m_rh = S @ m_lh @ S
        inv_binds_rh.append(m_rh.T.flatten())  # column-major for glTF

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

    # Root scene node
    scene_children = root_bones + [mesh_node_idx]

    # Animations (for Rama)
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
        "asset": {"version": "2.0", "generator": "ProjectAyodhya_RamaGenerator"},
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


# ---------------------------------------------------------------------------
# Software 3D Rasterizer for Pose & Silhouette Visual Verification
# ---------------------------------------------------------------------------

def eval_skeleton_world_mats(
    bones: List[Dict],
    anim: Dict = None,
    norm_time: float = 0.0,
    prefix: str = "",
) -> List[np.ndarray]:
    """Evaluate world transform matrices for a skeleton at normalized time in an animation."""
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


def render_preview(
    out_path: str,
    mesh_batches: List[Tuple[MeshBuilder, np.ndarray, List[np.ndarray]]],
    cam_pos: Tuple[float, float, float],
    look_at: Tuple[float, float, float],
    width: int = 560,
    height: int = 720,
    fov_deg: float = 34.0,
) -> None:
    """Fast pure-NumPy Z-buffered textured triangle rasterizer for visual QA."""
    color_buf = np.full((height, width, 3), 245, dtype=np.uint8)
    z_buf = np.full((height, width), 1e9, dtype=np.float32)

    cam = np.array(cam_pos, dtype=np.float64)
    tgt = np.array(look_at, dtype=np.float64)
    fwd = tgt - cam
    fwd /= np.linalg.norm(fwd)
    # Unity LH camera basis: right = cross(up, fwd) -> cross((0,1,0), fwd)
    right = np.cross(np.array([0.0, 1.0, 0.0]), fwd)
    right /= np.linalg.norm(right)
    up = np.cross(fwd, right)

    f = 1.0 / math.tan(math.radians(fov_deg) * 0.5)
    aspect = width / float(height)
    light_dir = np.array([0.45, 0.72, 0.52])
    light_dir /= np.linalg.norm(light_dir)

    for mb, pts, tex_imgs in mesh_batches:
        uvs = np.array(mb.uvs, dtype=np.float64)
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
                fn /= fn_len
                # Backface cull in camera view? Keep double-sided shading with abs or normal flip
                ndotl = max(0.28, 0.35 + 0.65 * max(0.0, float(np.dot(fn, light_dir))))

                # Project vertices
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
                tx = (uu * (tw - 1)).astype(np.int32)
                ty = ((1.0 - vv) * (th - 1)).astype(np.int32)
                rgb = np.clip(tex[ty, tx, :3].astype(np.float32) * ndotl, 0, 255).astype(np.uint8)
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
    # Verify skinning at rest pose preserves exact vertex positions
    rest_mats = eval_skeleton_world_mats(bones)
    rest_pts = skin_mesh_positions(mb, bones, rest_mats)
    err = np.max(np.abs(rest_pts - np.array(mb.positions)))
    assert err < 1e-5, f"{mb.name} rest skinning error={err}"
    print(f"Verified {mb.name}: {len(mb.positions)} verts, {mb.total_triangles()} tris, {len(bones)} bones, rest_err={err:.2e}")


def mesh_to_json_dict(mb: MeshBuilder, bones: List[Dict]) -> Dict:
    return {
        "name": mb.name,
        "submeshNames": mb.submesh_names,
        "positions": [list(p) for p in mb.positions],
        "normals": [list(n) for n in mb.normals],
        "uvs": [list(uv) for uv in mb.uvs],
        "weights": [[[int(bi), float(w)] for bi, w in bw] for bw in mb.weights],
        "submeshes": mb.submeshes,
        "bones": bones,
    }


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
    rama_mb: MeshBuilder,
    rama_bones: List[Dict],
    bow_mb: MeshBuilder,
    bow_bones: List[Dict],
    arrow_mb: MeshBuilder,
    arrow_bones: List[Dict],
    quiver_mb: MeshBuilder,
    quiver_bones: List[Dict],
    animations: List[Dict],
) -> None:
    buf = bytearray(b"RAMA3D01")
    _write_mesh_bin(buf, rama_mb, rama_bones)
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

    rama_bones = build_rama_skeleton()
    bow_bones = build_bow_skeleton()
    root_bone = [{"name": "Root", "parent": -1, "localPos": [0, 0, 0], "localRot": [0, 0, 0, 1], "worldPos": [0, 0, 0], "invBindPose": [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1]}]

    rama_mb = build_rama_mesh(rama_bones)
    bow_mb = build_kodanda_bow_mesh(bow_bones)
    arrow_mb = build_arrow_mesh()
    quiver_mb = build_quiver_mesh()

    validate_mesh(rama_mb, rama_bones)
    validate_mesh(bow_mb, bow_bones)
    validate_mesh(arrow_mb, root_bone)
    validate_mesh(quiver_mb, root_bone)

    animations = build_animations(rama_bones, bow_bones)
    print(f"Generated {len(animations)} animations:", [a["name"] for a in animations])

    # 1. Save compact binary data consumed by Unity Editor script
    bytes_path = os.path.join(DATA_DIR, "Rama3DData.bytes")
    write_binary_data(bytes_path, rama_mb, rama_bones, bow_mb, bow_bones, arrow_mb, root_bone, quiver_mb, root_bone, animations)
    print(f"Saved Unity 3D binary data -> {bytes_path} ({os.path.getsize(bytes_path) / 1024:.1f} KB)")

    # 2. Export portable GLB 3D files
    rama_tex_files = [
        os.path.join(TEX_DIR, "Rama_Skin.png"),
        os.path.join(TEX_DIR, "Rama_Hair.png"),
        os.path.join(TEX_DIR, "Rama_Dhoti.png"),
        os.path.join(TEX_DIR, "Rama_Angavastram.png"),
        os.path.join(TEX_DIR, "Rama_Ornaments.png"),
    ]
    props_tex_file = os.path.join(TEX_DIR, "Rama_Props.png")

    export_glb(
        os.path.join(EXPORT_DIR, "Rama.glb"),
        rama_mb, rama_bones, rama_tex_files,
        [0.0, 0.0, 0.05, 0.0, 0.78], [0.55, 0.70, 0.45, 0.65, 0.30],
        animations=animations,
    )
    export_glb(os.path.join(EXPORT_DIR, "KodandaBow.glb"), bow_mb, bow_bones, [props_tex_file], [0.65], [0.35])
    export_glb(os.path.join(EXPORT_DIR, "RamaArrow.glb"), arrow_mb, root_bone, [props_tex_file], [0.35], [0.45])
    export_glb(os.path.join(EXPORT_DIR, "RamaQuiver.glb"), quiver_mb, root_bone, [props_tex_file], [0.25], [0.60])
    print("Exported portable GLB models ->", EXPORT_DIR)

    # 3. Render preview images for visual verification
    rama_tex_imgs = [np.array(Image.open(p).convert("RGB")) for p in rama_tex_files]
    props_tex_img = [np.array(Image.open(props_tex_file).convert("RGB"))]

    def render_full_character_pose(filename: str, anim_obj: Dict = None, norm_t: float = 0.0, cam_pos=(0.35, 1.05, 3.35), look=(0.0, 0.95, 0.0)):
        r_mats = eval_skeleton_world_mats(rama_bones, anim_obj, norm_t)
        r_pts = skin_mesh_positions(rama_mb, rama_bones, r_mats)

        # Attach Kodanda Bow to BowHandSocket (already oriented (0,-90,0) in skeleton!)
        rama_idx = {b["name"]: i for i, b in enumerate(rama_bones)}
        bow_socket_m = r_mats[rama_idx["BowHandSocket"]]
        b_local_mats = eval_skeleton_world_mats(bow_bones, anim_obj, norm_t, prefix="Hips/Spine/Chest/UpperChest/LeftShoulder/LeftUpperArm/LeftLowerArm/LeftHand/BowHandSocket/Kodanda_Bow/")
        b_world_mats = [bow_socket_m @ m for m in b_local_mats]
        b_pts = skin_mesh_positions(bow_mb, bow_bones, b_world_mats)

        # Attach Quiver to QuiverBackSocket
        q_socket_m = r_mats[rama_idx["QuiverBackSocket"]]
        q_pts = (q_socket_m @ np.column_stack([np.array(quiver_mb.positions), np.ones(len(quiver_mb.positions))]).T).T[:, :3]

        batches = [
            (rama_mb, r_pts, rama_tex_imgs),
            (bow_mb, b_pts, props_tex_img),
            (quiver_mb, q_pts, props_tex_img),
        ]

        # If aiming, also show nocked arrow between Bow_StringMid and Bow_Root!
        if anim_obj and anim_obj["name"] in ("Rama_Aim", "Rama_Shoot"):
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
            batches.append((arrow_mb, a_pts, props_tex_img))

        render_preview(os.path.join(PREVIEW_DIR, filename), batches, cam_pos, look)

    anim_map = {a["name"]: a for a in animations}
    render_full_character_pose("01_tpose_front.png", None, 0.0, cam_pos=(0.0, 1.05, 3.6), look=(0.0, 0.95, 0.0))
    render_full_character_pose("02_idle_3q.png", anim_map["Rama_Idle"], 0.25, cam_pos=(1.35, 1.15, 3.1), look=(0.0, 0.95, 0.0))
    render_full_character_pose("03_idle_back.png", anim_map["Rama_Idle"], 0.25, cam_pos=(-1.2, 1.25, -3.1), look=(0.0, 0.98, 0.0))
    render_full_character_pose("04_walk.png", anim_map["Rama_Walk"], 0.25, cam_pos=(2.2, 1.10, 2.3), look=(0.0, 0.95, 0.0))
    render_full_character_pose("04_walk_right.png", anim_map["Rama_Walk"], 0.25, cam_pos=(2.8, 1.05, 0.3), look=(0.0, 0.95, 0.0))
    render_full_character_pose("05_run.png", anim_map["Rama_Run"], 0.25, cam_pos=(2.3, 1.08, 2.2), look=(0.0, 0.95, 0.0))
    render_full_character_pose("06_aim.png", anim_map["Rama_Aim"], 0.25, cam_pos=(2.2, 1.25, 2.2), look=(0.0, 1.15, 0.25))
    render_full_character_pose("08_face_closeup_front.png", None, 0.0, cam_pos=(0.0, 1.67, 0.72), look=(0.0, 1.66, 0.0))
    render_full_character_pose("09_face_closeup_side.png", None, 0.0, cam_pos=(0.56, 1.67, 0.42), look=(0.0, 1.66, 0.0))

    # Standalone props closeup
    render_preview(
        os.path.join(PREVIEW_DIR, "07_bow_arrow_quiver.png"),
        [
            (bow_mb, np.array(bow_mb.positions) + np.array([-0.32, 0.0, 0.0]), props_tex_img),
            (arrow_mb, (mat4_from_trs((0.05, 0.0, 0.0), quat_from_euler_xyz(-90, 0, 0)) @ np.column_stack([np.array(arrow_mb.positions), np.ones(len(arrow_mb.positions))]).T).T[:, :3], props_tex_img),
            (quiver_mb, np.array(quiver_mb.positions) + np.array([0.36, 0.0, 0.0]), props_tex_img),
        ],
        cam_pos=(0.0, 0.05, 2.45), look_at=(0.0, 0.0, 0.0), width=720, height=560
    )
    print("Rendered verification previews ->", PREVIEW_DIR)


if __name__ == "__main__":
    main()
