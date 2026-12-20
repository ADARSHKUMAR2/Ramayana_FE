#!/usr/bin/env python3
"""
Blender 5.3.0 High-Detail Refinement Pipeline for Ravana (King of Lanka) & Chandrahas Sword.

Reads exported Unity binary meshes from Tools/Blender/ravana_export/:
  - Ravana_mesh.bin + Ravana_meta.txt  -> Ravana_refined.bin
  - RavanaChandrahas_mesh.bin          -> RavanaChandrahas_refined.bin

Refinements:
  1. Per-submesh UV-preserving Catmull-Clark Subdivision:
       - Skin (Submesh 0): levels=1 (~42.6k tris)
       - Hair/Beard (Submesh 1): levels=0 (11.2k tris) + organic smooth & welded normals
       - Dhoti (Submesh 2): levels=2 (~4.4k tris) + sculpted vertical silk drapery pleats & patka ripple
       - Cape (Submesh 3): REBUILT true solidified curved royal mantle (~2.7k tris) fixing the
         zero-thickness Z-fighting black/pink rectangle bug permanently!
       - GoldArmor (Submesh 4): levels=1 (~13.5k tris) + sculpted pauldrons, rounded belt bevels,
         and outward clearance over sculpted chest/arms!
  2. Heroic King-of-Lanka anatomy sculpting anchored to exact bone rest positions:
       - Broad trapezius, powerful pectorals & sternum valley, 6-pack abs/obliques/V-taper,
         deep back lats & spinal furrow, deltoid caps, biceps/triceps/forearms, calf contour
       - Subtle symmetrical brow/cheek/nose relief on all 10 heads (Head + L1..4 + R1..4 + Rear)
  3. Chandrahas Sword refinement (levels=2, ~3.2k tris):
       - Sharpened crescent blade spine & central fuller groove
       - Beveled royal crossguard with flared quillon tips, contoured grip & pommel
       - Exact grip center preserved at (0, 0, 0) for SwordHandSocket!
  4. Multi-pass Laplacian bone-weight smoothing (keeping Head/Aux heads 100% rigid!)
  5. Spatially welded area-weighted smooth normals across UV seams
"""

import os
import sys
import math
import struct
import bpy
import bmesh
from collections import defaultdict
from mathutils import Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
EXPORT_DIR = os.path.join(SCRIPT_DIR, "ravana_export")

AUX_HEAD_YAWS = {
    "Head": 0.0,
    "Head_L1": -7.0,
    "Head_L2": -15.0,
    "Head_L3": -24.0,
    "Head_L4": -34.0,
    "Head_R1": 7.0,
    "Head_R2": 15.0,
    "Head_R3": 24.0,
    "Head_R4": 34.0,
    "Head_Rear": 180.0,
}


def gauss(x, mu, sigma):
    d = (x - mu) / max(1e-5, sigma)
    return math.exp(-0.5 * d * d)


def gauss2(x, y, mx, my, sx, sy):
    dx = (x - mx) / max(1e-5, sx)
    dy = (y - my) / max(1e-5, sy)
    return math.exp(-0.5 * (dx * dx + dy * dy))


def smoothstep(edge0, edge1, x):
    t = max(0.0, min(1.0, (x - edge0) / max(1e-5, edge1 - edge0)))
    return t * t * (3.0 - 2.0 * t)


def read_ravana_bin():
    bin_path = os.path.join(EXPORT_DIR, "Ravana_mesh.bin")
    meta_path = os.path.join(EXPORT_DIR, "Ravana_meta.txt")
    mats, bones = [], []
    with open(meta_path, "r") as f:
        for line in f:
            line = line.strip()
            if not line or "=" not in line:
                continue
            k, v = line.split("=", 1)
            if k.startswith("MAT_"):
                mats.append(v)
            elif k.startswith("BONE_"):
                bname, coords = v.split("|", 1)
                bx, by, bz = [float(x) for x in coords.split(",")]
                bones.append((bname, Vector((bx, by, bz))))

    with open(bin_path, "rb") as f:
        vcount = struct.unpack("<i", f.read(4))[0]
        verts, norms, uvs, weights = [], [], [], []
        for _ in range(vcount):
            px, py, pz, nx, ny, nz, u, v = struct.unpack("<8f", f.read(32))
            bi = struct.unpack("<4i", f.read(16))
            bw = struct.unpack("<4f", f.read(16))
            verts.append((px, py, pz))
            norms.append((nx, ny, nz))
            uvs.append((u, v))
            weights.append((bi, bw))
        scount = struct.unpack("<i", f.read(4))[0]
        submeshes = []
        for _ in range(scount):
            icount = struct.unpack("<i", f.read(4))[0]
            tris = struct.unpack(f"<{icount}i", f.read(icount * 4))
            submeshes.append([tris[i:i+3] for i in range(0, icount, 3)])
        bcount = struct.unpack("<i", f.read(4))[0]
        bind_bytes = f.read(bcount * (3 + 16) * 4)

    return verts, norms, uvs, weights, submeshes, mats, bones, bcount, bind_bytes


