"""Golden Lanka • Phase 1. Run with Blender --background --factory-startup --python
Tools/Lanka/generate_prototype.py -- [--render approach gate detail] [--width 1440] [--samples 12].
All distances in metres. Local front is -Y. Does not import or edit any chapter.
"""
import argparse
from math import pi, sin, cos, sqrt, radians
from pathlib import Path
import random
import sys

import bpy
from mathutils import Vector, Matrix, Euler

if not bpy.app.background:
    raise RuntimeError("Run as a background build so an open artist file is never replaced.")
args = argparse.ArgumentParser()
args.add_argument("--render", nargs="*", default=[])
args.add_argument("--width", type=int, default=1440)
args.add_argument("--samples", type=int, default=12)
args = args.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
ROOT = Path(__file__).resolve().parents[2] / '3DExports/Lanka'
for sub in ('Blender','Previews'):
    (ROOT / sub).mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.name = 'Lanka • The Crown Gate'
bpy.context.preferences.filepaths.save_version = 0
rng = random.Random(108)
V = Vector
tau = 2*pi

def collection(name):
    c=bpy.data.collections.new(name)
    scene.collection.children.link(c)
    return c

palace=collection('01 • Vimana | royal tower')
gate=collection('02 • Gaja Dvara | gateway')
columns=collection('03 • Lotus columns | linked shafts')
guards=collection('04 • Gaja | stone elephants')
stage=collection('05 • Preview only | approach & landscape')
rig=collection('06 • Preview only | light & lenses')

def rgb(h):
    return tuple(((int(h[i:i+2],16)/255+.055)/1.055)**2.4 for i in (0,2,4))+(1,)
def mat(name,h,metal=0.,rough=.55,grain=.0,scale=3.,glow=0.):
    m=bpy.data.materials.new("LK • "+name)
    m.diffuse_color=rgb(h)
    nodes=m.node_tree.nodes
    link=m.node_tree.links.new
    bs=next(n for n in nodes if n.type=='BSDF_PRINCIPLED')
    bs.inputs['Base Color'].default_value=rgb(h)
    bs.inputs['Metallic'].default_value=metal
    bs.inputs['Roughness'].default_value=rough
    if glow:
        bs.inputs['Emission Color'].default_value=rgb(h)
        bs.inputs['Emission Strength'].default_value=glow
    if grain:
        tc=nodes.new('ShaderNodeTexCoord');tc.location=(-1000,0)
        noise=nodes.new('ShaderNodeTexNoise');noise.location=(-800,0)
        noise.inputs['Scale'].default_value=scale
        noise.inputs['Detail'].default_value=4.
        link(tc.outputs['Object'],noise.inputs['Vector'])
        ramp=nodes.new('ShaderNodeValToRGB');ramp.location=(-560,100)
        for el,k,p in zip(ramp.color_ramp.elements,[1-grain,1+grain],[.22,.78]):
            el.color=tuple(min(1,c*k) for c in rgb(h)[:3])+(1,)
            el.position=p
        link(noise.outputs['Fac'],ramp.inputs[0]);link(ramp.outputs[0],bs.inputs['Base Color'])
        bump=nodes.new('ShaderNodeBump');bump.location=(-300,-180)
        bump.inputs['Strength'].default_value=.32
        bump.inputs['Distance'].default_value=.035 if metal<.5 else .009
        link(noise.outputs['Fac'],bump.inputs['Height']);link(bump.outputs[0],bs.inputs['Normal'])
    return m

gold=mat('Antique gold','C9A34E',.74,.32,.32,4)
edge=mat('Burnished rim','F0C878',.78,.245,.18,6)
bronze=mat('Chased bronze','996125',.62,.44,.35)
basalt=mat('Black stone','26252B',.09,.42,.48,2.5)
slate=mat('Blue basalt','47434A',.13,.48,.45,3)
sand=mat('Sandstone','D5C3A0',.02,.61,.43,2.8)
ochre=mat('Honey stone','B78044',.14,.54,.38)
red=mat('Royal red','791E29',0,.75,.28,8)
ivory=mat('Ivory','FCE3B5',0,.38)
dark=mat('Shadowed teak','271710',.05,.6)
leaf=mat('Forest green','244B38',0,.7,.4,3)
lime=mat('Sunlit frond','678047',0,.65)
light=mat('Lamp flame','FF9941',0,.4,glow=6)
water=mat('Lagoon','1A777C',.28,.22,.17,1.1)
hill=mat('Distant headland','637A7E',0,.97,.24,.35)
stone=mat('Graphite elephant','585153',.1,.48,.33,5)

# Each reusable module is a mesh with shared material slots. Geometry is
# assembled in memory to avoid one Blender object per bead or chisel cut.
class Part:
    def __init__(self):
        self.v=[]; self.f=[]; self.mi=[]; self.s=[]; self.m=[]
    def add(self,vertices,faces,material,smooth=False):
        base=len(self.v)
        if material not in self.m:self.m.append(material)
        idx=self.m.index(material)
        self.v.extend(vertices)
        for f in faces:
            self.f.append(tuple(base+i for i in f));self.mi.append(idx);self.s.append(smooth)
    def mesh(self,name):
        me=bpy.data.meshes.new(name)
        me.from_pydata(self.v,[],self.f)
        for m in self.m:me.materials.append(m)
        me.polygons.foreach_set('material_index',self.mi)
        me.polygons.foreach_set('use_smooth',self.s)
        me.update()
        if me.validate(verbose=False):print('Mesh validation adjusted',name)
        return me

