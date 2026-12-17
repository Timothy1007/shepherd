"""Blender 5.2: 噬光獸一階造型試做「蒲公英幼崽」。

本體是一顆蒲公英絨球，臉從絨毛裡露出來；龍只借兩個特徵：捲起的花萼小角、鋸齒葉翅膀
（蒲公英的名字本來就是「獅子牙」，鋸齒葉剛好像龍翼）。尾巴是花莖，尖端還留著一朵小黃花。
只是外型探索，還沒定案，所以不匯出到 Unity，只算幾張預覽圖。
用法：blender -b --python build.py -- <輸出資料夾> [--tail flower|bud|puff|leaf]
單位是公尺，角色面向 +X（跟其他 build.py 一樣）。
"""
import sys
from math import cos, pi, sin, sqrt
from pathlib import Path
from random import Random

import bpy
from mathutils import Vector

output_folder = Path(sys.argv[sys.argv.index('--') + 1]) if '--' in sys.argv else Path(__file__).parent / 'renders'
output_folder.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
rng = Random(1217)

CORE_WHITE = 'fbf4e6'
PAPPUS_STALK = 'efe6d2'
PAPPUS_TIP = 'fffdf6'
FACE_CREAM = 'fff3df'
EYE_DARK = '2b2140'
CHEEK_PINK = 'f3a9a2'
MOUTH = '8a5560'
LEAF_GREEN = '84ab52'
LEAF_RIB = 'c3d98a'
SEPAL_GREEN = '6f9a4c'
STEM_GREEN = '8fb35e'
PETAL_YELLOW = 'ffcf3a'
FLOWER_HEART = 'f0a020'
SEED_BROWN = 'a8714a'
GLOW_YELLOW = 'ffe48a'

# 絨球核心。整隻高度約 0.5 m，跟陶土球差不多大，站在旁邊才像夥伴。
CORE_CENTER = Vector((0.0, 0.0, 0.2))
CORE_RADIUS = 0.155
PAPPUS_LENGTH = 0.06  # 冠毛短而密，尖端毛團互相疊起來才像一團絨，不像插滿棉花棒
GLOWING_TIP_RATIO = 0.3  # 約三成的冠毛尖在發光，表示牠剛吃過光；之後可以接遊戲裡的光量


