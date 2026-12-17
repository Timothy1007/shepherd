"""Build rooted, metre-scale clumps for the two banks of Ochre Ford."""
from pathlib import Path
from math import sin, cos, tau
from random import Random
import bpy
from mathutils import Vector

out = Path(__file__).resolve().parents[3] / 'pet-prototype/Assets/Resources/Cozy/DuskStar.fbx'
bpy.ops.wm.read_factory_settings(use_empty=True)
rng = Random(173)
uniform = rng.uniform
up = Vector((0, 0, 1))
points, faces, colors = [], [], []


def radial(angle):
    return Vector((cos(angle), sin(angle), 0))


def paint(code):
    def linear(value):
        v = value / 255
        return v / 12.92 if v < .04045 else ((v + .055) / 1.055) ** 2.4
    return tuple(linear((code >> shift) & 255) for shift in (16, 8, 0)) + (1,)


def patch(vertices, shades):
    faces.append(tuple(range(len(points), len(points)+len(vertices))))
    points.extend(vertices)
    colors.extend(map(paint, shades))


def blossom(center, radius, angle):
    # Tilt the whole corolla together so rays and stamens follow its cup.
    normal = (up + radial(angle)*uniform(.12, .7)).normalized()
    u = normal.cross(radial(angle)).normalized()
    v = normal.cross(u)
    tone = rng.choice(palette)
    for i in range(5):
        a = i*tau/5
        along = (u*cos(a)+v*sin(a))*radius
        across = normal.cross(along)
        def at(x, y, height):
            return center + along*x + across*y + normal*(height*radius)
        # Two rounded lobes per petal, with a pale notch and darker folded throat.
        ridge = at(.54, 0, .08)
        rim = [at(.54,-.38,.15), at(.87,-.31,.24), at(1,-.13,.29), at(.94,0,.26),
               at(1,.13,.29), at(.87,.31,.24), at(.54,.38,.15), center]
        shades = [tone, tone, 0xdbc1ff, 0xc1a0ff, 0xdbc1ff, tone, tone, 0x56319e]
        for j in range(len(rim)):
            patch([ridge, rim[j-1], rim[j]], [tone, shades[j-1], shades[j]])
        patch([at(.05,-.11,.06),at(.50,0,.10),at(.05,.11,.06)], [0xffc56d,0xfff2c4,0xffd072])
        patch([at(.14,-.103,.07),at(.14,.103,.07),at(0,0,.23)], [0xffaa24,0xffd342,0xfff7ab])


def sprig(angle, distance, height, bud):
    direction = radial(angle)
    root = direction*distance*.7 - up*.035
    head = direction*distance + up*height
    for j in range(3):
        offset = radial(angle+j*tau/3)*.006
        next_offset = radial(angle+(j+1)*tau/3)*.006
        patch([root+offset, root+next_offset, head+next_offset, head+offset],
              [0x4e4832,0x4e4832,0x9caa68,0x879756])
        base = root.lerp(head,.19+j*.16)
        axis = radial(angle+j*2.4)
        mid = base + axis*.072 + up*.054
        tip = base + axis*uniform(.10,.16) + up*.057
        side = up.cross(axis)*.029
        patch([base,mid-side,tip,mid], [0x424936,0x718054,0xb3af70,0x82915e])
        patch([base,mid,tip,mid+side], [0x414637,0x67754c,0x9d9e65,0x555f44])
    if bud:
        for j in range(5):
            left = head+radial(j*tau/5)*.027+up*.035
            right = head+radial((j+1)*tau/5)*.027+up*.035
            patch([head,right,left], [0x53604a,0x8560d4,0xa779e4])
            patch([left,right,head+up*.067], [0x8560d4,0xa779e4,0xdabaff])
    else:
        blossom(head, uniform(.068,.095), angle)


def grass(base, count):
    # Muted straw and dusty sage stay below the lowest open flowers.
    for i in range(count):
        axis = radial(i*2.4+uniform(-.4,.4))
        side = up.cross(axis)*uniform(.007,.014)
        foot = base + axis*uniform(0,.046) - up*.032
        height = uniform(.074,.124)
        middle = foot + axis*.032 + up*height*.81
        tip = foot + axis*uniform(.064,.122) + up*(height+.024)
        mid, end = rng.choice([(0x968362,0xe4c38b), (0xb09562,0xf0cc88), (0x777765,0xb4af86)])
        patch([foot,middle-side,tip,middle+side], [0x694a36,mid,end,mid])


def finish(name):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(points, [], faces)
    attr = mesh.color_attributes.new(name='Col', type='BYTE_COLOR', domain='POINT')
    for vertex, color in zip(attr.data, colors):
        vertex.color = color
    mesh.update()
    bpy.context.collection.objects.link(bpy.data.objects.new(name, mesh))
    points.clear()
    faces.clear()
    colors.clear()


for shade, palette in enumerate([(0x6856dc,0x7767eb), (0x9166e8,0x9c74ec), (0xb698ee,0xbea2f8),
                                 (0x5443b8,0x6051ce), (0xc185df,0xcf96e7)]):
    for name, count in [('Core', 9), ('Edge', 6), ('Single', 2)]:
        for i in range(count):
            d = .21*(i/count)**.5
            bud = i == 1 if count == 2 else i % 5 == 4
            sprig(i*2.4+uniform(-.21,.21), d, uniform(.208,.272)-d*.34, bud)
        for i in range(3):
            grass(radial(i*2.2+shade)*uniform(.11,.21), 5)
        finish(f'{name}{shade}')

# Keep loose gravel on a static root so it never tilts with the flowers.
for i in range(3):
    grass(radial(i*2.4)*uniform(.05,.16), 8)
    center = radial(i*2.4+1)*uniform(.08,.18)
    size = uniform(.028,.061)
    ring = [center+radial(j*tau/6)*size*uniform(.72,1.18)-up*.024 for j in range(6)]
    for j in range(6):
        patch([ring[j-1],ring[j],center+up*(size*.63)], [0xa95d3a,0xc07852,0xf1ad73])
finish('Straw')

bpy.ops.export_scene.fbx(filepath=str(out), object_types={'MESH'}, apply_unit_scale=True,
                         apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                         bake_space_transform=True, mesh_smooth_type='FACE', colors_type='SRGB')
