"""Build an original, layered Jatayu eagle for Chapter 6 and export Unity FBX assets."""
import math
import os
from collections import defaultdict

import bpy
import bmesh
from mathutils import Vector


PROJECT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(PROJECT, "Assets", "Art", "Chapter6")
SOURCE_PATH = os.path.join(OUT, "JatayuEagle_source.blend")
HIGH_PATH = os.path.join(OUT, "JatayuEagle.fbx")
MOBILE_PATH = os.path.join(OUT, "JatayuEagle_Mobile.fbx")
COLLECTION_NAME = "Jatayu_Eagle_Geometry"
TEMP_NAME = "Jatayu_Eagle_Mobile_Export_TEMP"


class MeshBuffer:
    def __init__(self):
        self.vertices = []
        self.faces = []

    def append(self, vertices, faces):
        offset = len(self.vertices)
        self.vertices.extend(tuple(v) for v in vertices)
        self.faces.extend(tuple(offset + i for i in face) for face in faces)


BUFFERS = defaultdict(MeshBuffer)
MATERIALS = {}


def material(name, color, roughness=0.58, metallic=0.0):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1.0)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs.get("Base Color").default_value = (*color, 1.0)
    bsdf.inputs.get("Roughness").default_value = roughness
    bsdf.inputs.get("Metallic").default_value = metallic
    MATERIALS[name] = mat
    return name


def add_ellipsoid(group, center, scale, mat, segments=28, rings=18):
    center = Vector(center)
    sx, sy, sz = scale
    vertices, faces = [], []
    for r in range(rings + 1):
        theta = math.pi * r / rings
        z = math.cos(theta)
        radial = math.sin(theta)
        for s in range(segments):
            phi = math.tau * s / segments
            vertices.append(center + Vector((sx * radial * math.cos(phi), sy * radial * math.sin(phi), sz * z)))
    for r in range(rings):
        for s in range(segments):
            a = r * segments + s
            b = r * segments + (s + 1) % segments
            faces.append((a, b, b + segments, a + segments))
    faces.append(tuple(range(segments - 1, -1, -1)))
    faces.append(tuple(rings * segments + s for s in range(segments)))
    BUFFERS[(group, mat)].append(vertices, faces)


def add_tube(group, points, radii, mat, sides=12):
    points = [Vector(p) for p in points]
    if isinstance(radii, (float, int)):
        radii = [float(radii)] * len(points)
    vertices, faces = [], []
    for i, p in enumerate(points):
        tangent = (points[min(i + 1, len(points) - 1)] - points[max(i - 1, 0)]).normalized()
        ref = Vector((0, 0, 1)) if abs(tangent.z) < 0.92 else Vector((1, 0, 0))
        u = tangent.cross(ref).normalized()
        v = tangent.cross(u).normalized()
        for j in range(sides):
            angle = math.tau * j / sides
            vertices.append(p + radii[i] * (u * math.cos(angle) + v * math.sin(angle)))
    for i in range(len(points) - 1):
        for j in range(sides):
            a = i * sides + j
            b = i * sides + (j + 1) % sides
            faces.append((a, b, b + sides, a + sides))
    faces.append(tuple(range(sides - 1, -1, -1)))
    faces.append(tuple((len(points) - 1) * sides + j for j in range(sides)))
    BUFFERS[(group, mat)].append(vertices, faces)