class MeshBuilder:
    def __init__(self, emissive=False):
        self.vertices, self.faces, self.colors = [], [], []
        # CozyToon 把頂點色 alpha＝0 當成自己發光（跟眼睛、提燈燈罩同一套規則）。
        self.alpha = 0.0 if emissive else 1.0

    def point(self, position, hex_color, brightness=1.0):
        self.vertices.append(tuple(position))
        rgb = [min(1.0, int(hex_color[i:i + 2], 16) * brightness / 255) for i in (0, 2, 4)]
        self.colors.append((*rgb, self.alpha))
        return len(self.vertices) - 1

    def absorb(self, other):
        """把另一個 builder 併進來，匯出成一個網格（遊戲裡少一次 draw call）。"""
        offset = len(self.vertices)
        self.vertices += other.vertices
        self.colors += other.colors
        self.faces += [tuple(i + offset for i in face) for face in other.faces]

    def bridge(self, ring_a, ring_b):
        for i in range(len(ring_a)):
            self.faces.append((ring_a[i - 1], ring_a[i], ring_b[i], ring_b[i - 1]))

    def ellipsoid(self, center, radii, hex_color, segments=14, rings=8, noise=0.0):
        """Baked top-light gradient keeps the gouache banding even before lighting."""
        previous = None
        for j in range(rings + 1):
            t = pi * (j / rings - 0.5)
            ring = []
            for i in range(segments):
                u = i * 2 * pi / segments
                jitter = rng.uniform(1 - noise, 1 + noise)
                offset = Vector((radii[0] * cos(u) * cos(t), radii[1] * sin(u) * cos(t), radii[2] * sin(t)))
                ring.append(self.point(Vector(center) + offset * jitter, hex_color, 0.9 + 0.12 * sin(t)))
            if previous is None:
                self.faces.append(ring[::-1])
            else:
                self.bridge(previous, ring)
            previous = ring
        self.faces.append(previous)

    def tube(self, path, hex_color, sides=8):
        """path: list of (x, y, z, radius). 4 點以上會用 Catmull-Rom 補點，才彎得圓。"""
        if len(path) >= 4:
            path = smooth_path(path, 5)
        previous = None
        previous_side = None
        for j, (*position, radius) in enumerate(path):
            ahead = Vector(path[min(j + 1, len(path) - 1)][:3])
            behind = Vector(path[max(j - 1, 0)][:3])
            axis = (ahead - behind).normalized()
            if previous_side is None:
                side = axis.cross(Vector((0, 0, 1)))
                side = side.normalized() if side.length > 1e-4 else axis.orthogonal().normalized()
            else:
                # 沿路徑延續上一圈的方向，垂直段才不會翻面折斷。
                side = (previous_side - axis * previous_side.dot(axis)).normalized()
            previous_side = side
            up = axis.cross(side)
            ring = [self.point(Vector(position) + radius * (side * cos(a) + up * sin(a)), hex_color)
                    for a in (i * 2 * pi / sides for i in range(sides))]
            if previous is None:
                self.faces.append(ring[::-1])
            else:
                self.bridge(previous, ring)
            previous = ring
        self.faces.append(previous)

    def leaf(self, root, forward, outward, length, width, teeth):
        """鋸齒葉：沿中肋往外長，邊緣一齒一齒往根部勾（像蒲公英葉，也像小龍翼）。"""
        root, forward, outward = Vector(root), Vector(forward).normalized(), Vector(outward).normalized()
        normal = forward.cross(outward).normalized()
        rib = []
        for i in range(teeth * 2 + 1):
            t = i / (teeth * 2)
            # 葉面微微往上捲，正面看才有厚度，不是一張紙。
            curl = normal * (0.25 * width * sin(pi * t))
            rib.append(root + forward * (length * t) + curl)
        rib_indices = [self.point(p, LEAF_RIB) for p in rib]
        for side in (1, -1):
            edge_indices = []
            for i, rib_point in enumerate(rib):
                t = i / (teeth * 2)
                envelope = width * sin(pi * min(1.0, t * 1.15)) if t < 0.98 else 0.0
                # 奇數點是齒尖（往外又往根部勾），偶數點是齒間凹口。
                if i % 2:
                    offset = outward * side * envelope * 1.0 - forward * (length * 0.06)
                else:
                    offset = outward * side * envelope * 0.45
                edge_indices.append(self.point(rib_point + offset, LEAF_GREEN, 0.95 + 0.1 * t))
            for i in range(len(rib) - 1):
                quad = (rib_indices[i], edge_indices[i], edge_indices[i + 1], rib_indices[i + 1])
                if side < 0:
                    quad = quad[::-1]
                self.faces.append(quad)
                self.faces.append(quad[::-1])

    def to_object(self, name, material, pivot=(0.0, 0.0, 0.0)):
        """pivot：物件原點放在這裡（葉根、尾巴根），Unity 裡繞它轉才像從身體長出來。"""
        pivot = Vector(pivot)
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata([tuple(Vector(v) - pivot) for v in self.vertices], [], self.faces)
        mesh.update()
        attribute = mesh.color_attributes.new(name='Col', type='BYTE_COLOR', domain='POINT')
        for element, color in zip(attribute.data, self.colors):
            element.color_srgb = color
        mesh.materials.append(material)
        for polygon in mesh.polygons:
            polygon.use_smooth = True
        obj = bpy.data.objects.new(name, mesh)
        obj.location = pivot
        bpy.context.collection.objects.link(obj)
        return obj


def smooth_path(path, steps):
    points = [Vector(p) for p in path]
    padded = [points[0]] + points + [points[-1]]
    result = []
    for i in range(1, len(padded) - 2):
        p0, p1, p2, p3 = padded[i - 1], padded[i], padded[i + 1], padded[i + 2]
        for s in range(steps):
            t = s / steps
            result.append(tuple(0.5 * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t
                                       + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3)))
    result.append(tuple(points[-1]))
    return result


