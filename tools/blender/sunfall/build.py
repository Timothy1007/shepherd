"""Sunfall trail. Reuse surveyed shelf edges, leaving the CliffPath collision mesh intact."""
from pathlib import Path
from math import sin, cos, pi
from random import Random
import json
import bpy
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
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.select_set(True)
    vertices.clear()
    faces.clear()
    colours.clear()


# Sedimentary beds share a long tilt. Local joints cut across them, with a narrow dark return inside each split.
def ledge(line, cave=False):
    profile = [
        (-.10, .98, 0x914438), (.10, .91, 0xa14c39), (.32, .65, 0xb05840),
        (.345, .62, 0x863939), (.36, .78, 0xa14a35), (.41, .94, 0xc46a45),
        (.435, .52, 0xe48b54), (.61, .61, 0xc66b46), (.84, .46, 0xbc593a),
        (.856, .43, 0x993f33), (.88, .69, 0xd37946), (.965, .62, 0xe38c52),
        (1, .29, 0xf3ad68), (1, -.93, 0xe99457)]
    prev = None
    last = None
    for i, (x,z,nx,nz,top,foot) in enumerate(line):
        phase = .86*x + .59*z
        depth = .17*sin(phase)+R(-.09,.09)
        if cave:
            depth += .62*max(0,1-abs(x+22)/5)
        cut = i%5 == 3 and i+1 < len(line)
        row = []
        end = -1 if not i else 1 if i==len(line)-1 else 0
        for t,offset,code in profile:
            h = foot+(top-foot)*t + min(1-t,t)*(.56*sin(phase+t)+.16*cos(phase*2))
            d = offset+depth+.12*sin(phase*2+5*t)+R(-.032,.032)
            if cave and abs(x+22)<=1.27:
                h = max(h,foot)
            # Turn the bed back into the hill at its exposed ends.
            along = end*(.25-.55*t+.15*sin(8*t))
            d -= abs(end)*(.35+.22*t)
            row.append((x+nx*d-nz*along,z+nz*d+nx*along,h-.045-abs(end)*.19*t))
        def join(a,b,gain):
            for j,(_,_,code) in enumerate(profile[1:]):
                pts = [a[j],b[j],b[j+1],a[j+1]]
                face(pts,pigment(code,gain*R(.96,1.04)))
        if prev:
            join(prev,row,R(.91,1.05))
        else:
            face(row[::-1],pigment(0x994635))
        if end:
            back = [(xx-.83*nx-.34*nz*end,zz-.83*nz+.34*nx*end,y-.12) for xx,zz,y in row]
            join(row,back,.91)
        if cut:
            split = [(a+.045*(-nz)-nx*.17,b+.045*nx-nz*.17,h+.04) for a,b,h in row]
            prev = [(a+.12*(-nz),b+.12*nx,h+.065) for a,b,h in row]
            join(row,split,.57)
            join(split,prev,.84)
        else:
            prev = row
        if cave and abs(x+22)<2:
            if i and last:
                a,b = last,row[0]
                face([a,(a[0],11.65,a[2]),(b[0],11.65,b[2]),b],pigment(0x743334))
        last = row[0]
    face(prev,pigment(0xa25338))


a = anchors
ledge(a['high_south'][::-1]+a['high_corner']+a['high_east'])
ledge(a['mid_south'][::-1]+a['mid_corner']+a['mid_east'][:2])
ledge(a['mid_east'][2:])
for strip in (a['west'][:4],a['west'][4:14],a['west'][14:]):
    ledge(strip)
mount = a['mountain']
lip = [[-22+x,11.18,0,-1,17.88,h] for x,h in
       [(-1.88,10.28),(-1.35,10.32),(-1.23,12.18),(-.63,12.54),(.53,12.42),(1.12,12.08),(1.36,10.31),(1.94,10.34)]]
