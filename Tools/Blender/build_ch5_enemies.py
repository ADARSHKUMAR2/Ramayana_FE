#!/usr/bin/env python3
"""
Builds three brand-new, high-detail Chapter 5 (Panchavati / Dandakaranya) enemy 3D models
in Blender 5.3.0 with articulated named sub-parts (for crisp procedural/animator rigs)
and exports clean FBX + OBJ + material specs into Assets/Art/Characters/Ch5Enemies/,
plus a contact-sheet preview render!

Models:
  1. KhadgaPhantom  - Spectral horned shadow assassin with twin glowing cyan Khadga sickles
  2. AgniYaksha     - Floating temple flame caster with solar halo crown & 3 orbiting braziers
  3. DandakaGolem   - Towering 2.75m corrupted ironwood & basalt colossus with monolith maul

Run with:
  /Applications/Blender.app/Contents/MacOS/Blender --background --python Tools/Blender/build_ch5_enemies.py
"""

import math
import os
import sys
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT_DIR = os.path.join(ROOT, "Assets", "Art", "Characters", "Ch5Enemies")
PREVIEW_PATH = "/Users/adarsh/.gemini/antigravity/brain/6dfa6439-e244-482b-b187-955393e923aa/scratch/ch5_enemies_preview.png"


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_mat(name, base_color, metallic=0.0, roughness=0.5, emission=None, emission_strength=0.0):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*base_color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    if emission is not None and emission_strength > 0.0:
        if "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = (*emission, 1.0)
            bsdf.inputs["Emission Strength"].default_value = emission_strength
        elif "Emission" in bsdf.inputs:
            bsdf.inputs["Emission"].default_value = (*emission, 1.0)
    return mat


def add_smooth(obj):
    if obj.type != "MESH":
        return
    for p in obj.data.polygons:
        p.use_smooth = True


def assign_mat(obj, mat):
    if obj.data.materials:
        obj.data.materials[0] = mat
    else:
        obj.data.materials.append(mat)


def add_bevel(obj, width=0.015, segments=2):
    mod = obj.modifiers.new("Bevel", "BEVEL")
    mod.width = width
    mod.segments = segments
    mod.limit_method = "ANGLE"
    mod.angle_limit = math.radians(32)


def add_subsurf(obj, levels=1):
    mod = obj.modifiers.new("Subsurf", "SUBSURF")
    mod.levels = levels
    mod.render_levels = levels


def create_parent(name, location=(0, 0, 0)):
    empty = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(empty)
    empty.location = location
    return empty


def parent_keep(child, parent):
    child.parent = parent


