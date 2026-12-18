"""The light eater kit. Coordinates in Unity metres, facing +Z. Blender 5."""
import bpy
from math import sin, cos, pi, sqrt, exp
from mathutils import Vector as V
from pathlib import Path
from random import Random

bpy.ops.wm.read_factory_settings(use_empty=True)
out = Path(__file__).resolve().parents[3] / "pet-prototype/Assets/Resources/Cozy/CozyLightPup.fbx"
rng = Random(727)
ink, coat, dusk, blue = 0x262045, 0x5355b6, 0x363568, 0x686acf
milk, peach, butter, aqua = 0xffe6bb, 0xe9a377, 0xffd683, 0x46f7e2
up, front = V((0,1,0)), V((0,0,1))
verts, faces, colors = [], [], []


def point(p, color, light=1, alpha=1):
    def linear(shift):
        f = ((color >> shift) & 255)/255
        return min(1, light*((f+.055)/1.055)**2.4)
    colors.append(tuple(linear(i) for i in (16,8,0))+(alpha,))
    verts.append(V(p))
    return len(verts)-1


def join(a,b):
    for i in range(max(len(a),len(b))):
        faces.append(tuple(dict.fromkeys([a[(i-1)%len(a)],a[i%len(a)],b[i%len(b)],b[(i-1)%len(b)]])))


def xyz(v):
    return (-v.x,-v.z,v.y)


def finish(name, pivot):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([xyz(p-V(pivot)) for p in verts],[],[f[::-1] for f in faces])
    attr = mesh.color_attributes.new(name="Down",type="BYTE_COLOR",domain="POINT")
    attr.data.foreach_set("color",[c for col in colors for c in col])
    for poly in mesh.polygons:
        poly.use_smooth = True
    mesh.update()
    obj = bpy.data.objects.new(name,mesh)
    obj.location = xyz(V(pivot))
    bpy.context.collection.objects.link(obj)
    verts.clear()
    faces.clear()
    colors.clear()
    return obj