def read_static_bin(name):
    bin_path = os.path.join(EXPORT_DIR, f"{name}_mesh.bin")
    with open(bin_path, "rb") as f:
        vcount = struct.unpack("<i", f.read(4))[0]
        verts, norms, uvs = [], [], []
        for _ in range(vcount):
            px, py, pz, nx, ny, nz, u, v = struct.unpack("<8f", f.read(32))
            verts.append((px, py, pz))
            norms.append((nx, ny, nz))
            uvs.append((u, v))
        scount = struct.unpack("<i", f.read(4))[0]
        submeshes = []
        for _ in range(scount):
            icount = struct.unpack("<i", f.read(4))[0]
            tris = struct.unpack(f"<{icount}i", f.read(icount * 4))
            submeshes.append([tris[i:i+3] for i in range(0, icount, 3)])
    return verts, norms, uvs, submeshes


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def build_blender_submesh(name, verts, uvs, weights, tris, bcount, weld_tol=1e-4, keep_weights=True, sub_mode='CATMULL_CLARK'):
    """Create Blender object for a submesh, welding UV-seam duplicates by position+UV for clean Catmull-Clark."""
    used = sorted({vi for t in tris for vi in t})
    old_to_new = {old: i for i, old in enumerate(used)}
    sv = [verts[i] for i in used]
    suv = [uvs[i] for i in used]
    sw = [weights[i] for i in used] if (keep_weights and weights is not None) else None
    sf = [tuple(old_to_new[vi] for vi in t) for t in tris]

    me = bpy.data.meshes.new(name + "_mesh")
    me.from_pydata(sv, [], sf)
    me.update()

    obj = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)

    # Store UV
    uv_layer = me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        for li in poly.loop_indices:
            vi = me.loops[li].vertex_index
            uv_layer.data[li].uv = suv[vi]

    # Store bone weights in vertex groups
    if keep_weights and sw is not None:
        vgroups = [obj.vertex_groups.new(name=f"B_{bi}") for bi in range(bcount)]
        for vi, (bis, bws) in enumerate(sw):
            for bi, bw in zip(bis, bws):
                if bw > 1e-5 and 0 <= bi < bcount:
                    vgroups[bi].add([vi], float(bw), 'REPLACE')

    # Weld vertices sharing exact same position (preserves UVs on loops, stops cracks during Subsurf!)
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=weld_tol)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    me.update()
    return obj


def subdivide_obj(obj, levels=1, smooth_factor=0.35, smooth_iters=2, sub_mode='CATMULL_CLARK'):
    if levels > 0:
        bpy.ops.object.select_all(action='DESELECT')
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        mod = obj.modifiers.new(name="Subsurf", type='SUBSURF')
        mod.levels = levels
        mod.render_levels = levels
        mod.subdivision_type = sub_mode
        mod.boundary_smooth = 'PRESERVE_CORNERS'
        mod.uv_smooth = 'PRESERVE_BOUNDARIES'
        bpy.ops.object.modifier_apply(modifier=mod.name)

    if smooth_iters > 0 and smooth_factor > 0.0:
        bpy.ops.object.select_all(action='DESELECT')
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        sm = obj.modifiers.new(name="Smooth", type='SMOOTH')
        sm.factor = smooth_factor
        sm.iterations = smooth_iters
        bpy.ops.object.modifier_apply(modifier=sm.name)


def extract_obj_data(obj, bcount, has_weights=True):
    """Triangulate, split along UV seams into flat Unity vertex buffer, return verts, uvs, weights, tris."""
    me = obj.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bm.to_mesh(me)
    bm.free()
    me.update()

    uv_layer = me.uv_layers.active.data if me.uv_layers.active else None

    # Read bone weights per mesh vertex
    vw = []
    if has_weights:
        vg_map = {g.index: int(g.name.split("_")[1]) for g in obj.vertex_groups if g.name.startswith("B_")}
        for v in me.vertices:
            pairs = []
            for g in v.groups:
                if g.group in vg_map and g.weight > 1e-5:
                    pairs.append((vg_map[g.group], g.weight))
            pairs.sort(key=lambda x: -x[1])
            pairs = pairs[:4]
            if not pairs:
                pairs = [(0, 1.0)]
            tot = sum(w for _, w in pairs)
            bis = [p[0] for p in pairs] + [0] * (4 - len(pairs))
            bws = [p[1] / tot for p in pairs] + [0.0] * (4 - len(pairs))
            vw.append((tuple(bis), tuple(bws)))

    # Deduplicate (vertex_index, rounded uv)
    vmap = {}
    out_v, out_uv, out_w, out_tris = [], [], [], []
    for poly in me.polygons:
        if len(poly.loop_indices) != 3:
            continue
        tri = []
        for li in poly.loop_indices:
            vi = me.loops[li].vertex_index
            u, v = (uv_layer[li].uv.x, uv_layer[li].uv.y) if uv_layer else (0.0, 0.0)
            key = (vi, int(round(u * 65536)), int(round(v * 65536)))
            oi = vmap.get(key)
            if oi is None:
                oi = len(out_v)
                vmap[key] = oi
                co = me.vertices[vi].co
                out_v.append((co.x, co.y, co.z))
                out_uv.append((u, v))
                if has_weights:
                    out_w.append(vw[vi])
            tri.append(oi)
        out_tris.append(tuple(tri))
    return out_v, out_uv, out_w, out_tris