def make_uv_sphere(name, loc, scale, mat, seg=24, ring=16, subsurf=1, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=ring, radius=1.0, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign_mat(o, mat)
    add_smooth(o)
    if subsurf > 0:
        add_subsurf(o, subsurf)
    return o


def make_box(name, loc, scale, mat, rot=(0, 0, 0), bevel=0.02):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign_mat(o, mat)
    add_smooth(o)
    if bevel > 0:
        add_bevel(o, bevel, 2)
    return o


def make_cyl(name, loc, radius1, radius2, depth, mat, verts=20, rot=(0, 0, 0), bevel=0.0):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=radius1, radius2=radius2, depth=depth, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    assign_mat(o, mat)
    add_smooth(o)
    if bevel > 0:
        add_bevel(o, bevel, 2)
    return o


def make_torus(name, loc, major_r, minor_r, mat, major_seg=32, minor_seg=12, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_torus_add(
        major_radius=major_r, minor_radius=minor_r,
        major_segments=major_seg, minor_segments=minor_seg,
        location=loc, rotation=rot,
    )
    o = bpy.context.active_object
    o.name = name
    assign_mat(o, mat)
    add_smooth(o)
    return o


def make_curved_tube(name, points, radii, mat, sides=10):
    """Creates a smooth tapered curved mesh along 3D points (horns, sickle blades, antlers, vines)."""
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    rings = []
    n = len(points)
    for i in range(n):
        p = Vector(points[i])
        if i == 0:
            tangent = (Vector(points[1]) - p).normalized()
        elif i == n - 1:
            tangent = (p - Vector(points[-2])).normalized()
        else:
            tangent = (Vector(points[i + 1]) - Vector(points[i - 1])).normalized()
        ref = Vector((0, 1, 0)) if abs(tangent.y) < 0.9 else Vector((1, 0, 0))
        side = tangent.cross(ref).normalized()
        up = side.cross(tangent).normalized()
        r = radii[i]
        ring = []
        for s in range(sides):
            ang = 2.0 * math.pi * s / sides
            v = bm.verts.new(p + (side * math.cos(ang) + up * math.sin(ang)) * r)
            ring.append(v)
        rings.append(ring)
    for i in range(n - 1):
        r0, r1 = rings[i], rings[i + 1]
        for s in range(sides):
            sn = (s + 1) % sides
            bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
    bm.faces.new(reversed(rings[0]))
    bm.faces.new(rings[-1])
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()

    o = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(o)
    assign_mat(o, mat)
    add_smooth(o)
    return o


def add_noise_displace(obj, strength=0.04, scale=0.6, seed=1):
    """Organic faceted stone/bark displacement directly on mesh vertices (fast, deterministic)."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    for v in bm.verts:
        p = v.co
        n = (
            math.sin(p.x * 7.3 * scale + seed) * math.cos(p.y * 6.1 * scale + seed * 1.7)
            + 0.55 * math.sin(p.z * 11.7 * scale - p.x * 5.2 + seed * 2.3)
        )
        if v.normal.length > 1e-4:
            v.co += v.normal * (n * strength)
    bm.normal_update()
    bm.to_mesh(obj.data)
    bm.free()


def make_flame_cluster(name, center, mat_fire, scale=1.0):
    """Dynamic jagged multi-tongue flame cluster instead of a smooth egg sphere."""
    cx, cy, cz = center
    parts = [
        make_cyl(f"{name}_Core", (cx, cy, cz + 0.08 * scale), 0.11 * scale, 0.008 * scale, 0.34 * scale, mat_fire, verts=8),
        make_cyl(f"{name}_L", (cx - 0.06 * scale, cy + 0.02 * scale, cz + 0.04 * scale), 0.065 * scale, 0.005 * scale, 0.24 * scale, mat_fire, verts=7, rot=(0.12, -0.34, 0)),
        make_cyl(f"{name}_R", (cx + 0.06 * scale, cy - 0.02 * scale, cz + 0.04 * scale), 0.065 * scale, 0.005 * scale, 0.25 * scale, mat_fire, verts=7, rot=(-0.10, 0.32, 0)),
        make_cyl(f"{name}_F", (cx, cy + 0.06 * scale, cz + 0.03 * scale), 0.055 * scale, 0.005 * scale, 0.21 * scale, mat_fire, verts=6, rot=(0.30, 0.0, 0)),
    ]
    return join_objs(parts, name)


def make_moss_cluster(name, center, radii, mat_moss, seed=1):
    """Organic layered moss/foliage tuft cluster instead of a single smooth oval."""
    cx, cy, cz = center
    rx, ry, rz = radii
    parts = []
    offsets = [(0, 0, 0, 0.72), (-0.42, 0.12, -0.06, 0.56), (0.44, -0.08, -0.05, 0.58),
               (-0.18, -0.22, 0.14, 0.48), (0.22, 0.20, 0.10, 0.50)]
    for i, (ox, oy, oz, sf) in enumerate(offsets):
        o = make_uv_sphere(f"{name}_{i}", (cx + ox * rx, cy + oy * ry, cz + oz * rz),
                           (rx * sf, ry * sf, rz * sf), mat_moss, seg=12, ring=8, subsurf=0)
        add_noise_displace(o, strength=0.028 * max(rx, rz), scale=2.2, seed=seed + i * 3.1)
        parts.append(o)
    return join_objs(parts, name)


def make_bevel_strip(name, p_top, width_top, width_bot, depth, mat):
    """Tapered cloth pennant / cape strip (sharp organic V-tail instead of boxy plank)."""
    bm = bmesh.new()
    x0, y0, z0 = p_top
    z_mid = z0 - depth * 0.65
    z_tip = z0 - depth
    v_tl = bm.verts.new((x0 - width_top * 0.5, y0, z0))
    v_tr = bm.verts.new((x0 + width_top * 0.5, y0, z0))
    v_ml = bm.verts.new((x0 - width_bot * 0.55, y0 - depth * 0.12, z_mid))
    v_mr = bm.verts.new((x0 + width_bot * 0.55, y0 - depth * 0.12, z_mid))
    v_tip = bm.verts.new((x0, y0 - depth * 0.22, z_tip))
    bm.faces.new((v_tl, v_tr, v_mr, v_ml))
    bm.faces.new((v_ml, v_mr, v_tip))
    bm.normal_update()
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    o = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(o)
    mod = o.modifiers.new("Solidify", "SOLIDIFY")
    mod.thickness = 0.028
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.modifier_apply(modifier="Solidify")
    assign_mat(o, mat)
    add_smooth(o)
    return o


def make_sickle_blade(name, mat_blade, mat_edge, mat_hilt, side=1.0):
    """Builds a curved crescent Khadga sickle blade centered at the hand grip (0,0,0)."""
    parts = []
    # Hilt & pommel
    h = make_cyl(f"{name}_Hilt", (0, 0, 0), 0.032, 0.028, 0.24, mat_hilt, verts=12, rot=(math.radians(90), 0, 0))
    parts.append(h)
    guard = make_box(f"{name}_Guard", (0, 0.12, 0), (0.14, 0.035, 0.065), mat_hilt, bevel=0.008)
    parts.append(guard)
    pommel = make_uv_sphere(f"{name}_Pommel", (0, -0.14, 0), (0.045, 0.045, 0.045), mat_edge, seg=12, ring=8, subsurf=0)
    parts.append(pommel)

    # Curved steel spine + glowing cyan cutting edge
    spine_pts = []
    spine_r = []
    edge_pts = []
    edge_r = []
    for i in range(14):
        t = i / 13.0
        y = 0.14 + t * 0.78
        x = side * (0.02 + 0.26 * (t ** 1.75))
        z = -0.02 * math.sin(t * math.pi)
        spine_pts.append((x, y, z))
        spine_r.append(0.042 * (1.0 - 0.72 * t) + 0.008)
        edge_pts.append((x - side * (0.055 * (1.0 - 0.65 * t) + 0.012), y + 0.01, z))
        edge_r.append(0.018 * (1.0 - 0.6 * t) + 0.006)
    parts.append(make_curved_tube(f"{name}_Spine", spine_pts, spine_r, mat_blade, sides=6))
    parts.append(make_curved_tube(f"{name}_Edge", edge_pts, edge_r, mat_edge, sides=6))
    return join_objs(parts, name)


def join_objs(objs, new_name):
    if not objs:
        return None
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1:
        bpy.ops.object.join()
    res = bpy.context.active_object
    res.name = new_name
    # Apply modifiers cleanly
    for mod in list(res.modifiers):
        try:
            bpy.ops.object.modifier_apply(modifier=mod.name)
        except Exception:
            pass
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return res


def set_origin_to(obj, world_pos):
    saved = bpy.context.scene.cursor.location.copy()
    bpy.context.scene.cursor.location = Vector(world_pos)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    bpy.context.scene.cursor.location = saved


# ==============================================================================
# 1. KHADGA PHANTOM — Spectral Horned Shadow Assassin
# ==============================================================================
def build_khadga_phantom():
    root = create_parent("KhadgaPhantom")

    m_armor = make_mat("KP_Obsidian", (0.09, 0.09, 0.14), metallic=0.62, roughness=0.34)
    m_cloth = make_mat("KP_ShadowCloth", (0.06, 0.04, 0.11), metallic=0.05, roughness=0.82)
    m_bronze = make_mat("KP_DarkBronze", (0.56, 0.40, 0.22), metallic=0.85, roughness=0.32)
    m_glow = make_mat("KP_CyanRune", (0.10, 1.0, 0.82), metallic=0.1, roughness=0.18, emission=(0.12, 1.0, 0.82), emission_strength=4.5)
    m_steel = make_mat("KP_BladeSteel", (0.19, 0.24, 0.30), metallic=0.92, roughness=0.22)

    body_parts = []
    # Greaves & feet (grounded at z=0 in Blender -> Y=0 in Unity)
    for sx in (-1, 1):
        body_parts.append(make_cyl(f"Foot_{sx}", (sx * 0.20, 0.05, 0.07), 0.10, 0.08, 0.14, m_armor, verts=12, rot=(math.radians(82), 0, 0)))
        body_parts.append(make_cyl(f"Shin_{sx}", (sx * 0.19, -0.02, 0.36), 0.075, 0.105, 0.50, m_armor, verts=14, rot=(math.radians(-10), 0, 0)))
        body_parts.append(make_uv_sphere(f"Knee_{sx}", (sx * 0.19, 0.05, 0.58), (0.095, 0.105, 0.09), m_bronze, seg=14, ring=10, subsurf=0))
        body_parts.append(make_cyl(f"Thigh_{sx}", (sx * 0.18, -0.02, 0.78), 0.10, 0.13, 0.46, m_cloth, verts=14, rot=(math.radians(8), 0, 0)))
    # Pelvis & waist sash
    body_parts.append(make_box("Pelvis", (0, 0, 0.98), (0.42, 0.26, 0.20), m_armor, bevel=0.04))
    body_parts.append(make_torus("Belt", (0, 0, 1.05), 0.20, 0.04, m_bronze))
    body_parts.append(make_box("WaistRune", (0, 0.16, 1.05), (0.09, 0.04, 0.09), m_glow, rot=(0, math.radians(45), 0), bevel=0.01))
    # Armored tattered loincloth flaps
    body_parts.append(make_box("TabardF", (0, 0.15, 0.78), (0.20, 0.03, 0.42), m_cloth, rot=(math.radians(6), 0, 0), bevel=0.01))
    body_parts.append(make_box("TabardB", (0, -0.16, 0.75), (0.26, 0.03, 0.48), m_cloth, rot=(math.radians(-10), 0, 0), bevel=0.01))
    # Lean sculpted torso with layered obsidian rib-plates
    body_parts.append(make_cyl("Torso", (0, 0.02, 1.32), 0.19, 0.28, 0.56, m_armor, verts=16))
    for i in range(3):
        z = 1.18 + i * 0.11
        w = 0.34 + i * 0.055
        body_parts.append(make_box(f"Rib_{i}", (0, 0.17, z), (w, 0.10, 0.065), m_bronze if i == 2 else m_armor, rot=(math.radians(12), 0, 0), bevel=0.015))
    # Glowing chest core diamond
    body_parts.append(make_box("ChestCore", (0, 0.23, 1.38), (0.09, 0.05, 0.13), m_glow, rot=(0, math.radians(45), 0), bevel=0.01))
    # Sharp swept pauldrons
    for sx in (-1, 1):
        body_parts.append(make_uv_sphere(f"Pauldron_{sx}", (sx * 0.36, 0.0, 1.54), (0.19, 0.16, 0.13), m_armor, seg=16, ring=10, rot=(0, sx * math.radians(-18), 0)))
        body_parts.append(make_cyl(f"PauldronSpike_{sx}", (sx * 0.48, -0.02, 1.66), 0.065, 0.008, 0.28, m_bronze, verts=8, rot=(0, sx * math.radians(48), 0)))
        body_parts.append(make_box(f"PauldronRune_{sx}", (sx * 0.38, 0.13, 1.55), (0.05, 0.03, 0.08), m_glow, rot=(0, sx * math.radians(30), 0), bevel=0.006))

    body = join_objs(body_parts, "KP_Body")
    set_origin_to(body, (0, 0, 0))
    parent_keep(body, root)

    # Head with fierce horned mask & glowing cyan eyes
    head_parts = []
    head_parts.append(make_uv_sphere("Skull", (0, 0.04, 1.80), (0.155, 0.18, 0.195), m_armor, seg=18, ring=14))
    head_parts.append(make_box("MaskFace", (0, 0.19, 1.76), (0.20, 0.08, 0.24), m_bronze, rot=(math.radians(-8), 0, 0), bevel=0.02))
    head_parts.append(make_box("CrownFin", (0, 0.04, 2.02), (0.06, 0.26, 0.18), m_bronze, rot=(math.radians(-15), 0, 0), bevel=0.015))
    for sx in (-1, 1):
        head_parts.append(make_box(f"Eye_{sx}", (sx * 0.062, 0.23, 1.81), (0.068, 0.03, 0.028), m_glow, rot=(0, sx * math.radians(-16), 0), bevel=0.004))
        # Swept ram horns
        hpts = [
            (sx * 0.12, 0.02, 1.90),
            (sx * 0.24, -0.05, 2.02),
            (sx * 0.34, -0.18, 2.06),
            (sx * 0.30, -0.32, 1.95),
            (sx * 0.22, -0.38, 1.82),
        ]
        hr = [0.055, 0.046, 0.036, 0.022, 0.008]
        head_parts.append(make_curved_tube(f"Horn_{sx}", hpts, hr, m_obsidian if False else m_armor, sides=8))
    head = join_objs(head_parts, "KP_Head")
    set_origin_to(head, (0, 0.02, 1.62))
    parent_keep(head, root)

    # Tattered split pennant mantle (sharp flowing tails instead of rectangular slab)
    mantle_parts = [
        make_bevel_strip("CapeL", (-0.19, -0.18, 1.54), 0.18, 0.22, 1.18, m_cloth),
        make_bevel_strip("CapeC", (0.0, -0.20, 1.56), 0.26, 0.30, 1.38, m_cloth),
        make_bevel_strip("CapeR", (0.19, -0.18, 1.54), 0.18, 0.22, 1.18, m_cloth),
        make_torus("CapeClasp", (0.0, -0.14, 1.56), 0.22, 0.028, m_bronze),
    ]
    mantle = join_objs(mantle_parts, "KP_Mantle")
    set_origin_to(mantle, (0, -0.18, 1.54))
    parent_keep(mantle, root)

    # Articulated arms + twin curved Khadga blades
    for sx, tag in [(-1, "L"), (1, "R")]:
        arm_parts = [
            make_cyl(f"UpperArm_{tag}", (sx * 0.42, 0.02, 1.32), 0.072, 0.088, 0.38, m_cloth, verts=12, rot=(0, sx * math.radians(-16), 0)),
            make_cyl(f"Bracer_{tag}", (sx * 0.50, 0.14, 1.08), 0.068, 0.082, 0.34, m_armor, verts=12, rot=(math.radians(38), sx * math.radians(-12), 0)),
            make_uv_sphere(f"Hand_{tag}", (sx * 0.53, 0.26, 0.96), (0.068, 0.075, 0.068), m_bronze, seg=10, ring=8, subsurf=0),
        ]
        blade = make_sickle_blade(f"Blade_{tag}", m_steel, m_glow, m_bronze, side=sx)
        blade.location = (sx * 0.53, 0.32, 0.96)
        blade.rotation_euler = (math.radians(-16), 0, sx * math.radians(-22))
        bpy.context.view_layer.update()
        arm_parts.append(blade)
        arm = join_objs(arm_parts, f"KP_Arm{tag}")
        set_origin_to(arm, (sx * 0.36, 0.0, 1.50))
        parent_keep(arm, root)

    return root


# ==============================================================================
# 2. AGNI YAKSHA — Floating Temple Flame Caster with 3 Orbiting Braziers
# ==============================================================================
def build_agni_yaksha():
    root = create_parent("AgniYaksha")

    m_bronze = make_mat("AY_TempleBronze", (0.72, 0.46, 0.18), metallic=0.88, roughness=0.28)
    m_basalt = make_mat("AY_Basalt", (0.14, 0.10, 0.12), metallic=0.35, roughness=0.58)
    m_robe = make_mat("AY_CrimsonRobe", (0.56, 0.12, 0.08), metallic=0.08, roughness=0.72)
    m_saffron = make_mat("AY_SaffronTrim", (0.88, 0.48, 0.12), metallic=0.2, roughness=0.52)
    m_fire = make_mat("AY_MoltenFire", (1.0, 0.48, 0.08), metallic=0.0, roughness=0.2, emission=(1.0, 0.50, 0.08), emission_strength=5.5)

    base_z = 0.55  # Floats dramatically above ground!
    body_parts = []
    # Swirling tapered floating spirit tail & layered robes
    body_parts.append(make_cyl("TailTip", (0, 0, base_z + 0.16), 0.04, 0.22, 0.46, m_robe, verts=16))
    body_parts.append(make_cyl("SkirtLow", (0, 0, base_z + 0.48), 0.20, 0.32, 0.38, m_robe, verts=18))
    body_parts.append(make_torus("SkirtRim1", (0, 0, base_z + 0.44), 0.24, 0.032, m_saffron))
    body_parts.append(make_cyl("SkirtMid", (0, 0, base_z + 0.78), 0.29, 0.23, 0.34, m_basalt, verts=18))
    body_parts.append(make_torus("WaistBand", (0, 0, base_z + 0.90), 0.25, 0.045, m_bronze))
    # Sculpted armored chest with glowing solar medallion
    body_parts.append(make_cyl("Torso", (0, 0, base_z + 1.18), 0.22, 0.32, 0.48, m_basalt, verts=18))
    body_parts.append(make_torus("Collar", (0, 0, base_z + 1.40), 0.27, 0.055, m_bronze))
    body_parts.append(make_uv_sphere("SolarCore", (0, 0.28, base_z + 1.20), (0.11, 0.06, 0.11), m_fire, seg=14, ring=10, subsurf=0))
    # Dramatic sculpted flame shoulder mantles
    for sx in (-1, 1):
        body_parts.append(make_box(f"ShoulderFin_{sx}", (sx * 0.42, 0, base_z + 1.40), (0.28, 0.22, 0.14), m_bronze, rot=(0, sx * math.radians(-28), 0), bevel=0.02))
        body_parts.append(make_box(f"Banner_{sx}", (sx * 0.30, 0.05, base_z + 0.72), (0.14, 0.03, 0.62), m_saffron, rot=(0, sx * math.radians(10), 0), bevel=0.008))

    body = join_objs(body_parts, "AY_Body")
    set_origin_to(body, (0, 0, 0))
    parent_keep(body, root)

    # Ornate horned golden mask + soaring multi-ring solar halo crown
    head_parts = [
        make_uv_sphere("Head", (0, 0.02, base_z + 1.66), (0.17, 0.18, 0.20), m_basalt, seg=18, ring=14),
        make_box("FaceMask", (0, 0.19, base_z + 1.64), (0.24, 0.07, 0.26), m_bronze, bevel=0.02),
        make_box("EyeL", (-0.07, 0.23, base_z + 1.69), (0.065, 0.03, 0.032), m_fire, bevel=0.004),
        make_box("EyeR", (0.07, 0.23, base_z + 1.69), (0.065, 0.03, 0.032), m_fire, bevel=0.004),
        make_cyl("CrownSpire", (0, 0.02, base_z + 1.98), 0.12, 0.02, 0.34, m_bronze, verts=12),
        # Radiant solar halo ring behind head
        make_torus("SolarHalo", (0, -0.14, base_z + 1.78), 0.44, 0.028, m_bronze, major_seg=32, minor_seg=10, rot=(math.radians(90), 0, 0)),
    ]
    for i in range(12):
        ang = i * (2.0 * math.pi / 12.0)
        rx = math.cos(ang) * 0.54
        rz = base_z + 1.78 + math.sin(ang) * 0.54
        head_parts.append(make_cyl(f"Ray_{i}", (rx, -0.14, rz), 0.035, 0.006, 0.18, m_fire if i % 2 == 0 else m_bronze,
                                   verts=6, rot=(0, math.pi * 0.5 - ang, 0)))
    head = join_objs(head_parts, "AY_Head")
    set_origin_to(head, (0, 0, base_z + 1.48))
    parent_keep(head, root)

    # Casting arms
    for sx, tag in [(-1, "L"), (1, "R")]:
        arm_parts = [
            make_cyl(f"Sleeve_{tag}", (sx * 0.44, 0.06, base_z + 1.18), 0.085, 0.11, 0.38, m_robe, verts=12, rot=(math.radians(20), sx * math.radians(-28), 0)),
            make_uv_sphere(f"Hand_{tag}", (sx * 0.56, 0.24, base_z + 1.12), (0.085, 0.095, 0.075), m_bronze, seg=12, ring=10, subsurf=0),
            make_uv_sphere(f"HandFlame_{tag}", (sx * 0.56, 0.30, base_z + 1.18), (0.07, 0.07, 0.09), m_fire, seg=10, ring=8, subsurf=0),
        ]
        arm = join_objs(arm_parts, f"AY_Arm{tag}")
        set_origin_to(arm, (sx * 0.34, 0, base_z + 1.34))
        parent_keep(arm, root)

    # 3 Orbiting sacrificial fire-braziers (jagged flickering flame clusters!)
    brazier_positions = [
        ("AY_Brazier1", (-0.82, 0.12, base_z + 1.45)),
        ("AY_Brazier2", (0.82, 0.12, base_z + 1.45)),
        ("AY_Brazier3", (0.0, -0.35, base_z + 2.40)),
    ]
    for bname, bpos in brazier_positions:
        bparts = [
            make_cyl(f"{bname}_Bowl", bpos, 0.09, 0.19, 0.15, m_bronze, verts=14),
            make_torus(f"{bname}_Rim", (bpos[0], bpos[1], bpos[2] + 0.07), 0.18, 0.024, m_basalt, major_seg=18, minor_seg=8),
            make_flame_cluster(f"{bname}_Flame", (bpos[0], bpos[1], bpos[2] + 0.08), m_fire, scale=1.05),
        ]
        bobj = join_objs(bparts, bname)
        set_origin_to(bobj, bpos)
        parent_keep(bobj, root)

    return root


# ==============================================================================
# 3. DANDAKA GOLEM — Towering 2.75m Ironwood Bark & Basalt Forest Colossus
# ==============================================================================
def build_dandaka_golem():
    root = create_parent("DandakaGolem")

    m_bark = make_mat("DG_IronwoodBark", (0.24, 0.16, 0.10), metallic=0.05, roughness=0.88)
    m_stone = make_mat("DG_BasaltStone", (0.28, 0.30, 0.28), metallic=0.12, roughness=0.76)
    m_moss = make_mat("DG_ForestMoss", (0.14, 0.34, 0.16), metallic=0.02, roughness=0.85)
    m_rune = make_mat("DG_EmeraldRune", (0.22, 1.0, 0.44), metallic=0.05, roughness=0.22, emission=(0.24, 1.0, 0.46), emission_strength=4.8)
    m_amber = make_mat("DG_AmberCore", (1.0, 0.72, 0.18), metallic=0.1, roughness=0.25, emission=(1.0, 0.72, 0.18), emission_strength=4.0)

    body_parts = []
    # Massive pillar legs with root-flared stone greaves
    for sx in (-1, 1):
        body_parts.append(make_cyl(f"Foot_{sx}", (sx * 0.38, 0.08, 0.18), 0.28, 0.22, 0.36, m_stone, verts=10))
        body_parts.append(make_cyl(f"Shin_{sx}", (sx * 0.36, 0.0, 0.62), 0.22, 0.26, 0.62, m_bark, verts=12))
        body_parts.append(make_box(f"MossKnee_{sx}", (sx * 0.36, 0.18, 0.86), (0.26, 0.18, 0.22), m_moss, bevel=0.04))
        body_parts.append(make_cyl(f"Thigh_{sx}", (sx * 0.34, -0.02, 1.12), 0.24, 0.28, 0.48, m_stone, verts=10))
    # Broad barrel pelvis & sculpted organic bark/basalt torso
    pelv = make_uv_sphere("Pelvis", (0, 0, 1.32), (0.52, 0.34, 0.24), m_bark, seg=16, ring=10, subsurf=0)
    add_noise_displace(pelv, 0.035, 1.4, seed=2.0)
    body_parts.append(pelv)
    torso = make_uv_sphere("TorsoCore", (0, 0.02, 1.88), (0.68, 0.46, 0.56), m_bark, seg=20, ring=14, subsurf=0)
    add_noise_displace(torso, 0.055, 1.6, seed=5.0)
    body_parts.append(torso)
    slabL = make_box("ChestSlabL", (-0.34, 0.34, 1.98), (0.44, 0.22, 0.50), m_stone, rot=(math.radians(8), 0, math.radians(-14)), bevel=0.06)
    add_noise_displace(slabL, 0.025, 2.0, seed=7.0)
    slabR = make_box("ChestSlabR", (0.34, 0.34, 1.98), (0.44, 0.22, 0.50), m_stone, rot=(math.radians(8), 0, math.radians(14)), bevel=0.06)
    add_noise_displace(slabR, 0.025, 2.0, seed=9.0)
    body_parts.extend([slabL, slabR])
    # Glowing emerald-amber heart core & layered back moss clusters
    body_parts.append(make_uv_sphere("HeartRune", (0, 0.38, 1.94), (0.19, 0.13, 0.23), m_rune, seg=14, ring=12, subsurf=0))
    body_parts.append(make_uv_sphere("HeartCenter", (0, 0.46, 1.94), (0.10, 0.06, 0.13), m_amber, seg=10, ring=8, subsurf=0))
    body_parts.append(make_moss_cluster("BackMoss", (0, -0.34, 2.12), (0.60, 0.28, 0.36), m_moss, seed=11))
    # Jagged boulder pauldrons with organic rock facets & moss tufts
    for sx in (-1, 1):
        sh = make_uv_sphere(f"BoulderShoulder_{sx}", (sx * 0.78, 0.0, 2.24), (0.34, 0.32, 0.28), m_stone, seg=16, ring=10, subsurf=0)
        add_noise_displace(sh, 0.042, 2.1, seed=14 + sx * 5)
        body_parts.append(sh)
        body_parts.append(make_cyl(f"ShoulderSpike_{sx}", (sx * 0.94, -0.04, 2.52), 0.11, 0.015, 0.42, m_stone, verts=6, rot=(0, sx * math.radians(24), 0)))
        body_parts.append(make_box(f"ShoulderRune_{sx}", (sx * 0.80, 0.28, 2.24), (0.13, 0.05, 0.22), m_rune, rot=(0, sx * math.radians(15), 0), bevel=0.015))
        body_parts.append(make_moss_cluster(f"ShoulderMoss_{sx}", (sx * 0.76, -0.04, 2.48), (0.30, 0.28, 0.14), m_moss, seed=21 + sx * 3))

    body = join_objs(body_parts, "DG_Body")
    set_origin_to(body, (0, 0, 0))
    parent_keep(body, root)

    # Carved ancient mask head with branching root-antler crown
    head_parts = [
        make_box("HeadBlock", (0, 0.08, 2.52), (0.48, 0.44, 0.46), m_stone, bevel=0.06),
        make_box("Brow", (0, 0.28, 2.62), (0.46, 0.12, 0.12), m_bark, bevel=0.03),
        make_box("EyeL", (-0.11, 0.31, 2.54), (0.09, 0.04, 0.05), m_amber, bevel=0.008),
        make_box("EyeR", (0.11, 0.31, 2.54), (0.09, 0.04, 0.05), m_amber, bevel=0.008),
        make_box("JawRune", (0, 0.30, 2.38), (0.18, 0.05, 0.06), m_rune, bevel=0.01),
    ]
    for sx in (-1, 1):
        apts = [
            (sx * 0.18, 0.02, 2.70),
            (sx * 0.38, -0.08, 2.94),
            (sx * 0.56, -0.16, 3.16),
            (sx * 0.44, -0.22, 3.36),
        ]
        head_parts.append(make_curved_tube(f"Antler_{sx}", apts, [0.08, 0.065, 0.042, 0.018], m_bark, sides=7))
        bpts = [(sx * 0.38, -0.08, 2.94), (sx * 0.62, 0.04, 3.04)]
        head_parts.append(make_curved_tube(f"AntlerTine_{sx}", bpts, [0.045, 0.015], m_bark, sides=6))
    head = join_objs(head_parts, "DG_Head")
    set_origin_to(head, (0, 0.02, 2.32))
    parent_keep(head, root)

    # Massive articulated boulder arms (+ monolith stone maul in right hand!)
    for sx, tag in [(-1, "L"), (1, "R")]:
        arm_parts = [
            make_cyl(f"UpperArm_{tag}", (sx * 0.88, 0.02, 1.88), 0.20, 0.24, 0.66, m_bark, verts=10, rot=(0, sx * math.radians(-12), 0)),
            make_box(f"Forearm_{tag}", (sx * 0.96, 0.14, 1.38), (0.40, 0.40, 0.62), m_stone, rot=(math.radians(18), 0, 0), bevel=0.06),
            make_box(f"Fist_{tag}", (sx * 0.96, 0.24, 1.00), (0.44, 0.42, 0.38), m_stone, bevel=0.06),
            make_box(f"KnuckleRune_{tag}", (sx * 0.96, 0.45, 1.02), (0.28, 0.05, 0.08), m_rune, bevel=0.01),
        ]
        if sx > 0:
            # Colossal fossilized basalt monolith maul gripped in right fist
            shaft = make_cyl("Maul_Shaft", (1.02, 0.40, 1.06), 0.075, 0.068, 1.65, m_bark, verts=10, rot=(math.radians(68), 0, math.radians(-8)))
            head_maul = make_box("Maul_Head", (1.10, 1.12, 1.34), (0.58, 0.62, 0.72), m_stone, rot=(math.radians(22), 0, math.radians(-8)), bevel=0.08)
            maul_rune = make_box("Maul_Rune", (1.10, 1.42, 1.44), (0.34, 0.06, 0.36), m_rune, rot=(math.radians(22), 0, math.radians(-8)), bevel=0.02)
            arm_parts.extend([shaft, head_maul, maul_rune])
        arm = join_objs(arm_parts, f"DG_Arm{tag}")
        set_origin_to(arm, (sx * 0.76, 0, 2.18))
        parent_keep(arm, root)

    return root


def export_fbx(root, filename):
    bpy.ops.object.select_all(action="DESELECT")
    root.select_set(True)
    for ch in root.children_recursive:
        ch.select_set(True)
    out_path = os.path.join(OUT_DIR, filename)
    bpy.ops.export_scene.fbx(
        filepath=out_path,
        use_selection=True,
        axis_forward="-Z",
        axis_up="Y",
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        bake_space_transform=False,
        object_types={"EMPTY", "MESH"},
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
    )
    print(f"Exported {out_path}")


def render_preview(roots):
    os.makedirs(os.path.dirname(PREVIEW_PATH), exist_ok=True)
    # Place side by side for clean contact sheet inspection
    offsets = [-3.0, 0.0, 3.2]
    for r, ox in zip(roots, offsets):
        r.location.x = ox

    # Ground plane
    bpy.ops.mesh.primitive_plane_add(size=18, location=(0, 0, 0))
    ground = bpy.context.active_object
    assign_mat(ground, make_mat("PreviewGround", (0.14, 0.16, 0.14), roughness=0.9))

    # Three-point warm-cool studio lighting
    for name, loc, energy, col in [
        ("Key", (-4, -6, 6), 420, (1.0, 0.90, 0.76)),
        ("Fill", (5, -4, 4), 220, (0.65, 0.80, 1.0)),
        ("Rim", (0, 5, 5), 320, (1.0, 0.84, 0.62)),
    ]:
        ld = bpy.data.lights.new(name, type="AREA")
        ld.energy = energy
        ld.size = 4.0
        ld.color = col
        lo = bpy.data.objects.new(name, ld)
        bpy.context.collection.objects.link(lo)
        lo.location = loc
        direction = Vector((0, 0, 1.4)) - lo.location
        lo.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()

    # Camera framing all 3 enemies from the FRONT (+Y side where faces/weapons point!)
    cd = bpy.data.cameras.new("PreviewCam")
    cd.lens = 38
    cam = bpy.data.objects.new("PreviewCam", cd)
    bpy.context.collection.objects.link(cam)
    cam.location = (0.1, 9.6, 2.35)
    direction = Vector((0.1, 0, 1.48)) - cam.location
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    # Flip key light to front (+Y) so faces & runes pop brilliantly!
    if "Key" in bpy.data.objects:
        bpy.data.objects["Key"].location = (-4, 6.5, 5.5)
        bpy.data.objects["Key"].rotation_euler = (Vector((0, 0, 1.5)) - bpy.data.objects["Key"].location).to_track_quat("-Z", "Y").to_euler()
    if "Fill" in bpy.data.objects:
        bpy.data.objects["Fill"].location = (5, 5.0, 3.8)
        bpy.data.objects["Fill"].rotation_euler = (Vector((0, 0, 1.5)) - bpy.data.objects["Fill"].location).to_track_quat("-Z", "Y").to_euler()
    scene = bpy.context.scene
    scene.camera = cam
    scene.world = bpy.data.worlds.new("World")
    scene.world.use_nodes = True
    bg = scene.world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.04, 0.05, 0.07, 1.0)
        bg.inputs["Strength"].default_value = 0.8

    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 1440
    scene.render.resolution_y = 640
    scene.render.filepath = PREVIEW_PATH
    bpy.ops.render.render(write_still=True)
    print(f"Rendered preview to {PREVIEW_PATH}")


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    clear_scene()
    kp = build_khadga_phantom()
    export_fbx(kp, "KhadgaPhantom.fbx")

    clear_scene()
    ay = build_agni_yaksha()
    export_fbx(ay, "AgniYaksha.fbx")

    clear_scene()
    dg = build_dandaka_golem()
    export_fbx(dg, "DandakaGolem.fbx")

    # Rebuild all 3 together purely for visual preview turnaround
    clear_scene()
    roots = [build_khadga_phantom(), build_agni_yaksha(), build_dandaka_golem()]
    render_preview(roots)


if __name__ == "__main__":
    main()
