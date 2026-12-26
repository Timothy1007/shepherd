"""Build modular gift bays. blender -b --factory-startup -P tools/blender/gift_shelf/build.py"""
import bpy
import math
import random
from math import pi, sin, cos
from pathlib import Path
from mathutils import Vector

target = Path(__file__).resolve().parents[3] / 'pet-prototype/Assets/Resources/Cozy/GiftShelf.fbx'
bpy.ops.wm.read_factory_settings(use_empty=True)
rng = random.Random(311)
verts, faces, paint, tags = [], [], [], []


def linear(c):
    v = c/255
    return v/12.92 if v < .04045 else ((v+.055)/1.055)**2.4


def point(x, y, z, color, kind, shade=1):
    verts.append((x, y, z))
    paint.append(tuple(linear(int(color[i:i+2],16))*shade for i in (0,2,4))+(1,))
    tags.append((kind, z))


def emit(name):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    ob = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(ob)
    col = mesh.color_attributes.new(name='Paint', type='BYTE_COLOR', domain='POINT')
    for i, c in enumerate(paint):
        col.data[i].color = c
    uv = mesh.uv_layers.new(name='Paper')
    for loop in mesh.loops:
        uv.data[loop.index].uv = tags[loop.vertex_index]
    verts.clear()
    faces.clear()
    paint.clear()
    tags.clear()


# Front faces -Y. Beveling the perimeter keeps specular edges broad at gameplay scale.
def block(x, y, z, w, depth, h, color, kind=0, edge=.018, turn=0, drum=False):
    size = min(edge, h*.25, w*.18, depth*.18)
    offset = len(verts)
    n = 6 if drum==6 else 20 if drum else 8
    for r, (inset, height, shade) in enumerate(((size,0,.74),(0,size,.94),(0,h-size,1),(size,h,1.08))):
        a, b = w/2-inset, depth/2-inset
        e = max(.001, 1.5*size-inset)
        ring = [(a-e,b),(-a+e,b),(-a,b-e),(-a,-b+e),(-a+e,-b),(a-e,-b),(a,-b+e),(a,b-e)]
        for j in range(n):
            u,v = (a*cos(2*pi*j/n),b*sin(2*pi*j/n)) if drum else ring[j]
            point(x+u*cos(turn)-v*sin(turn),y+u*sin(turn)+v*cos(turn),z+height,color,kind,shade)
            if r:
                k = offset+(r-1)*n
                p,q = k+j,k+(j+1)%n
                faces.append((p,q,q+n,p+n))
    faces.append(tuple(reversed(range(offset,offset+n))))
    faces.append(tuple(range(offset+n*3,offset+n*4)))


def star(x,y,z,r):
    start = len(verts)
    point(x,y-.025,z,'FFDD80',7)
    for j in range(10):
        a = j*pi/5
        d = r*(.48 if j%2 else 1)
        point(x-sin(a)*d,y,z+cos(a)*d,'FFC56A',7)
        faces.append((start,start+1+j,start+1+(j+1)%10))


def strip(path, width, color, axis):
    for i,p in enumerate(path):
        k = len(verts)
        for j in (-1,0,1):
            q = Vector(p)+Vector(axis)*width*j*.5
            q.z += width*.09*(1-abs(j))
            point(*q,color,7,1 if j else 1.18)
        if i:
            faces.extend([(k-3,k-2,k+1,k),(k-2,k-1,k+2,k+1)])


def bow(x,y,z,s,color):
    for sign in (-1,1):
        path = []
        for j in range(17):
            t = j/16
            path.append((x+sign*s*.34*sin(pi*t),y+s*.03*sin(t*pi*2),
                         z+s*(.033+.105*sin(pi*t)+.071*sin(2*pi*t))))
        strip(path,.145*s,color,(0,1,0))
        strip([(x,y,z+.035*s),(x+sign*.1*s,y-.12*s,z+.025*s),
               (x+sign*.22*s,y-.26*s,z+.008*s)],s*.093,color,(1,0,0))
    block(x,y,z,.128*s,.172*s,.116*s,color,7,.038*s)


