"""First art pass for the six rooms after the lift shaft: drawings and where they stand.

Same rule as the packing room: one manner per layer, every drawing made at the size it is shown.
  play  soft plum outline and modelled form     far  tone only     near  one dark silhouette
Shapes are either drawn here (functions below, in centimetres) or cut from the atlases in tools/art/packing.

Run:  python tools/art/rooms/build.py    Writes Resources/Cozy/Rooms: sheets, walls and Index.txt.
Index.txt has two kinds of lines, read by GiftShelfStudy.Dress.cs:
  art <key> <sheet> <x y w h in pixels> <width height in metres> <anchor x y, metres from the top left>
  put <room> <key> <order> <x> <y> <rate> <sway> <flip> <angle> <r g b a>
"""
import math, random, sys
from pathlib import Path
from PIL import Image, ImageFilter
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "packing/bench"))
import build as base, room as sheets

HERE = Path(__file__).resolve().parent
OUT = base.OUT.parent / "Rooms"
WORK = Path(sheets.tempfile.gettempdir()) / "room-svg"
LINE = "#1d1230"
M = 6                      # clear margin round a drawing, for its outline
PPU = {"play": base.PPU, "far": 80, "near": 74}
arts, puts = {}, []

# ---------------------------------------------------------------- small drawing kit
def path(d, fill="none", line=LINE, w=3, more=""):
    return f'<path d="{d}" fill="{fill}" stroke="{line}" stroke-width="{w}" stroke-linejoin="round" stroke-linecap="round" {more}/>'
def mark(d, line, w=2, o=1):
    return path(d, "none", line, w, f'opacity="{o}"')
def poly(points, fill, line=LINE, w=3):
    return path("M" + "L".join(f"{x:.1f} {y:.1f}" for x, y in points) + "Z", fill, line, w)
def flat(points, fill, o=1):
    return path("M" + "L".join(f"{x:.1f} {y:.1f}" for x, y in points) + "Z", fill, "none", 0, f'opacity="{o}"')
def box(x, y, w, h, fill, line=LINE, lean=1.2, r=None):
    r = r or random
    j = lambda: r.uniform(-lean, lean)
    return poly([(x + j(), y + j()), (x + w + j(), y + j()), (x + w + j(), y + h + j()), (x + j(), y + h + j())], fill, line)
def disc(x, y, r, fill, line=LINE, w=3):
    return f'<circle cx="{x:.1f}" cy="{y:.1f}" r="{r:.1f}" fill="{fill}" stroke="{line}" stroke-width="{w}"/>'
def screw(x, y, r=3.2):
    return disc(x, y, r, "#a77a72") + mark(f"M{x-r*.6} {y+r*.4}L{x+r*.6} {y-r*.4}", "#4a2c40", 1.4)
def shade(top, low, key="g"):
    return f'<linearGradient id="{key}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{top}"/><stop offset="1" stop-color="{low}"/></linearGradient>'
def edge(x0, x1, y, r, bump=1.4, step=34):
    """Points along an uneven horizontal line."""
    n = max(2, round(abs(x1 - x0) / step))
    return [(x0 + (x1 - x0) * i / n, y + (r.uniform(-bump, bump) if 0 < i < n else 0)) for i in range(n + 1)]
def stitches(d, line="#d9a7a4", o=.7):
    return path(d, "none", line, 1.8, f'stroke-dasharray="7 6" opacity="{o}"')

