import bpy
import bmesh
import math
from math import sin, cos, pi
from mathutils import Vector


def source_materials(source, character, tint_specs):
    result = []
    for index, source_mat in enumerate(source.data.materials):
        tint, grayscale, metallic, roughness = tint_specs[index]
        mat = source_mat.copy()
        mat.name = f"C7_{character}_Material_{index}"
        nodes = mat.node_tree.nodes
        links = mat.node_tree.links
        shader = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
        base = shader.inputs["Base Color"]
        for link in list(base.links):
            links.remove(link)
        image_node = next((n for n in nodes if n.type == "TEX_IMAGE" and n.image), None)
        if image_node:
            color = image_node.outputs["Color"]
            if grayscale:
                gray = nodes.new("ShaderNodeHueSaturation")
                gray.inputs["Saturation"].default_value = 0.0
                links.new(color, gray.inputs["Color"])
                color = gray.outputs["Color"]
            multiply = nodes.new("ShaderNodeMixRGB")
            multiply.blend_type = "MULTIPLY"
            multiply.inputs["Fac"].default_value = 1.0
            multiply.inputs["Color1"].default_value = (*tint, 1.0)
            links.new(color, multiply.inputs["Color2"])
            links.new(multiply.outputs["Color"], base)
        else:
            base.default_value = (*tint, 1.0)
        mat.diffuse_color = (*tint, 1.0)
        if metallic is not None:
            shader.inputs["Metallic"].default_value = metallic
        if roughness is not None:
            shader.inputs["Roughness"].default_value = roughness
        result.append(mat)
    return result


def flat_material(name, color, metallic=0.0, roughness=0.55):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1.0)
    mat.use_nodes = True
    shader = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    shader.inputs["Base Color"].default_value = (*color, 1.0)
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Roughness"].default_value = roughness
    return mat


def sphere(parts, name, material, location, scale, segments=14, rings=9):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=1, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    obj.data.materials.append(material)
    for poly in obj.data.polygons:
        poly.use_smooth = True
    parts.append(obj)
    return obj


