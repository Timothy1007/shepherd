"""Blender 5.2: build the resting Spring Bearer in metres, looking along +X."""
import bpy
from mathutils import Vector,Quaternion
from math import sin,cos,pi,sqrt
from pathlib import Path
from random import Random
base=Path(__file__).resolve().parent
dest=base.parents[2]/'pet-prototype/Assets/Resources/Cozy'
bpy.ops.wm.read_factory_settings(use_empty=True)
rng=Random(821)
R=rng.uniform
V,F,C=[],[],[]
sun='ffd585'
clay='bb5531'
bark='733a29'
dark='48242b'
def pt(p,c,k=1):
    V.append(tuple(p))
    C.append(tuple(min(1,int(c[i:i+2],16)*k/255) for i in (0,2,4))+(1,))
    return len(V)-1
def bridge(a,b):
    for i in range(len(a)):
        F.append((a[i-1],a[i],b[i],b[i-1]))
def oval(p,r,c,n=10,m=6,tilt=0,noise=0):
    q=Quaternion((0,1,0),tilt)
    for j in range(m+1):
        t=pi*(j/m-.5)
        a=max(.025,cos(t))
        row=[]
        for i in range(n):
            u=i*2*pi/n
            v=Vector((r[0]*cos(u)*a,r[1]*sin(u)*a,r[2]*sin(t)))
            row.append(pt(Vector(p)+q@v*R(1-noise,1+noise),c,(.88+.15*sin(t))*R(.965,1.035)))
        if j:bridge(last,row)
        else:F.append(row[::-1])
        last=row
    F.append(row)
def stem(path,c,n=8):
    prev=None
    for j,(*pos,r) in enumerate(path):
        axis=(Vector(path[min(j+1,len(path)-1)][:3])-Vector(path[max(0,j-1)][:3])).normalized()
        u=axis.cross(Vector((0,1,0))).normalized()
        if not u.length:u=axis.orthogonal().normalized()
        if prev is not None:
            u=(prev-axis*prev.dot(axis)).normalized()
        v=axis.cross(u)
        row=[pt(Vector(pos)+r*(u*cos(i*2*pi/n)+v*sin(i*2*pi/n)),c if isinstance(c,str) else c[j],.95+.07*cos(i*2*pi/n)) for i in range(n)]
        if j:bridge(last,row)
        else:F.append(row[::-1])
        last=row
        prev=u
    F.append(row)
def line(a,b,r,c):
    stem([(*a,r),(*b,r*.8)],c,5)
# Ochre flanks and folded limbs. Paint follows each ellipsoid.
def marked(p,r,c,size,rays):
    oval(p,r,c,26,16)
    def surface(a,b):
        v=Vector((a,-1,b+.34)).normalized()
        return Vector(p)+Vector([v[k]*(r[k]+.018) for k in range(3)])
    def mark(a,b):
        f=[]
        for i in range(4):
            t=i/3
            side=(a+(b-a)*t)
            pair=[pt(surface((side*cos(theta))/r[0],(side*sin(theta))/r[2]),sun) for theta in angles]
            if i:
                face=(f[0],pair[0],pair[1],f[1])
                F.extend((face,face[::-1]))
            f=pair
    for i in range(48):
        angles=[(i+j)*pi/24 for j in (0,1)]
        mark(size*.41,size*.56)
    for i in range(rays):
        angles=[i*2*pi/rays+j*.073 for j in (-1,1)]
        mark(size*.74,size*R(1.1,1.29))