palette = ['DD6378','F1B67C','8DCFC0','7895CC','B98CBD','F39388','EEC460','709EB3','EBCCA0','C46E85','81B79E']
ties = ['FFE7B5','FFE6D8','F7B958','BA415E','54899A','FBCCAC','CF5564','8CCDC3']


def gift(x,y,z,w,h,base,lid,tie,pattern,style,drum=False):
    d = min(w,.92) if drum else rng.uniform(.7,1.01)
    l = h*.21
    if drum:
        w = d
    block(x,y,z,w-.036,d-.036,h-l,base,pattern,.023,drum=drum)
    block(x,y,z+h-l-.012,w,d,.021,'724761',0,.005,drum=drum)
    block(x,y,z+h-l,w,d,l,lid,0,.016,drum=drum)
    rw = min(w*.108,.133)
    knot = x if drum or style != 1 else x+w*.202
    block(knot,y,z,rw,d+.016,h+.015,tie,7,.006)
    if style in (0,2):
        block(x,y,z+h*.48,w+.009,d+.014,.085*h,tie,7,.004,drum=drum)
    if style != 3:
        bow(knot,y,z+h+.016,min(.94,w*.84),tie)
    if style == 1:
        star(knot,y-d*.5-.015,z+h*.68,rw*.82)


def lean(start,x,y,z,angle,turn):
    # Rotate the whole wrapped gift about its base, then seat its lowest corner.
    for i in range(start,len(verts)):
        u,v,h = Vector(verts[i])-Vector((x,y,z))
        a = u*cos(angle)+h*sin(angle)
        verts[i] = (x+a*cos(turn)-v*sin(turn),y+a*sin(turn)+v*cos(turn),z+h*cos(angle)-u*sin(angle))
    rise = z-min(p[2] for p in verts[start:])
    for i in range(start,len(verts)):
        u,v,h = verts[i]
        verts[i] = (u,v,h+rise)


def heart(x,y,z,w):
    # A vertical heart tin with a raised lip and a little brass clasp.
    for scale,depth,col in [(1,.47,'90425D'),(1.04,.12,'FFD18C'),(.95,.105,'E35E79')]:
        k = len(verts)
        front = y- (.235 if scale==1 else .30 if scale>1 else .32)
        for side in (depth,0):
            for j in range(40):
                a = j*pi/20
                u = sin(a)**3
                v = (13*cos(a)-5*cos(2*a)-2*cos(3*a)-cos(4*a))/16
                point(x+u*w*.5*scale,front+side,z+w*(.56+v*.5*scale),col,0)
                if not side:
                    s,t = k+j,k+(j+1)%40
                    faces.append((s,t,t+40,s+40))
        faces.append(tuple(range(k,k+40)))
        faces.append(tuple(reversed(range(k+40,k+80))))
    star(x,y-.33,z+w*.48,w*.17)


def tail(x,y,length,col):
    strip([(x,y,.03),(x,-.77,.02),(x,-.865,-.04)]+[
        (x+.082*sin(t*.58),-.91-.05*sin(t*.7),-.06-length*t/14) for t in range(1,15)],.107,col,(1,0,0))


