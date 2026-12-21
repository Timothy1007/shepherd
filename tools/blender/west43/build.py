"""Blender 5.2: blender -b -t 4 -P build.py. Standalone silhouette study, no Unity writes."""
import bpy
from mathutils import Vector as V
from math import cos, sin, pi, tau
from pathlib import Path
from random import Random

out = Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
rng = Random(430)
r = rng.uniform
verts, faces, colors = [], [], []


def tint(code, factor):
    def lin(v):
        v /= 255
        return v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4
    return tuple(min(1, lin((code >> b) & 255) * factor) for b in (16, 8, 0)) + (1,)


def face(points, color, light=1):
    faces.append(tuple(range(len(verts), len(verts) + len(points))))
    verts.extend(points)
    colors.append(tint(color, light))


def fuse_bark(obj):
    from mathutils.noise import noise
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    # Fuse buttresses to trunk before carving grain so seams do not restart at each root.
    obj.data.remesh_voxel_size = .066
    bpy.ops.object.voxel_remesh()
    smooth = obj.modifiers.new("Branch junctions", "SMOOTH")
    smooth.factor = .83
    smooth.iterations = 12
    bpy.ops.object.modifier_apply(modifier=smooth.name)
    mesh = obj.data
    mesh.update()
    grain = []
    for v in mesh.vertices:
        x,y,z = v.co
        p = V((x+.17*sin(z*1.1+y), y+.22*sin(z*.86+x), z*.22))
        fold = noise(p*1.7)
        ridge = abs(noise(p*3.6))
        grain.append((v.normal.copy()*(.105*fold + .058*ridge), fold, ridge, noise(p*9)))
    col = mesh.color_attributes.get('Color') or mesh.color_attributes.new(name='Color', type='FLOAT_COLOR', domain='POINT')
    for v,(offset,fold,ridge,detail) in zip(mesh.vertices,grain):
        v.co += offset
        z = v.co.z
        f = .87 + .3*fold + .44*ridge + .17*detail - .24*max(0,1-z*.55)
        col.data[v.index].color = tint(0xab6546 if z<7 else 0x965640, f)
    for poly in mesh.polygons:
        poly.use_smooth = True
    mod = obj.modifiers.new("Preserve silhouette", "DECIMATE")
    mod.ratio = .15
    bpy.ops.object.modifier_apply(modifier=mod.name)
    obj.select_set(False)


def batch(name):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    col = mesh.color_attributes.new(name='Color', type='FLOAT_COLOR', domain='POINT')
    for poly, color in zip(mesh.polygons, colors):
        for idx in poly.vertices:
            col.data[idx].color = color
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=.0001)
    for f in bm.faces:
        f.smooth = True
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    if name == 'SunlitCrown':
        # Share skylight across nearby leaflets while retaining true twig normals.
        normals = [v.normal.copy() for v in mesh.vertices]
        for poly in mesh.polygons:
            if poly.area > .025 and poly.normal.z > .3:
                for idx in poly.vertices:
                    normals[idx] = (normals[idx]*.23 + V((0,0,.77))).normalized()
        mesh.normals_split_custom_set_from_vertices(normals)
    if name == 'Heartwood':
        fuse_bark(obj)
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    graph = mat.node_tree
    vc = graph.nodes.new('ShaderNodeVertexColor')
    vc.layer_name = 'Color'
    shader = graph.nodes.get('Principled BSDF')
    graph.links.new(vc.outputs[0], shader.inputs['Base Color'])
    shader.inputs['Roughness'].default_value = .94
    shader.inputs['Specular IOR Level'].default_value = .1
    if name == 'SunlitCrown':
        graph.links.new(vc.outputs[0],shader.inputs['Emission Color'])
        shader.inputs['Emission Strength'].default_value = .27
    obj.data.materials.append(mat)
    verts.clear()
    faces.clear()
    colors.clear()


