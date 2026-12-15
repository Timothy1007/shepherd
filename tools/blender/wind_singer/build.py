"""Run with Blender --background --factory-startup --python build.py."""
import bpy
from math import sin, cos, pi
from mathutils import Vector, Matrix
from pathlib import Path
base=Path(__file__).resolve().parent
dest=base.parents[2]/'pet-prototype/Assets/Resources/Cozy'
bpy.ops.wm.read_factory_settings(use_empty=True)
V,F,C,W=[],[],[],[]
ink='261e36'; navy='343763'; sea='309993'; gold='ffb844'; rust='b64b25'; milk='fff0c7'
def point(p,c,w=(0,0)):
    V.append(tuple(p))
    C.append([int(c[i:i+2],16)/255 for i in (0,2,4)]+[1])
    W.append(w)
    return len(V)-1
def join(a,b):
    for j in range(len(a)):
        F.append((a[j-1],a[j],b[j],b[j-1]))
def lathe(p,rings,n=12,w=(0,0)):
    last=None
    for z,x,y,c in rings:
        row=[point(Vector(p)+Vector((x*cos(i*2*pi/n),y*sin(i*2*pi/n),z)),c,w) for i in range(n)]
        if last: join(last,row)
        else: F.append(row[::-1])
        last=row
    F.append(row)
def oval(p,x,y,h,c,w=(0,0)):
    lathe(p,[(h*sin(i*pi/8),x*max(.08,cos(i*pi/8)),y*max(.08,cos(i*pi/8)),c) for i in range(-4,5)],12,w)
def rod(a,b,r,s,c,w=(0,0)):
    d=(Vector(b)-Vector(a)).normalized()
    u=d.orthogonal().normalized()
    v=d.cross(u)
    def ring(p,t):
        return [point(Vector(p)+t*(u*cos(i*pi/4)+v*sin(i*pi/4)),c,w) for i in range(8)]
    join(ring(a,r),ring(b,s))
def bell(p,w):
    x,y,z=p
    # Negative weight marks a rigid pendant sharing the tip's travel phase.
    w=(-w[0],w[1])
    first=len(V)
    rod(p,(x,y,z-.084),.012,.009,'7c3929',w)
    oval((x,y,z-.068),.021,.021,.026,gold,w)
    lathe((x,y,z-.083),[(-.066,.034,.034,ink),(-.125,.063,.063,'54233a'),
        (-.126,.078,.078,gold),(-.107,.078,.078,'e68a32'),(-.101,.065,.065,'8f3726'),
        (-.078,.057,.057,'c85921'),(-.034,.05,.05,'ef8c34'),
        (-.013,.039,.039,gold),(0,.016,.016,rust)],12,w)
    rod((x,y,z-.15),(x,y,z-.224),.009,.009,ink,w)
    oval((x,y,z-.222),.022,.022,.026,gold,w)
    tilt=Matrix.Rotation(pi/6,3,'Y')
    for i in range(first,len(V)): V[i]=tilt@((Vector(V[i])-Vector(p))*.75)+Vector(p)
for k in (-1,1):
    foot=(k*.185,k*.065,.058)
    knee=(k*.15,.056,.49)
    # Tendons fan out at the ankle. The haunch disappears inside the undercoat.
    last=None
    for x,y,z,r,c in [
        (.185,k*.065,.05,.04,'483037'),(.185,k*.065,.086,.026,'382535'),
        (.176,.03,.26,.021,'322639'),(.151,.056,.43,.03,'352537'),
        (.15,.056,.49,.046,'4c3038'),(.15,.045,.535,.035,'362436'),
        (.17,.02,.62,.055,'362d43'),(.19,-.01,.72,.09,'31304a'),
        (.19,-.015,.84,.122,'323b60'),(.16,0,.99,.147,'36476a'),
        (.13,0,1.12,.116,'323d65')]:
        row=[point((k*x+r*cos(i*pi/6),y+r*1.12*sin(i*pi/6),z),c) for i in range(12)]
        if last: join(last,row)
        last=row
    oval((k*.15,.012,.49),.015,.009,.021,'b17238')
    for j in (-1,0,1):
        toe=(foot[0]+j*.128+k*.04,foot[1]-.21+.06*abs(j),.033)
        joint=Vector(foot).lerp(Vector(toe),.48)
        joint.z=.049
        rod(foot,joint,.026,.016,'422b33')
        rod(joint,toe,.016,.004,'2f2230')
    rod(foot,(foot[0],foot[1]+.115,.031),.021,.006,ink)
    oval(foot,.046,.049,.036,'412b34')