for variant in range(24):
    n = [3,4,4,5,3,4][variant%6]
    weights = [rng.uniform(.78,1.23) for i in range(n)]
    x = -1.86
    for i,weight in enumerate(weights):
        width = 3.72*weight/sum(weights)
        mid = x+width/2
        x += width
        base,tie = rng.choice(palette),rng.choice(ties)
        depth = rng.uniform(-.31,.18)
        if i==1 and variant in (11,18):
            heart(mid,depth-.19,0,min(.96,width*.87))
            continue
        tilt = i==1 and variant%3==1
        stacked = not tilt and rng.random()<.33
        longbox = i==0 and variant%4==0
        h = rng.uniform(.29,.45) if stacked or longbox else rng.uniform(.55,1.06)
        if tilt:
            h = 1.00
        w = width-(.32 if tilt else .10)
        start = len(verts)
        drum = (i==n-1 and variant%3==0) or (i==0 and variant%5==2)
        if drum and variant%2: drum = 6
        gift(mid,depth,0,w,h,base,base if rng.random()<.7 else rng.choice(palette),tie,
             rng.choice([0,0,1,2,3,4,5,6]),3 if stacked else rng.randrange(3),drum)
        lean(start,mid,depth,0,(-.126 if variant%2 else .126) if tilt else 0,rng.uniform(-.082,.082))
        if tilt:
            # The low parcel underneath supports the lifted corner.
            side = -1 if variant%2 else 1
            block(mid+side*w*.33,depth,0,w*.29,.62,w*.084,'B88462',8,.007)
        if stacked:
            b = rng.choice(palette)
            start = len(verts)
            gift(mid+.033,depth-.04,h+.016,w*.78,rng.uniform(.35,.59),b,b,rng.choice(ties),rng.randrange(5),1)
            lean(start,mid,depth,h+.016,0,rng.uniform(-.19,.19))
        if i==2 and variant in (1,8,17):
            tail(mid,-.51,.47,tie)
    emit('Set%02d'%variant)

gift(-1.35,.045,0,.92,1.05,'73C6B4','98D6C3','FFE3AF',1,0)
lean(0,-1.35,.045,0,.109,.05)
block(-1.68,.04,0,.19,.63,.072,"AC7956",8)
gift(1.32,.03,0,1.04,.49,'EAA34C','F4B55E','FFE4B7',0,3)
k = len(verts)
gift(1.18,-.045,.508,.77,.48,'EBAD49','EDAD5A','FFF0BD',2,0)
lean(k,1.18,-.045,.508,-.072,-.1)
block(1.48,-.05,.508,.17,.64,.041,"A37358",8)
gift(-.89,-.71,0,.34,.235,'C25063','EB8368','FFE6B5',0,0,True)
gift(.92,-.71,0,.29,.24,'548DA6','88B9BF','FFDC89',0,2,True)
tail(.46,-.34,1.04,'D73347')
emit('Window')
gift(0,0,0,1.25,.65,'FFE1B5','F67588','D93650',0,1)
emit('Keepsake')
block(0,0,-.167,4,1.55,.167,'946357',8,.022)
block(0,-.753,-.174,4,.117,.16,'385970',8)
block(0,-.82,-.055,4,.02,.022,'CB975E',7,.003)
for sign in (-1,1):
    for x in (1.67,1.815):
        block(sign*x,-.819,-.129,.049,.027,.05,'E3B170',7,.009)
emit('Shelf')
block(0,0,0,.165,1.532,15,'375367',8,.023)
block(0,-.778,0,.22,.108,15,'406980',8,.018)
block(-.069,-.835,0,.023,.014,15,'82A1A4',8,.003)
for j in range(10):
    block(0,-.845,j*1.5,.261,.06,.263,'2C465C',8)
    block(0,-.884,j*1.5+.081,.088,.055,.093,'E7B368',7)
emit('Pier')
for number in range(1,10):
    block(0,-.87,0,.47,.05,.285,'936548',8)
    block(0,-.905,.021,.43,.034,.245,'ECD69F',0)
    for sign in (-1,1):
        block(sign*.172,-.927,.125,.033,.024,.034,'8B6C52')
    for seg in ['bc','abged','abgcd','fgbc','afgcd','afegcd','abc','abcdefg','abfgcd'][number-1]:
        j = 'abcdefg'.index(seg)
        wide = seg in 'adg'
        block([0,.05,.05,0,-.05,-.05,0][j],-.928,[.218,.145,.07,.05,.07,.145,.134][j],
              .12 if wide else .023,.014,.022 if wide else .081,'68474A')
    emit('Label%d'%number)