def put(me,col,xyz=(0,0,0),rot=0,size=1,name=None):
    ob=bpy.data.objects.new(name or me.name,me)
    col.objects.link(ob);ob.location=xyz
    ob.rotation_euler=(0,0,rot) if isinstance(rot,(float,int)) else rot
    ob.scale=(size,)*3 if isinstance(size,(int,float)) else size
    return ob

def loft(b,rings,m,smooth=False,caps=True):
    n=len(rings[0]); a=n*(len(rings)-1)
    faces=[(i+j,i+(j+1)%n,i+(j+1)%n+n,i+j+n) for i in range(0,a,n) for j in range(n)]
    if caps: faces.extend([tuple(reversed(range(n))),tuple(range(a,a+n))])
    b.add([v for row in rings for v in row],faces,m,smooth)

def rect(b,x,y,w,d,profile,m,cut=.045):
    rings=[]
    for z,extra in profile:
        a=w/2+extra;c=d/2+extra;k=min(cut,a*.48,c*.48)
        rings.append([(x+u,y+v,z) for u,v in [(-a+k,-c),(a-k,-c),(a,-c+k),(a,c-k),(a-k,c),(-a+k,c),(-a,c-k),(-a,-c+k)]])
    loft(b,rings,m)

def block(b,x,y,z,w,d,h,m,k=.04):
    if k==0:
        loft(b,[[(x+u*w,y+v*d,t) for u,v in ((-.5,-.5),(.5,-.5),(.5,.5),(-.5,.5))] for t in (z,z+h)],m)
        return
    e=min(w*.11,d*.11,h*.18,k)
    rect(b,x,y,w,d,[(z,-e),(z+e,0),(z+h-e,0),(z+h,-e)],m,k)

def turn(b,x,y,profile,m,n=24,flute=0):
    rings=[]
    for z,r in profile:
        rings.append([(x+cos(i*tau/n)*r*(1-flute*(i%2)),y+sin(i*tau/n)*r*(1-flute*(i%2)),z) for i in range(n)])
    loft(b,rings,m,not flute)

def ball(b,pos,r,m,n=12,h=8,rot=None):
    R=Euler(rot).to_matrix() if rot else Matrix.Identity(3)
    rings=[]
    for j in range(h+1):
        p=(j/h-.5)*(pi-.025)
        rings.append([V(pos)+R@V((r[0]*cos(p)*cos(tau*i/n),r[1]*cos(p)*sin(tau*i/n),r[2]*sin(p))) for i in range(n)])
    loft(b,rings,m,True)

def tube(b,pts,r,m,n=8):
    p=list(map(V,pts)); rings=[]; u=None
    for j,c in enumerate(p):
        t=(p[min(j+1,len(p)-1)]-p[max(j-1,0)]).normalized()
        if u is None:u=t.orthogonal().normalized()
        u=(u-t*u.dot(t)).normalized(); v=t.cross(u)
        rad=r[j] if isinstance(r,(list,tuple)) else r
        rings.append([c+rad*(u*cos(i*tau/n)+v*sin(i*tau/n)) for i in range(n)])
    loft(b,rings,m,True)

def disc(b,x,y,z,r,m,n=16):
    tube(b,[(x,y+.035,z),(x,y-.025,z),(x,y-.05,z)],[r,r,r*.86],m,n)

def flower(b,x,y,z,r,n=10):
    disc(b,x,y,z,r,bronze,24)
    for i in range(n):
        a=tau*i/n
        ball(b,(x+sin(a)*r*.56,y-.052,z+cos(a)*r*.56),(r*.127,r*.12,r*.37),edge,6,4,(0,a,0))
    disc(b,x,y-.078,z,r*.24,gold)

def strip(b,outer,inner,y,depth,m):
    # Continuous archivolt with a genuine open centre, front faces toward -Y.
    v=[(x,t,z) for pair in zip(outer,inner) for t in [y,y+depth] for x,z in pair]
    f=[]
    for i in range(0,len(v)-4,4):
        for a,c in [(0,1),(1,3),(3,2),(2,0)]: f.append((i+a,i+c,i+4+c,i+4+a))
    f.extend([(0,2,3,1),tuple(len(v)-4+i for i in (0,1,3,2))])
    b.add(v,[face[::-1] for face in f],m)

def arc(r,h,spring,lobes=9,N=72,x=0):
    return [(x+r*cos(pi*i/N)*(1-.045*sin(lobes*pi*i/N)**2),spring+h*sin(pi*i/N)*(1-.06*sin(lobes*pi*i/N)**2)) for i in range(N+1)]

