"""Blender 5.2: blender -b --factory-startup -P build.py -- input.glb|--handmade|--ghost [output.fbx]"""
from pathlib import Path
import sys
import math
import bmesh
import bpy as b
import numpy as np
from mathutils import Vector, Quaternion
from math import sin, cos, pi, atan2, hypot

args = sys.argv[sys.argv.index('--') + 1:]
ghost = args[0] == '--ghost'
handmade = ghost or args[0] == '--handmade'
filename = 'PinkGhost.fbx' if ghost else 'PinkCushion.fbx' if handmade else 'PinkWorkshop.fbx'
target = Path(args[1]).resolve() if len(args)>1 else Path(__file__).resolve().parents[3] / 'pet-prototype/Assets/Resources/Cozy' / filename
b.ops.wm.read_factory_settings(use_empty=True)
s = b.context.scene
def mat(name, color):
    m = b.data.materials.new(name)
    m.use_nodes = True
    m.diffuse_color = (*color, 1)
    n = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'))
    n.inputs['Base Color'].default_value = (*color, 1)
    n.inputs['Roughness'].default_value = 0.96
    n.inputs['Specular IOR Level'].default_value = 0.035
    return m
rose = mat('Rose', (0.88, 0.265, 0.425))
cream = mat('Ivory', (1, 0.85, 0.655))
ink = mat('Ink', (0.045, 0.032, 0.106))
def apply(obj, mod):
    b.context.view_layer.objects.active = obj
    b.ops.object.modifier_apply(modifier=mod.name)

def loft(name, rows, profile, count=48):
    verts, faces = [], []
    for j, row in enumerate(rows):
        for k in range(count):
            verts.append(profile(row, 2*pi*k/count))
            if j:
                a = (j-1)*count+k
                c = (j-1)*count+(k+1)%count
                faces.append((a,c,c+count,a+count))
    faces.extend([tuple(reversed(range(count))),tuple(range(len(verts)-count,len(verts)))])
    mesh = b.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    obj = b.data.objects.new(name, mesh)
    s.collection.objects.link(obj)
    for f in mesh.polygons:
        f.use_smooth = True
    mod = obj.modifiers.new('Padding','SUBSURF')
    mod.levels = 1
    apply(obj, mod)
    return obj


def cushion(row, t):
    z, w, depth, ear = row
    u = cos(t)
    x = w*u
    # 兩個耳角從枕頭邊緣捏出，保留中間凹陷和一高一低的輪廓。
    tip = ear*abs(u)**6
    if ghost:
        # 兩側底角受填充物擠壓，前後中央略微提起。
        low = max(0, 1-z/.24)
        puff = .013*cos(6*t+.3)*low + .009*sin(3*t)*z
        return (x + tip*.014*u-.026*z, (depth+puff)*sin(t),
                z+tip*(.121-.002*u)-.003*z*u+low*(.033*sin(t)**10+.013*(1+cos(6*t))))
    crease = .015*cos(6*t)*max(0,1-z/.17)
    return (x + .036*tip*u-.024*z, (depth+crease)*sin(t),
            z + tip*(.135-.039*u) - .032*z*u + .022*max(0,1-z/.13)*sin(t)**12)


def mask_surface(row, t):
    radius, front = row
    u, v = cos(t), sin(t)
    x = .212*radius*u*(1+.14*v)
    if ghost:
        return (x-.018, -front-.039+.048*radius**2, .65+.194*radius*v-.012*x)
    return (x-.018, -front+.042*radius**2, .65+.206*radius*v-.11*x)


def sleeve(row, t):
    z, x, y, r = row
    if ghost:
        # 大袖口朝地攤開。下方寬且扁，褶線從肩頭向袖口斜著展開。
        flared = max(0, 1-z/.48)
        ripple = cos(5*t+d*z*4+.65)
        fold = 1+flared*(.13*ripple+.047*cos(3*t-.4))
        return (d*x+r*cos(t)*fold, -y+r*(1.09+.21*flared)*sin(t)*fold,
                z+.014*flared*(1+ripple)+.008*flared*cos(3*t))
    fold = 1 + .105*cos(5*t+.4)*max(0,1-z/.23)
    return (d*x+r*cos(t)*fold, -y+.89*r*sin(t)*fold, z+.012*(1+cos(4*t))*max(0,1-z/.13))


