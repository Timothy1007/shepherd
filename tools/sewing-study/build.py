import bpy,struct,math
from math import sin,cos,pi,radians
from mathutils import Vector
from pathlib import Path
folder=Path(__file__).resolve().parent
root=folder.parents[1]
out=root/'pet-prototype/Assets/SewingStudy/Resources'
def reset():bpy.ops.wm.read_factory_settings(use_empty=True)
def pack(key,scale):
    mats=['wood','lacquer','gold','steel','threadred']
    data=bytearray()
    seen=set()
    deps=bpy.context.evaluated_depsgraph_get()
    for obj in bpy.context.scene.objects:
        if obj.type!='MESH':continue
        ob=obj.evaluated_get(deps)
        me=ob.data
        me.calc_loop_triangles()
        M=ob.matrix_world
        N=M.to_3x3().inverted().transposed()
        for t in me.loop_triangles:
            name=(me.materials[t.material_index].name if key!='C' else ob.name).lower()
            seen.add(name.rstrip('0123456789'))
            idx=next((j for j,m in enumerate(mats+['black','red']) if m in name),1)
            for l in t.loops:
                p=(M@me.vertices[me.loops[l].vertex_index].co)*scale
                n=(N@me.corner_normals[l].vector).normalized()
                data.extend(struct.pack('<6fB',p.x,p.z,p.y,n.x,n.z,n.y,[0,1,2,3,4,1,4][idx]))
    print(key,len(data)//75,seen)
    (out/('Machine'+key+'.bytes')).write_bytes(data)
reset()
bpy.ops.import_scene.fbx(filepath=str(root/'unity/Assets/Exploration/StyleQA/Models/SQA_SewingMachine.fbx'))
pack('A',1)
reset()
bpy.ops.import_scene.gltf(filepath=str(folder/'C.glb'))
pack('C',1)
reset()
palette={}
for name,c in zip(['wood','lacquer','gold','steel','threadred'],[(.35,.12,.045),(.018,.026,.031),(.9,.5,.09),(.36,.4,.44),(.58,.024,.04)]):
    m=bpy.data.materials.new(name);m.diffuse_color=(*c,1);palette[name]=m
def finish(k,b=0):
    o=bpy.context.object;o.data.materials.append(list(palette.values())[k])
    if b:
        a=o.modifiers.new('Roundover','BEVEL');a.width=b;a.segments=3
        o.modifiers.new('Normals','WEIGHTED_NORMAL')
    return o
def box(k,p,d,b=0,r=(0,0,0)):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p)
    o=bpy.context.object;o.dimensions=d;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.rotation_euler=r
    finish(k,b)
def cyl(k,p,r,h,axis='z',b=0):
    bpy.ops.mesh.primitive_cylinder_add(vertices=24,radius=r,depth=h,location=p,rotation={'x':(0,pi/2,0),'y':(pi/2,0,0),'z':(0,0,0)}[axis]);finish(k,b)
def ring(k,p,R,r,axis='x'):
    bpy.ops.mesh.primitive_torus_add(major_segments=40,minor_segments=8,major_radius=R,minor_radius=r,location=p,rotation=(0,pi/2,0) if axis=='x' else (pi/2,0,0));finish(k)
def line(k,pts,r):
    c=bpy.data.curves.new('Filigree','CURVE');c.dimensions='3D';c.bevel_depth=r;c.bevel_resolution=1;c.use_fill_caps=True
    s=c.splines.new('POLY');s.points.add(len(pts)-1)
    for v,p in zip(s.points,pts):v.co=(*p,1)
    o=bpy.data.objects.new('Inlay',c);bpy.context.collection.objects.link(o);c.materials.append(list(palette.values())[k])
# swept cast iron shell, section normals turn through the elbow
rows=[(113,68,55,44,0),(113,75,55,44,0),(113,82,48,39,0),(114,100,40,35,0),(116,146,32,31,0),(115,184,33,31,0),(110,209,35,32,19),(97,228,36,32,51),(71,241,34,31,77),(25,248,31,30,87),(-35,248,28,29,94),(-90,242,25,27,100),(-118,234,26,28,111),(-141,218,30,32,152),(-149,198,32,33,180),(-149,160,28,29,180),(-149,139,24,25,180)]
v=[];f=[];n=16
def sq(t):return math.copysign(abs(t)**.72,t)
for j,(x,z,w,d,a) in enumerate(rows):
    for i in range(n):
        u=2*pi*i/n;t=w*sq(cos(u));v.append((x+t*cos(radians(a)),5+d*sq(sin(u)),z+t*sin(radians(a))))
        if j:
            q=j*n+i;h=j*n+(i+1)%n;f.append((q-n,h-n,h,q))
