import bpy
import math
from mathutils import Vector
from pathlib import Path

OUT = Path('/Users/adarsh/Ramayana_FE/Assets/Art/Chapter6')
OUT.mkdir(parents=True, exist_ok=True)

# Build only inside a dedicated collection. The user's open scene and its objects are kept.
COL_NAME = 'Pushpaka_Vimana_HighPoly'
collection = bpy.data.collections.get(COL_NAME)
if collection:
    for obj in list(collection.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
else:
    collection = bpy.data.collections.new(COL_NAME)
    bpy.context.scene.collection.children.link(collection)


def link_obj(obj):
    for c in list(obj.users_collection):
        c.objects.unlink(obj)
    collection.objects.link(obj)
    return obj


def mat(name, color, metallic=0.0, roughness=0.32, emission=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.diffuse_color = (*color, 1.0)
    m.use_nodes = True
    bsdf = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Base Color'].default_value = (*color, 1.0)
    bsdf.inputs['Metallic'].default_value = metallic
    bsdf.inputs['Roughness'].default_value = roughness
    if emission and 'Emission Color' in bsdf.inputs:
        bsdf.inputs['Emission Color'].default_value = (*color, 1.0)
        bsdf.inputs['Emission Strength'].default_value = emission
    return m

GOLD = mat('Pushpaka | hammered antique gold', (0.68, 0.37, 0.095), .78, .25)
GOLD_LIGHT = mat('Pushpaka | polished gold inlay', (0.96, 0.69, 0.24), .82, .2)
COPPER = mat('Pushpaka | rose copper', (0.43, 0.13, 0.065), .68, .29)
OXBLOOD = mat('Pushpaka | deep vermilion enamel', (0.25, 0.028, 0.035), .35, .24)
TEAL = mat('Pushpaka | peacock teal enamel', (0.025, 0.16, 0.17), .48, .23)
IVORY = mat('Pushpaka | warm ivory stone', (0.78, 0.61, 0.36), .18, .35)
DARK = mat('Pushpaka | recessed bronze', (0.075, 0.035, 0.018), .58, .3)
AMBER = mat('Pushpaka | luminous amber crystal', (1.0, 0.34, 0.045), .36, .18, .75)

root = bpy.data.objects.new('Pushpaka_Vimana_Root', None)
collection.objects.link(root)
root.empty_display_type = 'CIRCLE'
root.empty_display_size = 0.8


def parent_root(obj):
    obj.parent = root
    return obj


def finish_obj(obj, name, material, smooth=True, parent=True):
    obj.name = name
    link_obj(obj)
    if material:
        if obj.type == 'MESH':
            obj.data.materials.clear()
            obj.data.materials.append(material)
    if smooth and obj.type == 'MESH':
        for p in obj.data.polygons:
            p.use_smooth = True
    if parent:
        parent_root(obj)
    return obj


def uv_sphere(name, loc, scale, material, segments=48, rings=32):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, location=loc)
    o = bpy.context.object
    o.scale = scale
    return finish_obj(o, name, material)


def cylinder(name, loc, radius, depth, material, vertices=96, bevel=0.04):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=loc)
    o = bpy.context.object
    if bevel:
        mod = o.modifiers.new('softly rounded carved edge', 'BEVEL')
        mod.width = bevel
        mod.segments = 3
        o.modifiers.new('weighted temple highlights', 'WEIGHTED_NORMAL')
    return finish_obj(o, name, material)


def torus(name, loc, major, minor, material, major_segments=96, minor_segments=16):
    bpy.ops.mesh.primitive_torus_add(major_segments=major_segments, minor_segments=minor_segments,
                                    location=loc, major_radius=major, minor_radius=minor)
    return finish_obj(bpy.context.object, name, material)