star(0,-.862,-.095,.127)
emit('Badge')
# Packaging hall. Units are metres. 11 masonry, 12 timber, 13 glass, 14 painted trim.
def beam(a,b,size,color):
    a,b = Vector(a),Vector(b)
    start = len(verts)
    block(0,0,0,size,size,(b-a).length,color,12,.022)
    rotation = (b-a).to_track_quat('Z','Y')
    for j in range(start,len(verts)):
        verts[j] = tuple(a+rotation@Vector(verts[j]))


block(0,-15.2,0,36.6,.4,20,'D49D87',11)
block(0,15.2,15,36.6,.4,5,'815972',11)
block(0,0,20,36.6,30.6,.38,'66546B',12)
for i in range(6):
    x = -15+6*i
    for h in (4,8,12):
        block(x,-14.72,h,5.5,.25,3.63,"525874",11)
    block(x,-14.93,0,5.98,.18,3.1,'507682',14)
for z in (0,3,15.1,18.87):
    block(0,-14.78,z,36,.31,.23,'86545B',12)
    if z>15: block(0,14.79,z,36,.32,.23,'885662',12)
for x in range(-18,19,6):
    for side in (-1,1):
        base = 15.25 if side==1 else 0
        block(x,14.75*side,base,.48,.5,20-base,'685066',12)
    block(x,0,19.55,.36,30,.42,'453F58',12)
for side in (-1,1):
    x = side*18
    block(x,0,0,.23,30,3.1,'537983',14)
    for z in (0,3,5.9,16.32,18.8):
        block(x-side*.17,0,z,.31,30,.24,'8C5556',12)
        block(x-side*.33,0,z+.19,.05,30,.058,'F5BB76',14)
    for j in range(5):
        y = -12+6*j
        for segment in range(16):
            def arc(i):
                return (x,y+2.92*cos(i*pi/16),9+2.92*sin(i*pi/16))
            beam(arc(segment),arc(segment+1),.26,"BA8169")
        block(x,y,12, .32,6,8,"544764",11)
        for sign in (-1,1):
            block(x,y+sign*2.88,0,.44,.22,9.1,"785868",12)
    for j in range(30):
        block(x-side*.15,j-14.5,.15,.08,.064,2.84,'385B70',14)
for y in range(-9,10,6):
    block(0,y,16.63,36,.42,.46,'573F52',12)
    block(0,y,19.46,36,.39,.48,'543C54',12)
    for i in range(12):
        x = -18+3*i
        beam((x,y,16.96 if i%2==0 else 19.53),(x+3,y,19.53 if i%2==0 else 16.96),.21,'836071')
    for s in (-1,1):
        block(17.74*s,y,0,.52,.54,20,'694657',12)
        block(17.68*s,y,0,.66,.76,1,'3B5668',14)
        for z in (.92,6,16.28):
            block(17.68*s,y,z,.76,.74,.25,'D18D57',14)
        beam((s*17.72,y,13.68),(s*14.72,y,16.8),.34,'775064')
emit('Hall')

# Storage wings continue beyond the walkable bay. Only one mail slot faces the city.
for s in (-1,1):
    block(s*24,0,-.35,12,30,.35,'665974',12)
    block(s*29,0,0,.5,31,21,'393955',11)
    for y in (-15,15):
        block(s*23.5,y,0,11,.5,21,'38374F',11)
    for tier in range(4):
        z = 2.9+tier*4.15
        block(s*21,0,z,6,30,.24,'684D68',12)
        beam((s*18,-15,z+1.04),(s*18,15,z+1.04),.09,'D18F68')
        for y in range(-15,16):
            block(s*18,y,z,.06,.06,1.05,'785264',12)
            if y%2:
                block(s*22,y,z+.24,2,1.8,rng.uniform(.6,2.4),rng.choice(palette),11)
    for y in range(-15,16,6):
        block(s*23,y,0,.48,.48,20,'7D5960',12)
