"""Sunfall trail. Reuse surveyed shelf edges, leaving the CliffPath collision mesh intact."""
from pathlib import Path
from math import sin, cos, pi
from random import Random
import json
import bpy
import bmesh
from mathutils import Matrix
import numpy as np

here = Path(__file__).resolve().parent
out = here.parents[2] / "pet-prototype/Assets/Resources/Cozy"
anchors = json.loads((here.parent / "cliff_path/anchors.json").read_text(encoding="utf-8"))
rng = Random(1217)
R = rng.uniform
bpy.ops.wm.read_factory_settings(use_empty=True)
vertices, faces, colours = [], [], []


def pigment(code, gain=1):
    def linear(i):
        v = ((code >> i) & 255) / 255
        return min(1, gain * (v / 12.92 if v < .04045 else ((v + .055) / 1.055) ** 2.4))
    return tuple(linear(i) for i in (16, 8, 0)) + (1,)


def face(points, colour):
    start = len(vertices)
    vertices.extend((-x, -z, h) for x, z, h in points)
    faces.append(tuple(range(start, len(vertices))))
    colours.extend(colour if isinstance(colour, list) else [colour] * len(points))


def finish(name):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    attr = mesh.color_attributes.new(name="Col", type='BYTE_COLOR', domain='POINT')
    attr.data.foreach_set('color', np.array(colours, dtype=np.float32).ravel())
    if name in ("Escarpment","Butte"):
        for polygon in mesh.polygons[:smooth_count]:
            polygon.use_smooth = True
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.select_set(True)
    vertices.clear()
    faces.clear()
    colours.clear()


# Positions in the surveyed path use (x, z, height). Keep the door aligned with MouthC.
DOOR_X = -22
FLOOR = 10.31
JAMB_X = 1.42
LINTEL = FLOOR + 2.23
smooth_count = 0


def surface(rows):
    """Shared vertices across the bed, including the return at the upper lip."""
    global smooth_count
    previous = None
    for row in rows:
        start = len(vertices)
        for j, (x,z,y,c) in enumerate(row):
            vertices.append((-x,-z,y))
            colours.append(c)
            if j and previous is not None:
                faces.append((previous+j-1,start+j-1,start+j,previous+j))
        previous = start
    smooth_count = len(faces)


def soften(points, count):
    # Cut the corners locally. Unlike a fitted sine curve this retains long straight runs and abrupt ledge breaks.
    for _ in range(count):
        values = np.asarray(points)
        near = .73*values[:-1]+.27*values[1:]
        far = .27*values[:-1]+.73*values[1:]
        points = np.vstack([values[0],np.stack([near,far],axis=1).reshape(-1,values.shape[1]),values[-1]])
    return points


def ledge(line, cave=False, ramp=False):
    dx,dz = line[1][0]-line[0][0],line[1][1]-line[0][1]
    if dz*line[0][2]-dx*line[0][3]<0:
        line = line[::-1]
    # Thin resistant beds jut out over darker, recessed, softer layers.
    profile = [
        (-.12,1.17,0x8b4235),(.045,1.06,0xb35a3c),(.12,.80,0xb55b3b),
        (.26,.67,0x9d4335),(.30,.62,0x823437),(.324,.84,0xa24936),
        (.36,.89,0xc36640),(.387,.81,0xe68c4f),(.415,.61,0xcb6e42),
        (.54,.49,0xb95236),(.66,.46,0xa54534),(.675,.51,0x943c31),
        (.69,.62,0xc1603f),(.72,.61,0xd07648),(.744,.49,0xd57b49),
        (.82,.43,0xb75235),(.89,.48,0xc05e39),(.943,.43,0xd77542),
        (.977,.28,0xed9654),(.995,.06,0xf4ac63),(1,-.36,0xef9d59),(.97,-1.25,0xd97d48)]
    stations = soften([list(p)+[R(-.16,.16)] for p in line],2)
    rows = []
    for i,(x,z,nx,nz,top,foot,rough) in enumerate(stations):
        length = max(.1,(nx*nx+nz*nz)**.5)
        nx,nz = nx/length,nz/length
        edge = max(0,1-min(i,len(stations)-1-i)/5)**2
        phase = .57*x+.76*z
        relief = .18*sin(phase)+.12*cos(1.71*phase)+rough
        seam = max(0,1-abs(((x*.91+z*.71)%4.63)-2.4)*3.3)
        opening = max(0,min(1,(1.67-abs(x-DOOR_X))/.32)) if cave else 0
        row = []
        for t,d,code in profile:
            mid = max(0,4*t*(1-t))
            # Modest tilt across the slab. Recess a few joints, leaving large areas of unbroken rock.
            height = foot+(top-foot)*t+mid*(.14*sin(phase*.69+t)+.07*cos(phase*1.41)+rough*.29)
            height -= edge*max(t,0)*.36
            offset = d+relief+.105*cos(phase+6*t)+.055*sin(phase*2-8*t)-.21*seam-.62*edge
            if ramp:
                offset *= .47
                height -= .14
            if cave:
                height = max(height,LINTEL+.13+(t+.12)*.48-(1-opening)*4)
                offset += .17*max(0,1-abs(x-DOOR_X)*.27)
                if abs(x-DOOR_X)<2.25:
                    offset = min(offset,z-10.17)
            colour = pigment(code,(.97+.07*cos(phase*1.3+t)-.2*seam)*R(.985,1.015))
            row.append((x+nx*offset,z+nz*offset,height-.042,colour))
        rows.append(row)
    surface(rows)
    # Close the ends into the terrain, avoiding a bright flat cross section.
    for row in (rows[0],rows[-1]):
        face([p[:3] for p in row],pigment(0x974934))