def curve_line(name, pts, material, radius=0.025, cyclic=False, resolution=3):
    data = bpy.data.curves.new(name + ' geometry', 'CURVE')
    data.dimensions = '3D'
    data.resolution_u = resolution
    data.bevel_depth = radius
    data.bevel_resolution = 3
    spline = data.splines.new('POLY')
    spline.points.add(len(pts) - 1)
    for p, co in zip(spline.points, pts):
        p.co = (co[0], co[1], co[2], 1)
    spline.use_cyclic_u = cyclic
    obj = bpy.data.objects.new(name, data)
    collection.objects.link(obj)
    obj.data.materials.append(material)
    parent_root(obj)
    return obj


def beam(name, a, b, radius, material, vertices=24):
    a, b = Vector(a), Vector(b)
    d = b - a
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=d.length,
                                       location=(a + b) * 0.5)
    o = bpy.context.object
    o.rotation_mode = 'QUATERNION'
    o.rotation_quaternion = d.to_track_quat('Z', 'Y')
    return finish_obj(o, name, material)


def lathe(name, profile, material, radial=128, subdiv=1):
    verts, faces = [], []
    for j, (r, z) in enumerate(profile):
        for i in range(radial):
            a = math.tau * i / radial
            verts.append((r * math.cos(a), r * math.sin(a), z))
    for j in range(len(profile) - 1):
        for i in range(radial):
            a = j * radial + i
            b = j * radial + (i + 1) % radial
            faces.append((a, b, b + radial, a + radial))
    mesh = bpy.data.meshes.new(name + ' sculpted surface')
    mesh.from_pydata(verts, [], faces)
    mesh.materials.append(material)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    for poly in mesh.polygons:
        poly.use_smooth = True
    if subdiv:
        mod = obj.modifiers.new('silhouette refinement', 'SUBSURF')
        mod.levels = subdiv
        mod.render_levels = subdiv
    parent_root(obj)
    return obj

# Lotus hull, lower keel and stacked gilded deck, all dimensioned for human-scale passengers.
lathe('Sculpted lotus keel', [(0.0,.45),(.85,.48),(1.25,.58),(1.55,.8),(2.0,1.02),(2.35,1.27),(2.55,1.48),(2.5,1.63),(2.28,1.73),(1.8,1.82),(1.1,1.9),(0,1.92)], COPPER, 128, 2)
cylinder('Lower keel medallion', (0,0,.62), 1.36, .24, GOLD, 128, .08)
torus('Keel fillet I', (0,0,.82), 1.47,.055,GOLD_LIGHT)
torus('Keel fillet II', (0,0,1.0), 1.78,.045,GOLD_LIGHT)
cylinder('Main passenger deck', (0,0,1.84), 2.55,.22, GOLD, 128,.07)
torus('Deck outer lip', (0,0,1.95), 2.48,.075,GOLD_LIGHT)
torus('Deck enamel band', (0,0,1.70), 2.36,.07,OXBLOOD)
cylinder('Inlaid deck medallion', (0,0,1.965), 1.78,.055,IVORY,128,.025)
torus('Medallion gold border', (0,0,2.0), 1.67,.045,GOLD_LIGHT)

