"""02 斷崖小徑的小副本：流火之民的火種倉（負責：Claude，使用者 2026-12-18 指定做成不規則的洞穴）。

Blender 5.2: blender --background --factory-startup --python build.py
Exports Resources/Cozy/FireCellar.fbx with these meshes:
  Walls     irregular sandstone walls with strata, tops and outer faces (MeshCollider in Unity)
  Floor     sandy floor (visual; Unity keeps a flat box collider at y = 0)
  Props     hearth stones, ember pot, jars, mats, bead rack, firewood, paintings, roots, door brackets
  Ledge     the stepped rock shelf the ember chest sits on (MeshCollider)
  Door      stone door slab in the east wall (slides north into the rock)
  Bolt      wooden bar across the door (slides north when pulled)
  Rocks     the boulders that wall off the pressure-plate nook in the south-west corner (MeshCollider)
  Plate     the pressure plate in that nook (sinks when a ball stands on it)
  Flap      the stone flap at the fuse junction, modelled closing the door branch (Unity swings it about JUNCTION)
  Stick     the wooden prop holding up the counterweight (burns away when the fuse reaches it)
  Weight    the counterweight stone; when it drops, its rope drags the door bolt south
  SandJar   the jar of sand the balls carry onto a plate (one small ball alone is too light)
  HeavyPlate  part 2: needs the weight of three small balls (big ball, two balls, or the jar and a ball)
  LiftPlank the plank carrying the middle of the part 2 fuse; hangs raised until the heavy plate is pressed
  ChestCover  slatted crate over the chest; drops when the last fuse burns its rope

Coordinates are Unity local metres (x east, y up, z north) around PetRedEarth.CreviceOrigin; B() flips them for Blender
the same way tools/blender/cliff_path does. The fixed SW diorama camera only sees faces that point west or south, so the
door, bolt, paintings and chest shelf sit on the north and east walls, and the south and west walls stay low (cutaway).
Positions marked "PetRedEarth.Crevice" must match the constants there.
"""
from pathlib import Path
from math import sin, cos, pi, atan2, hypot
from random import Random
import bpy
import bmesh
import numpy as np

here = Path(__file__).resolve().parent
out = here.parents[2] / "pet-prototype/Assets/Resources/Cozy"
rng = Random(1219)
R = rng.uniform

# ── positions shared with PetRedEarth.Crevice ──
HEARTH = (0.0, -0.4)
EMBER_POT = (-1.7, 4.9)
LEDGE = (3.8, 4.9)
LEDGE_TOP = 1.5               # ChestLedge: one or two balls cannot reach, three stacked can
DOOR_Z = (-3.0, -1.0)         # door gap in the east wall
DOOR_X = 5.72
# ── part 1 puzzle (PetGame.CellarPuzzle): fuse from the oil cup, junction flap, plate, counterweight on a prop ──
OIL_CUP = (-3.2, 3.7)
JUNCTION = (-1.6, -1.8)
DOOR_FIRST = (-0.9, -3.0)     # first leg of the door branch (the flap is modelled closing it)
WATER_JAR = (-3.3, -2.25)     # the default branch ends in water: the flame dies there
SAND_JAR = (2.0, 5.2)
# ── part 2 (three balls): high oil cup on the east wall, lift plank, heavy plate, post lamps, chest cover ──
HIGH_CUP = (5.05, 2.4)
HIGH_CUP_Y = 1.1
HEAVY_PLATE = (2.9, -0.6)
LIFT = ((3.4, 1.65), (2.2, 1.15))
LAMPS = [(-0.35, 2.4), (1.45, 4.15)]
LAMP_Y = 0.9
COVER_PEG = (2.7, 3.75)
PLATE = (-3.45, -4.45)
WEIGHT = (4.75, -4.3)
WEIGHT_Y = 1.55               # resting on the stick; drops to about .3
PULLEY_LOW = (5.25, 1.05, -4.6)
PULLEY_HIGH = (5.25, 2.9, -4.6)
CHANNEL = []                  # the dry channel was cut (user 2026-12-19: no point to it)

# CCW outline (seen from above), starting just north of the door and ending just south of it.
OUTLINE = [
    (5.6, -0.95), (5.3, 0.6), (5.55, 2.0), (4.95, 3.9), (3.95, 5.05), (3.0, 5.65), (1.9, 6.4), (0.9, 6.3),
    (1.1, 7.6), (0.7, 8.6), (0.95, 9.7), (0.2, 10.25), (-0.6, 9.8), (-1.0, 9.0), (-0.7, 8.0), (-0.9, 7.0),
    (-0.6, 6.1), (-1.6, 6.5), (-2.8, 6.25), (-4.0, 5.5), (-5.2, 4.3), (-5.5, 2.8), (-5.9, 1.6), (-5.1, 0.0),
    (-5.3, -1.6), (-5.8, -3.0), (-5.4, -4.6), (-4.4, -5.9), (-3.0, -6.6), (-1.6, -6.85), (0.0, -7.0),
    (1.6, -6.9), (3.2, -6.5), (4.6, -5.9), (5.45, -4.6), (5.75, -3.05),
]


