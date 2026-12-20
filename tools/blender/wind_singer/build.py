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
        size=rng.uniform(.127,.211)
        last=None
        for k,width in enumerate((.118,.152,.112,.003)):
            u=k/3
            q=t+size*u
            row=[]
            for side in (-1,0,1):
                b=a+side*width-.035*u*u
                v=coat(b,q)+Vector((-.044*u*u,-(.012+.036*u+.012*(1-abs(side))),.018*sin(i)*u))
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
    n,m=36,20 if trim or phase==2.3 else 16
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
            c=palette[min(len(palette)-1,int(u*len(palette)))]
            if trim and i<=trim:
                c='c66023' if i in (0,trim) else 'ffc052'
                tone=.94+.09*cos(fold)
            if j<7: c=['a44824','bf5320','d7702a','e69639','f2ad44','ffbd54','ffcd6c'][j]
            # Raise only the cool yarns, leaving ivory, ochre and binding intact.
            if int(c[:2],16)<int(c[4:],16): tone*=1.12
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

    pieces[name]=range(first,len(V))

# The mantle grows from a single point. Rear vanes arch above the denser,
# trailing undercoat. The two near vanes turn back to show their pale lining.
drape('Twilight lining',[
 [(-.18,.24,1.99),(-.78,.36,1.28),(-1.25,.28,.83),(-1.49,-.06,.49)],
 [(-.05,.37,1.94),(-.41,.57,1.23),(-.83,.44,.70),(-1.08,-.04,.38)],
 [(.34,.37,1.93),(.43,.56,1.27),(.27,.43,.79),(-.32,-.14,.50)],
 [(.54,.08,1.96),(.69,.24,1.32),(.65,.19,1.02),(.41,-.09,.53)]],
 ['414474','554c77','70607b','424776'],.5,.28,.009)
drape('Midnight crest',[
 [(-.27,.14,2.11),(-1.03,.19,1.57),(-1.87,.19,1.72),(-2.46,.16,1.15)],
 [(-.29,.23,2.13),(-1.12,.32,1.72),(-1.84,.42,1.97),(-2.38,.30,1.47)],
 [(-.31,.32,2.16),(-1.21,.46,1.82),(-1.74,.53,1.98),(-2.13,.48,1.67)]],
 ['403e76','273471','394e93'],.7,.54,.008)
drape('Jade crest',[
 [(-.23,-.04,2.07),(-1.07,-.09,1.52),(-1.84,-.09,1.47),(-2.24,-.17,.96)],
 [(-.27,.01,2.09),(-1.14,.02,1.64),(-1.98,.03,1.82),(-2.39,-.05,1.18)],
 [(-.30,.05,2.12),(-1.19,.11,1.69),(-2.02,.12,1.78),(-2.37,.09,1.36)]],
 ['297674','46ab99','76c0a2'],2.6,.61,.005)
drape('Indigo flight',[
 [(-.16,-.27,1.96),(-.75,-.35,1.31),(-1.44,-.33,1.03),(-1.91,-.31,.57)],
 [(-.21,-.21,2.03),(-.86,-.29,1.43),(-1.53,-.25,1.23),(-1.97,-.24,.84)],
 [(-.23,-.15,2.07),(-1.02,-.21,1.51),(-1.72,-.19,1.46),(-2.08,-.21,.98)]],
 ['384384','2c356f','495896'],1.2,.45,.008,5)
drape('Far shoulder',[
 [(.43,-.17,2.04),(.58,-.25,1.54),(.65,-.22,1.01),(.59,-.21,.64)],
 [(.52,-.08,2.04),(.71,-.14,1.54),(.88,-.10,1.13),(.86,-.04,.79)],
 [(.55,.01,2.04),(.72,-.03,1.55),(.79,.01,1.18),(.91,.09,.92)]],
 ['30516e','308a86','363c76'],1.4,.33,.006)
