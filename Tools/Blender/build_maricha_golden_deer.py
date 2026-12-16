"""Build Maricha's golden deer as an editable Blender model and optimized Unity FBX."""
import bpy
import math
import os
from mathutils import Matrix, Vector

OUT = "/Users/adarsh/Ramayana_FE/Assets/Art/Chapter6"
COL_NAME = "Maricha_GoldenDeer_HighPoly"


def material(name, color, metallic=0.0, roughness=0.38, emission=None, strength=0.0, grain=False):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1.0)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    shader = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
    shader.inputs["Base Color"].default_value = (*color, 1.0)
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Roughness"].default_value = roughness
    if emission:
        inp = shader.inputs.get("Emission Color") or shader.inputs.get("Emission")
        if inp:
            inp.default_value = (*emission, 1.0)
        energy = shader.inputs.get("Emission Strength")
        if energy:
            energy.default_value = strength
    if grain:
        noise = nodes.new("ShaderNodeTexNoise")
        noise.inputs["Scale"].default_value = 58.0
        noise.inputs["Detail"].default_value = 2.0
        bump = nodes.new("ShaderNodeBump")
        bump.inputs["Strength"].default_value = 0.1
        bump.inputs["Distance"].default_value = 0.018
        links.new(noise.outputs["Fac"], bump.inputs["Height"])
        links.new(bump.outputs["Normal"], shader.inputs["Normal"])
    return mat


def mesh_object(name, vertices, faces, mat, parent, collection, smooth=True):
    mesh = bpy.data.meshes.new(name + " | geometry")
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    obj.parent = parent
    obj.matrix_parent_inverse = Matrix.Identity(4)
    if mat:
        mesh.materials.append(mat)
    if smooth:
        for poly in mesh.polygons:
            poly.use_smooth = True
    return obj


def empty(name, parent, location, collection, display="PLAIN_AXES"):
    obj = bpy.data.objects.new(name, None)
    collection.objects.link(obj)
    obj.empty_display_type = display
    obj.empty_display_size = 0.12
    obj.parent = parent
    obj.matrix_parent_inverse = Matrix.Identity(4)
    obj.location = location
    return obj


def ellipsoid(name, center, radii, mat, parent, collection, rings=28, segments=40):
    verts, faces = [], []
    for row in range(rings + 1):
        lat = -math.pi * 0.5 + math.pi * row / rings
        for col in range(segments):
            lon = math.tau * col / segments
            x = radii[0] * math.cos(lat) * math.cos(lon)
            y = radii[1] * math.cos(lat) * math.sin(lon)
            z = radii[2] * math.sin(lat)
            verts.append((center[0] + x, center[1] + y, center[2] + z))
    for row in range(rings):
        for col in range(segments):
            a = row * segments + col
            b = row * segments + (col + 1) % segments
            faces.append((a, b, b + segments, a + segments))
    faces.extend([tuple(range(segments - 1, -1, -1)), tuple(rings * segments + col for col in range(segments))])
    return mesh_object(name, verts, faces, mat, parent, collection)


def tube(name, points, radii, mat, parent, collection, sides=12):
    pts = [Vector(p) for p in points]
    verts, faces = [], []
    for i, point in enumerate(pts):
        tangent = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        ref = Vector((1, 0, 0)) if abs(tangent.x) < 0.88 else Vector((0, 1, 0))
        side = tangent.cross(ref).normalized()
        up = tangent.cross(side).normalized()
        radius = radii[i] if isinstance(radii, (tuple, list)) else radii
        for ring in range(sides):
            a = math.tau * ring / sides
            p = point + radius * (side * math.cos(a) + up * math.sin(a))
            verts.append(tuple(p))
    for i in range(len(pts) - 1):
        for ring in range(sides):
            a = i * sides + ring
            b = i * sides + (ring + 1) % sides
            faces.append((a, b, b + sides, a + sides))
    faces.append(tuple(range(sides - 1, -1, -1)))
    last = (len(pts) - 1) * sides
    faces.append(tuple(last + ring for ring in range(sides)))
    return mesh_object(name, verts, faces, mat, parent, collection)