# The full-size linked pillar has a square foot, a 16-flute shaft, a lotus
# bell and corbelled capital. Origin is the centre of the stone foot.
def column():
    b=Part()
    block(b,0,0,0,1.65,1.65,.24,slate)
    rect(b,0,0,1.24,1.24,[(.22,.16),(.32,.16),(.46,0),(1.16,0),(1.28,.16),(1.36,.16)],bronze)
    block(b,0,-.62,.47,1.02,.06,.67,basalt)
    flower(b,0,-.66,.81,.31)
    turn(b,0,0,[(1.35,.73),(1.43,.73),(1.5,.57),(1.65,.66),(1.76,.53)],gold)
    turn(b,0,0,[(1.7,.52),(2,.48),(4.97,.423),(5.32,.51)],basalt,32,.09)
    for z,r in [(1.48,.64),(1.83,.55),(2.04,.5),(4.91,.46),(5.09,.5),(5.29,.54),(5.98,.79)]:
        turn(b,0,0,[(z-.05,r-.035),(z-.027,r),(z+.04,r),(z+.069,r-.035)],edge)
    turn(b,0,0,[(5.27,.5),(5.42,.68),(5.58,.76),(5.68,.74),(5.89,.62),(6.04,.88)],bronze)
    for i in range(16):
        a=tau*i/16
        ball(b,(.69*cos(a),.69*sin(a),5.62),(.12,.117,.32),gold,7,5,(0,.16,a))
    rect(b,0,0,1.44,1.44,[(6,0),(6.14,.19),(6.27,.18),(6.31,.06),(6.47,.34),(6.6,.34)],gold)
    for s in [-1,1]:
        tube(b,[(s*.51,0,5.72),(s*.88,0,5.83),(s*1.18,0,6.17),(s*1.44,0,6.37)],[.19,.24,.19,.1],bronze)
        disc(b,s*1.12,-.17,6.14,.19,edge)
    return b.mesh('Padma • fluted pillar 6.60 m')
pillar=column()

def shikhara():
    b=Part()
    turn(b,0,0,[(0,1.04),(.08,1.1),(.16,.98),(.24,.87),(.32,.9)],bronze,32)
    profile=[(.3,.91),(.39,1),(.55,.99),(.76,.93),(.96,.83),(1.14,.66),(1.3,.39),(1.42,.18)]
    turn(b,0,0,profile,gold,48)
    for i in range(24):
        a=tau*i/24
        tube(b,[(r*cos(a),r*sin(a),z) for z,r in profile],[.02,.034,.036,.036,.034,.03,.022,.012],edge,6)
        a+=pi/24
        tube(b,[(r*cos(a),r*sin(a),z) for z,r in [(.96,.35),(1.017,.54),(.96,.75),(.91,.84)]],[.046,.092,.053,.004],gold,6)
    turn(b,0,0,[(1.35,.25),(1.4,.29),(1.46,.23),(1.51,.13),(1.57,.21),(1.68,.19),(1.75,.09),(1.82,.085),(2.07,.009)],edge)
    return b.mesh('Ribbed lotus crown • kalasha')
dome=shikhara()
def small_crown():
    b=Part()
    turn(b,0,0,[(0,1.04),(.13,1.1),(.27,.87),(.35,1.0)],bronze,16)
    turn(b,0,0,[(.34,1.01),(.61,1),(.95,.85),(1.21,.58),(1.4,.19)],gold,24,.054)
    turn(b,0,0,[(1.38,.22),(1.45,.26),(1.56,.14),(1.67,.19),(2.07,.01)],edge,10)
    return b.mesh('Lotus crown • small terrace version')
bud=small_crown()
def shrine_bay():
    b=Part()
    block(b,0,0,0,2.44,.38,3.3,ochre,0)
    block(b,0,-.201,.19,1.62,.09,2.56,dark,0)
    for s in (-1,1):
        block(b,s*.98,-.27,.06,.32,.43,2.97,gold,0)
        for z in [.25,2.05,2.74]:block(b,s*.98,-.28,z,.45,.55,.14,edge,0)
    for i in range(-2,3):
        block(b,i*.24,-.264,.38,.044,.05,1.48,bronze,0)
    for a in (.69,1.22,1.76):
        block(b,0,-.28,a,1.31,.04,.04,bronze,0)
    strip(b,arc(.91,1.11,1.85,5,20),arc(.72,.91,1.85,5,20),-.53,.27,gold)
    for s in (-1,1): block(b,s*.8,-.375,.16,.2,.31,1.72,gold,0)
    disc(b,0,-.3,2.18,.245,bronze,8)
    block(b,0,-.29,.05,2.34,.76,.21,edge,0)
    rect(b,0,-.26,2.15,.56,[(2.94,0),(3.16,.22),(3.25,.22)],gold)
    return b.mesh('Kudu • recessed lattice bay')
bay=shrine_bay()
def place_ring(me,col,cx,cy,z,r,count,pitch,size):
    for j in range(4):
        a=j*pi/2
        for i in range(count):
            u=(i-(count-1)*.5)*pitch
            if j==0 and count in (11,9) and abs(u)<3.5:continue
            put(me,col,(cx+u*cos(a)+r*sin(a),cy+u*sin(a)-r*cos(a),z),a,size)

def cornice(b,w,z,m=gold):
    rect(b,0,0,w,w,[(z,.0),(z+.2,.12),(z+.33,.36),(z+.51,.42),(z+.68,.92),(z+.79,.92),(z+1,.2)],m,.23)
    rect(b,0,0,w,w,[(z+.67,.935),(z+.75,.935)],edge)
    rect(b,0,0,w,w,[(z+.17,.14),(z+.22,.16)],bronze)