if handmade:
    o = loft('Pillow', [
        (.009,.16,.145,0),(.012,.276,.226,0),(.039,.342,.283,0),(.125,.365,.3,0),
        (.235,.365,.302,0),(.34,.362,.279,0),(.465,.361,.265,0),(.6,.369,.273,0),
        # 額頭保留填充厚度，耳角沿著寬弧回到頭頂。
        (.71,.378,.257,.025),(.79,.371,.225,.39),(.843,.352,.188,.77),
        (.874,.323,.155,.936),(.893,.287,.132,.86),(.908,.252,.111,.55),
        (.921,.219,.095,.21),(.936,.177,.077,.025),(.946,.115,.052,0),
        (.95,.05,.023,0)] if ghost else [
        (.008,.17,.14,0),(.012,.31,.21,0),(.055,.351,.241,0),(.16,.35,.252,0),
        (.32,.30,.233,0),(.46,.299,.222,0),(.63,.339,.239,0),(.78,.333,.207,.24),
        (.826,.318,.147,.80),(.847,.289,.094,.89),(.859,.263,.062,.31),(.884,.182,.045,0),
        (.889,.065,.015,0)], cushion,64)
    # 面具從後到前沿 -Y 擠出，頂點迴圈位於 XZ 平面。
    face = loft('IvoryMask',[(.70,.108),(.95,.157),(1,.254),(.99,.275),(.91,.282),(.55,.289),(.1,.294)],mask_surface)
    o.data.materials.append(rose)
    face.data.materials.append(cream)