oval((-.78,0,.93),(2.11,.96,.90),'a74b30',26,13)
for s in (1,-1):
    y=s*.72
    oval((-1.92,y,.35),(1.02,.41,.36),'9c4229',16,8)
    stem([(-2.25,y,.49,.28),(-1.73,y,.28,.27),(-.88,y,.18,.19),(-.25,y,.17,.15)],clay,12)
    oval((-.24,y,.17),(.49,.25,.17),'c66036')
    for j in range(3):oval((.085,y+(j-1)*.128,.155),(.19,.075,.11),'de9852')
    marked((-2.04,y*.77,.91),(.91,.59,.83),'c35a34',.54,10)
    oval((-1.76,y*1.21,.65),(.99,.28,.29),'b54c2e',16,9,-.49)
    marked((.01,y*.89,1.19),(.82,.56,.86),'bf5430',.54,12)
    stem([(.25,y*1.15,1.1,.31),(-.21,y*1.22,.62,.24),(-.415,y*1.24,.36,.201),(-.447,y*1.25,.296,.198),(-.374,y*1.25,.241,.198),(.27,y*1.25,.22,.17),(1.04,y*1.25,.19,.18)],'bb522e',14)
    oval((-.405,y*1.25,.286),(.262,.218,.218),'b9532f',16,8,-.10)
    marked((1.06,y*1.25,.195),(.48,.265,.21),'c15a32',.155,8)
    for j in range(3):oval((1.42,y*1.25+(j-1)*.145,.15),(.17,.082,.12),'e4914b')
# Long tapered muzzle, closed crescent lids and three ivory bands.
stem([(-.57,0,1.26,.67),(.04,0,1.47,.74),(.62,0,1.60,.57),(1.12,0,1.56,.43),(1.57,0,1.34,.34),(1.88,0,1.13,.29),(2.14,0,1.03,.22)],['ac462d','c35a32','b04c29','a34728','b74c2c','bd582f',clay],18)
oval((1.88,-.025,1.17),(.54,.40,.415),'be5831',22,12,.50)
stem([(2.06,-.04,1.09,.32),(2.195,-.06,.994,.285),(2.21,-.06,.98,.281),(2.26,-.07,.934,.27),(2.273,-.071,.921,.265),(2.354,-.078,.854,.245),(2.37,-.08,.84,.24),(2.414,-.09,.795,.226),(2.426,-.092,.783,.222),(2.505,-.107,.702,.194),(2.52,-.11,.688,.19),(2.56,-.12,.64,.179),(2.71,-.15,.43,.134),(2.8,-.18,.21,.071),(2.825,-.2,-.012,.016)],['bb5130',clay,sun,sun,clay,clay,sun,sun,clay,clay,sun,'e58d42','efad55','ffc466','ffc466'],20)
for s in (-1,1):
    y=-.025+s*.385
    oval((1.936,y,1.277),(.137,.048,.085),'8c3826',14,7,.46)
    oval((1.938,y+s*.025,1.306),(.131,.048,.081),'da7139',14,7,.46)
    stem([(1.83,y+s*.042,1.313,.008),(1.86,y+s*.066,1.258,.016),(1.92,y+s*.078,1.227,.018),(1.98,y+s*.069,1.222,.014),(2.035,y+s*.038,1.244,.006)],dark)
# Living acacia with a forked trunk and wind-pruned crown.
stem([(.63,0,1.52,.35),(.83,.02,1.95,.22),(.72,.02,2.21,.17),(.40,.03,2.42,.124),(.08,.08,2.54,.065),(-.18,.11,2.76,.027)],bark,11)
stem([(.75,0,2.11,.16),(1.06,0,2.38,.112),(1.63,.02,2.48,.083),(1.98,.03,2.70,.03)],bark)
for x,y,z,r in [(-.27,.05,2.83,.75),(.40,.13,2.98,.81),(.71,-.27,2.77,.52),(1.53,.10,2.75,.69),(2.04,0,2.63,.69)]:
    start=(.45,.03,2.39) if x<1 else (1.44,.02,2.43)
    for j in range(7):
        a=j*2.4
        q=(x+cos(a)*r*.57,y+sin(a)*r*.54,z+R(-.065,.065))
        stem([(*start,.052),((q[0]+start[0])*.5,q[1]*.6,z-.2,.029),(*q,.012)],bark,5)
        oval(q,(r*.58,r*.48,R(.082,.128)),rng.choice(['d7981f','e3ac32','d59625','f1bf38','b87c1e']),9,5,noise=.14)