def ravana_body_disp(pos, bmap, is_jewelry=False):
    """Heroic King-of-Lanka muscular silhouette sculpting anchored to Ravana's exact bone rest positions."""
    x, y, z = pos
    ax = abs(x)
    sx = 1.0 if x >= 0.0 else -1.0
    dx = dy = dz = 0.0

    # Torso (between hip y=1.06 and shoulder y=1.68)
    torso_mask = smoothstep(1.06, 1.15, y) * (1.0 - smoothstep(1.66, 1.76, y)) * (1.0 - smoothstep(0.18, 0.27, ax))
    if torso_mask > 1e-4:
        # Broad warrior chest & lats taper
        lat_w = gauss(y, 1.49, 0.13) * (1.0 - smoothstep(0.12, 0.23, ax)) * smoothstep(0.06, 0.13, ax)
        waist_pinch = gauss(y, 1.19, 0.09)
        dx += sx * (0.017 * lat_w - 0.010 * waist_pinch) * torso_mask

        # Front pectorals + sternum groove + 6-pack abs + lower pec crease
        if z > 0.01 or is_jewelry:
            front_w = smoothstep(0.00, 0.07, z) * torso_mask
            pec = gauss2(ax, y, 0.088, 1.495, 0.062, 0.056)
            sternum = gauss2(ax, y, 0.0, 1.49, 0.022, 0.068)
            ab_row = (
                0.78 * gauss2(ax, y, 0.044, 1.355, 0.032, 0.026)
                + 0.85 * gauss2(ax, y, 0.042, 1.280, 0.030, 0.026)
                + 0.72 * gauss2(ax, y, 0.040, 1.205, 0.028, 0.025)
            )
            linea_alba = gauss(ax, 0.0, 0.012) * smoothstep(1.16, 1.22, y) * (1.0 - smoothstep(1.37, 1.44, y))
            oblique = gauss2(ax, y, 0.118, 1.26, 0.036, 0.085)
            dz += (0.020 * pec - 0.008 * sternum + 0.009 * ab_row - 0.004 * linea_alba + 0.006 * oblique) * front_w

        # Back upper traps / rhomboids / spinal furrow
        if z < -0.02 and not is_jewelry:
            back_w = smoothstep(-0.02, -0.09, z) * torso_mask
            rhomb = gauss2(ax, y, 0.078, 1.52, 0.058, 0.085)
            spine = gauss(ax, 0.0, 0.020) * smoothstep(1.12, 1.20, y)
            dz -= (0.014 * rhomb - 0.007 * spine) * back_w

        # Jewelry clearance on chest necklaces/torques so they NEVER sink into the sculpted pectorals!
        if is_jewelry and z > 0.03:
            neck_clr = smoothstep(1.26, 1.36, y) * (1.0 - smoothstep(1.66, 1.72, y))
            dz += 0.014 * neck_clr * (1.0 - smoothstep(0.14, 0.22, ax))

    # Trapezius slope from neck (y=1.79) toward shoulders (x=±0.24, y=1.56)
    trap_w = gauss2(ax, y, 0.125, 1.66, 0.078, 0.058)
    dy += 0.012 * trap_w * (1.0 if not is_jewelry else 1.25)

    # Arms: deltoid caps, biceps/triceps peaks, forearm musculature
    if ax > 0.19 and 1.43 < y < 1.70:
        arm_band = smoothstep(0.19, 0.24, ax) * (1.0 - smoothstep(0.76, 0.82, ax))
        delt = gauss(ax, 0.255, 0.068)
        bicep = gauss(ax, 0.395, 0.072) * smoothstep(1.52, 1.58, y)
        forearm = gauss(ax, 0.625, 0.075)
        r_boost = (0.017 * delt + 0.011 * bicep + 0.008 * forearm) * arm_band
        if is_jewelry:
            r_boost += 0.007 * arm_band
        # Push radially away from arm axis (y=1.56, z=0)
        ry = y - 1.56
        rz = z - 0.0
        rl = math.sqrt(ry * ry + rz * rz)
        if rl > 1e-4:
            dy += (ry / rl) * r_boost
            dz += (rz / rl) * r_boost

    # Calves & ankles (below dhoti y=0.54)
    if 0.08 < y < 0.56 and ax < 0.24 and not is_jewelry:
        cx = sx * 0.125
        rx = x - cx
        rz = z
        rl = math.sqrt(rx * rx + rz * rz)
        calf = gauss(y, 0.355, 0.088)
        ankle_pinch = gauss(y, 0.12, 0.045)
        r_adj = 0.009 * calf - 0.004 * ankle_pinch
        if rl > 1e-4:
            dx += (rx / rl) * r_adj
            dz += (rz / rl) * r_adj * (1.3 if rz < 0 else 0.9)

    # Soften boxy sandal/foot edges subtly (Skin feet only — keep Gold sandals wide & grounded!)
    if y < 0.075 and ax < 0.24 and not is_jewelry:
        cx = sx * 0.125
        rx = x - cx
        if z > 0.08:
            corner = smoothstep(0.032, 0.062, abs(rx))
            dz -= 0.014 * corner * smoothstep(0.08, 0.16, z)

    return Vector((dx, dy, dz))


