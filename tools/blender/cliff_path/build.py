"""01 洞口大山、02 斷崖小徑的疊層砂岩（負責：Claude）。

Blender 5.2: blender --background --factory-startup --python build.py
anchors.json comes from the Unity menu PetProto/Export cliff path anchors: real edge points of the shelves,
so the rock fronts cover the smooth terrain shoulders while PetRedEarth.Height keeps owning collision and routes.
The rock() strata, palette and caps follow tools/blender/ochre_ford/build.py (GPT) so both areas read as one plateau.
Coordinates are Unity world metres (x, z, up); face() flips them the same way the ford does.
"""
from pathlib import Path
from math import sin, cos, pi, copysign, atan2, ceil
from random import Random
import json
import bpy
import numpy as np

here = Path(__file__).resolve().parent
out = here.parents[2] / "pet-prototype/Assets/Resources/Cozy"
anchors = json.loads((here / "anchors.json").read_text(encoding="utf-8"))
rng = Random(1217)
R = rng.uniform
bpy.ops.wm.read_factory_settings(use_empty=True)
vertices, faces, colours = [], [], []

TIER = 1.9          # Each ledge is about one character tall, like the ford's flaked shelves.
BURY = .35          # The bottom ledge starts below the foot so uneven ground never shows a gap.
FRONT_FOOT = .95    # Ledge fronts sit past the 0.58 m painted shoulder, hiding the smooth slope.
FRONT_TOP = .35     # Upper ledges step back so the face reads as weathered layers, not a wall.
CAP_DROP = .06      # Caps stay just under the rim so the walkable ground keeps its outline.
DEPTH = 1.15        # Half-depth into the shelf; deeper than the shoulder so the back never shows.


def pigment(code, gain=1):
    def linear(i):
        v = ((code >> i) & 255) / 255
        return min(1, gain * (v / 12.92 if v < .04045 else ((v + .055) / 1.055) ** 2.4))
    return tuple(linear(i) for i in (16, 8, 0)) + (1,)


def face(points, colour):
    start = len(vertices)
    vertices.extend((-x, -z, h) for x, z, h in points)
    faces.append(tuple(range(start, len(vertices))))
    colours.extend(colour if isinstance(colour, list) else [colour] * len(points))


def finish(name):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    attr = mesh.color_attributes.new(name="Col", type='BYTE_COLOR', domain='POINT')
    attr.data.foreach_set('color', np.array(colours, dtype=np.float32).ravel())
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.select_set(True)
    vertices.clear()
    faces.clear()
    colours.clear()


def rock(x, z, h, rx, rz, depth, angle=0, major=False):
    # Same construction as the ford: one fracture outline, strata rings and a sunlit cap.
    count = 17 if major else 8
    outline = []
    for i in range(count):
        a = (i + R(-.17, .17)) * 2 * pi / count
        def shape(v):
            return copysign(abs(v) ** .7, v) * R(.91, 1.07)
        u, v = rx * shape(cos(a)), rz * shape(sin(a))
        outline.append((u * cos(angle) - v * sin(angle), u * sin(angle) + v * cos(angle), R(-.08, .08)))
    strata = [(0, .94, 0x803e35), (.34, 1, 0xa54e39), (.43, .95, 0x743931), (.46, 1.01, 0xbf603e),
              (.71, .97, 0xb96345), (.76, .91, 0x984530), (.79, .97, 0xdb8250), (.92, .95, 0xe28a55), (1, .83, 0xe89661)]
    if not major:
        strata = [(0, 1, 0x984332), (.74, .97, 0xce7249), (1, .76, 0xd88455)]
    prev = None
    for t, scale, tint in strata:
        ring = [(x + dx * scale + rx * .08 * (t - 1), z + dz * scale,
                 h - depth * (1 - t) + k * depth * (0 if t == 1 else .45 if t > .7 else 1)) for dx, dz, k in outline]
        if prev:
            for i, a in enumerate(ring):
                face([prev[i - 1], prev[i], a, ring[i - 1]], pigment(tint, R(.84, 1.12)))
        prev = ring
    cap = rng.choice([0xe59865, 0xe89b63, 0xe3915b, 0xe89e6a]) if major else rng.choice([0xcf754a, 0xd78656, 0xeaa26c])
    for i, a in enumerate(ring):
        face([ring[i - 1], a, (x, z, h)], pigment(cap, R(.95, 1.04)))
    if major:
        for j in (1, 6, 12):
            a, b = ring[j - 1], ring[j]
            l = R(.1, .33)
            face([(a[0], a[1], h + .004), (a[0] * .86 + b[0] * .14, a[1] * .86 + b[1] * .14, h + .004),
                  (a[0] * (1 - l) + x * l, a[1] * (1 - l) + z * l, h + .004)], pigment(0xbc6946))


boulders = []      # Fallen blocks at the toe; built after the faces so they share one collider mesh.