a = anchors
ledge(a['high_south'][::-1]+a['high_corner']+a['high_east'])
ledge(a['mid_south'][::-1]+a['mid_corner']+a['mid_east'][:2])
ledge(a['mid_east'][2:])
for strip in (a['west'][:4],a['west'][4:14],a['west'][14:]):
    ledge(strip)
mount = a['mountain']
lip = [[DOOR_X+x,11.18,0,-1,17.88,FLOOR] for x in [-2,-1.6,-1.3,-1,0,1,1.3,1.6,2]]
ledge(mount[:5]+lip+mount[5:],True)
for strip in a['ramp_walls']:
    ledge(strip,ramp=True)


def beam(cx,z,y,width,depth,height,tint,bevel):
    # Hand-cut arrises on the workshop timbers, inset into the natural recess.
    w,h = width/2,height/2
    b = bevel
    shape = [(-w+b,-h),(w-b,-h),(w,-h+b),(w,h-b),(w-b,h),(-w+b,h),(-w,h-b),(-w,-h+b)]
    for k,(along,inset,gain) in enumerate([(z,bevel*.48,1),(z+b,0,1.29),(z+depth,0,.71)]):
        loop = [(cx+x*(1-inset/w),along,y+v*(1-inset/h)) for x,v in shape]
        if k:
            for j in range(8):
                face([prev[j-1],loop[j-1],loop[j],prev[j]],pigment(tint,gain))
        else:
            face(loop,pigment(tint))
        prev = loop
    face(prev[::-1],pigment(tint,.48))


for sign in (-1,1):
    x = DOOR_X+sign*JAMB_X
    beam(x,9.97,FLOOR+1.1,.48,1.61,2.54,0x954429,.062)
    beam(x,9.88,FLOOR+.16,.55,.72,.49,0xc3764b,.058)
    beam(x,9.91,LINTEL-.18,.56,.82,.33,0x713326,.04)
    for y in [.48,1.93]:
        beam(x,9.898,FLOOR+y,.51,.29,.175,0x337579,.017)
        for dy in [-.095,.095]:
            beam(x,9.89,FLOOR+y+dy,.52,.28,.042,0xf0ae53,.008)
beam(DOOR_X,9.84,LINTEL+.21,3.94,1.75,.47,0x89402a,.065)
beam(DOOR_X,9.795,LINTEL+.46,4.07,.98,.115,0xd68742,.026)
beam(DOOR_X,9.817,LINTEL+.118,3.74,.08,.048,0xeab45d,.009)
for size,z,tint in [(.34,9.77,0xf3ae50),(.259,9.76,0x327476),(.126,9.75,0xffd37a)]:
    face([(DOOR_X+cos(k*pi/2)*size,z,LINTEL+.226+sin(k*pi/2)*size) for k in range(4)],pigment(tint))
# A dark recess hides the exposed cut terrain behind the posts during the low exit shot.
# Deepen the narrow passage behind the posts, retaining a clear centre for the tumble.
dark = pigment(0x24161a)
face([(-23.7,12.85,8),(-20.3,12.85,8),(-20.3,12.85,13.5),(-23.7,12.85,13.5)],dark)
for side in (-1,1):
    x = DOOR_X + side*1.18
    face([(x,10.12,FLOOR-.08),(x,12.86,FLOOR-.08),(x,12.86,LINTEL),(x,10.12,LINTEL)],
         [pigment(0x69352c),dark,dark,pigment(0x46221e)])