block(0,0,20.04,58,30,.25,'494257',12)
emit('Aisles')

# Distant stepped dwellings and a bridge, visible through the physical slot.
block(0,47,-14,75,1,54,'ABD4E8',19)
for row in range(2):
    for j in range(-8,9):
        x = j*2.65+row
        y = 26+row*10+rng.uniform(-1,1)
        z = rng.uniform(4,8)+row*3
        block(x,y,-6,2.5,3,z+6,rng.choice(['6598AF','7195B4','76A9AB']),18)
        cap = ['B55972','447594','C58C58'][j%3]
        block(x,y,z,2.7,3.2,.4,cap,18)
        block(x,y-1.63,z-4,.15,.08,4.43,'F1BC7C',18)
        block(x,y-1.58,z-1.47,2.56,.15,.13,cap,18)
        for s in (-1,1):
            path = [(x+s*.84*sin(pi*i/16),y-1+.25*sin(i*pi/16),
                     z+.42+.47*sin(pi*i/16)+.22*sin(pi*i/8)) for i in range(17)]
            k = len(verts)
            strip(path,.24,'FDAB87',(0,.64,.76))
            tags[k:] = [(18,h) for _,h in tags[k:]]
        block(x,y-1,z+.4,.34,.42,.34,'F2AE76',18)
        for dx in (-.62,.62):
            for dz in (.9,2.1):
                block(x+dx,y-1.56,z-dz,.31,.12,.55,'FFDEA0',17)
block(0,22,7.7,34,1.3,.23,'7084AC',18)
beam((-17,21.5,8.35),(17,21.5,8.35),.066,'99BCD4')
for x in range(-17,18):
    block(x,21.5,7.85,.06,.06,.5,'99BCD4',18)
emit('Outlook')

iron, copper, oak = '48839A','E7AB62','B57B60'
def part(x,y,z,w,d,h,color=iron):
    block(x,y,z,w,d,h,color,15,.025)


def deck(x,y,z,w,d):
    part(x,y,z-.31,w,d,.26)
    for i in range(8):
        part(x,y-d*.5+d*(i+.5)/8,z-.085,w+.06,d/8-.015,.085,oak)
    for s in (-1,1):
        part(x,y+s*d*.5,z-.24,w,.055,.06,copper)
        for a in (-1,1):
            part(x+a*(w*.5-.17),y+s*d*.5,z-.27,.22,.09,.24,copper)


def roller(x,y,z,r):
    k = len(verts)
    for depth,ratio,color in [(0,1,'3B4962'),(.14,.84,copper),(.17,.6,iron),(.2,.32,copper)]:
        block(0,0,depth,r*2*ratio,r*2*ratio,.15,color,15,.014,drum=True)
    for i in range(k,len(verts)):
        u,v,h = verts[i]
        verts[i] = (x+u,y-h,z+v)


# Rigid twin rails with four hangers per rail bolted to the overhead crossmembers.
beam((3,9,16.8),(3,11.12,16.8),.32,iron)
for y in (9.1,10.9):
    for x in (-12,-6,0,3):
        beam((x,9,16.76),(x,y,13.51),.21,iron)
        part(x,y,13.35,.58,.61,.28,copper)
    part(-4.5,y,12.93,16,.29,.52)
    for h in (12.91,13.38):
        part(-4.5,y,h,16,.46,.1,copper)
    for x in (-8,-6):
        roller(x,y-.12,13.19,.36)
        part(x,y,12.16,.23,.18,.91)
part(-7,10,12.01,2.96,2.48,.52)
part(-7,10,11.83,2.63,2.17,.21,copper)
for x in (-7.91,-6.09):
    roller(x,8.81,12.16,.29)
