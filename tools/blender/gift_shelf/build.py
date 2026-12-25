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
    n = 20 if drum else 8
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


# Each bay is four metres wide. Stacked short boxes break the horizontal rhythm.
for variant in range(24):
    n = [3,4,4,5,3,4][variant%6]
    weights = [rng.uniform(.68,1.3) for i in range(n)]
    x = -1.87
    for i,weight in enumerate(weights):
        width = 3.74*weight/sum(weights)
        base = rng.choice(palette)
        stacked = rng.random()<.23
        height = rng.uniform(.34,.51) if stacked else rng.uniform(.57,1.103)
        depth = rng.uniform(-.15,.115)
        gift(x+width/2,depth,0,width-.044,height,base,base if rng.random()<.65 else rng.choice(palette),
             rng.choice(ties),rng.choice([0,0,1,2,3,4,5,6]),3 if stacked else rng.randrange(4),i==0 and variant%3==0)
        if stacked:
            base = rng.choice(palette)
            gift(x+width/2,depth,height+.016,(width-.05)*.89,rng.uniform(.37,.535),base,base,rng.choice(ties),rng.randrange(5),1)
        x += width
    emit('Set%02d'%variant)

# Identity cues around the empty slot. Exporter mirrors horizontal axis.
gift(-1.27,0,0,1.12,1.116,'73C6B4','98D6C3','FFE3AF',1,0)
gift(1.29,0,0,1.08,.49,'EAA34C','F4B55E','FFE4B7',0,3)
gift(1.29,0,.508,.9,.51,'EBAD49','EDAD5A','FFF0BD',2,0)
strip([(.37,.01,.015),(.41,-.42,.02),(.42,-.79,.012),(.34,-.85,-.15),(.39,-.87,-.38),(.51,-.89,-.54)],
      .126,'D74357',(1,0,0))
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
star(0,-.862,-.095,.127)
emit('Badge')
bpy.ops.export_scene.fbx(filepath=str(target),object_types={'MESH'},add_leaf_bones=False,bake_anim=False,colors_type='SRGB')
