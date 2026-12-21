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
def bell(p,pigment):
    x,y,z=p
    w=(0,0)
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
    for i in range(first,first+8): weave[i]=(-5,0)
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
    r=.04+.65*sin(t*1.91)**.58+.185*max(0,1-t/.32)**2
    return Vector((.24-.33*t*t+.87*r*sin(a),-.85*r*cos(a),1.95-1.14*t+.058*sin(6*a+2*t)*t))
blues=['303369','353f78','3a4b80','374e7d','40658a','567e92']
last=None
for j in range(13):
    t=j/12
    row=[point(coat(i*pi/24,t),blues[min(5,int(t*5))],(.16*t*t,t*2)) for i in range(48)]
    if last: join(row,last)
    last=row
F.append(last[::-1])
# Overlapping down. Each curved lock lifts away at the belly and breaks
# into shorter guard hairs near the silhouette. Roots stay in the blue core.
for j in list(range(9))+[-3,-2,-1]:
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
                    dyeIndex=min(5,int(q*4.55))
                    tint=shade+.12*u+.08*(1-abs(side))+.09*fine
                    col=''.join('%02x'%round(int(blues[dyeIndex][l:l+2],16)*tint) for l in (0,2,4))
                    row.append(point(v,col,(.104*q*q+.059*u*u,q*2+.34*sin(a*5)+.38*u)))
                if last:
                    for l in (0,1): F.append((last[l],row[l],row[l+1],last[l+1]))
                last=row

weave={}
pieces={'Feet':range(torso_start),'Down':range(torso_start,len(V))}

rng=Random(124)
# Contour feathers keep a convex vane and a softer, paler leading edge.
# Only the tips bend freely. Long primary feathers have a second shallow
# split just inside the edge so the silhouette reads against sandstone.
def plume(a,b,c,d,width,palette,phase):
    a,b,c,d=map(Vector,(a,b,c,d))
    last=None
    steps=58
    cuts={}
    for sign in (-1,1):
        for offset in [.34,.51,.63,.74,.85]:
            cuts[sign,round(steps*(offset+rng.uniform(-.042,.042)))]=rng.uniform(.22,.52)
    # Sweep the barbs toward the tip. Cuts in the margin follow this
    # sweep, leaving a continuous central shaft and two unequal vanes.
    for j in range(steps+1):
        t=j/steps
        row=[]
        for l in range(16):
            angle=l*pi/8
            x=cos(angle)
            notch=cuts.get((1 if x>0 else -1,j),0)
            x*=1-notch*abs(x)**3
            v=t+.125*abs(x)*sin(pi*t)
            s=1-v
            center=a*s**3+3*b*v*s*s+3*c*v*v*s+d*v**3
            tangent=(b-a)*s*s+2*(c-b)*s*v+(d-c)*v*v
            tangent.y=0
            tangent.normalize()
            n=Vector((0,1,0))
            side=n.cross(tangent)
            r=width*(.009+sin(pi*v)**.72*(1.1-.18*v))
            arch=.048*x*x+.066*sin(angle)
            p=center+side*(r*x*(1-.14*x))+n*(r*arch)
            k=point(p,palette[0],(v,phase))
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
# Lay the train in separate planes. The front pairs frame the mask like
# open lapels, turning down the breast before the wind catches the tips.
for i,(root,mid,turn,end,w,color) in enumerate([
    ((-.07,.08),(-.88,.08,2.07),(-1.66,.08,2.10),(-2.46,.08,1.04),.276,indigo),
    ((-.06,.17),(-.88,.20,1.99),(-1.80,.20,1.96),(-2.19,.20,1.11),.208,lake),
    ((-.08,-.03),(-.93,-.06,1.96),(-1.67,-.06,2.06),(-2.28,-.06,.76),.235,jade),
    ((-.06,-.12),(-.97,-.20,1.73),(-1.67,-.20,1.51),(-1.99,-.20,.79),.255,indigo),
    ((-.02,.245),(-1.03,.42,1.87),(-1.43,.42,1.24),(-1.78,.42,.92),.205,violet),
    ((.035,-.205),(-.88,-.38,1.76),(-1.33,-.35,1.59),(-1.77,-.35,.88),.143,ivory),
    ((.11,-.249),(-.80,-.53,1.56),(-1.08,-.50,1.11),(-1.39,-.50,.81),.147,lake),
    ((.17,-.284),(-.68,-.70,1.45),(-.87,-.65,1.14),(-1.13,-.65,.91),.108,ivory),
    ((.12,-.30),(-.49,-.86,1.79),(-.55,-.78,1.32),(-1.07,-.78,1.04),.165,jade),
    ((.19,-.31),(-.33,-1.05,1.69),(-.27,-.93,1.23),(-.94,-.93,1.08),.131,indigo),
    ((.35,-.13),(.91,-.70,1.79),(.71,-.60,1.16),(.14,-.60,.87),.149,indigo),
    ((.29,-.22),(.69,-.91,1.64),(.54,-.84,1.18),(.09,-.84,1.00),.134,jade)]):
    start=len(V)
    plume((*root,1.952),mid,turn,end,w,color,i*1.31)
    pieces[f'Flight_{i+1}']=range(start,len(V))