def fibonacci_directions(count):
    for i in range(count):
        z = 1 - 2 * (i + 0.5) / count
        radius = sqrt(max(0.0, 1 - z * z))
        angle = i * 2.39996
        yield Vector((radius * cos(angle), radius * sin(angle), z))


def at_core(x, y, z):
    return CORE_CENTER + Vector((x, y, z))


body = MeshBuilder()
glow = MeshBuilder(emissive=True)
# 會動的零件分開做，Unity 裡用程式拍翅膀、搖尾巴（沒有骨架）。
wing_left, wing_right = MeshBuilder(), MeshBuilder()
tail, tail_glow = MeshBuilder(), MeshBuilder(emissive=True)

# --export：做遊戲用的輕量版並匯出 FBX 到 Unity；冠毛數量砍到約一半、細絲少一點。
EXPORT_FOR_GAME = '--export' in sys.argv
PAPPUS_COUNT = 280 if EXPORT_FOR_GAME else 520
UMBRELLA_STRANDS = 6 if EXPORT_FOR_GAME else 9  # 每根冠毛尖散開的細絲數；細絲互相交疊才讀得出「絨」
UMBRELLA_REACH = 0.028
# 遊戲鏡頭離得遠（36 m、FOV 28），原本的細絲會細到不到一個像素而閃爍，遊戲版加粗。
STRAND_THICKNESS = 2.2 if EXPORT_FOR_GAME else 1.0


def pappus_umbrella(tip, direction, glowing, solid=None, emissive=None):
    """蒲公英種子頂端的小傘：一圈細絲往外散開，取代原本的圓球。

    遊戲版太多面了，之後要換成插片或 shell 貼圖；這裡只是看造型。
    """
    tip, direction = Vector(tip), Vector(direction).normalized()
    side = direction.orthogonal().normalized()
    up = direction.cross(side)
    target = (emissive or glow) if glowing else (solid or body)
    strand_color = GLOW_YELLOW if glowing else rng.choice([PAPPUS_TIP, 'fff7e8', 'f6efe2'])
    for k in range(UMBRELLA_STRANDS):
        angle = k * 2 * pi / UMBRELLA_STRANDS + rng.uniform(-0.2, 0.2)
        spread = (side * cos(angle) + up * sin(angle)) * 0.9 + direction * rng.uniform(0.35, 0.7)
        end = tip + spread.normalized() * UMBRELLA_REACH * rng.uniform(0.8, 1.15)
        target.tube([(*tip, 0.0026 * STRAND_THICKNESS), (*end, 0.0011 * STRAND_THICKNESS)], strand_color, 3)

# 核心球加一圈冠毛。臉的正前方留一個窗，冠毛圍著臉像兜帽。
body.ellipsoid(CORE_CENTER, (CORE_RADIUS, CORE_RADIUS, CORE_RADIUS * 0.97), CORE_WHITE, 28, 16)
FACE_DIRECTION = Vector((1.0, 0.0, 0.08)).normalized()
for direction in fibonacci_directions(PAPPUS_COUNT):
    if direction.dot(FACE_DIRECTION) > 0.74 or direction.z < -0.72:
        continue
    root = CORE_CENTER + direction * (CORE_RADIUS * 0.92)
    tip = CORE_CENTER + direction * (CORE_RADIUS + PAPPUS_LENGTH * rng.uniform(0.8, 1.15))
    body.tube([(*root, 0.0022 * STRAND_THICKNESS), (*tip, 0.0014 * STRAND_THICKNESS)], PAPPUS_STALK, 3)
    pappus_umbrella(tip, direction, rng.random() < GLOWING_TIP_RATIO)