face([(-23.2,10,FLOOR+.015),(-20.8,10,FLOOR+.015),(-20.8,12.86,FLOOR+.035),(-23.2,12.86,FLOOR+.035)],
     [pigment(0xbd7451),pigment(0xbd7451),dark,dark])
finish("Escarpment")

# A rounded mantle for the remaining free-standing stacks west of the path and beside the valley.
def butte():
    beds = [(-.12,1,0x8d4336),(.08,1.01,0xac5039),(.29,.91,0xaa4937),(.315,.89,0x913a32),
            (.35,.95,0xc36340),(.38,.92,0xe38d54),(.43,.86,0xc26140),(.64,.84,0xba573c),
            (.67,.81,0xa84a34),(.70,.87,0xd27546),(.74,.82,0xe3894d),(.87,.78,0xc96641),
            (.885,.74,0x9d4833),(.905,.795,0xb95839),(.938,.79,0xd77243),(.985,.70,0xef9853),
            (1.01,.57,0xf5a661),(1.014,.01,0xeea05a)]
    rows = []
    for j in range(32):
        angle = j*pi/16
        row = []
        for h,r,code in beds:
            radius = r*(1+.065*sin(3*angle+2*h)+.035*cos(5*angle)-.06*max(0,cos(7*angle))**6)
            y = h+.042*sin(angle*2+h)*r+.025*cos(angle*4)*r
            row.append((radius*cos(angle)+.085*h,radius*sin(angle)+.075*h,y,pigment(code,R(.94,1.03))))
        rows.append(row)
    surface(rows+[rows[0]])
    face([row[-1][:3] for row in rows],pigment(0xeea05a))
    finish("Butte")


butte()


def stalk(start,end,radius,tip,base,glow):
    rings = []
    for (x,z,h),r in ((start,radius),(end,tip)):
        rings.append([(x+r*cos(i*2*pi/5),z+r*sin(i*2*pi/5),h) for i in range(5)])
    lo,hi = rings
    for i in range(5):
        face([lo[i-1],lo[i],hi[i],hi[i-1]],[base,base,glow,glow])
    face(hi,glow)


# Fleshy folded leaves with a pale keel. Inner spears stay upright, outer ones bend down to the sand.
for variant in range(2):
    for i in range(23):
        t = i/23
        angle = i*2.4
        dx,dz = cos(angle),sin(angle)
        length = R(.42,.66)*(1-t*.79)
        height = R(.55,.89)*(.44+.53*t)
        w = R(.06,.115)*(1-.47*t)
        def leaf(u,y,v):
            return (length*dx*u-w*v*dz,length*dz*u+w*v*dx,height*y)
        root = leaf(0,-.19,0)
        left,right = leaf(.43,.8,1),leaf(.43,.8,-1)
        mid,end = leaf(.46,.68,0),leaf(1,.77+t*.53,0)
        shade = pigment(0x344a44)
        tip = pigment(0xcdd782 if not variant else 0xf1b45b)
        green = pigment(0x79a877 if not variant else 0x9da44f,R(.75,1.14))
        for pts,g in [([left,mid],green),([mid,right],pigment(0x558571))]:
            face([root,*pts],[shade,g,g])
            face([*pts[::-1],end],[g,g,tip])
    if variant:
        for dx,dz,h in [(.17,.08,1.08),(-.18,.02,.89)]:
            stalk((0,0,0),(dx,dz,h),.021,.012,pigment(0x545639),pigment(0xb97931))
            for j in range(6):
                r = .084-.009*j
                y = h-.06+j*.054
                stalk((dx,dz,y),(dx,dz,y+.081),r*.74,r,pigment(0xc54222),pigment(0xff9022 if j<4 else 0xffda57))
    finish("Flame" if variant else "Sage")

for i in range(24):
    x,z = R(-.27,.27),R(-.18,.18)
    h = R(.18,.46)
    root = (x,z,-.065)
    bend = (x*1.25+.06,z*1.27,h*.64)
    end = (x*1.45+.18,z*1.52,h)
    w = R(.018,.041)
    base,tip = pigment(0x924d2a),pigment(rng.choice([0xffca60,0xf2ac42,0xd89a43,0xcac661]))
    edge = (bend[0]-w,bend[1]+w,bend[2])
    face([root,edge,bend],[base,tip,tip])
    face([bend,edge,end],tip)
    if i%4 == 0:
        stalk(end,(end[0]+.085,end[1],h+.115),.029,.004,tip,pigment(0xffe593))
