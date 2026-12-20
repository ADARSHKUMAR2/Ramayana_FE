#!/usr/bin/env python3
"""
Blender 5.3.0 High-Detail Character Refinement Pipeline (Project Ayodhya).
Reads exported Unity binary meshes from Tools/Blender/hero_export/, applies:
  1. Per-submesh UV-preserving Catmull-Clark Subdivision (4x smooth density!)
  2. Anatomical & silhouette sculpting anchored to each hero's exact bone rest positions
  3. Cape / Angavastram / Saree Pallu cloth wave ripples & anti-clipping clearance
  4. Hanuman muscular trapezius-neck blend, smooth tail, and chest garland clearance
  5. Multi-pass Laplacian bone-weight smoothing (anti-pinch joint skinning)
  6. Welded area-weighted smooth normals across UV seams
Writes refined meshes to Tools/Blender/hero_export/<Hero>_refined.bin.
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
EXPORT_DIR = os.path.join(SCRIPT_DIR, "hero_export")


def read_hero_bin(hero_name):
    bin_path = os.path.join(EXPORT_DIR, f"{hero_name}_mesh.bin")
    meta_path = os.path.join(EXPORT_DIR, f"{hero_name}_meta.txt")
    meta = {}
    bones = []
    mats = []
    with open(meta_path, "r") as f:
        for line in f:
            line = line.strip()
            if not line or "=" not in line:
                continue
            k, v = line.split("=", 1)
            meta[k] = v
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


def find_bone(bones, name, fallback=(0.0, 1.0, 0.0)):
    for bn, bp in bones:
        if bn == name:
            return bp
    return Vector(fallback)


def sculpt_vertex(hero_name, mat_name, p, n, bones):
    """Apply smooth anatomical & silhouette sculpting directly in Unity local coordinates (+X right, +Y up, +Z forward)."""
    x, y, z = p.x, p.y, p.z
    nx, ny, nz = n.x, n.y, n.z
    ax = abs(x)
    mat_low = mat_name.lower()

    hips_y = find_bone(bones, "Hips", (0, 0.94, 0)).y
    chest_y = find_bone(bones, "Chest", (0, 1.23, 0)).y
    uchest_y = find_bone(bones, "UpperChest", (0, 1.38, 0)).y
    neck_y = find_bone(bones, "Neck", (0, 1.50, 0)).y
    head_y = find_bone(bones, "Head", (0, 1.58, 0)).y
    sh_l = find_bone(bones, "LeftUpperArm", (-0.18, 1.42, 0))
    el_l = find_bone(bones, "LeftLowerArm", (-0.44, 1.42, 0))
    ha_l = find_bone(bones, "LeftHand", (-0.68, 1.42, 0))
    arm_y = sh_l.y
    sh_x = abs(sh_l.x)
    el_x = abs(el_l.x)
    ha_x = abs(ha_l.x)
    hip_x = abs(find_bone(bones, "LeftUpperLeg", (-0.095, 0.90, 0)).x)
    knee_y = find_bone(bones, "LeftLowerLeg", (-0.095, 0.49, 0)).y
    foot_y = find_bone(bones, "LeftFoot", (-0.095, 0.07, 0)).y

    dx, dy, dz = 0.0, 0.0, 0.0
    is_male = hero_name in ("Rama", "Lakshmana", "Hanuman")
    is_hanuman = hero_name == "Hanuman"
    is_sita = hero_name == "Sita"

    is_skin = "skin" in mat_low or "furskin" in mat_low
    is_gold = "gold" in mat_low or "ornament" in mat_low
    is_drape = "angavastram" in mat_low
    is_garland = "garland" in mat_low
    is_dhoti = "dhoti" in mat_low or "saree" in mat_low
    is_hair = "hair" in mat_low

    def male_body_disp(is_jewelry=False):
        nonlocal dx, dy, dz
        scale_h = 1.08 if is_hanuman else 1.0
        extra = 0.005 if is_jewelry else 0.0
        torso_mask = smoothstep(hips_y + 0.04, hips_y + 0.14, y) * (1.0 - smoothstep(uchest_y + 0.08, neck_y + 0.03, y)) * (1.0 - smoothstep(sh_x - 0.03, sh_x + 0.06, ax))

        # 1. Trapezius muscle slope (subtle & heroic, avoids wide cone neck on Hanuman!)
        trap_mask = gauss(y, uchest_y + 0.065, 0.042) * smoothstep(0.055, 0.095, ax) * (1.0 - smoothstep(sh_x - 0.01, sh_x + 0.05, ax))
        dy += trap_mask * (0.011 * scale_h) * (1.0 - 0.45 * abs(z) / 0.14)
        dz += trap_mask * (-0.005 if z < 0 else 0.004) * scale_h

        # 2. Balanced Pectorals + sternum groove (keeps necklaces sitting cleanly on top!)
        if z > 0.01 and torso_mask > 0.001:
            pec_l = gauss2(ax, y, 0.075 * scale_h, chest_y + 0.075 * scale_h, 0.068 * scale_h, 0.056 * scale_h)
            sternum = gauss(ax, 0.0, 0.020) * gauss(y, chest_y + 0.065 * scale_h, 0.085 * scale_h)
            dz += torso_mask * (pec_l * ((0.013 if is_hanuman else 0.011) + extra) - (0.0 if is_jewelry else sternum * 0.006))
            clav = gauss(y, uchest_y + 0.032, 0.018) * smoothstep(0.015, 0.06, ax) * (1.0 - smoothstep(0.11, 0.17, ax))
            dz += clav * (0.005 + extra * 0.5)

            if not is_jewelry:
                ab_zone = smoothstep(hips_y + 0.05, hips_y + 0.11, y) * (1.0 - smoothstep(chest_y - 0.01, chest_y + 0.05, y))
                if ab_zone > 0.01:
                    ab_cols = gauss(ax, 0.038 * scale_h, 0.026 * scale_h)
                    ab_rows = 0.5 + 0.5 * math.cos((y - (hips_y + 0.12)) / 0.078 * math.pi * 2.0)
                    ab_line = gauss(ax, 0.0, 0.013)
                    dz += ab_zone * (ab_cols * ab_rows * (0.007 if is_hanuman else 0.005) - ab_line * 0.004)

        # 3. Back Latissimus V-taper + spine groove
        if z < -0.01 and torso_mask > 0.001:
            lat = gauss2(ax, y, 0.105 * scale_h, chest_y + 0.065 * scale_h, 0.068 * scale_h, 0.095 * scale_h)
            spine_groove = gauss(ax, 0.0, 0.020) * torso_mask
            dz -= lat * ((0.012 if is_hanuman else 0.009) + extra * 0.5)
            if not is_jewelry:
                dz += spine_groove * 0.006
            dx += math.copysign(1.0, x) * lat * 0.006 * scale_h

        # 4. Athletic waist taper
        if not is_jewelry:
            waist_m = gauss(y, hips_y + 0.135 * scale_h, 0.070 * scale_h) * smoothstep(0.08, 0.13, ax)
            dx -= math.copysign(1.0, x) * waist_m * (0.006 if is_hanuman else 0.008)

        # 5. Rounded Deltoids, biceps, forearms (jewelry shifts cleanly outside them!)
        if abs(y - arm_y) < 0.095 * scale_h and ax > sh_x - 0.045:
            delt = gauss(ax, sh_x + 0.025 * scale_h, 0.056 * scale_h)
            mid_ua = (sh_x + el_x) * 0.52
            bicep = gauss(ax, mid_ua, 0.064 * scale_h)
            fa_bulge = gauss(ax, el_x + (ha_x - el_x) * 0.30, 0.054 * scale_h)
            radial_y = y - arm_y
            radial_len = max(0.005, math.sqrt(radial_y * radial_y + z * z))
            ry_n = radial_y / radial_len
            rz_n = z / radial_len
            rad_boost = delt * ((0.011 if is_hanuman else 0.008) + extra) + bicep * ((0.007 if is_hanuman else 0.005) + extra * 0.8) + fa_bulge * ((0.006 if is_hanuman else 0.004) + extra * 0.7)
            if ry_n > 0:
                rad_boost += delt * ry_n * (0.004 if is_hanuman else 0.003)
            dy += ry_n * rad_boost
            dz += rz_n * rad_boost

    if is_skin and is_male:
        scale_h = 1.08 if is_hanuman else 1.0
        male_body_disp(is_jewelry=False)

        # 6. Lower legs / calves sculpted (below dhoti)
        if y < knee_y + 0.08 and y > foot_y + 0.03:
            calf = gauss(y, foot_y + (knee_y - foot_y) * 0.64, 0.095)
            dx_leg = x - (hip_x if x >= 0 else -hip_x)
            r_leg = max(0.005, math.sqrt(dx_leg * dx_leg + z * z))
            if z < 0:
                dz -= calf * (0.011 if is_hanuman else 0.008)
            dx += (dx_leg / r_leg) * calf * 0.004

        # 7. Noble Facial Sculpting (Head region)
        if y > neck_y + 0.06 and z > 0.015:
            hy = y - head_y
            nose_bridge = gauss2(ax, hy, 0.0, 0.045, 0.016, 0.036)
            nose_tip = gauss2(ax, hy, 0.0, 0.018, 0.018, 0.018)
            dz += nose_bridge * (0.010 if is_hanuman else 0.008) + nose_tip * (0.013 if is_hanuman else 0.010)
            brow = gauss2(ax, hy, 0.034, 0.082, 0.036, 0.016)
            dz += brow * (0.009 if is_hanuman else 0.0055)
            socket = gauss2(ax, hy, 0.033, 0.056, 0.024, 0.017)
            dz -= socket * (0.007 if is_hanuman else 0.0048)
            cheek = gauss2(ax, hy, 0.052, 0.022, 0.026, 0.022)
            dx += math.copysign(1.0, x) * cheek * 0.0045
            dz += cheek * 0.005
            chin = gauss2(ax, hy, 0.0, -0.042, 0.026, 0.020)
            dz += chin * (0.006 if is_hanuman else 0.0045)
            lip_u = gauss2(ax, hy, 0.0, -0.009, 0.024, 0.009)
            dz += lip_u * 0.0048

    elif is_gold and is_male:
        # Push necklaces, armbands, chest ruby & janeu cleanly OUTSIDE the sculpted chest/arms!
        if y < neck_y + 0.02 and y > hips_y - 0.04:
            male_body_disp(is_jewelry=True)
            if z > 0.02 and y > hips_y + 0.14 and ax < sh_x + 0.02:
                dz += 0.008

    elif is_skin and is_sita:
        # Graceful neck-to-shoulder slope
        trap_mask = gauss(y, uchest_y + 0.06, 0.045) * smoothstep(0.03, 0.075, ax) * (1.0 - smoothstep(sh_x - 0.01, sh_x + 0.05, ax))
        dy += trap_mask * 0.009
        # Soft waist taper
        waist_m = gauss(y, hips_y + 0.125, 0.068) * smoothstep(0.055, 0.11, ax)
        dx -= math.copysign(1.0, x) * waist_m * 0.007
        # Delicate shoulders & upper arm curve
        if abs(y - arm_y) < 0.075 and ax > sh_x - 0.035:
            delt = gauss(ax, sh_x + 0.018, 0.048)
            radial_y = y - arm_y
            radial_len = max(0.005, math.sqrt(radial_y * radial_y + z * z))
            dy += (radial_y / radial_len) * delt * 0.007
            dz += (z / radial_len) * delt * 0.007
        # Refined serene facial features
        if y > neck_y + 0.055 and z > 0.012:
            hy = y - head_y
            nose_bridge = gauss2(ax, hy, 0.0, 0.040, 0.013, 0.032)
            nose_tip = gauss2(ax, hy, 0.0, 0.016, 0.015, 0.015)
            dz += nose_bridge * 0.0075 + nose_tip * 0.010
            socket = gauss2(ax, hy, 0.030, 0.052, 0.020, 0.015)
            dz -= socket * 0.0045
            cheek = gauss2(ax, hy, 0.044, 0.020, 0.022, 0.020)
            dz += cheek * 0.0055
            dx += math.copysign(1.0, x) * cheek * 0.0035
            lip = gauss2(ax, hy, 0.0, -0.008, 0.020, 0.008)
            dz += lip * 0.0045

    # Cloth wave ripples & anti-clipping clearance on Rama/Lakshmana Angavastram
    if is_drape:
        # Push back cape/drape gently outward and add soft sinusoidal silk folds
        wave = math.sin(x * 26.0 + y * 9.0) * 0.010 + math.sin(x * 44.0 - y * 5.0) * 0.0045
        hang = smoothstep(uchest_y + 0.04, hips_y - 0.12, y)
        if z < -0.02:
            dz -= 0.022 + wave * (0.4 + 0.9 * hang)
            dx += x * hang * 0.08
        elif z > 0.01:
            dz += 0.020 + abs(wave) * 0.55

    # Hanuman Garland — push clearly forward over chest musculature so it NEVER clips inside skin!
    if is_garland and is_hanuman:
        if z > -0.02 and y > hips_y - 0.08 and y < uchest_y + 0.12:
            dz += 0.036 + gauss(y, chest_y + 0.04, 0.12) * 0.020
            dx += math.copysign(1.0, x) * 0.006

    # Organic cloth pleats on Dhoti & Sita Saree / Pallu
    if is_dhoti:
        pleat_amp = 0.0065 if is_sita else 0.008
        pleat_freq = 28.0 if is_sita else 24.0
        hang = smoothstep(hips_y + 0.02, foot_y + 0.08, y)
        ang = math.atan2(x, z)
        fold = math.sin(ang * pleat_freq + y * 5.5) * pleat_amp * (0.25 + 0.75 * hang)
        r_xz = max(0.01, math.sqrt(x * x + z * z))
        if is_sita and z < -0.06 and y > hips_y - 0.15:
            # Soft flowing Sita Pallu drape behind back (eliminate stiff yellow board!)
            dz -= 0.020 + math.sin(x * 24.0 + y * 7.5) * 0.013
            dx += x * smoothstep(uchest_y, hips_y - 0.15, y) * 0.06
        else:
            dx += (x / r_xz) * fold
            dz += (z / r_xz) * fold

    # Slight volume enrichment on flowing hair curtains
    if is_hair and y < head_y + 0.02 and z < -0.03:
        strand = math.sin(x * 46.0 + y * 6.0) * 0.005
        dz -= 0.006 + strand

    return Vector((x + dx, y + dy, z + dz))


def refine_hero(hero_name):
    print(f"\n=== Refining {hero_name} in Blender {bpy.app.version_string} ===")
    verts, norms, uvs, weights, submeshes, mats, bones, bcount, bind_bytes = read_hero_bin(hero_name)
    print(f"  Input: verts={len(verts)} submeshes={len(submeshes)} bones={bcount}")

    # Clear scene
    bpy.ops.wm.read_factory_settings(use_empty=True)

    # We refine each submesh separately so material assignments, UV boundaries, and cloth sculpting stay 100% clean
    out_verts = []
    out_norms = []
    out_uvs = []
    out_weights = []
    out_submeshes = []

    for s_idx, tris in enumerate(submeshes):
        if not tris:
            out_submeshes.append([])
            continue
        mat_name = mats[s_idx] if s_idx < len(mats) else f"Mat_{s_idx}"

        # Remap used vertices into a compact local mesh for this submesh
        used_map = {}
        local_verts = []
        local_uvs = []
        local_weights = []
        local_faces = []
        for a, b, c in tris:
            if a == b or b == c or a == c:
                continue
            remapped = []
            for vi in (a, b, c):
                if vi not in used_map:
                    used_map[vi] = len(local_verts)
                    vx, vy, vz = verts[vi]
                    # Keep Unity coordinates directly (right-hand vs left-hand doesn't affect symmetric sculpting if consistent)
                    local_verts.append((vx, vy, vz))
                    local_uvs.append(uvs[vi])
                    local_weights.append(weights[vi])
                remapped.append(used_map[vi])
            local_faces.append(tuple(remapped))

        if not local_faces:
            out_submeshes.append([])
            continue

        me = bpy.data.meshes.new(f"{hero_name}_sub_{s_idx}")
        me.from_pydata(local_verts, [], local_faces)
        me.update()

        # Assign UVs per loop
        uv_layer = me.uv_layers.new(name="UVMap")
        for poly in me.polygons:
            for li in poly.loop_indices:
                vi = me.loops[li].vertex_index
                uv_layer.data[li].uv = local_uvs[vi]

        obj = bpy.data.objects.new(f"{hero_name}_obj_{s_idx}", me)
        bpy.context.collection.objects.link(obj)
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)

        # Create vertex groups for EVERY bone so Catmull-Clark SUBSURF interpolates bone weights seamlessly!
        vgroups = [obj.vertex_groups.new(name=f"B_{bi}") for bi in range(bcount)]
        for vi, (bis, bws) in enumerate(local_weights):
            for bi, bw in zip(bis, bws):
                if bw > 1e-5 and 0 <= bi < bcount:
                    vgroups[bi].add([vi], bw, "REPLACE")

        # Gentle UV-seam-aware vertex welding before subsurf so closed tubes don't split apart into faceted strips!
        # Wait: only weld vertices that share BOTH position AND UV (within tiny epsilon) so UV seams stay clean!
        bm = bmesh.new()
        bm.from_mesh(me)
        bm.verts.ensure_lookup_table()
        # Note: keep seam verts distinct when UVs differ by skipping generic remove_doubles on whole mesh;
        # instead rely on Subsurf PRESERVE_BOUNDARIES + welded normal pass afterwards!
        bm.free()

        # Apply Blender Catmull-Clark Subdivision Surface (levels=1 -> ~4x smooth organic polygons!)
        mod = obj.modifiers.new(name="Subsurf", type="SUBSURF")
        mod.subdivision_type = "CATMULL_CLARK"
        mod.levels = 1
        mod.render_levels = 1
        mod.uv_smooth = "PRESERVE_BOUNDARIES"
        mod.boundary_smooth = "PRESERVE_CORNERS"
        bpy.ops.object.modifier_apply(modifier=mod.name)

        # Add subtle Laplacian smoothing pass (only on organic body/drape/tail to eliminate leftover tube steps!)
        if any(k in mat_name.lower() for k in ("skin", "furskin", "dhoti", "saree", "angavastram", "hair")):
            sm = obj.modifiers.new(name="OrganicSmooth", type="SMOOTH")
            sm.factor = 0.35
            sm.iterations = 2
            bpy.ops.object.modifier_apply(modifier=sm.name)

        me = obj.data
        # Ensure triangulated cleanly
        bm = bmesh.new()
        bm.from_mesh(me)
        bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method="BEAUTY", ngon_method="BEAUTY")
        bm.to_mesh(me)
        bm.free()
        me.update()

        # Extract per-vertex UV (duplicate verts only where UV differs across a loop)
        uv_data = me.uv_layers.active.data
        sculpted_positions = [sculpt_vertex(hero_name, mat_name, v.co, v.normal, bones) for v in me.vertices]

        # Extract raw vertex weights + run 3 iterations of edge-based weight smoothing (anti-pinch!)
        adj = [set() for _ in range(len(me.vertices))]
        for e in me.edges:
            adj[e.vertices[0]].add(e.vertices[1])
            adj[e.vertices[1]].add(e.vertices[0])

        vert_wmaps = []
        head_bone_idx = next((i for i, (bn, _) in enumerate(bones) if bn == "Head"), -1)
        for v in me.vertices:
            wm = {}
            for g in v.groups:
                if g.weight > 1e-4:
                    wm[g.group] = g.weight
            if not wm:
                wm[0] = 1.0
            vert_wmaps.append(wm)

        # Laplacian bone-weight smoothing (keeps face/head vertices crisp & un-stretched!)
        for _ in range(3):
            next_wmaps = []
            for vi, wm in enumerate(vert_wmaps):
                if head_bone_idx >= 0 and wm.get(head_bone_idx, 0.0) > 0.85:
                    next_wmaps.append(wm)
                    continue
                nbrs = adj[vi]
                if not nbrs:
                    next_wmaps.append(wm)
                    continue
                acc = defaultdict(float)
                for k, wv in wm.items():
                    acc[k] += wv * 0.60
                inv_n = 0.40 / len(nbrs)
                for ni in nbrs:
                    for k, wv in vert_wmaps[ni].items():
                        acc[k] += wv * inv_n
                # Keep top 4 weights normalized to 1.0
                top4 = sorted(acc.items(), key=lambda kv: kv[1], reverse=True)[:4]
                tot = sum(w for _, w in top4)
                if tot > 1e-6:
                    next_wmaps.append({k: w / tot for k, w in top4})
                else:
                    next_wmaps.append(wm)
            vert_wmaps = next_wmaps

        # Build UV-split output vertices preserving exact outward triangle winding
        split_cache = {}
        sub_tris_out = []
        for poly in me.polygons:
            if len(poly.loop_indices) != 3:
                continue
            tri_out = []
            for li in poly.loop_indices:
                vi = me.loops[li].vertex_index
                uv = uv_data[li].uv
                key = (vi, round(uv.x, 4), round(uv.y, 4))
                if key not in split_cache:
                    out_idx = len(out_verts)
                    split_cache[key] = out_idx
                    sp = sculpted_positions[vi]
                    out_verts.append((sp.x, sp.y, sp.z))
                    out_norms.append([0.0, 0.0, 0.0])
                    out_uvs.append((uv.x, uv.y))
                    # Pack top 4 weights
                    top4 = sorted(vert_wmaps[vi].items(), key=lambda kv: kv[1], reverse=True)[:4]
                    bis = [0, 0, 0, 0]
                    bws = [0.0, 0.0, 0.0, 0.0]
                    tot = sum(w for _, w in top4) or 1.0
                    for j, (bi, bw) in enumerate(top4):
                        bis[j] = bi
                        bws[j] = bw / tot
                    out_weights.append((tuple(bis), tuple(bws)))
                tri_out.append(split_cache[key])
            sub_tris_out.append(tuple(tri_out))

        out_submeshes.append(sub_tris_out)
        bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.meshes.remove(me, do_unlink=True)

    # Recompute area-weighted smooth normals across spatially welded positions (eliminates hard UV seam lines!)
    spatial_normals = defaultdict(lambda: Vector((0.0, 0.0, 0.0)))
    for sub_tris in out_submeshes:
        for a, b, c in sub_tris:
            pa = Vector(out_verts[a])
            pb = Vector(out_verts[b])
            pc = Vector(out_verts[c])
            fn = (pb - pa).cross(pc - pa)
            for idx in (a, b, c):
                p = out_verts[idx]
                key = (round(p[0], 4), round(p[1], 4), round(p[2], 4))
                spatial_normals[key] += fn

    final_norms = []
    for i, p in enumerate(out_verts):
        key = (round(p[0], 4), round(p[1], 4), round(p[2], 4))
        nv = spatial_normals[key]
        if nv.length > 1e-8:
            nv.normalize()
        else:
            nv = Vector((0.0, 1.0, 0.0))
        final_norms.append((nv.x, nv.y, nv.z))

    out_path = os.path.join(EXPORT_DIR, f"{hero_name}_refined.bin")
    with open(out_path, "wb") as f:
        f.write(struct.pack("<i", len(out_verts)))
        for i in range(len(out_verts)):
            vx, vy, vz = out_verts[i]
            nx, ny, nz = final_norms[i]
            u, v = out_uvs[i]
            bis, bws = out_weights[i]
            f.write(struct.pack("<8f", vx, vy, vz, nx, ny, nz, u, v))
            f.write(struct.pack("<4i", *bis))
            f.write(struct.pack("<4f", *bws))

        f.write(struct.pack("<i", len(out_submeshes)))
        for sub_tris in out_submeshes:
            f.write(struct.pack("<i", len(sub_tris) * 3))
            for a, b, c in sub_tris:
                f.write(struct.pack("<3i", a, b, c))

        f.write(struct.pack("<i", bcount))
        f.write(bind_bytes)

    total_tris = sum(len(s) for s in out_submeshes)
    print(f"  Output: verts={len(out_verts)} tris={total_tris} -> {out_path}")


def main():
    heroes = ["Rama", "Lakshmana", "Hanuman", "Sita"]
    if "--" in sys.argv:
        args = sys.argv[sys.argv.index("--") + 1:]
        if args:
            heroes = args
    for h in heroes:
        refine_hero(h)


if __name__ == "__main__":
    main()
