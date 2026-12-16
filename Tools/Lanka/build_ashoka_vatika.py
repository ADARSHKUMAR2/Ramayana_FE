"""Build the Ashoka Vatika Blender module and its Unity FBX export.

This file is also executed in the connected Blender MCP session. Geometry is
batched by material to keep the Unity scene compact; the garden is authored at
metre scale with its ground-level pivot at the centre of the footprint.
"""
from math import cos, sin, pi, sqrt
from pathlib import Path
import random

import bpy
from mathutils import Euler, Vector

PROJECT = Path('/Users/adarsh/Ramayana_FE')
SOURCE = PROJECT / '3DExports/Lanka/Blender/Lanka_AshokaVatika.blend'
FBX = PROJECT / 'Assets/Art/Environment/Lanka/Models/Ashoka_Vatika.fbx'
SCENE_NAME = 'Ashoka Vatika | Blender MCP Preview'
COLLECTION_NAME = 'Ashoka Vatika | Modular Garden'


def rgba(hex_color):
    value = hex_color.lstrip('#')
    srgb = [int(value[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    linear = [((c + .055) / 1.055) ** 2.4 if c > .04045 else c / 12.92 for c in srgb]
    return (*linear, 1.0)


class Batch:
    def __init__(self, name):
        self.name = name
        self.vertices = []
        self.faces = []
        self.smooth = []

    def add(self, vertices, faces, smooth=False):
        start = len(self.vertices)
        self.vertices.extend(tuple(v) for v in vertices)
        for face in faces:
            self.faces.append(tuple(start + i for i in face))
            self.smooth.append(smooth)


def make_profile(batch, x, y, rings, material, sides=24, smooth=False, caps=True):
    verts = []
    for z, rx, ry in rings:
        for i in range(sides):
            a = 2 * pi * i / sides
            verts.append((x + cos(a) * rx, y + sin(a) * ry, z))
    faces = []
    for r in range(len(rings) - 1):
        for i in range(sides):
            a = r * sides + i
            b = r * sides + (i + 1) % sides
            faces.append((a, b, b + sides, a + sides))
    if caps:
        faces.append(tuple(reversed(range(sides))))
        last = (len(rings) - 1) * sides
        faces.append(tuple(last + i for i in range(sides)))
    batch.add(verts, faces, smooth)


def prism(batch, x, y, z0, z1, width, depth, bevel=.12):
    """A bevelled rectangular plinth/slab with real chamfer faces."""
    b = min(bevel, width * .15, depth * .15, (z1 - z0) * .24)
    profiles = [(z0, width - 2 * b, depth - 2 * b),
                (z0 + b, width, depth),
                (z1 - b, width, depth),
                (z1, width - 2 * b, depth - 2 * b)]
    rings = []
    c = b * .75
    for z, w, d in profiles:
        k = min(c, w * .18, d * .18)
        rings.append([(x - w / 2 + k, y - d / 2, z),
                      (x + w / 2 - k, y - d / 2, z),
                      (x + w / 2, y - d / 2 + k, z),
                      (x + w / 2, y + d / 2 - k, z),
                      (x + w / 2 - k, y + d / 2, z),
                      (x - w / 2 + k, y + d / 2, z),
                      (x - w / 2, y + d / 2 - k, z),
                      (x - w / 2, y - d / 2 + k, z)])
    verts = [v for ring in rings for v in ring]
    faces = []
    for r in range(len(rings) - 1):
        for i in range(8):
            a = r * 8 + i
            b0 = r * 8 + (i + 1) % 8
            faces.append((a, b0, b0 + 8, a + 8))
    faces.append(tuple(reversed(range(8))))
    faces.append(tuple((len(rings) - 1) * 8 + i for i in range(8)))
    batch.add(verts, faces)


def cylinder(batch, x, y, z0, z1, radius_bottom, radius_top=None, sides=20, ellipse=1.0, smooth=False):
    if radius_top is None:
        radius_top = radius_bottom
    make_profile(batch, x, y,
                 [(z0, radius_bottom, radius_bottom * ellipse),
                  (z1, radius_top, radius_top * ellipse)],
                 None, sides, smooth, True)


def ellipsoid(batch, center, radii, segments=10, rings=6, rotation=None, smooth=True):
    cx, cy, cz = center
    rx, ry, rz = radii
    rot = Euler(rotation or (0, 0, 0), 'XYZ').to_matrix()
    verts = []
    for j in range(1, rings):
        phi = -pi / 2 + pi * j / rings
        for i in range(segments):
            theta = 2 * pi * i / segments
            point = Vector((rx * cos(phi) * cos(theta),
                            ry * cos(phi) * sin(theta), rz * sin(phi)))
            point = rot @ point
            verts.append((cx + point.x, cy + point.y, cz + point.z))
    bottom = len(verts)
    verts.append((cx, cy, cz - rz))
    top = len(verts)
    verts.append((cx, cy, cz + rz))
    faces = []
    for j in range(rings - 2):
        for i in range(segments):
            a = j * segments + i
            b0 = j * segments + (i + 1) % segments
            faces.append((a, b0, b0 + segments, a + segments))
    for i in range(segments):
        nxt = (i + 1) % segments
        faces.append((bottom, nxt, i))
        a = (rings - 2) * segments + i
        b0 = (rings - 2) * segments + nxt
        faces.append((a, b0, top))
    batch.add(verts, faces, smooth)


def tube_between(batch, a, b, r0, r1, sides=9):
    a, b = Vector(a), Vector(b)
    axis = (b - a).normalized()
    up = Vector((0, 0, 1))
    u = axis.cross(up)
    if u.length < .02:
        u = axis.cross(Vector((0, 1, 0)))
    u.normalize()
    v = axis.cross(u).normalized()
    verts = []
    for center, radius in ((a, r0), (b, r1)):
        for i in range(sides):
            angle = 2 * pi * i / sides
            p = center + radius * (cos(angle) * u + sin(angle) * v)
            verts.append(tuple(p))
    faces = [(i, (i + 1) % sides, (i + 1) % sides + sides, i + sides)
             for i in range(sides)]
    faces.extend([tuple(reversed(range(sides))), tuple(sides + i for i in range(sides))])
    batch.add(verts, faces, True)


def torus(batch, x, y, z, major, minor, major_segments=28, minor_segments=6):
    verts = []
    for i in range(major_segments):
        a = 2 * pi * i / major_segments
        for j in range(minor_segments):
            b = 2 * pi * j / minor_segments
            r = major + minor * cos(b)
            verts.append((x + r * cos(a), y + r * sin(a), z + minor * sin(b)))
    faces = []
    for i in range(major_segments):
        for j in range(minor_segments):
            a = i * minor_segments + j
            b = i * minor_segments + (j + 1) % minor_segments
            c = ((i + 1) % major_segments) * minor_segments + (j + 1) % minor_segments
            d = ((i + 1) % major_segments) * minor_segments + j
            faces.append((a, b, c, d))
    batch.add(verts, faces, True)


MATERIALS = {}
BATCHES = {}


def material(name, color, metallic=.0, roughness=.65, emission=0):
    m = bpy.data.materials.get('LK • ' + name) or bpy.data.materials.new('LK • ' + name)
    m.diffuse_color = rgba(color)
    m.use_nodes = True
    shader = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    shader.inputs['Base Color'].default_value = rgba(color)
    shader.inputs['Metallic'].default_value = metallic
    shader.inputs['Roughness'].default_value = roughness
    if emission:
        shader.inputs['Emission Color'].default_value = rgba(color)
        shader.inputs['Emission Strength'].default_value = emission
    MATERIALS[name] = m
    BATCHES[name] = Batch(name)
    return name


def mat_box(mat, *args, **kwargs):
    prism(BATCHES[mat], *args, **kwargs)


def mat_cylinder(mat, *args, **kwargs):
    cylinder(BATCHES[mat], *args, **kwargs)


def mat_ellipsoid(mat, *args, **kwargs):
    ellipsoid(BATCHES[mat], *args, **kwargs)


def mat_tube(mat, *args, **kwargs):
    tube_between(BATCHES[mat], *args, **kwargs)


def build_materials():
    material('Sandstone', 'D5C3A0', .03, .72)
    material('Black Stone', '26252B', .08, .63)
    material('Antique Gold', 'C9A34E', .7, .31)
    material('Forest Green', '244B38', .0, .76)
    material('Ashoka Leaves', '345E3D', .0, .65)
    material('Sunlit Leaves', '63834B', .0, .68)
    material('Pool Water', '1E6871', .34, .19)
    material('Water Glint', '78C1B7', .16, .26, .22)
    material('Lotus Petal', 'D88D91', .04, .49)
    material('Ashoka Blossom', 'A94038', .0, .57)
    material('Palm Bark', '51402A', .0, .79)
    material('Royal Red', '791E29', .02, .57)
    material('Lamp Flame', 'FFB55E', .12, .3, 1.2)


def make_steps(x, y, count, width, tread, rise, mat):
    for i in range(count):
        z = .97 + i * rise
        yy = y + i * tread
        mat_box(mat, x, yy, z - .18, z, width - i * .35, tread + .05, .07)
        mat_box('Antique Gold', x, yy - tread * .48, z - .025, z + .015,
                width - i * .35, .075, .014)


def pavilion(cx, cy, scale=1.0):
    # Octagonal mandapa: layered base, sculpted columns, scalloped eaves and ribbed dome.
    zbase = .95
    rad = 3.15 * scale
    mat_cylinder('Black Stone', cx, cy, zbase, zbase + .32 * scale, rad + .6 * scale, None, 12)
    mat_cylinder('Sandstone', cx, cy, zbase + .28 * scale, zbase + .52 * scale, rad + .4 * scale, None, 12)
    torus(BATCHES['Antique Gold'], cx, cy, zbase + .48 * scale, rad + .22 * scale, .065 * scale, 32, 6)
    columns = 8
    for i in range(columns):
        a = 2 * pi * i / columns
        x = cx + rad * cos(a)
        y = cy + rad * sin(a)
        mat_cylinder('Black Stone', x, y, zbase + .5 * scale, zbase + .77 * scale, .42 * scale, .36 * scale, 12)
        mat_cylinder('Antique Gold', x, y, zbase + .74 * scale, zbase + 3.6 * scale, .24 * scale, .20 * scale, 12)
        mat_cylinder('Sandstone', x, y, zbase + 3.48 * scale, zbase + 3.78 * scale, .39 * scale, .43 * scale, 12)
        torus(BATCHES['Antique Gold'], x, y, zbase + 3.72 * scale, .33 * scale, .055 * scale, 12, 5)
        mat_ellipsoid('Antique Gold', (x, y, zbase + .82 * scale), (.32 * scale, .32 * scale, .3 * scale), 8, 5)
    mat_cylinder('Sandstone', cx, cy, zbase + 3.75 * scale, zbase + 4.0 * scale, rad + .5 * scale, None, 12)
    mat_cylinder('Antique Gold', cx, cy, zbase + 3.98 * scale, zbase + 4.16 * scale, rad + .68 * scale, None, 12)
    # Domed chhatri profile and narrow ribs.
    profile = [(zbase + 4.12 * scale, rad * .86), (zbase + 4.3 * scale, rad * .84),
               (zbase + 4.65 * scale, rad * .73), (zbase + 5.05 * scale, rad * .54),
               (zbase + 5.42 * scale, rad * .29), (zbase + 5.6 * scale, .12 * scale)]
    rings = [(z, r, r) for z, r in profile]
    make_profile(BATCHES['Sandstone'], cx, cy, rings, None, 32, True, True)
    for i in range(16):
        a = 2 * pi * i / 16
        pts = []
        for z, r in profile[:-1]:
            pts.append((cx + r * cos(a), cy + r * sin(a), z))
        for p, q in zip(pts[:-1], pts[1:]):
            mat_tube('Antique Gold', p, q, .055 * scale, .035 * scale, 6)
    for z, radius in [(zbase + 4.22 * scale, rad * .83), (zbase + 4.55 * scale, rad * .75),
                      (zbase + 4.92 * scale, rad * .60), (zbase + 5.24 * scale, rad * .42)]:
        torus(BATCHES['Antique Gold'], cx, cy, z, radius, .045 * scale, 32, 5)
    mat_cylinder('Antique Gold', cx, cy, zbase + 5.52 * scale, zbase + 5.88 * scale, .20 * scale, .10 * scale, 10)
    mat_ellipsoid('Antique Gold', (cx, cy, zbase + 5.92 * scale), (.16 * scale, .16 * scale, .25 * scale), 10, 6)


def tree(cx, cy, height, leaf_material, seed, blossom=False):
    rng = random.Random(seed)
    bark = BATCHES['Palm Bark']
    mat_cylinder('Palm Bark', cx, cy, .46, .46 + height * .56, .43 if height > 7 else .31,
                 .19, 10, 1.0, True)
    for i in range(7):
        a = 2 * pi * i / 7 + rng.uniform(-.12, .12)
        start = (cx, cy, .46 + height * rng.uniform(.38, .54))
        reach = height * rng.uniform(.24, .35)
        end = (cx + cos(a) * reach, cy + sin(a) * reach, .46 + height * rng.uniform(.72, .82))
        mid = (cx + cos(a) * reach * .52, cy + sin(a) * reach * .52, start[2] + height * .15)
        mat_tube('Palm Bark', start, mid, .20 if height > 7 else .13, .12 if height > 7 else .075, 8)
        mat_tube('Palm Bark', mid, end, .12 if height > 7 else .075, .025, 7)
    canopy_radius = height * (.43 if height > 7 else .38)
    cluster_count = 46 if height > 7 else 20
    for i in range(cluster_count):
        a = rng.random() * 2 * pi
        r = canopy_radius * sqrt(rng.random())
        z = .46 + height * rng.uniform(.67, .89)
        scale = rng.uniform(.65, 1.05) * (.93 if height > 7 else .7)
        mx = cx + cos(a) * r
        my = cy + sin(a) * r
        mat_ellipsoid(leaf_material, (mx, my, z), (scale * 1.15, scale * .9, scale * .72), 9, 6,
                      (rng.uniform(-.2, .2), rng.uniform(-.18, .18), a))
        if blossom and i % 2 == 0:
            for j in range(3):
                aa = 2 * pi * j / 3
                mat_ellipsoid('Ashoka Blossom', (mx + cos(aa) * scale * .58,
                             my + sin(aa) * scale * .58, z + scale * .43),
                             (.16, .12, .12), 7, 4, (0, .2, aa))


def flower(cx, cy, z, radius, mat='Lotus Petal', petals=9):
    mat_ellipsoid('Antique Gold', (cx, cy, z), (radius * .22, radius * .22, radius * .12), 8, 4)
    for i in range(petals):
        a = 2 * pi * i / petals
        rr = radius * .45
        mat_ellipsoid(mat,
                      (cx + cos(a) * rr, cy + sin(a) * rr, z + radius * .045),
                      (radius * .23, radius * .49, radius * .13), 7, 4,
                      (0, 0, a - pi / 2))


def lily_pad(cx, cy, z, rx, ry, angle, notch=False):
    # Thin, rounded leaves with one triangular notch toward the stem.
    b = BATCHES['Forest Green']
    n = 12
    verts = [(cx, cy, z)]
    for i in range(n + 1):
        a = angle + 2 * pi * i / n
        radius = .5 if notch and i in (0, n) else 1.0
        verts.append((cx + cos(a) * rx * radius, cy + sin(a) * ry * radius, z))
    faces = [(0, i + 1, i + 2) for i in range(n)]
    b.add(verts, faces, True)
    torus(BATCHES['Sunlit Leaves'], cx, cy, z - .005, max(rx, ry) * .88, .012, 12, 4)


def water_plane(cx, cy, z, width, depth, nx=6, ny=3, phase=0):
    verts = []
    for j in range(ny + 1):
        y = cy - depth / 2 + depth * j / ny
        for i in range(nx + 1):
            x = cx - width / 2 + width * i / nx
            wave = .012 * sin(x * 1.7 + phase) * cos(y * 1.3 - phase)
            verts.append((x, y, z + wave))
    faces = []
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i
            faces.append((a, a + 1, a + nx + 2, a + nx + 1))
    BATCHES['Pool Water'].add(verts, faces, True)


def basin(cx, cy, width, depth, water_z, name_seed=0):
    # Submerged basin floor and stacked copings, leaving the water surface open.
    mat_box('Black Stone', cx, cy, .48, .72, width, depth, .16)
    wall = .48
    mat_box('Sandstone', cx, cy - depth / 2 + wall / 2, .68, 1.45, width, wall, .12)
    mat_box('Sandstone', cx, cy + depth / 2 - wall / 2, .68, 1.45, width, wall, .12)
    mat_box('Sandstone', cx - width / 2 + wall / 2, cy, .68, 1.45, wall, depth, .12)
    mat_box('Sandstone', cx + width / 2 - wall / 2, cy, .68, 1.45, wall, depth, .12)
    mat_box('Antique Gold', cx, cy - depth / 2 + wall / 2, 1.32, 1.42, width + .22, .18, .025)
    mat_box('Antique Gold', cx, cy + depth / 2 - wall / 2, 1.32, 1.42, width + .22, .18, .025)
    mat_box('Antique Gold', cx - width / 2 + wall / 2, cy, 1.32, 1.42, .18, depth + .22, .025)
    mat_box('Antique Gold', cx + width / 2 - wall / 2, cy, 1.32, 1.42, .18, depth + .22, .025)
    water_plane(cx, cy, water_z, width - 1.15, depth - 1.15, 8, 4, name_seed)
    # Chiselled lotus borders on the coping.
    for side in (-1, 1):
        for i in range(7):
            x = cx - width * .38 + width * .76 * i / 6
            mat_ellipsoid('Antique Gold', (x, cy + side * (depth / 2 - .24), 1.47),
                          (.13, .08, .055), 7, 4)


def lamp(x, y):
    mat_cylinder('Black Stone', x, y, 1.03, 1.2, .3, .24, 10)
    mat_cylinder('Antique Gold', x, y, 1.18, 1.85, .12, .08, 10)
    mat_cylinder('Antique Gold', x, y, 1.79, 1.88, .27, .18, 10)
    torus(BATCHES['Antique Gold'], x, y, 1.9, .2, .045, 12, 5)
    mat_ellipsoid('Lamp Flame', (x, y, 2.12), (.08, .08, .19), 8, 5)


def build_garden():
    # Reuse existing palette roles, with local Vatika accents for pools and blossoms.
    build_materials()
    rng = random.Random(613)

    # A dark stone foundation supports separate paving courts. The water wells
    # remain open above it instead of being covered by one solid top slab.
    mat_box('Black Stone', 0, 0, 0, .46, 38, 39, 1.05)
    mat_box('Forest Green', 0, 0, .46, .51, 37.6, 38.6, .18)
    # A raised processional approach, rear sanctuary court and discrete side walks.
    mat_box('Sandstone', 0, -14.6, .46, .95, 35.8, 5.6, .22)
    mat_box('Sandstone', 0, 12.4, .46, .95, 35.8, 9.1, .24)
    for side in (-1, 1):
        mat_box('Sandstone', side * 16.1, -9.1, .46, .95, 3.1, 4.2, .18)
        mat_box('Sandstone', side * 16.1, 3.8, .46, .95, 3.1, 4.6, .18)
    mat_box('Sandstone', -7.5, -.1, .46, .95, 6.1, 3.9, .16)
    mat_box('Sandstone', 0, .0, .46, .95, 5.1, 2.0, .12)
    for side in (-1, 1):
        mat_box('Sandstone', side * 12.3, 6.0, .46, .95, 7.5, 7.5, .2)
    # Planted islands break up the paving and create layered green depth.
    mat_ellipsoid('Forest Green', (-7.5, 3.7, .97), (3.7, 3.2, .12), 24, 6, smooth=True)
    mat_ellipsoid('Forest Green', (8.0, 10.1, .97), (3.8, 2.4, .12), 24, 6, smooth=True)
    mat_ellipsoid('Forest Green', (0, -12.0, .97), (8.2, 1.25, .11), 24, 6, smooth=True)
    # Gold stringcourses and corner piers give the raised island a finished edge.
    for x in (-17.1, 17.1):
        for y in (-17.5, 17.5):
            mat_box('Black Stone', x, y, .46, .96, 1.2, 1.2, .16)
            mat_box('Antique Gold', x, y, .96, 1.08, 1.3, 1.3, .12)

    # Water courts: a deep reflective pool, a lotus court, and two side basins.
    basin(0, -6.2, 19.0, 8.2, .91, 1)
    basin(0, 4.0, 8.6, 4.0, 1.08, 2)
    basin(-12.2, -2.5, 4.2, 6.8, .91, 3)
    basin(12.2, -2.5, 4.2, 6.8, .91, 4)

    # Stepped spillway ties the upper lotus court into the larger reflecting pool.
    for i in range(4):
        yy = .8 - i * .43
        zz = 1.12 - i * .07
        mat_box('Black Stone', 0, yy, zz - .22, zz, 7.1 - i * .35, .55, .06)
        water_plane(0, yy - .02, zz + .018, 5.8 - i * .3, .32, 5, 1, i * .9)
        mat_box('Antique Gold', 0, yy - .26, zz - .03, zz + .01, 7.1 - i * .35, .07, .012)

    # Broad entry steps and a clear approach to the sheltered garden.
    make_steps(0, -17.8, 6, 8.5, .58, .13, 'Sandstone')
    mat_box('Black Stone', 0, -13.5, 1.06, 1.17, 5.4, 1.2, .12)
    for x in (-4.15, 4.15):
        for y in (-15.4, -12.8):
            mat_cylinder('Antique Gold', x, y, 1.08, 1.72, .15, .1, 10)
            mat_ellipsoid('Antique Gold', (x, y, 1.82), (.21, .21, .18), 8, 5)

    # Small lotus-themed rear sanctuary: stepped sanctum, dark arched threshold,
    # deeply moulded lintels and a ribbed dome, visible beyond the water.
    mat_box('Black Stone', 0, 13.0, 1.05, 1.43, 13.5, 8.0, .23)
    mat_box('Sandstone', 0, 13.0, 1.4, 1.72, 12.6, 7.5, .16)
    mat_box('Antique Gold', 0, 13.0, 1.7, 1.83, 13.0, 7.8, .035)
    mat_box('Black Stone', 0, 15.85, 1.75, 6.8, 8.8, 1.7, .12)
    # A doorway-shaped shadow recess with carved jambs and a multi-band arch.
    mat_box('Royal Red', 0, 14.95, 1.8, 5.6, 3.0, .10, .06)
    mat_box('Black Stone', 0, 14.88, 1.78, 5.45, 2.45, .12, .1)
    for sx in (-1, 1):
        xx = sx * 1.72
        mat_cylinder('Antique Gold', xx, 14.68, 1.76, 5.83, .19, .14, 12)
        mat_cylinder('Sandstone', xx, 14.68, 1.76, 2.02, .42, .32, 12)
        mat_cylinder('Sandstone', xx, 14.68, 5.55, 5.86, .34, .42, 12)
    # Lintel layers at front of shrine.
    mat_box('Sandstone', 0, 14.65, 5.7, 6.15, 5.1, .42, .1)
    mat_box('Antique Gold', 0, 14.61, 6.15, 6.27, 5.4, .22, .035)
    mat_box('Royal Red', 0, 14.55, 6.29, 6.7, 4.8, .18, .06)
    # Two gilded arch bands frame the sanctum door with an Indian scalloped crown.
    for radius, zspring, yfront, thickness in [(1.52, 4.02, 14.45, .095),
                                                (1.82, 4.04, 14.40, .052)]:
        points = []
        for i in range(25):
            a = pi * i / 24
            points.append((radius * cos(a), yfront, zspring + radius * sin(a)))
        for p, q in zip(points[:-1], points[1:]):
            mat_tube('Antique Gold', p, q, thickness, thickness * .92, 7)
    for x in (-5.4, -3.1, 3.1, 5.4):
        mat_cylinder('Black Stone', x, 14.3, 1.7, 4.3, .27, .2, 12)
        mat_cylinder('Antique Gold', x, 14.3, 1.72, 1.95, .48, .35, 12)
        mat_cylinder('Antique Gold', x, 14.3, 4.08, 4.42, .4, .53, 12)
    # Two retreating roofs and a small temple crown.
    mat_box('Sandstone', 0, 14.2, 6.72, 7.0, 9.8, 4.2, .12)
    mat_box('Antique Gold', 0, 14.2, 7.0, 7.2, 10.2, 4.5, .08)
    mat_box('Sandstone', 0, 14.2, 7.2, 8.75, 6.0, 3.0, .12)
    mat_box('Antique Gold', 0, 14.2, 8.72, 8.94, 6.5, 3.5, .07)
    make_profile(BATCHES['Sandstone'], 0, 14.2,
                 [(8.91, 2.7, 1.45), (9.15, 2.8, 1.52), (9.6, 2.45, 1.34),
                  (10.0, 1.88, 1.02), (10.35, 1.15, .66), (10.58, .4, .27),
                  (10.68, .07, .05)], None, 32, True)
    for i in range(12):
        a = 2 * pi * i / 12
        pts = [(x * cos(a), 14.2 + y * sin(a), z)
               for z, x, y in [(9.13, 2.78, 1.51), (9.45, 2.58, 1.41),
                               (9.8, 2.16, 1.19), (10.12, 1.62, .88),
                               (10.37, 1.06, .59), (10.55, .45, .29)]]
        for p, q in zip(pts[:-1], pts[1:]):
            mat_tube('Antique Gold', p, q, .043, .022, 6)
    mat_cylinder('Antique Gold', 0, 14.2, 10.62, 11.05, .19, .08, 10)
    mat_ellipsoid('Antique Gold', (0, 14.2, 11.12), (.14, .14, .21), 10, 6)

    # Symmetric side mandapas, set behind the lotus basin.
    pavilion(-12.3, 6.0, .68)
    pavilion(12.3, 6.0, .68)
    make_steps(-12.3, 1.25, 4, 4.4, .42, .12, 'Sandstone')
    make_steps(12.3, 1.25, 4, 4.4, .42, .12, 'Sandstone')

    # Ashoka tree shelter and Sita's quiet stone seat to the west of the pool.
    tree(-7.5, 3.7, 9.8, 'Forest Green', 29, True)
    mat_box('Black Stone', -7.5, -.1, 1.05, 1.28, 3.4, 2.4, .18)
    mat_box('Sandstone', -7.5, -.1, 1.28, 1.52, 3.0, 2.05, .1)
    mat_box('Antique Gold', -7.5, -.1, 1.5, 1.56, 3.05, 2.1, .025)
    mat_box('Royal Red', -7.5, -.12, 1.57, 1.68, 2.2, .035, .012)
    # Low back-rest and floral relief make this read as a shaded royal seat.
    mat_box('Sandstone', -7.5, .95, 1.52, 2.38, 2.95, .25, .08)
    for sx in (-1, 1):
        mat_cylinder('Antique Gold', -7.5 + sx * 1.38, -.1, 1.54, 1.94, .10, .075, 10)
        mat_ellipsoid('Antique Gold', (-7.5 + sx * 1.38, -.1, 2.0), (.16, .16, .14), 8, 5)

    # Garden grove: layered canopies frame the vista without closing the paths.
    for i, (x, y, h) in enumerate([
        (-15.2, -12.7, 7.2), (-14.9, 11.8, 7.8), (15.0, -12.2, 7.0),
        (15.2, 12.0, 8.0), (-4.8, 16.1, 6.5), (5.3, 16.0, 6.8),
        (-15.6, 2.5, 6.6), (15.5, 2.1, 6.7), (7.6, -15.1, 6.2),
    ]):
        tree(x, y, h, 'Ashoka Leaves' if i % 2 else 'Sunlit Leaves', 100 + i, i in (1, 5))

    # Rounded flower beds, shrubs, and ground-cover islands soften the paving.
    for i in range(46):
        x = rng.uniform(-15.7, 15.7)
        y = rng.uniform(-15.3, 15.3)
        if abs(x) < 10.1 and -10.6 < y < -1.8:
            continue
        if abs(abs(x) - 12.2) < 2.7 and -6.1 < y < 1.1:
            continue
        if abs(x) < 4.8 and 1.5 < y < 6.5:
            continue
        if (x + 7.5) ** 2 + (y + .1) ** 2 < 3.15 ** 2:
            continue
        if abs(x) > 13.8 and abs(y) < 7:
            continue
        r = rng.uniform(.48, 1.05)
        mat_ellipsoid('Forest Green', (x, y, .82), (r * 1.3, r, r * .72), 8, 5)
        if i % 2 == 0:
            mat_ellipsoid('Sunlit Leaves', (x + .2, y - .1, .96), (r * .65, r * .72, r * .46), 8, 5)
        for j in range(3):
            flower(x + rng.uniform(-.35, .35), y + rng.uniform(-.3, .3), .99,
                   rng.uniform(.18, .29), 'Ashoka Blossom' if i % 3 else 'Lotus Petal', 7)

    # Lily pads and lotus blooms in each pool, concentrated toward the edges.
    for cx, cy, w, d, count in [(0, -6.2, 17.5, 6.7, 31), (0, 4.0, 7.2, 2.8, 10),
                                (-12.2, -2.5, 3.0, 5.4, 8), (12.2, -2.5, 3.0, 5.4, 8)]:
        for i in range(count):
            x = rng.uniform(cx - w / 2, cx + w / 2)
            y = rng.uniform(cy - d / 2, cy + d / 2)
            a = rng.uniform(0, 2 * pi)
            rx = rng.uniform(.32, .72)
            ry = rx * rng.uniform(.72, 1.0)
            lily_pad(x, y, .935 if cy < 0 else 1.105, rx, ry, a, i % 3 == 0)
            if i % 4 == 0:
                flower(x, y, .98 if cy < 0 else 1.15, rng.uniform(.34, .49), 'Lotus Petal', 9)

    # Brass diyas along the pool courts and approach stairs.
    for x in (-15.2, -8.2, 8.2, 15.2):
        lamp(x, -12.9)
        lamp(x, 12.2)
    for x in (-10.7, 10.7):
        lamp(x, -6.0)

    # Carved perimeter balustrades stop short at entrances and pavilions.
    for y in (-16.4, 16.4):
        for x in (-15, -13, -11, -9, -7, 7, 9, 11, 13, 15):
            mat_cylinder('Sandstone', x, y, 1.0, 1.85, .12, .09, 8)
            mat_ellipsoid('Antique Gold', (x, y, 1.86), (.16, .16, .13), 8, 5)
        mat_box('Antique Gold', -11, y, 1.78, 1.94, 9, .18, .035)
        mat_box('Antique Gold', 11, y, 1.78, 1.94, 9, .18, .035)


def create_materials_in_blender():
    for name in BATCHES:
        shader = next(n for n in MATERIALS[name].node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
        shader.inputs['Specular IOR Level'].default_value = .4


def build():
    # Retain the user's open Blender scene; this authored environment is a new scene.
    previous_scene = bpy.context.window.scene if bpy.context.window else bpy.context.scene
    if previous_scene.name.startswith(SCENE_NAME):
        previous_scene = next((s for s in bpy.data.scenes if s != previous_scene), None)
        if previous_scene and bpy.context.window:
            bpy.context.window.scene = previous_scene
    for old_scene in list(bpy.data.scenes):
        if old_scene.name.startswith(SCENE_NAME):
            for old_collection in list(old_scene.collection.children):
                for old_object in list(old_collection.objects):
                    bpy.data.objects.remove(old_object, do_unlink=True)
                bpy.data.collections.remove(old_collection)
            bpy.data.scenes.remove(old_scene)
    scene = bpy.data.scenes.new(SCENE_NAME)
    scene.render.engine = 'CYCLES'
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 960
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.world = bpy.data.worlds.new('Vatika sunset studio')
    scene.world.use_nodes = True
    background = next(n for n in scene.world.node_tree.nodes if n.type == 'BACKGROUND')
    background.inputs['Color'].default_value = (.12, .16, .15, 1)
    background.inputs['Strength'].default_value = .35
    asset_collection = bpy.data.collections.new(COLLECTION_NAME)
    preview_collection = bpy.data.collections.new('Vatika Preview | camera and light')
    scene.collection.children.link(asset_collection)
    scene.collection.children.link(preview_collection)

    build_garden()
    objects = []
    for name, batch in BATCHES.items():
        if not batch.faces:
            continue
        mesh = bpy.data.meshes.new('AV • ' + name)
        mesh.from_pydata(batch.vertices, [], batch.faces)
        mesh.materials.append(MATERIALS[name])
        mesh.polygons.foreach_set('use_smooth', batch.smooth)
        mesh.validate(verbose=False)
        mesh.update()
        obj = bpy.data.objects.new('Vatika • ' + name, mesh)
        asset_collection.objects.link(obj)
        objects.append(obj)

    root = bpy.data.objects.new('Ashoka_Vatika_Root', None)
    root.empty_display_type = 'PLAIN_AXES'
    asset_collection.objects.link(root)
    for obj in objects:
        obj.parent = root
    anchor = bpy.data.objects.new('Sita_Anchor', None)
    anchor.empty_display_type = 'SPHERE'
    anchor.empty_display_size = .45
    anchor.location = (-7.5, -2.25, .96)
    anchor.parent = root
    asset_collection.objects.link(anchor)

    camera_data = bpy.data.cameras.new('Vatika Preview Camera')
    camera = bpy.data.objects.new('Vatika Preview Camera', camera_data)
    preview_collection.objects.link(camera)
    camera.location = (0, -43, 27)
    target = Vector((0, 0, 3.1))
    camera.rotation_euler = (target - camera.location).to_track_quat('-Z', 'Y').to_euler()
    camera_data.lens = 42
    scene.camera = camera
    for name, location, power, size, color in [
        ('Sunset key', (-14, -10, 23), 2400, 12, (1.0, .74, .52)),
        ('Cool water fill', (8, -2, 15), 1500, 10, (.58, .78, 1.0)),
        ('Warm temple rim', (0, 15, 19), 1900, 9, (1.0, .63, .32)),
    ]:
        data = bpy.data.lights.new(name, 'AREA')
        data.energy = power
        data.shape = 'DISK'
        data.size = size
        data.color = color
        light = bpy.data.objects.new(name, data)
        preview_collection.objects.link(light)
        light.location = location
        light.rotation_euler = (Vector((0, 0, 2)) - light.location).to_track_quat('-Z', 'Y').to_euler()
    sun_data = bpy.data.lights.new('Soft afternoon sun', 'SUN')
    sun_data.energy = 1.5
    sun = bpy.data.objects.new('Soft afternoon sun', sun_data)
    preview_collection.objects.link(sun)
    sun.rotation_euler = Euler((.58, -.32, -.4), 'XYZ')

    scene.render.image_settings.color_mode = 'RGBA'
    scene.render.resolution_percentage = 72
    scene.view_settings.view_transform = 'AgX'
    scene['asset'] = 'Ashoka Vatika modular garden for Project Ayodhya Lanka'
    scene['runtime_triangle_budget'] = sum(len(b.faces) for b in BATCHES.values())

    # Save only the new garden scene, not the previous unsaved Blender session.
    SOURCE.parent.mkdir(parents=True, exist_ok=True)
    bpy.data.libraries.write(str(SOURCE), {scene}, path_remap='RELATIVE', compress=True)

    # Export only garden meshes and locator; camera and lights stay in the source file.
    old_scene = bpy.context.window.scene if bpy.context.window else None
    if bpy.context.window:
        bpy.context.window.scene = scene
    bpy.ops.object.select_all(action='DESELECT')
    for obj in list(asset_collection.objects):
        obj.select_set(True)
    bpy.context.view_layer.objects.active = root
    FBX.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=str(FBX), use_selection=True, apply_unit_scale=True,
        axis_forward='-Z', axis_up='Y', add_leaf_bones=False,
        use_mesh_modifiers=True, bake_anim=False, path_mode='AUTO',
        object_types={'EMPTY', 'MESH'}, mesh_smooth_type='FACE',
    )
    if old_scene and old_scene != scene and bpy.context.window:
        bpy.context.window.scene = old_scene
    print('ASHOKA_VATIKA_BUILD=' + str({
        'source': str(SOURCE), 'fbx': str(FBX), 'mesh_groups': len(objects),
        'triangles': sum(len(b.faces) for b in BATCHES.values()),
        'objects': len(asset_collection.objects), 'bounds_m': [38, 39, 11.2],
    }))
    return scene


build()
