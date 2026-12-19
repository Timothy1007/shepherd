"""赤土高原的寶箱（負責：Claude，使用者 2026-12-18 指定 Claude 做）。

Blender 5.2: blender --background --factory-startup --python build.py
Each chest is exported as its own FBX with two meshes, "Body" and "Lid". The lid's origin sits on the back hinge,
so Unity can swing it open; PetChest also finds the hinge from bounds, so the pivot is a convenience, not a contract.

Elements borrowed from common game chests: a readable silhouette (domed or barrel lid), a bright focal latch on
the front, bands/brackets that frame the planks, and a clear tier by material (plain wood →
glowing stone (brass and beadwork chests were cut on 2026-12-18)). Colours are sRGB hex, converted to linear for Blender (AGENTS.md §5).
Coordinates: Blender X right, -Y front (becomes Unity +Z), Z up; the chest stands on z = 0, centred on x = y = 0.
"""
from pathlib import Path
from math import sin, cos, pi
from random import Random
import bpy
import bmesh
import numpy as np
from mathutils import Matrix

here = Path(__file__).resolve().parent
out = here.parents[2] / "pet-prototype/Assets/Resources/Cozy"
rng = Random(1218)
BEVEL = .012         # Small chamfers catch a highlight with flat shading, so edges read soft and hand-made.


def lin(code, gain=1.0):
    def channel(i):
        v = ((code >> i) & 255) / 255
        return min(1.0, gain * (v / 12.92 if v < .04045 else ((v + .055) / 1.055) ** 2.4))
    return (channel(16), channel(8), channel(0), 1.0)


def jitter(code, amount=.08):
    return lin(code, 1 + rng.uniform(-amount, amount))