# Fitted ruff, with a true central opening and uneven banks of curled down.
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
    row=[sunlit(fleece(a,j*pi/10),j*pi/10,.978) for j in range(20)]
    if last: join(row,last)
    last=row
# Broad overlapping locks share a low-contrast base with the collar.
for i in range(138):
    a=rng.uniform(-pi,pi)
    b=rng.uniform(-1.54,2.26)
    length=rng.uniform(.095,.17)
    width=rng.uniform(.052,.088)
    lift=rng.uniform(.027,.055)
    tone=rng.uniform(.985,1.035)
    drift=rng.uniform(-.28,.22)
    last=None
    for j,factor in enumerate((.68,1,.76,.045)):
        t=j/3
        row=[]
        for side in (-1,0,1):
            angle=a+sin(a)*t*length*1.6
            h=b+side*width*factor/.19+drift*t+.25*sin(pi*t)
            loft=-.012+lift*t+.026*sin(pi*t)+.008*(1-abs(side))
            p=fleece(angle,h,loft)+Vector((-length*t*t*.64,0,.018*t))
            row.append(sunlit(p,h,tone*(.95+.075*t+.025*(1-abs(side)))))
        if last:
            for l in (0,1):
                face=(last[l],row[l],row[l+1],last[l+1])
                F.append(face if sin(a)>0 else face[::-1])
        last=row
# Seat the lower edge against the blue down. Halve volume, not diameter.
collar_scale=.5**(1/3)
for i in range(start,len(V)):
    V[i]=Vector((.16,0,1.986))+(Vector(V[i])-Vector((.19,0,2.419)))*collar_scale
pieces['Ruff']=range(start,len(V))
mask_start=len(V)
lathe((.045,-.485,1.41),[(z,x,y,'ffffff') for z,x,y in [
    (-.167,.014,.012),(-.14,.067,.025),(-.069,.109,.047),(.036,.128,.053),
    (.104,.114,.042),(.147,.071,.028),(.157,.02,.013)]],24)
for k in (-1,1):
    oval((.045+k*.053,-.534,1.419),.015,.010,.019,'141628')
pivot=Vector((.045,-.485,1.41))
for i in range(mask_start,len(V)):
    V[i]=Matrix.Rotation(-.32,3,'X')@((Vector(V[i])-pivot)*.47)+Vector((.151,-.756,1.612))
    weave[i]=(-1,0)
pieces["Porcelain"]=range(mask_start,len(V))
# Lean over the planted legs, leaving the mask rigid.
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
# Detached chimes, previewed in orbit. Unity tracks the upper eyelet of each dome.
for h,color in enumerate(('325194','f59928',milk,sea,'d45420')):
    start=len(V)
    a=h*2*pi/5
    bell((.29-1.53*cos(a),-.19-1.27*sin(a),1.36),color)
    pieces[f'Chime_{h+1}']=range(start,len(V))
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