SECTIONS = [
    (-0.78, 0.05, 1.30, 0.06), (-0.70, 0.28, 1.30, 0.35),
    (-0.56, 0.35, 1.30, 0.43), (-0.34, 0.38, 1.31, 0.46),
    (-0.08, 0.35, 1.31, 0.43), (0.18, 0.34, 1.32, 0.44),
    (0.42, 0.38, 1.34, 0.48), (0.62, 0.33, 1.36, 0.43),
    (0.75, 0.07, 1.39, 0.08),
]


def section_at(y):
    for i in range(len(SECTIONS) - 1):
        a, b = SECTIONS[i], SECTIONS[i + 1]
        if a[0] <= y <= b[0]:
            t = (y - a[0]) / max(1e-6, b[0] - a[0])
            return tuple(a[j] * (1 - t) + b[j] * t for j in range(1, 4))
    return SECTIONS[0][1:] if y < SECTIONS[0][0] else SECTIONS[-1][1:]


def make_torso(name, mat, parent, collection):
    verts, faces = [], []
    samples, around = 56, 64
    for i in range(samples):
        y = SECTIONS[0][0] + (SECTIONS[-1][0] - SECTIONS[0][0]) * i / (samples - 1)
        rx, center_z, rz = section_at(y)
        for j in range(around):
            angle = math.tau * j / around
            verts.append((rx * math.cos(angle), y, center_z + rz * math.sin(angle)))
    for i in range(samples - 1):
        for j in range(around):
            a = i * around + j
            b = i * around + (j + 1) % around
            faces.append((a, b, b + around, a + around))
    faces.extend([tuple(range(around - 1, -1, -1)), tuple((samples - 1) * around + j for j in range(around))])
    body = mesh_object(name, verts, faces, mat, parent, collection)
    sub = body.modifiers.new("soft sculpted torso surface", "SUBSURF")
    sub.levels = 2
    sub.render_levels = 2
    return body


def surface_mark(name, side, y_start, y_end, theta_base, phase, mat, parent, collection):
    points = []
    radii = []
    for i in range(61):
        t = i / 60.0
        y = y_start + (y_end - y_start) * t
        rx, zc, rz = section_at(y)
        theta = theta_base + 0.48 * math.sin(math.tau * t + phase) + 0.16 * math.sin(math.pi * t)
        theta += 0 if side > 0 else math.pi
        points.append(((rx + 0.012) * math.cos(theta), y, zc + (rz + 0.012) * math.sin(theta)))
        radii.append(0.014 + 0.006 * math.sin(math.pi * t))
    tube(name, points, radii, mat, parent, collection, 8)


def set_parent_preserve_world(obj, parent):
    world = obj.matrix_world.copy()
    obj.parent = parent
    obj.matrix_world = world