class Part:
    def __init__(self):
        self.v, self.f, self.c = [], [], []

    def add(self, verts, faces, colour):
        o = len(self.v)
        self.v += [tuple(p) for p in verts]
        self.f += [tuple(i + o for i in face) for face in faces]
        self.c += [colour] * len(verts)

    def box(self, centre, size, colour, taper=0.0, yaw=0.0, roll=0.0):
        """taper shrinks (or with a negative value widens) the top face; roll turns it in the front (XZ) plane."""
        cx, cy, cz = centre
        sx, sy, sz = size[0] / 2, size[1] / 2, size[2] / 2
        verts = []
        for k, z in enumerate((-sz, sz)):
            t = 1 - taper * k
            for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                x, y = a * sx * t, b * sy * t
                x, y = x * cos(yaw) - y * sin(yaw), x * sin(yaw) + y * cos(yaw)
                x, zz = x * cos(roll) - z * sin(roll), x * sin(roll) + z * cos(roll)
                verts.append((cx + x, cy + y, cz + zz))
        self.add(verts, [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], colour)

    def cylinder(self, centre, radius, length, colour, axis='Z', segments=14, radius2=None):
        r2 = radius if radius2 is None else radius2
        ring = []
        for end, r in ((-length / 2, radius), (length / 2, r2)):
            for i in range(segments):
                a = 2 * pi * i / segments
                ring.append(self._axis((cos(a) * r, sin(a) * r, end), axis, centre))
        n = segments
        faces = [tuple(range(n - 1, -1, -1)), tuple(range(n, 2 * n))]
        faces += [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
        self.add(ring, faces, colour)

    def sphere(self, centre, radius, colour, segments=8, rings=5, squash=1.0):
        cx, cy, cz = centre
        verts = [(cx, cy, cz - radius * squash)]
        for j in range(1, rings):
            p = pi * j / rings - pi / 2
            for i in range(segments):
                a = 2 * pi * i / segments
                verts.append((cx + cos(a) * cos(p) * radius, cy + sin(a) * cos(p) * radius, cz + sin(p) * radius * squash))
        verts.append((cx, cy, cz + radius * squash))
        top = len(verts) - 1
        faces = [(0, 1 + (i + 1) % segments, 1 + i) for i in range(segments)]
        for j in range(rings - 2):
            a0, a1 = 1 + j * segments, 1 + (j + 1) * segments
            faces += [(a0 + i, a0 + (i + 1) % segments, a1 + (i + 1) % segments, a1 + i) for i in range(segments)]
        last = 1 + (rings - 2) * segments
        faces += [(last + i, last + (i + 1) % segments, top) for i in range(segments)]
        self.add(verts, faces, colour)

    def torus(self, centre, major, minor, colour, axis='X', segments=14, tube=6):
        verts = []
        for i in range(segments):
            a = 2 * pi * i / segments
            for j in range(tube):
                b = 2 * pi * j / tube
                r = major + cos(b) * minor
                verts.append(self._axis((cos(a) * r, sin(a) * r, sin(b) * minor), axis, centre))
        faces = []
        for i in range(segments):
            for j in range(tube):
                i2, j2 = (i + 1) % segments, (j + 1) % tube
                faces.append((i * tube + j, i2 * tube + j, i2 * tube + j2, i * tube + j2))
        self.add(verts, faces, colour)

    def arch(self, x0, x1, half_depth, rise, colour, y=0.0, z=0.0, thickness=None, segments=12):
        """Half-elliptic barrel along X. With thickness it is a band (shell) instead of a solid lid."""
        def profile(radius_y, radius_z):
            return [(y + cos(pi * i / segments) * radius_y, z + sin(pi * i / segments) * radius_z) for i in range(segments + 1)]
        if thickness is None:
            pts = profile(half_depth, rise)
            n = len(pts)
            verts = [(x, py, pz) for x in (x0, x1) for py, pz in pts]
            faces = [tuple(range(n - 1, -1, -1)), tuple(range(n, 2 * n)), (0, n, 2 * n - 1, n - 1)]
            faces += [(i, i + 1, n + i + 1, n + i) for i in range(n - 1)]
        else:
            outer = profile(half_depth + thickness, rise + thickness)
            inner = profile(half_depth, rise)
            n = len(outer)
            verts = []
            for x in (x0, x1):
                verts += [(x, py, pz) for py, pz in outer] + [(x, py, pz) for py, pz in inner]
            o0, i0, o1, i1 = 0, n, 2 * n, 3 * n
            faces = []
            for k in range(n - 1):
                faces.append((o0 + k, o0 + k + 1, o1 + k + 1, o1 + k))      # outer skin
                faces.append((i1 + k, i1 + k + 1, i0 + k + 1, i0 + k))      # inner skin
                faces.append((o0 + k + 1, o0 + k, i0 + k, i0 + k + 1))      # side at x0
                faces.append((o1 + k, o1 + k + 1, i1 + k + 1, i1 + k))      # side at x1
            faces.append((o0, o1, i1, i0))
            faces.append((o0 + n - 1, i0 + n - 1, i1 + n - 1, o1 + n - 1))
        self.add(verts, faces, colour)

    @staticmethod
    def _axis(p, axis, centre):
        x, y, z = p
        if axis == 'X':
            x, y, z = z, y, x
        elif axis == 'Y':
            x, y, z = x, z, y
        return (centre[0] + x, centre[1] + y, centre[2] + z)


def finish(name, part, origin=(0, 0, 0), bevel=BEVEL):
    mesh = bpy.data.meshes.new(name)
    ox, oy, oz = origin
    mesh.from_pydata([(x - ox, y - oy, z - oz) for x, y, z in part.v], [], part.f)
    attr = mesh.color_attributes.new(name="Col", type='BYTE_COLOR', domain='POINT')
    attr.data.foreach_set('color', np.array(part.c, dtype=np.float32).ravel())
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)   # every piece is closed, so outward is well defined
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = origin
    bpy.context.collection.objects.link(obj)
    if bevel > 0:
        mod = obj.modifiers.new("Soft", 'BEVEL')
        mod.width = bevel
        mod.segments = 1
        mod.limit_method = 'ANGLE'
        baked = bpy.data.meshes.new_from_object(obj.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        obj.modifiers.clear()
        obj.data = baked
        bpy.data.meshes.remove(mesh)
        obj.data.name = name
    return obj


def export(file_name, objects):
    for o in bpy.context.scene.objects:
        o.select_set(o in objects)
    bpy.ops.export_scene.fbx(filepath=str(out / f'{file_name}.fbx'), use_selection=True, object_types={'MESH'},
                             apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, mesh_smooth_type='FACE', colors_type='SRGB', add_leaf_bones=False)
    for o in objects:
        mesh = o.data
        bpy.data.objects.remove(o)
        bpy.data.meshes.remove(mesh)


def contents(body, W, D, top, rim, pile):
    """Opened chests show a dark inside under a rim and a small heap of loot; the closed lid hides all of it."""
    body.box((0, 0, top + .004), (W - .02, D - .02, .008), lin(rim))
    body.box((0, 0, top + .009), (W - .12, D - .12, .006), lin(0x1c120c))
    for x, y, r, code, squash in pile:
        body.sphere((x, y, top + .012 + r * squash * .5), r, lin(code), 8, 5, squash)


def coins(rng_seed, W, D, count, codes):
    r = Random(rng_seed)
    pile = []
    for _ in range(count):
        x, y = r.uniform(-W * .32, W * .32), r.uniform(-D * .28, D * .28)
        heap = 1 - (abs(x) / (W * .35)) ** 2
        pile.append((x, y, r.uniform(.03, .045), r.choice(codes), .35 + .25 * heap))
    return pile


# ───────── 1. 金合歡木箱（最普通的那種：木板、鐵條、鐵角、正面一個鐵扣）─────────
def acacia():
    W, D, H = .9, .6, .42
    wood, wood2, inner, iron, iron_hi = 0x9a6236, 0x80502b, 0x3a2114, 0x3d3b42, 0x6a6870
    body, lid = Part(), Part()
    body.box((0, 0, H / 2), (W - .05, D - .05, H - .02), lin(inner))
    plank = (H - .02) / 3
    for k in range(3):
        z = .01 + plank * (k + .5)
        for y in (-(D / 2 - .022), D / 2 - .022):
            body.box((0, y, z), (W - .02, .044, plank - .014), jitter(wood if k % 2 == 0 else wood2))
        for x in (-(W / 2 - .022), W / 2 - .022):
            body.box((x, 0, z), (.044, D - .06, plank - .014), jitter(wood2 if k % 2 == 0 else wood))
    for x in (-W * .3, W * .3):                                  # two iron straps wrap the front and back
        for y in (-(D / 2 + .004), D / 2 + .004):
            body.box((x, y, H / 2), (.075, .014, H), lin(iron))
            for z in (.08, H / 2, H - .08):
                body.sphere((x, y + (-.009 if y < 0 else .009), z), .016, lin(iron_hi), 6, 4)
    for sx in (-1, 1):                                           # corner brackets, top and bottom
        for z in (.05, H - .05):
            body.box((sx * (W / 2 - .045), -(D / 2 + .006), z), (.09, .016, .1), lin(iron))
            body.box((sx * (W / 2 + .006), -(D / 2 - .045), z), (.016, .09, .1), lin(iron))
    body.box((0, -(D / 2 + .012), H - .07), (.15, .022, .15), lin(iron))          # lock plate (focal point)
    body.box((0, -(D / 2 + .024), H - .08), (.026, .006, .05), lin(0x141012))      # keyhole
    body.box((0, 0, .02), (W + .03, D + .03, .04), lin(0x5c3620))                   # skid under the planks
    # lid: low dome, iron bands following it, a front lip and the hasp that drops onto the lock plate
    contents(body, W, D, H, 0x5c3620, coins(1, W, D, 16, [0xf2c14e, 0xe0a83a, 0xf7d97a]) + [(.18, .05, .07, 0xc9d6e6, .7)])
    lid.arch(-W / 2 - .01, W / 2 + .01, D / 2 + .01, .17, jitter(wood), z=H)
    for k, x in enumerate((-.3, -.1, .1, .3)):
        lid.arch(x * W - .085, x * W + .085, D / 2 + .012, .172, jitter(wood2 if k % 2 else wood, .05), z=H, thickness=.004)
    for x in (-W * .3, W * .3):
        lid.arch(x - .04, x + .04, D / 2 + .012, .17, lin(iron), z=H, thickness=.016)
    lid.box((0, -(D / 2 + .006), H + .015), (W + .02, .02, .03), lin(iron))
    lid.box((0, -(D / 2 + .022), H - .01), (.07, .018, .09), lin(iron_hi))
    lid.box((0, -(D / 2 + .03), H - .05), (.03, .012, .03), lin(0x8f8d96))
    export("ChestAcacia", [finish("Body", body), finish("Lid", lid, (0, D / 2, H))])


# ───────── 2. 燼石匣（紅砂岩雕的匣子，縫裡透出火光：比較稀有、跟傳火有關）─────────
def ember():
    W, D, H, BASE = .82, .56, .36, .08
    sand, light, dark, glow, glow2 = 0xc8774e, 0xe7a473, 0x8f4632, 0xffc24a, 0xff8a2a
    body, lid = Part(), Part()
    body.box((0, 0, BASE / 2), (W + .14, D + .14, BASE), jitter(dark, .04), taper=-.0)
    body.box((0, 0, BASE + .02), (W + .06, D + .06, .04), lin(sand))
    body.box((0, 0, BASE + H / 2), (W, D, H), jitter(sand, .04))
    for sx in (-1, 1):                                            # corner pillars with cap stones
        for sy in (-1, 1):
            body.box((sx * W / 2, sy * D / 2, BASE + H / 2), (.1, .1, H + .02), jitter(light, .04))
            body.box((sx * W / 2, sy * D / 2, BASE + H + .02), (.13, .13, .04), lin(light))
    body.box((0, 0, BASE + H * .78), (W + .012, D + .012, .045), lin(dark))           # carved band
    for z in (BASE + H * .3,):                                    # glowing seam where the fire shows through
        body.box((0, -(D / 2 + .004), z), (W - .14, .01, .014), lin(glow))
        body.box((0, D / 2 + .004, z), (W - .14, .01, .014), lin(glow))
        for sx in (-1, 1):
            body.box((sx * (W / 2 + .004), 0, z), (.01, D - .14, .014), lin(glow))
    cz = BASE + H * .52                                           # sun emblem: the clay trio's fire
    body.cylinder((0, -(D / 2 + .012), cz), .1, .024, lin(light), 'Y', 18)
    body.cylinder((0, -(D / 2 + .026), cz), .045, .01, lin(glow), 'Y', 14)
    for k in range(8):
        a = 2 * pi * k / 8
        body.box((cos(a) * .072, -(D / 2 + .026), cz + sin(a) * .072), (.04, .008, .012), lin(glow2), roll=-a)
    top = BASE + H
    contents(body, W, D, top, dark, coins(4, W, D, 14, [glow, glow2, 0xffe08a]) + [(0, 0, .08, 0xfff1b0, .9)])
    lid.box((0, 0, top + .035), (W + .06, D + .06, .07), jitter(light, .04))
    lid.box((0, 0, top + .004), (W + .02, D + .02, .012), lin(glow))                  # light leaks under the lid
    lid.box((0, 0, top + .1), (W - .1, D - .12, .06), lin(sand), taper=.12)
    lid.box((0, 0, top + .15), (W * .45, D * .4, .05), lin(light), taper=.25)
    lid.sphere((0, 0, top + .2), .05, lin(glow2), 4, 3, 1.5)                        # ember gem on top
    export("ChestEmber", [finish("Body", body), finish("Lid", lid, (0, D / 2, top))])


bpy.ops.wm.read_factory_settings(use_empty=True)
acacia()
ember()
print("chests exported to", out)