else:
    source = Path(args[0]).resolve()
    b.ops.import_scene.gltf(filepath=str(source))
    s = b.context.scene
    o = next((x for x in s.objects if x.type == 'MESH'))
    m = o.data
    xyz = np.empty(len(m.vertices) * 3, 'f')
    m.vertices.foreach_get('co', xyz)
    xyz = xyz.reshape(-1, 3)
    xyz[:, 2] -= xyz[:, 2].min()
    src = o
    o = src.copy()
    o.data = m.copy()
    s.collection.objects.link(o)
    b.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    b.context.view_layer.objects.active = o

    # 原檔高一公尺，兩手和腹部連成一片。先收回突出部分再以體素重建表面。
    x, y, z = xyz.T
    r = np.sqrt((x / 0.35) ** 2 + ((y - 0.025) / 0.24) ** 2)
    w = np.clip((0.416 - z) / 0.16, 0, 1) * np.clip((0.04 - y) / 0.08, 0, 1)
    q = 1 - w * np.maximum(0, 1 - 1 / np.maximum(r, 0.01))
    x *= q
    y[:] = (y - 0.025) * q + 0.025
    o.data.vertices.foreach_set('co', xyz.ravel())
    o.data.update()
    o.data.remesh_voxel_size = 0.008
    b.ops.object.voxel_remesh()
    mod = o.modifiers.new('Soft', 'SMOOTH')
    mod.factor = 0.65
    mod.iterations = 7
    b.ops.object.modifier_apply(modifier=mod.name)

    # 從原圖反查臉部遮罩，保留不對稱的頭型和眼睛位置。
    mat = m.materials[0]
    node = next((n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'))
    im = node.inputs['Base Color'].links[0].from_node.image
    W, H = im.size
    px = np.empty(W * H * 4, 'f')
    im.pixels.foreach_get(px)
    px = px.reshape(H, W, 4)
    uv = m.uv_layers.active.data
    col = []
    for v in o.data.vertices:
        a = v.co
        if a.z < 0.47 or a.y > -0.12:
            col.append(0)
            continue
        ok, pt, no, i = src.closest_point_on_mesh(a)
        u, t = uv[m.polygons[i].loop_start].uv
        R, G, B, _ = px[int(t * H) % H, int(u * W) % W]
        col.append(1 if G > R * 0.69 and R > 0.45 else 2 if R < 0.42 else 0)
    o.data.materials.clear()
    g = o.vertex_groups.new(name='Face')
    g.add([i for i, v in enumerate(col) if v], 1, 'REPLACE')
    b.data.objects.remove(src, do_unlink=True)
    o.name = 'Pillow'

    s = b.context.scene
    o = b.data.objects['Pillow']

    o.data.materials.append(rose)
    o.data.materials.append(cream)
    vs = o.data.vertices
    for f in o.data.polygons:
        f.use_smooth = True
        if f.center.z < 0.853 and sum((bool(vs[i].groups) for i in f.vertices)) >= 2:
            f.material_index = 1
    o.vertex_groups.clear()

    for v in vs:
        x, y, z = v.co
        if z < 0.465:
            t = min(1, max(0, (0.465 - z) / 0.138))
            t = t * t * (3 - 2 * t)
            w = 0.255 + 0.063 * min(1, max(0, (0.46 - z) / 0.29))
            q = math.hypot(x / w, (y - 0.015) / 0.23)
            k = 1 - t + t * min(1, math.sqrt(max(0.001, 1 - (max(0, 0.085 - z) / 0.086) ** 2))) / max(q, 0.01)
            v.co = (x * k, 0.015 + (y - 0.015) * k, z)
    for _ in range(2):
        mod = o.modifiers.new('Smooth', 'SMOOTH')
        mod.iterations = 6
        mod.factor = 0.72
        apply(o, mod)
    mod = o.modifiers.new('Reduce', 'DECIMATE')
    mod.ratio = 0.19
    apply(o, mod)

    bm = bmesh.new()
    bm.from_mesh(o.data)
    edges = [e for e in bm.edges if len(set((f.material_index for f in e.link_faces))) > 1]
    border = set((v for e in edges for v in e.verts))
    for _ in range(7):
        new = {}
        for v in border:
            ns = [e.other_vert(v).co for e in v.link_edges if e.other_vert(v) in border]
            if ns:
                new[v] = v.co.lerp(sum(ns, Vector()) / len(ns), 0.54)
        for v, p in new.items():
            v.co = p

    # 抬手後會露出原本的凹洞，底部以封閉的橢圓環重建。
    cut = bmesh.ops.bisect_plane(bm, geom=list(bm.verts) + list(bm.edges) + list(bm.faces), plane_co=(0, 0, 0.134), plane_no=(0, 0, 1), clear_inner=True)
    rim = [e for e in bm.edges if e.is_boundary]
    loop = [rim[0].verts[0]]
    while True:
        nxt = [e.other_vert(loop[-1]) for e in loop[-1].link_edges if e.is_boundary and e.other_vert(loop[-1]) not in loop]
        if not nxt:
            break
        loop.append(nxt[0])
    N = len(loop)
    ang = lambda v: math.atan2((v.co.y - 0.015) / 0.23, v.co.x / 0.318)
    if sum((v.co.x * w.co.y - v.co.y * w.co.x for v, w in zip(loop, loop[1:] + loop[:1]))) < 0:
        loop.reverse()
    first = ang(loop[0])
    for z, r in [(0.105, 1), (0.072, 0.984), (0.04, 0.931), (0.019, 0.83), (0.012, 0.57), (0.011, 0.31)]:
        new = []
        for i, v in enumerate(loop):
            t = first + 2 * pi * i / N
            if z > 0.05:
                t += 0.6 * math.remainder(ang(v) - t, 2 * pi)
            new.append(bm.verts.new((0.318 * r * cos(t), 0.015 + 0.23 * r * sin(t), z)))
        for i in range(N):
            bm.faces.new((loop[i - 1], new[i - 1], new[i], loop[i])).smooth = True
        loop = new
    bm.faces.new(loop[::-1]).smooth = True
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(o.data)
    bm.free()
    o.data.update()
ad = b.data.armatures.new('Pink')
rig = b.data.objects.new('Controls', ad)
s.collection.objects.link(rig)
b.context.view_layer.objects.active = rig
rig.select_set(True)

def bone(name, h, t, parent=None):
    x = ad.edit_bones.new(name)
    x.head = h
    x.tail = t
    if parent:
        x.parent = ad.edit_bones[parent]
b.ops.object.mode_set(mode='EDIT')
bone('Root', (0, 0, 0), (0, 0, 0.12))
bone('Body', (0, 0, 0.02), (0, 0, 0.46), 'Root')
bone('Head', (0, 0, 0.46), (0, 0, 0.87), 'Body')
for side, d in [('L', 1), ('R', -1)]:
    bone('Ear.' + side, (d * 0.17, 0, 0.79), (d * 0.28, 0, 0.94), 'Head')
    for j in range(3):
        bone(str(j) + side, (d * 0.212, -0.126, 0.39 - 0.13 * j), (d * 0.212, -0.126, 0.26 - 0.13 * j), 'Body' if not j else str(j - 1) + side)
b.ops.object.mode_set(mode='OBJECT')

def bind(ob, fn):
    ob.parent = rig
    for v in ob.data.vertices:
        for name, w in fn(*v.co).items():
            if w > 0:
                (ob.vertex_groups.get(name) or ob.vertex_groups.new(name=name)).add([v.index], w, 'REPLACE')
    ob.modifiers.new('Rig', 'ARMATURE').object = rig

def clamp(x):
    return max(0, min(x, 1))

def body(x, y, z):
    h = clamp((z - 0.32) / 0.19)
    e = clamp((abs(x) - 0.17) / 0.105) * clamp((z - 0.72) / 0.13)
    return {'Body': 1 - h, 'Head': h - e, 'Ear.' + ('L' if x > 0 else 'R'): e}
bind(o, body)
if handmade:
    bind(face, lambda *a: {"Head": 1})
for side, d in [('L', 1), ('R', -1)]:
    # 每圈依序記錄離地高度、左右偏移、向前偏移及半徑。
    rings = [(.002,.353,.135,.064),(.006,.355,.14,.125),(.038,.35,.137,.133),
             (.113,.323,.134,.108),(.242,.295,.125,.083),(.357,.265,.11,.069),
             (.418,.237,.094,.056),(.452,.223,.08,.016)]
    if ghost:
        rings = [(.009,.398,-.025,.085),(.009,.411,-.029,.158),(.019,.418,-.027,.195),
                 (.049,.41,-.014,.192),(.086,.394,.016,.173),(.153,.375,.05,.156),
                 (.25,.342,.077,.139),(.358,.317,.074,.123),(.44,.292,.058,.105),
                 (.507,.267,.045,.086),(.555,.24,.033,.05)]
    arm = loft('Sleeve.'+side,rings,sleeve,48 if ghost else 32)
    arm.data.materials.append(rose)

    def hand(x, y, z):
        u = clamp((0.32 - z) / 0.125)
        v = clamp((0.19 - z) / 0.12)
        if ghost and z > .32:
            # 肩部跟著身體形變，越靠近袖口越交由袖骨控制。
            blend = clamp((z-.32)/.15)
            return {**{k: w*blend for k,w in body(x,y,z).items()}, '0'+side: 1-blend}
        return {'0' + side: 1 - u, '1' + side: u - v, '2' + side: v}
    bind(arm, hand)
    if ghost:
        # 保留獨立袖骨與網格，接縫處的光照沿枕頭表面連續過渡。
        normals = []
        for vert in arm.data.vertices:
            hit, point, normal, _ = o.closest_point_on_mesh(vert.co)
            fade = clamp((vert.co.z-.19)/.18) if hit else 0
            fade *= clamp(1-(vert.co-point).length/.135)
            normals.append(vert.normal.lerp(normal, fade*fade*(3-2*fade)).normalized())
        arm.data.normals_split_custom_set_from_vertices(normals)
    x = 0.043 if d > 0 else -0.068
    z = 0.656 if d > 0 else 0.664
    if ghost:
        z = .66 - .001*d
    hit, p, _, _ = (face if handmade else o).ray_cast((x, -1, z), (0, 1, 0))
    b.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=16, location=p)
    eye = b.context.object
    eye.name = 'Eye.' + side
    eye.scale = (0.029, 0.012, 0.059)
    eye.rotation_euler.y = .025 if ghost else .16
    eye.data.materials.append(ink)
    b.ops.object.transform_apply(location=True, rotation=True, scale=True)
    # 讓眼睛貼著面具的曲面，從側面看也不會浮起。
    for vertex in eye.data.vertices:
        u, depth, height = vertex.co
        found, point, _, _ = (face if handmade else o).ray_cast((u, -1, height), (0, 1, 0))
        if found:
            vertex.co.y = point.y + (depth-p.y)*.39 - .0007
    eye.data.update()
    for f in eye.data.polygons:
        f.use_smooth = True
    bind(eye, lambda *a: {'Head': 1})

s = b.context.scene
s.frame_set(1)
rig = b.data.objects['Controls']

# FBX 用 sRGB 輸出，Blender 色彩屬性需先轉為線性值。
def linear(v):
    return v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4

def tint(rgb):
    return tuple((linear(int(rgb[i:i + 2], 16) / 255) for i in (0, 2, 4))) + (1,)
for ob in list(s.objects):
    if ob.type != 'MESH':
        continue
    m = ob.data
    col = m.color_attributes.new(name='Paint', type='BYTE_COLOR', domain='CORNER')
    for f in m.polygons:
        x, y, z = f.center
        color = 'F58BA6'
        if ob.name.startswith('Eye'):
            color = '302044'
        elif ob.name.startswith('Sleeve'):
            color = 'F58BA6' if ghost else ('E6739D' if z < 0.075 else 'F88EAE')
        elif f.material_index or ob.name == 'IvoryMask':
            color = 'FFF1CC'
        for i in f.loop_indices:
            col.data[i].color = tint(color)
    m.materials.clear()
    m.materials.append(b.data.materials['Rose'])

def dot(name, x, y, z, w, h, col, bone, angle=0):
    b.ops.mesh.primitive_uv_sphere_add(segments=10, ring_count=6, location=(x, y, z))
    ob = b.context.object
    ob.name = name
    ob.scale = (w, 0.006, h)
    ob.rotation_euler.y = angle
    b.ops.object.transform_apply(location=True, rotation=True, scale=True)
    me = ob.data
    me.materials.append(b.data.materials['Rose'])
    colors = me.color_attributes.new(name='Paint', type='BYTE_COLOR', domain='CORNER')
    for item in colors.data:
        item.color = tint(col)
    for p in me.polygons:
        p.use_smooth = True
    ob.parent = rig
    ob.vertex_groups.new(name=bone).add(list(range(len(me.vertices))), 1, 'REPLACE')
    ob.modifiers.new('Skin', 'ARMATURE').object = rig
body = face if handmade else b.data.objects['Pillow']
for index, x in enumerate([-0.068, 0.043]):
    x = -0.129 if index == 0 else 0.105
    hit, p, _, _ = body.ray_cast((x, -1, 0.61), (0, 1, 0))
    if hit:
        dot('Blush', *p, 0.022, 0.011, 'F79A90', 'Head', 0.1)
b.ops.object.select_all(action='DESELECT')
for ob in s.objects:
    if ob.name.startswith(('Thread', 'Glint', 'Blush')) or ob == body:
        ob.select_set(True)
b.context.view_layer.objects.active = body
b.ops.object.join()
# 將靜止時的座標保留在 UV，動作時布紋及補丁才能跟著蒙皮。
for ob in s.objects:
    if ob.type != 'MESH':
        continue
    me = ob.data
    while me.uv_layers:
        me.uv_layers.remove(me.uv_layers[0])
    planar = me.uv_layers.new(name='Cloth')
    depth = me.uv_layers.new(name='Depth')
    for loop in me.loops:
        x, y, z = me.vertices[loop.vertex_index].co
        planar.data[loop.index].uv = (x, z)
        kind = 1 if ob.name.startswith('Eye') else 0
        if ghost and ob.name.startswith('Sleeve'):
            kind = 2
        depth.data[loop.index].uv = (y, kind)
if handmade and target.parent != Path(__file__).resolve().parents[3] / 'pet-prototype/Assets/Resources/Cozy':
    if ghost:
        # 在 Blender 的材質預覽也顯示模型本身的頂點上色。
        nodes = rose.node_tree.nodes
        paint = nodes.new('ShaderNodeVertexColor')
        paint.layer_name = 'Paint'
        rose.node_tree.links.new(paint.outputs[0], next(n for n in nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'])
        for area in b.context.screen.areas:
            if area.type == 'VIEW_3D':
                view = area.spaces.active
                view.shading.color_type = 'VERTEX'
                view.overlay.show_overlays = False
                view.region_3d.view_location = (0,0,.5)
                view.region_3d.view_rotation = Quaternion((1,0,0),1.37)
                view.region_3d.view_distance = 2
    b.ops.wm.save_as_mainfile(filepath=str(target.with_suffix('.blend')))
b.ops.export_scene.fbx(filepath=str(target), object_types={'MESH', 'ARMATURE'}, add_leaf_bones=False, bake_anim=False, colors_type='SRGB')
