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
    return Vector((.24-.39*t*t+.84*r*sin(a),-.85*r*cos(a),2.43-1.56*t+.058*sin(6*a+2*t)*t))
blues=['25275a','292e66','343d77','374e7d','40658a','567e92']
last=None
for j in range(13):
    t=j/12
    row=[point(coat(i*pi/24,t),blues[min(5,int(t*t*5))],(.16*t*t,t*2)) for i in range(48)]
    if last: join(row,last)
    last=row
F.append(last[::-1])
# Overlapping down. Each curved lock lifts away at the belly and breaks
# into shorter guard hairs near the silhouette. Roots stay in the blue core.
for j in range(9):
    for i in range(30):
        a=(i-15+rng.random())*.106
        t=.31+j*.076+rng.uniform(-.034,.034)
        size=rng.uniform(.12,.195)
        spread=rng.uniform(.085,.152)
        sweep=rng.uniform(-.18,.01)
        shade=rng.randrange(3)*.035+.91
        for fine in range(2 if i%3==0 else 1):
            last=None
            for k,width in enumerate((.63,1,.91,.62,.055)):
                u=k/4
                q=t+size*u*(1+.13*fine)
                row=[]
                for side in (-1,0,1):
                    b=a+side*width*spread*(1-.69*fine)+sweep*u*u+.064*fine
                    loft=.006+.049*sin(2.05*u)+.023*u+.016*(1-abs(side))+.015*fine
                    v=coat(b,q)+Vector((loft*sin(b)-.036*u*u,-loft*cos(b),.015*sin(i)*u))
                    dyeIndex=min(5,int(q*q*4.05))
                    tint=shade+.12*u+.08*(1-abs(side))+.09*fine
                    col=''.join('%02x'%round(int(blues[dyeIndex][l:l+2],16)*tint) for l in (0,2,4))
                    row.append(point(v,col,(.104*q*q+.059*u*u,q*2+.34*sin(a*5)+.38*u)))
                if last:
                    for l in (0,1): F.append((last[l],row[l],row[l+1],last[l+1]))
                last=row

# Cut straight-grain rectangles, including the hidden side and four hems.
# Unity gathers one short edge and bends the material in world-length units.
weave={}
pieces={'Feet':range(torso_start),'Down':range(torso_start,len(V))}

def scarf(name,length,width,thickness,pigment,panel):
    start=len(V)
    ribbon=panel==0
    n,m=36,4 if ribbon else 16
    sides=[]
    for face in (1,-1):
        rows=[]
        for j in range(n+1):
            t=j/n
            row=[]
            for i in range(m+1):
                u=i/m
                distance=length*t
                across=width*(u-.5)
                p=(.24-distance,-face*thickness*.5,2.43+across)
                v=point(p,pigment,(distance,across))
                # Keep the two sheer cloth IDs used by SingerLinen.
                weave[v]=(-2,t) if ribbon else (t,10*panel+2+u)
                light=(1 if face>0 else .90)*(.99 if i not in (0,m) else 1.06)
                C[v]=[min(1,c*light) for c in C[v][:3]]+[1]
                row.append(v)
            rows.append(row)
        for j in range(n):
            for i in range(m):
                f=(rows[j][i],rows[j][i+1],rows[j+1][i+1],rows[j+1][i])
                F.append(f if face>0 else f[::-1])
        sides.append(rows)
    front,back=sides
    rim=[(j,0) for j in range(n)]+[(n,i) for i in range(m)]+[(j,m) for j in range(n,0,-1)]+[(0,i) for i in range(m,0,-1)]
    for index,(j,i) in enumerate(rim):
        a,b=rim[index-1]
        F.append((front[a][b],front[j][i],back[j][i],back[a][b]))
    if ribbon:
        bell((.24-length,0,2.43),(length,0))
    pieces[name]=range(start,len(V))

# Length, width and gauge are independent of the wind and camera.
for name,length,width,gauge,color,panel in [
    ('Twilight_lining',2.58,.85,.012,'48466f',5),
    ('Midnight_crest',3.32,.41,.011,'35438b',7),
    ('Jade_crest',3.16,.42,.004,'57bda6',26),
    ('Indigo_flight',3.01,.48,.011,'3a4896',12),
    ('Far_shoulder',1.84,.39,.010,'317f81',14),
    ('Short_inner_lip',1.89,.26,.011,'ffdfad',9),
    ('Kingfisher_mantle',2.71,.52,.011,'489987',17),
    ('Moonlit_silk',2.89,.33,.004,'ffebc6',23),
    ('Sun_pinion',1.58,.36,.019,'ffb940',19),
    ('Sun_counterfold',1.28,.28,.018,'ffae37',20)]:
    scarf('Mantle_'+name,length,width,gauge,color,panel)