# Lotus petals are curved, thickened, subdivided high-poly surfaces, layered like a flying flower.
def petal_mesh(name, theta, length, base_r, max_width, base_z, lift, material, radial_steps=56, cross_steps=20, twist=0.0):
    direction = Vector((math.cos(theta), math.sin(theta), 0))
    side = Vector((-math.sin(theta), math.cos(theta), 0))
    verts, faces = [], []
    for j in range(radial_steps + 1):
        t = j / radial_steps
        # Narrow lotus point, broad shoulder, pointed swept tip.
        width = max_width * (math.sin(math.pi * t) ** 0.74) * (0.9 + 0.18 * t)
        distance = base_r + length * t
        center = direction * distance
        center_z = base_z + lift * t * t + .42 * math.sin(math.pi*t)
        for k in range(cross_steps + 1):
            u = -1 + 2 * k / cross_steps
            ridge = .2 * (1 - u*u) * math.sin(math.pi*t)
            curl = twist * u * t*t
            p = center + side * (u * width)
            verts.append((p.x, p.y, center_z + ridge + curl))
    for j in range(radial_steps):
        for k in range(cross_steps):
            a = j*(cross_steps+1)+k
            faces.append((a,a+1,a+cross_steps+2,a+cross_steps+1))
    mesh = bpy.data.meshes.new(name + ' high-density surface')
    mesh.from_pydata(verts, [], faces)
    mesh.materials.append(material)
    mesh.update()
    obj = bpy.data.objects.new(name,mesh)
    collection.objects.link(obj)
    for p in mesh.polygons: p.use_smooth=True
    solid = obj.modifiers.new('rolled petal edge and thickness','SOLIDIFY')
    solid.thickness = .11
    solid.offset = -.35
    sub = obj.modifiers.new('fine botanical curvature','SUBSURF')
    sub.levels = 1
    sub.render_levels = 2
    parent_root(obj)
    # Three raised chased-gold veins run from the crown toward the pointed tip.
    for vein_idx, u in enumerate((-.52, 0, .52)):
        points=[]
        for q in range(22):
            t=.1+.84*q/21
            w=max_width*(math.sin(math.pi*t)**.74)*(.9+.18*t)
            center=direction*(base_r+length*t)+side*(u*w)
            z=base_z+lift*t*t+.42*math.sin(math.pi*t)+.2*(1-u*u)*math.sin(math.pi*t)+.018
            points.append((center.x,center.y,z))
        curve_line(name+' | raised gold vein '+str(vein_idx+1),points,GOLD_LIGHT,.022 if length>4 else .016)
    return obj

for i in range(14):
    theta = math.tau*i/14 + math.pi/14
    petal_mesh('Outer lotus wing %02d'%i,theta,4.25,1.65,1.22,1.18,1.03,
               [COPPER,TEAL,GOLD,DARK][i%4],60,22, .12 if i%2 else -.1)
for i in range(12):
    theta = math.tau*i/12
    petal_mesh('Inner rising lotus blade %02d'%i,theta,2.8,1.12,.78,1.4,1.25,
               [GOLD,OXBLOOD,IVORY][i%3],48,18,.1)

# Radial petal-root guards and engraved jewel bosses around the deck rim.
for i in range(20):
    a=math.tau*i/20
    x,y=2.28*math.cos(a),2.28*math.sin(a)
    uv_sphere('Lotus root cabochon %02d'%i,(x,y,1.98),(.16,.16,.12),GOLD_LIGHT,24,16)
    uv_sphere('Enamel inset %02d'%i,(x,y,2.075),(.075,.075,.055),[OXBLOOD,TEAL,AMBER][i%3],24,12)

# Raised circular pavilion supports with carved capitals and decorative rail.
for i in range(16):
    a=math.tau*i/16
    x,y=2.02*math.cos(a),2.02*math.sin(a)
    cylinder('Pavilion pillar %02d'%i,(x,y,2.31),.085,.66,GOLD_LIGHT,32,.025)
    for z,r in ((2.04,.14),(2.12,.105),(2.52,.12),(2.61,.15)):
        torus('Pillar ring trim', (x,y,z),r,.024,GOLD)
    uv_sphere('Pillar jewel capital',(x,y,2.67),(.14,.14,.16),COPPER,24,16)
for z, rad in ((2.08,2.02),(2.58,2.02),(2.7,2.12)):
    torus('Pavilion continuous rail',(0,0,z),rad,.045,GOLD_LIGHT)

