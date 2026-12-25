"""Generate the portable roadside shrine in a fresh Blender background process."""
import bpy
from math import pi, cos, sin
from pathlib import Path
bpy.ops.wm.read_factory_settings(use_empty=True)
out=Path(__file__).resolve().parents[1]/'Assets/Resources/Recovery'
out.mkdir(exist_ok=True,parents=True)
def mat(label,c):
    m=bpy.data.materials.new(label); m.diffuse_color=(*c,1);return m
stone=mat('Jade',(.025,.14,.11));gold=mat('Gold',(.98,.55,.096));pink=mat('Lotus',(.85,.14,.28))
def lathe(z,r,h,ma,top=None,x=0,y=0,n=32):
    bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=r,radius2=r if top is None else top,depth=h,location=(x,y,z+h/2))
    bpy.context.object.data.materials.append(ma)
def petal(x,y,z,w,d,h,ma,a=0,b=0):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=10,ring_count=6,location=(x,y,z))
    ob=bpy.context.object;ob.scale=w,d,h;ob.rotation_euler=(0,b,a);ob.data.materials.append(ma)
    for f in ob.data.polygons:f.use_smooth=True
for z,r,h,t,m in [(0,1,.14,.96,stone),(.14,.97,.045,.96,gold),(.185,.91,.16,.72,stone),(.345,.77,.046,.76,gold),(.39,.67,.2,.41,stone),(.59,.44,.062,.47,gold),(.65,.44,.16,.65,stone),(.81,.66,.04,.65,gold)]:
    lathe(z,r,h,m,t,n=12)
for i in range(12):
    a=i*pi/6;c=cos(a);s=sin(a)
    petal(.5*c,.5*s,.52,.08,.09,.19,gold,a,-.52)
    petal(.32*c,.32*s,.99,.1,.1,.245,pink,a,1.04)
    petal(.18*c,.18*s,1.04,.075,.072,.212,gold,a,.65)
    if i%2==0:
        lathe(.18,.047,.22,gold,.042,.804*c,.804*s,10)
        lathe(.4,.054,.084,gold,.125,.804*c,.804*s,12)
for r,d,m in [(.69,.058,stone),(.64,.017,gold),(.75,.019,gold)]:
    bpy.ops.mesh.primitive_torus_add(major_radius=r,minor_radius=d,major_segments=48,minor_segments=8,location=(0,.32,1.52),rotation=(pi/2,0,0))
    bpy.context.object.data.materials.append(m)
for i in range(21):
    a=i*pi/20
    petal(.79*cos(a),.32,1.52+.79*sin(a),.045,.044,.108 if i%2 else .154,gold,0,pi/2-a)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.join()
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
bpy.context.object.name='LotusSanctuary'
bpy.ops.export_scene.fbx(filepath=str(out/'LotusSanctuary.fbx'),bake_space_transform=True,axis_forward='-Z',axis_up='Y',bake_anim=False)
