"""
赤土高原的紅砂岩模型（使用者 2026-12-13：山體太醜 → 改用 Blender 做分層的紅砂岩模型，像改衣店那樣一件一件做）。

形狀參考乾燥高原的砂岩台地：底下是崩下來的碎石坡（斜的），上面是幾乎垂直的岩壁，
岩壁上有貫穿上下的深裂縫、幾條凸出來的硬岩層（淺淺的棚），頂上是平的、有一角崩掉。
顏色寫在頂點色（CozyToon 用頂點色），低面數、平面著色。

用法（不用開 Blender 視窗）：
  blender -b --factory-startup -P tools/blender/red_earth/build_rocks.py -- <輸出資料夾>
輸出：RedCliff0..2（山壁段）、RedSpire0..1（岩柱）、RedBoulder0..3（大石頭）各一個 FBX，底部中心是原點、單位公尺。
"""
import bpy, bmesh, math, random, sys, os
from mathutils import Vector

OUT = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else os.path.join(os.path.dirname(__file__), "out")
os.makedirs(OUT, exist_ok=True)


def hexc(h):
    return Vector(((h >> 16 & 255) / 255.0, (h >> 8 & 255) / 255.0, (h & 255) / 255.0))


WALL = [hexc(0xB0502F), hexc(0xBC5C36), hexc(0xA84A2C)]   # 岩壁本體（彼此很接近，不要像蛋糕）
LEDGE = hexc(0xD08856)    # 凸出來的硬岩層（淡一點）
STAIN = hexc(0x7E3422)    # 裂縫裡、往下流的暗色水痕
TOP = hexc(0xB8643E)      # 平頂（紅土）
DRY = hexc(0xA88A4A)      # 頂上的乾草
TALUS = hexc(0x9E4A30)    # 碎石坡
DARK = hexc(0x4E2418)


def lin(x):
    x = min(max(x, 0.0), 1.0)
    return x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4


def clear():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()
    for m in list(bpy.data.meshes):
        bpy.data.meshes.remove(m)


def smooth_noise(n, rnd, amp, passes=3):
    """一圈 n 個點的平滑亂數（環狀），拿來讓外框不規則。"""
    v = [rnd.uniform(-1, 1) for _ in range(n)]
    for _ in range(passes):
        v = [(v[i - 1] + 2 * v[i] + v[(i + 1) % n]) / 4 for i in range(n)]
    m = max(abs(x) for x in v) or 1
    return [x / m * amp for x in v]


class Shape:
    """岩塊的「平面形狀」：超橢圓＋平滑的凹凸＋幾條深裂縫。每一層都用同一個形狀（裂縫才會上下貫穿），只是大小不同。"""

    def __init__(self, n, a, b, sq, rnd, rough, cracks):
        self.n, self.a, self.b, self.sq = n, a, b, sq
        self.bump = [a + b for a, b in zip(smooth_noise(n, rnd, 0.11 * rough), smooth_noise(n, rnd, 0.045 * rough, passes=0))]
        self.crack = [0.0] * n
        self.crackmask = [False] * n
        for _ in range(cracks):
            c = rnd.randrange(n)
            depth = rnd.uniform(0.16, 0.32)
            for d in (-1, 0, 1):
                k = (c + d) % n
                self.crack[k] = max(self.crack[k], depth * (1.0 if d == 0 else 0.45))
                self.crackmask[k] = self.crackmask[k] or d == 0

    def ring(self, scale, z, shift=(0, 0), extra=None):
        pts = []
        for i in range(self.n):
            t = i / self.n * math.tau
            c, s = math.cos(t), math.sin(t)
            x = self.a * math.copysign(abs(c) ** (2.0 / self.sq), c)
            y = self.b * math.copysign(abs(s) ** (2.0 / self.sq), s)
            k = scale * (1.0 + self.bump[i] - self.crack[i] + (extra[i] if extra else 0))
            zz = z(i) if callable(z) else z
            pts.append(Vector((x * k + shift[0], y * k + shift[1], zz)))
        return pts


def bridge(bm, cols, lo, hi, col_fn):
    n = len(lo)
    for i in range(n):
        j = (i + 1) % n
        f = bm.faces.new((lo[i], lo[j], hi[j], hi[i]))
        cols[f] = col_fn(i)


def finish(bm, cols, name, ao_h, seed, jit=0.035):
    me = bpy.data.meshes.new(name)
    bm.normal_update()
    order = list(bm.faces)
    face_cols = [cols.get(f, WALL[0]) for f in order]
    bm.to_mesh(me)
    bm.free()
    attr = me.color_attributes.new("Col", "FLOAT_COLOR", "CORNER")
    r = random.Random(seed)
    for poly, base in zip(me.polygons, face_cols):
        j = 1.0 + r.uniform(-jit, jit)
        for li in poly.loop_indices:
            z = me.vertices[me.loops[li].vertex_index].co.z
            ao = 0.62 + 0.38 * min(1.0, max(0.0, z / ao_h))
            c = base * j * ao
            attr.data[li].color = (lin(c.x), lin(c.y), lin(c.z), 1.0)   # 屬性存的是線性色，匯出 SRGB 時會轉回來
    for p in me.polygons:
        p.use_smooth = False
    ob = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(ob)
    return ob


