"""Run in a fresh background Blender. Bone-local regalia for the Rakshasa rig."""
import bpy, math
from mathutils import Vector
from pathlib import Path
from math import pi,sin,cos
out=Path(__file__).resolve().parents[1]/'Assets/Resources/Vanguard'
out.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
def add(o,mat):
    o.data.materials.append(mats[mat])
    for p in o.data.polygons:p.use_smooth=True
    parts.append(o)

def oval(x,y,z,w,d,h,m=0,tilt=0,n=16):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=n, ring_count=8,location=(x,-y,z))
    o=bpy.context.object
    o.scale=w,d,h
    o.rotation_euler.y=tilt
    add(o,m)

def horn(points,m):
    # Parallel rings along swept, tapered profiles.
    vs=[];fs=[];n=10
    path=[Vector((x,-y,z)) for x,y,z,r in points]
    for i,p in enumerate(path):
        axis=(path[min(i+1,len(path)-1)]-path[max(0,i-1)]).normalized()
        a=axis.cross(Vector((0,1,0))).normalized()
        b=axis.cross(a)
        for j in range(n):
            t=2*pi*j/n
            vs.append(p+points[i][3]*(a*cos(t)+b*sin(t)))
            if i:
                u=i*n+j;v=i*n+(j+1)%n
                fs.append((u-n,v-n,v,u))
    fs.extend([tuple(reversed(range(n))),tuple(range(len(vs)-n,len(vs)))])
    mesh=bpy.data.meshes.new('Flute');mesh.from_pydata(vs,[],fs);mesh.update()
    o=bpy.data.objects.new('Flute',mesh);bpy.context.collection.objects.link(o);add(o,m)

def join(label):
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts:o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0]
    bpy.ops.object.join()
    o=bpy.context.object;o.name=label
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    parts.clear()
    return o

for k,(name,tone) in enumerate([('Ember',(1,.12,.015)),('Veil',(.50,.08,1)),('Bastion',(.03,.95,.72))]):
    parts=[];mats=[]
    for tag,rgb in [('Obsidian',(.036,.021,.062)),('Filigree',(.89,.43,.072)),('Jewel',tone)]:
        m=bpy.data.materials.new(name+tag);m.diffuse_color=(*rgb,1);mats.append(m)
    # Faceplate, nested brow ridges, cheek guards, tusks and crest.
    oval(0,.101,.122,.152,.094,.16)
    for s in [-1,1]:
        oval(.073*s,.178,.13,.062,.016,.015,2,-s*.29)
        oval(.078*s,.171,.165,.089,.022,.021,1,-s*.32)
        oval(.106*s,.141,.066,.034,.031,.091,1,s*.41)
        horn([(s*.06,.175,.03,.019),(s*.067,.21,.06,.013),(s*.081,.221,.105,.001)],1)
        for i in range(3):
            a=.135+.018*i
            horn([(s*.125,.039,.094+.046*i,.042),(s*a*1.34,.028,.13+.057*i,.032),
                  (s*a*1.65,-.07,.16+.073*i,.001)],(i+1)%2)
        # Curved ram horns, swept blades, or elephant tusks
        profile=[[(.11,.035,.221,.057),(.215,.02,.256,.046),(.30,.06,.35,.03),(.28,.096,.444,.016),(.213,.11,.5,.001)],
                 [(.10,.006,.23,.04),(.20,-.08,.38,.03),(.22,-.27,.5,.001)],
                 [(.13,.08,.195,.068),(.23,.08,.15,.052),(.31,.11,.196,.046),(.36,.14,.32,.02),(.33,.18,.39,.001)]][k]
        horn([(s*x,y,z,r) for x,y,z,r in profile],1)
    for i in range(-3,4):
        h=(.46,.55,.405)[k]-.046*abs(i)
        horn([(i*.038,.13,.187,.034),(i*.043,.1,.29,.029),(i*.06,-.03,h,.001)],1 if i%2==0 else 0)
        oval(i*.039,.164-.004*abs(i),.226,.014,.014,.023,2)
    oval(0,.186,.173,.031,.027,.056,1)
    oval(0,.21,.185,.018,.014,.029,2)
    mask=join(name+'Mask')
    for s in [-1,1]:
        for i in range(3):
            x=s*(.258+.038*i);z=.09-i*.044
            oval(x,0,z,.169,.198,.102,0,-s*.26)
            oval(x,0,z-.019,.176,.204,.092,1,-s*.26)
        for i in range([3,5,4][k]):
            x=.185+.047*i
            horn([(s*x,.012,.132,.045),(s*x*1.23,-.032,.223,.028),
                  (s*x*(1.32+.1*k),-.08,.24+(.08 if k==1 else .038)*i,.001)],1 if i%2 else 2)
        for i in range(7):
            oval(s*(.19+.03*i),.194-.004*(i-3)**2,.087-.007*i,.012,.012,.012,2,n=8)
        horn([(s*.224,.126,.081,.043),(s*.121,.20,-.012,.028),(0,.217,-.094,.014)],1)
    oval(0,.212,-.074,.062,.033,.079,1)
    oval(0,.243,-.074,.036,.02,.049,2)
    chest=join(name+'Mantle')
    mask.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,bake_space_transform=True,
        axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False)
    bpy.ops.object.delete()