# A short braided join gathers the roots under a swept, tapered horn.
binding_start=len(V)
last=None
for z,r,c in [(-.134,.188,'9d4624'),(-.098,.156,'da6a20'),(-.055,.105,'cb5720'),
              (-.007,.075,'923621'),(.048,.051,'e38128'),(.108,.028,'ffc456'),(.157,.003,'ffe894')]:
    row=[point((.24+.041*(z/.15)**3+r*cos(i*pi/12),.86*r*sin(i*pi/12),2.43+z),c) for i in range(24)]
    if last: join(last,row)
    last=row
F.append(last)
for slope,z,r in [(1,-.078,.136),(-1,-.036,.099)]:
    last=None
    for i in range(33):
        a=2*pi*i/32
        rise=.021*slope*cos(a)
        row=[]
        for j in range(8):
            b=j*pi/4
            radius=r-.8*rise+.013*cos(b)
            row.append(point((.24+radius*cos(a),.88*radius*sin(a),2.43+z+rise+.017*sin(b)),
                             'ffca62' if j<4 else 'df8526'))
        if last: join(row,last)
        last=row
pieces['Binding']=range(binding_start,len(V))
mask_start=len(V)
lathe((.045,-.485,1.41),[(z,x,y,'ffffff') for z,x,y in [
    (-.167,.014,.012),(-.14,.067,.025),(-.069,.109,.047),(.036,.128,.053),
    (.104,.114,.042),(.147,.071,.028),(.157,.02,.013)]],24)
for k in (-1,1):
    oval((.045+k*.053,-.534,1.419),.015,.010,.019,'141628')
pivot=Vector((.045,-.485,1.41))
for i in range(mask_start,len(V)):
    V[i]=Matrix.Rotation(-.32,3,'X')@((Vector(V[i])-pivot)*.42)+Vector((.089,-.67,1.45))
    weave[i]=(-1,0)
pieces["Porcelain"]=range(mask_start,len(V))
for h,(length,width,color) in enumerate([
    (2.36,.066,navy),(1.34,.052,gold),(2.79,.094,milk),(1.77,.05,sea),
    (3.19,.057,milk),(2.08,.067,'ffa638'),(.91,.041,'cd5223')]):
    scarf(f'Streamer_{h+1}',length,width,.003,color,0)
# Lean over the planted legs. Blend through the hips, carrying the rigid
# porcelain and the complete ribbon assemblies with the upper torso.
reach=Vector((.36,-.13,-.062))
for i in range(torso_start,len(V)):
    p=Vector(V[i])
    bend=max(0,min(1,(p.z-.74)/1.03))
    blend=bend*bend*(3-2*bend)
    if i in pieces['Porcelain']:
        blend=.86
    elif i>=pieces['Down'].stop:
        blend=1
    V[i]=p+reach*blend
# One FBX hierarchy, independent local meshes. Keep the common coordinate
# system so a single shoulder motion carries every bound end together.
faces={key:[] for key in pieces}
owner={i:key for key,group in pieces.items() for i in group}
assert len(owner)==len(V)
for f in F:
    key=owner[f[0]]
    assert all(owner[v]==key for v in f)
    faces[key].append([v-pieces[key].start for v in f])
for name,indices in pieces.items():
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata([V[i] for i in indices],[],faces[name])
    mesh.update()
    if not name.startswith(("Streamer","Mantle")):
        for face in mesh.polygons: face.use_smooth=True
    attr=mesh.color_attributes.new(name='Col',type='BYTE_COLOR',domain='POINT')
    for el,i in zip(attr.data,indices): el.color_srgb=C[i]
    uv=mesh.uv_layers.new(name='Wind')
    for loop in mesh.loops: uv.data[loop.index].uv=W[indices[loop.vertex_index]]
    loom=mesh.uv_layers.new(name='Weave')
    for loop in mesh.loops: loom.data[loop.index].uv=weave.get(indices[loop.vertex_index],(0,0))
    mesh.uv_layers.active_index=0
    ob=bpy.data.objects.new(name,mesh)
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
