import bpy
from math import sin, cos, pi
from mathutils import Vector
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
line([(.317*cos(i*pi/20),-.398*sin(i*pi/20),.914+.31*cos(i*pi/20)) for i in range(41)],.045,leather)
band((-.328,-.317,.63),(.208,.108,.163),leather,-.17)
band((-.33,-.398,.694),(.212,.053,.105),'df8d53',-.17)
band((-.33,-.459,.637),(.048,.018,.059),buckle,-.17)
group = 'Scarf'
ball((0,0,1.21),(.431,.394,.144),red,.08,n=32)
ball((-.34,-.184,1.201),(.134,.119,.126),coral)
ball((-.516,.08,1.12),(.322,.068,.103),red,-.28)

group = 'Head'
ball((0,0,1.691),(.605,.475,.478),cream,n=48)
for s in [-1,1]:
    ball((s*.335,-.104,1.518),(.349,.345,.217),cream,n=28)
    for i in range(3):
        ball((s*(.544-.034*abs(i-1)),-.133,1.405+i*.113),(.196,.175,.091),cream,-s*(i-1)*.39)
    x = s*.236
    def iris(v):
        return '122863' if v.z>.24 else '1767b0' if v.z>-.16 else '21b3c8' if v.z>-.48 else '41eddb'
    for y,w,h,c in [(-.409,.168,.19,'342442'),(-.419,.156,.177,'ffe894'),(-.445,.115,.163,iris)]:
        ball((x,y,1.748),(w,.042,h),c,yaw=s*.49,n=40)
    ball((x-.005,-.478,1.772),(.063,.019,.096),'15255b',yaw=s*.49,n=28)
    ball((x-.034,-.521+s*.016,1.832),(.027,.012,.028),'ffffff')
    for i in range(2):
        ball((s*(.36+i*.068),-.453+i*.012,1.536+i*.025),(.03,.013,.018),'ff917e')
ball((0,-.466,1.626),(.048,.032,.031),thread)
ball((0,-.454,1.524),(.082,.024,.064),'602238')
ball((0,-.48,1.496),(.051,.01,.027),coral)
ball((0,-.49,1.562),(.03,.01,.016),'ffffee')
for s in [-1,1]:
    line([(s*i*.011,-.477,1.591-.027*sin(pi*i/10)) for i in range(11)],.007,thread)
for i in range(3):
    ball((.08+i*.078,-.083,2.108),(.071,.091,.145),cream,.26+i*.41)

# Follow the skull curvature so the patch stays flush.
def panel(name, fn, rows, columns, color):
    verts = [fn(i/rows, j/columns) for i in range(rows+1) for j in range(columns+1)]
    faces = []
    for i in range(rows):
        for j in range(columns):
            k = i*(columns+1)+j
            faces.append((k,k+columns+1,k+columns+2,k+1))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    obj = bpy.data.objects.new(name,mesh)
    scene.collection.objects.link(obj)
    paint(obj,color)


def patch(u,v):
    a,b = -1.36+1.54*u, .35+.39*u+.91*v
    return (.61*sin(a)*cos(b),-.48*cos(a)*cos(b),1.691+.483*sin(b))


panel('patch',patch,24,12,mint)
for i in range(8):
    line([patch(i/8+.044+t,t) for t in (-.032,.032)],.009,thread)

for s in [-1,1]:
    group = 'Ear'+str(s)

    def ear(t,v):
        a = -s*v*2*pi
        width = .085+.097*sin(t*pi*.78)
        return (s*(.246+.98*t), .05+.21*t+.056*cos(a),
                2.006+(.405+.09*s)*sin(t*pi*.92)+width*sin(a)+.018*sin(12*t))

    panel('ear',ear,40,16,lambda v: mint if abs(v.x)>.87 else coral)
    for i in range(6):
        x,y,z = ear(1,0)
        ball((x+s*.048,y-.057,z+(i-2.5)*.047),(.086,.032,.026),cream,s*.29,n=12)
    x,y,z = ear(.814,.5)
    for i in range(5):
        a = i*2*pi/5
        ball((x+.06*sin(a),y-.021,z+.06*cos(a)),(.031,.018,.051),cream,a)
    ball((x,y-.04,z),(.026,.014,.026),buckle)
    for i in range(5):
        line([ear(.634+t,.398+.05*i) for t in (-.019,.019)],.008,thread)

mat = bpy.data.materials.new('Cotton')
mat.use_nodes = True
nodes = mat.node_tree.nodes
shader = nodes.get('Principled BSDF')
attr = nodes.new('ShaderNodeVertexColor')
attr.layer_name = 'Color'
mat.node_tree.links.new(attr.outputs['Color'],shader.inputs['Base Color'])
shader.inputs['Roughness'].default_value = .42
for name, objs in parts.items():
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objs:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    obj = objs[0]
    obj.name = name
    bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
    obj.data.materials.append(mat)

out = root/'pet-prototype/Assets/Resources/Cozy/PatchworkBunny.fbx'
bpy.ops.export_scene.fbx(filepath=str(out),colors_type='SRGB',bake_anim=False,apply_scale_options='FBX_SCALE_UNITS')
scene.world = bpy.data.worlds.new('Studio')
scene.world.use_nodes = True
scene.world.node_tree.nodes['Background'].inputs[1].default_value = .85
scene.world.node_tree.nodes['Background'].inputs[0].default_value = (1,1,1,1)
scene.world.color = (1,1,1)
scene.render.engine = 'CYCLES'
scene.cycles.samples = 5
scene.cycles.use_denoising = True
scene.view_settings.view_transform = 'Standard'
scene.render.resolution_x = scene.render.resolution_y = 800
scene.render.resolution_percentage = 100
bpy.ops.mesh.primitive_plane_add(size=200)
floor = bpy.data.materials.new('Paper')
floor.use_nodes = True
paper = floor.node_tree.nodes.get('Principled BSDF')
paper.inputs['Emission Color'].default_value = (.89,.8,.74,1)
paper.inputs['Emission Strength'].default_value = .46
bpy.context.object.data.materials.append(floor)
bpy.ops.object.light_add(type='AREA',location=(-3,-4,6))
light = bpy.context.object
light.data.energy = 185
light.data.shape = 'DISK'
light.data.size = 4
light.rotation_euler = (Vector((0,0,1))-light.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=(2.8,-10,3.1))
camera = scene.camera = bpy.context.object
camera.data.type = 'ORTHO'
camera.data.ortho_scale = 3.15
camera.rotation_euler = (Vector((0,0,1.33))-camera.location).to_track_quat('-Z','Y').to_euler()
scene.render.filepath = str(root/'pet-prototype/BunnyPreview.png')
bpy.ops.render.render(write_still=True)
