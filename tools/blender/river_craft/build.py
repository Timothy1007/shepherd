"""Blender 5.2. River-local metres. Mesh origins match pickup, sailing and launch anchors."""
from pathlib import Path
from random import Random
from math import pi, sin, cos
from mathutils import Vector
import bpy

bpy.ops.wm.read_factory_settings(use_empty=True)
out = Path(__file__).resolve().parents[3] / "pet-prototype/Assets/Resources/Cozy/RiverCraft.fbx"
rng = Random(271)
R = rng.uniform
verts, faces, colors = [], [], []
gold = 0xffbf44
teal = 0x287375


def face(points, code, gain=1):
    faces.append(tuple(range(len(verts), len(verts)+len(points))))
    verts.extend((-x, -z, h) for x,z,h in points)
    def linear(i):
        v = ((code >> i) & 255)/255
        return min(1, gain*(v/12.92 if v < .04045 else ((v+.055)/1.055)**2.4))
    colors.extend([tuple(linear(i) for i in (16,8,0))+(1,)]*len(points))


def finish(name):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    attr = mesh.color_attributes.new(name='Col', type='BYTE_COLOR', domain='POINT')
    for item, color in zip(attr.data, colors):
        item.color = color
    mesh.update()
    bpy.context.collection.objects.link(bpy.data.objects.new(name, mesh))
    verts.clear()
    faces.clear()
    colors.clear()


def timber(a, b, radius, color, taper=1, bark=True, sides=10):
    a,b = Vector(a),Vector(b)
    axis = (b-a).normalized()
    u = axis.orthogonal().normalized()
    v = axis.cross(u)
    rays = [u*cos(i*2*pi/sides)+v*sin(i*2*pi/sides) for i in range(sides)]
    tones = [R(.73,1.18) for _ in rays]
    previous = None
    for t, scale in ([(0,.91),(.027,1),(.57,.99),(.974,1),(1,.91)] if bark else [(0,1),(1,1)]):
        center = a.lerp(b,t)
        ring = [center+d*(radius*scale*(1+(taper-1)*t)*(R(.94,1.05) if bark else 1)) for d in rays]
        if previous:
            for i,p in enumerate(ring):
                face([previous[i-1],previous[i],p,ring[i-1]],color,tones[i]*R(.92,1.04))
        if t in (0,1):
            edge = ring if t else ring[::-1]
            if bark:
                for factor, shade in [(.78,0x81442c),(.54,0xf0b97b),(.42,0xbb7043)]:
                    inside = [center.lerp(p,factor) for p in edge]
                    for i,p in enumerate(edge):
                        face([edge[i-1],p,inside[i],inside[i-1]],shade)
                    edge = inside
            face(edge,0xf2c184 if bark else color)
        previous = ring


def wrap(x,z,h,r):
    for i,color in enumerate([0x99502c,gold,0xffdc75,gold,teal]):
        start = x+(i-2.5)*.034
        timber((start,z,h),(start+.034,z,h),r+(.008 if i%2 else 0),color,bark=False,sides=14)


for i in range(3):
    length = [.77,.86,.73][i]
    timber((-length,0,0),(length,0,.016),.158,[0xc17a43,0xb76936,0xd28e54][i],.81)
    timber((-.38,0,.06),(-.62,.15,.31),.075,0xa66338,.53)
    timber((.27,0,.07),(.44,-.12,.21),.064,0xc5824b,.62)
    wrap(.05,0,.01,.165)
    timber((.04,.14,.1),(.23,.23,.017),.025,gold,bark=False)
    finish('Driftwood'+str(i))

for i in range(-2,3):
    z = i*.307
    timber((-1.1+R(-.06,.06),z,.091),(1.09+R(-.06,.06),z,.091),.159,
           [0xb66b38,0xd99752,0xc78347,0xd58b47,0xae6139][i+2])
    for x in (-.76,.76):
        wrap(x,z,.091,.17)
for x in (-.76,.76):
    timber((x,-.83,.012),(x,.83,.012),.075,0x884125)
    for z in (-.7,.7):
        timber((x-.11,z,.18),(x+.11,z,.18),.034,teal,bark=False)
finish('Raft')

# Braced understructure and short mooring lines on the existing landing, never across the launch.
for x in (-1.1,1.1):
    timber((x,-1.42,-.19),(x,1.42,-.19),.113,0x853f29)
    for j in range(9):
        def rope(t):
            return (x,-1.05+2.4*t,.24-.19*sin(pi*t))
        timber(rope(j/9),rope((j+1)/9),.024,0xe6ac61,bark=False,sides=6)
    for j in range(10):
        z = -1.35+j*.3
        timber((x*.79,z,-.03),(x*.79,z,.022),.03,0x674437,bark=False,sides=6)
finish('LandingDetails')

bpy.ops.export_scene.fbx(filepath=str(out),object_types={'MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z',axis_up='Y',bake_space_transform=True,mesh_smooth_type='FACE',colors_type='SRGB')
