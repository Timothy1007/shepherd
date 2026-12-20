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
pieces={'Feet':range(torso_start),'Down':range(torso_start,len(V))}

def drape(name,rails,pigment,phase,weight,gauge):
    first=len(V)
    n,m=36,18
    front,back=[],[]
    paths=[[Vector((.24,0,2.43))]+r for r in rails]
    for j in range(n+1):
        t=.016+.984*j/n
        span=[curve(path,t) for path in paths]
        row=[]
        for i in range(m+1):
            u=i/m
            tipSide=1 if phase==2.3 else 0
            taper=0 if phase==.5 else .96*t**7
            fan=u+(tipSide-u)*taper
            fold=pi*(2.45*fan+.34*sin(5*t+phase)+.38*t)+phase
            pleat=sin(fold)+.23*sin(2*fold+.5)
            p=curve(span,u)
            # Round the trailing corners while keeping a long feather-like point.
            turn=t**6*sin(pi*u)*(1-taper)
            if phase!=.5:
                # Taper the cloth into one flexible tip, never a square-cut end.
                tip=span[-1] if phase==2.3 else span[0]
                p=p.lerp(tip,taper)
                p.x+=turn*.054
                p.z+=turn*.045
            else:
                p.z+=.09*t**4*sin(12*u+1)
            p.y+=t*(.044*pleat+.006*sin(21*fan+4*t))
            if phase>=2.3:
                if phase==2.3: p.y-=.042*sin(t*2.3)
                p.y-=.009*t*sin(17*fan+2*t)
                p.z+=.008*t*cos(17*fan+2*t)
            p.z+=t*t*(.037*cos(fold)+.006*sin(3*fold))
            p.x+=.028*t*sin(fold+3*t)
            tone=.91-.126*pleat+.05*cos(fold+.6)+.025*sin(19*u+3*t)+rng.uniform(-.023,.023)
            tone*=.82+.18*sin(t*pi*.8)
            c=pigment
            # A woven selvedge catches the light without changing yarn colour.
            if i in (0,m): tone*=1.11
            if j==n: tone*=.94
            w=(weight*t**1.55,3.65*t+phase+.91*fan+.19*sin(fold))
            k=point(p,dye(c,tone),w)
            # UV2 encodes loom direction, span across the vane and cloth class.
            weave[k]=(t,(u+2)+10*round(phase*10))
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

    pieces["Mantle_"+name.replace(" ","_")]=range(first,len(V))

# The mantle grows from a single point. Rear vanes arch above the denser,
# trailing undercoat. The two near vanes turn back to show their pale lining.
drape('Twilight lining',[
 [(-.18,.24,1.99),(-.78,.36,1.28),(-1.25,.28,.83),(-1.49,-.06,.49)],
 [(-.05,.37,1.94),(-.41,.57,1.23),(-.83,.44,.70),(-1.08,-.04,.38)],
 [(.34,.37,1.93),(.43,.56,1.27),(.27,.43,.79),(-.32,-.14,.50)],
 [(.54,.08,1.96),(.69,.24,1.32),(.65,.19,1.02),(.41,-.09,.53)]],
 '48466f',.5,0.33,0.012)
drape('Midnight crest',[
 [(-.27,.14,2.11),(-1.03,.19,1.57),(-1.87,.19,1.72),(-2.46,.16,1.15)],
 [(-.29,.23,2.13),(-1.12,.32,1.72),(-1.84,.42,1.97),(-2.38,.30,1.47)],
 [(-.31,.32,2.16),(-1.21,.46,1.82),(-1.74,.53,1.98),(-2.13,.48,1.67)]],
 '35438b',.7,0.54,0.011)
drape('Jade crest',[
 [(-.23,-.04,2.07),(-1.07,-.09,1.52),(-1.84,-.09,1.47),(-2.24,-.17,.96)],
 [(-.27,.01,2.09),(-1.14,.02,1.64),(-1.98,.03,1.82),(-2.39,-.05,1.18)],
 [(-.30,.05,2.12),(-1.19,.11,1.69),(-2.02,.12,1.78),(-2.37,.09,1.36)]],
 '57bda6',2.6,0.61,0.004)
drape('Indigo flight',[
 [(-.16,-.27,1.96),(-.75,-.35,1.31),(-1.44,-.33,1.03),(-1.91,-.31,.57)],
 [(-.21,-.21,2.03),(-.86,-.29,1.43),(-1.53,-.25,1.23),(-1.97,-.24,.84)],
 [(-.23,-.15,2.07),(-1.02,-.21,1.51),(-1.72,-.19,1.46),(-2.08,-.21,.98)]],
 '3a4896',1.2,0.52,0.011)