# A swept blue undercoat. Each lock shares its root with the underlying contour.
torso_start=len(V)
# A rounded pelvic mass joins the feather skirt to the planted legs.
oval((-.045,.015,.953),.404,.318,.266,'2e3759')
from random import Random
rng=Random(52)
def coat(a,t):
    r=.025+.59*sin(t*1.87)**.94
    return Vector((.24-.39*t*t+r*sin(a),-.85*r*cos(a),2.43-1.56*t+.058*sin(6*a+2*t)*t))
blues=['25275a','292e66','343d77','374e7d','40658a','567e92']
last=None
for j in range(13):
    t=j/12
    row=[point(coat(i*pi/24,t),blues[min(5,int(t*t*5))],(.16*t*t,t*2)) for i in range(48)]
    if last: join(row,last)
    last=row
F.append(last[::-1])
for j in range(7):
    for i in range(26):
        a=(i-13+rng.random())*.145
        t=.29+j*.104+rng.uniform(-.026,.026)
        size=rng.uniform(.135,.24)
        last=None
        for k,width in enumerate((.095,.136,.081,.003)):
            u=k/3
            q=t+size*u
            row=[]
            for side in (-1,0,1):
                b=a+side*width-.21*u*u
                v=coat(b,q)+Vector((-.055*u*u,-(.012+.036*u+.012*(1-abs(side))),.018*sin(i)*u))
                color=blues[min(5,max(0,int(q*q*4.3)+rng.choice([0,0,0,1])-int(side==1)))]
                row.append(point(v,color,(.16*q*q,q*2)))
            if last:
                for l in (0,1): F.append((last[l],row[l],row[l+1],last[l+1]))
            last=row

# Each row describes a cross-section from the windward edge to the trailing hem.
# Cubic interpolation lets the hanging and wind-lifted edges turn independently.
def curve(path,u):
    f=u*(len(path)-1)
    i=min(int(f),len(path)-2)
    a,b,c,d=[Vector(path[max(0,min(k,len(path)-1))]) for k in range(i-1,i+3)]
    s=f-i
    return b+.5*s*((c-a)+s*((2*a-5*b+4*c-d)+s*(3*(b-c)+d-a)))

def dye(hexcode,value):
    return ''.join('%02x'%max(0,min(255,round(int(hexcode[i:i+2],16)*value))) for i in (0,2,4))

# Rails run down the cloth from its gathering to its weighted free edge.
# The cross-section passes through the rails, including the turn of the hem.
weave={}
pieces={}
silk_start=len(F)
def drape(name,rails,palette,phase,weight,gauge,trim=0):
    first=len(V)
    n,m=48,22 if trim or phase==2.3 else 16
    front,back=[],[]
    paths=[[Vector((.24,0,2.43))]+r for r in rails]
    for j in range(n+1):
        t=.016+.984*j/n
        span=[curve(path,t) for path in paths]
        row=[]
        for i in range(m+1):
            u=i/m
            fold=pi*(4.6*u+.34*sin(5*t+phase)+.38*t)+phase
            pleat=sin(fold)+.23*sin(2*fold+.5)
            p=curve(span,u)
            p.y+=t*(.036*pleat+.012*sin(34*u+4*t))
            if phase>=2.3:
                if phase==2.3: p.y-=.14*sin(t*2.3)
                p.y-=.019*t*sin(38*u+2*t)
                p.z+=.014*t*cos(38*u+2*t)
            p.z+=t*t*(.04*cos(fold)+.014*sin(4*fold))
            p.x+=.028*t*sin(fold+3*t)
            tone=.91-.126*pleat+.05*cos(fold+.6)+.042*sin(32*u+3*t)+rng.uniform(-.05,.05)
            tone*=.82+.18*sin(t*pi*.8)
            c=palette[min(len(palette)-1,int(u*len(palette)))]
            if trim and i<=trim: c='df963b' if i else '8b4824'
            if j<7: c=['853821','bd5022','b04c24','d98435','a34328','ca722a','e9ab50'][j]
            # Raise only the cool yarns, leaving ivory, ochre and binding intact.
            if int(c[:2],16)<int(c[4:],16): tone*=1.12
            if j==n: tone*=.74
            w=(weight*t**1.55,3.65*t+phase+.91*u+.19*sin(fold))
            k=point(p,dye(c,tone),w)
            # UV2 encodes loom direction, distance from the embroidered edge and cloth class.
            weave[k]=(t,(i/trim if trim else u+2)+10*round(phase*10))
            row.append(k)
        front.append(row)
    for j,row in enumerate(front):
        reverse=[]
        for i,k in enumerate(row):
            tangent=Vector(V[front[min(n,j+1)][i]])-Vector(V[front[max(0,j-1)][i]])
            width=Vector(V[row[min(m,i+1)]])-Vector(V[row[max(0,i-1)]])
            normal=tangent.cross(width).normalized()
            thickness=gauge*min(1,(j+1)/7)*(1.45 if i in (0,m) or j==n else 1)
            b=point(Vector(V[k])-normal*thickness,'000000',W[k])
            C[b]=[v*.89 for v in C[k][:3]]+[1]
            weave[b]=weave[k]
            reverse.append(b)
        back.append(reverse)
    for j in range(n):
        for i in range(m):
            for grid in (front,back):
                f=(grid[j][i],grid[j+1][i],grid[j+1][i+1],grid[j][i+1])
                F.append(f if grid is front else f[::-1])
    # Join both sides with a continuous rolled edge.
    rim=[(j,0) for j in range(n)]+[(n,i) for i in range(m)]+[(j,m) for j in range(n,0,-1)]+[(0,i) for i in range(m,0,-1)]
    for idx,(j,i) in enumerate(rim):
        a,b=rim[idx-1]
        F.append((front[j][i],front[a][b],back[a][b],back[j][i]))

    pieces[name]=range(first,len(V))