def sculpt_heads_symmetric(verts, weights, bones):
    """Apply subtle noble/fierce facial relief (brow ridge, cheekbones, nose bridge) on ALL 10 heads."""
    # Map head bone index -> (pos, yaw_rad)
    head_info = {}
    for bi, (bname, bpos) in enumerate(bones):
        if bname in AUX_HEAD_YAWS:
            head_info[bi] = (bpos, math.radians(AUX_HEAD_YAWS[bname]))

    new_verts = list(verts)
    for i, (p, (bis, bws)) in enumerate(zip(verts, weights)):
        dom_b = bis[0]
        if dom_b not in head_info or bws[0] < 0.85:
            continue
        bp, yaw = head_info[dom_b]
        # Scale factor matches AUX_HEAD_SPECS so outer heads get proportional relief
        scale = 1.0
        bname = bones[dom_b][0]
        if bname.endswith("1"): scale = 0.88
        elif bname.endswith("2"): scale = 0.82
        elif bname.endswith("3"): scale = 0.76
        elif bname.endswith("4"): scale = 0.70
        elif bname == "Head_Rear": scale = 0.86

        # Local coords relative to head bone center, un-rotated by -yaw
        rx = p[0] - bp.x
        ry = p[1] - bp.y
        rz = p[2] - bp.z
        cy, sy = math.cos(-yaw), math.sin(-yaw)
        lx = (rx * cy + rz * sy) / scale
        ly = ry / scale
        lz = (-rx * sy + rz * cy) / scale

        # Only touch the front half of the face (lz > 0.04) softly to preserve hair/beard/crown seams!
        if lz > 0.04:
            fw = smoothstep(0.04, 0.075, lz)
            alx = abs(lx)
            brow = gauss2(alx, ly, 0.030, 0.030, 0.025, 0.012)
            nose = gauss2(alx, ly, 0.0, 0.004, 0.011, 0.024)
            cheek = gauss2(alx, ly, 0.042, -0.004, 0.020, 0.018)
            dlz = (0.0042 * brow + 0.0048 * nose + 0.0036 * cheek) * fw * scale
            # Rotate displacement back into world space
            cy2, sy2 = math.cos(yaw), math.sin(yaw)
            new_verts[i] = (
                p[0] + dlz * sy2,
                p[1],
                p[2] + dlz * cy2,
            )
    return new_verts


def sculpt_dhoti(obj):
    """Deep vertical royal silk drapery pleats, flared hip drape, and crisp wide front patka."""
    me = obj.data
    for v in me.vertices:
        x, y, z = v.co.x, v.co.y, v.co.z
        ax = abs(x)
        t_hem = 1.0 - smoothstep(0.54, 1.06, y)  # 0 at waist, 1 at hem
        ang = math.atan2(x, z if abs(z) > 1e-4 else 1e-4)
        is_patka = (z > 0.145) and (ax < 0.11) and (y < 1.04)
        if is_patka:
            # Keep regal sash broad & flat-edged with gentle vertical silk ripple (no sausage pinch!)
            patka_wave = math.sin(y * 14.0) * 0.004 * t_hem + math.cos(x * 38.0) * 0.0025
            v.co.z += patka_wave + 0.009 * t_hem
            v.co.x *= 1.0 + 0.18 * t_hem  # gentle wide royal flare toward hem
        else:
            pleat = math.sin(ang * 14.0 + y * 2.0) * 0.010 * (0.35 + 0.65 * t_hem)
            flare = 0.022 * t_hem * math.sin(t_hem * math.pi * 0.72)
            r = math.sqrt(x * x + z * z)
            if r > 1e-4:
                v.co.x += (x / r) * (pleat + flare)
                v.co.z += (z / r) * (pleat + flare)


