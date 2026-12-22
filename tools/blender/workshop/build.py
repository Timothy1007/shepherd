"""Blender 5.2 background build. Metres, Z up. Individual pieces fit existing puzzle anchors."""
import bpy, bmesh, random
from math import sin, cos, pi
from pathlib import Path
from mathutils import Euler, Vector

bpy.ops.wm.read_factory_settings(use_empty=True)
rng = random.Random(537)
verts, faces, colors = [], [], []
oak, honey, iron, cream = 0x874839, 0xc5804c, 0x473036, 0xffd89b

def face(ids, color, light=1):
    faces.append(ids)
    rgb = [min(1, ((color >> s) & 255) / 255 * light) for s in (16, 8, 0)]
    colors.append([((v+.055)/1.055)**2.4 if v>.04045 else v/12.92 for v in rgb]+[1])

def finish(name, bevel=0):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    attr = mesh.color_attributes.new(name='Paint', type='FLOAT_COLOR', domain='CORNER')
    for p, col in zip(mesh.polygons, colors):
        for i in p.loop_indices:
            attr.data[i].color = col
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    if bevel:
        edges = [e for e in bm.edges if e.is_manifold and e.calc_face_angle() > 1.3 and e.calc_length() > .025]
        bmesh.ops.bevel(bm, geom=edges, offset=bevel, segments=1, clamp_overlap=True, affect='EDGES')
    bm.to_mesh(mesh)
    bm.free()
    bpy.context.collection.objects.link(bpy.data.objects.new(name, mesh))
    verts.clear()
    faces.clear()
    colors.clear()

def block(x,y,z,w,d,h,col,rot=(0,0,0)):
    start = len(verts)
    mat = Euler(rot).to_matrix()
    for k in (-1,1):
        for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]:
            verts.append(Vector((x,y,z)) + mat @ Vector((a*w/2,b*d/2,k*h/2)))
    for indices, shade in zip([(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],
                              [.65,1.14,1,.93,1,.91]):
        face([start+i for i in indices],col,shade)

def pot(x,y,z,r,h,kind):
    col = [0xd2744e,0x55a39b,0xf5b987,0x914537,0x967997][kind%5]
    neck = [.6,.37,.93,.51][kind%4]
    profile = [(0,.43),(.07,.47),(.23,.78),(.48,1),(.58,1),(.73,.94),(.88,neck),(.94,neck),
               (.95,neck+.09),(1,neck+.09),(1,neck-.09),(.93,neck-.09),(.64,.75),(.21,.46)]
    n = 16
    start = len(verts)
    for j,(t,rad) in enumerate(profile):
        for i in range(n):
            a = i*2*pi/n
            tilt = .006*sin(a*3+kind)
            verts.append((x+r*rad*cos(a),y+r*rad*sin(a),z+h*(t+tilt)))
            if not j: continue
            u = start+(j-1)*n+i
            v = start+(j-1)*n+(i+1)%n
            tone = cream if j in (4,9) else col
            shade = [.0,.67,.85,.95,1,1,1,.83,.96,1,1,.56,.39,.23][j] * (1+.045*sin(a*5))
            if j==5:
                face([u,v,v+n],cream if i%2 else col,shade)
                face([u,v+n,u+n],col if i%2 else cream,shade)
            else:
                face([u,v,v+n,u+n],tone,shade)
    face(list(range(start,start+n)),col,.6)
    face(list(range(len(verts)-n,len(verts))),col,.14)

for rack in (False, True):
    width, height = (1.88,1.2) if rack else (2.2,1.9)
    for x in (-width/2+.045,0,width/2-.045):
        for y in (-.188,.188):
            block(x,y,height/2,.076,.076,height,oak)
            for z in (.105,height-.13):
                block(x,y,z,.086,.086,.042,iron)
                block(x,y,z+.032,.084,.084,.012,honey)
    for j,top in enumerate([.38,.775,1.16] if rack else [.15,.67,1.19,1.71]):
        block(0,0,top-.029,width,.46,.058,honey)
        block(0,0,top-.075,width-.05,.31,.043,oak)
        for i in range(6):
            if rack and (j==2 or (j==1 and i in (2,3))): continue
            if not rack and j==3 and i in (1,2,4): continue
            x = (i-2.5)*width/6
            if i in (2,3): x += .038 if i==3 else -.038
            pot(x,rng.uniform(-.036,.036),top,.105 if rack else rng.uniform(.109,.142),
                rng.uniform(.15,.24) if rack else rng.uniform(.21,.36), i+j*3)
    finish('DryRack' if rack else 'GlazeShelf',.005)

for i in range(5):
    block((i-2)*.072,0,0,.069,.36,.36,honey if i%2 else 0xb2603e)
for sign in (-1,1):
    for k in (-1,1):
        block(sign*.183,0,k*.18,.05,.41,.054,oak)
        block(0,sign*.183,k*.18,.36,.05,.054,oak)
        block(k*.18,sign*.181,0,.052,.052,.31,oak)
        for a in (-1,1):
            block(k*.178,sign*.207,a*.176,.032,.008,.032,iron)
    block(0,sign*.19,0,.409,.028,.05,0xe59959,(0,.785,0))
    block(sign*.19,0,0,.028,.409,.05,0xe59959,(.785,0,0))
finish('CarryBox',.005)

# Radial masonry, inset lip and warm ochre keystone.
for i in range(13):
    k = len(verts)
    for y in (-.11,.11):
        for radius,edge in [(.26,.012),(.26,.988),(.47,.988),(.47,.012)]:
            a = (i+edge)*pi/13
            r = radius + (.044 if radius>.4 and i==6 else 0)
            verts.append((cos(a)*r,y,sin(a)*r))
    for f in ((0,1,2,3),(4,5,6,7),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)):
        face([k+j for j in f],0xfab663 if i==6 else [0xc45c3b,0xe5824a,0xd27048][i%3])