# 臉：一塊奶油色的臉盤，眼睛大、位置低、間距開。
body.ellipsoid(at_core(0.1, 0, 0.0), (0.075, 0.125, 0.115), FACE_CREAM, 22, 12)
for side in (-1, 1):
    body.ellipsoid(at_core(0.165, side * 0.055, 0.02), (0.02, 0.032, 0.043), EYE_DARK, 14, 9)
    glow.ellipsoid(at_core(0.18, side * 0.049, 0.038), (0.007, 0.011, 0.012), 'ffffff', 8, 5)
    glow.ellipsoid(at_core(0.183, side * 0.064, 0.006), (0.004, 0.006, 0.006), 'ffffff', 6, 4)
    body.ellipsoid(at_core(0.158, side * 0.098, -0.028), (0.012, 0.024, 0.013), CHEEK_PINK, 8, 5)
body.tube([(*at_core(0.172, -0.016, -0.03), 0.0035), (*at_core(0.177, 0, -0.037), 0.0035),
           (*at_core(0.172, 0.016, -0.03), 0.0035)], MOUTH, 5)

# 龍的特徵一：頭頂一對捲起的花萼當小角（綠色、往後捲，像花苞外面那圈萼片）。
for side in (-1, 1):
    body.tube([(*at_core(0.06, side * 0.07, 0.14), 0.017), (*at_core(0.07, side * 0.1, 0.22), 0.015),
               (*at_core(0.04, side * 0.12, 0.27), 0.012), (*at_core(-0.01, side * 0.13, 0.28), 0.009),
               (*at_core(-0.03, side * 0.13, 0.25), 0.006)], SEPAL_GREEN, 8)

# 龍的特徵二：兩片鋸齒葉當翅膀，從身體兩側往後上方張開。
WING_PIVOTS = {1: at_core(-0.09, 0.165, 0.015), -1: at_core(-0.09, -0.165, 0.015)}
for side, wing in ((1, wing_left), (-1, wing_right)):
    # 葉根從絨毛外緣長出來，整片葉子才露在輪廓外。
    wing.leaf(at_core(-0.08, side * 0.17, 0.05), (-0.6, side * 0.75, 0.5), (0.3, side * 0.1, 1.0), 0.24, 0.065, 3)
    wing.leaf(at_core(-0.1, side * 0.16, -0.02), (-0.75, side * 0.65, 0.05), (0.1, side * 0.1, 1.0), 0.17, 0.045, 2)

# 尾巴：花莖加上尖端的樣式。用 --tail <樣式> 切換，方便比較。
#   flower：一朵還沒變絨毛的小黃花，暗示牠會再開一次花（成長）
#   bud：閉合的花苞，最安靜、最小
#   puff：一小顆絨球，跟身體呼應
#   leaf：一片小鋸齒葉，跟翅膀呼應
TAIL_STYLE = sys.argv[sys.argv.index('--tail') + 1] if '--tail' in sys.argv else 'puff'  # 使用者選了絨球
TAIL_PATH = [(*at_core(-0.12, 0, -0.08), 0.022), (*at_core(-0.22, 0, -0.13), 0.018),
             (*at_core(-0.31, 0, -0.08), 0.015), (*at_core(-0.34, 0, 0.03), 0.013),
             (*at_core(-0.32, 0, 0.1), 0.012)]
tail.tube(TAIL_PATH, STEM_GREEN, 8)
TAIL_PIVOT = Vector(TAIL_PATH[0][:3])
TAIL_TIP = at_core(-0.32, 0, 0.125)


def sepal_cup(center, radius):
    for i in range(5):
        angle = i * 2 * pi / 5
        tail.ellipsoid(center + Vector((radius * cos(angle), radius * sin(angle), -0.016)),
                       (0.012, 0.012, 0.018), SEPAL_GREEN, 6, 4)


if TAIL_STYLE == 'flower':
    for i in range(12):
        angle = i * 2 * pi / 12
        petal = TAIL_TIP + Vector((0.032 * cos(angle), 0.032 * sin(angle), 0.004))
        tail.ellipsoid(petal, (0.02, 0.02, 0.008), PETAL_YELLOW, 6, 4)
    tail.ellipsoid(TAIL_TIP + Vector((0, 0, 0.008)), (0.02, 0.02, 0.012), FLOWER_HEART, 8, 5)
    sepal_cup(TAIL_TIP, 0.012)
