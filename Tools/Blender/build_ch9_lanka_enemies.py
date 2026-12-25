#!/usr/bin/env python3
"""
Builds three brand-new Chapter 9 (Lanka Shore Ambush) Rakshasa 3D models in Blender 5.3.0,
distinct from standard Rakshasas and Chapter 5's Dandaka forest guardians:

  1. LankaSentinel  - Agile crimson-gold lacquered coastal guard with gilded Trident (Trishula)
  2. SagaraMayavi   - Floating indigo-bronze storm-fire warlock with horned coral crown & conch orb
  3. SamudraAsura   - Towering 2.75m obsidian sea-giant with barnacled bronze armor & anchor-club

Exports FBXs to Assets/Art/Characters/Ch9Enemies/ + studio front preview render.
Run:
  /Applications/Blender.app/Contents/MacOS/Blender --background --python Tools/Blender/build_ch9_lanka_enemies.py
"""

import math
import os
import bpy
import bmesh
from mathutils import Vector

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT_DIR = os.path.join(ROOT, "Assets", "Art", "Characters", "Ch9Enemies")
PREVIEW_PATH = "/Users/adarsh/.gemini/antigravity/brain/6dfa6439-e244-482b-b187-955393e923aa/scratch/ch9_enemies_preview.png"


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
    return mat


def assign_mat(obj, mat):
    if obj.data.materials:
        obj.data.materials[0] = mat
    else:
        obj.data.materials.append(mat)


def add_smooth(obj):
    if obj.type == "MESH":
        for p in obj.data.polygons:
            p.use_smooth = True


def add_bevel(obj, width=0.015, segments=2):
    mod = obj.modifiers.new("Bevel", "BEVEL")
    mod.width = width
    mod.segments = segments
    mod.limit_method = "ANGLE"
    mod.angle_limit = math.radians(32)


def add_noise_displace(obj, strength=0.03, scale=1.2, seed=1):
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    for v in bm.verts:
        p = v.co
        n = (
            math.sin(p.x * 7.1 * scale + seed) * math.cos(p.y * 6.3 * scale + seed * 1.4)
            + 0.5 * math.sin(p.z * 11.3 * scale - p.x * 4.8 + seed * 2.1)
        )
        if v.normal.length > 1e-4:
            v.co += v.normal * (n * strength)
    bm.normal_update()
    bm.to_mesh(obj.data)
    bm.free()


def create_parent(name):
    e = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(e)
    return e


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