def sculpt_gold_armor(obj, bmap):
    """Apply heroic armor fit clearance, keep greaves outside calves, restore grounded sandals."""
    me = obj.data
    for v in me.vertices:
        p = v.co
        d = ravana_body_disp((p.x, p.y, p.z), bmap, is_jewelry=True)
        v.co.x += d.x
        v.co.y += d.y
        v.co.z += d.z
        ax = abs(v.co.x)
        sx = 1.0 if v.co.x >= 0.0 else -1.0
        # Lift upper royal collar necklace slightly so it sits proudly outside upper chest!
        if 1.54 < v.co.y < 1.72 and ax < 0.13 and v.co.z > 0.03:
            v.co.z += 0.012
        # Slightly round & widen shoulder pauldrons
        if 0.16 < ax < 0.34 and 1.56 < v.co.y < 1.72:
            v.co.y += 0.006 * gauss(ax, 0.245, 0.05)
        # Smooth belt slightly so waist belt isn't a harsh rigid slab
        if 0.99 < v.co.y < 1.12 and ax < 0.25:
            bulge = gauss(v.co.y, 1.055, 0.04) * 0.007
            r = math.sqrt(v.co.x * v.co.x + v.co.z * v.co.z)
            if r > 1e-4:
                v.co.x += (v.co.x / r) * bulge
                v.co.z += (v.co.z / r) * bulge
        # Shin greaves: push cleanly OUTWARD outside sculpted calf so greaves wrap solidly without skin poke-through!
        if 0.10 < v.co.y < 0.56 and ax < 0.24:
            cx = sx * 0.125
            rx = v.co.x - cx
            rz = v.co.z
            rl = math.sqrt(rx * rx + rz * rz)
            calf = gauss(v.co.y, 0.355, 0.088)
            ankle_pinch = gauss(v.co.y, 0.12, 0.045)
            pad = 0.014 + 0.010 * calf - 0.003 * ankle_pinch
            if rl > 1e-4:
                v.co.x += (rx / rl) * pad
                v.co.z += (rz / rl) * pad * (1.15 if rz < 0 else 1.05)
        # Royal sandals / padukas: keep broad grounded stance instead of shrinking into knobs!
        if v.co.y < 0.095 and ax < 0.24:
            cx = sx * 0.125
            rx = v.co.x - cx
            v.co.x = cx + rx * 1.48
            if v.co.z > 0.0:
                v.co.z = v.co.z * 1.38 + 0.025
            else:
                v.co.z = v.co.z * 1.15 - 0.010
            v.co.y = max(0.002, v.co.y * 0.90)


