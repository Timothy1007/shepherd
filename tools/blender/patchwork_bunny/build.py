import bpy
from random import Random
from math import exp, sin, cos, pi
from mathutils import Vector, Matrix
from pathlib import Path

root = Path(__file__).resolve().parents[3]
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
cream, mint, coral, thread = 'ffe3b6', '80cdbb', 'fc7972', '633d55'
red, leather, buckle = 'e44442', 'ae5938', 'ffbd54'
parts = {}


def rgb(h):
    def linear(c):
        return c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4
    return [linear(int(h[i:i+2], 16)/255) for i in (0, 2, 4)] + [1]


def paint(obj, color):
    mesh = obj.data
    for face in mesh.polygons:
        face.use_smooth = True
    attr = mesh.color_attributes.new(name='Color', type='BYTE_COLOR', domain='CORNER')
    colors = [rgb(color(v.co)) for v in mesh.vertices] if callable(color) else [rgb(color)] * len(mesh.vertices)
    attr.data.foreach_set('color', [x for loop in mesh.loops for x in colors[loop.vertex_index]])
    parts.setdefault(group, []).append(obj)


def ball(pos, scale, color, tilt=0, n=16, yaw=0):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=n, ring_count=n//2, location=pos)
    obj = bpy.context.object
    obj.scale = scale
    obj.rotation_euler = (0, tilt, yaw)
    paint(obj, color)


def line(points, radius, color):
    curve = bpy.data.curves.new('seam', 'CURVE')
    curve.dimensions = '3D'
    curve.bevel_depth = radius
    curve.bevel_resolution = 1
    path = curve.splines.new('POLY')
    path.points.add(len(points)-1)
    for p, xyz in zip(path.points, points):
        p.co = (*xyz, 1)
    obj = bpy.data.objects.new('seam', curve)
    scene.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.ops.object.convert(target='MESH')
    paint(obj, color)


def band(center, size, color, tilt=0):
    bpy.ops.mesh.primitive_cube_add(location=center)
    obj = bpy.context.object
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    mod = obj.modifiers.new('soft corners', 'BEVEL')
    mod.width = min(size)*.65
    mod.segments = 4
    bpy.ops.object.modifier_apply(modifier=mod.name)
    obj.rotation_euler.y = tilt
    paint(obj, color)


group = 'Body'
ball((0,0,.81), (.41,.34,.49), mint, n=32)
ball((0,-.085,.81), (.332,.29,.445), cream, n=32)
ball((0,.354,.62), (.19,.18,.18), cream)
for s in [-1,1]:
    group = 'Foot'+str(s)
    x = s*.227
    ball((x,0,.36), (.19,.19,.31), cream, s*.11)
    ball((x,-.108,.17), (.217,.319,.17), cream, n=24)
    ball((x,-.12,.056), (.175,.265,.056), 'bd90ac')
    for i in range(7):
        a = (i-3)*.36
        line([(x+.208*sin(a)+t,-.108-.307*cos(a),.13+t) for t in (-.022,.022)], .007, thread)
    if s == 1:
        ball((x,-.178,.387), (.133,.035,.122), coral)
        for i in range(8):
            a = i*pi/4
            line([(x+r*cos(a),-.196,.387+r*sin(a)) for r in (.086,.138)], .008,thread)
    group = 'Arm'+str(s)
    ball((s*.435,0,.93), (.169,.189,.309), mint, -s*.59)
    ball((s*.557,-.023,.746), (.166,.177,.085), cream, -s*.59)
    ball((s*.61,-.064,.654), (.154,.154,.167), cream)
    for i in range(3):
        ball((s*.61+.076*(i-1),-.126,.583+.014*abs(i-1)),(.069,.09,.088),cream)
    ball((s*.536,-.175,.68), (.069,.079,.087), cream)

group = 'Bag'
line([(.317*cos(i*pi/20),-(.353 if i<20 else .301)*sin(i*pi/20),.914+.31*cos(i*pi/20)) for i in range(41)],.045,leather)
band((-.328,-.317,.63),(.208,.108,.163),leather,-.17)
band((-.33,-.398,.694),(.212,.053,.105),'df8d53',-.17)
band((-.33,-.459,.637),(.048,.018,.059),buckle,-.17)
group = 'Scarf'
ball((0,0,1.21),(.431,.394,.144),red,.08,n=32)
ball((-.34,-.184,1.201),(.134,.119,.126),coral)
ball((-.516,.08,1.12),(.322,.068,.103),red,-.28)