def add_feather(group, start, direction, length, width, mat, width_hint, normal_hint, thickness=0.035):
    """A closed, slightly cupped feather with a raised rachis and tapered silhouette."""
    start = Vector(start)
    direction = Vector(direction).normalized()
    width_axis = Vector(width_hint)
    width_axis = width_axis - direction * width_axis.dot(direction)
    if width_axis.length < 1e-5:
        width_axis = direction.cross(Vector((0, 0, 1)))
    width_axis.normalize()
    normal = direction.cross(width_axis).normalized()
    if normal.dot(Vector(normal_hint)) < 0:
        width_axis.negate()
        normal.negate()

    ts = [0.0, 0.14, 0.34, 0.58, 0.80, 0.94, 1.0]
    across = [-1.0, -0.5, 0.0, 0.5, 1.0]
    profile = [0.10, 0.62, 0.96, 0.88, 0.65, 0.30, 0.0]
    vertices, faces = [], []
    for layer in (1.0, -0.42):
        for row, t in enumerate(ts):
            center = start + direction * (length * t) + normal * (0.035 * math.sin(math.pi * t))
            half_width = width * profile[row]
            for lateral in across:
                ridge = thickness * math.sin(math.pi * t) * (1.0 - abs(lateral))
                vertices.append(center + width_axis * (half_width * lateral) + normal * (layer * ridge))
    row_size = len(across)
    layer_size = len(ts) * row_size
    for layer in range(2):
        base = layer * layer_size
        for r in range(len(ts) - 1):
            for c in range(row_size - 1):
                a = base + r * row_size + c
                face = (a, a + 1, a + row_size + 1, a + row_size)
                faces.append(face if layer == 0 else tuple(reversed(face)))
    for r in range(len(ts) - 1):
        for edge in (0, row_size - 1):
            a = r * row_size + edge
            b = (r + 1) * row_size + edge
            faces.append((a, b, layer_size + b, layer_size + a))
    for c in range(row_size - 1):
        a, b = c, c + 1
        faces.append((a, b, layer_size + b, layer_size + a))
        a = (len(ts) - 1) * row_size + c
        b = a + 1
        faces.append((a, b, layer_size + b, layer_size + a))
    BUFFERS[(group, mat)].append(vertices, faces)


def add_wing_surface(group, side, mat):
    """A softly cambered, closed wing body beneath the overlapping feather layers."""
    span_steps, chord_steps = 18, 8
    vertices, faces = [], []
    layer_size = (span_steps + 1) * (chord_steps + 1)
    for layer in (0.0, -0.075):
        for i in range(span_steps + 1):
            u = i / span_steps
            x = side * (0.40 + 3.92 * u)
            lead_y = 0.30 + 0.18 * math.sin(math.pi * u)
            chord = 0.78 + 1.05 * math.sin(math.pi * u) ** 0.75
            lead_z = 1.62 + 1.42 * math.sin(math.pi * u * 0.76)
            for j in range(chord_steps + 1):
                v = j / chord_steps
                y = lead_y - chord * v
                z = lead_z - 0.24 * v + 0.10 * math.sin(math.pi * v) * math.sin(math.pi * u)
                vertices.append((x, y, z + layer))
    row = chord_steps + 1
    for layer in range(2):
        offset = layer * layer_size
        for i in range(span_steps):
            for j in range(chord_steps):
                a = offset + i * row + j
                face = (a, a + row, a + row + 1, a + 1)
                faces.append(face if layer == 0 else tuple(reversed(face)))
    for i in range(span_steps):
        for j in (0, chord_steps):
            a = i * row + j
            b = (i + 1) * row + j
            faces.append((a, b, layer_size + b, layer_size + a))
    for i in (0, span_steps):
        for j in range(chord_steps):
            a = i * row + j
            b = a + 1
            faces.append((a, b, layer_size + b, layer_size + a))
    BUFFERS[(group, mat)].append(vertices, faces)


def smooth_mesh(mesh):
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    for poly in mesh.polygons:
        poly.use_smooth = True
    mesh.update()