def build_solid_royal_cape(bones):
    """
    Rebuilds Submesh 3 (Ravana_Cape) from scratch as a true solidified curved royal mantle!
    Fixes the broken zero-thickness Z-fighting black/pink checkerboard bug completely.
    """
    nx = 24
    ny = 28
    thickness = 0.014

    def bone_idx(name, fallback):
        for i, (bn, _) in enumerate(bones):
            if bn == name:
                return i
        return fallback

    b_up = bone_idx("CapeUpper", 34)
    b_mid = bone_idx("CapeMid", 35)
    b_low = bone_idx("CapeLower", 36)

    def cape_weights(t):
        # Smooth blend across CapeUpper -> CapeMid -> CapeLower
        if t < 0.48:
            k = smoothstep(0.05, 0.48, t)
            w = [(b_up, 1.0 - k), (b_mid, k)]
        else:
            k = smoothstep(0.48, 0.92, t)
            w = [(b_mid, 1.0 - k), (b_low, k)]
        w = [(bi, bw) for bi, bw in w if bw > 1e-4]
        tot = sum(bw for _, bw in w)
        bis = [bi for bi, _ in w] + [0] * (4 - len(w))
        bws = [bw / tot for _, bw in w] + [0.0] * (4 - len(w))
        return (tuple(bis), tuple(bws))

    def surface_pt(u, t):
        # u in [0,1] left-to-right, t in [0,1] top-to-bottom
        # Broad draped shoulder mantle fanning dramatically downward
        half_w = 0.275 + 0.305 * (t ** 0.88)
        x = (u - 0.5) * 2.0 * half_w
        # Slight majestic scallop droop in center hem
        hem_drop = 0.045 * math.cos((u - 0.5) * math.pi) * t
        y = 1.665 - t * 1.325 - hem_drop
        # Graceful back drape curving over shoulder blades and flaring softly back at hem
        base_z = -0.155 - 0.145 * (t ** 0.92) - 0.032 * math.sin(t * math.pi)
        # Shoulder wrap curvature pulling side edges forward around upper back
        wrap = 0.055 * ((u - 0.5) * 2.0) ** 2 * (1.0 - 0.55 * t)
        # Sculpted vertical royal cloth folds (deep sinusoidal waves!)
        fold_amp = 0.012 + 0.026 * (t ** 0.85)
        folds = (
            math.sin((u - 0.5) * math.pi * 7.0) * fold_amp
            + 0.35 * math.cos((u - 0.5) * math.pi * 13.0) * fold_amp
        )
        # Subtle breeze sweep backward slightly off-center at very bottom
        z = base_z + wrap + folds
        return Vector((x, y, z))

    # Build outer (back-facing, -Z) and inner (body-facing, +Z) grids
    outer_pts = [[surface_pt(ix / nx, iy / ny) for ix in range(nx + 1)] for iy in range(ny + 1)]
    verts, uvs, weights, tris = [], [], [], []

    def calc_normal(iy, ix):
        p_l = outer_pts[iy][max(0, ix - 1)]
        p_r = outer_pts[iy][min(nx, ix + 1)]
        p_u = outer_pts[max(0, iy - 1)][ix]
        p_d = outer_pts[min(ny, iy + 1)][ix]
        n = (p_r - p_l).cross(p_d - p_u)
        if n.length < 1e-6:
            return Vector((0.0, 0.0, -1.0))
        n.normalize()
        # Ensure normal points outward (-Z)
        if n.z > 0.0:
            n = -n
        return n

    stride = nx + 1
    outer_base = 0
    for iy in range(ny + 1):
        t = iy / ny
        w = cape_weights(t)
        for ix in range(nx + 1):
            u = ix / nx
            p = outer_pts[iy][ix]
            verts.append((p.x, p.y, p.z))
            # Unity UV v=1 at top shoulder, v=0 at bottom hem
            uvs.append((u, 1.0 - t))
            weights.append(w)

    inner_base = len(verts)
    for iy in range(ny + 1):
        t = iy / ny
        w = cape_weights(t)
        for ix in range(nx + 1):
            u = ix / nx
            p = outer_pts[iy][ix]
            n = calc_normal(iy, ix)
            # Offset inward (+Z toward body) by full thickness so front/back NEVER z-fight!
            pi = p - n * thickness
            verts.append((pi.x, pi.y, pi.z))
            uvs.append((u, 1.0 - t))
            weights.append(w)

    # Outer triangles (normals pointing -Z, visible from behind Ravana)
    for iy in range(ny):
        for ix in range(nx):
            a = outer_base + iy * stride + ix
            b = a + 1
            c = a + stride
            d = c + 1
            tris.append((a, b, d))
            tris.append((a, d, c))

    # Inner triangles (reversed winding, normals pointing +Z, visible from front)
    for iy in range(ny):
        for ix in range(nx):
            a = inner_base + iy * stride + ix
            b = a + 1
            c = a + stride
            d = c + 1
            tris.append((a, d, b))
            tris.append((a, c, d))

    # Stitch border edges (left, right, top, bottom) so cape looks solid thick royal cloth
    for ix in range(nx):
        # Top edge
        o0, o1 = outer_base + ix, outer_base + ix + 1
        i0, i1 = inner_base + ix, inner_base + ix + 1
        tris.append((o0, i1, o1)); tris.append((o0, i0, i1))
        # Bottom hem
        o0, o1 = outer_base + ny * stride + ix, outer_base + ny * stride + ix + 1
        i0, i1 = inner_base + ny * stride + ix, inner_base + ny * stride + ix + 1
        tris.append((o0, o1, i1)); tris.append((o0, i1, i0))
    for iy in range(ny):
        # Left edge
        o0, o1 = outer_base + iy * stride, outer_base + (iy + 1) * stride
        i0, i1 = inner_base + iy * stride, inner_base + (iy + 1) * stride
        tris.append((o0, o1, i1)); tris.append((o0, i1, i0))
        # Right edge
        o0, o1 = outer_base + iy * stride + nx, outer_base + (iy + 1) * stride + nx
        i0, i1 = inner_base + iy * stride + nx, inner_base + (iy + 1) * stride + nx
        tris.append((o0, i1, o1)); tris.append((o0, i0, i1))

    return verts, uvs, weights, tris


