"""Blender 5.2, run with --background --factory-startup --python build.py.
Coordinates here are metres along the river, across (+west), and up.
The colour and contact field are authored together so foam hugs the actual rock contours.
"""
from pathlib import Path
from math import sin, cos, pi, copysign
from random import Random
import re
import bpy
import numpy as np

assets = Path(__file__).resolve().parents[3] / "pet-prototype/Assets"
out = assets / "Resources/Cozy"
rng = Random(903)
R = rng.uniform
bpy.ops.wm.read_factory_settings(use_empty=True)
vertices, faces, colours = [], [], []
distance = np.full((512, 1536), 1.8, np.float32)
water = 1.72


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


def trace(a, b):
    # Distance to the shoreline, 32 samples per metre, origin (-40,-8).
    x, z = a[:2]
    u, v = b[0]-x, b[1]-z
    j = slice(max(0, int((min(z,b[1])+6.2)*32)), min(distance.shape[0], int((max(z,b[1])+9.8)*32)+1))
    i = slice(max(0, int((min(x,b[0])+38.2)*32)), min(distance.shape[1], int((max(x,b[0])+41.8)*32)+1))
    yy, xx = np.ogrid[j,i]
    xx = (xx+.5)/32-40-x
    yy = (yy+.5)/32-8-z
    t = np.clip((xx*u+yy*v)/(u*u+v*v+1e-9), 0, 1)
    distance[j,i] = np.minimum(distance[j,i], np.hypot(xx-u*t, yy-v*t))


def width(x):
    t = min(1, max(0, (x+7)/11))
    return 3.1+2.7*t*t*(3-2*t)


def bend(x):
    t = min(1, max(0, (-23-x)/14))
    return 3.9*t*t*(3-2*t)


def edge(x, side):
    # Sandbars taper out at both ends. Keep the berth, takeoffs and rock gaps clear.
    weight = max(0, min(1, (x+39)/2, (2.5-x)/2))
    delta = .25+.09*sin(x*1.44+side)+.13*cos(x*.76-side)+.054*sin(4.6*x+side)
    if side < 0 and -3.6 < x < -.4:
        delta *= .35
    return -.08-weight*delta


def shore(x, side):
    w, wet = width(x), edge(x, side)
    toe = .18+.06*sin(x*2.4+side)
    inland = 1.54+.48*sin(x*1.1+side)+.2*cos(x*2.7)
    fade = min(1, (x+39)*1.4, (2.5-x)*1.4)
    shades = [(wet-.16,1.38,0x653c36), (wet,water,0x793e36),
              (wet+.075,1.81,0x9e5039), (wet+.16,1.93,0xbd6543),
              (toe,2.19,0xe89a66), (.42,2.23,0xefaa73),
              (.67,2.222,0xe39964), (inland,2.16,0xcc784b)]
    return [((x,bend(x)+side*(w+d),h-(1-fade)*.34), pigment(c, R(.89,1.1))) for d,h,c in shades]


def sandbar(side, samples, name):
    prev = None
    for x in samples:
        row = shore(x,side)
        if prev:
            trace(prev[1][0], row[1][0])
            for i in range(len(row)-1):
                quad = [prev[i],row[i],row[i+1],prev[i+1]][::side]
                face([p for p,c in quad], [c for p,c in quad])
        prev = row
    finish(name)


for side in [-1,1]:
    sandbar(side, np.linspace(-22,2.5,149), 'SandbarWest' if side > 0 else 'SandbarEast')


def rock(x,z,h,rx,rz,depth,angle=0,major=False,contact=False):
    # Broken corners follow a single fracture line through several ledges.
    count = 17 if major else 8
    outline = []
    for i in range(count):
        a = (i+R(-.17,.17))*2*pi/count
        def shape(v):
            return copysign(abs(v)**.7, v)*R(.91,1.07)
        u,v = rx*shape(cos(a)), rz*shape(sin(a))
        outline.append((u*cos(angle)-v*sin(angle),u*sin(angle)+v*cos(angle),R(-.08,.08)))
    strata = [(0,.94,0x803e35), (.34,1,0xa54e39), (.43,.95,0x743931), (.46,1.01,0xbf603e),
              (.71,.97,0xb96345), (.76,.91,0x984530), (.79,.97,0xdb8250), (.92,.95,0xe28a55), (1,.83,0xe89661)]
    if not major:
        strata = [(0,1,0x984332),(.74,.97,0xce7249),(1,.76,0xd88455)]
    prev = None
    for t,scale,tint in strata:
        ring = [(x+dx*scale+rx*.08*(t-1), z+dz*scale,
                 h-depth*(1-t)+k*depth*(0 if t==1 else .45 if t>.7 else 1)) for dx,dz,k in outline]
        if prev:
            for i,a in enumerate(ring):
                face([prev[i-1],prev[i],a,ring[i-1]],pigment(tint,R(.84,1.12)))
        prev = ring
    if contact:
        contour = [(x+dx*.99,z+dz*.99) for dx,dz,_ in outline]
        for i,a in enumerate(contour):
            trace(contour[i-1],a)
    cap = rng.choice([0xe59865,0xe89b63,0xe3915b,0xe89e6a]) if major else rng.choice([0xcf754a,0xd78656,0xeaa26c])
    for i,a in enumerate(ring):
        face([ring[i-1],a,(x,z,h)],pigment(cap,R(.95,1.04)))
    if major:
        # Iron oxide seams break up the larger sunlit caps, leaving the centre readable.
        for j in (1,6,12):
            a,b = ring[j-1],ring[j]
            l = R(.1,.33)
            face([(a[0],a[1],h+.004), (a[0]*.86+b[0]*.14,a[1]*.86+b[1]*.14,h+.004),
                  (a[0]*(1-l)+x*l,a[1]*(1-l)+z*l,h+.004)],pigment(0xbc6946))