def lin(code, gain=1.0):
    def channel(i):
        v = ((code >> i) & 255) / 255
        return min(1.0, gain * (v / 12.92 if v < .04045 else ((v + .055) / 1.055) ** 2.4))
    return (channel(16), channel(8), channel(0), 1.0)


def tone(code, amount=.1):
    return lin(code, 1 + R(-amount, amount))


def B(p):
    return (-p[0], -p[2], p[1])


class Part:
    def __init__(self):
        self.v, self.c, self.f = [], [], []

    def vert(self, p, colour):
        self.v.append(B(p))
        self.c.append(colour)
        return len(self.v) - 1

    def face(self, idx, want):
        """Adds a face and flips it if it does not point along want (a Unity-space direction)."""
        pts = [self.v[i] for i in idx]
        n = [0.0, 0.0, 0.0]
        for a, b in zip(pts, pts[1:] + pts[:1]):
            n[0] += (a[1] - b[1]) * (a[2] + b[2])
            n[1] += (a[2] - b[2]) * (a[0] + b[0])
            n[2] += (a[0] - b[0]) * (a[1] + b[1])
        w = B(want)
        if n[0] * w[0] + n[1] * w[1] + n[2] * w[2] < 0:
            idx = list(reversed(idx))
        self.f.append(tuple(idx))

    def solid(self, rings, colour, centre):
        """rings: list of equal-length point loops from bottom to top; caps both ends; faces point away from centre."""
        cols = colour if isinstance(colour, list) else [colour] * len(rings)
        ids = [[self.vert(p, cols[k]) for p in ring] for k, ring in enumerate(rings)]
        n = len(rings[0])
        for k in range(len(rings) - 1):
            for i in range(n):
                j = (i + 1) % n
                quad = [ids[k][i], ids[k][j], ids[k + 1][j], ids[k + 1][i]]
                mid = [sum(self.v[q][a] for q in quad) / 4 for a in range(3)]
                want = (-mid[0] - centre[0], mid[2] - centre[1], -mid[1] - centre[2])
                self.face(quad, want)
        self.face(ids[0], (0, -1, 0))
        self.face(ids[-1], (0, 1, 0))

    def box(self, centre, size, colour, yaw=0.0, pitch=0.0):
        cx, cy, cz = centre
        sx, sy, sz = size[0] / 2, size[1] / 2, size[2] / 2
        def put(x, y, z):
            y, z = y * cos(pitch) - z * sin(pitch), y * sin(pitch) + z * cos(pitch)
            return (cx + x * cos(yaw) + z * sin(yaw), cy + y, cz - x * sin(yaw) + z * cos(yaw))
        rings = [[put(a * sx, -sy, b * sz) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))],
                 [put(a * sx, sy, b * sz) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]]
        self.solid(rings, colour, centre)

    def rock(self, centre, radii, colour, segments=7, rings=4, rough=.18, flat_bottom=True):
        cx, cy, cz = centre
        rx, ry, rz = radii
        loops = []
        cols = []
        phase = R(0, 6.3)
        for k in range(rings + 1):
            t = k / rings
            lat = -pi / 2 * (.35 if flat_bottom else 1) + t * (pi / 2) * (1.35 if flat_bottom else 2)
            r = cos(lat)
            if k == rings:
                r = max(.18, r)
            loop = []
            for i in range(segments):
                a = 2 * pi * i / segments + phase
                j = 1 + R(-rough, rough)
                loop.append((cx + cos(a) * r * rx * j, cy + sin(lat) * ry * (1 + R(-rough, rough) * .5), cz + sin(a) * r * rz * j))
            loops.append(loop)
            cols.append(tone(colour, .08) if isinstance(colour, int) else colour)
        self.solid(loops, cols, centre)

    def lathe(self, centre, profile, colour, segments=10):
        """profile: (radius, height) pairs from the bottom up; colour may be a per-ring list of hex codes."""
        cx, cy, cz = centre
        loops = [[(cx + cos(2 * pi * i / segments) * r, cy + h, cz + sin(2 * pi * i / segments) * r)
                  for i in range(segments)] for r, h in profile]
        cols = [lin(c) for c in colour] if isinstance(colour, list) else [lin(colour)] * len(profile)
        self.solid(loops, cols, (cx, cy + profile[len(profile) // 2][1], cz))

    def flat(self, pts, y, colour, want=(0, 1, 0)):
        ids = [self.vert((x, y, z), colour) for x, z in pts]
        self.face(ids, want)

    def tube(self, path, radius0, radius1, colour, sides=4):
        loops = []
        for k, p in enumerate(path):
            t = k / (len(path) - 1)
            r = radius0 + (radius1 - radius0) * t
            loops.append([(p[0] + cos(2 * pi * i / sides) * r, p[1], p[2] + sin(2 * pi * i / sides) * r) for i in range(sides)])
        ids = [[self.vert(p, colour) for p in loop] for loop in loops]
        for k in range(len(loops) - 1):
            for i in range(sides):
                j = (i + 1) % sides
                quad = [ids[k][i], ids[k][j], ids[k + 1][j], ids[k + 1][i]]
                c = path[k]
                mid = loops[k][i]
                self.face(quad, (mid[0] - c[0], 0, mid[2] - c[2]))


def finish(name, part):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(part.v, [], part.f)
    attr = mesh.color_attributes.new(name="Col", type='BYTE_COLOR', domain='POINT')
    attr.data.foreach_set('color', np.array(part.c, dtype=np.float32).ravel())
    mesh.validate()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def inside(x, z, poly):
    hit = False
    for (x1, z1), (x2, z2) in zip(poly, poly[1:] + poly[:1]):
        if (z1 > z) != (z2 > z) and x < x1 + (z - z1) / (z2 - z1) * (x2 - x1):
            hit = not hit
    return hit


def channel_dist(x, z):
    best = 9e9
    for (x1, z1), (x2, z2) in zip(CHANNEL, CHANNEL[1:]):
        dx, dz = x2 - x1, z2 - z1
        t = max(0, min(1, ((x - x1) * dx + (z - z1) * dz) / (dx * dx + dz * dz)))
        best = min(best, hypot(x - x1 - dx * t, z - z1 - dz * t))
    return best


# ───────── walls ─────────
STRATA = [0xa8553a, 0xc9734a, 0xdd9462, 0xb5603e, 0xe2a670, 0x9c4c34]
TOP_ROCK = 0x5e2f22


def wall_height(x, z):
    """Tall along the east wall and the north wall east of the tunnel (inner faces the SW camera sees);
    low everywhere else, including the whole north-west corner, which would otherwise stand between camera and tunnel."""
    def smooth(t):
        t = max(0.0, min(1.0, t))
        return t * t * (3 - 2 * t)
    east = smooth((x - 2.5) / 2.5)
    north = smooth((z - 3.5) / 2.5) * smooth((x + 0.2) / 1.2)
    return .75 + 3.0 * max(east, north)


def densify(points):
    dense = []
    for a, b in zip(points, points[1:]):
        length = hypot(b[0] - a[0], b[1] - a[1])
        steps = max(1, int(length / .5))
        nx, nz = (b[1] - a[1]) / length, -(b[0] - a[0]) / length
        for s in range(steps):
            t = s / steps
            j = 0 if s == 0 else R(-.1, .1)
            dense.append((a[0] + (b[0] - a[0]) * t + nx * j, a[1] + (b[1] - a[1]) * t + nz * j))
    dense.append(points[-1])
    return dense


walls = Part()
tops = []                           # (inner top point, outward normal) for roots
line = densify(OUTLINE)
heights = [wall_height(x, z) + R(-.2, .2) for x, z in line]
heights = [heights[0]] + [(heights[i - 1] + 2 * heights[i] + heights[i + 1]) / 4 for i in range(1, len(heights) - 1)] + [heights[-1]]
normals = []
for i in range(len(line)):
    a = line[max(0, i - 1)]
    b = line[min(len(line) - 1, i + 1)]
    dx, dz = b[0] - a[0], b[1] - a[1]
    length = hypot(dx, dz)
    normals.append((dz / length, -dx / length))           # CCW outline: the room is on the left, outward on the right
FRACTIONS = [0, .17, .36, .55, .76, 1.0]
recess = [[(.13 * sin(i * 1.3 + k * 2.1) + R(-.05, .05)) * (0 if k == 0 else 1) for i in range(len(line))] for k in range(len(FRACTIONS))]
for k in range(len(FRACTIONS) - 1):
    colour = STRATA[k % len(STRATA)]
    for i in range(len(line) - 1):
        quad = []
        for kk, ii in ((k, i), (k, i + 1), (k + 1, i + 1), (k + 1, i)):
            x, z = line[ii]
            nx, nz = normals[ii]
            h = -.05 if kk == 0 else FRACTIONS[kk] * heights[ii]
            quad.append(walls.vert((x + nx * recess[kk][ii], h, z + nz * recess[kk][ii]), tone(colour, .06)))
        nx, nz = normals[i]
        walls.face(quad, (-nx, 0, -nz))
for i in range(len(line) - 1):                            # tops and outer faces
    ring = []
    for ii in (i, i + 1):
        x, z = line[ii]
        nx, nz = normals[ii]
        thick = 1.3 + .3 * sin(ii * .7)
        ring.append(((x + nx * recess[-1][ii], heights[ii], z + nz * recess[-1][ii]),
                     (x + nx * thick, heights[ii] + R(-.08, .12), z + nz * thick)))
    (a0, a1), (b0, b1) = ring
    walls.face([walls.vert(a0, tone(TOP_ROCK)), walls.vert(b0, tone(TOP_ROCK)), walls.vert(b1, tone(TOP_ROCK)), walls.vert(a1, tone(TOP_ROCK))], (0, 1, 0))
    nx, nz = normals[i]
    walls.face([walls.vert(a1, lin(0x7a3a28)), walls.vert(b1, lin(0x7a3a28)),
                walls.vert((b1[0], -.3, b1[2]), lin(0x4a2418)), walls.vert((a1[0], -.3, a1[2]), lin(0x4a2418))], (nx, 0, nz))
    tops.append(((a0[0], a0[1], a0[2]), (nx, nz), heights[i]))
# door frame: the gap gets a lintel and two pillars so the door reads as built into the rock
door_mid = (DOOR_Z[0] + DOOR_Z[1]) / 2
walls.rock((DOOR_X - .1, 2.4 + .55, door_mid), (.7, .55, 1.35), 0x9c4c34, 8, 3, .1)
for z in DOOR_Z:
    walls.rock((DOOR_X - .05, 1.3, z + (-.18 if z < door_mid else .18)), (.42, 1.35, .32), 0xb5603e, 7, 4, .12)
# end cap behind the entry crack: a dark slit with a thread of daylight
walls.flat([(-.12, 9.95), (.18, 10.0), (.1, 10.08), (-.18, 10.02)], 0.01, lin(0x140c08))
for k in range(3):
    walls.box((.02 + k * .03, .55 + k * .02, 10.0 - k * .02), (.09 - k * .02, 1.0 - k * .2, .04), lin(0x140c08 if k < 2 else 0xffe2a8))

# ───────── floor ─────────
floor = Part()
CELL = .45
grid = {}
def floor_vert(i, j):
    if (i, j) not in grid:
        x, z = i * CELL, j * CELL
        d = channel_dist(x, z)
        sink = -.13 * max(0, 1 - d / .45) if d < .45 else 0
        y = -.03 + .02 * sin(x * 3.1 + z * 1.7) + sink
        base = 0x7a4a32 if d < .3 else (0xb98058 if (sin(x * 1.3) + sin(z * 1.1 + 2)) > .6 else 0xc48d62)
        if hypot(x - HEARTH[0], z - HEARTH[1]) < 1.6:
            base = 0x8a6448                                         # soot around the hearth
        grid[(i, j)] = floor.vert((x, y, z), tone(base, .07))
    return grid[(i, j)]
for i in range(-15, 16):
    for j in range(-17, 25):
        cx, cz = (i + .5) * CELL, (j + .5) * CELL
        if inside(cx, cz, OUTLINE + [(DOOR_X + .3, -2.0)]) or (DOOR_X - .6 < cx < DOOR_X + .4 and DOOR_Z[0] < cz < DOOR_Z[1]):
            floor.face([floor_vert(i, j), floor_vert(i + 1, j), floor_vert(i + 1, j + 1), floor_vert(i, j + 1)], (0, 1, 0))

# ───────── props ─────────
props = Part()
# hearth: ring of fire-blackened stones, ash bed, charred logs (the flame itself is PetFire.CellarFire)
hx, hz = HEARTH
props.flat([(hx + cos(a) * .78, hz + sin(a) * .78) for a in [2 * pi * i / 12 for i in range(12)]], .015, lin(0x3a3330))
for i in range(11):
    a = 2 * pi * i / 11 + R(-.1, .1)
    props.rock((hx + cos(a) * .98, .05, hz + sin(a) * .98), (R(.2, .27), R(.16, .22), R(.17, .23)), 0x6a5a50, 6, 3, .15)
for a in (0.4, 1.9, 3.5):
    props.box((hx + cos(a) * .25, .08, hz + sin(a) * .25), (.62, .1, .11), lin(0x2a1d16), yaw=a + 1.4, pitch=.15)
# ember pot (火種罐): the last glowing coals, a fire source to absorb from
ex, ez = EMBER_POT
props.rock((ex, .02, ez), (.42, .14, .38), 0x8a7060, 7, 2, .1)
props.lathe((ex, .14, ez), [(.16, 0), (.27, .12), (.3, .26), (.24, .4), (.17, .46), (.2, .52), (.2, .55)],
            [0x9c5232, 0xb5653c, 0xc8784a, 0x6a2e1c, 0xb5653c, 0xc8784a, 0xc8784a], 10)
props.lathe((ex + .45, .02, ez - .15), [(.2, 0), (.22, .03), (.1, .09), (.04, .12)], 0xb5653c, 9)   # its lid, set aside
# storage: jars along the west wall, a few broken ones, woven mats, firewood
JAR = [0xb5653c, 0xc98a5a, 0xa85a36]
for x, z, s, broken in ((-4.7, -.9, 1.0, False), (-5.0, -1.7, .8, False), (-4.3, -1.4, .7, True), (-4.8, .4, .9, False),
                        (-4.2, .1, .6, False), (-4.5, -2.6, .75, True), (-4.6, 1.4, .6, False), (-3.2, 5.4, .7, False)):
    c = JAR[int(abs(x * 10)) % 3]
    band = 0x5a2a1c if z < 0 else 0xe8d0a8
    prof = [(.14 * s, 0), (.25 * s, .14 * s), (.3 * s, .32 * s), (.26 * s, .5 * s), (.14 * s, .62 * s), (.16 * s, .7 * s)]
    cols = [c, c, band, c, c, c]
    if broken:
        prof, cols = prof[:3] + [(.27 * s, .36 * s)], cols[:3] + [c]
    props.lathe((x, 0, z), prof, cols, 9)
for i in range(7):                                                  # shards
    a = R(0, 6.3)
    props.box((-4.3 + cos(a) * R(.3, .8), .02, -1.9 + sin(a) * R(.3, .8)), (R(.08, .16), .025, R(.06, .12)), lin(JAR[i % 3]), yaw=R(0, 3))
def mat(cx, cz, w, d, yaw, stripes):
    for k, code in enumerate(stripes):
        z = -d / 2 + (k + .5) * d / len(stripes)
        props.box((cx + sin(yaw) * z, .012, cz + cos(yaw) * z), (w, .02, d / len(stripes) + .005), lin(code), yaw=yaw)
mat(-1.3, -5.2, 1.4, 1.0, .3, [0xb5452b, 0xe0a040, 0xf2e2c0, 0xb5452b, 0x5a2f20, 0xe0a040, 0xb5452b])
mat(1.8, -4.9, 1.1, .8, -.4, [0xe0a040, 0xb5452b, 0xf2e2c0, 0xe0a040, 0xb5452b])
for k in range(9):                                                  # firewood stack in the south-east corner
    row, col = divmod(k, 4)
    props.tube([(2.6 + col * .15 + row * .07, .07 + row * .13, -5.4), (2.6 + col * .15 + row * .07, .07 + row * .13, -6.2)],
               .065, .06, tone(0x6b4428, .12), 5)
# bead rack beside the shelf: the people's colour memories (grey until the hearth burns again)
BEADS = [0xd2452f, 0x3f7fc0, 0xf0c040, 0xf4efe6, 0x5aa05a]
RACK_X, RACK_Z = -3.55, 4.6           # free-standing by the entrance, where the low walls leave it in view
for x in (RACK_X, RACK_X + 1.05):
    props.tube([(x, 0, RACK_Z), (x, 1.25, RACK_Z)], .045, .04, lin(0x5e351e), 5)
props.tube([(RACK_X - .1, 1.2, RACK_Z), (RACK_X + 1.15, 1.22, RACK_Z)], .04, .04, lin(0x5e351e), 5)
for s in range(6):
    x = RACK_X + .1 + s * .18
    for b in range(6 - (s % 2) * 2):
        props.rock((x + .01 * sin(b), 1.12 - b * .075, RACK_Z), (.032, .03, .032), lin(BEADS[(s + b) % 5]), 5, 2, .05, False)
# door brackets for the bolt
for z in (DOOR_Z[0] - .25, DOOR_Z[1] + .25):
    props.box((DOOR_X - .42, 1.05, z), (.12, .3, .1), lin(0x3d3b42))
# paintings: people passing fire hand to hand, ending at three little balls
def panel(centre, facing, width, height):
    cx, cy, cz = centre
    fx, fz = facing
    rx, rz = -fz, fx                                               # right-hand direction along the wall
    # a smoothed plaster patch standing slightly proud of the irregular rock, so the paint never sinks into it
    corners = [(cx + rx * a * width / 2, cy + b * height / 2, cz + rz * a * width / 2) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    ids = [props.vert(p, tone(0xe2bd8c, .05)) for p in corners]
    props.face(ids, (fx, 0, fz))
    def draw(points, colour, lift=.012):
        ids = [props.vert((cx + rx * u + fx * lift, cy + v, cz + rz * u + fz * lift), lin(colour)) for u, v in points]
        props.face(ids, (fx, 0, fz))
    return draw
def circle(u, v, r, n=8):
    return [(u + cos(2 * pi * i / n) * r, v + sin(2 * pi * i / n) * r) for i in range(n)]
def flame(u, v, s):
    return [(u, v + s), (u + .45 * s, v + .1 * s), (u + .3 * s, v - .4 * s), (u, v - .55 * s), (u - .3 * s, v - .4 * s), (u - .45 * s, v + .1 * s)]
def person(draw, u, v, s, colour):
    draw(circle(u, v + .3 * s, .07 * s), colour)
    draw([(u - .1 * s, v - .25 * s), (u + .1 * s, v - .25 * s), (u + .05 * s, v + .2 * s), (u - .05 * s, v + .2 * s)], colour)
    draw([(u + .03 * s, v + .1 * s), (u + .26 * s, v + .2 * s), (u + .25 * s, v + .25 * s), (u + .02 * s, v + .17 * s)], colour)
    draw([(u - .09 * s, v - .25 * s), (u - .04 * s, v - .25 * s), (u - .12 * s, v - .55 * s), (u - .17 * s, v - .55 * s)], colour)
    draw([(u + .04 * s, v - .25 * s), (u + .09 * s, v - .25 * s), (u + .17 * s, v - .55 * s), (u + .12 * s, v - .55 * s)], colour)
north = panel((5.12, 1.6, 0.5), (-1, 0), 2.5, 1.2)                  # east wall, faces west (the camera sees it head-on)
north(flame(-1.1, .05, .32), 0xe8a530)
north(flame(-1.1, .0, .16), 0xfff0c0, .016)
for k in range(4):
    person(north, -.75 + k * .42, -.1, .7, 0x9a2e1e if k % 2 == 0 else 0x2a1a14)
    north(flame(-.55 + k * .42, .17, .08), 0xe8a530, .016)
for k in range(3):
    north(circle(.95 + k * .17, -.38 + (k == 1) * .14, .075), 0xc8784a)
north([(-1.3, -.56), (1.3, -.56), (1.3, -.52), (-1.3, -.52)], 0x9a2e1e)
east = panel((2.33, 2.25, 5.88), (-.56, -.83), 1.5, .9)             # north-east wall above the shelf corner, faces south-west
east(circle(0, -.15, .32, 12), 0x9a2e1e)
east(flame(0, .05, .28), 0xe8a530)
for k in range(8):
    a = 2 * pi * k / 8
    east([(cos(a) * .4, -.15 + sin(a) * .4), (cos(a) * .52, -.15 + sin(a) * .52), (cos(a + .12) * .52, -.15 + sin(a + .12) * .52)], 0x2a1a14)
for u in (-.75, .75):
    person(east, u, -.05, .6, 0x2a1a14)
# roots through the ceiling cracks, hanging down the tall walls
for k, (p, n, h) in enumerate(tops):
    if h < 2.4 or k % 3:
        continue
    x, y, z = p
    nx, nz = n
    length = R(.9, 2.2)
    path = []
    for s in range(7):
        t = s / 6
        path.append((x - nx * (.12 + .1 * sin(t * 5 + k)), y + .05 - t * length, z - nz * (.12 + .1 * cos(t * 4 + k))))
    props.tube(path, .05, .012, tone(0x6e4b33, .12), 4)
# pebbles and drifted sand along the walls
for _ in range(80):
    x, z = R(-5.5, 5.5), R(-6.6, 9.5)
    if inside(x, z, OUTLINE) and channel_dist(x, z) > .6 and hypot(x - HEARTH[0], z - HEARTH[1]) > 1.4:
        props.rock((x, 0, z), (R(.04, .11), R(.03, .07), R(.04, .1)), 0x8a6a58 if R(0, 1) < .5 else 0xb08060, 5, 2, .2)
# oil cup where the fuse starts (aim the fire here), water jar at the end of the wrong branch, pulley pegs by the door
cx, cz = OIL_CUP
props.rock((cx, 0, cz), (.3, .1, .26), 0x8a7060, 6, 2, .12)
props.lathe((cx, .08, cz), [(.12, 0), (.2, .06), (.22, .14), (.18, .15), (.1, .1)], [0x9c5232, 0xb5653c, 0xc8784a, 0x2a1d16, 0x2a1d16], 9)
wx, wz = WATER_JAR
props.flat([(wx + cos(a) * .7 * (1 + .15 * sin(3 * a)), wz + sin(a) * .55) for a in [2 * pi * i / 10 for i in range(10)]], .012, lin(0x5a4038))
props.lathe((wx, 0, wz), [(.2, 0), (.32, .18), (.36, .4), (.3, .6), (.26, .64), (.28, .7)], [0x8a5a3a, 0x9c6a44, 0x3f6f8a, 0x9c6a44, 0x9c6a44, 0x9c6a44], 10)
props.flat([(wx + cos(a) * .24, wz + sin(a) * .24) for a in [2 * pi * i / 9 for i in range(9)]], .66, lin(0x2c5a78))
for k in range(5):                                                  # soot streaks: fire has died here before
    a = .4 + k * .5
    props.box((wx - .45 + cos(a) * .2, .016, wz - .1 + sin(a) * .2), (.35, .01, .05), lin(0x1e1814), yaw=a)
for p in (PULLEY_LOW, PULLEY_HIGH):
    props.box(p, (.16, .16, .16), lin(0x3d3b42))
    props.lathe((p[0] - .1, p[1] - .09, p[2]), [(.09, 0), (.09, .18)], 0x6b4428, 8)
props.box((PULLEY_HIGH[0] - .05, 3.05, -3.9), (.14, .12, 1.6), lin(0x5e351e))  # beam the high pulley hangs from

# ───────── part 1 moving parts and the plate nook ─────────
rocks = Part()
for centre, radii in (((-2.45, .45, -4.0), (.5, .5, .55)), ((-2.35, .4, -4.9), (.55, .45, .5)), ((-2.5, .5, -5.8), (.5, .5, .6)),
                      ((-2.6, .4, -6.5), (.45, .4, .4)), ((-4.0, .45, -3.2), (.6, .45, .45)), ((-4.9, .42, -3.05), (.55, .42, .45)),
                      ((-5.45, .4, -3.3), (.4, .4, .45))):
    rocks.rock(centre, radii, 0xa8553a, 8, 4, .12, False)
plate = Part()
px, pz = PLATE
plate.solid([[(px + cos(a) * .38, -.05, pz + sin(a) * .38) for a in [2 * pi * i / 8 + .2 for i in range(8)]],
             [(px + cos(a) * .36, .06, pz + sin(a) * .36) for a in [2 * pi * i / 8 + .2 for i in range(8)]]],
            [lin(0x8a6a58), lin(0xd9b48a)], (px, 0, pz))
for k in range(4):                                                  # a carved flame on the plate
    plate.box((px, .065, pz - .12 + k * .08), (.2 - k * .045, .01, .05), lin(0xb5452b))
flap = Part()
jx, jz = JUNCTION
bx, bz = DOOR_FIRST[0] - jx, DOOR_FIRST[1] - jz
length = hypot(bx, bz)
ux, uz = bx / length, bz / length
flap.box((jx + ux * .3, .17, jz + uz * .3), (.42, .34, .08), lin(0x9c8070), yaw=atan2(ux, uz))
flap.box((jx, .2, jz), (.1, .4, .1), lin(0x5e351e))
stick = Part()
wx, wz = WEIGHT
stick.tube([(wx, 0, wz), (wx + .02, WEIGHT_Y - .25, wz + .01)], .055, .05, lin(0x8a5a34), 6)
stick.box((wx, .04, wz), (.3, .08, .3), lin(0x6b4428))
weight = Part()
weight.rock((wx, WEIGHT_Y - .25, wz), (.32, .3, .3), 0x6a5a50, 8, 4, .1)
weight.lathe((wx, WEIGHT_Y + .02, wz), [(.04, 0), (.04, .12)], 0x3d3b42, 6)

# ───────── part 2 ─────────
# high oil cup on a stone bracket in the east wall (two balls stacked reach it)
hx2, hz2 = HIGH_CUP
props.rock((hx2 + .2, HIGH_CUP_Y - .18, hz2), (.32, .16, .3), 0x9c4c34, 7, 3, .1)
props.lathe((hx2, HIGH_CUP_Y - .04, hz2), [(.12, 0), (.2, .06), (.22, .14), (.18, .15), (.1, .1)], [0x9c5232, 0xb5653c, 0xc8784a, 0x2a1d16, 0x2a1d16], 9)
for k in range(3):                                                  # soot above it: fire has burned here
    props.box((hx2 + .3, HIGH_CUP_Y + .3 + k * .18, hz2 + (k - 1) * .06), (.02, .16, .2 - k * .05), lin(0x2a1d16))
# lift frame: two posts and a crossbar over the plank
(l0x, l0z), (l1x, l1z) = LIFT
for x, z in LIFT:
    for side in (-1, 1):
        props.tube([(x + side * .1, 0, z - .35), (x, 1.5, z)], .045, .04, lin(0x6b4428), 5)
props.tube([(l0x, 1.5, l0z), (l1x, 1.5, l1z)], .05, .05, lin(0x5e351e), 5)
lift = Part()
la = atan2(l0x - l1x, l0z - l1z)
lift.box(((l0x + l1x) / 2, .02, (l0z + l1z) / 2), (.24, .04, hypot(l0x - l1x, l0z - l1z) + .1), tone(0x8a5a34, .05), yaw=la)
for x, z in LIFT:
    lift.box((x, .05, z), (.3, .06, .08), lin(0x5e351e), yaw=la)
heavy = Part()
hpx, hpz = HEAVY_PLATE
heavy.solid([[(hpx + cos(a) * .58, -.05, hpz + sin(a) * .55) for a in [2 * pi * i / 10 for i in range(10)]],
             [(hpx + cos(a) * .55, .07, hpz + sin(a) * .52) for a in [2 * pi * i / 10 for i in range(10)]]],
            [lin(0x7a6458), lin(0xc9a27a)], (hpx, 0, hpz))
for k, (dx, dz) in enumerate(((-.17, -.1), (.17, -.1), (0, .18))):  # three carved dots: the weight of three balls
    heavy.rock((hpx + dx, .07, hpz + dz), (.08, .015, .08), 0x9a2e1e, 7, 2, .02, False)
# post lamps the last fuse lights on its way to the chest
for x, z in LAMPS:
    props.tube([(x, 0, z), (x, LAMP_Y - .05, z)], .05, .045, lin(0x6b4428), 5)
    props.lathe((x, LAMP_Y - .08, z), [(.08, 0), (.16, .05), (.18, .12), (.14, .13)], [0x9c5232, 0xb5653c, 0xc8784a, 0x2a1d16], 9)
cpx, cpz = COVER_PEG
props.tube([(cpx, 0, cpz), (cpx, .3, cpz)], .04, .035, lin(0x5e351e), 5)
# sand jar the balls carry: glazed blue-grey band so it reads apart from the storage jars
sand = Part()
sx, sz = SAND_JAR
sand.lathe((sx, 0, sz), [(.14, 0), (.24, .1), (.27, .25), (.22, .38), (.15, .44), (.17, .48)],
           [0x8a5a3a, 0x9c6a44, 0x4f7a8a, 0x4f7a8a, 0x9c6a44, 0x9c6a44], 10)
sand.flat([(sx + cos(a) * .15, sz + sin(a) * .15) for a in [2 * pi * i / 8 for i in range(8)]], .47, lin(0xd9b48a))
for side in (-1, 1):
    sand.tube([(sx + side * .2, .36, sz), (sx + side * .12, .58, sz), (sx, .63, sz)], .025, .025, lin(0x6b4428), 4)
# chest cover: slatted crate standing over the chest on the shelf
cover = Part()
cx3, cz3 = LEDGE
for k in range(5):
    t = -.4 + k * .2
    cover.box((cx3 + t, LEDGE_TOP + .36, cz3 - .42), (.07, .72, .04), lin(0x8a5a34))
    cover.box((cx3 + t, LEDGE_TOP + .36, cz3 + .42), (.07, .72, .04), lin(0x8a5a34))
    cover.box((cx3 - .42, LEDGE_TOP + .36, cz3 + t), (.04, .72, .07), lin(0x8a5a34))
    cover.box((cx3 + .42, LEDGE_TOP + .36, cz3 + t), (.04, .72, .07), lin(0x8a5a34))
    cover.box((cx3 + t, LEDGE_TOP + .73, cz3), (.07, .04, .88), lin(0x7a4e2c))
for y in (.08, .64):
    cover.box((cx3, LEDGE_TOP + y, cz3 - .43), (.9, .06, .05), lin(0x5e351e))
    cover.box((cx3, LEDGE_TOP + y, cz3 + .43), (.9, .06, .05), lin(0x5e351e))
    cover.box((cx3 - .43, LEDGE_TOP + y, cz3), (.05, .06, .9), lin(0x5e351e))
    cover.box((cx3 + .43, LEDGE_TOP + y, cz3), (.05, .06, .9), lin(0x5e351e))

# ───────── ledge (chest shelf) ─────────
ledge = Part()
lx, lz = LEDGE
loop = [(lx + cos(a) * .85 * (1 + R(-.08, .08)), lz + sin(a) * .7 * (1 + R(-.08, .08))) for a in [2 * pi * i / 9 for i in range(9)]]
rings = [[(x, -.1, z) for x, z in loop]]
for k, frac in enumerate((.35, .7, 1.0)):
    rings.append([(lx + (x - lx) * (1 - .04 * k), LEDGE_TOP * frac, lz + (z - lz) * (1 - .04 * k)) for x, z in loop])
ledge.solid(rings, [lin(0xa8553a), lin(0xc9734a), lin(0xdd9462), lin(0xe2a670)], (lx, .7, lz))
step = [(lx - 1.0 + cos(a) * .42, lz - .55 + sin(a) * .36) for a in [2 * pi * i / 7 for i in range(7)]]
ledge.solid([[(x, -.1, z) for x, z in step], [(x, .55, z) for x, z in step]], [lin(0xb5603e), lin(0xdd9462)], (lx - 1.0, .3, lz - .55))
props.lathe((lx - 1.0, .55, lz - .55), [(.1, 0), (.18, .1), (.2, .22), (.12, .32), (.13, .36)], [0xc98a5a, 0xc98a5a, 0x5a2a1c, 0xc98a5a, 0xc98a5a], 9)

# ───────── door and bolt ─────────
door = Part()
dz0, dz1 = DOOR_Z
loop = [(dz0 + .02, 0), (dz1 - .02, 0), (dz1 - .05, 1.6), (dz1 - .15, 2.2), (door_mid + .3, 2.42), (door_mid - .4, 2.38), (dz0 + .12, 2.15), (dz0 + .04, 1.5)]
front = [(DOOR_X - .18, h, z) for z, h in loop]
back = [(DOOR_X + .18, h, z) for z, h in loop]
ids_f = [door.vert(p, tone(0xb86a44, .05)) for p in front]
ids_b = [door.vert(p, lin(0x7a3a28)) for p in back]
door.face(ids_f, (-1, 0, 0))
door.face(ids_b, (1, 0, 0))
for i in range(len(loop)):
    j = (i + 1) % len(loop)
    mid = ((front[i][1] + front[j][1]) / 2 - 1.2, (front[i][2] + front[j][2]) / 2 - door_mid)
    door.face([door.vert(front[i], lin(0x9c4c34)), door.vert(front[j], lin(0x9c4c34)), door.vert(back[j], lin(0x9c4c34)), door.vert(back[i], lin(0x9c4c34))],
              (0, mid[0], mid[1]))
for k in range(14):                                                 # carved spiral flame on the inner face
    a = k * .55
    r = .08 + k * .045
    door.box((DOOR_X - .2, 1.25 + sin(a) * r, door_mid + cos(a) * r), (.03, .07, .07), lin(0xe8b07a))
bolt = Part()
bolt.box((DOOR_X - .42, 1.05, door_mid), (.16, .2, 2.6), tone(0x7a4e2c, .05))
for z in (dz0 + .3, dz1 - .3):
    bolt.box((DOOR_X - .42, 1.05, z), (.18, .23, .08), lin(0x3d3b42))

bpy.ops.wm.read_factory_settings(use_empty=True)
objects = [finish("Walls", walls), finish("Floor", floor), finish("Props", props), finish("Ledge", ledge),
           finish("Door", door), finish("Bolt", bolt), finish("Rocks", rocks),
           finish("Plate", plate), finish("Flap", flap), finish("Stick", stick), finish("Weight", weight),
           finish("SandJar", sand), finish("HeavyPlate", heavy), finish("LiftPlank", lift), finish("ChestCover", cover)]
for o in objects:
    o.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(out / 'FireCellar.fbx'), use_selection=True, object_types={'MESH'},
                         apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                         bake_space_transform=True, mesh_smooth_type='FACE', colors_type='SRGB', add_leaf_bones=False)
print("fire cellar exported", sum(len(p.v) for p in (walls, floor, props, ledge, door, bolt)), "verts")