def tower():
    b=Part()
    for level,count in enumerate([11,9,7,5,3]):
        z=level*4.28;w=count*2.44
        block(b,0,0,z,w,w,3.33,ochre if level else basalt,.23)
        cornice(b,w,z+3.28)
        place_ring(bay,palace,0,17,5+z,w*.5+.1,count,2.44,1)
        if level<4:
            for x in [-1,1]:
                for y in [-1,1]:
                    put(bud,palace,(x*(w/2-.65),17+y*(w/2-.65),5+z+4.25),size=.91)
        for j in range(4):
            a=j*pi/2
            for k in range(count*2):
                u=(k-count+.5)*1.22;r=w/2+.36
                turn(b,u*cos(a)+r*sin(a),u*sin(a)-r*cos(a),[(z+4.22,.15),(z+4.42,.18),(z+4.68,.025)],edge,8)
    turn(b,0,0,[(21.37,4.24),(21.8,4.1),(22.04,3.51),(23.1,3.51),(23.38,4.24)],bronze,32)
    for j in range(32):
        a=j*tau/32
        turn(b,3.53*sin(a),3.53*cos(a),[(21.87,.2),(23.16,.17)],gold,8)
    put(b.mesh('Vimana • five receding talas'),palace,(0,17,5))
    put(dome,palace,(0,17,28.32),size=4.05)
    # Paired subsidiary shrines leave a clear central silhouette.
    b=Part()
    for j,w in enumerate((5.8,4.2,3.1)):
        z=3.28*j
        block(b,0,0,z,w,w,2.34,ochre,.25)
        cornice(b,w,z+2.3)
        for s in [-1,1]:
            for k in [-1,1]:
                turn(b,s*(w/2-.3),k*(w/2-.3),[(z,.4),(z+.3,.35),(z+2,.24),(z+2.31,.44)],edge,12)
        block(b,0,-w/2,z+.12,w*.39,.15,1.9,dark)
        strip(b,arc(.84,.76,z+1.34,5,20),arc(.66,.59,z+1.34,5,20),-w*.5-.24,.24,gold)
    sp=b.mesh('Satellite shrine • three talas')
    for s in [-1,1]:
        for y,h in [(9,1.28),(25,1.06)]:
            put(sp,palace,(s*15.6,y,5),size=h)
            put(dome,palace,(s*15.6,y,5+h*9.85),size=h*1.91)
    b=Part()
    block(b,0,17,-.15,41,34,4.95,slate,.55)
    for z in (.2,1,3.94,4.6):block(b,0,17,z,41.6,34.4,.4,bronze if z<4 else sand)
    for i in range(25):
        y=-9.1+.385*i
        block(b,0,y,0,12.4-i*.09,.399,(i+1)*.2,sand)
        block(b,0,y,i*.2,3.64,.405,.212,red,.006)
        for s in [-1,1]:
            block(b,s*1.71,y,i*.2,.054,.412,.22,gold,.005)
            block(b,s*(6.1-i*.045),y,i*.2,.52,.42,.63,bronze)
    block(b,0,1.48,5,3.65,2.65,.022,red)
    put(b.mesh('Raised court • stair and plinth'),palace)
tower()

def portal():
    b=Part()
    block(b,0,0,0,7.46,3.6,7.63,bronze,.23)
    block(b,0,-1.84,0,5.91,.28,6.95,basalt)
    for s in (-1,1):
        block(b,s*1.093,-2,0,2.161,.16,5.39,dark)
        for k in range(4):
            for j in range(2):
                x=s*(.586+.995*j);z=.24+1.25*k
                block(b,x,-2.09,z,.962,.081,1.2,bronze)
                block(b,x,-2.14,z+.08,.815,.04,1.032,dark)
                disc(b,x,-2.18,z+.61,.137,gold)
        for x in (.05,2.19,2.39):
            block(b,x*s,-2.18,0,.108,.14,5.52,edge)
        put(pillar,palace,(s*3.07,.67,5),size=1.02)
    strip(b,arc(3.15,2.43,5.14),arc(2.3,1.72,5.14),-2.57,.74,gold)
    strip(b,arc(2.98,2.28,5.14),arc(2.61,1.994,5.14),-2.62,.13,bronze)
    for i in range(3):
        block(b,0,-.35,7.54+.28*i,8.54-.62*i,5.27-.52*i,.28,edge if i!=1 else bronze)
    flower(b,0,-2.67,6.79,.61)
    flower(b,0,-2.23,2.73,.56)
    for x in (-3.34,3.34):
        put(bud,palace,(x,1.49,13.13),size=.81)
    put(b.mesh('Maha Dvara • paired teak doors'),palace,(0,3.16,5))
portal()

