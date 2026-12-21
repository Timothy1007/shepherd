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
def bell(p,w,pigment):
    x,y,z=p
    w=(-w[0],0)
    first=len(V)
    rod(p,(x,y,z-.052),.008,.006,'703428',w)
    oval((x,y,z-.049),.019,.019,.02,gold,w)
    # A single twisted glass ribbon inside the clear, open dome.
    last=None
    for i in range(21):
        t=i/20
        a=t*3*pi
        r=.047*sin(pi*t)
        row=[]
        for j in range(6):
            b=j*pi/3
            row.append(point((x+(r+.019*cos(b))*cos(a),y+(r+.019*cos(b))*sin(a),
                              z-.068-.117*t+.021*sin(b)),('ffb025' if j<3 else 'e03318'),w))
        if last: join(last,row)
        last=row
    rod((x,y,z-.14),(x,y,z-.246),.005,.004,'733e31',w)
    oval((x,y,z-.213),.012,.012,.014,gold,w)
    last=None
    for i in range(9):
        t=i/8
        row=[]
        for side in (-1,1):
            v=point((x+.034*side-.043*t*t,y+side*.013*cos(3*t),z-.24-.146*t),
                    'f5d18b' if i==1 else pigment,w)
            weave[v]=(-4,t)
            row.append(v)
        if last:
            f=(last[0],last[1],row[1],row[0])
            F.extend([f,f[::-1]])
        last=row
    shell=len(V)
    last=None
    for i in range(13):
        a=-.96+2.51*i/12
        r=.088*cos(a)
        row=[point((x+r*cos(j*pi/10),y+r*sin(j*pi/10),z-.133+.084*sin(a)),milk,w) for j in range(20)]
        if last: join(last,row)
        last=row
    for i in range(shell,len(V)): weave[i]=(-3,0)
    tilt=Matrix.Rotation(pi/6,3,'Y')
    for i in range(first,len(V)): V[i]=tilt@(Vector(V[i])-Vector(p))+Vector(p)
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
    r=.04+.65*sin(t*1.91)**.58
    return Vector((.24-.33*t*t+.87*r*sin(a),-.85*r*cos(a),1.91-1.10*t+.058*sin(6*a+2*t)*t))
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
        size=rng.uniform(.12,.204)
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

def streamer(name,length,width,pigment,anchor):
    start=len(V)
    n,m=36,4
    thickness=.004
    x,y,z=anchor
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
                p=(x-distance,y-face*thickness*.5,z+across)
                v=point(p,pigment,(distance,across))
                weave[v]=(-2,t)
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
    bell((x-length,y,z),(length,0),pigment)
    pieces[name]=range(start,len(V))

# Contour feathers keep a convex vane and a softer, paler leading edge.
# Only the tips bend freely. Long primary feathers have a second shallow
# split just inside the edge so the silhouette reads against sandstone.
def plume(a,b,c,d,width,axis,palette,phase,weight,primary=False):
    a,b,c,d=map(Vector,(a,b,c,d))
    axis=Vector(axis).normalized()
    last=None
    steps=58 if primary else 13
    cuts={}
    for sign in (-1,1):
        for offset in ([.34,.51,.63,.74,.85] if primary else [.67]):
            cuts[sign,round(steps*(offset+rng.uniform(-.042,.042)))]=rng.uniform(.22,.52)
    # Sweep the barbs toward the tip. Cuts in the margin follow this
    # sweep, leaving a continuous central shaft and two unequal vanes.
    for j in range(steps+1):
        t=j/steps
        row=[]
        for l in range(16 if primary else 8):
            angle=l*pi/(8 if primary else 4)
            x=cos(angle)
            notch=cuts.get((1 if x>0 else -1,j),0)
            x*=1-notch*abs(x)**3
            v=t+(.125 if primary else .18)*abs(x)*sin(pi*t)
            s=1-v
            center=a*s**3+3*b*v*s*s+3*c*v*v*s+d*v**3
            tangent=((b-a)*s*s+2*(c-b)*s*v+(d-c)*v*v).normalized()
            n=tangent.cross(axis).normalized()
            side=n.cross(tangent)
            roll=(.37 if primary else .22)*sin(4.6*v+phase)
            side=side*cos(roll)+n*sin(roll)
            n=tangent.cross(side)
            r=width*(.009+sin(pi*v)**.72*(1.1-.18*v))
            arch=.16*x*x+.083*sin(angle)
            p=center+side*(r*x*(1-.14*x))+n*(r*arch)
            k=point(p,palette[0],(weight*v*v,phase+2.5*v))
            weave[k]=(-6-t,x)
            blend=min(1,.12+t*.94)
            light=1.04+.13*x-.105*abs(x)+.027*sin(j*2.45+phase)+.095*t
            for channel in range(3):
                u=2*channel
                low,high=[int(tone[u:u+2],16) for tone in palette]
                C[k][channel]=min(1,light*(low+(high-low)*blend)/255)
            row.append(k)
        if last: join(last,row)
        else: F.append(row[::-1])
        last=row
    F.append(last)