def make_sphere(name, loc, scale, mat, seg=18, ring=12, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=ring, radius=1.0, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign_mat(o, mat)
    add_smooth(o)
    return o


def make_box(name, loc, scale, mat, rot=(0, 0, 0), bevel=0.018):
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


def make_cyl(name, loc, r1, r2, depth, mat, verts=16, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2, depth=depth, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    assign_mat(o, mat)
    add_smooth(o)
    return o


def make_torus(name, loc, maj, minr, mat, seg=28, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_torus_add(major_radius=maj, minor_radius=minr, major_segments=seg, minor_segments=10, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    assign_mat(o, mat)
    add_smooth(o)
    return o


def make_curved_tube(name, points, radii, mat, sides=8):
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    rings = []
    for i, p_raw in enumerate(points):
        p = Vector(p_raw)
        if i == 0:
            tan = (Vector(points[1]) - p).normalized()
        elif i == len(points) - 1:
            tan = (p - Vector(points[-2])).normalized()
        else:
            tan = (Vector(points[i + 1]) - Vector(points[i - 1])).normalized()
        ref = Vector((0, 1, 0)) if abs(tan.y) < 0.9 else Vector((1, 0, 0))
        side = tan.cross(ref).normalized()
        up = side.cross(tan).normalized()
        r = radii[i]
        rings.append([bm.verts.new(p + (side * math.cos(2 * math.pi * s / sides) + up * math.sin(2 * math.pi * s / sides)) * r) for s in range(sides)])
    for i in range(len(rings) - 1):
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


def make_pennant(name, top_pt, w_top, w_bot, depth, mat):
    bm = bmesh.new()
    x0, y0, z0 = top_pt
    zm = z0 - depth * 0.65
    zt = z0 - depth
    v1 = bm.verts.new((x0 - w_top * 0.5, y0, z0))
    v2 = bm.verts.new((x0 + w_top * 0.5, y0, z0))
    v3 = bm.verts.new((x0 - w_bot * 0.55, y0 - depth * 0.14, zm))
    v4 = bm.verts.new((x0 + w_bot * 0.55, y0 - depth * 0.14, zm))
    v5 = bm.verts.new((x0, y0 - depth * 0.24, zt))
    bm.faces.new((v1, v2, v4, v3))
    bm.faces.new((v3, v4, v5))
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


# ==============================================================================
# 1. LANKA SENTINEL — Crimson-Gold Coastal Guard with Gilded Trident (Trishula)
# ==============================================================================
def build_lanka_sentinel():
    root = create_parent("LankaSentinel")
    m_lacquer = make_mat("LS_CrimsonLacquer", (0.56, 0.09, 0.08), metallic=0.42, roughness=0.34)
    m_gold = make_mat("LS_LankaGold", (0.88, 0.64, 0.20), metallic=0.90, roughness=0.25)
    m_dark = make_mat("LS_IronBronze", (0.16, 0.12, 0.13), metallic=0.65, roughness=0.40)
    m_glow = make_mat("LS_EmberCore", (1.0, 0.34, 0.08), metallic=0.05, roughness=0.20, emission=(1.0, 0.34, 0.08), emission_strength=4.5)

    body_parts = []
    for sx in (-1, 1):
        body_parts.append(make_cyl(f"Foot_{sx}", (sx * 0.20, 0.05, 0.07), 0.10, 0.08, 0.15, m_dark, verts=12, rot=(math.radians(82), 0, 0)))
        body_parts.append(make_cyl(f"Shin_{sx}", (sx * 0.20, -0.01, 0.36), 0.08, 0.11, 0.50, m_lacquer, verts=14))
        body_parts.append(make_sphere(f"Knee_{sx}", (sx * 0.20, 0.07, 0.58), (0.095, 0.095, 0.095), m_gold, seg=12, ring=8))
        body_parts.append(make_cyl(f"Thigh_{sx}", (sx * 0.19, 0.0, 0.80), 0.11, 0.13, 0.44, m_dark, verts=14))
    body_parts.append(make_box("Pelvis", (0, 0, 1.00), (0.44, 0.28, 0.22), m_lacquer, bevel=0.04))
    body_parts.append(make_torus("Belt", (0, 0, 1.06), 0.22, 0.045, m_gold))
    body_parts.append(make_pennant("TassetF", (0, 0.17, 1.02), 0.24, 0.26, 0.44, m_lacquer))
    body_parts.append(make_cyl("Torso", (0, 0, 1.36), 0.20, 0.31, 0.58, m_lacquer, verts=16))
    body_parts.append(make_box("ChestPlate", (0, 0.20, 1.44), (0.42, 0.14, 0.34), m_gold, bevel=0.03))
    body_parts.append(make_box("ChestGem", (0, 0.27, 1.44), (0.09, 0.05, 0.12), m_glow, rot=(0, math.radians(45), 0), bevel=0.01))
    for sx in (-1, 1):
        body_parts.append(make_sphere(f"Pauldron_{sx}", (sx * 0.38, 0, 1.56), (0.21, 0.18, 0.15), m_gold, seg=14, ring=10))
        body_parts.append(make_cyl(f"PFin_{sx}", (sx * 0.48, -0.02, 1.72), 0.06, 0.01, 0.26, m_lacquer, verts=6, rot=(0, sx * math.radians(32), 0)))
    body = join_objs(body_parts, "LS_Body")
    set_origin_to(body, (0, 0, 0))
    body.parent = root

    # War helmet with sweeping dorsal crest & glowing eyes
    head_parts = [
        make_sphere("Head", (0, 0.02, 1.82), (0.16, 0.18, 0.19), m_dark, seg=16, ring=12),
        make_box("Visor", (0, 0.18, 1.80), (0.24, 0.07, 0.22), m_gold, bevel=0.02),
        make_box("EyeL", (-0.065, 0.22, 1.83), (0.06, 0.03, 0.028), m_glow, bevel=0.004),
        make_box("EyeR", (0.065, 0.22, 1.83), (0.06, 0.03, 0.028), m_glow, bevel=0.004),
        make_cyl("HelmSpire", (0, 0.0, 2.12), 0.11, 0.015, 0.36, m_gold, verts=10),
        make_pennant("HelmPlume", (0, -0.14, 2.16), 0.08, 0.14, 0.48, m_glow),
    ]
    head = join_objs(head_parts, "LS_Head")
    set_origin_to(head, (0, 0, 1.66))
    head.parent = root

    # Left arm (shield brace) + Right arm (gilded Trishula Trident!)
    arm_l = join_objs([
        make_cyl("UpperL", (-0.42, 0.02, 1.34), 0.075, 0.09, 0.38, m_dark, verts=12, rot=(0, math.radians(16), 0)),
        make_cyl("BracerL", (-0.48, 0.16, 1.12), 0.07, 0.085, 0.34, m_gold, verts=12, rot=(math.radians(40), 0, 0)),
        make_sphere("HandL", (-0.48, 0.30, 1.02), (0.07, 0.07, 0.07), m_dark, seg=10, ring=8),
        make_box("Buckler", (-0.60, 0.32, 1.12), (0.08, 0.38, 0.48), m_gold, bevel=0.02),
    ], "LS_ArmL")
    set_origin_to(arm_l, (-0.36, 0, 1.50))
    arm_l.parent = root

    trident_parts = [
        make_cyl("Shaft", (0.52, 0.36, 1.24), 0.032, 0.028, 2.25, m_dark, verts=10, rot=(math.radians(78), 0, 0)),
        make_box("Crossbar", (0.52, 1.32, 1.44), (0.34, 0.07, 0.08), m_gold, bevel=0.01),
        make_cyl("ProngC", (0.52, 1.62, 1.50), 0.042, 0.008, 0.56, m_glow, verts=6, rot=(math.radians(-78), 0, 0)),
        make_cyl("ProngL", (0.36, 1.56, 1.49), 0.030, 0.006, 0.44, m_gold, verts=6, rot=(math.radians(-78), 0, math.radians(12))),
        make_cyl("ProngR", (0.68, 1.56, 1.49), 0.030, 0.006, 0.44, m_gold, verts=6, rot=(math.radians(-78), 0, math.radians(-12))),
    ]
    arm_r = join_objs([
        make_cyl("UpperR", (0.42, 0.02, 1.34), 0.075, 0.09, 0.38, m_dark, verts=12, rot=(0, math.radians(-16), 0)),
        make_cyl("BracerR", (0.50, 0.18, 1.14), 0.07, 0.085, 0.34, m_gold, verts=12, rot=(math.radians(48), 0, 0)),
        make_sphere("HandR", (0.52, 0.34, 1.06), (0.075, 0.075, 0.075), m_gold, seg=10, ring=8),
    ] + trident_parts, "LS_ArmR")
    set_origin_to(arm_r, (0.36, 0, 1.50))
    arm_r.parent = root
    return root


# ==============================================================================
# 2. SAGARA MAYAVI — Floating Indigo-Bronze Storm-Fire Warlock
# ==============================================================================
def build_sagara_mayavi():
    root = create_parent("SagaraMayavi")
    m_robe = make_mat("SM_AbyssIndigo", (0.14, 0.10, 0.32), metallic=0.14, roughness=0.68)
    m_bronze = make_mat("SM_SeaBronze", (0.68, 0.48, 0.24), metallic=0.86, roughness=0.30)
    m_coral = make_mat("SM_CoralBone", (0.46, 0.34, 0.42), metallic=0.22, roughness=0.52)
    m_storm = make_mat("SM_VioletStorm", (0.76, 0.28, 1.0), metallic=0.05, roughness=0.18, emission=(0.76, 0.28, 1.0), emission_strength=4.8)

    bz = 0.58
    body_parts = [
        make_cyl("Tail", (0, 0, bz + 0.22), 0.05, 0.28, 0.56, m_robe, verts=16),
        make_cyl("Skirt", (0, 0, bz + 0.64), 0.26, 0.36, 0.44, m_robe, verts=18),
        make_torus("Waist", (0, 0, bz + 0.86), 0.28, 0.048, m_bronze),
        make_cyl("Chest", (0, 0, bz + 1.18), 0.24, 0.34, 0.52, m_coral, verts=16),
        make_torus("Collar", (0, 0, bz + 1.44), 0.30, 0.052, m_bronze),
        make_sphere("ChestOrb", (0, 0.30, bz + 1.18), (0.12, 0.08, 0.12), m_storm, seg=12, ring=10),
        make_pennant("CapeL", (-0.28, -0.18, bz + 1.42), 0.20, 0.24, 1.25, m_robe),
        make_pennant("CapeR", (0.28, -0.18, bz + 1.42), 0.20, 0.24, 1.25, m_robe),
    ]
    body = join_objs(body_parts, "SM_Body")
    set_origin_to(body, (0, 0, 0))
    body.parent = root

    # Horned coral crown & glowing storm eyes
    head_parts = [
        make_sphere("Skull", (0, 0.02, bz + 1.72), (0.16, 0.18, 0.20), m_coral, seg=16, ring=12),
        make_box("Mask", (0, 0.18, bz + 1.70), (0.22, 0.07, 0.24), m_bronze, bevel=0.02),
        make_box("EyeL", (-0.065, 0.22, bz + 1.74), (0.06, 0.03, 0.028), m_storm, bevel=0.004),
        make_box("EyeR", (0.065, 0.22, bz + 1.74), (0.06, 0.03, 0.028), m_storm, bevel=0.004),
    ]
    for sx in (-1, 1):
        pts = [(sx * 0.12, 0.0, bz + 1.86), (sx * 0.28, -0.04, bz + 2.12), (sx * 0.18, -0.08, bz + 2.38)]
        head_parts.append(make_curved_tube(f"CoralHorn_{sx}", pts, [0.055, 0.04, 0.015], m_bronze, sides=7))
    head = join_objs(head_parts, "SM_Head")
    set_origin_to(head, (0, 0, bz + 1.54))
    head.parent = root

    for sx, tag in [(-1, "L"), (1, "R")]:
        arm = join_objs([
            make_cyl(f"Sleeve_{tag}", (sx * 0.44, 0.06, bz + 1.22), 0.08, 0.11, 0.40, m_robe, verts=12, rot=(math.radians(24), sx * math.radians(-28), 0)),
            make_sphere(f"Hand_{tag}", (sx * 0.56, 0.28, bz + 1.18), (0.075, 0.085, 0.075), m_bronze, seg=10, ring=8),
        ], f"SM_Arm{tag}")
        set_origin_to(arm, (sx * 0.34, 0, bz + 1.38))
        arm.parent = root

    # Orbiting dark-violet storm conch orbs (2 satellites)
    for idx, pos in enumerate([(-0.86, 0.14, bz + 1.48), (0.86, 0.14, bz + 1.48)]):
        orb = join_objs([
            make_torus(f"OrbRing_{idx}", pos, 0.22, 0.025, m_bronze, seg=20, rot=(math.radians(90), 0, 0)),
            make_sphere(f"OrbCore_{idx}", pos, (0.13, 0.13, 0.13), m_storm, seg=14, ring=10),
        ], f"SM_Brazier{idx + 1}")
        set_origin_to(orb, pos)
        orb.parent = root
    return root


# ==============================================================================
# 3. SAMUDRA ASURA — Towering 2.75m Sea-Giant Gate Champion with Anchor-Club
# ==============================================================================
def build_samudra_asura():
    root = create_parent("SamudraAsura")
    m_obsidian = make_mat("SA_SeaObsidian", (0.10, 0.12, 0.16), metallic=0.52, roughness=0.42)
    m_bronze = make_mat("SA_BarnacleBronze", (0.64, 0.44, 0.20), metallic=0.84, roughness=0.36)
    m_crimson = make_mat("SA_FurnaceRed", (1.0, 0.24, 0.10), metallic=0.08, roughness=0.22, emission=(1.0, 0.22, 0.10), emission_strength=4.8)
    m_steel = make_mat("SA_AnchorIron", (0.26, 0.29, 0.33), metallic=0.88, roughness=0.32)

    body_parts = []
    for sx in (-1, 1):
        body_parts.append(make_cyl(f"Foot_{sx}", (sx * 0.40, 0.08, 0.18), 0.29, 0.22, 0.36, m_bronze, verts=10))
        body_parts.append(make_cyl(f"Shin_{sx}", (sx * 0.38, 0.0, 0.64), 0.22, 0.26, 0.64, m_obsidian, verts=12))
        body_parts.append(make_sphere(f"Knee_{sx}", (sx * 0.38, 0.22, 0.90), (0.18, 0.16, 0.16), m_bronze, seg=12, ring=8))
        body_parts.append(make_cyl(f"Thigh_{sx}", (sx * 0.36, -0.02, 1.16), 0.24, 0.28, 0.48, m_obsidian, verts=12))

    pelv = make_sphere("Pelvis", (0, 0, 1.38), (0.56, 0.36, 0.26), m_bronze, seg=14, ring=10)
    torso = make_sphere("Torso", (0, 0.02, 1.94), (0.72, 0.48, 0.58), m_obsidian, seg=18, ring=14)
    add_noise_displace(torso, 0.04, 1.5, seed=3.0)
    body_parts.extend([
        pelv, torso,
        make_torus("FurnaceRing", (0, 0.40, 1.96), 0.25, 0.055, m_bronze, seg=24, rot=(math.radians(90), 0, 0)),
        make_sphere("FurnaceCore", (0, 0.42, 1.96), (0.20, 0.12, 0.20), m_crimson, seg=14, ring=10),
        make_pennant("WarCape", (0, -0.44, 2.34), 0.96, 1.10, 1.65, make_mat("SA_Cape", (0.36, 0.06, 0.08), roughness=0.80)),
    ])
    for sx in (-1, 1):
        sh = make_sphere(f"Pauldron_{sx}", (sx * 0.80, 0, 2.26), (0.36, 0.34, 0.28), m_bronze, seg=16, ring=10)
        add_noise_displace(sh, 0.032, 2.0, seed=12 + sx * 4)
        body_parts.extend([
            sh,
            make_cyl(f"Spike_{sx}", (sx * 0.96, -0.02, 2.58), 0.12, 0.015, 0.46, m_steel, verts=6, rot=(0, sx * math.radians(28), 0)),
            make_box(f"ShoulderGlow_{sx}", (sx * 0.82, 0.30, 2.26), (0.14, 0.06, 0.22), m_crimson, bevel=0.015),
        ])
    body = join_objs(body_parts, "SA_Body")
    set_origin_to(body, (0, 0, 0))
    body.parent = root

    # Horned iron sea-king mask
    head_parts = [
        make_box("Helm", (0, 0.08, 2.56), (0.48, 0.44, 0.46), m_obsidian, bevel=0.06),
        make_box("CrestBand", (0, 0.29, 2.66), (0.46, 0.10, 0.14), m_bronze, bevel=0.03),
        make_box("EyeL", (-0.11, 0.31, 2.56), (0.09, 0.04, 0.048), m_crimson, bevel=0.008),
        make_box("EyeR", (0.11, 0.31, 2.56), (0.09, 0.04, 0.048), m_crimson, bevel=0.008),
        make_cyl("CrownCenter", (0, 0.04, 2.94), 0.16, 0.02, 0.42, m_bronze, verts=8),
    ]
    for sx in (-1, 1):
        pts = [(sx * 0.22, 0.04, 2.72), (sx * 0.48, 0.10, 2.92), (sx * 0.54, 0.26, 3.16)]
        head_parts.append(make_curved_tube(f"BullHorn_{sx}", pts, [0.085, 0.06, 0.018], m_bronze, sides=8))
    head = join_objs(head_parts, "SA_Head")
    set_origin_to(head, (0, 0.02, 2.34))
    head.parent = root

    # Arms + colossal spiked anchor-club in right hand
    arm_l = join_objs([
        make_cyl("UpL", (-0.90, 0.02, 1.90), 0.21, 0.25, 0.66, m_obsidian, verts=12, rot=(0, math.radians(12), 0)),
        make_box("ForeL", (-0.98, 0.16, 1.40), (0.40, 0.40, 0.62), m_bronze, rot=(math.radians(18), 0, 0), bevel=0.06),
        make_box("FistL", (-0.98, 0.26, 1.02), (0.44, 0.42, 0.38), m_obsidian, bevel=0.06),
    ], "SA_ArmL")
    set_origin_to(arm_l, (-0.78, 0, 2.20))
    arm_l.parent = root

    anchor_parts = [
        make_cyl("AnchorShaft", (1.06, 0.46, 1.12), 0.08, 0.072, 1.85, m_steel, verts=10, rot=(math.radians(72), 0, 0)),
        make_box("AnchorHead", (1.06, 1.30, 1.38), (0.64, 0.56, 0.68), m_bronze, rot=(math.radians(18), 0, 0), bevel=0.07),
        make_cyl("FlukeL", (0.72, 1.24, 1.36), 0.14, 0.02, 0.62, m_steel, verts=6, rot=(0, math.radians(-68), 0)),
        make_cyl("FlukeR", (1.40, 1.24, 1.36), 0.14, 0.02, 0.62, m_steel, verts=6, rot=(0, math.radians(68), 0)),
        make_sphere("AnchorGlow", (1.06, 1.54, 1.46), (0.16, 0.10, 0.20), m_crimson, seg=12, ring=8),
    ]
    arm_r = join_objs([
        make_cyl("UpR", (0.90, 0.02, 1.90), 0.21, 0.25, 0.66, m_obsidian, verts=12, rot=(0, math.radians(-12), 0)),
        make_box("ForeR", (0.98, 0.16, 1.40), (0.40, 0.40, 0.62), m_bronze, rot=(math.radians(18), 0, 0), bevel=0.06),
        make_box("FistR", (0.98, 0.26, 1.02), (0.44, 0.42, 0.38), m_obsidian, bevel=0.06),
    ] + anchor_parts, "SA_ArmR")
    set_origin_to(arm_r, (0.78, 0, 2.20))
    arm_r.parent = root
    return root


def export_fbx(root, filename):
    bpy.ops.object.select_all(action="DESELECT")
    root.select_set(True)
    for ch in root.children_recursive:
        ch.select_set(True)
    out = os.path.join(OUT_DIR, filename)
    bpy.ops.export_scene.fbx(
        filepath=out, use_selection=True,
        axis_forward="-Z", axis_up="Y",
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        bake_space_transform=False, object_types={"EMPTY", "MESH"},
        mesh_smooth_type="FACE", add_leaf_bones=False,
    )
    print(f"Exported {out}")


def render_preview(roots):
    os.makedirs(os.path.dirname(PREVIEW_PATH), exist_ok=True)
    for r, ox in zip(roots, [-3.0, 0.0, 3.2]):
        r.location.x = ox
    bpy.ops.mesh.primitive_plane_add(size=18, location=(0, 0, 0))
    assign_mat(bpy.context.active_object, make_mat("Ground", (0.12, 0.14, 0.17), roughness=0.9))
    for name, loc, energy, col in [
        ("Key", (-4, 6.5, 5.5), 440, (1.0, 0.90, 0.78)),
        ("Fill", (5, 5.0, 3.8), 240, (0.68, 0.80, 1.0)),
        ("Rim", (0, -5, 5), 320, (1.0, 0.80, 0.56)),
    ]:
        ld = bpy.data.lights.new(name, type="AREA")
        ld.energy = energy; ld.size = 4.0; ld.color = col
        lo = bpy.data.objects.new(name, ld)
        bpy.context.collection.objects.link(lo)
        lo.location = loc
        lo.rotation_euler = (Vector((0, 0, 1.5)) - lo.location).to_track_quat("-Z", "Y").to_euler()
    cd = bpy.data.cameras.new("Cam")
    cd.lens = 38
    cam = bpy.data.objects.new("Cam", cd)
    bpy.context.collection.objects.link(cam)
    cam.location = (0.1, 9.8, 2.35)
    cam.rotation_euler = (Vector((0.1, 0, 1.48)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene = bpy.context.scene
    scene.camera = cam
    scene.world = bpy.data.worlds.new("World")
    scene.world.use_nodes = True
    bg = scene.world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.04, 0.05, 0.08, 1.0)
        bg.inputs["Strength"].default_value = 0.85
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 1440
    scene.render.resolution_y = 640
    scene.render.filepath = PREVIEW_PATH
    bpy.ops.render.render(write_still=True)


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    clear_scene(); export_fbx(build_lanka_sentinel(), "LankaSentinel.fbx")
    clear_scene(); export_fbx(build_sagara_mayavi(), "SagaraMayavi.fbx")
    clear_scene(); export_fbx(build_samudra_asura(), "SamudraAsura.fbx")
    clear_scene(); render_preview([build_lanka_sentinel(), build_sagara_mayavi(), build_samudra_asura()])


if __name__ == "__main__":
    main()