def crest():
    # Raised, pointed kudu on the upper balcony with ten radiating leaves.
    b=Part()
    block(b,0,.66,0,4.62,2.14,3.89,basalt,.16)
    for i in (-1,1):
        for x in (1.84,2.26):
            turn(b,x*i,-.54,[(0,.29),(.27,.29),(.38,.18),(3.37,.16),(3.6,.29),(3.87,.24)],gold,12)
    for i in range(3):
        block(b,0,.24,3.74+i*.15,5.24+i*.29,2.63+i*.2,.16,[bronze,edge,gold][i])
    for j in range(-5,6):
        turn(b,.458*j,-.86,[(4.17,.12),(4.41,.16),(4.69,.009)],edge,9)
    for r,sz,y,m in [(1.9,.19,-.61,gold),(2.09,.09,-.68,edge),(1.68,.12,-.66,bronze)]:
        strip(b,arc(r,1.98,1.77,9,54),arc(r-sz,1.98-sz,1.77,9,54),y,.36,m)
    disc(b,0,-.56,1.91,1.44,bronze,40)
    disc(b,0,-.65,1.91,1.31,red,40)
    for i in range(10):
        a=tau*i/10
        tube(b,[(sin(a)*r,-.74,1.91+cos(a)*r) for r in (.26,.73,1.23)],[.05,.18,.012],edge,8)
    flower(b,0,-.78,1.91,.47)
    for j in range(3):block(b,0,.16,-.25+j*.16,5.73-.27*j,2.87-.22*j,.18,[edge,bronze,gold][j])
    put(b.mesh('Tenfold insignia • high balcony'),palace,(0,7.44,13.63))
crest()

def pennant():
    b=Part()
    def p(u,t,dy=0):
        return (u+.14*t*sin(t*6),-.12*sin(6*u+2*t)-.27*t*t+dy, -t*(5.1-.66*abs(u)))
    for i in range(24):
        a=(i-12)/14; c=(i-11)/14
        for j in range(22):
            v=j/22; w=(j+1)/22
            b.add([p(a,v),p(a,w),p(c,w),p(c,v)],[(0,1,2,3)],gold if i in (1,22) or j in (1,20) else red,True)
    for i in range(10):
        a=i*tau/10
        tube(b,[p(r*sin(a),.41+r*cos(a)/5,-.03) for r in (.17,.36,.56)],[.018,.072,.006],edge,6)
    disc(b,.035,-.177,-2.07,.15,gold)
    tube(b,[(-1,0,.015),(1,0,.015)],.05,edge)
    return b.mesh('Dasamukha • ten-ray banner')
flag=pennant()
for s in (-1,1):
    for x,y,z,r in [(8.5,2.6,13.16,1.25),(6.1,4.94,17.48,.79),(3.66,7.38,21.7,.78)]:
        put(flag,palace,(x*s,y-.4,z),size=r)

def gateway():
    b=Part()
    # Continuous masonry above the cusped through-opening.
    spring=5.85
    inside=arc(3.7,3.92,spring,9,90)
    strip(b,[(x,10.72) for x,z in arc(3.7,1,spring,0,90)],inside,-1.35,2.7,ochre)
    for off,thick,y,m in [(0,.17,-1.68,edge),(.17,.38,-1.58,bronze),(.55,.12,-1.73,edge),(.67,.42,-1.56,gold),(1.09,.11,-1.72,edge)]:
        strip(b,arc(3.7+off+thick,3.92+off+thick,spring),arc(3.7+off,3.92+off,spring),y,abs(y)-1.04,m)
    for i in range(1,36):
        a=i*pi/36
        disc(b,4.02*cos(a),-1.62,spring+4.24*sin(a),.095,edge,10)
    for s in (-1,1):
        block(b,s*5.87,0,0,4.36,2.71,10.74,ochre,.15)
        block(b,s*6.12,-1.35,.08,3.46,.31,9.95,basalt)
        for x in (3.8,5.2,7.61):
            block(b,s*x,-1.49,0,.23,.39,10.28,gold)
        for i in range(4):
            block(b,s*5.88,0,i*.25,4.52,3.22,.21,slate if i%2 else gold)
        for dy in (-1.94,1.84):
            put(pillar,columns,(s*4.46,-12+dy,0))
        block(b,s*6.64,-.1,0,2.74,3.85,10.55,slate,.15)
        for z in (.28,1.3,6.57,7.11,9.89,10.37):
            block(b,s*6.64,-.1,z,3.19,4.24,.25,gold)
        for j in (-1,1):
            block(b,s*6.64+j*1.14,-2,1.45,.22,.27,8.39,bronze)
        put(flag,gate,(s*6.64,-14.53,9.9),size=1.11)
        for z in (1.96,3.13):flower(b,s*6.64,-2.17,z,.46)
        flower(b,s*4.45,-1.81,9.53,.56)
        put(dome,gate,(s*6.6,-12,11.63),size=1.86)
    for z,w,d,h,m in [(10.56,16.5,4.6,.34,bronze),(10.9,17,4.9,.21,edge),(11.11,17.6,5.3,.35,gold),(11.46,16.8,4.65,.26,bronze)]:
        block(b,0,0,z,w,d,h,m)
    for j in range(29):
        block(b,(j-14)*.56,-2.42,10.72,.23,.24,.32,gold)
    for j in range(19):
        turn(b,(j-9)*.49,-1.94,[(11.69,.14),(11.94,.19),(12.38,.015)],edge,10)
    # Crowning torana and a radial insignia above the keystone.
    for j in range(3):
        z=11.7+j*.57
        block(b,0,0,z,6.8-1.6*j,3.65-.7*j,.43,ochre)
        block(b,0,0,z+.4,7.14-1.6*j,3.86-.7*j,.16,edge)
    flower(b,0,-2.65,11.27,1.09)
    for i in range(10):
        a=(i-4.5)*pi/11
        tube(b,[(sin(a)*r,-2.58,11.27+cos(a)*r) for r in (.99,1.25,1.73)],[.09,.154,.013],gold,8)
    put(b.mesh('Gaja Dvara • open torana'),gate,(0,-12,0))
    b=Part()
    for z,w,d,h,m in [(0,3.58,4.83,.24,slate),(.24,3.35,4.6,.13,edge),(.37,3.13,4.45,.68,basalt),(1.05,3.4,4.69,.17,bronze),(1.22,3.63,4.88,.21,sand)]:
        block(b,0,0,z,w,d,h,m,.1)
    for j in (-1,0,1): flower(b,j*.9,-2.24,.715,.29)
    ped=b.mesh('Gaja plinth')
    # Open side arcades and two guard pavilions.
    b=Part()
    a=arc(2.36,1.65,4.9,7,42)
    strip(b,[(x,6.63) for x,z in arc(2.36,1,4.9,0,42)],a,-.43,.86,ochre)
    strip(b,a,arc(2.17,1.44,4.9,7,42),-.58,.2,gold)
    block(b,0,0,6.58,4.74,2.7,.3,bronze)
    block(b,0,0,6.88,4.74,3.15,.19,edge)
    block(b,0,0,7.07,4.74,2.78,.48,ochre)
    for i in range(8):block(b,(i-3.5)*.59,0,7.55,.37,2.72,.38,gold)
    arch=b.mesh('Arcade • 4.72 m bay')
    for s in (-1,1):
        put(ped,gate,(s*5.55,-16.94,0))
        for j in range(4):
            put(arch,gate,(s*(10.38+4.72*j),-11,0))
            put(pillar,columns,(s*(8.02+4.72*j),-11,0))
        put(pillar,columns,(s*26.9,-11,0))
        put(dome,gate,(s*17.46,-11,7.65),size=2.1)
        put(flag,gate,(s*17.46,-12.65,7.38),size=.95)