def duplicate_mobile(source_collection, source_root, out_path):
    mobile = bpy.data.collections.new("Maricha_GoldenDeer_Mobile_Export_TEMP")
    bpy.context.scene.collection.children.link(mobile)
    mobile_root = bpy.data.objects.new("MarichaGoldenDeer_Mobile", None)
    mobile.objects.link(mobile_root)
    mobile_root.empty_display_type = "SPHERE"
    mapping = {source_root: mobile_root}
    originals = list(source_collection.objects)
    for src in originals:
        if src == source_root:
            continue
        dup = src.copy()
        if src.data:
            dup.data = src.data.copy()
        mobile.objects.link(dup)
        mapping[src] = dup
    for src, dup in list(mapping.items()):
        if src == source_root:
            continue
        dup.parent = mapping.get(src.parent, mobile_root)
        dup.matrix_parent_inverse = Matrix.Identity(4)
        dup.matrix_basis = src.matrix_basis.copy()

    for dup in list(mobile.objects):
        if dup == mobile_root or dup.type == "EMPTY":
            continue
        bpy.ops.object.select_all(action="DESELECT")
        dup.select_set(True)
        bpy.context.view_layer.objects.active = dup
        if dup.type != "MESH":
            bpy.ops.object.convert(target="MESH")
            dup = bpy.context.object
        for mod in list(dup.modifiers):
            try:
                bpy.ops.object.modifier_apply(modifier=mod.name)
            except RuntimeError:
                pass

    anchors = [o for o in mobile.objects if o.type == "EMPTY" and (o.name.startswith("Leg_") or o.name.startswith("KneePivot_") or o.name.startswith("FootPivot_"))]

    def animation_anchor(obj):
        cur = obj.parent
        while cur and cur != mobile_root:
            if cur in anchors:
                return cur
            cur = cur.parent
        return mobile_root

    groups = {}
    for obj in list(mobile.objects):
        if obj == mobile_root or obj.type != "MESH":
            continue
        mat = obj.data.materials[0] if obj.data.materials else None
        key = (mat.name if mat else "Unassigned", animation_anchor(obj))
        groups.setdefault(key, []).append(obj)

    triangle_total = 0
    for (mat_name, anchor), objects in groups.items():
        if not objects:
            continue
        bpy.ops.object.select_all(action="DESELECT")
        for obj in objects:
            obj.select_set(True)
        active = objects[0]
        bpy.context.view_layer.objects.active = active
        if len(objects) > 1:
            bpy.ops.object.join()
        active = bpy.context.object
        active.name = "DeerMobile_" + mat_name.replace(" ", "_") + ("_" + anchor.name if anchor != mobile_root else "")
        dec = active.modifiers.new("runtime detail reduction", "DECIMATE")
        dec.decimate_type = "COLLAPSE"
        dec.ratio = 0.30 if anchor == mobile_root else 0.55
        dec.use_collapse_triangulate = True
        bpy.ops.object.modifier_apply(modifier=dec.name)
        if anchor != mobile_root:
            set_parent_preserve_world(active, anchor)
        else:
            set_parent_preserve_world(active, mobile_root)
        ev = active.evaluated_get(bpy.context.evaluated_depsgraph_get())
        mesh = ev.to_mesh()
        triangle_total += sum(len(p.vertices) - 2 for p in mesh.polygons)
        ev.to_mesh_clear()

    bpy.ops.object.select_all(action="DESELECT")
    for obj in mobile.objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = mobile_root
    bpy.ops.export_scene.fbx(
        filepath=out_path, use_selection=True, object_types={"EMPTY", "MESH"},
        global_scale=1.0, apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z", axis_up="Y", use_mesh_modifiers=True,
        mesh_smooth_type="FACE", use_custom_props=True, add_leaf_bones=False,
        bake_anim=False, path_mode="AUTO")
    for obj in list(mobile.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    bpy.data.collections.remove(mobile)
    return triangle_total


def build():
    os.makedirs(OUT, exist_ok=True)
    old = bpy.data.collections.get(COL_NAME)
    if old:
        for obj in list(old.objects):
            bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.collections.remove(old)

    scene = bpy.context.scene
    collection = bpy.data.collections.new(COL_NAME)
    scene.collection.children.link(collection)
    root = bpy.data.objects.new("Maricha_GoldenDeer_Root", None)
    collection.objects.link(root)
    root.empty_display_type = "CIRCLE"
    root.empty_display_size = 0.18

    hide = material("Maricha | dark bronze hide", (0.19, 0.085, 0.032), 0.48, 0.34, grain=True)
    undercoat = material("Maricha | warm russet undercoat", (0.42, 0.20, 0.075), 0.25, 0.48)
    gold = material("Maricha | luminous gold markings", (0.95, 0.40, 0.035), 0.38, 0.24, (1.0, 0.27, 0.018), 2.0)
    antler = material("Maricha | dark amber antler", (0.19, 0.095, 0.035), 0.42, 0.32)
    antler_tip = material("Maricha | gilded antler tips", (0.94, 0.52, 0.075), 0.54, 0.22, (1.0, 0.40, 0.025), 1.4)
    hoof = material("Maricha | polished dark hoof", (0.065, 0.032, 0.018), 0.2, 0.26)
    eye = material("Maricha | amber eyes", (1.0, 0.32, 0.018), 0.25, 0.16, (1.0, 0.16, 0.005), 3.2)
    muzzle = material("Maricha | pale muzzle", (0.57, 0.34, 0.19), 0.08, 0.52)

    make_torso("Sculpted tapered torso", hide, root, collection)
    ellipsoid("Soft underside", (0, -0.02, 1.01), (0.27, 0.56, 0.20), undercoat, root, collection)

    tube("Sculpted rising neck", [(0, .40, 1.42), (0, .50, 1.49), (0, .60, 1.58), (0, .69, 1.70), (0, .78, 1.81), (0, .87, 1.88)], [.33, .30, .27, .235, .205, .185], hide, root, collection, 32)
    ellipsoid("Skull", (0, .85, 1.885), (.245, .30, .235), hide, root, collection, 32, 48)
    ellipsoid("Long deer muzzle", (0, 1.065, 1.80), (.165, .255, .14), undercoat, root, collection, 28, 48)
    ellipsoid("Pale muzzle bridge", (0, 1.245, 1.79), (.13, .09, .09), muzzle, root, collection, 20, 32)
    ellipsoid("Dark nose", (0, 1.31, 1.81), (.105, .052, .07), hoof, root, collection, 18, 32)
    for side in (-1, 1):
        ellipsoid("Ear outer", (side*.22, .75, 2.065), (.095, .16, .105), hide, root, collection, 20, 32)
        ellipsoid("Ear inner", (side*.265, .77, 2.085), (.032, .11, .068), undercoat, root, collection, 16, 28)
        ellipsoid("Eye socket", (side*.185, .98, 1.94), (.055, .066, .056), antler, root, collection, 18, 32)
        ellipsoid("Luminous amber eye", (side*.191, 1.028, 1.944), (.032, .034, .031), eye, root, collection, 16, 24)
        ellipsoid("Dark pupil", (side*.191, 1.054, 1.944), (.014, .014, .021), hoof, root, collection, 12, 20)
        # Fine golden cheek accents echo the markings on Maricha's flanks.
        tube("Cheek gold filigree", [(side*.16, .97, 2.00), (side*.205, 1.02, 1.97), (side*.19, 1.08, 1.92)], [.012, .016, .008], gold, root, collection, 8)

    # Tall branching antlers with dark roots and gold-lit distal tips.
    for side in (-1, 1):
        beam = [(.12*side, .77, 2.04), (.17*side, .77, 2.20), (.24*side, .79, 2.38), (.37*side, .81, 2.53), (.52*side, .84, 2.66), (.59*side, .87, 2.86), (.62*side, .88, 2.98)]
        radii = [.07, .062, .052, .044, .034, .024, .006]
        tube("Main antler beam", beam, radii, antler, root, collection, 14)
        tube("Antler golden terminal", beam[-3:], radii[-3:], antler_tip, root, collection, 12)
        branches = [
            ([(.20*side,.77,2.27),(.31*side,.70,2.36),(.42*side,.67,2.47),(.45*side,.67,2.60)], [.047,.038,.026,.006]),
            ([(.30*side,.79,2.43),(.36*side,.65,2.57),(.37*side,.61,2.73)], [.04,.026,.006]),
            ([(.43*side,.82,2.55),(.52*side,.71,2.65),(.55*side,.68,2.77)], [.034,.021,.006]),
            ([(.52*side,.84,2.67),(.61*side,.74,2.74),(.67*side,.7,2.84)], [.028,.018,.005]),
        ]
        for pts, rs in branches:
            tube("Antler tine", pts, rs, antler, root, collection, 12)
            tube("Gilded antler tine tip", pts[-2:], rs[-2:], antler_tip, root, collection, 10)

    # Raised, emissive whorls are mesh inlays placed just above the tapered torso surface.
    for side in (-1, 1):
        for idx, spec in enumerate([(-.63, -.08, .02), (-.45, .28, .55), (-.20, .58, -.38), (.07, .61, .35), (.34, .67, -.45)]):
            surface_mark("Flank gold whorl", side, spec[0], spec[1], spec[2], idx * .85, gold, root, collection)
        # A fine luminous ridge traces the shoulder and crest of the neck.
        for shift in (-1, 1):
            pts = []
            for i in range(32):
                t = i / 31
                z = 1.48 + 0.34 * t
                y = .49 + .32 * t
                x = side * (0.285 - .08 * t) + shift * .012
                pts.append((x, y, z))
            tube("Neck gold tracer", pts, [.01 + .006*math.sin(math.pi*i/31) for i in range(32)], gold, root, collection, 8)
    # Tiny forehead jewel and ceremonial brow line.
    ellipsoid("Forehead amber jewel", (0, 1.08, 2.025), (.045, .035, .06), eye, root, collection, 16, 24)
    tube("Crown marking", [(-.12,.97,2.065),(-.07,1.03,2.085),(0,1.05,2.09),(.07,1.03,2.085),(.12,.97,2.065)], [.012,.018,.02,.018,.012], gold, root, collection, 8)

    # Four articulated limbs: each named hip and knee pivot remains in the runtime FBX.
    leg_specs = [
        ("FrontLeft", -.255, .48, (0, .015, -.47), (0, -.02, -.46), "front"),
        ("FrontRight", .255, .48, (0, .015, -.47), (0, -.02, -.46), "front"),
        ("BackLeft", -.245, -.50, (0, -.17, -.34), (0, .20, -.55), "hind"),
        ("BackRight", .245, -.50, (0, -.17, -.34), (0, .20, -.55), "hind"),
    ]
    legs = []
    for name, x, y, knee_pos, ankle_from_knee, kind in leg_specs:
        hip = empty("Leg_" + name, root, (x, y, 1.12), collection, "ARROWS")
        legs.append(hip)
        if kind == "hind":
            ellipsoid("Thigh contour", (0, -.06, -.20), (.095, .12, .16), hide, hip, collection, 22, 32)
        upper_end = Vector(knee_pos)
        upper = [(0,0,.01), tuple(upper_end * .30), tuple(upper_end * .66), tuple(upper_end)]
        tube("Upper limb", upper, [.125 if kind=="front" else .15, .11, .085, .073], hide, hip, collection, 14)
        knee = empty("KneePivot_" + name, hip, knee_pos, collection, "SPHERE")
        ellipsoid("Knee joint", (0,0,0), (.052,.060,.055), hide, knee, collection, 18, 28)
        lower_end = Vector(ankle_from_knee)
        lower = [(0,0,0), tuple(lower_end * .36), tuple(lower_end * .78), tuple(lower_end)]
        tube("Lower limb", lower, [.074,.063,.05,.042], hide, knee, collection, 12)
        ankle = empty("FootPivot_" + name, knee, ankle_from_knee, collection, "CIRCLE")
        for lobe in (-1, 1):
            ellipsoid("Cloven hoof", (lobe*.042, .075, -.055), (.052,.13,.075), hoof, ankle, collection, 18, 28)
        tube("Hoof cleft", [(0,.19,-.025),(0,.18,-.07),(0,.16,-.12)], [.009,.008,.004], antler, ankle, collection, 6)

    # A compact lifted tail with a gold tuft.
    tube("Deer tail", [(0,-.67,1.42),(0,-.82,1.39),(0,-.97,1.47),(0,-1.05,1.56)], [.09,.075,.05,.012], hide, root, collection, 12)
    ellipsoid("Tail gold tuft", (0,-1.045,1.57), (.055,.065,.07), antler_tip, root, collection, 18, 28)
    tube("Tail inlay", [(-.055,-.90,1.45),(0,-.97,1.49),(.055,-.90,1.45)], [.009,.012,.009], gold, root, collection, 8)

    # Save an isolated model scene in the source file without switching the live user scene permanently.
    user_scene = bpy.context.window.scene
    source_scene = bpy.data.scenes.new("Maricha Golden Deer Source")
    source_scene.collection.children.link(collection)
    bpy.context.window.scene = source_scene
    source_path = os.path.join(OUT, "MarichaGoldenDeer_source.blend")
    bpy.ops.wm.save_as_mainfile(filepath=source_path, copy=True)
    bpy.context.window.scene = user_scene
    bpy.data.scenes.remove(source_scene)

    # Export source-detail FBX.
    bpy.ops.object.select_all(action="DESELECT")
    for obj in collection.objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = root
    high_path = os.path.join(OUT, "MarichaGoldenDeer.fbx")
    bpy.ops.export_scene.fbx(filepath=high_path, use_selection=True, object_types={"EMPTY","MESH"},
                             global_scale=1.0, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z",
                             axis_up="Y", use_mesh_modifiers=True, mesh_smooth_type="FACE",
                             use_custom_props=True, add_leaf_bones=False, bake_anim=False, path_mode="AUTO")
    mobile_path = os.path.join(OUT, "MarichaGoldenDeer_Mobile.fbx")
    mobile_tris = duplicate_mobile(collection, root, mobile_path)
    poly_count = sum(len(obj.data.polygons) for obj in collection.objects if obj.type == "MESH")
    print("MARICHA_SOURCE", source_path)
    print("MARICHA_HIGH_POLY_FBX", high_path)
    print("MARICHA_MOBILE_FBX", mobile_path, "TRIANGLES", mobile_tris)
    print("HIGH_POLY_MESHES", sum(1 for obj in collection.objects if obj.type == "MESH"), "BASE_POLYGONS", poly_count)
    print("ANIMATION_PIVOTS", ",".join(leg.name for leg in legs))


build()