# Central temple-like onion dome, shaped as one smooth lathed shell with ornamental ribs.
profile=[(0,2.69),(.72,2.69),(1.14,2.73),(1.42,2.84),(1.62,3.03),(1.76,3.28),(1.82,3.57),(1.8,3.88),(1.7,4.17),(1.54,4.43),(1.34,4.66),(1.08,4.87),(.78,5.04),(.48,5.17),(.2,5.24),(0,5.26)]
lathe('Crown pavilion | bulbous gilded dome',profile,IVORY,160,2)
for z,r,thick,material in ((2.83,1.5,.07,GOLD_LIGHT),(3.02,1.66,.055,COPPER),(3.27,1.76,.045,GOLD_LIGHT),(4.02,1.75,.035,GOLD_LIGHT),(4.48,1.5,.04,COPPER),(4.78,1.2,.035,GOLD_LIGHT),(5.03,.78,.03,GOLD_LIGHT)):
    torus('Dome chased circumferential band',(0,0,z),r,thick,material)

# Repeating arched window plaques and vertical ribs articulate the dome like a royal shrine.
for i in range(24):
    a=math.tau*i/24
    r=1.76
    x,y=r*math.cos(a),r*math.sin(a)
    plaque=uv_sphere('Dome repoussé panel %02d'%i,(x,y,3.58),(.12,.07,.29),[OXBLOOD,TEAL,COPPER][i%3],24,20)
    plaque.rotation_euler[2]=a
    gem=uv_sphere('Dome jewel stud %02d'%i,(x*1.025,y*1.025,3.73),(.045,.04,.07),GOLD_LIGHT,20,12)
    gem.rotation_euler[2]=a
for i in range(32):
    a=math.tau*i/32
    pts=[]
    for q in range(22):
        z=3.05+q*(2.1/21)
        # Approximate the shell radius by a smooth dome envelope.
        t=(z-3.05)/2.1
        r=1.67*math.sqrt(max(.025,1-t*t))
        pts.append((r*math.cos(a),r*math.sin(a),z))
    curve_line('Dome longitudinal gold rib %02d'%i,pts,GOLD,.027)

# Lotus crown and finial above the dome.
cylinder('Spire lower lotus cup',(0,0,5.31),.42,.16,GOLD_LIGHT,96,.03)
torus('Spire beaded ring',(0,0,5.42),.34,.055,COPPER)
for i in range(12):
    a=math.tau*i/12
    p=uv_sphere('Finial lotus seed',(0.28*math.cos(a),.28*math.sin(a),5.55),(.13,.13,.3),GOLD_LIGHT,24,20)
    p.rotation_euler[1]=.3*math.cos(a);p.rotation_euler[0]=.3*math.sin(a)
uv_sphere('Crown amber orb',(0,0,5.74),(.21,.21,.28),AMBER,32,24)
lathe('Finial spear',( [(0,5.83),(.13,5.88),(.1,6.05),(.04,6.28),(0,6.48)] ),GOLD_LIGHT,64,1)

# Two passenger places are on the forward-open balcony. Empty transforms are exported for Unity seating.
def make_throne(name, x, y, z, seat_material):
    cylinder(name+' plinth',(x,y,z+.08),.48,.16,GOLD,64,.04)
    cylinder(name+' filigree foot',(x,y,z+.18),.39,.12,GOLD_LIGHT,64,.035)
    bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y,z+.46))
    seat=bpy.context.object;seat.dimensions=(.78,.72,.18);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    bevel=seat.modifiers.new('rounded throne upholstery','BEVEL');bevel.width=.12;bevel.segments=5
    seat.modifiers.new('soft throne normals','WEIGHTED_NORMAL')
    finish_obj(seat,name+' red cushion',seat_material)
    bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y+.28,z+.92))
    back=bpy.context.object;back.dimensions=(.82,.18,.95);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    bevel=back.modifiers.new('carved curved throne back','BEVEL');bevel.width=.18;bevel.segments=5
    back.modifiers.new('weighted throne normals','WEIGHTED_NORMAL')
    finish_obj(back,name+' carved back',GOLD)
    # Beaded crest above each chair.
    uv_sphere(name+' crest gem',(x,y+.16,z+1.46),(.16,.09,.22),AMBER,32,20)
    beam(name+' left arm',(x-.48,y,z+.56),(x-.48,y+.32,z+.72),.07,GOLD_LIGHT)
    beam(name+' right arm',(x+.48,y,z+.56),(x+.48,y+.32,z+.72),.07,GOLD_LIGHT)