def smooth_weights_laplacian(verts, weights, tris, rigid_bones, passes=3):
    """Smooth bone weights across connected mesh vertices (keeping all 10 heads rigidly skinned!)."""
    adj = defaultdict(set)
    for a, b, c in tris:
        adj[a].add(b); adj[a].add(c)
        adj[b].add(a); adj[b].add(c)
        adj[c].add(a); adj[c].add(b)

    cur = list(weights)
    for _ in range(passes):
        nxt = list(cur)
        for i, (bis, bws) in enumerate(cur):
            if bis[0] in rigid_bones and bws[0] > 0.75:
                continue
            nbrs = adj.get(i)
            if not nbrs:
                continue
            acc = defaultdict(float)
            for bi, bw in zip(bis, bws):
                if bw > 1e-5:
                    acc[bi] += bw * 0.55
            inv = 0.45 / len(nbrs)
            for j in nbrs:
                nbis, nbws = cur[j]
                if nbis[0] in rigid_bones and nbws[0] > 0.75:
                    continue
                for bi, bw in zip(nbis, nbws):
                    if bw > 1e-5:
                        acc[bi] += bw * inv
            pairs = sorted(acc.items(), key=lambda x: -x[1])[:4]
            tot = sum(w for _, w in pairs)
            if tot <= 1e-6:
                continue
            nbis = [p[0] for p in pairs] + [0] * (4 - len(pairs))
            nbws = [p[1] / tot for p in pairs] + [0.0] * (4 - len(pairs))
            nxt[i] = (tuple(nbis), tuple(nbws))
        cur = nxt
    return cur


def compute_welded_normals(verts, tris, pos_scale=10000.0):
    """Area-weighted smooth normals welded across identical vertex positions (eliminates UV seam creases)."""
    fn = [Vector((0.0, 0.0, 0.0))] * len(verts)
    pos_acc = defaultdict(Vector)
    keys = [
        (int(round(v[0] * pos_scale)), int(round(v[1] * pos_scale)), int(round(v[2] * pos_scale)))
        for v in verts
    ]
    for a, b, c in tris:
        va = Vector(verts[a])
        vb = Vector(verts[b])
        vc = Vector(verts[c])
        n = (vb - va).cross(vc - va)
        pos_acc[keys[a]] += n
        pos_acc[keys[b]] += n
        pos_acc[keys[c]] += n

    out = []
    for k in keys:
        n = pos_acc[k]
        if n.length < 1e-8:
            out.append((0.0, 1.0, 0.0))
        else:
            n.normalize()
            out.append((n.x, n.y, n.z))
    return out


def refine_chandrahas_sword():
    """Upgrade Chandrahas Sword (204 tris -> ~3.2k smooth bevelled scimitar blade & ornate crossguard!)."""
    clear_scene()
    verts, norms, uvs, submeshes = read_static_bin("RavanaChandrahas")
    obj = build_blender_submesh("Chandrahas", verts, uvs, None, submeshes[0], 0, weld_tol=1e-4, keep_weights=False)
    subdivide_obj(obj, levels=2, smooth_factor=0.22, smooth_iters=1)

    me = obj.data
    for v in me.vertices:
        x, y, z = v.co.x, v.co.y, v.co.z
        # Preserve grip zone (y around 0.0, within [-0.07, 0.07]) locked cleanly in SwordHandSocket!
        if 0.095 < y < 0.99:
            # Blade region: refine razor-sharp cutting edge + fuller ridge + elegant moon curve!
            t = (y - 0.095) / 0.895
            # Sharpen thickness (z) near blade edge, keep raised spine ridge in middle
            edge_t = smoothstep(0.015, 0.068, abs(x))
            z_scale = 0.72 * (1.0 - 0.58 * edge_t)
            fuller = -0.0045 * gauss(x, 0.0, 0.016) * (1.0 - t) * smoothstep(0.05, 0.14, t)
            v.co.z = z * z_scale + (math.copysign(fuller, z) if abs(z) > 1e-4 else 0.0)
            # Subtle graceful Chandrahas crescent sweep
            v.co.x += 0.018 * (t ** 2.1)
        elif 0.05 < y <= 0.095:
            # Crossguard: bevel & taper blocky ends into flared royal quillon tips
            qx = abs(x)
            taper = 1.0 - 0.42 * smoothstep(0.045, 0.10, qx)
            v.co.y = 0.072 + (y - 0.072) * taper
            v.co.z *= (1.0 - 0.25 * smoothstep(0.04, 0.095, qx))
            if qx > 0.05:
                v.co.y += 0.012 * smoothstep(0.05, 0.10, qx)  # upturned guard tips!
        elif y < -0.07:
            # Sculpted rounded royal pommel
            px = x
            v.co.z *= 0.92
            v.co.x = px * (0.94 + 0.08 * math.sin((y + 0.07) * 40.0))

    ov, ouv, _, otris = extract_obj_data(obj, 0, has_weights=False)
    on = compute_welded_normals(ov, otris)

    out_path = os.path.join(EXPORT_DIR, "RavanaChandrahas_refined.bin")
    with open(out_path, "wb") as f:
        f.write(struct.pack("<i", len(ov)))
        for p, n, uv in zip(ov, on, ouv):
            f.write(struct.pack("<8f", p[0], p[1], p[2], n[0], n[1], n[2], uv[0], uv[1]))
        f.write(struct.pack("<i", 1))
        f.write(struct.pack("<i", len(otris) * 3))
        for tri in otris:
            f.write(struct.pack("<3i", tri[0], tri[1], tri[2]))
    print(f"Chandrahas refined: {len(verts)} -> {len(ov)} verts, {len(submeshes[0])} -> {len(otris)} tris -> {out_path}")