def mesa(name, seed, length, depth, height, sq=3.4, talus_h=0.18, ledges=3, rough=1.0, cracks=5, top_break=True, spire=False):
    """
    砂岩台地的一段：碎石坡（底部 talus_h 的高度，往外斜）→ 垂直岩壁（中間夾 ledges 條凸出的硬岩層）→ 平頂（一角崩掉）。
    """
    rnd = random.Random(seed)
    n = 56
    shp = Shape(n, length * 0.5, depth * 0.5, sq, rnd, rough, cracks)
    bm = bmesh.new()
    cols = {}
    wall_col = WALL[seed % len(WALL)]

    def col_wall(i, k):
        if shp.crackmask[i]:
            return STAIN
        return wall_col * (1.0 + 0.04 * math.sin(i * 1.7 + k))

    # 1) 碎石坡：底下寬、往上收到岩壁腳
    th = talus_h * height
    base = shp.ring(1.22, 0.0, extra=smooth_noise(n, rnd, 0.06))
    foot = shp.ring(1.0, lambda i: th * (0.75 + 0.5 * rnd.random()))
    lo = [bm.verts.new(p) for p in base]
    hi = [bm.verts.new(p) for p in foot]
    bridge(bm, cols, lo, hi, lambda i: TALUS)
    cols[bm.faces.new(list(reversed(lo)))] = DARK
    # 2) 岩壁：幾段垂直的牆，段與段之間是一條凸出來的硬岩層（往外凸一點點、厚度很薄、顏色淡）
    zs = sorted(rnd.uniform(0.3, 0.88) for _ in range(ledges))
    taper = 0.9 if not spire else 0.62
    prev = hi
    z0 = th
    marks = [th + (height - th) * z for z in zs] + [height]
    for k, z1 in enumerate(marks):
        u0 = (z0 - th) / (height - th)
        u1 = (z1 - th) / (height - th)
        s0 = 1.0 - (1.0 - taper) * u0
        s1 = 1.0 - (1.0 - taper) * u1
        last = k == len(marks) - 1
        if last and top_break:
            # 頂邊不完全水平：一側崩掉一角（往下掉一截）
            ca = rnd.randrange(n)
            def ztop(i, ca=ca, z1=z1):
                d = min((i - ca) % n, (ca - i) % n)
                return z1 - (height * 0.14 if d < 4 else 0.0) * (1 - d / 4) - rnd.uniform(0, height * 0.015)
            top = shp.ring(s1, ztop)
        else:
            top = shp.ring(s1, z1 - 0.02 * height)
        tv = [bm.verts.new(p) for p in top]
        bridge(bm, cols, prev, tv, lambda i, k=k: col_wall(i, k))
        if last:
            break
        # 一階：上面那段往內縮一點，留下一條窄窄的平台（硬岩層的頂），不要做成一圈凸出來的帶子
        lt = 0.02 * height
        inset = rnd.uniform(0.93, 0.96)
        shelf = shp.ring(s1 * inset, z1 - 0.02 * height + lt)
        sv = [bm.verts.new(p) for p in shelf]
        bridge(bm, cols, tv, sv, lambda i: STAIN if shp.crackmask[i] else LEDGE)
        prev = sv
        z0 = z1
        taper_scale = inset
        shp.a *= inset; shp.b *= inset
    # 3) 平頂
    ftop = bm.faces.new(tv)
    cols[ftop] = TOP
    res = bmesh.ops.poke(bm, faces=[ftop])   # 頂面從中間微微隆起（一點點稜面），整片同一個顏色：紅土混乾草
    for v in res["verts"]:
        v.co.z += height * 0.02
    topc = TOP.lerp(DRY, 0.5) if not spire else TOP
    for f in bm.faces:
        if f not in cols:
            cols[f] = topc
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    return finish(bm, cols, name, height * 0.6, seed)


def boulder(name, seed, size, flat=0.7):
    """大石頭：圓圓的、有一兩條層理（台階），不要太碎。"""
    rnd = random.Random(seed)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=size * 0.5)
    for v in bm.verts:
        d = v.co.normalized()
        k = 1.0 + 0.12 * math.sin(d.x * 2.3 + seed) * math.cos(d.y * 1.9 + seed * 0.7)
        v.co = v.co * k
        v.co.z *= flat
        v.co.x *= 1.15 + 0.2 * rnd.random()
    zmin = min(v.co.z for v in bm.verts)
    zmax = max(v.co.z for v in bm.verts)
    hgt = zmax - zmin
    step = rnd.uniform(0.45, 0.6)
    for v in bm.verts:
        v.co.z -= zmin
        if v.co.z > hgt * step:   # 上半截往內縮一點：一層疊一層
            v.co.x *= 0.9; v.co.y *= 0.9
    bm.normal_update()
    cols = {}
    wall = WALL[seed % len(WALL)]
    for f in bm.faces:
        zc = f.calc_center_median().z / max(1e-3, hgt)
        cols[f] = TOP if f.normal.z > 0.7 else (LEDGE if abs(zc - step) < 0.08 else wall)
    return finish(bm, cols, name, hgt * 0.8, seed, jit=0.02)


def export(ob):
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    path = os.path.join(OUT, ob.name + ".fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", colors_type="SRGB", add_leaf_bones=False)
    print("exported", path, len(ob.data.vertices), "verts")


clear()
# 山壁段：6 m 長、3.4 m 厚、9 m 高（Unity 裡沿著山脊排，可以壓高壓低）
for i, (seed, led) in enumerate([(11, 2), (23, 3), (37, 2)]):
    export(mesa("RedCliff%d" % i, seed, 6.0, 3.4, 9.0, ledges=led))
# 岩柱：細長、往上收
for i, (seed, led) in enumerate([(51, 2), (67, 1)]):
    export(mesa("RedSpire%d" % i, seed, 2.4, 2.0, 6.0, sq=2.4, talus_h=0.22, ledges=led, rough=1.2, cracks=3, spire=True))
# 大石頭（1 m 大小，Unity 裡縮放）
for i, seed in enumerate([71, 83, 97, 109]):
    export(boulder("RedBoulder%d" % i, seed, 1.0, flat=0.6 + 0.08 * (i % 2)))
print("DONE")