# Curved cloth surface shared by the face, appliques and embroidery.
def surface(name, rows, cols, fn, shade, flip=False):
    verts, colors, faces = [], [], []
    for i in range(rows+1):
        for j in range(cols+1):
            u, v = i/rows, j/cols
            verts.append(fn(u,v))
            colors.append(rgb(shade(u,v) if callable(shade) else shade))
            if i and j:
                k = len(verts)-1
                f = (k-cols-2,k-1,k,k-cols-1)
                faces.append(f[::-1] if flip else f)
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    obj = bpy.data.objects.new(name, mesh)
    scene.collection.objects.link(obj)
    for polygon in mesh.polygons:
        polygon.use_smooth = True
    attr = mesh.color_attributes.new(name='Color',type='BYTE_COLOR',domain='CORNER')
    attr.data.foreach_set('color',[c for loop in mesh.loops for c in colors[loop.vertex_index]])
    parts.setdefault(group,[]).append(obj)


def face(a,b,d=0):
    # Broad low cheeks and a narrower crown.
    r = cos(b)*(1-.19*sin(b))
    cheek = exp(-((b+.48)/.465)**2)*sin(a)**4
    return Vector(((.59+d+.143*cheek)*r*sin(a),-(.477+d+.12*cheek)*r*cos(a),1.708+(.458+d)*sin(b)))


def applique(a,b,w,h,d,color,shape=lambda x,y:(x,y)):
    def sample(u,v):
        x,y = shape(u*cos(v*2*pi),u*sin(v*2*pi))
        return face(a+w*x,b+h*y,d)
    surface('stitch',10,40,sample,color)


def tuft(start,mid,end,width,depth,color):
    # Curved bundles taper to a fine point instead of rounded beads.
    p,q,r = map(Vector,(start,mid,end))
    def sample(t,v):
        tangent = ((q-p)*(1-t)+(r-q)*t).normalized()
        n = tangent.cross(Vector((0,1,0))).normalized()
        m = n.cross(tangent)
        radius = sin(pi*t)**.65*(1.35-.85*t)
        return p*(1-t)**2+2*t*(1-t)*q+r*t*t+radius*(n*width*cos(v*2*pi)+m*depth*sin(v*2*pi))
    surface('lock',10,12,sample,color)


group = 'Head'
surface('head',72,48,lambda u,v:face(2*pi*u,(v-.5)*pi),cream)
for s in [-1,1]:
    for i,(z,x,tip) in enumerate([(1.677,.682,1.736),(1.531,.79,1.598),(1.452,.744,1.39),(1.394,.605,1.35)]):
        tuft((s*.305,-.03,z+.04),(s*.595,-.108,z-.064),(s*x,-.106,tip),.103,.119,cream)
    # Eyes follow the face curvature, including highlights at profile views.
    a = s*.453
    # A lifted lower lid follows the smile. Keep the inner corners relaxed.
    def lid(x,y):
        return x, y+.24*min(y,0)**2-.065*s*x
    applique(a,.065,.323,.382,.006,'482546',lid)
    applique(a,.046,.307,.364,.011,'ffe9a3',lid)
    def gradient(u,v):
        t = u*sin(v*2*pi)
        return bytes(round(low+(high-low)*(t+1)/2) for low,high in zip((39,233,219),(15,36,140))).hex()
    iris = a-s*.018+.056
    applique(iris,.101,.208,.298,.017,gradient)
    applique(iris+.014,.128,.131,.181,.023,'142858')
    applique(iris-.053,.278,.057,.071,.03,'ffffff')
    applique(iris+.102,.035,.021,.026,.031,'b1fbff')
    for j in range(2):
        applique(s*(.606+j*.145),-.288+j*.021,.055,.038,.019,'fa8c76')
    line([face(s*i*.016,-.197-.05*sin(pi*i/10)+s*.014*i/10,.028) for i in range(11)],.007,thread)
