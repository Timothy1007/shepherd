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


def arch(origin,axis,inside,w,bottom,spring):
    def at(u,h,inset):
        return (origin[0]+axis[0]*u+inside[0]*inset,origin[1]+axis[1]*u+inside[1]*inset,h)

    def bar(x1,z1,x2,z2,thickness=.09,inset=.15,col='655067'):
        beam(at(x1,z1,inset),at(x2,z2,inset),thickness,col)

    # Segment the window so its painted glass carries a soft sky gradient.
    for i in range(32):
        k = len(verts)
        for j in (i,i+1):
            u = -w*cos(pi*j/32)
            for h in (bottom,spring+w*sin(pi*j/32)):
                point(*at(u,h,.055),'FFDFAD',13)
        faces.append((k,k+1,k+3,k+2))
    for radius,size,inset,col in [(w+.13,.27,.13,'7B5760'),(w,.12,.24,'F1B967')]:
        for i in range(24):
            a,b = i*pi/24,(i+1)*pi/24
            bar(radius*cos(a),spring+radius*sin(a),radius*cos(b),spring+radius*sin(b),size,inset,col)
        for u in (-radius,radius):
            bar(u,bottom,u,spring,size,inset,col)
    for i in (-1,0,1):
        u = i*w*.5
        bar(u,bottom,u,spring+math.sqrt(w*w-u*u),.13 if not i else .072)
    for h in (bottom+(spring-bottom)*.5,spring):
        bar(-w,h,w,h,.13)
    bar(-w-.44,bottom,w+.44,bottom,.38,.19,'885663')
    bar(-w-.48,bottom+.16,w+.48,bottom+.16,.11,.36,'FFD58A')
    for s in (-1,1):
        bar(s*w*.72,bottom-.85,s*w*.72,bottom,.27,.15,'725364')


block(0,-15.2,0,36.6,.4,20,'D49D87',11)
block(0,15.2,0,36.6,.4,20,'BD847F',11)
block(0,0,20,36.6,30.6,.38,'66546B',12)
for i in range(6):
    x = -15+6*i
    arch((x,-15),(1,0),(0,1),2.05,5.3,12)
    arch((x,15),(1,0),(0,-1),1.32,15.75,17.24)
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
    block(x+side*.2,0,0,.4,30,20,'DBA188',11)
    block(x,0,0,.23,30,3.1,'537983',14)
    for z in (0,3,5.9,16.32,18.8):
        block(x-side*.17,0,z,.31,30,.24,'8C5556',12)
        block(x-side*.33,0,z+.19,.05,30,.058,'F5BB76',14)
    for j in range(5):
        arch((x,-12+6*j),(0,1),(-side,0),2.13,7,12.9)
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

bpy.ops.export_scene.fbx(filepath=str(target),object_types={'MESH'},add_leaf_bones=False,bake_anim=False,colors_type='SRGB')