gateway()

def elephant():
    b=Part()
    ball(b,(0,.35,2.18),(1.1,1.73,1.19),stone,28,18)
    ball(b,(0,-.84,2.63),(1.02,1.04,1.085),stone,26,18)
    for s in [-1,1]:
        for y in [-.64,1.34]:
            x=.60*s
            tube(b,[(x,y,.01),(x,y,.14),(x,y,.38),(x,y+.08,.77),(x,y+.04,1.12),(x,y,1.62),(x*.94,y,2.18)],
                 [.348,.374,.325,.285,.34,.404,.48],stone,16)
            for k in [-1,0,1]:ball(b,(x+k*.156,y-.36+.035*abs(k),.114),(.076,.046,.092),ochre,8,5)
            turn(b,x,y+.027,[(.4,.33),(.45,.353),(.55,.34),(.58,.322)],gold,16)
        # Folded fan ear, brow, cheek, small eye and sweeping ivory tusk.
        ball(b,(s*1.002,-.92,2.59),(.495,.212,.845),stone,18,12,(.18,s*.28,s*.41))
        ball(b,(s*.52,-1.47,2.36),(.415,.38,.498),stone,16,12)
        ball(b,(s*.635,-1.624,2.88),(.216,.116,.102),slate,12,8,(0,s*.33,s*.45))
        ball(b,(s*.655,-1.708,2.78),(.092,.06,.062),dark)
        ball(b,(s*.653,-1.759,2.785),(.032,.026,.032),edge,8,6)
        tusk=[(s*.5,-1.59,2.24),(s*.535,-1.93,2.035),(s*.59,-2.25,1.92),(s*.655,-2.57,1.88),(s*.72,-2.87,1.93),(s*.76,-3.19,2.12)]
        tube(b,tusk,[.178,.151,.123,.088,.057,.008],ivory,14)
        tube(b,[tusk[0],tusk[1]],[.209,.17],gold,14)
        for j in range(10):
            t=j/9
            ball(b,(s*(.25+.69*t),-1.65+.94*t,3.29+.21*sin(t*pi)-.2*t),(.076,)*3,edge,8,5)
    trunk=[(0,-1.55,2.91),(0,-1.88,2.61),(0,-2.035,2.3),(0,-2.12,1.94),(.006,-2.16,1.57),(.035,-2.21,1.17),(.115,-2.31,.78),(.25,-2.49,.54),(.41,-2.68,.55),(.51,-2.79,.71),(.51,-2.77,.91)]
    tube(b,trunk,[.44,.407,.343,.307,.274,.232,.206,.177,.151,.137,.142],stone,20)
    for i in range(6):
        t=i/6
        y=-2.426-.018*t
        tube(b,[(-.145+.095*t,y+.04,1.93-.89*t),(.04*t,y,1.9-.89*t),(.145,y+.04,1.93-.89*t)],.009,stone,6)
    # Fitted caparison with a pointed gold brow, rosette and suspended bells.
    for i in range(14):
        a=(i-7)/7; c=(i-6)/7
        def front(u,t):
            return (.59*u*(1-.78*t),-1.54-.81*t-.102*sin(pi*t)+.185*u*u*(1-t),3.57-.96*t-.14*abs(u)*(1-t))
        for j in range(8):
            t=j/8;v=(j+1)/8
            b.add([front(a,t),front(a,v),front(c,v),front(c,t)],[(0,1,2,3)],edge if i in (0,13) else gold,True)
    flower(b,0,-2.073,3.094,.216)
    for s in [-1,1]:
        for i in range(8):
            u=.85*s;t=i/8
            ball(b,V(front(u,t))+V((0,-.018,0)),(.039,)*3,edge,8,5)
    disc(b,0,-2.35,2.66,.088,edge)
    for i in range(16):
        a=(i-8)*pi/20;c=a+pi/20
        def cloth(a,y):
            return (1.144*sin(a),y,2.21+1.24*cos(a)*sqrt(1-((y-.35)/1.84)**2))
        for j in range(9):
            y=-.19+j*.183
            b.add([cloth(a,y),cloth(c,y),cloth(c,y+.183),cloth(a,y+.183)],[(0,1,2,3)],gold if j in (0,8) or i in (0,15) else red,True)
    for s in (-1,1):
        for j in range(7):
            turn(b,s*1.092,-.11+j*.235,[(2.32,.072),(2.41,.044),(2.52,.022)],edge,8)
    tube(b,[(0,1.78,2.49),(.03,2.05,1.64),(.24,2.105,.57)],[.08,.046,.018],stone)
    return b.mesh('Gaja • ceremonial guardian')