ledge(mount[:5]+lip+mount[5:],True)
# Flaking slabs interrupt the exposed rim, with a shallow overhang and a sand-coloured upper face.
def slab(x,z,y,w,depth,h):
    loop = [(cos(i*pi/4)*R(.84,1.19),sin(i*pi/4)*R(.84,1.19)) for i in range(8)]
    lean = R(-.12,.09)
    for k,(size,height,code) in enumerate([(1,-1,0),(1.04,-.36,0x9c4735),(.97,-.13,0xc86a3f),(.81,0,0xe69653)]):
        ring = [(x+dx*w*size,z+dz*depth*size,y+h*(height+lean*dx+.065*dz)) for dx,dz in loop]
        if k:
            for j in range(8):
                face([lower[j-1],lower[j],ring[j],ring[j-1]],pigment(code,R(.91,1.07)))
        lower = ring
    face(ring,pigment(0xf0a463,R(.95,1.09)))


for strip in [a['west'],a['mid_south'],a['high_south'],a['mid_east'],a['high_east']]:
    for i,(x,z,nx,nz,top,foot) in enumerate(strip):
        if i%9 not in [0,1,5,7]:
            continue
        slab(x+nx*.14,z+nz*.14,top+R(.05,.16),R(.49,.91),R(.5,.85),R(.56,.99))
        if i%3 == 0:
            slab(x-.53*nz,z+.53*nx,top+R(.12,.29),.37,.33,.47)
for side in [-1,1]:
    slab(-22+side*1.86,10.48,10.92,.81,.61,1.03)
    slab(-22+side*1.82,10.57,11.93,.59,.57,1.25)
slab(-22.37,10.45,13.09,1.97,.82,.68)
slab(-23.24,10.19,13.34,1.21,.67,.51)
finish("Escarpment")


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

# Umbrella thorn. Keep the main fork on the axis of the original trunk.
wood,light = pigment(0x61312b),pigment(0x96553a)
fork = (.25,.03,2.29)
stalk((0,0,0),(.09,.04,1.45),.32,.19,wood,light)
stalk((.09,.04,1.4),fork,.2,.15,light,wood)
for i in range(6):
    angle = i*2.4
    dx,dz = cos(angle),sin(angle)
    stalk((.57*dx,.57*dz,0),(.06,.02,.73),.095,.16,wood,wood)
    joint = (.25+.93*dx,.93*dz,2.35+.09*i)
    stalk(fork if i>1 else (.09,.04,1.42),joint,.139,.072,wood,light)
    for j in [-1,0,1]:
        x,z,y = (.32+dx*1.63-dz*j*.59,dz*1.51+dx*j*.59,2.81+i*.145+R(-.08,.08))
        stalk(joint,(x,z,y),.079,.037,light,wood)
        green = rng.choice([0x899642,0xabb043,0x999f33,0xaab44b])
        for k in range(4):
            px,pz = x+R(-.62,.62),z+R(-.46,.46)
            radius = R(.39,.69)
            if not k:
                px,pz,radius = x,z,.92
            h = y+.055*k
            # Uneven overlapping leaf cushions, with warm light grazing the top.
            rays = [(cos(q*pi/5)*R(.79,1.14),sin(q*pi/5)*R(.72,1.05)) for q in range(10)]
            tone = R(.82,1.21)
            for layer,(width,rise,col) in enumerate([(.37,-.23,0x384937),(.98,-.06,0x637435),
                                                     (.89,.105,green),(.54,.216,green)]):
                crown = [(px+radius*x*width,pz+radius*z*width,h+rise+R(-.054,.054)) for x,z in rays]
                if layer:
                    for q in range(10):
                        face([base[q-1],base[q],crown[q],crown[q-1]],pigment(col,tone*R(.73,.96)))
                base = crown
            face(crown,pigment(green,tone*1.13))
finish("Thorn")
bpy.ops.export_scene.fbx(filepath=str(out / 'Sunfall.fbx'), use_selection=True, object_types={'MESH'},
                         apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                         bake_space_transform=True, mesh_smooth_type='FACE', colors_type='SRGB', add_leaf_bones=False)