star(-7,8.65,12.25,.35)
deck(-7,10,3.3,3,2.6)
for x in (-8.32,-5.68):
    for y in (8.88,11.12):
        beam((x,y,3.3),(x,y,11.9),.054,'DFAC79')
        part(x,y,3.3,.17,.17,.41,copper)
        part(x,y,11.57,.26,.26,.28)
for y in (8.88,11.12):
    k = len(verts)
    for i in range(16):
        block(0,0,-1.32+i*.165,.49,.49,.16,copper if i%5==0 else '53667D',15,.012,drum=True)
    for i in range(k,len(verts)):
        u,v,h = verts[i]
        verts[i] = (-7+h,y+u,11.63+v)
emit('Hoist')

deck(-11.1,10,3.3,4.8,3.1)
for x in (-13.2,-9):
    for y in (8.69,11.3):
        part(x,y,0,.24,.24,3.1)
        part(x,y,0,.45,.45,.32,copper)
        beam((x,y,1.75),(x+(1 if x<-11 else -1),y,3.07),.15,oak)
    part(x,11.35,3.3,.12,.12,.93)
part(-11.1,11.35,4.2,4.32,.1,.09,copper)
for x in (-11.85,-10.55):
    beam((x,6,.22),(x,8.6,3.51),.17,oak)
    roller(x,6,.23,.23)
for j in range(10):
    part(-11.2,6.1+j*.25,.24+j*.33,1.34,.29,.103,copper)
part(-9.62,9.34,3.3,.77,.63,.88)
part(-9.62,9.34,4.18,.89,.74,.1,copper)
deck(0,12.29,7.18,3.3,1.74)
for x in (-1.35,1.35):
    beam((x,13.38,5.9),(x,11.53,6.93),.16,iron)
emit('Dock')

# Separate temporary dream-light meshes so the fixture design can change.
for x,y,z in [(-12.85,6,.76),(-9.62,9.34,4.62),(-7,8.58,12.28),(1.43,12,7.54),(12,6,1),(-6,-8,1)]:
    if z<2:
        part(x,y,0,.16,.16,z-.2)
        part(x,y,0,.58,.58,.15)
    if z<11:
        block(x,y,z-.33,.55,.55,.14,copper,15,.035,drum=True)
    k = len(verts)
    for j in range(13):
        a = pi*(j+.01)/12.02
        for i in range(16):
            t = i*pi/8
            r = .19*sin(a)*(1+.34*cos(a))
            point(x+r*cos(t)+.1*(a/pi)**5,y+r*sin(t),z-.16-.26*cos(a)+.26,'DFC4FF',16)
            if j:
                u,v = k+16*(j-1)+i,k+16*(j-1)+(i+1)%16
                faces.append((u,v,v+16,u+16))
    for j in range(3):
        block(x+.21*cos(4*j),y+.13*sin(j),z+.29+j*.117,.034,.034,.047,'E8D3FF',16,.008)
emit('DreamStudy')

# Alternate room shell around the same dispatch slot. Keep the gift modules and player at 1:1.
for name in ('Hall','Aisles','Hoist','Dock','DreamStudy'):
    source = bpy.data.objects[name]
    compact = source.copy()
    compact.data = source.data.copy()
    compact.name = name+'Compact'
    bpy.context.collection.objects.link(compact)
    for vertex in compact.data.vertices:
        x,y,z = vertex.co
        if name in ('Hall','Aisles'):
            x *= 10/18
            y = 6+y*.6
        elif name=='Hoist':
            # Lower rail mounts shift with the carriage, upper mounts meet the new roof truss.
            x += 4
            if z>16:
                y += 2.4
        elif name=='Dock':
            x += 4 if x<-3 else 2
        elif name=='DreamStudy':
            if y<0:
                y += 8
            elif x<0:
                x += 4
            elif x>8:
                x -= 4
            else:
                x += 2
        vertex.co = x,y,z
    compact.data.update()

bpy.ops.export_scene.fbx(filepath=str(target),object_types={'MESH'},add_leaf_bones=False,bake_anim=False,colors_type='SRGB')