elif TAIL_STYLE == 'bud':
    tail.ellipsoid(TAIL_TIP + Vector((0, 0, 0.012)), (0.02, 0.02, 0.032), PETAL_YELLOW, 10, 7)
    sepal_cup(TAIL_TIP + Vector((0, 0, 0.012)), 0.014)
elif TAIL_STYLE == 'puff':
    tail.ellipsoid(TAIL_TIP, (0.02, 0.02, 0.02), CORE_WHITE, 10, 6)
    for direction in fibonacci_directions(40):
        tip = TAIL_TIP + direction * 0.04
        tail.tube([(*TAIL_TIP, 0.002 * STRAND_THICKNESS), (*tip, 0.0013 * STRAND_THICKNESS)], PAPPUS_STALK, 3)
        pappus_umbrella(tip, direction, rng.random() < 0.5, tail, tail_glow)
elif TAIL_STYLE == 'leaf':
    tail.leaf(at_core(-0.32, 0, 0.095), (-0.2, 0, 1.0), (1, 0.4, 0.2), 0.12, 0.04, 2)
else:
    raise ValueError(f'unknown tail style: {TAIL_STYLE}')

# 腳是蒲公英種子（瘦果）的形狀：前尖後圓的小紡錘，有縱向的稜，不再是圓球。
for x, y, toe_angle in [(0.075, 0.07, 0.35), (0.075, -0.07, -0.35), (-0.07, 0.09, 0.6), (-0.07, -0.09, -0.6)]:
    forward = Vector((cos(toe_angle), sin(toe_angle), 0))
    heel = Vector((x, y, 0.026)) - forward * 0.03
    toe = Vector((x, y, 0.016)) + forward * 0.035
    body.tube([(*heel, 0.012), (*(heel + (toe - heel) * 0.3), 0.024), (*(heel + (toe - heel) * 0.65), 0.019),
               (*toe, 0.006)], SEED_BROWN, 10)
    for rib in (-1, 1):
        offset = forward.cross(Vector((0, 0, 1))) * rib * 0.012 + Vector((0, 0, 0.012))
        body.tube([(*(heel + offset * 0.6), 0.003), (*(heel + (toe - heel) * 0.35 + offset * 1.4), 0.004),
                   (*(toe + offset * 0.3), 0.002)], '8c5a38', 4)


def gouache_material(name, emission_strength=0.0):
    """色帶打光：亮面偏暖、暗面偏紫，接近 PlateauGouache 的分層感。"""
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    nodes.clear()
    output = nodes.new('ShaderNodeOutputMaterial')
    vertex_color = nodes.new('ShaderNodeVertexColor')
    vertex_color.layer_name = 'Col'
    emission = nodes.new('ShaderNodeEmission')
    if emission_strength:
        links.new(vertex_color.outputs['Color'], emission.inputs['Color'])
        emission.inputs['Strength'].default_value = emission_strength
    else:
        diffuse = nodes.new('ShaderNodeBsdfDiffuse')
        to_rgb = nodes.new('ShaderNodeShaderToRGB')
        ramp = nodes.new('ShaderNodeValToRGB')
        ramp.color_ramp.interpolation = 'EASE'
        stops = ramp.color_ramp.elements
        stops[0].position, stops[0].color = 0.0, (0.5, 0.45, 0.68, 1)
        stops[1].position, stops[1].color = 0.5, (1.06, 1.0, 0.92, 1)
        middle = stops.new(0.2)
        middle.color = (0.78, 0.72, 0.84, 1)
        multiply = nodes.new('ShaderNodeMix')
        multiply.data_type = 'RGBA'
        multiply.blend_type = 'MULTIPLY'
        multiply.inputs['Factor'].default_value = 1.0
        links.new(diffuse.outputs['BSDF'], to_rgb.inputs['Shader'])
        links.new(to_rgb.outputs['Color'], ramp.inputs['Fac'])
        links.new(vertex_color.outputs['Color'], multiply.inputs['A'])
        links.new(ramp.outputs['Color'], multiply.inputs['B'])
        links.new(multiply.outputs['Result'], emission.inputs['Color'])
    links.new(emission.outputs['Emission'], output.inputs['Surface'])
    return material