def ledges(stations, front_foot=FRONT_FOOT, front_top=FRONT_TOP, depth=DEPTH, fallen=True):
    # Stack ledges at every edge sample; tiers split the drop so 5 m and 7.5 m faces both read as layers.
    # Bedding lines drift along the face so neighbours join into long ledges, while slow bulges, buttresses,
    # merged tiers and recessed notches keep it from reading as one block copied along a line (user, 2026-12-17).
    phase = R(0, 6.3)
    buttress = rng.randint(3, 7)
    for i, (x, z, nx, nz, top, foot) in enumerate(stations):
        drop = top - foot
        tiers = max(1, ceil(drop / TIER))
        angle = atan2(nx, -nz)        # rx runs along the edge, rz into the shelf.
        bulge = .32 * sin(i * .23 + phase) + .16 * sin(i * .71 + 2 * phase)
        wide = 1.0
        if i == buttress:
            # A buttress every few metres pushes out and spans more of the face.
            bulge += .35
            wide = 1.45
            buttress += rng.randint(4, 9)
        notch = rng.random() < .18     # Weathered-out bite in one upper ledge.
        merge = tiers > 2 and rng.random() < .3

        def bedding(k):
            return foot + drop * (k / tiers + .09 * sin(i * .55 + k * 2.1 + phase) + .05 * sin(i * 1.37 + k))
        k = 0
        while k < tiers:
            span = 2 if merge and k == 1 and tiers > 2 else 1
            low = foot - BURY if k == 0 else bedding(k) - .05
            high = top - CAP_DROP if k + span >= tiers else bedding(k + span)
            step = k / max(1, tiers - 1)
            front = front_foot + (front_top - front_foot) * step + bulge * (1 - .4 * step) + R(-.06, .06)
            if notch and k == tiers - 2:
                front -= .45
            cx, cz = x + nx * (front - depth), z + nz * (front - depth)
            rock(cx, cz, high, R(.85, 1.35) * wide, depth * R(.92, 1.08), high - low, angle + R(-.15, .15), True)
            k += span
        if fallen and rng.random() < .22:
            d = front_foot + bulge + R(.5, 1.3)
            s = R(-.4, .4)
            boulders.append((x + nx * d - nz * s, z + nz * d + nx * s, foot, R(.35, .6)))


def scree(stations):
    # Fallen chips at the toe soften the join with the lower shelf without blocking the path.
    for x, z, nx, nz, top, foot in stations:
        for i in range(3):
            d = FRONT_FOOT + R(.1, .85)
            s = R(-.45, .45)
            r = R(.06, .2) if i else R(.18, .32)
            px, pz = x + nx * d - nz * s, z + nz * d + nx * s
            rock(px, pz, foot + r * .55, r * 1.4, r, r + .12, R(-1, 1))


shelves = anchors["high_east"] + anchors["high_corner"] + anchors["high_south"]
middle = anchors["mid_east"] + anchors["mid_corner"] + anchors["mid_south"]
ledges(shelves)
finish("CliffHigh")
ledges(middle)
finish("CliffMiddle")
ledges(anchors["mountain"])
finish("MountainFace")
ledges(anchors["west"])
finish("WestRim")
# Ramp sides: low retaining ledges where the path is cut into the shelf or built up above it.
# Shallow and set back so no cap reaches the 1.7 m walking half-width.
for side in anchors["ramp_walls"]:
    ledges(side, front_foot=.45, front_top=.2, depth=.6, fallen=False)
finish("RampWalls")
for x, z, foot, r in boulders:
    # Tuck the loose block against the toe to leave room for the stacked trio.
    if -11.6 < x < -11 and -9 < z < -8.3:
        x -= .78
    rock(x, z, foot + r * .9, r * 1.3, r, r * 1.3, R(-1, 1), True)
chips = []
for x, z, s, ground, low in anchors["outcrops"]:
    start = len(vertices), len(faces), len(chips)
    # One weathered block, a few broken-off pieces leaning on one side, and fallen chips spreading downhill,
    # the way a kopje sits in the grass rather than a single placed rock.
    bury = ground - low + .25
    lean = R(0, 2 * pi)
    rock(x, z, ground + s * R(1.1, 1.5), s * R(1.05, 1.3), s * R(.8, 1.0), s * 1.5 + bury, lean, True)
    for k in range(rng.randint(2, 4)):
        a = lean + R(-1.1, 1.1) + (pi if k == 2 else 0)
        d = s * R(1.0, 1.6)
        r = s * R(.38, .62)
        rock(x + cos(a) * d, z + sin(a) * d, ground + r * R(.8, 1.3), r * 1.3, r, r * 1.6 + bury, a + R(-.4, .4), True)
    for k in range(rng.randint(7, 12)):
        a = R(0, 2 * pi)
        d = s * R(1.4, 2.6)
        chips.append((x + cos(a) * d, z + sin(a) * d, ground, R(.06, .2)))
    # The surveyed valley anchor is now an exploration route. Consume its random draws so all
    # other collision meshes retain exactly the same shapes and positions on regeneration.
    if abs(x+11.3)<.05 and abs(z+11)<.05:
        del vertices[start[0]:], colours[start[0]:], faces[start[1]:], chips[start[2]:]
finish("Boulders")
for x, z, ground, r in chips:
    rock(x, z, ground + r * .5, r * 1.4, r, r + .2, R(-1, 1))
scree(shelves + middle + anchors["mountain"] + anchors["west"])
# Small chips are grouped into the grass by Sunfall, away from the walking surface.
finish("Scree")

bpy.ops.export_scene.fbx(filepath=str(out / 'CliffPath.fbx'), use_selection=True, object_types={'MESH'},
                         apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                         bake_space_transform=True, mesh_smooth_type='FACE', colors_type='SRGB', add_leaf_bones=False)