def art(key, w, h, body, anchor, layer="play", ppu=None):
    """w, h in centimetres without the margin; the anchor too."""
    full = (w + 2 * M, h + 2 * M)
    WORK.mkdir(exist_ok=True)
    file = WORK / f"{key}.svg"
    file.write_text(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{-M} {-M} {full[0]} {full[1]}">{body}</svg>', encoding="utf-8")
    arts[key] = dict(source=str(file.with_suffix("")), region=(-M, -M, *full), size=(full[0] / 100, full[1] / 100),
        layer=layer, anchor=((anchor[0] + M) / 100, (anchor[1] + M) / 100), ppu=ppu or PPU[layer])

def cut(key, source, region, w, h, anchor=(.5, 1), layer="play", ppu=None):
    """A piece of a packing atlas, w and h in metres, anchor as a share of it."""
    arts[key] = dict(source=source, region=region, size=(w, h), layer=layer, anchor=(w * anchor[0], h * anchor[1]), ppu=ppu or PPU[layer])

def put(room, key, order, x, y, rate=1, sway=0, flip=0, angle=0, tint=(1, 1, 1, 1)):
    if key not in arts: raise KeyError(key)
    puts.append(f"put {room} {key} {order} {x:.3f} {y:.3f} {rate} {sway} {flip} {angle} " + " ".join(f"{c:g}" for c in tint))

# ---------------------------------------------------------------- floors and shelves
WOOD = dict(top="#8c566a", light="#c08d8c", body="#54304c", low="#241630", part="#6d3f58")
STEEL = dict(top="#665c8c", light="#a99cc8", body="#3a3158", low="#1d1732", part="#4d4270")
SOFT = dict(top="#a0667c", light="#d6a2a0", body="#613a5c", low="#2a1a38", part="#7a4a68")
LOOK = {1: WOOD, 2: WOOD, 3: WOOD, 4: STEEL, 5: WOOD, 7: SOFT}

def boards(w, thick, c, r, soft=False):
    """The lit walking edge, split into planks. Its top stays level because the hero's feet do."""
    out, x = "", 0
    while x < w:
        step = min(w - x, r.uniform(95, 190))
        if w - x - step < 60: step = w - x
        a, b = x, x + step
        lower = edge(b, a, thick + r.uniform(-1.5, 2.5), r, 2.2)
        out += poly([(a, 1), (a + 3, 0), (b - 3, 0), (b, 1)] + lower, c["top"])
        out += mark(f"M{a+6} 2.4L{b-6} 2.4", c["light"], 2.4, .9)
        if soft:
            out += stitches(f"M{a+7} {thick*.62:.1f}L{b-7} {thick*.62:.1f}")
        else:
            for _ in range(int(step / 45)):
                s = r.uniform(a + 8, b - 40)
                y = r.uniform(7, thick - 4)
                out += mark(f"M{s:.0f} {y:.1f}q{r.uniform(8,16):.0f} {r.uniform(-2,2):.1f} {r.uniform(20,34):.0f} 0", "#43243c", 1.6, .8)
            if r.random() < .5: out += screw(a + 9, thick * .55)
        x = b
    return out

def floor(key, room, w, h=150):
    r, c = random.Random(key), LOOK[room]
    thick = 24 if room in (5, 7) else 19
    out = "<defs>" + shade(c["body"], c["low"]) + "</defs>"
    out += poly([(1, thick - 4), (w - 1, thick - 4), (w - 1, h), (1, h)], "url(#g)")
    deep = min(h, 145)
    if room in (1, 3):                 # rows of drawers under the walkway
        x = 14
        while x < w - 60:
            wide = min(r.uniform(88, 150), w - x - 12)
            for y, tall in ((thick + 9, 40), (thick + 56, 44)):
                out += box(x, y, wide, tall, c["part"], r=r)
                out += mark(f"M{x+6} {y+5}H{x+wide-8}", "#9a6876", 1.8, .55)
                cx = x + wide / 2
                if room == 3: out += box(cx - 17, y + 8, 34, 13, "#b99a8f", r=r) + mark(f"M{cx-11} {y+14}h20", "#5b3a4c", 1.6)
                out += path(f"M{cx-13} {y+tall-14}q13 13 26 0", "none", LINE, 5) + mark(f"M{cx-13} {y+tall-14}q13 13 26 0", "#c08a5e", 2.4)
            x += wide + 12
        if room == 1: out += box(0, thick + 1, w, 6, "#8d6a52", r=r)
    elif room == 2:                    # timber terrace on braces, open underneath
        for x in range(40, int(w) - 10, 150):
            out += flat([(x + 12, h), (x + 12, thick + 34), (x + 70, thick + 8), (x + 128, thick + 34), (x + 128, h)], "#120c20", .75)
            out += box(x - 10, thick, 22, h - thick, c["part"], r=r) + screw(x, thick + 14)
        out += box(0, thick, w, 11, c["part"], r=r)
        for x in range(90, int(w) - 30, 210):
            out += path(f"M{x} {thick+9}q3 26 -5 48l10 -5l7 8q5 -28 1 -52z", "#8b4a68") + mark(f"M{x+6} {thick+14}q2 18 -2 36", "#c58a96", 1.6, .6)
    elif room == 4:                    # riveted girder
        out += box(0, thick + 2, w, 9, c["part"], r=r) + box(0, thick + 62, w, 10, c["part"], r=r)
        for x in range(0, int(w), 88):
            out += box(x - 4, thick + 2, 13, 70, c["part"], r=r)
            out += path(f"M{x+12} {thick+60}L{x+80} {thick+13}", "none", LINE, 12) + path(f"M{x+12} {thick+60}L{x+80} {thick+13}", "none", "#574b7e", 7)
            out += screw(x + 2, thick + 12) + screw(x + 2, thick + 62)
    elif room == 5:                    # boards wrapped in patches of cloth
        x = 0
        while x < w:
            wide = min(r.uniform(110, 210), w - x)
            tall = r.uniform(50, 84)
            tone = r.choice(["#6e4470", "#7d4560", "#4f4478", "#8a5a62"])
            low = edge(x + wide - 2, x + 2, thick + tall, r, 9, 26)
            out += poly([(x + 2, thick - 2), (x + wide - 2, thick - 2)] + low, tone)
            out += stitches(f"M{x+9} {thick+7}H{x+wide-9}M{x+10} {thick+8}V{thick+tall-14}M{x+wide-10} {thick+8}V{thick+tall-14}")
            if r.random() < .6:
                px, py = x + wide * r.uniform(.3, .55), thick + tall * .3
                out += box(px, py, 28, 24, r.choice(["#b77a72", "#5d6aa0", "#a0647e"]), lean=3, r=r) + stitches(f"M{px+3} {py+4}h22v16h-22z", o=.8)
            x += wide
    else:                              # one stuffed quilt, seams crossing at the buttons
        wide, tall = 104, 84
        rows, columns = int(h / tall) + 2, int(w / wide) + 2
        spot = lambda i, j: (i * wide / 2 + r.uniform(-3, 3), thick + 4 + j * tall / 2)
        grid = {(i, j): spot(i, j) for i in range(-1, columns * 2 + 1) for j in range(0, rows * 2 + 1) if (i + j) % 2 == 0}
        for (i, j), (px, py) in grid.items():
            right, down, across = grid.get((i + 1, j + 1)), grid.get((i, j + 2)), grid.get((i - 1, j + 1))
            if not (right and down and across): continue
            tone = ["#6f4365", "#664063", "#5a3859"][r.randrange(3)]
            out += flat([(px, py), right, down, across], tone, .75)
            out += mark(f"M{across[0]+12:.0f} {across[1]-7:.0f}Q{px-6:.0f} {py+14:.0f} {px+8:.0f} {py+12:.0f}", "#9a6a86", 2.2, .4)
        for (i, j), (px, py) in grid.items():
            for ni in (i - 1, i + 1):
                n = grid.get((ni, j + 1))
                if n: out += mark(f"M{px:.0f} {py:.0f}Q{(px+n[0])/2:.0f} {(py+n[1])/2+5:.0f} {n[0]:.0f} {n[1]:.0f}", "#2f1d38", 2.4, .85)
        for (px, py) in grid.values():
            if 8 < px < w - 8 and thick + 12 < py < h - 8: out += disc(px, py, 6.5, "#94708f") + mark(f"M{px-2} {py-2}l4 4M{px+2} {py-2}l-4 4", LINE, 1.4)
    out += f'<rect x="0" y="{h-80}" width="{w}" height="80" fill="url(#d)"/><defs><linearGradient id="d" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#0d0918" stop-opacity="0"/><stop offset="1" stop-color="#0d0918" stop-opacity=".85"/></linearGradient></defs>' if h <= 160 else ""
    out += boards(w, thick, c, r, room == 7)
    art(key, w, h, out, (0, 0))

def shelf(key, room, w):
    r, c = random.Random(key), LOOK[room]
    out = ""
    for x in ([14, w - 26] if w < 420 else list(range(14, int(w) - 20, 215))):
        side = 1 if x < w / 2 else -1
        a = x + (0 if side > 0 else 12)
        out += poly([(a, 16), (a + side * 40, 16), (a + side * 9, 44), (a, 46)], c["part"]) + mark(f"M{a+side*5} 21L{a+side*6} 36", c["light"], 1.6, .5)
    if room == 7:
        for x in range(26, int(w) - 30, 74): out += path(f"M{x} 17q5 20 24 21q18 -2 24 -21z", "#5b4a86") + stitches(f"M{x+6} 21q5 11 18 12q13 -1 18 -12")
    elif room in (1, 3) and w > 150:
        x = w * r.uniform(.42, .6)
        out += path(f"M{x} 15q4 22 -7 45l13 -7l9 9q6 -26 4 -47z", "#884a66") + mark(f"M{x+8} 20q3 16 -2 32", "#c58a96", 1.6, .6)
    out += boards(w, 18, c, r, room == 7)
    for x in (9, w - 9): out += screw(x, 10)
    art(key, w, 62, out, (w / 2, 0))

def make_floors():
    for a, b in ((0, 620), (620, 1240)): floor(f"floor1_{a}", 1, b - a)
    for w in (400, 300, 200): floor(f"floor2_{w}", 2, w, 210)
    for a in range(0, TOWN_WIDE, 10): floor(f"floor5_{a}", 5, min(10, TOWN_WIDE - a) * 100)
    shelf("shelf5_200", 5, 200); shelf("shelf5_120", 5, 120)
    for n in (3, 4):
        for a in (0, 1): floor(f"floor{n}_{a}", n, 900)
    floor("floor7_a", 7, 1000, 300); floor("floor7_b", 7, 800, 300); floor("floor7_c", 7, 800, 300)
    floor("cellar7", 7, 1000, 70)
    for key, w in (("slab7_a", 340), ("slab7_b", 420)):
        r = random.Random(key); art(key, w, 40, poly([(1, 10), (w - 1, 10), (w - 2, 40), (2, 40)], "#4c3150") + stitches(f"M8 34H{w-8}", o=.4) + boards(w, 24, SOFT, r, True), (0, 0))
    shelf("shelf1", 1, 106)
    for w in (94, 200, 114, 300): shelf(f"shelf3_{w}", 3, w)
    shelf("shelf4_1300", 4, 1300); shelf("shelf4_200", 4, 200)
    for w in (260, 320, 280, 400): shelf(f"shelf7_{w}", 7, w)

# ---------------------------------------------------------------- things
def wheel(r0, spokes, rim, hub, inner):
    c = r0
    out = disc(c, c, r0 - 1, rim) + disc(c, c, r0 * .76, inner)
    for i in range(spokes):
        a = math.tau * i / spokes
        d = f"M{c+math.cos(a)*r0*.15:.1f} {c+math.sin(a)*r0*.15:.1f}L{c+math.cos(a)*r0*.8:.1f} {c+math.sin(a)*r0*.8:.1f}"
        out += path(d, "none", LINE, r0 * .2) + mark(d, rim, r0 * .1)
    return out + disc(c, c, r0 * .27, hub) + disc(c, c, r0 * .09, LINE) + mark(f"M{c-r0*.62} {c-r0*.6}q{r0*.3} {-r0*.26} {r0*.7} {-r0*.24}", "#e0b8a0", 1.8, .6)

def cord(key, line, h=600):
    r, x, d = random.Random(key), 5, "M5 0"
    for y in range(40, h + 1, 40): d += f"L{5 + r.uniform(-.8, .8):.1f} {y}"
    out = path(d, "none", LINE, 6) + mark(d, line, 3)
    for y in range(8, h, 11): out += mark(f"M3.6 {y+3}l3 -4", "#e3c2b4", 1.1, .4)
    art(key, 10, h, out, (5, h))

def make_works():
    brass, dull = "#b98050", "#6f4b56"
    art("wheel_brass", 42, 42, wheel(21, 6, brass, "#d9a566", "#3c2338"), (21, 21))
    art("roller", 34, 34, wheel(17, 5, "#8276aa", "#b98050", "#2a2146"), (17, 17))
    art("wheel_big", 110, 110, wheel(55, 10, "#6b4a66", brass, "#2b1b36"), (55, 55))
    art("ratchet", 46, 46, poly([(23 + math.cos(a * math.tau / 24) * (22 if a % 2 else 17), 23 + math.sin(a * math.tau / 24) * (22 if a % 2 else 17)) for a in range(24)], brass) + disc(23, 23, 9, dull) + disc(23, 23, 3, LINE), (23, 23))
    art("pawl", 34, 92, poly([(11, 24), (22, 24), (20, 88), (12, 88)], "#8a7fb0") + mark("M14 30L14 80", "#cfc3e6", 1.8, .6) + disc(17, 18, 15, "#e0a04e") + mark("M9 14q4 -8 12 -7", "#ffe2a8", 2.2) + disc(17, 86, 5, dull), (17, 84))
    # the counterweight: an iron bell with a sewn cloth band
    art("weight", 86, 104, path("M43 6v14", "none", LINE, 9) + disc(43, 9, 8, brass) + path("M25 22q18 -9 36 0q3 40 21 62q-39 20 -78 0q18 -22 21 -62z", "#5f5384") + path("M20 52q23 8 46 0l5 14q-28 9 -57 0z", "#a2526e") + stitches("M20 60q24 7 47 0") + mark("M31 27q-1 18 -8 36", "#b3a6d6", 2.6, .7), (43, 104))
    r = random.Random(4)
    out = poly([(4, 1), (146, 0), (138, 46), (12, 47)], "#9a4e58") + poly([(0, 0), (150, 0), (149, 9), (1, 10)], "#c08070")
    for x in (40, 75, 110): out += mark(f"M{x} 12L{x+r.uniform(-2,2):.0f} 44", "#5b2c42", 2.4)
    out += box(66, 10, 17, 37, "#d09a5c", r=r) + mark("M8 4H140", "#ecc0a4", 2) + box(8, 44, 134, 8, dull, r=r) + screw(16, 30) + screw(134, 30)
    art("cart", 150, 54, out, (75, 0))
    # pleated curtain: drawn full height, the game folds it upwards
    r, out = random.Random(8), ""
    for i in range(12):
        x = i * 26
        low = 334 + r.uniform(-6, 6)
        out += path(f"M{x} 0Q{x+4} 170 {x-1} {low-4}Q{x+13} {low+8} {x+27} {low-3}Q{x+23} 160 {x+26} 0Z", "#7a3f63" if i % 2 else "#533060")
        out += mark(f"M{x+7} 14Q{x+10} 150 {x+6} {low-26}", "#c07f92" if i % 2 else "#8a6498", 2.2, .45)
    out += stitches("M2 306Q156 318 312 306", "#e2b288", .9) + box(0, 318, 312, 13, "#c48a54", r=r)
    art("curtain", 312, 340, out, (156, 0))
    out = box(4, 24, 22, 356, WOOD["part"], r=r) + box(340, 24, 22, 356, WOOD["part"], r=r) + box(-0, 0, 366, 28, WOOD["top"], r=r)
    out += path("M20 26Q100 62 183 30Q266 62 346 26L346 40Q262 88 183 46Q104 88 20 40Z", "#94506e") + stitches("M22 36Q104 78 183 40Q262 78 344 36") + screw(14, 14) + screw(352, 14) + disc(183, 16, 11, brass) + mark("M20 5H346", "#c99a96", 2, .7)
    art("curtain_frame", 366, 380, out, (183, 380))
    art("plate", 168, 12, box(0, 2, 168, 10, "#d19c5a", r=r) + mark("M6 4H162", "#ffe0a4", 2), (84, 0))
    art("stop", 150, 12, box(0, 3, 150, 9, "#75688f", r=r) + mark("M5 5H144", "#b9aacb", 1.8), (75, 0))
    # sorting room
    out = box(0, 8, 900, 30, STEEL["part"], r=r) + box(0, 0, 900, 9, "#7d6fa4", r=r) + box(0, 36, 900, 8, "#2f2648", r=r)
    for x in range(26, 900, 122): out += box(x, 42, 16, 46, STEEL["part"], r=r) + path(f"M{x+8} 48l34 -8", "none", LINE, 8) + mark(f"M{x+8} 48l34 -8", "#6d6192", 4) + box(x - 7, 82, 30, 8, "#7d6fa4", r=r)
    art("belt", 900, 90, out, (450, 0))
    for key, tone in (("pad_lilac", "#a874d8"), ("pad_honey", "#e0a650")):
        art(key, 118, 13, box(0, 2, 118, 10, tone, r=r) + mark("M5 4H112", "#fff0d0", 2, .7), (59, 0))
    out = box(0, 0, 200, 17, "#8f6f92", r=r) + box(12, 16, 176, 12, STEEL["part"], r=r) + mark("M6 3H194", "#e2c4d0", 2.2)
    for x in (22, 100, 178): out += screw(x, 21)
    art("cab", 200, 28, out, (100, 0))
    out = poly([(0, 300), (10, 300), (10, 20), (188, 20), (188, 300), (198, 300), (198, 4), (0, 4)], STEEL["part"]) + mark("M4 290V10H190", "#a99cc8", 2, .5) + path("M70 8h58l-10 24h-38z", brass) + screw(99, 17)
    art("cab_frame", 198, 300, out, (99, 300))
    out = ""
    for i in range(8):
        y = 4 + i * 40
        out += path(f"M8 {y}L34 {y+38}M34 {y}L8 {y+38}", "none", LINE, 9) + mark(f"M8 {y}L34 {y+38}M34 {y}L8 {y+38}", "#b98050", 4.4) + disc(21, y + 19, 4, "#e6b878")
    out += box(0, 0, 11, 330, STEEL["part"], r=r) + box(31, 0, 11, 330, STEEL["part"], r=r) + box(-1, 316, 44, 14, "#c48a54", r=r)
    art("gate", 42, 330, out, (21, 330))
    art("bar", 150, 18, box(0, 2, 150, 14, "#c08a50", r=r) + mark("M6 5H142", "#ffe0a4", 2) + screw(12, 9) + screw(138, 9), (75, 9))
    for key, k in (("gift", 1), ("gift_small", .64)):
        r = random.Random(6)
        w, h = 98 * k, 66 * k
        t = 24 * k
        out = box(3 * k, t + 10 * k, w - 6 * k, h - 10 * k, "#a2435a", r=r) + box(0, t, w, 15 * k, "#c05c68", r=r)
        out += box(w * .43, t, w * .14, h, "#dca658", r=r) + mark(f"M{6*k} {t+4*k}H{w*.4}", "#f0b0a4", 2)
        out += path(f"M{w/2} {t}C{w*.4} {-8*k} {w*.14} {-6*k} {w*.2} {t-6*k}C{w*.24} {t+4*k} {w*.4} {t+2*k} {w/2} {t}C{w*.6} {-8*k} {w*.88} {-6*k} {w*.8} {t-6*k}C{w*.76} {t+4*k} {w*.6} {t+2*k} {w/2} {t}Z", "#dca658") + disc(w / 2, t - 1, 6 * k, "#c48a46")
        art(key, w, t + h, out, (w / 2, t + h))
    # hanging sandbags for the counterweight hall, and a stout post
    def bag(x, y, s, tone):
        return path(f"M{x} 0V{y}", "none", LINE, 5) + mark(f"M{x} 0V{y}", "#8a6a70", 2) + path(f"M{x-8*s} {y}q{8*s} {-7*s} {16*s} 0q{26*s} {34*s} {16*s} {64*s}q{-24*s} {16*s} {-48*s} 0q{-10*s} {-30*s} {16*s} {-64*s}z", tone) + mark(f"M{x-9*s} {y+4*s}h{18*s}", "#d0a070", 3.2) + mark(f"M{x-13*s} {y+22*s}q{-6*s} {16*s} {-3*s} {32*s}", "#c59aa4", 2.2, .5)
    art("bags", 190, 300, bag(40, 120, 1.1, "#6d4a68") + bag(96, 204, .95, "#7e4d5e") + bag(150, 74, 1, "#574777"), (95, 0))
    out = box(6, 0, 30, 640, WOOD["part"], r=r)
    for y in range(40, 640, 150): out += box(0, y, 42, 15, "#7d5a4e", r=r) + screw(12, y + 7) + screw(31, y + 7)
    out += mark("M13 8V630", "#a87484", 2, .5)
    art("post", 42, 640, out, (21, 640))

# The settlement. Same numbers as GiftShelfStudy.Town.cs: change both, and the floor is cut to the new width.
TOWN, TOWN_WIDE, LAMP = 400, 30, 13

def make_tree():
    """Three giant spools on top of each other, needles through them for branches. 10 cm of ground line at the foot."""
    r, mid, ground, out = random.Random(21), 380, 800, ""
    def needle(y, half, tilt):
        y = ground - y
        d = f"M{mid-half} {y+tilt}L{mid+half} {y-tilt}"
        return path(d, "none", LINE, 15) + mark(d, "#9a8cba", 9) + mark(f"M{mid-half} {y+tilt-2}L{mid+half} {y-tilt-2}", "#dccff0", 2, .7) + disc(mid + half, y - tilt, 15, "#d6a05a") + mark(f"M{mid+half-7} {y-tilt-6}q5 -5 10 -2", "#ffe6b0", 2.4) + poly([(mid - half, y + tilt - 7), (mid - half - 34, y + tilt + 1), (mid - half, y + tilt + 7)], "#9a8cba")
    def spool(low, high, rim, body, tone, lit, dark):
        top, bottom = ground - high, ground - low
        o = f'<defs><linearGradient id="s{low}" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="{dark}"/><stop offset=".35" stop-color="{tone}"/><stop offset="1" stop-color="{dark}"/></linearGradient></defs>'
        a, b = mid - body / 2, mid + body / 2
        o += path(f"M{a+6} {top+20}Q{a-12} {(top+bottom)/2} {a+4} {bottom-20}H{b-4}Q{b+12} {(top+bottom)/2} {b-6} {top+20}Z", f"url(#s{low})")
        y = top + 34
        while y < bottom - 26:
            o += mark(f"M{a+3} {y:.0f}Q{mid} {y+r.uniform(13,20):.0f} {b-3} {y+r.uniform(-3,5):.0f}", dark, 2.6, .8) + mark(f"M{a+14} {y+6:.0f}Q{mid} {y+22:.0f} {b-40} {y+9:.0f}", lit, 2, .4)
            y += r.uniform(11, 15)
        o += path(f"M{b-30} {bottom-60}q40 16 26 50q-8 22 10 30", "none", LINE, 6) + mark(f"M{b-30} {bottom-60}q40 16 26 50q-8 22 10 30", lit, 3)
        for y0, t in ((top, 20), (bottom - 20, 20)):
            o += box(mid - rim / 2, y0, rim, t, WOOD["top"], r=r) + mark(f"M{mid-rim/2+7} {y0+4}H{mid+rim/2-8}", "#d8a8a0", 2.4, .9) + mark(f"M{mid-rim*.3} {y0+12}h{rim*.24}M{mid+rim*.1} {y0+13}h{rim*.2}", "#4a2740", 1.8, .8)
        return o
    out += path(f"M{mid} {ground-760}V{ground-560}", "none", LINE, 17) + mark(f"M{mid} {ground-760}V{ground-560}", "#9a8cba", 11)
    out += needle(645, 178, 5) + needle(465, 275, -6) + needle(285, 350, 7)
    out += spool(390, 565, 176, 118, "#c08a4e", "#ffdc9a", "#6e4440") + spool(210, 390, 250, 176, "#a04c68", "#f0a4a8", "#5a2c50") + spool(0, 210, 360, 262, "#3f6c86", "#a8dce0", "#2a3c66")
    # a scarf tied round the trunk, a patch, and the big button that crowns it
    y = ground - 205
    out += path(f"M{mid-96} {y-66}Q{mid} {y-34} {mid+96} {y-70}L{mid+94} {y-40}Q{mid} {y-4} {mid-94} {y-38}Z", "#d0a04e") + stitches(f"M{mid-88} {y-46}Q{mid} {y-14} {mid+88} {y-49}", "#fff0c4") + path(f"M{mid+50} {y-34}l34 70l-24 -4l-10 16l-22 -76z", "#d0a04e") + stitches(f"M{mid+50} {y-22}l16 52", "#fff0c4")
    out += box(mid - 92, ground - 130, 44, 40, "#a0647e", lean=3, r=r) + stitches(f"M{mid-87} {ground-125}h34v30h-34z", "#ffd8d0", .9)
    out += disc(mid, ground - 752, 42, "#d6a05a") + disc(mid, ground - 752, 30, "#c08a48", "#7a4a3c", 2.4) + mark(f"M{mid-26} {ground-774}q16 -16 38 -12", "#fff0c0", 3, .8)
    for a, b in ((-9, -9), (9, -9), (-9, 9), (9, 9)): out += disc(mid + a, ground - 752 + b, 5, "#4a2740", w=2)
    art("tree", 760, 800, out, (mid, ground))

def make_life():
    """What the residents leave about: washing, toys, and their own shapes behind the curtains."""
    for key, tone, lit in (("honey", "#ffd98a", "#fff6d8"), ("rose", "#f09a9c", "#ffe2dc"), ("lilac", "#bf9cf2", "#f0e4ff"), ("teal", "#8ed0d8", "#e2fbf8")):
        out = path("M17 0V46", "none", LINE, 4) + mark("M17 0V46", "#a98aa8", 1.8) + path("M5 50H29Q40 71 29 92H5Q-6 71 5 50Z", tone) + box(4, 45, 26, 7, "#8d5a68") + box(6, 90, 22, 6, "#8d5a68") + mark("M17 54V89M9 54Q3 71 9 89M25 54Q31 71 25 89", "#6b4560", 1.6, .45) + mark("M11 58Q8 68 10 78", lit, 3, .9)
        art(f"lantern_{key}", 34, 98, out, (17, 0))
    for key, ears in (("resident_ears", path("M9 15Q3 -4 11 -3Q18 0 17 12ZM23 12Q24 0 31 -2Q37 0 30 16Z", "#4a2a4c", "none", 0)), ("resident_cap", path("M6 15Q10 -2 30 -5Q27 2 35 14Z", "#4a2a4c", "none", 0))):
        art(key, 40, 36, ears + path("M6 21Q6 8 20 8Q34 8 34 21Q34 27 30 29Q36 32 36 36H4Q4 32 10 29Q6 27 6 21Z", "#4a2a4c", "none", 0) + disc(15, 20, 1.9, "#ffe0a0", "none", 0) + disc(25, 20, 1.9, "#ffe0a0", "none", 0), (20, 36))
    peg = lambda x: box(x, -3, 5, 12, "#d0a070")
    art("wash_shirt", 50, 46, path("M13 3L1 15L9 24L14 20V44H37V20L42 24L49 15L37 3Q25 11 13 3Z", "#6f84b8") + stitches("M17 39H34", "#dfe8ff") + disc(25, 20, 2.4, "#e0b070", w=1.6) + disc(25, 29, 2.4, "#e0b070", w=1.6) + peg(12) + peg(33), (25, 0))
    art("wash_sock", 30, 46, path("M7 2H21V26Q31 31 27 40Q20 46 9 40Q5 34 7 2Z", "#b8566a") + mark("M8 10H21M8 17H21", "#f0c0b0", 3) + peg(11), (14, 0))
    art("wash_dress", 46, 54, path("M14 3Q23 9 32 3L33 18L45 49Q23 56 1 49L13 18Z", "#8f6ab0") + stitches("M7 43Q23 49 39 43", "#eed8ff") + box(13, 16, 20, 5, "#d9a45c") + peg(12) + peg(29), (23, 0))
    art("wash_line", 424, 230, box(412, 0, 11, 228, WOOD["part"]) + path("M0 2Q210 54 420 6", "none", LINE, 5) + mark("M0 2Q210 54 420 6", "#c9a8a0", 2.4), (210, 30))
    r = random.Random(5)
    out = ""
    for x, y, t, d in ((0, 43, "#a8566a", '<circle cx="21" cy="64" r="9" fill="#e8b0a0"/>'), (44, 43, "#4f7f92", path("M64 54l11 19h-22z", "#b4e0dc", "none", 0)), (22, 1, "#b98a4c", path("M34 12h18v18h-18z", "#ffe2a0", "none", 0))):
        out += box(x, y, 41, 41, t, r=r) + d
    art("blocks", 86, 85, out, (43, 85))
    art("cushion", 104, 85, '<g transform="scale(1 .81)">' + path("M8 105V96H96V105Z", WOOD["part"]) + path("M4 62Q0 20 28 8Q52 -6 78 8Q104 20 100 62Q104 92 88 97H16Q0 92 4 62Z", "#566a9c") + stitches("M10 60Q52 78 94 60", "#c8d4f4", .8) + path("M0 2", "none") + mark("M18 34Q28 16 46 13", "#a8bce4", 4, .6) + "".join(path(f"M{x} {y+6}v-16", "none", LINE, 4) + disc(x, y - 10, 4.5, c) for x, y, c in ((26, 34, "#8ed0d8"), (80, 30, "#ffd98a"))) + box(22, -1, 60, 9, "#7c8cba", r=r) + "</g>", (52, 85))
    out = path("M10 46Q2 24 26 27Q38 28 46 20Q42 2 58 1Q74 2 73 17Q86 17 84 22Q82 27 71 26Q78 46 62 50H20Z", "#e0b45c") + disc(63, 12, 2.6, LINE, w=1) + path("M24 34Q38 30 46 40Q34 47 24 34Z", "#b9803e") + disc(24, 54, 9, "#a8566a") + disc(58, 54, 9, "#a8566a") + disc(24, 54, 2.6, LINE) + disc(58, 54, 2.6, LINE) + path("M10 48Q-8 60 -4 63", "none", "#c9a8a0", 2.4)
    art("duck", 88, 64, out, (42, 63))

def make_town():
    def bow(x, y, s, tone, lit):
        return (path(f"M{x} {y}C{x-20*s} {y-46*s} {x-78*s} {y-52*s} {x-70*s} {y-14*s}C{x-66*s} {y+8*s} {x-28*s} {y+6*s} {x} {y}Z", tone) + path(f"M{x} {y}C{x+22*s} {y-50*s} {x+80*s} {y-44*s} {x+68*s} {y-10*s}C{x+60*s} {y+10*s} {x+26*s} {y+6*s} {x} {y}Z", tone)
            + path(f"M{x-6*s} {y}q{-20*s} {18*s} {-34*s} {40*s}l{18*s} {-3*s}l{6*s} {12*s}q{8*s} {-26*s} {16*s} {-48*s}zM{x+6*s} {y}q{18*s} {18*s} {30*s} {36*s}l{-17*s} 0l{-5*s} {13*s}q{-10*s} {-24*s} {-14*s} {-48*s}z", tone)
            + mark(f"M{x-14*s} {y-10*s}q{-20*s} {-22*s} {-42*s} {-16*s}M{x+14*s} {y-10*s}q{22*s} {-24*s} {42*s} {-14*s}", lit, 2.4, .7) + disc(x, y - 2 * s, 11 * s, tone))
    def house(key, w, h, wall, dark, lid, ribbon, lit, seed, layer="play"):
        r = random.Random(seed)
        top = 84
        out = poly([(8, top + 26), (w - 8, top + 24), (w - 12, top + h), (11, top + h)], wall)
        out += flat([(w * .72, top + 26), (w - 9, top + 25), (w - 13, top + h - 2), (w * .74, top + h - 2)], dark, .45)
        out += box(w * .44, top + 26, w * .12, h - 27, ribbon, r=r)
        out += poly([(-0, top), (w, top - 3), (w - 3, top + 33), (3, top + 35)], lid) + mark(f"M8 {top+6}H{w-10}", lit, 2.4, .6) + box(w * .435, top - 2, w * .13, 36, ribbon, r=r)
        out += poly([(w * .78, top), (w * .78, top - 42), (w * .88, top - 44), (w * .88, top)], "#6a4358") + box(w * .76, top - 50, w * .14, 9, "#8d5a68", r=r)
        out += bow(w * .5, top - 4, w / 260, ribbon, lit)
        # door
        dw, dh = 62, 92
        dx, dy = w * .5 - dw / 2, top + h - dh
        out += path(f"M{dx-7} {top+h}V{dy+26}Q{w*.5} {dy-26} {dx+dw+7} {dy+26}V{top+h}Z", "#d09a62") + path(f"M{dx} {top+h}V{dy+28}Q{w*.5} {dy-14} {dx+dw} {dy+28}V{top+h}Z", "#3a2138")
        out += mark(f"M{dx+20} {top+h-4}V{dy+12}M{dx+41} {top+h-4}V{dy+12}", "#5f3a52", 2) + disc(dx + dw - 11, top + h - 42, 4, "#f0c070")
        # lit windows with a cross and a small sill
        for x in (w * .2, w * .8):
            y = top + h * .42
            out += path(f"M{x-23} {y+30}V{y}Q{x} {y-24} {x+23} {y}V{y+30}Z", "#ffcf7d") + path(f"M{x} {y-11}V{y+30}M{x-22} {y+8}H{x+22}", "none", LINE, 3.4) + box(x - 28, y + 29, 56, 8, "#d09a62", r=r)
        for x in (w * .14, w * .84):
            out += box(x - 15, top + h - 42, 30, 25, dark, lean=3, r=r) + stitches(f"M{x-11} {top+h-38}h22v17h-22z", lit, .8)
        for _ in range(9):
            x, y = r.uniform(20, w - 24), r.uniform(top + 46, top + h - 12)
            out += mark(f"M{x:.0f} {y:.0f}l6 1", lit, 2.4, .35)
        art(key, w, top + h, out, (w / 2, top + h), layer)
    house("house_rose", 266, 170, "#8c4560", "#5c2f52", "#a05a70", "#d9a45c", "#f3b3a4", 1)
    house("house_teal", 240, 236, "#3f7488", "#2b4a70", "#4d8a98", "#cbb6c8", "#b0e0dc", 2)
    house("house_plum", 270, 160, "#77529a", "#4a3476", "#8d66ac", "#c9566e", "#d9b8f0", 3)
    house("far_house_a", 230, 200, "#5a5c9a", "#434480", "#6a68a8", "#8a6aa8", "#9c98d0", 4, "far")
    house("far_house_b", 270, 150, "#6a5498", "#4c3f7c", "#7a62a8", "#a07098", "#a898d0", 5, "far")
    # lamp post, sign, string of lanterns
    r = random.Random(3)
    out = box(20, 60, 11, 190, "#5c4468", r=r) + box(10, 238, 32, 13, "#7a5a74", r=r) + path("M26 62q2 -40 34 -40", "none", LINE, 9) + mark("M26 62q2 -40 34 -40", "#7a5a74", 4.4)
    out += path("M60 22v10", "none", LINE, 4) + path("M44 40q17 -16 34 0l-4 34h-26z", "#ffd98a") + path("M40 41q21 -20 42 0z", "#7a5a74") + box(46, 72, 30, 7, "#7a5a74", r=r) + mark("M61 42v28", LINE, 2.4)
    art("lamp_post", 84, 251, out, (25, 251))
    out, x = path("M0 6Q160 74 320 14Q480 78 640 8", "none", LINE, 4) + mark("M0 6Q160 74 320 14Q480 78 640 8", "#a98aa8", 2), 0
    tones = ["#ffd98a", "#e88c9a", "#b99af0", "#8ed0d8"]
    for i, (x, y) in enumerate([(70, 32), (150, 42), (235, 34), (400, 38), (490, 44), (575, 28)]):
        out += path(f"M{x} {y}v8", "none", LINE, 3) + path(f"M{x-12} {y+10}h24q9 18 0 34h-24q-9 -16 0 -34z", tones[i % 4]) + mark(f"M{x-10} {y+10}h20M{x-10} {y+44}h20", LINE, 3.4) + mark(f"M{x} {y+13}v28", "#fff3d6", 2, .6)
    art("lanterns", 640, 92, out, (320, 0))
    out = ""
    for x in range(8, 400, 96): out += box(x, 8, 13, 82, WOOD["part"], r=r) + disc(x + 6, 7, 8, "#a87468")
    for y in (26, 56): out += path(f"M10 {y}Q100 {y+15} 200 {y+4}Q300 {y+16} 400 {y}", "none", LINE, 7) + mark(f"M10 {y}Q100 {y+15} 200 {y+4}Q300 {y+16} 400 {y}", "#b88a78", 3.4)
    art("rail", 410, 90, out, (205, 90))
    out = box(28, 40, 12, 90, WOOD["part"], r=r) + poly([(0, 12), (74, 6), (92, 25), (76, 44), (2, 42)], "#a87468") + mark("M10 20H68M14 30H60", "#5b3448", 2.6)
    art("sign", 92, 130, out, (34, 130))

def make_workshop():
    r = random.Random(12)
    # wall of padded panels at both ends
    for key in ("wall7_a", "wall7_b"):
        r = random.Random(key)
        out = poly([(0, 0), (130, 0), (130, 920), (0, 920)], "#38264a")
        for y in range(4, 916, 114):
            out += path(f"M8 {y+3}Q64 {y-3} 120 {y+4}Q127 {y+54} 121 {y+106}Q66 {y+113} 9 {y+107}Q2 {y+56} 8 {y+3}Z", r.choice(["#5b3c60", "#66405f", "#4f3a68"])) + mark(f"M16 {y+12}Q64 {y+6} 110 {y+13}", "#a57490", 2, .5) + disc(65, y + 56, 7, "#8f6a8c")
        art(key, 130, 920, out, (0, 920))
    out = box(0, 0, 240, 32, "#b9804e", r=r)
    for x in (58, 122, 184): out += mark(f"M{x} 2l{r.uniform(-4,4):.0f} 28", "#53303c", 3)
    out += path("M66 2l11 13l-8 7l9 9", "none", LINE, 3) + path("M150 2l-8 11l12 8l-5 10", "none", LINE, 3) + box(14, -0, 17, 33, "#6d5a80", r=r) + box(208, 0, 17, 33, "#6d5a80", r=r) + mark("M34 4H204", "#ecc294", 2) + screw(22, 16) + screw(216, 16)
    art("lid", 240, 40, out, (120, 0))
    out = box(0, 0, 110, 70, "#8b5668", r=r)
    for x in (37, 73): out += mark(f"M{x} 8V62", "#50304a", 2.4)
    out += path("M14 60L96 12", "none", LINE, 13) + mark("M14 60L96 12", "#b3806c", 8) + box(0, 0, 110, 11, "#c89478", r=r) + box(0, 59, 110, 11, "#a06c68", r=r)
    for x in (8, 102): out += screw(x, 5.5) + screw(x, 64.5)
    art("float_box", 110, 70, out, (55, 70))
    # cotton hopper: a glass belly of filling with a cloth hose
    out = path("M196 118C280 120 290 200 262 330", "none", LINE, 34) + mark("M196 118C280 120 290 200 262 330", "#6a4a78", 27)
    for t in range(7): out += mark(f"M{214+t*8:.0f} {112+t*t*3.6:.0f}l{10-t*2} {22-t}", "#a884b0", 2, .7)
    out += path("M36 60Q30 0 112 0Q196 0 190 60L200 176Q186 236 142 244L84 244Q38 234 26 176Z", "#54447c") + path("M52 70Q50 24 112 24Q174 24 174 70L180 168Q168 210 136 214L90 214Q56 208 46 168Z", "#8d83b8")
    out += path("M47 150q10 -30 34 -24q12 -30 40 -16q20 -14 36 10q24 0 23 32q-6 46 -46 62h-42q-38 -10 -45 -64z", "#f1dcd2") + mark("M64 158q10 -14 24 -8M102 134q14 -10 26 2M132 168q12 -10 24 0", "#c3a0a8", 2.6, .8)
    out += mark("M66 60q4 -20 26 -22", "#e8e0ff", 5, .7) + box(20, 172, 186, 15, "#b98050", r=r) + box(28, 50, 170, 13, "#b98050", r=r)
    for x in (30, 192): out += screw(x, 180)
    for x in (58, 154): out += box(x, 240, 15, 124, STEEL["part"], r=r)
    out += box(84, 242, 60, 30, "#7d6fa4", r=r) + path("M96 272h36l-6 22h-24z", "#b98050")
    art("hopper", 292, 364, out, (112, 364))
    # sewing table with cloth over the front
    out = box(6, 60, 128, 14, "#b0707a", r=r) + box(14, 72, 12, 48, WOOD["part"], r=r) + box(112, 72, 12, 48, WOOD["part"], r=r) + path("M36 66q24 8 54 -2q4 24 -2 48q-10 -6 -18 3q-10 -8 -20 1q-10 -4 -16 2q6 -26 2 -52z", "#5f6ab0") + stitches("M40 98q24 -6 46 0", "#c0c8f4")
    out += path("M24 60V46h30V24q0 -14 14 -14h40q16 0 16 18v32z", "#4a4488") + flat([(56, 48), (98, 48), (98, 36), (56, 36)], "#231a3c") + mark("M62 18h44", "#9d96dc", 2.4, .8) + path("M42 26v24", "none", LINE, 5) + mark("M42 26v24", "#d9c8e8", 2) + box(35, 12, 20, 24, "#5d56a0", r=r) + box(84, 0, 13, 11, "#d0647a", r=r) + disc(124, 36, 11, "#d09a5c") + disc(124, 36, 3, LINE)
    art("sewing", 142, 122, out, (70, 120))
    out = ""
    for x, y, s, t in ((44, 60, 1, "#7a5d9a"), (104, 72, .84, "#8d5670"), (74, 22, .8, "#5f6498")):
        out += path(f"M{x-13*s} {y}l-9 -14q22 8 44 0l-9 14q{36*s} {26*s} {24*s} {60*s}q{-37*s} {13*s} {-74*s} 0q{-12*s} {-34*s} {24*s} {-60*s}z", t) + mark(f"M{x-13*s} {y+1}h{26*s}", "#d9a566", 4) + mark(f"M{x-26*s} {y+26*s}q-5 14 0 26", "#c9b0dc", 2.4, .5) + stitches(f"M{x+4*s} {y+20*s}v{26*s}", "#e6cbe0")
    art("sacks", 152, 136, out, (76, 134))
    out = path("M2 16C20 -4 52 -2 66 14C56 24 26 28 2 16Z", "#a8c4e8") + mark("M8 15Q34 8 60 14M24 8l4 14M42 5l3 16", "#5d6ca0", 1.8)
    art("wing", 68, 26, out, (3, 16))

def make_cuts():
    cut("door", "MillStudio", (522, 0, 528, 625), 1.62, 1.98)
    cut("door_big", "MillStudio", (522, 0, 528, 625), 2.2, 3.1)
    cut("yarn", "PackingBreaks", (0, 200, 200, 200), .5, .5)
    cut("bolts", "MillStudio", (0, 646, 1024, 846), 2.5, 2.05)
    cut("spool", "MillJoinery", (1515, 768, 532, 648), .78, .95)
    cut("buttons", "MillDetails", (0, 512, 1024, 420), 3.36, 2.05)
    cut("pennant", "LoftWorks", (1440, 508, 256, 576), .9, 1.75, (.5, 0))
    cut("wrap", "BenchSilhouettes", (1510, 0, 576, 1024), 1.4, 3.2, (.5, 0))
    cut("valance", "MillJoinery", (1024, 0, 1024, 744), 7.2, 2.4, (.5, 0))
    cut("drawers", "LoftWorks", (0, 1100, 1440, 620), 4.6, 1.75)
    cut("freight", "WellFreight", (840, 900, 380, 290), 1.7, 1.3)
    cut("scale", "WellFreight", (1200, 900, 260, 290), .95, 1.05)
    cut("hangcloth", "MillMotion", (1040, 1080, 1008, 960), 2.3, 2.1, (.5, 0))
    # backdrop pieces, tone only
    cut("far_window", "LoftWorks", (0, 0, 1440, 1096), 14.5, 11, (.5, .5), "far", 62)
    cut("far_wheel", "DormantMill", (0, 700, 440, 440), 3, 3, (.5, .5), "far")
    cut("far_wheel_small", "DormantMill", (0, 700, 440, 440), 1.6, 1.6, (.5, .5), "far")
    cut("far_bolts", "MillStudio", (0, 646, 1024, 846), 3.8, 3.1, (.5, 1), "far")
    cut("far_spool", "MillJoinery", (1515, 768, 532, 648), 1.5, 1.85, (.5, 1), "far")
    cut("far_racks", "MillDetails", (0, 1024, 1024, 1024), 7, 5.9, (.5, 1), "far")
    cut("far_cloth", "MillMotion", (1040, 1080, 1008, 960), 3.4, 3.2, (.5, 0), "far")
    cut("far_arch", "MillMotion", (0, 0, 1040, 1580), 4.6, 6.8, (.5, 1), "far")
    # silhouettes close to the lens
    cut("near_shears", "BenchSalvage", (0, 1024, 1024, 512), 5.6, 2.8, (.5, 1), "near")
    cut("near_belt", "BenchSalvage", (1024, 1024, 1024, 512), 6, 3, (.5, 0), "near")
    cut("near_spool", "BenchSilhouettes", (0, 0, 768, 768), 2.6, 2.6, (.5, 1), "near")
    cut("near_needle", "BenchSilhouettes", (768, 0, 768, 768), 3.6, 3.6, (.5, 1), "near")
    cut("near_wheel", "BenchSilhouettes", (0, 768, 768, 768), 3.6, 3.6, (.5, .5), "near")
    cut("near_rolls", "BenchSilhouettes", (768, 768, 768, 768), 4.2, 3.6, (.5, 1), "near")
    cut("near_cloth", "MillStudio", (1060, 0, 420, 600), 2.6, 3.7, (.5, 0), "near")
    cut("near_swag", "Selvage", (0, 0, 1200, 300), 10, 2.5, (.5, 0), "near")

# ---------------------------------------------------------------- where everything stands
HONEY = (1, .84, .7, 1)
DIM, PALE = (.62, .58, .78, 1), (.8, .76, .95, 1)
NEAR = (.34, .29, .42, 1)

def near(room, key, x, y, rate=1.25, flip=0, angle=0, order=13):
    put(room, key, order, x, y, rate, 0, flip, angle, NEAR)

def place():
    # 1 counterweight hall: weights, wheels and the cart
    for a in (0, 620): put(1, f"floor1_{a}", -24, 32 + a / 100, 0)
    put(1, "door_big", -27, 32.35, -.02)
    put(1, "curtain_frame", -26, 41.9, 0)
    for x in (33.95, 40.0): put(1, "post", -45, x, 0, tint=DIM)
    for i in range(3):
        x, top = 39.69 - i * 1.97, 1.24 + i * .58
        put(1, "cord_wood", -31, x - .4, top); put(1, "cord_wood", -31, x + .4, top)
        if i < 2: put(1, "shelf1", -22, x, top)
    put(1, "bags", -34, 34.75, 6.1, sway=2); put(1, "bags", -34, 38.7, 6.6, sway=2, flip=1, tint=PALE)
    put(1, "far_wheel", -64, 36.6, 4.4, .72, tint=PALE); put(1, "far_wheel_small", -63, 38.9, 3.2, .72, tint=PALE)
    put(1, "far_racks", -66, 34.2, -.4, .66, tint=PALE); put(1, "far_racks", -66, 41, -.4, .66, tint=PALE)
    put(1, "drawers", -40, 37.4, 0, tint=DIM); put(1, "spool", -28, 43.95, 0); put(1, "yarn", -27, 44.3, 0)
    put(1, "wheel_big", -33, 39.96, 4.65)
    near(1, "near_shears", 34.6, -2.75); near(1, "near_swag", 37, 6.35); near(1, "near_spool", 42.6, -2.55, 1.3)
    # 2 the outer gallery, high above the town
    x = 64
    for w, top in ((4, 0), (3, .54), (3, 1.08), (2, .54), (3, 0), (3, .6)):
        put(2, f"floor2_{w}00", -24 + (top > 0) + (top > 1), x, top); x += w
    put(2, "door_big", -27, 64.35, -.02); put(2, "door", -27, 78.05, -.01); put(2, "door", -26, 80.78, .59, tint=HONEY)
    put(2, "rail", -30, 66.7, 0, tint=PALE); put(2, "rail", -31, 72.5, 1.06, tint=PALE); put(2, "sign", -28, 76.75, 0)
    put(2, "lamp_post", -29, 68.5, .54); put(2, "lamp_post", -29, 79.4, .6, flip=1)
    put(2, "pennant", -33, 70.2, 5.7, sway=6); put(2, "pennant", -33, 75.6, 5.5, sway=6, flip=1); put(2, "lanterns", -34, 72.8, 5.6, sway=1)
    put(2, "yarn", -27, 73.7, 1.08); put(2, "freight", -30, 71.75, 1.08, tint=PALE)
    near(2, "near_wheel", 69.4, -2.1); near(2, "near_belt", 74.4, 6.9, 1.22, angle=-4); near(2, "near_cloth", 65.4, 7.1, 1.3); near(2, "near_shears", 77, -2.75, 1.25, 1)
    # 3 the upper shelves: a wall of wrapped presents
    for i in (0, 1): put(3, f"floor3_{i}", -24, 96 + 9 * i, 0)
    put(3, "door", -27, 97, -.01); put(3, "door", -27, 112, 2.51, tint=HONEY)
    for x, top, w in [(98.28 + i * 2.17, .63 * (i + 1), .94) for i in range(4)] + [(106.5, 2.52, 2), (109.05, 2.52, 1.14), (112, 2.52, 3)]:
        put(3, f"shelf3_{round(w * 100)}", -22, x, top)
        for side in (-1, 1): put(3, "cord_wood", -32, x + side * (w / 2 - .12), top)
    put(3, "spool", -21, 113.15, 2.52); put(3, "yarn", -21, 105.75, 2.52); put(3, "bolts", -40, 110.4, 0, tint=DIM);
    put(3, "wrap", -36, 100.9, 6.4, sway=4, tint=PALE); put(3, "pennant", -35, 107.8, 6.2, sway=5)
    put(3, "valance", -37, 104.6, 6.6, sway=1, tint=DIM); put(3, "far_bolts", -60, 100, -.3, .72, tint=PALE); put(3, "far_spool", -60, 108.6, -.3, .72, tint=PALE)
    near(3, "near_rolls", 98.6, -3.55); near(3, "near_needle", 105.2, -3.2, 1.3, angle=14); near(3, "near_swag", 108, 6.35); near(3, "near_spool", 111.6, -2.5, 1.3)
    # 4 sorting room: belt, lift and gate
    for i in (0, 1): put(4, f"floor4_{i}", -24, 128 + 9 * i, 0)
    put(4, "door", -27, 129, -.01, tint=HONEY); put(4, "door", -27, 130.75, -.01); put(4, "door", -27, 144.8, 2.51, tint=HONEY)
    put(4, "shelf4_1300", -23, 139.5, 2.52); put(4, "shelf4_200", -22, 132, 2.52)
    for x in (131.1, 132.9, 136.2, 139.9, 143.6): put(4, "cord_iron", -36, x, 2.5)
    put(4, "belt", -40, 138.5, .95); put(4, "cord_iron", -37, 136, 2.95); put(4, "pad_lilac", -32, 134.6, 1.03); put(4, "pad_honey", -32, 141.6, 1.03)
    put(4, "scale", -27, 142.75, 0); put(4, "freight", -28, 144.6, 0); put(4, "freight", -28, 138.2, 2.52, tint=PALE); put(4, "hangcloth", -38, 140.9, 6.4, sway=4)
    put(4, "wheel_big", -35, 136, 5.5); put(4, "far_wheel", -60, 134.4, 3.8, .7, tint=PALE); put(4, "far_spool", -60, 141.5, -.3, .7, tint=PALE)
    near(4, "near_wheel", 132.4, -2.1); near(4, "near_belt", 138.6, 7, 1.22); near(4, "near_shears", 142.2, -2.75); near(4, "near_cloth", 129.6, 7, 1.3)
    # 5 the dolls' settlement
    T = TOWN
    for a in range(0, TOWN_WIDE, 10): put(5, f"floor5_{a}", -24, T + a, 0)
    put(5, "door", -27, T + 1, -.01, tint=HONEY); put(5, "door", -27, T + 27.6, -.01)
    put(5, "tree", -36, T + LAMP, 0)
    for key, x in (("house_rose", 5.3), ("house_teal", 20.4), ("house_plum", 24.4)): put(5, key, -29, T + x, 0)
    for x, top, w in ((8.6, 2.3, 200), (16.9, 2.6, 200), (10.9, 3, 120), (15, 4.8, 120)):
        put(5, f"shelf5_{w}", -22, T + x, top)
        if w == 200:
            for side in (-.86, .86): put(5, "cord_long", -37, T + x + side, top)
    put(5, "blocks", -27, T + 3.2, 0); put(5, "cushion", -26, T + 10.1, 0); put(5, "duck", -25, T + 22.5, 0, flip=1); put(5, "yarn", -25, T + 7.6, 0)
    put(5, "wash_line", -32, T + 17.45, 4.33)
    put(5, "lamp_post", -33, T + 3.1, 0); put(5, "lamp_post", -28, T + 18.3, 0); put(5, "sign", -28, T + 26.25, 0); put(5, "sacks", -28, T + 29.2, 0)
    put(5, "lanterns", -34, T + 24.2, 4.1, sway=1)
    for key, x, rate, flip in (("far_house_b", 1.5, .8, 0), ("far_house_a", 7.6, .8, 0), ("far_house_b", 17.6, .8, 1), ("far_house_a", 23, .8, 1), ("far_house_b", 28.6, .8, 0)):
        put(5, key, -58, T + x, .5, rate, 0, flip, tint=PALE)
    near(5, "near_spool", T + 5.6, -2.5, 1.3); near(5, "near_rolls", T + 17.6, -3.6); near(5, "near_needle", T + 25.4, -3.2, 1.3, angle=-12)
    # 7 the stuffing workshop
    L = 224
    put(7, "wall7_a", -23, L - 1.3, -.2); put(7, "wall7_a", -23, L - 1.3, 8.95); put(7, "wall7_b", -23, L + 36, -.2); put(7, "wall7_b", -23, L + 36, 8.95)
    put(7, "floor7_a", -24, L, 0); put(7, "floor7_b", -24, L + 20, 0); put(7, "floor7_c", -24, L + 28, 0); put(7, "cellar7", -24, L + 10, -2.4)
    put(7, "slab7_a", -22, L + 10, 0); put(7, "slab7_b", -22, L + 15.8, 0)
    for a, b, top in ((5, 7.6, 2.4), (8.6, 11.2, 4.6), (17.6, 20.8, 3), (23, 25.8, 5), (29, 33, 10.6)):
        x = L + (a + b) / 2
        put(7, f"shelf7_{round((b - a) * 100)}", -22, x, top)
        for side in (-1, 1): put(7, "cord_wood", -34, x + side * ((b - a) / 2 - .16), top)
    put(7, "door", -27, L + .82, -.01); put(7, "sewing", -14, L + 2.2, 0)
    put(7, "hopper", -36, L + 20.7, 0, tint=PALE); put(7, "hopper", -36, L + 34, 0, flip=1, tint=PALE); put(7, "hopper", -36, L + 8.6, 0, flip=1, tint=PALE)
    for x, y in ((3.9, 0), (16.9, 0), (26.3, 0), (31.5, 10.6), (7, 2.4)): put(7, "sacks", -30, L + x, y, tint=PALE)
    [put(7, "buttons", -40, L + 11.66 + 3.34 * i, -2.42, flip=i % 2, tint=DIM) for i in range(3)]; put(7, "bolts", -38, L + 29.6, 0, tint=DIM)
    put(7, "spool", -28, L + 25.3, 5); put(7, "yarn", -28, L + 18.1, 3); put(7, "drawers", -42, L + 5.8, 0, tint=DIM); put(7, "drawers", -42, L + 24.4, 0, tint=DIM)
    for x, y in ((12.6, 9.4), (27.4, 9), (3, 8.6), (21.8, 13)): put(7, "wrap", -37, L + x, y, sway=4, tint=PALE)
    for x, y in ((9, 13.5), (18, 13.8), (31, 16)): put(7, "hangcloth", -38, L + x, y, sway=4, tint=DIM)
    for i in range(4):
        for y in (3.6, 14.4): put(7, "far_window", -74, L - 1 + i * 12.6, y, .6, tint=(.72, .72, .95, 1))
    for x, y in ((6, 6), (15, 8.6), (24, 6.4), (32, 7.5), (12, 14), (27, 14.5)): put(7, "far_wheel", -64, L + x, y, .75, tint=PALE)
    for x in (4, 13, 23, 33): put(7, "far_bolts", -62, L + x, -.4, .75, tint=PALE)
    for x in (9, 19, 29): put(7, "far_cloth", -61, L + x, 9.4, .75, 3, tint=PALE)
    near(7, "near_rolls", L + 4.4, -4.9); near(7, "near_wheel", L + 23.4, -3.4); near(7, "near_shears", L + 29.5, -4.0); near(7, "near_needle", L + 26.6, -4.6, 1.3, angle=12)
    # code moves these; Index only needs the drawings
    for key in ("cart", "curtain", "weight", "pawl", "ratchet", "plate", "stop", "roller", "cab", "cab_frame", "gate", "bar", "lantern_honey", "resident_ears", "wash_shirt", "lid", "gift", "gift_small", "float_box", "wing", "wheel_brass"): assert key in arts

def wall(name):
    image = Image.open(base.OUT.parent / f"{name}.png").convert("RGB")
    image.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5)).filter(ImageFilter.MedianFilter(3)).save(OUT / f"Wall{name}.png", optimize=True)