applique(0,-.135,.056,.043,.025,thread,lambda x,y:(x*(.8+.46*y),y))
applique(0,-.33,.175,.153,.012,'662740',lambda x,y:(x*(.84+.46*y),y+.07*x))
applique(0,-.411,.094,.061,.016,coral)
applique(0,-.255,.049,.039,.02,'fffdf0')
for s in [-1,1]:
    tuft((0,0,2.049),(s*.191,-.044,2.144),(s*.198,-.048,2.247),.063,.069,cream)
tuft((0,0,2.103),(.031,-.004,2.219),(.128,-.024,2.27),.06,.071,cream)


def patch(u,v):
    return face(-1.47+1.78*u,.504+.24*u+v*.733,.008)


surface('patch',32,16,patch,mint)
for i in range(9):
    line([patch(i/9+.054+t,t) for t in (-.03,.03)],.008,thread)

# Broad fabric ears sweep behind the skull; the tip bends with gravity.
for s in [-1,1]:
    group = 'Ear'+str(s)

    def ear(t,v):
        a = -s*v*2*pi
        h = .363+s*.087
        width = (.085+.137*sin(t*pi*.65))*(1-.31*t**9)
        center = Vector((s*(.212+(.58-.094*s)*t),.027+1.63*t**1.22,2.03+h*sin(t*pi*1.47)+(.29+.267*s)*t+.122*sin(7*t)*t))
        # A gradual twist keeps the width visible from the front and prevents
        # folding the inner edge where the centre line curves sharply.
        across = Vector((s*(.94-.69*t),-.32, .32+.85*t)).normalized()
        slope = h*pi*1.47*cos(t*pi*1.47)+.29+.267*s+.122*sin(7*t)+.854*t*cos(7*t)
        direction = Vector((s*.58-.094,1.9886*t**.22,slope))
        normal = across.cross(direction).normalized()*s
        return center+normal*(.042*cos(a)+.012*sin(8*t))+across*(width*sin(a))

    surface('ear',48,20,ear,lambda u,v:mint if u>.63 else coral)
    def hem(t,v):
        return ear(1,v).lerp((ear(1,0)+ear(1,.5))*.5,t)

    surface('hem',1,20,hem,mint)
    for i in range(7):
        p = ear(1,.304+i*.065)
        tuft(p,p+Vector((s*.024,.054,-.047)),p+Vector((s*.026,.136,-.078+.012*(i%2))),.022,.019,cream)
    for i in range(5):
        a = i*2*pi/5
        surface('petal',5,16,lambda u,v:ear(.814+.038*cos(a)+u*.027*cos(v*2*pi),
                .5+.064*sin(a)+.049*u*sin(v*2*pi))+Vector((s*.009,-.003,0)),cream)
    for i in range(5):
        line([ear(.634+t,.36+.069*i) for t in (-.019,.019)],.008,thread)

# Short tapered fleece, combed along the cheek instead of perpendicular spikes.
rng = Random(26)


def fleece(part, samples):
    verts, faces, normals = [], [], []
    for p,normal,length in samples:
        normal.normalize()
        normals.extend([normal.copy()]*4)
        x = normal.orthogonal().normalized()
        y = normal.cross(x)
        start = len(verts)
        for j in range(3):
            angle = j*2*pi/3
            verts.append(p-normal*.003+(x*cos(angle)+y*sin(angle))*length*.41)
            faces.append((start+j,start+(j+1)%3,start+3))
        verts.append(p+normal*length+Vector((0,0,-length*.56)))
    mesh = bpy.data.meshes.new('Fleece')
    mesh.from_pydata(verts,[],faces)
    obj = bpy.data.objects.new('Fleece',mesh)
    scene.collection.objects.link(obj)
    global group
    group = part
    paint(obj, 'ffe7c1')
    mesh.normals_split_custom_set_from_vertices(normals)
    obj.visible_shadow = False