f.extend([tuple(reversed(range(n))),tuple(range(len(v)-n,len(v)))])
m=bpy.data.meshes.new('Arch');m.from_pydata(v,[],f);m.update()
o=bpy.data.objects.new('Cast iron',m);bpy.context.collection.objects.link(o);m.materials.append(palette['lacquer'])
for p in m.polygons:p.use_smooth=True
o.modifiers.new('Contour','SUBSURF').levels=2
for k,z,w,d,h,b in [(0,16,460,240,32,8),(2,31,444,224,3,1),(0,35,434,214,7,3),(1,51,407,194,28,7),(2,65,390,176,2,0.8),(1,66,385,171,2,0.6)]:
    box(k,(0,0,z),(w,d,h),b)
for x,w in [(-143,61),(-89,44)]:
    box(3,(x,-9,68),(w,60,2),.8)
    for y in (-30,12):cyl(1,(x-16,y,69),2,1)
for z,w,d in [(71,112,91),(77,104,85),(142,49,51),(151,53,56)]:
    box(2,(113 if z<80 else -149,5,z),(w,d,4),1.8)
for x in (-159,-140):
    cyl(3,(x,-9,115),4,62);cyl(2,(x,-9,130),6,10,b=1)
cyl(3,(-159,-9,78),.9,20)
box(3,(-140,-13,72),(11,26,5),2)
box(3,(-178,5,192),(6,41,66),2)
for z in (176,194,212):
    box(1,(-181,5,z),(2,25,3),.7)
cyl(3,(155,5,209),11,91,'x')
for x in (171,182):ring(1,(x,5,209),65,7)
for x in (164,189):ring(2,(x,5,209),65,2)
for i in range(6):
    a=i*pi/3
    line(2,[(177,5+(12+48*t)*cos(a+.26*sin(pi*t)),209+(12+48*t)*sin(a+.26*sin(pi*t))) for t in [j/10 for j in range(11)]],4)
for x,r,h,k in [(177,19,23,1),(190,15,6,2),(196,10,9,1),(202,6,5,3)]:cyl(k,(x,5,209),r,h,'x',1)
for x,z,y,r in [(-149,202,-29,16),(114,145,-27,17),(68,241,-27,14)]:
    cyl(2,(x,y,z),r,5,'y',1);cyl(1,(x,y-3,z),r-3,4,'y',1)
    for j in range(6):
        a=j*pi/3
        box(2,(x+7*cos(a),y-5,z+7*sin(a)),(7,2,3),.8,(0,-a,0))
    cyl(3,(x,y-6,z),4,4,'y')
for sign in (-1,1):
    line(2,[(x,-23.8-.012*(x+90),248-.0008*(x+7)**2+sign*16) for x in range(-106,58,3)],1.15)
    for x in [-81,-51,-21,9,39]:
        line(2,[(x+t*14,-24.5-.009*(x+90),247-.0008*(x+7)**2+sign*7*sin(t*pi)) for t in [i/8 for i in range(9)]],1.25)
cyl(3,(18,5,296),2,48)
for z in [281,313]:cyl(0,(18,5,z),16,5,b=1)
for j in range(9):cyl(4,(18,5,285+j*3),13.5,3.3,b=.6)
line(4,[(18,-9,302),(-94,-21,268),(-149,-33,222),(-159,-15,87)],.65)
bpy.ops.object.select_all(action='SELECT');bpy.context.view_layer.objects.active=o
bpy.ops.object.convert(target='MESH')
for obj in bpy.context.scene.objects:obj.location*=.001;obj.scale*=.001
pack('B',1)
bpy.ops.wm.save_as_mainfile(filepath=str(folder/'B.blend'))
bpy.ops.export_scene.gltf(filepath=str(folder/'B.glb'),export_format='GLB')