drape('Short inner lip',[
 [(.32,-.36,2.02),(.38,-.51,1.59),(.52,-.51,1.14),(.35,-.48,.77)],
 [(.39,-.31,2.02),(.47,-.47,1.62),(.63,-.43,1.22),(.49,-.41,.95)],
 [(.45,-.26,2.02),(.54,-.41,1.63),(.64,-.37,1.25),(.64,-.32,.82)]],
 ['ffebca','ffe0ad','b97339'],.9,.29,.006,4)
drape('Kingfisher mantle',[
 [(.09,-.39,1.98),(-.17,-.61,1.47),(-.68,-.69,.93),(-.91,-.72,.32)],
 [(.02,-.38,1.99),(-.31,-.64,1.44),(-.92,-.71,1.06),(-1.12,-.76,.71)],
 [(-.08,-.35,2.00),(-.44,-.58,1.53),(-1.09,-.62,1.14),(-1.61,-.65,.64)],
 [(-.14,-.31,2.01),(-.57,-.49,1.58),(-1.22,-.44,1.33),(-1.80,-.42,1.04)]],
 ['6eb19e','398e83','387575','529b8d'],1.7,.46,.008,5)
drape('Moonlit silk',[
 [(.06,-.40,1.96),(-.32,-.71,1.40),(-.94,-.89,1.12),(-1.24,-.81,.72)],
 [(-.02,-.39,1.99),(-.46,-.70,1.49),(-1.08,-.89,1.49),(-1.57,-.87,1.32)],
 [(-.13,-.34,2.01),(-.58,-.70,1.61),(-1.15,-.76,1.52),(-1.78,-.77,1.13)]],
 ['ffedc7','ffdfa8','fff4d9'],2.3,.56,.004)
# Short overlapping amber pinions frame the dark opening; no separate hat.
drape('Sun pinion',[
 [(.19,-.54,2.01),(.06,-.78,1.87),(-.27,-.9,1.74),(-.91,-.96,1.58)],
 [(.02,-.52,2.04),(-.19,-.74,1.97),(-.43,-.79,1.83),(-.72,-.88,1.7)],
 [(-.12,-.44,2.09),(-.28,-.46,2.01),(-.54,-.49,1.89),(-.73,-.74,1.77)]],
 ['de722a','ffc058','ffda7d'],1.9,.16,.006,6)
drape('Sun counterfold',[
 [(.22,-.45,2.04),(.35,-.58,1.94),(.45,-.59,1.75),(.57,-.57,1.49)],
 [(.38,-.39,2.08),(.46,-.51,1.97),(.55,-.49,1.80),(.62,-.45,1.63)],
 [(.48,-.24,2.12),(.54,-.36,2.00),(.61,-.34,1.81),(.69,-.32,1.58)]],
 ['ffc154','ffd576','cd6225'],2.0,.12,.006,5)
silk_end=len(F)


# Red binding at the root of the vanes, tapering into the streamers.
lathe((.24,0,2.43),[(-.096,.112,.103,'9f4222'),(-.072,.097,.097,'ffb33a'),
    (-.038,.079,.074,'b54322'),(-.018,.067,.065,'ef8324'),
    (.017,.044,.043,'a73c21'),(.114,.009,.009,'ffbc45')],16)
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
    V[i]=Matrix.Rotation(-.32,3,'X')@((Vector(V[i])-pivot)*.42)+Vector((.089,-.67,1.45))
    weave[i]=(-1,0)
# UV encodes wind amplitude and travel phase. Bells share their tips' motion.
ribbon_start=len(V)
# Separate depth lanes allow projected crossings without knotting the streamers.
for h,(length,end,width,c,depth,phase) in enumerate([
 (2.28,2.11,.066,navy,.41,1.5),(1.43,2.41,.052,gold,.30,3.1),
 (2.80,1.65,.094,milk,.18,4.6),(1.89,2.17,.05,sea,.02,2.1),
 (3.02,2.43,.057,milk,-.15,.2),(2.50,2.48,.067,'ffa638',-.32,4.3),
 (1.19,2.35,.038,'cd5223',-.48,2.8)]):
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