# A miniature meadow. Keep the nest visible above the near flank.
for i in range(108):
    x=R(-2.55,.06); y=R(-.68,.46)
    z=.93+.88*sqrt(max(0,1-((x+.78)/2.11)**2-(y/.96)**2))
    z=max(z,1.19+.82*sqrt(max(0,1-(x/.82)**2-((abs(y)-.64)/.56)**2)) if x>-.7 else 0,
          .91+.79*sqrt(max(0,1-((x+2.04)/.91)**2-((abs(y)-.55)/.59)**2)) if x<-1.2 else 0)
    if abs(x+1.04)<.38 and abs(y+.23)<.36: continue
    oval((x,y,z),(.18,.15,.139),rng.choice(['94933b','c48d27','c8a235','a5a444']),7,4,noise=.16)
    for j in range(4):
        h=R(.13,.35);dx=R(-.12,.12)
        f=[pt((x-.027,y,z),'70833d'),pt((x+.027,y,z),'aba240'),pt((x+dx,y+R(-.1,.1),z+h),'f7c43e')]
        F.extend([f,f[::-1]])
    if i%2==0:
        c=rng.choice(['ffe274','ffc72c','f37c33','fff3af'])
        for k in range(5):
            a=k*2*pi/5
            oval((x+.056*cos(a),y+.056*sin(a),z+.19),(.046,.047,.042),c,5,3)
        oval((x,y,z+.216),(.039,.039,.032),'d66c20',5,3)
for x,y,z in [(-2.1,-.66,1.68),(-1.74,-.65,1.62),(-.43,-.64,1.73),(-2.48,-.51,1.55)]:
    for i in range(11):
        a=i*2.4
        oval((x+.132*cos(a),y+.12*sin(a),z+.035*i/4),(.109,.076,.073),'799259' if i<6 else 'afba64',7,4,-cos(a)*.55)
    oval((x,y,z+.14),(.085,.08,.078),'f38548',8,5)
for j in range(3):
    for i in range(9-j*2):
        oval((-.86+.095*j+.026*sin(i),-1.02-.02*j,1.74-i*.083),(.062,.058,.081),'bdad3e',6,4)
# Nest and family.
oval((-1.04,-.24,1.94),(.39,.31,.16),bark)
for j in range(5):
    for i in range(15):
        def twig(k):
            a=k*2*pi/15+j*.3
            return (-1.04+(.32+.018*j)*cos(a),-.24+(.24+.014*j)*sin(a),1.94+.033*j+R(-.028,.028))
        line(twig(i),twig(i+1.2),.022,rng.choice(['754127','ab6230','d79549']))
def bird(x,y,z,s,d):
    def pos(a,b,c):return (x+a*d*s,y+b*s,z+c*s)
    oval(pos(0,0,.14),(.165*s,.104*s,.132*s),'f8d790',11,7,-.22*d)
    oval(pos(.103,0,.268),(.102*s,.095*s,.102*s),'ffdfa0')
    oval(pos(-.041,-.08,.15),(.118*s,.039*s,.071*s),'c66538',10,6,-.25*d)
    stem([(*pos(-.08,0,.11),.058*s),(*pos(-.285,0,.055),.013*s)],'ae542e')
    stem([(*pos(.17,0,.266),.039*s),(*pos(.27,0,.25),.003*s)],'cb6423')
    for side in (-1,1):oval(pos(.14,side*.085,.288),(.021*s,.018*s,.02*s),dark,7,5)
bird(-1.18,-.24,1.98,.73,1)
bird(-.91,-.25,1.98,.68,-1)
bird(-1.98,-.34,1.89,1.02,1)
bird(1.66,-.14,2.82,1.12,-1)
mesh=bpy.data.meshes.new('SpringBearer')
mesh.from_pydata(V,[],F)
mesh.update()
attr=mesh.color_attributes.new(name='Col',type='BYTE_COLOR',domain='POINT')
for el,col in zip(attr.data,C):el.color_srgb=col
obj=bpy.data.objects.new('SpringBearer',mesh)
bpy.context.collection.objects.link(obj)
obj.select_set(True)
bpy.context.view_layer.objects.active=obj
for a in bpy.context.screen.areas:
    if a.type=='VIEW_3D':a.spaces.active.shading.color_type='VERTEX'
bpy.ops.export_scene.fbx(filepath=str(dest/'SpringBearer.fbx'),use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,use_triangles=True,colors_type='SRGB',bake_anim=False,axis_forward='-Z',axis_up='Y')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(base/'SpringBearer.blend'))