def build_geometry(collection, root):
    body = material("Jatayu | warm umber body", (0.24, 0.105, 0.045), 0.68)
    cover = material("Jatayu | russet shoulder coverts", (0.40, 0.17, 0.065), 0.62)
    tawny = material("Jatayu | tawny head and mantle", (0.53, 0.30, 0.12), 0.58)
    flight = material("Jatayu | dark flight feathers", (0.085, 0.065, 0.052), 0.72)
    flight_warm = material("Jatayu | warm flight feather edges", (0.18, 0.095, 0.045), 0.68)
    beak = material("Jatayu | charcoal horn", (0.075, 0.052, 0.035), 0.38)
    cere = material("Jatayu | ochre cere and scaled legs", (0.62, 0.34, 0.09), 0.47)
    talon = material("Jatayu | dark horn talons", (0.035, 0.025, 0.019), 0.32)
    eye = material("Jatayu | amber eyes", (0.96, 0.38, 0.025), 0.2, 0.05)
    eye_dark = material("Jatayu | dark eye rims", (0.075, 0.04, 0.02), 0.45)

    def wing_height(x, y, lift=0.045):
        u = max(0.0, min(1.0, (x - 0.40) / 3.92))
        lead_y = 0.30 + 0.18 * math.sin(math.pi * u)
        chord = 0.78 + 1.05 * math.sin(math.pi * u) ** 0.75
        v = max(0.0, min(1.0, (lead_y - y) / chord))
        lead_z = 1.62 + 2.05 * math.sin(math.pi * u * 0.64)
        return lead_z - 0.24 * v + 0.10 * math.sin(math.pi * v) * math.sin(math.pi * u) + lift

    # Broad body mass, chest, and shoulder mantle establish a powerful eagle silhouette.
    add_ellipsoid("Body", (0, -0.08, 1.28), (0.82, 1.20, 0.78), body, 36, 22)
    add_ellipsoid("Body", (0, 0.48, 1.34), (0.72, 0.78, 0.78), cover, 34, 22)
    add_ellipsoid("Body", (0, -0.02, 1.76), (0.83, 0.70, 0.48), body, 32, 18)

    # Layered contour plumage follows the breast and flanks instead of a smooth ball.
    for row in range(7):
        z = 1.93 - row * 0.19
        half = 0.52 + 0.12 * math.sin((row / 6.0) * math.pi)
        count = 7 if row in (1, 2, 3, 4) else 5
        for i in range(count):
            x = (i - (count - 1) * 0.5) * (2.0 * half / max(1, count - 1))
            rx = x / 0.72
            rz = (z - 1.34) / 0.78
            y = 0.48 + 0.78 * math.sqrt(max(0.08, 1.0 - rx * rx - rz * rz)) + 0.018
            mat = tawny if (row + i) % 5 == 0 else cover
            add_feather("BreastFeathers", (x, y, z), (x * 0.05, -0.22, -1.0), 0.48 + 0.035 * (row % 2), 0.118, mat, (1, 0, 0), (0, 1, 0), 0.016)

    # Side/back feather rows wrap the barrel and point toward the tapered tail.
    for row in range(6):
        y = 0.48 - row * 0.31
        for side in (-1, 1):
            for i in range(5):
                t = (i - 2) / 2.4
                angle = t * 0.95 + side * 0.15
                x = side * (0.78 * math.cos(angle))
                z = 1.28 + 0.73 * math.sin(angle)
                direction = Vector((side * 0.12, -0.72, -0.65)).normalized()
                mat = body if (i + row) % 3 else flight_warm
                add_feather("FlankFeathers", (x, y, z), direction, 0.45, 0.13, mat, (1, 0, 0), (side * 0.65, 0.05, 0.2), 0.022)

    # S-curved neck, tawny crown and dense facial feathering frame the hooked beak.
    add_tube("Neck", [(0, 0.50, 1.55), (0, 0.69, 1.77), (0, 0.83, 2.02), (0, 0.99, 2.18), (0, 1.02, 2.25)], [0.48, 0.43, 0.34, 0.28, 0.24], tawny, 20)
    add_ellipsoid("Head", (0, 1.02, 2.24), (0.40, 0.48, 0.36), tawny, 32, 20)
    for side in (-1, 1):
        # Deep orbital sockets, bright amber eyes and a black pupil on each side.
        add_ellipsoid("Face", (side * 0.285, 1.265, 2.30), (0.092, 0.078, 0.085), eye_dark, 20, 12)
        add_ellipsoid("Face", (side * 0.326, 1.322, 2.31), (0.041, 0.031, 0.039), eye, 18, 12)
        add_ellipsoid("Face", (side * 0.335, 1.351, 2.31), (0.016, 0.014, 0.022), beak, 14, 10)

    add_ellipsoid("Cere", (0, 1.39, 2.17), (0.24, 0.18, 0.22), cere, 24, 16)
    add_tube("UpperBeak", [(0, 1.36, 2.24), (0, 1.56, 2.19), (0, 1.72, 2.07), (0, 1.77, 1.91), (0, 1.65, 1.86)], [0.17, 0.15, 0.12, 0.065, 0.008], beak, 16)
    add_tube("LowerBeak", [(0, 1.35, 2.06), (0, 1.52, 1.99), (0, 1.66, 1.95), (0, 1.70, 1.98)], [0.11, 0.09, 0.045, 0.008], flight_warm, 14)

    # Broad, lifted wings: long primaries define the silhouette; secondary feathers
    # and layered coverts fill the interior with the dense overlapping detail in the ref.
    for side in (-1, 1):
        add_wing_surface("WingMembrane", side, flight_warm)
        # Secondary flight feathers form the long rear edge from shoulder to wrist.
        for i in range(19):
            u = i / 18.0
            x = 0.64 + u * 2.62
            y = 0.30 + 0.14 * math.sin(math.pi * u)
            z = wing_height(x, y)
            length = 1.02 + 0.28 * math.sin(math.pi * u)
            mat = flight_warm if i % 5 == 0 else flight
            add_feather("SecondaryFlight", (side * x, y, z), (side * (0.22 + 0.08 * u), -1.0, -0.12), length, 0.31, mat, (0, 0, 1), (0, 0, 1), 0.035)

        # Long, separated primaries fan from the outer wing and make a ragged natural tip.
        for i in range(15):
            u = i / 14.0
            x = 2.30 + u * 1.55
            y = -0.36 + u * 0.35
            z = wing_height(x, y, 0.055)
            length = 1.52 + 0.58 * u
            dir_vec = (side * (0.54 + 0.28 * u), -0.78 + 0.15 * u, -0.12)
            mat = flight if i % 4 else flight_warm
            add_feather("PrimaryFlight", (side * x, y, z), dir_vec, length, 0.34, mat, (0, 0, 1), (0, 0, 1), 0.037)

        # Four rows of broad scapular and covert feathers overlap the wing arm.
        for row in range(5):
            for i in range(21 - row * 2):
                u = i / max(1, 20 - row * 2)
                x = 0.62 + u * 3.05
                y = 0.42 - row * 0.25
                z = wing_height(x, y, 0.055)
                length = 0.72 + 0.08 * (row % 2)
                mat = cover if row < 2 and (i + row) % 4 else (tawny if (i + row) % 5 == 0 else body)
                add_feather("WingCoverts", (side * x, y, z), (side * 0.48, -0.72, -0.08), length, 0.22, mat, (0, 0, 1), (0, 0, 1), 0.020)

        # Small mantle feathers bridge the back and the wing root.
        for row in range(4):
            for i in range(7):
                x = 0.38 + i * 0.15
                y = 0.30 - row * 0.18
                z = 1.91 + 0.15 * math.sin(i * math.pi / 6.0)
                add_feather("WingMantle", (side * x, y, z), (side * 0.38, -0.52, -0.08), 0.46, 0.16, cover if row % 2 == 0 else body, (0, 0, 1), (0, 0, 1), 0.023)

    # A hand-fanned tail of tapered feathers completes the raptor silhouette.
    add_ellipsoid("TailRoot", (0, -0.91, 1.20), (0.46, 0.48, 0.31), body, 28, 16)
    for i in range(13):
        u = (i - 6) / 6.0
        add_feather("TailFan", (u * 0.31, -0.92, 1.18), (u * 0.24, -0.96, -0.22), 2.08 - abs(u) * 0.18, 0.24, flight if i % 3 else flight_warm, (1, 0, 0), (0, -1, 0.15), 0.031)

    # Strong, scaled legs tuck under the chest; curved black talons remain distinct.
    for side in (-1, 1):
        x = side * 0.47
        add_tube("ScaledTarsus", [(x, 0.48, 1.00), (x, 0.61, 0.67), (x, 0.76, 0.36)], [0.16, 0.13, 0.095], cere, 14)
        for i in range(5):
            z = 0.92 - i * 0.105
            y = 0.52 + i * 0.055
            add_ellipsoid("LegScales", (x, y, z), (0.115, 0.055, 0.045), tawny, 14, 8)
        add_ellipsoid("FootPad", (x, 0.82, 0.31), (0.22, 0.28, 0.12), cere, 20, 12)
        for toe in range(3):
            tx = x + (toe - 1) * 0.16
            add_tube("Toe", [(tx, 0.82, 0.31), (tx + (toe - 1) * 0.055, 1.01, 0.27), (tx + (toe - 1) * 0.08, 1.13, 0.24)], [0.075, 0.064, 0.045], cere, 10)
            add_tube("CurvedTalon", [(tx + (toe - 1) * 0.08, 1.13, 0.24), (tx + (toe - 1) * 0.09, 1.20, 0.15), (tx + (toe - 1) * 0.07, 1.16, 0.075)], [0.052, 0.032, 0.003], talon, 10)
        add_tube("RearToe", [(x, 0.72, 0.32), (x, 0.57, 0.25), (x, 0.52, 0.16)], [0.062, 0.045, 0.026], cere, 10)
        add_tube("RearTalon", [(x, 0.52, 0.16), (x, 0.48, 0.09), (x, 0.53, 0.035)], [0.04, 0.024, 0.003], talon, 10)

    # Create grouped editable source meshes. Each part remains independently selectable.
    for (group, mat_name), buffer in sorted(BUFFERS.items()):
        if not buffer.vertices or not buffer.faces:
            continue
        mesh = bpy.data.meshes.new("Jatayu_" + group + "_" + mat_name.split("|")[-1].strip().replace(" ", "_"))
        mesh.from_pydata(buffer.vertices, [], buffer.faces)
        mesh.materials.append(MATERIALS[mat_name])
        smooth_mesh(mesh)
        obj = bpy.data.objects.new(mesh.name, mesh)
        collection.objects.link(obj)
        obj.parent = root
        obj.matrix_parent_inverse = root.matrix_world.inverted()