def limb(points, n=11, color=0xa86140):
    # Parallel transport keeps the bark flutes continuous through crooked elbows.
    spine = [V(p[:3]) for p in points]
    normal = V((1, .13, .04))
    phase = r(0, 6)
    grain = [r(.86, 1.14) for _ in range(n)]
    for i, p in enumerate(spine):
        tangent = (spine[min(i+1, len(spine)-1)] - spine[max(i-1, 0)]).normalized()
        side = tangent.cross(normal).normalized()
        normal = side.cross(tangent).normalized()
        ring = []
        for j in range(n):
            a = tau*j/n + .095*i
            rib = 1 + .055*cos(5*a+phase) + .035*sin(3*a)
            ring.append(p + (normal*cos(a) + side*sin(a))*points[i][3]*rib)
        if i:
            for j in range(n):
                f = [.69, .85, .97, 1.03][min(i-1, 3)] if p.z < 3 else 1
                face([last[j-1], last[j], ring[j], ring[j-1]], color, f*grain[j])
        else:
            face(ring[::-1], color, .7)
        last = ring
    face(last, color)


# Front view from west. Screen right = south. Tunnel centred 2 m south of pivot.
limb([(-1,0,-.28,1.88),(-1,0,.6,1.65),(-1.28,0,2,1.73),(-1.18,0,3.4,1.73),
      (-.4,0,4.7,1.96),(-.05,0,5.95,2.06),(.48,0,7.35,1.63),(.38,0,8.85,1.07),
      (-.4,.1,10.2,.58),(-.8,0,11,.25)],32)
limb([(4.42,.4,-.26,1.02),(4.38,.3,.85,.87),(4.46,.24,2.27,.76),(4.15,.21,3.25,.72),
      (2.97,.26,4.19,1.03),(1.62,.19,5.04,1.3),(.22,.15,5.9,1.19)],20)
for ox, radius, count in [(-1,1.57,10),(4.2,.74,7)]:
    for i in range(count):
        a = i*tau/count
        if (ox < 0 and cos(a) > .17) or (ox > 0 and cos(a) < -.12):
            continue
        length = r(1.6,3.5) if ox < 0 else r(1,2)
        limb([(ox+cos(a+.11*d)*d, sin(a+.11*d)*d, h, w*radius)
              for d,h,w in [(radius+length,-.09,.05),(radius+length*.6,.14,.17),(radius+.12,.47,.39),
                            (radius*.96,1.7,.27),(radius*.48,r(2.8,3.1) if ox>0 else r(2.9,4.4),.13)]],10,0xa76240)

# Unequal scaffold heights preserve windows of sky under the canopy.
arms = [
 [(-.3,0,5.3,1.33),(-2,-.2,6.66,1.05),(-3,-.3,7.12,.79),(-4.5,-.6,7.26,.58),(-5.6,-.6,8.15,.36),(-6,-.5,9,.11)],
 [(.15,0,6.25,1.23),(1.85,.1,7.16,1),(3.3,.12,8.41,.83),(3.89,.3,9.7,.56),(4.85,.3,10.8,.26)],
 [(.3,.1,6.7,.94),(1,-1.1,7.5,.8),(2.1,-2.1,8.7,.55),(2.8,-2.8,9.3,.26)],
 [(1,0,7.4,.77),(3.7,.4,8.27,.51),(5.38,.1,8.56,.39),(6,.12,9.16,.12)],
 [(.42,0,8.15,.86),(-1.6,.2,9.46,.62),(-2.7,.55,10.77,.29)],
 [(-.3,0,6.33,1),(-1.2,1.4,7.4,.72),(-2,2.7,8.65,.39),(-1.9,3.1,9.7,.21)],
 [(0,0,7.6,.83),(.5,1.6,8.46,.61),(1.6,3,9.65,.36),(2,3.6,10.3,.14)],
 [(.38,0,8.4,.91),(1.1,.2,9.69,.65),(1,0,10.9,.39),(.6,-.2,11.68,.12)],
 [(-1,0,6.55,.63),(-2,-1.32,7.5,.43),(-2.45,-2.8,8,.28),(-3,-3.4,9.35,.12)]]
crowns = []
for k, arm in enumerate(arms):
    limb(arm,16)
    x,y,z,w = arm[-1]
    crowns.append((x,y,z+.16,r(1.35,1.73)))
    for j in range(4):
        a = j*1.57+k
        dx,dy = cos(a)*r(.88,1.86),sin(a)*r(.87,1.69)
        tip = (x+dx,y+dy,z+r(-.46,.97))
        limb([(*arm[-2][:3],.29),(x+.55*dx,y+.55*dy,z-.6,.18),(*tip,.075)],8)
        crowns.append((*tip,r(1.05,1.48)))
