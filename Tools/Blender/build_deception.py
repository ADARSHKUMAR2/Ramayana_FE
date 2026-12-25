"""Run with Blender --background --factory-startup --python Tools/Blender/build_deception.py."""
import os, sys, math
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(__file__))
import bpy
from mathutils import Vector
import build_jatayu_eagle as eagle

out = os.path.join(eagle.PROJECT, "Assets", "Resources", "Deception")
scene = bpy.context.scene

def node(collection, name, position, parent=None, mesh=None):
    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    obj.parent = parent
    obj.location = position
    return obj

def export(parts, name):
    group = bpy.data.collections.new(name)
    scene.collection.children.link(group)
    root = node(group, name, (0,0,0))
    for part, (pivot, buffers) in parts.items():
        joint = node(group, part, pivot, root)
        for material in sorted({k[1] for k in buffers}):
            mesh = eagle.joined_mobile_mesh(material, buffers)
            node(group, part + ' ' + material.split('|')[-1].strip(), -Vector(pivot), joint, mesh)
    bpy.context.view_layer.update()
    eagle.export_fbx(group, os.path.join(out, name + ".fbx"))

source = bpy.data.collections.new('Source')
scene.collection.children.link(source)
eagle.build_geometry(source, node(source,'Root',(0,0,0)))
parts = {'Body': ((0,0,0),{}), 'Fan': ((0,-.91,1.2),{}), 'Claws': ((0,.48,1),{}),
         'Port': ((-.4,0,1.56),{}), 'Starboard': ((.4,0,1.56),{})}
for key, buf in eagle.BUFFERS.items():
    group = key[0]
    if group.startswith('Wing') or group.endswith('Flight'):
        for part, sign in [('Port',-1),('Starboard',1)]:
            half = eagle.MeshBuffer()
            idx = {}
            for face in buf.faces:
                if sum(buf.vertices[i][0] for i in face)*sign <= 0:
                    continue
                for i in face:
                    if i not in idx:
                        idx[i] = len(half.vertices)
                        half.vertices.append(buf.vertices[i])
                half.faces.append(tuple(idx[i] for i in face))
            parts[part][1][key] = half
    else:
        part = 'Fan' if group=='TailFan' else 'Claws' if group in ('ScaledTarsus','LegScales','FootPad','Toe','CurvedTalon','RearToe','RearTalon') else 'Body'
        parts[part][1][key] = buf
export(parts, 'SkyKing')

eagle.BUFFERS.clear()
gold = eagle.material('MarichaGold',(.95,.46,.06),.28,.68)
night = eagle.material('Obsidian',(.068,.029,.115),.37,.35)
for s in [-1,1]:
    def horn(path, widths):
        eagle.add_tube('Crown',[(x*s,y,z) for x,y,z in path],widths,gold,9)
    horn([(0,-.105,.15),(.11,0,.17),(.2,.03,.28),(.28,.11,.45),(.24,.16,.57)],[.022,.044,.035,.02,.001])
    horn([(.19,.03,.27),(.15,-.04,.36),(.16,-.07,.44)],[.022,.014,.001])
    horn([(.26,.10,.43),(.35,.06,.47),(.39,.05,.54)],[.018,.012,.001])
    for i in range(4):
        eagle.add_ellipsoid('Mantle',(s*(.16+.04*i),0,.07-i*.034),(.137,.195-i*.012,.058),night,16,8)
        eagle.add_tube('Mantle',[(s*(.18+i*.04),-.18+i*.01,.07-i*.034),(s*(.29+i*.04),0,.07-i*.034),(s*(.18+i*.04),.18-i*.01,.07-i*.034)],[.009]*3,gold,8)
    for i in range(5):
        x=s*(.035+i*.049)
        eagle.add_tube('Mantle',[(x,.14,.12),(x,.23,-.22),(x*1.4,.32,-.54),(x*1.6,.39,-.77+.095*math.sin(i*4))],[.034,.042,.036,.001],gold,8)
export({p:((0,0,0),{k:v for k,v in eagle.BUFFERS.items() if k[0]==p}) for p in ['Crown','Mantle']},'Maricha')