gaja=elephant()
for s in [-1,1]:
    put(gaja,guards,(s*5.55,-16.94,1.43),s*.12,1.16)

def approach():
    b=Part()
    block(b,0,-3,-2.65,55,34,2.61,slate,.2)
    block(b,0,-31,-2.65,15.5,24,2.6,slate,.13)
    for i in range(19):
        y=-42.35+i*1.74
        for j in range(-4,5):
            block(b,j*1.55,y,-.075,1.542,1.734,.078,sand if abs(j)<3 else slate,.016)
    for s in (-1,1):
        block(b,s*3.54,-27,.0,.11,32,.012,bronze)
        block(b,s*3.78,-27,.0,.064,32,.012,bronze)
        block(b,s*7.26,-31,0,.77,23,.58,slate)
        block(b,s*7.26,-31,.58,.86,23,.095,edge)
        for j in range(4):
            y=-21.4-j*5.9
            block(b,s*7.26,y,0,1.09,1.09,.99,basalt)
            turn(b,s*7.26,y,[(.98,.54),(1.14,.38),(1.21,.13),(1.68,.11),(1.88,.47),(1.97,.5)],gold)
            tube(b,[(s*7.26,y,1.95),(s*7.26,y,2.06),(s*7.26+.03,y,2.16),(s*7.26+.088,y,2.43)],[.06,.12,.09,.003],light,10)
        for j in range(8):
            block(b,s*(8.21+j*2.41),-16.06,-.06,2.4,7.8,.063,ochre)
        for j in range(4):
            y=-9+j*3.45
            block(b,s*16.63,y,-.12,18.71,3.44,.13,sand)
    put(b.mesh('Preview • processional causeway'),stage)
    b=Part()
    block(b,0,0,-2.6,960,960,.4,water)
    for s in (-1,1):
        for j in range(21):
            x=s*rng.uniform(28,110);y=rng.uniform(25,129)
            r=rng.uniform(9,27);h=rng.uniform(7,33)
            rings=[]
            for t in [0,.31,.54,.72,.84,1]:
                rings.append([(x+cos(a)*r*(1-t*.88)*rng.uniform(.7,1.12)+t*4,y+sin(a)*r*(1-t*.84),-3+t*h+rng.uniform(-1,1)) for a in [i*tau/13 for i in range(13)]])
            loft(b,rings,hill)
    put(b.mesh('Preview • water and headlands'),stage)
    b=Part()
    tube(b,[(0,0,0),(.28,0,2.5),(.39,0,5.9),(.04,0,8.49)],[.33,.23,.17,.2],dark)
    for j in range(14):
        a=j*2.4;d=V((cos(a),sin(a),0));q=V((-sin(a),cos(a),0))
        l=rng.uniform(2.4,4.15); h=rng.uniform(.0,2.35)
        def mid(t):return V((.04,0,8.45+sin(t*pi)*1.2+t*(h-1.6)))+d*t*l
        tube(b,[mid(i/8) for i in range(9)],.033,leaf,5)
        for i in range(18):
            t=i/18
            for sign in (-1,1):
                u=q*sign*(.19+.39*sin(pi*t)) + d*.42 + V((0,0,-.28-rng.uniform(0,.18)))
                b.add([mid(t),mid(t+.06),mid(t+.045)+u,mid(t)+u*.96],[(0,1,2,3)],leaf if j%4 else lime)
    palm=b.mesh('Preview • palm')
    for s in [-1,1]:
        for x,y,h in [(21,-16,1.28),(24,-14,1.62),(14,-5,1.23),(24,5,1.68),(27,-11,1.17),(22,16,1.9)]:
            put(palm,stage,(s*x,y,0),rng.uniform(-pi,pi),h*rng.uniform(.88,1.1))
approach()

def camera(name,pos,at,lens):
    data=bpy.data.cameras.new(name)
    ob=put(data,rig,pos)
    ob.rotation_euler=(V(at)-V(pos)).to_track_quat('-Z','Y').to_euler()
    data.lens=lens; data.clip_end=850
    return ob