if EXPORT_FOR_GAME:
    # 匯出設定跟 spring_bearer 一樣：Unity 端用 PetProto/CozyToon 讀頂點色。
    unity_folder = Path(__file__).resolve().parents[3] / 'pet-prototype/Assets/Resources/Cozy'
    body.absorb(glow)
    tail.absorb(tail_glow)
    toon = bpy.data.materials.new('CozyToon')
    # 名字要跟 Unity 的 PetDandelionPupMotion 對得上。
    parts = [body.to_object('Body', toon), wing_left.to_object('WingL', toon, WING_PIVOTS[1]),
             wing_right.to_object('WingR', toon, WING_PIVOTS[-1]), tail.to_object('Tail', toon, TAIL_PIVOT)]
    bpy.ops.object.select_all(action='DESELECT')
    for part in parts:
        part.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.export_scene.fbx(filepath=str(unity_folder / 'CozyDandelionPup.fbx'), use_selection=True,
                             apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, use_triangles=True,
                             colors_type='SRGB', bake_anim=False, axis_forward='-Z', axis_up='Y')
    print('EXPORTED', sum(len(b.vertices) for b in (body, wing_left, wing_right, tail)), 'vertices')
    sys.exit(0)

fur_material = gouache_material('DandelionFur')
glow_material = gouache_material('DandelionGlow', 2.2)
for builder, name in ((body, 'Body'), (wing_left, 'WingL'), (wing_right, 'WingR'), (tail, 'Tail')):
    builder.to_object('DandelionPup_' + name, fur_material)
for builder, name in ((glow, 'Glow'), (tail_glow, 'TailGlow')):
    builder.to_object('DandelionPup_' + name, glow_material)

ground = MeshBuilder()
ground.ellipsoid((0, 0, -0.005), (0.6, 0.6, 0.005), 'd9b48a', 32, 2)
ground.to_object('Ground', gouache_material('GroundPaint'))

scene = bpy.context.scene
for engine in ('BLENDER_EEVEE_NEXT', 'BLENDER_EEVEE'):
    try:
        scene.render.engine = engine
        break
    except TypeError:
        continue
scene.render.resolution_x = 900
scene.render.resolution_y = 900
scene.view_settings.view_transform = 'Standard'
world = bpy.data.worlds.new('Plateau')
world.use_nodes = True
world.node_tree.nodes['Background'].inputs['Color'].default_value = (0.93, 0.85, 0.74, 1)
scene.world = world

sun_data = bpy.data.lights.new('Sun', 'SUN')
sun_data.energy = 3.0
sun = bpy.data.objects.new('Sun', sun_data)
sun.rotation_euler = (0.75, 0.35, 0.9)
scene.collection.objects.link(sun)

camera_data = bpy.data.cameras.new('Camera')
camera_data.lens = 70
camera = bpy.data.objects.new('Camera', camera_data)
scene.collection.objects.link(camera)
scene.camera = camera
LOOK_TARGET = Vector((-0.03, 0.0, 0.22))

# 三張：正面偏右、側面、遊戲鏡頭（從西南斜俯視 48°）。
VIEWS = {
    'front_three_quarter': Vector((1.35, -0.85, 0.55)),
    'side': Vector((0.05, -1.6, 0.4)),
    'game_camera': Vector((1.0, -1.0, 1.55)).normalized() * 1.9,
}
for view_name, eye in VIEWS.items():
    camera.location = LOOK_TARGET + eye
    camera.rotation_euler = (LOOK_TARGET - camera.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = str(output_folder / f'dandelion_pup_{TAIL_STYLE}_{view_name}.png')
    bpy.ops.render.render(write_still=True)
print('RENDERED', output_folder)