# Independent closed strips: no common vertices or faces between hems.
drape('Indigo train',[
 [(-.23,.13,1.96),(-1.02,.16,1.36),(-1.64,.11,1.13),(-2.13,.04,.65)],
 [(-.22,.26,1.94),(-.92,.36,1.35),(-1.56,.29,1.13),(-1.83,.23,.81)],
 [(-.20,.36,1.92),(-.74,.43,1.32),(-1.21,.34,.93),(-1.50,.21,.57)]],
 ['343965','323962','3e4778'],.7,.40,.009)
drape('Back lining',[
 [(-.12,.45,1.89),(-.57,.54,1.31),(-1.01,.49,.91),(-1.23,.38,.52)],
 [(.06,.36,1.85),(-.21,.41,1.33),(-.49,.27,.97),(-.94,.08,.52)],
 [(.44,.40,1.94),(.63,.42,1.39),(.62,.28,1.01),(.69,.18,.72)],
 [(.54,.06,1.98),(.71,.06,1.50),(.73,.04,1.02),(.67,-.06,.67)],
 [(.39,-.08,2.0),(.53,-.19,1.57),(.58,-.23,1.09),(.42,-.24,.76)]],
 ['31365e','343868','2b315d','3e426b','3a395e'],.5,.26,.015)
drape('Blue brocade',[
 [(-.18,-.28,1.98),(-.77,-.45,1.54),(-1.53,-.39,1.25),(-1.97,-.31,.71)],
 [(-.23,-.22,2.00),(-.85,-.34,1.54),(-1.65,-.25,1.41),(-2.15,-.21,.92)],
 [(-.27,-.18,2.04),(-.94,-.26,1.57),(-1.80,-.19,1.54),(-2.32,-.15,.92)]],
 ['35426d','303461','384572'],1.2,.43,.009,6)
drape('Jade veil',[
 [(-.27,-.08,2.08),(-.96,-.04,1.69),(-1.85,.04,1.74),(-2.50,.02,1.02)],
 [(-.29,-.04,2.12),(-1.01,.02,1.78),(-1.93,.06,1.90),(-2.49,.1,1.25)],
 [(-.31,.01,2.16),(-1.04,.09,1.81),(-2.03,.13,1.93),(-2.38,.16,1.44)]],
 ['327d79','448f88','548f80'],2.6,.53,.006)
drape('Right jade veil',[
 [(.40,-.32,2.0),(.59,-.43,1.64),(.73,-.38,1.23),(.65,-.30,.95)],
 [(.52,-.24,1.98),(.72,-.31,1.60),(.86,-.25,1.17),(.85,-.18,.77)]],
 ['327873','387f7b'],2.8,.39,.006)
drape('Right bound sash',[
 [(.31,-.38,2.01),(.29,-.55,1.68),(.45,-.58,1.21),(.28,-.54,.83)],
 [(.36,-.39,2.01),(.43,-.54,1.62),(.61,-.55,1.24),(.50,-.49,1.00)]],
 ['dfc695','efcf9c'],.9,.30,.007,5)
# Foreground fold, lighter at the turned lip.
drape('Sea green brocade',[
 [(.06,-.38,1.96),(-.19,-.58,1.50),(-.84,-.68,1.07),(-1.23,-.58,.53)],
 [(.01,-.36,1.97),(-.29,-.57,1.49),(-.94,-.66,1.14),(-1.18,-.64,.78)],
 [(-.04,-.34,1.98),(-.39,-.55,1.50),(-1.04,-.57,1.28),(-1.46,-.56,.80)],
 [(-.12,-.32,1.99),(-.50,-.53,1.54),(-1.20,-.48,1.34),(-1.53,-.46,1.09)]],
 ['50887c','508b82','427971'],1.7,.48,.009,5)