for a in (-1,1):
    for i in range(3):
        block(.365*a,0,-.05-.1*i,.21,.22,.098,0xc06240)
finish('FireArch',.008)

# A hollow fired-clay vault with a thick return lip, exposed dark interior and chimney collar.
profile = [(0,1),(.14,1),(.19,.98),(.37,.95),(.62,.82),(.84,.58),(.93,.35),(.96,.305),
           (.995,.32),(1.06,.32),(1.075,.28),(1.12,.26),(1.12,.18),(.92,.18),(.79,.49),(.58,.72),(.3,.86),(0,.91)]
n=40
for j,(z,r) in enumerate(profile):
    for i in range(n):
        a = 2*pi*i/n
        rad = r*(1+.012*sin(5*a)+.009*sin(8*a))
        verts.append((rad*cos(a),rad*sin(a),z+.014*sin(4*a)*r))
        u,v = j*n+i,j*n+(i+1)%n
        m = (j+1)%len(profile)*n
        face([u,v,m+(i+1)%n,m+i],0x633332 if j>=12 else 0xf7b674 if j in (1,8,10) else 0xc96345,
             1+.06*sin(3*a)+rng.uniform(-.035,.035))
# Staggered courses bridge the collapsed front and support the shell on the two returns.
for j in range(4):
    width=1.72/(8+j%2)
    for i in range(8+j%2):
        block(-.86+(i+.5)*width,-.835,-.223+j*.097,width-.004,.33,.096,
              [0xac4c36,0xc56444,0xad563e,0xe28a54][(i+2*j)%4])
for i in range(5):
    block(0,0,1.15+.142*i,.45 if i<4 else .52,.47,.14,0xa04a37 if i!=3 else honey)
finish('Vault')

def disc(z, radius, height, col):
    k = len(verts)
    for j in range(2):
        for i in range(24):
            a = i*pi/12
            verts.append((radius*cos(a),radius*sin(a),z+height*j))
    for i in range(24):
        u,v = k+i,k+(i+1)%24
        face([u,v,v+24,u+24],col,.89+.06*sin(i))
    face(list(range(k,k+24)),col,.68)
    face(list(range(k+24,k+48)),col,1.09)

disc(0,.28,.065,oak)
disc(.065,.15,.29,oak)
disc(.12,.165,.027,honey)
disc(.31,.18,.042,iron)
disc(.35,.285,.036,oak)
disc(.386,.31,.059,0xe3b790)
for i in range(8):
    a=i*pi/4
    block(.176*cos(a),.176*sin(a),.18,.06,.055,.28,honey,(0,-.34,a))
finish('Turntable',.005)
pot(0,0,0,.31,.68,6)
disc(.594,.265,.012,0x4591a2)
finish('WaterJar')

# Woven wall hanging, gold sun over a chevron border, visible on both sides.
for i in range(24):
    x=(i-11.5)/24
    y=.022*sin(i*.84)
    for j in range(32):
        z=(j+.5)/32
        d=(x*x+((z-.53)*1.45)**2)**.5
        tone=0x338581
        if d<.137 or .184<d<.22 or j in (3,27,29) or j==6+abs(i%6-3): tone=0xffcf84
        if j<3 or j>29: tone=0xa54932
        k = len(verts)
        for u,v in ((0,0),(1,0),(1,1),(0,1)):
            verts.append(((i+u)/24-.5,.022*sin((i+u)*.84),(j+v)/32))
        face([k,k+1,k+2,k+3],tone,1+y*4)
        face([k+3,k+2,k+1,k],tone,1+y*4)
    block(x,y,-.035,.019,.018,.075+rng.random()*.035,cream)
finish('SunCloth')
out=Path(__file__).resolve().parents[3]/'pet-prototype/Assets/Resources/Cozy/Workshop.fbx'
bpy.ops.export_scene.fbx(filepath=str(out),object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',
                          axis_forward='-Z',axis_up='Y',colors_type='SRGB',use_mesh_modifiers=True)