for side in [-1,1]:
    fibers = []
    for _ in range(1550):
        a = side*rng.uniform(.86,2.65)
        b = rng.uniform(-1.13,.42)
        p = face(a,b)
        n = (face(a+.01,b)-p).cross(face(a,b+.01)-p)
        fibers.append((p,n,rng.uniform(.008,.018)))
    fleece('CheekNap', fibers)
    fibers = []
    for _ in range(1150):
        a,b = rng.uniform(0,2*pi),rng.uniform(-1.56,.83)
        n = Vector((sin(a)*cos(b),cos(a)*cos(b),sin(b)))
        p = Vector((side*.61,-.064,.654))+n*.156
        fibers.append((p,n,rng.uniform(.011,.022)))
    fleece('CuffNap'+str(side),fibers)

mat = bpy.data.materials.new('Cotton')
mat.use_nodes = True
nodes = mat.node_tree.nodes
shader = nodes.get('Principled BSDF')
attr = nodes.new('ShaderNodeVertexColor')
attr.layer_name = 'Color'
mat.node_tree.links.new(attr.outputs['Color'],shader.inputs['Base Color'])
shader.inputs['Sheen Weight'].default_value = .12
shader.inputs['Roughness'].default_value = .42
for name, objs in parts.items():
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objs:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs)>1:
        bpy.ops.object.join()
    obj = objs[0]
    obj.name = name
    bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
    obj.data.materials.append(mat)
    if 'Nap' in name:
        obj.visible_shadow = False

for child,parent in [('CheekNap','Head'),('CuffNap1','Arm1'),('CuffNap-1','Arm-1')]:
    obj = bpy.data.objects[child]
    obj.parent = bpy.data.objects[parent]
    obj.matrix_parent_inverse = obj.parent.matrix_world.inverted()

# Tilt the complete head around the neck, keeping the ear roots attached.
pivot = Matrix.Translation((0,0,1.33))
pose = pivot @ Matrix.Rotation(-.086,4,'Y') @ Matrix.Rotation(.068,4,'Z') @ pivot.inverted()
for part in ['Head','Ear1','Ear-1']:
    obj = bpy.data.objects[part]
    obj.matrix_world = pose @ obj.matrix_world

out = root/'pet-prototype/Assets/Resources/Cozy/PatchworkBunny.fbx'
bpy.ops.export_scene.fbx(filepath=str(out),colors_type='SRGB',bake_anim=False,apply_scale_options='FBX_SCALE_UNITS')
scene.world = bpy.data.worlds.new('Studio')
scene.world.use_nodes = True
scene.world.node_tree.nodes['Background'].inputs[1].default_value = .85
scene.world.node_tree.nodes['Background'].inputs[0].default_value = (1,1,1,1)
scene.world.color = (1,1,1)
scene.render.engine = 'CYCLES'
scene.cycles.samples = 7
scene.cycles.use_denoising = True
scene.view_settings.view_transform = 'Standard'
scene.render.resolution_x = scene.render.resolution_y = 800
scene.render.resolution_percentage = 100
bpy.ops.mesh.primitive_plane_add(size=200)
floor = bpy.data.materials.new('Paper')
floor.use_nodes = True
paper = floor.node_tree.nodes.get('Principled BSDF')
paper.inputs['Emission Color'].default_value = (.89,.8,.74,1)
paper.inputs['Emission Strength'].default_value = .22
bpy.context.object.data.materials.append(floor)
bpy.ops.object.light_add(type='AREA',location=(-3,-4,6))
light = bpy.context.object
light.data.energy = 185
light.data.shape = 'DISK'
light.data.size = 4
light.rotation_euler = (Vector((0,0,1))-light.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=(-8,-10,2.4))
camera = scene.camera = bpy.context.object
camera.data.type = 'ORTHO'
camera.data.ortho_scale = 3.42
camera.rotation_euler = (Vector((0,.62,1.33))-camera.location).to_track_quat('-Z','Y').to_euler()
scene.render.filepath = str(root/'pet-prototype/BunnyPreview.png')
bpy.ops.render.render(write_still=True)

for view,location in [('Front',(0,-10,2)),('Side',(-10,0,2))]:
    camera.location = location
    camera.rotation_euler = (Vector((0,.48,1.33))-camera.location).to_track_quat('-Z','Y').to_euler()
    scene.render.resolution_x = scene.render.resolution_y = 520
    scene.render.filepath = str(root/f'pet-prototype/Bunny{view}.png')
    bpy.ops.render.render(write_still=True)