# Windward edges and the trailing tips are intentionally staggered.
indigo=('272755','414f99')
jade=('245775','4bb4a0')
honey=('bc5721','ffc559')
ivory=('ba804a','fff1bf')
lake=('253a66','388690')
violet=('302957','65619c')
for i,(mid,turn,end,w,color) in enumerate([
    ((-.67,.18,1.60),(-1.66,.18,2.10),(-2.46,.12,1.04),.276,indigo),
    ((-.86,.22,1.39),(-1.80,.22,1.96),(-2.19,.18,1.11),.208,lake),
    ((-.79,-.14,1.37),(-1.67,-.18,2.06),(-2.28,-.21,.76),.235,jade),
    ((-.59,-.27,1.03),(-1.67,-.28,1.41),(-1.99,-.26,.48),.255,indigo),
    ((-.52,.16,.61),(-1.33,.17,1.03),(-1.69,.08,.31),.255,violet),
    ((-.56,-.38,1.19),(-1.33,-.48,1.59),(-1.77,-.50,.88),.143,ivory),
    ((-.61,-.46,.91),(-1.08,-.51,1.11),(-1.39,-.52,.42),.147,lake),
    ((-.42,-.56,1.14),(-.87,-.54,.98),(-1.07,-.57,.68),.108,ivory)]):
    start=len(V)
    plume((.14,mid[1]*.65,1.69-i*.077),mid,turn,end,w,(0,0,1),color,i*1.31,1-i*.055,True)
    pieces[f'Flight_{i+1}']=range(start,len(V))

# Rounded shoulder with several ranks of overlapping coverts.
start=len(V)
for band in range(3):
    for i in range(14):
        a=(i+.45*(band%2))*pi/7
        def shell(radius,z,trail):
            return (.16+radius*sin(a)-trail,-radius*.92*cos(a),z)
        palette=([jade,lake,jade,honey,indigo,ivory,lake],[lake,indigo,jade,indigo,lake,indigo,ivory],
                 [indigo,violet,indigo,lake,indigo,indigo,lake])[band][(i+3*band)%7]
        radius=.47+.07*band
        z=1.94-.15*band
        plume(shell(.13+band*.10,z,0),shell(radius*.83,z-.01,.015),shell(radius,z-.16,.06),
              shell(radius+.06,z-.32-rng.random()*.13,.15+band*.045),.145,
              (cos(a),sin(a),0),palette,a,.10)
pieces['Coverts']=range(start,len(V))

# Suspended ruff, with a true central opening and uneven banks of curled down.
start=len(V)
def collar(a,r,h):
    return (.19+r*.94*cos(a),r*.88*sin(a),2.419+h+.048*cos(a+.35)+.018*sin(3*a)+.023*sin(a))
def fleece(a,b,loft=0):
    return Vector(collar(a,.302+(.134+loft)*cos(b),(.21+loft)*sin(b)))
def sunlit(p,b,light):
    k=point(p,'ffffff')
    weave[k]=(-9,sin(b))
    mix=.5+.5*sin(b)
    C[k]=[min(1,light*c) for c in (.98+.06*mix,.55+.37*mix,.24+.48*mix)]+[1]
    return k
last=None
for i in range(49):
    a=i*pi/24
    row=[sunlit(fleece(a,j*pi/10),j*pi/10,.91) for j in range(20)]
    if last: join(row,last)
    last=row
# Fine bent locks lie along the ring, with smaller flyaways along its silhouette.
for i in range(620):
    a=rng.uniform(-pi,pi)
    b=rng.uniform(-1.54,2.26)
    fine=i%3==0
    length=rng.uniform(.062,.137)
    width=rng.uniform(.012,.024) if fine else rng.uniform(.028,.054)
    lift=rng.uniform(.038,.074) if fine else rng.uniform(.022,.062)
    tone=rng.uniform(.94,1.09)
    drift=rng.uniform(-.38,.35)
    last=None
    for j,factor in enumerate((.56,1,.62,.018)):
        t=j/3
        row=[]
        for side in (-1,0,1):
            angle=a+sin(a)*t*length*1.6
            h=b+side*width*factor/.19+drift*t+.25*sin(pi*t)
            loft=-.012+lift*t+.026*sin(pi*t)+.008*(1-abs(side))
            p=fleece(angle,h,loft)+Vector((-length*t*t*.64,0,.018*t))
            row.append(sunlit(p,h,tone*(.88+.21*t+.055*(1-abs(side)))))
        if last:
            for l in (0,1):
                face=(last[l],row[l],row[l+1],last[l+1])
                F.append(face if sin(a)>0 else face[::-1])
        last=row
pieces['Ruff']=range(start,len(V))
mask_start=len(V)
lathe((.045,-.485,1.41),[(z,x,y,'ffffff') for z,x,y in [
    (-.167,.014,.012),(-.14,.067,.025),(-.069,.109,.047),(.036,.128,.053),
    (.104,.114,.042),(.147,.071,.028),(.157,.02,.013)]],24)
for k in (-1,1):
    oval((.045+k*.053,-.534,1.419),.015,.010,.019,'141628')
pivot=Vector((.045,-.485,1.41))
for i in range(mask_start,len(V)):
    V[i]=Matrix.Rotation(-.32,3,'X')@((Vector(V[i])-pivot)*.47)+Vector((-.048,-.719,1.474))
    weave[i]=(-1,0)
pieces["Porcelain"]=range(mask_start,len(V))
for h,(length,width,color) in enumerate([
    (2.26,.073,'325194'),(1.51,.068,'f59928'),(2.69,.077,milk),(1.86,.062,sea),(1.08,.058,'d45420')]):
    streamer(f'Streamer_{h+1}',length,width,color,collar(pi-.70+.35*h,.345,.024))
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