drape('Far shoulder',[
 [(.46,-.27,2.04),(.61,-.35,1.54),(.65,-.30,1.01),(.59,-.21,.64)],
 [(.55,-.16,2.04),(.76,-.21,1.54),(.88,-.10,1.13),(.86,-.04,.79)],
 [(.60,.01,2.04),(.83,-.03,1.55),(.79,.01,1.18),(.91,.09,.92)]],
 '317f81',1.4,0.42,0.01)
drape('Short inner lip',[
 [(.32,-.38,2.02),(.38,-.55,1.59),(.52,-.51,1.14),(.35,-.48,.77)],
 [(.39,-.31,2.02),(.47,-.47,1.62),(.63,-.43,1.22),(.49,-.41,.95)],
 [(.45,-.32,2.02),(.54,-.45,1.63),(.64,-.37,1.25),(.64,-.32,.82)]],
 'ffdfad',.9,0.37,0.011)
drape('Kingfisher mantle',[
 [(.09,-.39,1.98),(-.17,-.61,1.47),(-.68,-.69,.93),(-.91,-.72,.32)],
 [(.02,-.38,1.99),(-.31,-.64,1.44),(-.92,-.71,1.06),(-1.12,-.76,.71)],
 [(-.08,-.35,2.00),(-.44,-.58,1.53),(-1.09,-.62,1.14),(-1.61,-.65,.64)],
 [(-.14,-.31,2.01),(-.57,-.49,1.58),(-1.22,-.44,1.33),(-1.80,-.42,1.04)]],
 '489987',1.7,0.5,0.011)
drape('Moonlit silk',[
 [(.06,-.40,1.96),(-.32,-.71,1.40),(-.94,-.89,1.12),(-1.24,-.81,.72)],
 [(-.02,-.39,1.99),(-.46,-.70,1.49),(-1.08,-.89,1.49),(-1.55,-.87,1.33)],
 [(-.13,-.34,2.01),(-.58,-.70,1.61),(-1.15,-.76,1.52),(-1.72,-.78,1.03)]],
 'ffebc6',2.3,0.62,0.004)
# Short overlapping amber pinions frame the dark opening; no separate hat.
drape('Sun pinion',[
 [(.19,-.54,2.01),(.06,-.78,1.87),(-.27,-.9,1.74),(-.91,-.96,1.58)],
 [(.02,-.52,2.04),(-.19,-.74,1.97),(-.43,-.79,1.83),(-.72,-.88,1.7)],
 [(-.12,-.44,2.09),(-.28,-.46,2.01),(-.54,-.49,1.89),(-.73,-.74,1.77)]],
 'ffb940',1.9,0.4,0.019)
drape('Sun counterfold',[
 [(.22,-.50,2.04),(.35,-.65,1.94),(.45,-.68,1.75),(.57,-.57,1.49)],
 [(.38,-.43,2.08),(.46,-.58,1.97),(.55,-.57,1.80),(.62,-.45,1.63)],
 [(.48,-.35,2.12),(.54,-.43,2.00),(.61,-.47,1.81),(.69,-.32,1.58)]],
 'ffae37',2.0,0.36,0.018)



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
# UV encodes wind amplitude and travel phase. Bells share their tips' motion.
ribbon_start=len(V)
pieces["Porcelain"]=range(mask_start,ribbon_start)
# Separate depth lanes allow projected crossings without knotting the streamers.
for h,(length,end,width,c,depth,phase) in enumerate([
 (2.28,2.11,.066,navy,.41,1.5),(1.43,2.41,.052,gold,.30,3.1),
 (2.80,1.65,.094,milk,.18,4.6),(1.89,2.17,.05,sea,.02,2.1),
 (3.02,2.43,.057,milk,-.15,.2),(2.50,2.48,.067,'ffa638',-.32,4.3),
 (1.19,2.35,.038,'cd5223',-.48,2.8)]):
    start=len(V)
    last=None
    for j in range(53):
        t=j/52
        wave=(8.4+.48*h)*t+phase
        x=.24-length*t
        z=2.43+(end-2.43)*t**1.28+.145*sin(wave)*t**.66+.12*sin(t*pi)
        y=depth*(1-(1-t)**3)+.042*t*sin(wave+.8)
        w=(t**1.35*(.56+.035*h),t*6+phase)
        roll=1.09*sin(wave*.87)+.18
        r=width*.5*(.36+.64*min(1,t*9,(1-t)*14))
        row=[]
        for u in (-1,0,1):
            v=point((x,y+r*(u*sin(roll)+.19*u*u),z+r*u*cos(roll)),
                    dye(c,.94+.095*cos(roll+u)+.04*u),w)
            weave[v]=(-2,t)
            row.append(v)
        if last:
            for a in (0,1):
                f=(last[a],last[a+1],row[a+1],row[a])
                F.extend([f,f[::-1]])
        last=row
    bell((x,y,z),w)
    pieces[f"Streamer_{h+1}"]=range(start,len(V))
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
    if not name.startswith("Streamer"):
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