# Read the game anchors rather than copying a second set of jump coordinates.
source = (assets/'Scripts/RiverWorks.cs').read_text(encoding='utf-8-sig')
ford = re.search(r'Ford\s*=\s*([\d.-]+)f', (assets/'Scripts/PetRiver.cs').read_text()).group(1)
for i,line in enumerate(re.findall(r'new Vector4\(([^)]+)\)',source)):
    x,h,z,r = [float(n.strip().replace('Ford',ford).rstrip('f')) for n in line.split(',')]
    if x>=0:
        continue
    rock(x,z,h,r,r*.88,h-water+.32,R(-.48,.48),True,True)
    finish('Landing%02d'%i)
    for a in (R(0,pi),R(pi,2*pi)):
        rock(x+cos(a)*r*.96,z+sin(a)*r*.84,water+R(.04,.16),r*.27,r*.18,.31,a,False,True)
    finish('Skirt%02d'%i)

# Flaked shelves and little aprons of fallen sandstone below the dry bank.
for side in (-1,1):
    # Keep the beaches beside driftwood clear, and cluster ledges only at bends.
    shelves = [(-20,.76,.42,.07),(-17.65,1.16,.59,.2),(-16.45,.49,.46,-.18),
               (-13.3,.41,.32,-.25),(-12.45,.74,.4,.11),(-8.35,1.15,.45,.16),
               (-7.12,.43,.29,-.19),(-4.83,.47,.33,-.27),(.86,.86,.51,.16)] if side<0 else [
               (-20.3,.57,.48,.22),(-16.85,1.26,.48,.19),(-12.1,.92,.47,.17),(-11.28,.42,.47,-.11),
               (-8.85,.69,.48,.22),(-5.34,.49,.45,-.24),(-2.17,1.24,.55,.24),(.07,.64,.48,.16)]
    for x,length,breadth,rake in shelves:
        z = side*(width(x)+.07)
        rock(x,z,2.12+.19*length,length,breadth,.93,rake,True,True)
        for i in range(rng.randint(2,9)):
            xx=x+R(-length*1.48,length*1.48)
            r=R(.05,.28)
            rock(xx,side*(width(xx)+edge(xx,side)-R(.01,.18)),water+r*.83,r*1.4,r,.38,R(-1,1),False,True)
    for i in range(68):
        x=R(-21,1.4)
        if side<0 and abs(x+2)<1.45:
            continue
        r=R(.036,.13)
        rock(x,side*(width(x)+R(.34,1.25)),2.217+r*.57,r*1.34,r*.79,r+.06,R(-1,1))
finish("Scree")


def bunch(x,z,size,flowers):
    for i in range(12):
        a=R(0,2*pi)
        u,v=cos(a),sin(a)
        length=size*R(.36,1.05)
        w=length*.095
        tip=(x+u*length*.63,z+v*length*.63,2.18+length*.91)
        mid=(x+u*length*.24,z+v*length*.24,2.18+length*.61)
        col=pigment(rng.choice([0xab922c,0xe8ac36,0xf9cf55,0x899239,0x748337]))
        base=(x,z,2.14)
        face([base,(mid[0]-v*w,mid[1]+u*w,mid[2]),tip,mid],col)
        face([base,mid,tip,(mid[0]+v*w,mid[1]-u*w,mid[2])],col)
        if flowers and i%3==0:
            xx,zz,h=tip
            for j in range(5):
                b=j*pi*.4
                c=cos(b)*.079
                d=sin(b)*.079
                face([tip,(xx+c+d*.48,zz+d-c*.48,h+.04),(xx+1.36*c,zz+1.36*d,h+.08),
                      (xx+c-d*.48,zz+d+c*.48,h+.04)],pigment(rng.choice([0x9f56d6,0xb776ec,0xd491f5])))