def joined_mobile_mesh(mat_name, source_buffers):
    combined = MeshBuffer()
    for (group, material_name), buffer in source_buffers.items():
        if material_name == mat_name:
            combined.append(buffer.vertices, buffer.faces)
    mesh = bpy.data.meshes.new("Jatayu_Mobile_" + mat_name.split("|")[-1].strip().replace(" ", "_"))
    mesh.from_pydata(combined.vertices, [], combined.faces)
    mesh.materials.append(MATERIALS[mat_name])
    smooth_mesh(mesh)
    return mesh


def export_fbx(collection, path):
    bpy.ops.object.select_all(action="DESELECT")
    objects = list(collection.objects)
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = next((o for o in objects if o.type == "EMPTY"), objects[0])
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"EMPTY", "MESH"},
                             global_scale=1.0, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z",
                             axis_up="Y", use_mesh_modifiers=True, mesh_smooth_type="FACE",
                             use_custom_props=True, add_leaf_bones=False, bake_anim=False, path_mode="AUTO")


def build():
    os.makedirs(OUT, exist_ok=True)
    scene = bpy.context.window.scene
    previous = bpy.data.collections.get(COLLECTION_NAME)
    if previous:
        for obj in list(previous.objects):
            bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.collections.remove(previous)
    old_temp = bpy.data.collections.get(TEMP_NAME)
    if old_temp:
        for obj in list(old_temp.objects):
            bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.collections.remove(old_temp)
    BUFFERS.clear()
    MATERIALS.clear()

    collection = bpy.data.collections.new(COLLECTION_NAME)
    scene.collection.children.link(collection)
    root = bpy.data.objects.new("Jatayu_Eagle_Root", None)
    root.empty_display_type = "CIRCLE"
    root.empty_display_size = 0.25
    collection.objects.link(root)
    build_geometry(collection, root)

    # Save an isolated model-only source file without replacing the current Blender scene.
    source_scene = bpy.data.scenes.new("Jatayu Eagle Source")
    source_scene.collection.children.link(collection)
    bpy.context.window.scene = source_scene
    bpy.ops.wm.save_as_mainfile(filepath=SOURCE_PATH, copy=True)
    bpy.context.window.scene = scene
    bpy.data.scenes.remove(source_scene)

    export_fbx(collection, HIGH_PATH)

    # Runtime export merges material groups while retaining only the root and visible meshes.
    temp = bpy.data.collections.new(TEMP_NAME)
    scene.collection.children.link(temp)
    mobile_root = bpy.data.objects.new("JatayuEagle_Mobile", None)
    temp.objects.link(mobile_root)
    mobile_root.empty_display_type = "SPHERE"
    mat_names = sorted({mat_name for _, mat_name in BUFFERS.keys()})
    triangle_count = 0
    for mat_name in mat_names:
        mesh = joined_mobile_mesh(mat_name, BUFFERS)
        obj = bpy.data.objects.new("Jatayu_Mobile_" + mat_name.split("|")[-1].strip().replace(" ", "_"), mesh)
        temp.objects.link(obj)
        obj.parent = mobile_root
        obj.matrix_parent_inverse = mobile_root.matrix_world.inverted()
        triangle_count += sum(len(poly.vertices) - 2 for poly in mesh.polygons)
    export_fbx(temp, MOBILE_PATH)

    for obj in list(temp.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    bpy.data.collections.remove(temp)
    print("JATAYU_SOURCE", SOURCE_PATH)
    print("JATAYU_HIGH_POLY_FBX", HIGH_PATH)
    print("JATAYU_MOBILE_FBX", MOBILE_PATH, "TRIANGLES", triangle_count, "MATERIAL_RENDERERS", len(mat_names))
    print("JATAYU_SOURCE_GROUPS", len(BUFFERS), "MATERIALS", len(mat_names))


if __name__ == "__main__":
    build()