drape('Ivory veil',[
 [(-.06,-.44,1.91),(-.48,-.72,1.36),(-1.05,-.73,1.23),(-1.39,-.74,.88)],
 [(-.11,-.42,1.94),(-.58,-.68,1.51),(-1.21,-.73,1.56),(-1.72,-.69,1.14)],
 [(-.16,-.39,1.99),(-.65,-.65,1.56),(-1.34,-.66,1.57),(-1.86,-.61,1.34)]],
 ['ebc998','e7c595','f6dfb8'],2.3,.66,.005)
silk_end=len(F)


mask_start=len(V)
lathe((.045,-.485,1.41),[(-.167,.014,.012,rust),(-.14,.067,.025,milk),
    (-.069,.109,.047,'f6dab5'),(.036,.128,.053,milk),(.104,.114,.042,milk),
    (.147,.071,.028,'fff7db'),(.157,.02,.013,gold)],20)
for k in (-1,1):
    rod((.045+k*.021,-.539,1.434),(.045+k*.102,-.52,1.46),.012,.006,ink)
    rod((.045+k*.076,-.528,1.413),(.045+k*.079,-.519,1.375),.009,.003,rust)
oval((.045,-.534,1.495),.014,.009,.027,'c87a29')
pivot=Vector((.045,-.485,1.41))
for i in range(mask_start,len(V)):
    V[i]=Matrix.Rotation(-.32,3,'X')@((Vector(V[i])-pivot)*.42)+Vector((.095,-.625,1.42))
# UV encodes wind amplitude and travel phase. Bells share their tips' motion.
ribbon_start=len(V)
for h,(length,end,width,c,depth) in enumerate([
 (2.55,1.17,.078,sea,.86),(2.38,1.41,.048,navy,1.12),(1.86,1.58,.042,gold,.64),
 (2.96,1.67,.093,milk,-.34),(2.18,1.98,.047,sea,.32),(3.12,2.09,.052,milk,.04),
 (1.96,2.29,.052,gold,-.12),(2.64,1.96,.032,rust,-.61)]):
    last=None
    for j in range(41):
        t=j/40
        wave=8*t+h*1.72
        x=.24-length*t
        z=2.43+(end-2.43)*t**1.32+.115*sin(wave)*t**.72+.14*sin(t*pi)
        y=depth*(1-(1-t)**4)+.055*t*sin(wave+.8)
        w=(t**1.25*(.61 if h<3 else .78),t*6+h*.91)
        r=(width+.026)*(.24+.76*sin(t*pi*.94)**.6)*.5
        if j==40: r=.013
        row=[point((x,y+r*u*sin(wave),z+r*u*(.75+.24*cos(wave))),c,w) for u in (-1,1)]
        if last:
            f=(last[0],last[1],row[1],row[0])
            F.extend([f,f[::-1]])
        last=row
    bell((x,y,z),w)
# Lean over the planted legs. Blend through the hips, carrying the rigid
# porcelain and the complete ribbon assemblies with the upper torso.
reach=Vector((.36,-.13,-.062))
for i in range(torso_start,len(V)):
    p=Vector(V[i])
    bend=max(0,min(1,(p.z-.74)/1.03))
    blend=bend*bend*(3-2*bend)
    if i>=mask_start:
        blend=1 if i>=ribbon_start else .86
    V[i]=p+reach*blend
mesh=bpy.data.meshes.new('WindSinger')
mesh.from_pydata(V,[],F)
mesh.update()
for i in range(silk_start,silk_end): mesh.polygons[i].use_smooth=True
attr=mesh.color_attributes.new(name='Col',type='BYTE_COLOR',domain='POINT')
for el,col in zip(attr.data,C): el.color_srgb=col
uv=mesh.uv_layers.new(name='Wind')
for loop in mesh.loops: uv.data[loop.index].uv=W[loop.vertex_index]
loom=mesh.uv_layers.new(name='Weave')
for loop in mesh.loops: loom.data[loop.index].uv=weave.get(loop.vertex_index,(0,0))
mesh.uv_layers.active_index=0
ob=bpy.data.objects.new('WindSinger',mesh)
for name,indices in pieces.items():
    ob.vertex_groups.new(name=name).add(list(indices),1.0,'REPLACE')
bpy.context.collection.objects.link(ob)
ob.select_set(True)
bpy.context.view_layer.objects.active=ob
if '--preview' in __import__('sys').argv:
    exec((base/'preview.py').read_text())
    raise SystemExit(0)
bpy.ops.export_scene.fbx(filepath=str(dest/'WindSinger.fbx'),use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,use_triangles=True,colors_type='SRGB',bake_anim=False,axis_forward='-Z',axis_up='Y')
for a in bpy.context.screen.areas:
    if a.type=='VIEW_3D': a.spaces.active.shading.color_type='VERTEX'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(base/'WindSinger.blend'))