make_throne('Ravana royal seat',.72,-2.10,1.96,OXBLOOD)
make_throne('Sita passenger seat',-.72,-2.10,1.96,TEAL)

# Passenger socket origins are exactly at foot level, yawed toward the craft's bow (-Y).
for name,x in (('PassengerSeatRavana',.72),('PassengerSeatSita',-.72)):
    seat=bpy.data.objects.new(name,None)
    collection.objects.link(seat)
    seat.parent=root
    seat.location=(x,-2.10,2.08)
    seat.rotation_euler[2]=math.pi
    seat.empty_display_type='ARROWS'
    seat.empty_display_size=.4

# Amber anti-gravity lotus lenses and radial lift vanes under the hull.
for i in range(8):
    a=math.tau*i/8
    x,y=1.18*math.cos(a),1.18*math.sin(a)
    uv_sphere('Amber levitation lens %02d'%i,(x,y,.37),(.3,.3,.12),AMBER,32,20)
    torus('Lens gold bezel %02d'%i,(x,y,.38),.27,.035,GOLD_LIGHT,48,12)
for i in range(12):
    a=math.tau*i/12
    p=uv_sphere('Underside lotus turbine vane %02d'%i,(.95*math.cos(a),.95*math.sin(a),.19),(.34,.13,.09),GOLD,24,16)
    p.rotation_euler[2]=a

# Structural canopy ribs under the central dome; red/teal alternation reads at gameplay distance.
for i in range(12):
    a=math.tau*i/12
    x,y=1.36*math.cos(a),1.36*math.sin(a)
    beam('Pavilion arch pier %02d'%i,(x,y,2.65),(x*.8,y*.8,3.35),.052,GOLD_LIGHT)

# No collision geometry: Unity will use simple gameplay colliders if needed.
# Set selection to this asset only for clean FBX export; keep the original Blender scene intact.
bpy.ops.object.select_all(action='DESELECT')
for obj in collection.objects:
    obj.select_set(True)
root.select_set(True)
bpy.context.view_layer.objects.active=root

fbx_path=str(OUT/'PushpakaVimana.fbx')
bpy.ops.export_scene.fbx(filepath=fbx_path,use_selection=True,object_types={'EMPTY','MESH'},
                         global_scale=1.0,apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z',axis_up='Y',use_mesh_modifiers=True,
                         mesh_smooth_type='FACE',use_custom_props=True,
                         add_leaf_bones=False,bake_anim=False,path_mode='AUTO')
# Keep a separate editable Blender source file without changing the user's active .blend path.
blend_path=str(OUT/'PushpakaVimana_source.blend')
user_scene=bpy.context.window.scene
source_scene=bpy.data.scenes.new('Pushpaka Vimana Source')
source_scene.collection.children.link(collection)
bpy.context.window.scene=source_scene
bpy.ops.wm.save_as_mainfile(filepath=blend_path,copy=True)
bpy.context.window.scene=user_scene
bpy.data.scenes.remove(source_scene)

# Make a compact runtime FBX from evaluated high-poly geometry. The editable Blender source
# and PushpakaVimana.fbx above retain the full-detail sculpt. This export joins by material,
# reducing draw calls, then decimates to a mobile-friendly hero-asset budget.
mobile_collection=bpy.data.collections.new('Pushpaka_Vimana_Mobile_Export_TEMP')
bpy.context.scene.collection.children.link(mobile_collection)
mobile_root=bpy.data.objects.new('Pushpaka_Vimana_Mobile',None)
mobile_collection.objects.link(mobile_root)
mobile_root.empty_display_type='CIRCLE'
object_map={root:mobile_root}
originals=list(collection.objects)
for src in originals:
    if src==root: continue
    dup=src.copy()
    if src.data: dup.data=src.data.copy()
    mobile_collection.objects.link(dup)
    object_map[src]=dup