def tube(parts, name, material, points, radii, sides=8):
    points = [Vector(point) for point in points]
    vertices = []
    faces = []
    for index, point in enumerate(points):
        tangent = (points[min(index + 1, len(points) - 1)] - points[max(index - 1, 0)]).normalized()
        reference = Vector((0, 1, 0))
        if abs(tangent.dot(reference)) > 0.93:
            reference = Vector((1, 0, 0))
        u = tangent.cross(reference).normalized()
        v = tangent.cross(u).normalized()
        radius = radii[index] if isinstance(radii, (tuple, list)) else radii
        for segment in range(sides):
            angle = 2 * pi * segment / sides
            vertices.append(tuple(point + radius * (cos(angle) * u + sin(angle) * v)))
    for ring in range(len(points) - 1):
        for segment in range(sides):
            a = ring * sides + segment
            b = ring * sides + (segment + 1) % sides
            faces.append((a, b, b + sides, a + sides))
    faces.append(tuple(range(sides - 1, -1, -1)))
    faces.append(tuple((len(points) - 1) * sides + i for i in range(sides)))
    mesh = bpy.data.meshes.new(name + "_Mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.materials.append(material)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    for poly in mesh.polygons:
        poly.use_smooth = True
    parts.append(obj)
    return obj


def add_shiva(parts, mats):
    hair, gold = mats[1], mats[4]
    beads = flat_material("C7_Shiva_Rudraksha", (0.20, 0.075, 0.028), roughness=0.8)
    bronze = flat_material("C7_Shiva_Bronze", (0.27, 0.16, 0.07), metallic=0.7, roughness=0.33)
    ash = flat_material("C7_Shiva_Tripundra", (0.92, 0.86, 0.72), roughness=0.8)
    red = flat_material("C7_Shiva_Bindu", (0.60, 0.035, 0.025), roughness=0.55)
    sphere(parts, "Shiva_JataKnot", hair, (0, 0.005, 1.91), (0.115, 0.11, 0.14), 18, 12)
    for sign in (-1, 1):
        tube(parts, "Shiva_JataLock", hair,
             [(sign * 0.07, 0.02, 1.91), (sign * 0.12, 0.02, 1.82), (sign * 0.14, 0.015, 1.72)],
             [0.025, 0.021, 0.012], 8)
    crescent = []
    for i in range(13):
        angle = math.radians(55 + i * 250 / 12)
        crescent.append((-0.15 + 0.085 * cos(angle), -0.045, 1.96 + 0.085 * sin(angle)))
    tube(parts, "Shiva_CrescentMoon", gold, crescent, [0.014] * len(crescent), 8)
    for count, rx, ry, z in ((24, 0.15, 0.12, 1.43), (30, 0.19, 0.14, 1.35)):
        for i in range(count):
            angle = 2 * pi * i / count
            sphere(parts, "Shiva_RudrakshaBead", beads,
                   (rx * cos(angle), -ry * sin(angle), z - 0.025 * sin(angle)),
                   (0.014, 0.014, 0.016), 9, 6)
    snake = [(0.145 * cos(2*pi*i/40), -0.105 * sin(2*pi*i/40), 1.51 + 0.012 * sin(4*pi*i/40)) for i in range(41)]
    tube(parts, "Shiva_NeckSerpent", bronze, snake, [0.012] * len(snake), 8)
    sphere(parts, "Shiva_SerpentHead", bronze, (0.13, -0.13, 1.53), (0.034, 0.026, 0.027), 12, 8)
    for z in (1.635, 1.66, 1.685):
        tube(parts, "Shiva_Tripundra", ash, [(-0.055, -0.15, z), (0, -0.172, z+0.002), (0.055, -0.15, z)], [0.006, 0.007, 0.006], 6)
    sphere(parts, "Shiva_Bindu", red, (0, -0.177, 1.657), (0.012, 0.008, 0.014), 10, 6)
    trident_x = -0.53
    tube(parts, "Shiva_TridentShaft", bronze, [(trident_x, 0.02, 0.06), (trident_x, 0.02, 1.78)], [0.018, 0.018], 8)
    tube(parts, "Shiva_TridentGrip", gold, [(trident_x, 0.02, 1.58), (trident_x, 0.02, 1.70)], [0.034, 0.034], 8)
    tube(parts, "Shiva_TridentCenter", gold, [(trident_x, 0.02, 1.72), (trident_x, 0.02, 1.93), (trident_x, 0.02, 2.10)], [0.026, 0.021, 0.002], 8)
    for sign in (-1, 1):
        tube(parts, "Shiva_TridentFork", gold,
             [(trident_x+sign*0.10, 0.02, 1.74), (trident_x+sign*0.16, 0.02, 1.88),
              (trident_x+sign*0.18, 0.02, 2.05), (trident_x+sign*0.13, 0.02, 2.10)],
             [0.024, 0.020, 0.014, 0.002], 8)


def add_vibhishana(parts, mats):
    ash = flat_material("C7_Vibhishana_TilakIvory", (0.95, 0.88, 0.72), roughness=0.75)
    red = flat_material("C7_Vibhishana_TilakRed", (0.60, 0.035, 0.025), roughness=0.55)
    tube(parts, "Vibhishana_TilakLeft", ash, [(-0.044,-0.155,1.69),(-0.04,-0.174,1.635),(-0.025,-0.174,1.60)],[0.006,0.006,0.005],6)
    tube(parts, "Vibhishana_TilakRight", ash, [(0.044,-0.155,1.69),(0.04,-0.174,1.635),(0.025,-0.174,1.60)],[0.006,0.006,0.005],6)
    tube(parts, "Vibhishana_TilakCenter", red, [(0,-0.18,1.69),(0,-0.181,1.61)],[0.009,0.008],6)
    sphere(parts, "Vibhishana_CrownGem", red, (0,-0.16,1.78), (0.026,0.014,0.033), 12, 8)


def add_kumbha(parts, mats):
    hair, gold = mats[1], mats[4]
    red = flat_material("C7_Kumbhakarna_CrownRuby", (0.50, 0.025, 0.025), roughness=0.42)
    bronze = flat_material("C7_Kumbhakarna_MaceBronze", (0.29, 0.17, 0.075), metallic=0.72, roughness=0.31)
    tube(parts, "Kumbhakarna_Moustache", hair,
         [(-0.10,-0.145,1.585),(-0.065,-0.175,1.565),(0,-0.185,1.57),(0.065,-0.175,1.565),(0.10,-0.145,1.585)],
         [0.010,0.014,0.017,0.014,0.010], 8)
    crown_band = [(0.105*cos(2*pi*i/40), -0.068*sin(2*pi*i/40), 1.81) for i in range(41)]
    tube(parts, "Kumbhakarna_CrownBand", gold, crown_band, [0.014]*len(crown_band), 8)
    sphere(parts, "Kumbhakarna_CrownCrest", gold, (0,0.005,1.91), (0.08,0.07,0.085), 16, 10)
    sphere(parts, "Kumbhakarna_Ruby", red, (0,-0.09,1.82), (0.026,0.014,0.033), 12, 8)
    mace_x = 0.47
    tube(parts, "Kumbhakarna_MaceHandle", bronze, [(mace_x,0.04,0.08),(mace_x,0.04,1.18)],[0.043,0.05],10)
    sphere(parts, "Kumbhakarna_MaceHead", gold, (mace_x,0.04,1.30), (0.16,0.15,0.17), 20, 12)
    for i in range(8):
        angle=2*pi*i/8
        sphere(parts, "Kumbhakarna_MaceBoss", bronze, (mace_x+0.15*cos(angle),0.04+0.15*sin(angle),1.30),(0.028,0.028,0.028),9,6)


def build_character(key, source_name, x, style, tint_specs, scale_xyz=(1,1,1)):
    source=bpy.data.objects[source_name]
    body=bpy.data.objects.new(key+"_OptimizedMesh",source.data.copy())
    # Bake the reference object's axis conversion into the duplicate only.
    # The Lakshmana OBJ is Y-up while Blender is Z-up; mutating and restoring
    # the reference object between builds caused stale transforms on Kumbhakarna.
    axis=source.matrix_world.copy()
    axis.translation=(0,0,0)
    body.data.transform(axis)
    bpy.context.scene.collection.objects.link(body)
    body.location=(0,0,0); body.rotation_euler=(0,0,0); body.scale=(1,1,1)
    mats=source_materials(source,key,tint_specs)
    for i,mat in enumerate(mats): body.data.materials[i]=mat
    accessory=[]
    if style=="shiva": add_shiva(accessory,mats)
    elif style=="vibhishana": add_vibhishana(accessory,mats)
    else: add_kumbha(accessory,mats)
    parts=[body]+accessory
    bpy.ops.object.select_all(action="DESELECT")
    for obj in parts: obj.select_set(True)
    bpy.context.view_layer.objects.active=body
    bpy.ops.object.join()
    final=bpy.context.view_layer.objects.active
    final.name=key+"_OptimizedMesh"
    for vertex in final.data.vertices:
        vertex.co.x*=scale_xyz[0]; vertex.co.y*=scale_xyz[1]; vertex.co.z*=scale_xyz[2]
    bm=bmesh.new(); bm.from_mesh(final.data); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(final.data); bm.free(); final.data.update()
    for poly in final.data.polygons: poly.use_smooth=True
    root=bpy.data.objects.new(key,None); bpy.context.scene.collection.objects.link(root)
    root.empty_display_type="PLAIN_AXES"; root.empty_display_size=0.22; root.location=(x,0,0)
    final.parent=root; final.location=(0,0,0); final.scale=(1,1,1)
    tris=sum(len(poly.vertices)-2 for poly in final.data.polygons)
    print(key,"verts",len(final.data.vertices),"tris",tris,"mats",len(final.data.materials),"size",tuple(round(v,2) for v in final.dimensions))
    return root,final


# Remove any earlier preview output.
for name in ("Mahadeva_Shiva","Vibhishana","Kumbhakarna_Giant"):
    existing=bpy.data.objects.get(name)
    if existing:
        for child in list(existing.children): bpy.data.objects.remove(child,do_unlink=True)
        bpy.data.objects.remove(existing,do_unlink=True)

configs=[
 ("Mahadeva_Shiva","REF_Rama",-2.5,"shiva",[
  ((0.86,0.94,1.0),False,None,None),((0.78,0.78,0.82),False,None,None),
  ((0.90,0.62,0.28),True,None,0.66),((0.86,0.48,0.20),True,None,0.64),
  ((0.82,0.72,0.54),False,0.55,0.30)],(1,1,1)),
 ("Vibhishana","REF_Lakshmana",0.0,"vibhishana",[
  ((1.0,0.88,0.76),False,None,None),((0.76,0.70,0.63),False,None,None),
  ((0.42,0.10,0.13),True,None,0.68),((0.16,0.64,0.55),True,None,0.65),
  ((0.82,0.71,0.49),False,0.50,0.32)],(1,1,1)),
 ("Kumbhakarna_Giant","REF_Lakshmana",2.5,"kumbha",[
  ((0.70,0.48,0.34),False,None,None),((0.68,0.52,0.39),False,None,None),
  ((0.36,0.07,0.085),True,None,0.72),((0.52,0.09,0.10),True,None,0.65),
  ((0.78,0.62,0.39),False,0.42,0.35)],(1.32,1.18,1.0))]

bpy.context.view_layer.update()
new_roots=[]
for cfg in configs:
    new_roots.append(build_character(*cfg))

for image in bpy.data.images:
    if "ayodhya_character_refs" in image.filepath:
        try: image.pack()
        except: pass
print("Axis-correct, source-built Chapter 7 meshes ready for preview.")