def oval(center, size, color, tilt=0, n=16, alpha=1):
    for j in range(n//2+1):
        b = pi*(2*j/n-.5)
        row = []
        for i in range(1 if j in (0,n//2) else n):
            a = 2*pi*i/n
            x,y,z = size[0]*sin(a)*cos(b),size[1]*sin(b),size[2]*cos(a)*cos(b)
            p = V(center)+V((x*cos(tilt)-y*sin(tilt),x*sin(tilt)+y*cos(tilt),z))
            row.append(point(p,color,1+.14*sin(b),alpha))
        if j:
            join(prev,row)
        prev = row


def lock(knots, color, flat=1, ref=front, n=10, steps=4, alpha=1, plume=False):
    # Parallel transport keeps the cross section continuous through the curl.
    path = []
    data = [V(k) for k in knots]
    for i in range(len(data)-1):
        a,b,c,d = data[max(i-1,0)],data[i],data[i+1],data[min(i+2,len(data)-1)]
        for j in range(steps):
            t = j/steps
            path.append(b+.5*t*((c-a)+t*((2*a-5*b+4*c-d)+t*(3*(b-c)+d-a))))
    path.append(data[-1])
    frames = []
    for i,p in enumerate(path):
        u = i/(len(path)-1)
        tangent = (path[min(i+1,len(path)-1)]-path[max(i-1,0)]).to_3d().normalized()
        cross = ref.cross(tangent).normalized()
        ref = tangent.cross(cross).normalized()
        frames.append((p.to_3d(),cross*p.w,ref*p.w*flat))
        row = []
        for k in range(1 if i in (0,len(path)-1) else n):
            a = k*2*pi/n
            r = max(.0001,p.w) if i and i<len(path)-1 else 0
            pos = p.to_3d()+r*(cross*cos(a)+ref*sin(a)*flat)
            tone = .75+.31*u+.075*sin(3*a+.8*u)
            row.append(point(pos,color, tone,alpha))
        if i:
            join(prev,row)
        prev = row
    if plume:
        dress_plume(frames)


def dress_plume(frames):
    def skin(i,a,h):
        p,x,y = frames[i]
        return p+(x*cos(a)+y*sin(a))*(1+h)
    # Follow the surface tangent, letting the fur rise at the ends only.
    for k in range(49):
        angle = k*2.4
        start = rng.randint(5,29)
        end = start+rng.randint(5,9)
        width = rng.uniform(.012,.026)
        path = []
        for j in range(5):
            i = start+round((end-start)*j/4)
            p = skin(i,angle+.06*j,[-.2,-.06,.008,.054,.135][j])
            path.append((*p,width*[0,.99,.92,.54,0][j]))
        lock(path,rng.choice([coat,coat,0x5d60bc,0x6165c6]),.45,(p-frames[end][0]).normalized(),8,2)
    # Two turquoise markings, one on the dorsal side and one facing the cheek.
    for direction in [V((0,1,-1)),V((0,0,1))]:
        _,x,y = frames[34]
        from math import atan2
        angle = atan2(direction.dot(y),direction.dot(x))
        for j in range(10):
            t = j/9
            i = 29+j
            w = .38*sin(t*pi)**.62*(.42+t)
            row = []
            for k in range(9):
                a = angle+w*(k/4-1)
                row.append(point(skin(i,a,.019),aqua,1,.08))
            if j:
                join(prev,row)
            prev = row


def mirrored(side, path, *args, **kwargs):
    lock([(x*side,y,z,r) for x,y,z,r in path],*args,**kwargs)


# A small pear-shaped torso with the paws tucked underneath.
oval((0,.173,-.078),(.161,.142,.206),coat,n=30)
oval((0,.116,-.037),(.133,.092,.17),milk,n=26)
weight_groups = []
for s in (-1,1):
    hind = len(verts)
    oval((s*.118,.113,-.154),(.073,.085,.092),blue,s*.4)
    heel = len(verts)
    oval((s*.133,.029,-.144),(.056,.05,.077),milk)
    shoulder = len(verts)
    oval((s*.111,.082,.077),(.056,.097,.064),dusk,s*.3)
    wrist = len(verts)
    oval((s*.104,.009,.11),(.051,.049,.064),milk)
    for k in range(3):
        oval((s*(.082+k*.022),-.003,.156),(.016,.023,.021),milk,n=10)
    weight_groups.append((s,hind,heel,shoulder,wrist,len(verts)))
    for i in range(3):
        mirrored(s,[(.117,.17+i*.02,-.1,0),(.15,.17+i*.02,-.135,.026),(.174,.15+i*.02,-.196,.001)],coat,.63,up)
    for i in range(7):
        y = .109+i*.021
        mirrored(s,[(.095,y,-.045,0),(.141,y,-.082,.024),(.161,y+.006,-.121,.018),
                    (.175,y+.031,-.16,0)],blue if i%3==0 else coat,.68,up,8,3)
torso_points = verts.copy()
torso = finish("Body",(0,.17,0))


def rig_body():
    data = bpy.data.armatures.new("FlightRig")
    obj = bpy.data.objects.new("FlightRig",data)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.mode_set(mode='EDIT')
    groups = {}

    def joint(name,start,end,parent=None):
        bone = data.edit_bones.new(name)
        bone.head, bone.tail = xyz(V(start)),xyz(V(end))
        bone.parent = parent
        groups[name] = torso.vertex_groups.new(name=name)
        return bone

    hips = joint("Hips",(0,.17,-.16),(0,.17,-.04))
    chest = joint("Chest",(0,.17,-.04),(0,.17,.10),hips)
    limbs = {}
    for side,a,b,c,d,e in weight_groups:
        suffix = "L" if side<0 else "R"
        for front_leg,first,paw,last in [(True,c,d,e),(False,a,b,c)]:
            base = ("Fore" if front_leg else "Hind")+suffix
            start = (.099*side,.154,.067) if front_leg else (.112*side,.153,-.13)
            end = (.103*side,.045,.094) if front_leg else (.13*side,.077,-.153)
            joint(base+"Paw",end,(end[0],-.02,end[2]),joint(base,start,end,chest if front_leg else hips))
            for i in range(first,last):
                limbs[i] = (base,i>=paw,front_leg)
    bpy.ops.object.mode_set(mode='OBJECT')
    torso.modifiers.new("BodySkin",'ARMATURE').object = obj
    for i,p in enumerate(torso_points):
        if i in limbs:
            name,is_paw,fore = limbs[i]
            # Blend the shoulder into the chest while leaving the toes free.
            anchor = name if is_paw else ("Chest" if fore else "Hips")
            moving = name+"Paw" if is_paw else name
            weight = max(0,min(1,(((.062 if fore else .106) if is_paw else .17)-p.y)/(.048 if is_paw else .065)))
        else:
            anchor,moving = "Hips","Chest"
            weight = max(0,min(1,(p.z+.118)/.16))
        if weight<1:
            groups[anchor].add([i],1-weight,'REPLACE')
        if weight>0:
            groups[moving].add([i],weight,'REPLACE')


rig_body()

# One curved brush. The smaller locks emerge from inside its last third.
spine = [(0,.155,-.18,0),(0,.186,-.26,.068),(-.04,.27,-.39,.098),(-.125,.421,-.481,.137),
         (-.235,.541,-.451,.167),(-.345,.59,-.339,.149),(-.445,.568,-.217,.096),
         (-.49,.526,-.158,.06),(-.506,.494,-.134,0)]
lock(spine,coat,.92,front,32,7,plume=True)
edges = [len(verts)]
lock([(-.17,.49,-.46,0),(-.272,.504,-.396,.122),(-.381,.472,-.317,.107),
      (-.456,.409,-.263,.084),(-.472,.373,-.242,.056),(-.477,.352,-.237,0)],0x595dbd,.9,up,24,5)
edges.append(len(verts))
lock([(-.161,.42,-.471,0),(-.231,.423,-.41,.096),(-.302,.371,-.357,.073),
      (-.341,.316,-.328,.048),(-.348,.289,-.317,0)],0x6095c5,.86,up,20,5)
points = verts.copy()
pivot = V((0,.17,-.21))
tail = finish("Tail",pivot)


def rig_brush():
    rig = bpy.data.armatures.new("PlumeRig")
    obj = bpy.data.objects.new("PlumeRig",rig)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.mode_set(mode='EDIT')
    path = [pivot]+[V(k[:3]) for k in spine[1:6]]
    ends = [V(k[:3]) for k in (spine[-1],(-.477,.352,-.237),(-.348,.289,-.317))]
    bones, groups = [], []
    for i in range(8):
        bone = rig.edit_bones.new("Brush"+str(i))
        bone.head = xyz(path[min(i,5)])
        bone.tail = xyz(path[i+1] if i<5 else ends[i-5])
        if i:
            bone.parent = bones[min(i-1,4)]
        groups.append(tail.vertex_groups.new(name=bone.name))
        bones.append(bone)
    bpy.ops.object.mode_set(mode='OBJECT')
    tail.modifiers.new("PlumeSkin",'ARMATURE').object = obj
    # Project each fibre onto the shared curve. Overlapping weights soften the elbows.
    for index,p in enumerate(points):
        branch = int(index>=edges[0])+int(index>=edges[1])
        curve = path+[ends[branch]]
        def project(j):
            d = curve[j+1]-curve[j]
            t = max(0,min(1,(p-curve[j]).dot(d)/d.length_squared))
            return (p-curve[j]-d*t).length_squared, j+t
        u = min(project(j) for j in range(6))[1]
        if branch:
            u = max(u,4+max(0,min(2,(.54-p.y)*9)))
        weights = [max(0,1-abs(u-j-.45)/1.38)**2 for j in range(6)]
        for j,w in enumerate(weights):
            if w:
                groups[j if j<5 else 5+branch].add([index],w/sum(weights),'REPLACE')


rig_brush()

for s,name in [(-1,"WingL"),(1,"WingR")]:
    for i in range(2):
        mirrored(s,[(.06,.244,-.042,0),(.111,.31,-.094,.041),(.154+i*.056,.376-i*.032,-.146,.048),
                    (.182+i*.064,.411-i*.03,-.177,0)],0x8271b9 if i==0 else coat,.44,front,14)
    finish(name,(s*.082,.262,-.056))

# Squashed crown, and broad curved locks puffing out from underneath the eyes.
oval((0,.242,.108),(.228,.157,.16),coat,n=44)
oval((0,.177,.203),(.148,.078,.083),milk,n=28)
for s in (-1,1):
    oval((s*.158,.192,.128),(.114,.094,.108),milk,s*.23,26)
    oval((s*.134,.162,.203),(.115,.071,.072),milk,s*.25,24)
    for i in range(5):
        y = .118+i*.026
        mirrored(s,[(.109,y+.034,.175,0),(.175,y,.194,.047),(.234,y+.004,.171,.043),
                    (.265,y+.026,.147,.026),(.293-i*.004,y+.052,.131,0)],milk,.85,up,12)
    for i in range(11):
        x = .08+i*.014
        y = .108+3*(x-.11)**2
        mirrored(s,[(x,y+.042,.193,0),(x+.01,y+.019,.212,.021),
                    (x+.019,y,.212,.014),(x+.039,y-.013,.202,0)],0xffe4b2,.61,front,8,3)
    # A few fine tufts break the silhouette, all swept back away from the face.
    for i in range(16):
        y = rng.uniform(.13,.255)
        z = rng.uniform(.119,.178)
        x = .268-4*(y-.202)**2
        mirrored(s,[(x-.033,y,z,0),(x-.011,y+.002,z-.01,.013),
                    (x+.009,y+.014,z-.031,.009),(x+rng.uniform(.014,.026),y+.028,z-.057,0)],
                 rng.choice((milk,0xffedce,0xffdfad)),.6,up,7,2)
    for x,y,z,r in [(.166,.177,.274,.009),(.192,.194,.263,.008),(.194,.165,.262,.006)]:
        oval((s*x,y,z),(r*1.35,r,.006),aqua,s*.4,12,.12)
    mirrored(s,[(.088,.35,.129,0),(.153,.341,.105,.032),(.195,.321,.071,.023),(.212,.325,.046,0)],blue,.8)
oval((0,.181,.288),(.008,.005,.004),ink,n=10)
for s in (-1,1):
    mirrored(s,[(0,.159,.287,0),(.009,.164,.287,.0025),(.017,.158,.286,.002),(.02,.159,.285,0)],ink,n=6)
finish("Head",(0,.221,.102))

# Cambered eye patches: eyelid, butter crescent, lagoon iris and an off-centre pupil.
for s,name in [(-1,"EyeL"),(1,"EyeR")]:
    def eye(x,y,w,h,color,depth,alpha=1):
        for j in range(10):
            row=[]
            for i in range(1 if j==0 else 44):
                a = -s*i*pi/22
                u = x+w*cos(a)*j/9
                v = y+h*sin(a)*j/9
                if v>0:
                    v *= 1+.15*u
                xx = .093+u*.069
                yy = .263+v*.065+u*.026
                zz = .108+.16*sqrt(max(.01,1-(xx/.228)**2-((yy-.242)/.157)**2))
                zz += depth+.014*(1-u*u-v*v)
                row.append(point((s*xx,yy,zz),color,1,alpha))
            if j:
                join(prev,row)
            prev=row
    eye(0,0,1.06,1.08,ink,.004)
    eye(0,-.01,1,.989,butter,.005,.52)
    eye(-.076,-.20,.875,.762,0x307fa6,.006,.63)
    eye(-.062,-.42,.72,.525,aqua,.007,.27)
    eye(-.15,-.092,.62,.529,0x202450,.008)
    eye(-.32,.23,.159,.16,0xfffbe8,.009,.035)
    finish(name,(s*.093,.256,.256))

for s,name in [(-1,"FeelerL"),(1,"FeelerR")]:
    height = .083 if s==1 else 0
    mirrored(s,[(.059,.34,.158,0),(.104,.387,.139,.022),(.159,.398+height*.68,.121,.034),
                (.203,.385+height,.105,.023),(.221,.369+height,.097,0)],butter if s==1 else blue,.79,front,16,5)
    finish(name,(s*.074,.358,.146))

bpy.ops.export_scene.fbx(filepath=str(out),object_types={'MESH','ARMATURE'},add_leaf_bones=False,apply_unit_scale=True,
                         apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',
                         bake_space_transform=False,mesh_smooth_type='FACE',colors_type='SRGB',bake_anim=False)