cameras={'approach':camera('01 • Sea approach',(8,-71,8),(0,3,13.6),39),
         'gate':camera('02 • Player height',(-.7,-37,1.65),(0,-11,6.85),28),
         'detail':camera('03 • Guardian and lotus shaft',(-2,-29,3.05),(5.12,-16.6,3.6),38),
         'tower':camera('04 • Palace crown',(32,-32,23),(0,17,20),38)}
scene.camera=cameras['approach']
scene.world=bpy.data.worlds.new('Lanka • evening over the lagoon')
nt=scene.world.node_tree
bg=next(n for n in nt.nodes if n.type=='BACKGROUND')
sky=nt.nodes.new('ShaderNodeTexSky')
sky.location=(-530,180)
if hasattr(sky,'sun_elevation'):
    sky.sun_elevation=radians(14);sky.sun_rotation=radians(121)
    sky.air_density=1.3; sky.aerosol_density=2.45
    if hasattr(sky,'sun_disc'):sky.sun_disc=False
nt.links.new(sky.outputs[0],bg.inputs[0]);bg.inputs[1].default_value=.155
# Sky for the preview camera. Physical sky still drives reflections and indirect light.
def worldnode(kind,x,y):
    n=nt.nodes.new('ShaderNode'+kind); n.location=(x,y)
    return n
wire=nt.links.new
coord=worldnode('TexCoord',-1520,-200)
split=worldnode('SeparateXYZ',-1280,-180)
wire(coord.outputs['Normal'],split.inputs[0])
grad=worldnode('MapRange',-1030,-90)
grad.inputs[1].default_value=.06
grad.inputs[2].default_value=-.54
wire(split.outputs[2],grad.inputs[0])
cloud=worldnode('TexNoise',-1030,-450)
cloud.inputs['Scale'].default_value=4.8
cloud.inputs['Detail'].default_value=7
cloud.inputs['Roughness'].default_value=.66
wire(coord.outputs['Normal'],cloud.inputs['Vector'])
def ramp_at(x,y,src,stops):
    n=worldnode('ValToRGB',x,y)
    wire(src,n.inputs[0]);cr=n.color_ramp
    for i,(t,c) in enumerate(stops):
        el=cr.elements[i] if i<2 else cr.elements.new(t)
        el.position=t;el.color=rgb(c)
    return n.outputs[0]
base=ramp_at(-760,-90,grad.outputs[0],[(0,'FFD39B'),(.27,'EEBA87'),(.53,'8396A9'),(1,'354F73')])
mist=ramp_at(-760,-415,cloud.outputs[0],[(.445,'000000'),(.57,'C9C9C9'),(.69,'FDFDFD')])
mix=worldnode('MixRGB',-423,-160)
wire(mist,mix.inputs[0]);wire(base,mix.inputs[1]);mix.inputs[2].default_value=rgb('FBD6AC')
back=worldnode('Background',-190,-235)
wire(mix.outputs[0],back.inputs[0]);back.inputs[1].default_value=1.38
path=worldnode('LightPath',-150,430)
merge=worldnode('MixShader',210,0)
wire(path.outputs[0],merge.inputs[0]);wire(bg.outputs[0],merge.inputs[1]);wire(back.outputs[0],merge.inputs[2])
out=next(n for n in nt.nodes if n.type=='OUTPUT_WORLD')
out.location=(480,0);wire(merge.outputs[0],out.inputs[0])
sun=bpy.data.lights.new('Sun • western light','SUN')
sun.energy=7.1;sun.angle=.054;sun.color=(1,.73,.44)
ob=put(sun,rig,(-30,-28,45))
ob.rotation_euler=V((.76,.57,-.61)).to_track_quat('-Z','Y').to_euler()
try: scene.render.engine='CYCLES'
except TypeError as e: raise RuntimeError(str(e))
scene.cycles.samples=args.samples
scene.cycles.use_denoising=True
scene.cycles.max_bounces=4
scene.cycles.diffuse_bounces=2
scene.cycles.glossy_bounces=2
scene.cycles.sample_clamp_indirect=4.
scene.render.resolution_percentage=100
scene.render.resolution_x=args.width
scene.render.resolution_y=round(args.width*.72)
scene.view_settings.exposure=-.45
try:scene.view_settings.look='AgX - Medium High Contrast'
except TypeError:pass
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        space=area.spaces.active
        space.overlay.show_overlays=False;space.shading.color_type='MATERIAL'
        space.region_3d.view_perspective='CAMERA';space.region_3d.view_camera_zoom=4
scene['Readme']='Concept architecture in metres. Front faces -Y. Collections 05 and 06 are staging only.'
bpy.context.view_layer.update()
print('Unique meshes / evaluated triangles',len(bpy.data.meshes),sum(len(o.data.loop_triangles) for o in scene.objects if o.type=='MESH'))
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'Blender/Lanka_CrownGate.blend'),compress=True)
for view in args.render:
    scene.camera=cameras[view]
    scene.render.resolution_y=round(args.width*(.72 if view in ('tower','approach') else .57))
    scene.render.filepath=str(ROOT/'Previews'/(view+'.png'))
    bpy.ops.render.render(write_still=True)