def main():
    OUT.mkdir(parents=True, exist_ok=True)
    make_floors(); make_works(); make_tree(); make_life(); make_town(); make_workshop(); make_cuts()
    cord("cord_wood", "#8d6674"); cord("cord_iron", "#7468a0"); cord("cord_long", "#8d6674", 880)
    place()
    items = []
    for number, (key, a) in enumerate(sorted(arts.items())):
        ppu = min(a["ppu"], (sheets.SHEET - 4) / max(a["size"]))
        small = min(a["size"]) * base.PPU
        items.append(dict(a, key=key, index=number, ppu=ppu, w=max(2, round(a["size"][0] * ppu)), h=max(2, round(a["size"][1] * ppu)),
            outline=round(base.OUTLINE * min(1, max(.5, (small / 90) ** .5)) * ppu / base.PPU, 2)))
    count = sheets.pack(items)
    for old in OUT.glob("Rooms[0-9]*.png"): old.unlink()
    with sheets.ProcessPoolExecutor(4) as pool:
        list(pool.map(draw, [(n, [i for i in items if i["sheet"] == n]) for n in range(count)]))
        list(pool.map(wall, ["SortingHall", "ShelfTown", "DispatchChutes", "LanternVillage"]))
    lines = [f"art {i['key']} {i['sheet']} {i['x']} {i['y']} {i['w']} {i['h']} {i['size'][0]:.4f} {i['size'][1]:.4f} {i['anchor'][0]:.4f} {i['anchor'][1]:.4f}" for i in items]
    (OUT / "Index.txt").write_text("\n".join(lines + puts) + "\n", encoding="utf-8", newline="\n")
    print(count, "sheets,", len(items), "drawings,", len(puts), "placed,", sum(f.stat().st_size for f in OUT.glob("*.png")) // 1024, "KB")

def draw(job):
    sheets.OUT = OUT
    sheets.draw(job)
    (OUT / f"Room{job[0]}.png").replace(OUT / f"Rooms{job[0]}.png")

if __name__ == "__main__":
    main()