for side in (-1,1):
    for x in ([-20,-17,-13,-11.9,-8.5,-5.05,-.15,1.3] if side<0 else [-19,-16,-12.1,-9,-4.9,-2,.8]):
        spread=R(.37,1.12)
        for k in range(rng.randint(9,27)):
            xx=x+R(-spread,spread)
            z=side*(width(xx)+R(.58,1.92))
            if side<0 and (-3.5<xx<-.55 or any(abs(xx-t)<.53 for t in (-10,-6.4,-3.5))):
                continue
            bunch(xx,z,R(.17,.56),k%4==0)
    # Golden tufts fill the cracks between the outcrops, away from the walkable cap.
    for xx in ([-17.6,-12.7,-8.4,-7.9,-4.9,.52] if side<0 else [-16.4,-11.3,-8.8,-5.2,-2.1]):
        for k in range(12):
            x=xx+R(-.42,.42)
            bunch(x,side*(width(x)+R(.19,.63)),R(.15,.38),False)
finish('Wildflowers')


def plank(x,z,half,depth,top,h,shade):
    outline=[(-half,-depth), (half-.1,-depth), (half,-depth+.045), (half-.02,depth),
             (-half+.06,depth), (-half,depth-.05)]
    prev=None
    for y,s in [(top-h,1),(top-.02,1),(top,.955)]:
        pts=[(x+u*s,z+v*s,y) for u,v in outline]
        if prev:
            for i,p in enumerate(pts):
                face([prev[i-1],prev[i],p,pts[i-1]],pigment(0x743a27 if s==1 else 0xe49b52))
        prev=pts
    face(pts,pigment(shade))
    for i in range(6):
        a=R(-half,half-.54)
        b=z+R(-depth*.92,depth*.92)
        face([(x+a,b,top+.002),(x+a+R(.22,.54),b+.014,top+.002),(x+a+.12,b+.024,top+.002)],pigment(0x854021))


# The dock box is kept in Unity as the interaction surface.
for k in range(10):
    plank(-2+R(-.045,.045),-6.2+.3*k,R(1.19,1.28),.142,2.314+R(-.012,.012),.14,
          rng.choice([0xba6e38,0xae5f2e,0xd18642,0xc78248]))
for x in (-3.1,-.9):
    for z in (-3.5,-5.9):
        for low,high,r,shade in [(1.29,2.54,.124,0x8e4728),(2.54,2.56,.117,0xe29853),
                                  (2.31,2.35,.137,0x28706a),(2.36,2.4,.139,0xffbe58),(2.41,2.45,.137,0xe79f44)]:
            low+=.13
            high+=.13
            ring=[(x+r*cos(i*pi/5),z+r*sin(i*pi/5),high) for i in range(10)]
            face(ring,pigment(shade))
            for i,p in enumerate(ring):
                a=ring[i-1]
                face([(*a[:2],low),(*p[:2],low),p,a],pigment(shade,R(.75,1.1)))
finish('BoatLanding')

# Generate last so the established landing meshes and their collision caps retain their seeds.
for side in (-1,1):
    sandbar(side, np.linspace(-39,-22,105), 'OutflowWest' if side > 0 else 'OutflowEast')
    shelves = [(-22.7,.78),(-25.2,1.25),(-28.5,.68),(-31.1,1.3),(-35,1)] if side>0 else [
        (-21.9,.46),(-23.7,1.18),(-26.3,.72),(-29.9,1.4),(-33.4,1.12),(-37.2,.66)]
    for x,r in shelves:
        z = bend(x)+side*(width(x)+.19)
        rock(x,z,2.17+r*.25,r,r*.55,1.1,R(-.35,.35),True,True)
        for _ in range(6):
            xx = x+R(-1.55,1.55)*r
            size = R(.07,.26)
            rock(xx,bend(xx)+side*(width(xx)-R(.24,.58)),water+size*.62,size,size*.83,size+.2,R(0,3),False,True)
        for _ in range(9):
            xx = x+R(-1.4,1.4)
            bunch(xx,bend(xx)+side*(width(xx)+R(.65,1.85)),R(.14,.32),False)
    # Broad eroded shoulders mark the outside of each bend, away from the water.
    for x in ([-24.6,-28,-34.5] if side>0 else [-24.2,-31.2,-35.7]):
        rock(x,bend(x)+side*4.82,R(2.65,3.6),R(1.6,2.8),1.35,2.7,R(-.18,.18),True)
    finish('DownstreamWest' if side>0 else 'DownstreamEast')
bpy.ops.export_scene.fbx(filepath=str(out/'OchreFord.fbx'), use_selection=True, object_types={'MESH'},
                         apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                         bake_space_transform=True, mesh_smooth_type='FACE', colors_type='SRGB', add_leaf_bones=False)
(out/'FordContact.bytes').write_bytes(np.round(distance*(255/1.8)).astype(np.uint8).tobytes())