finish("Oats")

for i in range(6):
    x,z,r = R(-.38,.38),R(-.21,.21),R(.048,.16)
    stalk((x,z,-.11),(x+.014,z,r*.41),r,r*.8,pigment(0x98402a),pigment(rng.choice([0xeb935a,0xc66940,0xf6aa62])))
finish("Flakes")

# Twisted boles and forked branches taper into fans of leaves, with open sky between crowns.
wood,lit = pigment(0x593331),pigment(0x946047)


def branch(start,elbow,end,width):
    stalk(start,elbow,width,width*.68,wood,lit)
    stalk(elbow,end,width*.7,width*.23,lit,wood)


def canopy(x,z,h,rx,rz,rise,palette):
    shade,green,gold = palette
    count = 21
    phase = R(0,6.28)
    rays = []
    for j in range(count):
        a = j*2*pi/count
        r = 1+.115*sin(5*a+phase)+R(-.13,.085)
        rays.append((rx*r*cos(a),rz*r*sin(a),R(-.13,.15)+.15*cos(a+phase)))
    for k,(radius,level,tone) in enumerate([(.18,-.86,shade),(.79,-.42,shade),
                                             (1,.12,green),(.73,.69,green),(.32,.93,gold)]):
        ring = [(x+u*radius+level*.09,z+v*radius,h+rise*(level+dh)) for u,v,dh in rays]
        if k:
            for j in range(count):
                col = pigment(tone,R(.88,1.12))
                face([prev[j-1],prev[j],ring[j],ring[j-1]],[lower,lower,col,col])
        prev,lower = ring,pigment(tone)
    face(ring,pigment(gold))
    # Paired brush-shaped leaves break up the silhouette at play distance.
    for i in range(58):
        a = i*2.4
        d = R(.28,1.02)
        dx,dz = cos(a),sin(a)
        u,v = x+dx*rx*d,z+dz*rz*d
        y = h+rise*(1.09-d*d+R(-.2,.09))
        length = rx*R(.14,.34)
        colour = pigment(gold if d<.66 or i%4==0 else green,R(.87,1.24))
        for twist in (-.46,.46):
            ex,ez = cos(a+twist),sin(a+twist)
            w = length*.25
            face([(u,v,y-rise*.28),(u+length*.44*ex+w*ez,v+length*.44*ez-w*ex,y),
                  (u+length*ex,v+length*ez,y+rise*.34),(u+length*.44*ex-w*ez,v+length*.44*ez+w*ex,y)],
                 [pigment(green,.76),colour,colour,colour])


def roots(size):
    for i in range(7):
        a = i*2.4
        dx,dz = cos(a),sin(a)
        stalk((dx*size*1.52,dz*size*1.52,-.2),(dx*size*.53,dz*size*.53,.55*size),size*.26,size*.29,wood,lit)


olive = (0x304e39,0x638b3e,0xafb84a)
amber = (0x41532e,0x93a23c,0xe7ad43)
teal = (0x234843,0x387867,0x78a65d)
for variant in range(2):
    roots(.46)
    fork = (.24,.03,1.92)
    stalk((0,0,-.12),(.17,-.04,1.28),.32,.176,wood,lit)
    stalk((.17,-.04,1.26),fork,.183,.155,lit,wood)
    for i in range(5):
        a = 2.4*i+variant*.84
        dx,dz = cos(a),sin(a)
        width = R(1.21,1.72)
        end = (.24+width*dx,width*dz,2.67+i*.206)
        branch(fork,(.26+dx*.76,dz*.74,2.14+i*.16),end,.134)
        for side in (-1,1):
            u,v,y = end
            tip = (u-side*dz*.55,v+side*dx*.55,y+.29)
            stalk(end,tip,.054,.026,wood,lit)
            canopy(*tip,R(.8,1.18),R(.62,.95),R(.29,.44),amber if (i+variant)%4==0 else olive)
    finish("Thorn"+str(variant))