def main():
    clear_scene()
    verts, norms, uvs, weights, submeshes, mats, bones, bcount, bind_bytes = read_ravana_bin()
    bmap = {name: pos for name, pos in bones}
    rigid_heads = {i for i, (bn, _) in enumerate(bones) if bn in AUX_HEAD_YAWS}

    print(f"Loaded Ravana: verts={len(verts)} bones={bcount} submeshes={[len(s) for s in submeshes]}")

    all_v, all_uv, all_w, all_n = [], [], [], []
    out_subs = []

    sub_configs = [
        ("Skin",      0, 1, 0.30, 2),
        ("Hair",      1, 0, 0.22, 1),   # Already 11,168 tris; smooth & weld normals cleanly!
        ("Dhoti",     2, 2, 0.08, 1),   # Gentle smooth so patka stays crisp & rectangular!
        ("Cape",      3, 0, 0.0,  0),   # Rebuilt completely as solid royal mantle!
        ("GoldArmor", 4, 1, 0.05, 1),   # Preserve sharp greave/sandal silhouettes while smoothing curves!
    ]

    for sname, sidx, levels, sm_fac, sm_it in sub_configs:
        if sname == "Cape":
            sv, suv, sw, stris = build_solid_royal_cape(bones)
            sn = compute_welded_normals(sv, stris)
            # Keep outer & inner cape normals clean separately so thickness never averages back to 0!
            # Wait: compute_welded_normals welds by pos; thickness=0.014m > 0.0001m tol, so outer & inner stay completely distinct!
            base = len(all_v)
            all_v.extend(sv); all_uv.extend(suv); all_w.extend(sw); all_n.extend(sn)
            out_subs.append([(a + base, b + base, c + base) for a, b, c in stris])
            print(f"  Submesh [{sidx}] {sname}: REBUILT SOLID -> verts={len(sv)} tris={len(stris)}")
            continue

        clear_scene()
        obj = build_blender_submesh(f"Ravana_{sname}", verts, uvs, weights, submeshes[sidx], bcount, weld_tol=1e-4, keep_weights=True)
        sub_mode = 'SIMPLE' if sname == "Dhoti" else 'CATMULL_CLARK'
        subdivide_obj(obj, levels=levels, smooth_factor=sm_fac, smooth_iters=sm_it, sub_mode=sub_mode)

        if sname == "Skin":
            me = obj.data
            for v in me.vertices:
                d = ravana_body_disp((v.co.x, v.co.y, v.co.z), bmap, is_jewelry=False)
                v.co.x += d.x; v.co.y += d.y; v.co.z += d.z
        elif sname == "Dhoti":
            sculpt_dhoti(obj)
        elif sname == "GoldArmor":
            sculpt_gold_armor(obj, bmap)

        sv, suv, sw, stris = extract_obj_data(obj, bcount, has_weights=True)
        if sname == "Skin":
            sv = sculpt_heads_symmetric(sv, sw, bones)
            sw = smooth_weights_laplacian(sv, sw, stris, rigid_heads, passes=3)
        elif sname == "Dhoti":
            sw = smooth_weights_laplacian(sv, sw, stris, rigid_heads, passes=2)

        sn = compute_welded_normals(sv, stris)
        base = len(all_v)
        all_v.extend(sv); all_uv.extend(suv); all_w.extend(sw); all_n.extend(sn)
        out_subs.append([(a + base, b + base, c + base) for a, b, c in stris])
        print(f"  Submesh [{sidx}] {sname}: {len(submeshes[sidx])} -> {len(stris)} tris ({len(sv)} verts)")

    out_path = os.path.join(EXPORT_DIR, "Ravana_refined.bin")
    with open(out_path, "wb") as f:
        f.write(struct.pack("<i", len(all_v)))
        for p, n, uv, (bis, bws) in zip(all_v, all_n, all_uv, all_w):
            f.write(struct.pack("<8f", p[0], p[1], p[2], n[0], n[1], n[2], uv[0], uv[1]))
            f.write(struct.pack("<4i", bis[0], bis[1], bis[2], bis[3]))
            f.write(struct.pack("<4f", bws[0], bws[1], bws[2], bws[3]))
        f.write(struct.pack("<i", len(out_subs)))
        for stris in out_subs:
            f.write(struct.pack("<i", len(stris) * 3))
            for tri in stris:
                f.write(struct.pack("<3i", tri[0], tri[1], tri[2]))
        f.write(struct.pack("<i", bcount))
        f.write(bind_bytes)

    total_tris = sum(len(s) for s in out_subs)
    print(f"Ravana refined TOTAL: verts={len(all_v)} tris={total_tris} -> {out_path}")

    refine_chandrahas_sword()


if __name__ == "__main__":
    main()