batch('Heartwood')
def spray(p, angle, span, color, light):
    # One slightly cupped silhouette per leaflet. No solid interior.
    for i in range(-2,3):
        a = angle + i*.52 + r(-.11,.11)
        size = span*(1-.135*abs(i))*r(.8,1.15)
        d = V((cos(a),sin(a),r(-.38,.68)))*size
        side = V((-sin(a),cos(a),0))*size*.28
        mid = p + d*.56 + V((0,0,size*.15))
        face([p,mid-side,p+d,mid+side],color,light*r(.83,1.16))


for x,y,z,size in crowns:
    origin = V((x,y,z))
    for j in range(15):
        a = j*2.4 + .3*x
        radius = size*(.18+.82*(j/14)**.6)
        end = origin + V((cos(a)*radius,sin(a)*radius*.83, .47-.45*(radius/size)**2+r(-.2,.22)))
        joint = origin.lerp(end,.55) + V((0,0,.09))
        limb([(*origin,.044),(*joint,.031),(*end,.013)],5,0x734933)
        for f in [.45,.74,1]:
            p = joint.lerp(end,(f-.45)/.55)
            p.z += r(-.04,.06)
            level = p.z + .29*sin(p.x*1.68+p.y) + r(-.24,.24)
            palette = [0x286b55,0x348554,0x689d43,0x94b339,0xc5b942,0xe7ae39]
            code = palette[max(0,min(5,int((level-8.05)*1.07)))]
            spray(p,a+r(-1.4,1.4),size*r(.35,.56),code,1.05)
batch('SunlitCrown')

for x,y,z in [(-5.3,-.62,7.95),(-4.3,-.77,7.23),(-3.97,-.79,7.23),(5.45,-.12,8.6),(2.35,-2.5,9.12)]:
    end=z-r(.96,1.69)
    limb([(x,y,z,.039),(x+.05,y,end,.021)],6,0x64402e)
    limb([(x+.05,y,end-.68,.02),(x+.05,y,end-.4,.21),(x+.05,y,end-.1,.135),(x+.05,y,end,.034)],9,0xec8230)
    limb([(x+.05,y,end-.6,.116),(x+.05,y,end-.43,.219)],9,0xffdb82)
batch('SeedPods')

# Check the traversable rectangle on the evaluated wood mesh.
from mathutils.bvhtree import BVHTree
deps = bpy.context.evaluated_depsgraph_get()
wood = BVHTree.FromObject(bpy.data.objects['Heartwood'], deps)
for i in range(25):
    for j in range(27):
        assert wood.ray_cast(V((.8+i*.1,-6,j*.1)), V((0,1,0)),12)[0] is None, (i,j)
for obj in bpy.context.scene.objects:
    print(obj.name,len(obj.data.polygons))
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'AncientTree.blend'),compress=True)
scene=bpy.context.scene
scene.world=bpy.data.worlds.new('Day')
scene.world.color=(.88,.91,.94)
scene.render.engine='CYCLES'
scene.cycles.samples=4
scene.cycles.use_denoising=True
scene.view_settings.view_transform='Standard'
scene.render.resolution_x=1280
scene.render.resolution_y=960
scene.render.resolution_percentage=100
bpy.ops.mesh.primitive_plane_add(size=300)
ground=bpy.context.object
mat=bpy.data.materials.new('Ochre')
mat.diffuse_color=tint(0xe7bc85,1)
ground.data.materials.append(mat)
bpy.ops.object.light_add(type='SUN', location=(-10,-12,20))
sun=bpy.context.object
sun.rotation_euler=(-sun.location).to_track_quat('-Z','Y').to_euler()
sun.data.energy=2.45
sun.data.angle=.15
bpy.ops.object.camera_add()
cam=scene.camera=bpy.context.object
cam.data.type='ORTHO'
for name,loc,width in [('West',(-2,-32,10),19.8),('Play', (21,-21,30),23)]:
    cam.location=loc
    cam.rotation_euler=(V((0,0,6.4))-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.ortho_scale=width
    scene.render.filepath=str(out/(name+'-Leaf.png'))
    bpy.ops.render.render(write_still=True)