# Fluted water-storing trunk, warm ochre bark and wide, cool crowns.
roots(1.29)
for k,(y,r) in enumerate([(-.36,1.56),(.26,1.4),(.83,1.24),(2.25,1.33),(3.32,1.19),(4.13,.94),(4.73,.57)]):
    ring = []
    for j in range(40):
        a = j*pi/20
        rib = max(0,cos(7*a+y*.29))**2
        w = r*(1+.055*sin(3*a+y*.6)+rib*(.035+.29*max(0,1-y)))
        ring.append((w*cos(a)+.14*sin(y),w*sin(a)+.08*y,y))
    if k:
        for j in range(40):
            tone = .88+.12*sin(j*1.17)+.07*cos(j*3)
            face([prev[j-1],prev[j],ring[j],ring[j-1]],pigment(0x98634a,tone*(.69 if k==1 else 1)))
    prev = ring
face(ring,wood)
for i in range(7):
    a = i*2.4
    dx,dz = cos(a),sin(a)
    joint = (dx*1.19,dz*1.19+.24,4.97+i*.14)
    branch((dx*.41,dz*.4+.25,3.82),(dx*.85,dz*.85+.27,4.41+i*.09),joint,.42)
    for side in (-1,1):
        tip = (dx*1.94-side*dz*.59,dz*1.94+side*dx*.59+.2,joint[2]+R(.46,.97))
        branch(joint,(dx*1.66,dz*1.66+.23,joint[2]+.26),tip,.173)
        canopy(*tip,1.26,.97,.49,teal if i%3 else olive)
finish("BottleTree")

for variant in range(2):
    for j in range(5):
        a = j*2.4
        x,z = .37*cos(a),.32*sin(a)
        if j==0:
            x,z = 0,0
        h = .49 if j==0 else R(.21,.36)
        stalk((0,0,-.09),(x,z,h),.059,.024,wood,lit)
        canopy(x,z,h,.4,.34,.29,amber if variant==0 and j!=2 else olive)
    finish("Brush"+str(variant))

for i in range(6):
    x,z,h = R(-.29,.29),R(-.23,.23),R(.15,.26)
    leaf = pigment(0x739340)
    face([(x-.012,z,-.04),(x+.012,z,-.04),(x+.032,z,h)],leaf)
    for j in range(5):
        a = j*2*pi/5+i
        dx,dz = .063*cos(a),.063*sin(a)
        face([(x+.03,z,h-.018),(x+dx-dz*.43+.03,z+dz+dx*.43,h+.022),
              (x+dx*1.21+.03,z+dz*1.21,h+.03),(x+dx+dz*.43+.03,z+dz-dx*.43,h+.022)],
             [pigment(0xffc744)]+[pigment(0xfffce1)]*3)
finish("MilkFlowers")

# The soil carries the continuous colour between these short strokes.
for variant, (root, tip) in enumerate([(0x547f34,0x9cc74b),(0x789335,0xd3d459),(0x396636,0x7fba52)]):
    for j in range(8):
        angle = j*2.4
        x,z = R(-.13,.13),R(-.11,.11)
        width = R(.022,.043)
        dx,dz = width*cos(angle),width*sin(angle)
        base = pigment(root,R(.86,1.1))
        face([(x-dx,z-dz,-.033),(x+dx,z+dz,-.033),(x+.044-2*dz,z+2*dx,R(.078,.182))],
             [base,base,pigment(tip,R(.86,1.13))])
    finish("Turf"+str(variant))

# Reuse exact fallen-block positions. Weld their flat facets and erode just the render copy.
bpy.ops.wm.fbx_import(filepath=str(out / 'CliffPath.fbx'))
for obj in list(bpy.context.selected_objects):
    if obj.name != 'Boulders':
        bpy.data.objects.remove(obj, do_unlink=True)
        continue
    obj.name = 'Talus'
    mesh = obj.data
    obj.data.transform(obj.matrix_world)
    obj.matrix_world = Matrix.Identity(4)
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.calc_area()<.000001], context='FACES')
    bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=.001)
    for _ in range(3):
        bmesh.ops.smooth_vert(bm,verts=list(bm.verts),factor=.41,use_axis_x=True,use_axis_y=True,use_axis_z=True)
    for polygon in bm.faces:
        polygon.smooth = True
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    assert mesh.color_attributes.get("Col")
for obj in bpy.context.scene.objects:
    obj.select_set(True)

bpy.ops.export_scene.fbx(filepath=str(out / 'Sunfall.fbx'), use_selection=True, object_types={'MESH'},
                         apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                         bake_space_transform=True, mesh_smooth_type='FACE', colors_type='SRGB', add_leaf_bones=False)