for src,dup in list(object_map.items()):
    if src==root: continue
    dup.parent=object_map.get(src.parent,mobile_root)
    dup.matrix_world=src.matrix_world.copy()

# Convert duplicated curves and apply high-poly modifiers only on the runtime copy.
for dup in list(mobile_collection.objects):
    if dup==mobile_root or dup.type=='EMPTY': continue
    bpy.ops.object.select_all(action='DESELECT')
    dup.select_set(True)
    bpy.context.view_layer.objects.active=dup
    if dup.type!='MESH':
        bpy.ops.object.convert(target='MESH')
        dup=bpy.context.object
    else:
        bpy.ops.object.convert(target='MESH')
        dup=bpy.context.object
    dup.parent=mobile_root if dup.parent is None else dup.parent

# Group geometry under the same material into a small number of renderers.
material_groups={}
for obj in list(mobile_collection.objects):
    if obj==mobile_root or obj.type=='EMPTY' or obj.type!='MESH': continue
    material=obj.data.materials[0] if obj.data.materials else None
    key=material.name if material else 'Unassigned'
    material_groups.setdefault(key,[]).append(obj)
for key,objects in material_groups.items():
    if not objects: continue
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects: obj.select_set(True)
    active=objects[0]
    bpy.context.view_layer.objects.active=active
    if len(objects)>1: bpy.ops.object.join()
    active=bpy.context.object
    active.name='Vimana_Mobile_'+key.replace(' ','_').replace('|','')
    # A ratio of 0.12 retains the outer leaf profile and architectural silhouette while
    # keeping the runtime hero mesh near a mobile-friendly 120k triangle budget.
    dec=active.modifiers.new('mobile hero detail reduction','DECIMATE')
    dec.decimate_type='COLLAPSE'
    dec.ratio=.12
    dec.use_collapse_triangulate=True
    dec.use_symmetry=False
    active.parent=mobile_root
    active.matrix_parent_inverse=mobile_root.matrix_world.inverted()

bpy.ops.object.select_all(action='DESELECT')
for obj in mobile_collection.objects: obj.select_set(True)
bpy.context.view_layer.objects.active=mobile_root
mobile_path=str(OUT/'PushpakaVimana_Mobile.fbx')
bpy.ops.export_scene.fbx(filepath=mobile_path,use_selection=True,object_types={'EMPTY','MESH'},
                         global_scale=1.0,apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z',axis_up='Y',use_mesh_modifiers=True,
                         mesh_smooth_type='FACE',use_custom_props=True,
                         add_leaf_bones=False,bake_anim=False,path_mode='AUTO')
mobile_tris=0
for obj in mobile_collection.objects:
    if obj.type=='MESH':
        ev=obj.evaluated_get(bpy.context.evaluated_depsgraph_get()); me=ev.to_mesh()
        mobile_tris+=sum(len(p.vertices)-2 for p in me.polygons);ev.to_mesh_clear()
# Remove temporary export duplicates; leave only the original high-detail collection in Blender.
for obj in list(mobile_collection.objects): bpy.data.objects.remove(obj,do_unlink=True)
bpy.data.collections.remove(mobile_collection)

mesh_objects=[o for o in collection.objects if o.type=='MESH']
poly_count=sum(len(o.data.polygons) for o in mesh_objects)
print('PUSHPAKA_EXPORT',fbx_path)
print('BLEND_SOURCE',blend_path)
print('MOBILE_EXPORT',mobile_path,'MOBILE_TRIANGLES',mobile_tris)
print('MESH_OBJECTS',len(mesh_objects),'POLYGONS_BASE',poly_count,'OBJECTS_TOTAL',len(collection.objects))
print('SEATS',bpy.data.objects.get('PassengerSeatRavana') is not None,bpy.data.objects.get('PassengerSeatSita') is not None)
