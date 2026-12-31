import math, subprocess, sys, tempfile
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
S = 2; W, H = 1600*S, 900*S
V = np.array([1000., 430.])*S; F = 900.*S
HEART = np.array([-.05, -.25, 3.9]); HERO_Z = 3.45
FACE = (np.array([925., 350.])*S, 130*S)
rng = np.random.default_rng(5)
U = rng.uniform
PINK, BLUE, LILAC = np.array([244, 112, 152.]), np.array([92, 142, 232.]), np.array([190, 172, 232.])
INK = np.array([38, 24, 52.])

def smooth(points, n):
    """Catmull-Rom through the points."""
    p = np.array(points, float); p = np.vstack([2*p[0]-p[1], p, 2*p[-1]-p[-2]])
    out = []
    k = len(p)-3
    for i in range(k):
        t = np.linspace(0, 1, max(2, n//k), endpoint=False)[:, None]
        a, b, c, d = p[i:i+4]
        out.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t**2+(3*b-a-3*c+d)*t**3))
    return np.vstack(out+[p[-2][None]])

def project(q): return V + q[:, :2]*(F/q[:, 2])[:, None]

chunks = []; strand = 0; leads = {}      # strand number -> key, points, radius, colour, spans that lie on top
def yarn(q, colour, size, dim=1., near=False, wig=1., piece=150, key=None, phase=None):
    """Split a strand into short pieces that can be sorted by depth, so strands really weave."""
    if not near and wig:
        u = np.linspace(0, 1, len(q)); L = np.hypot(*np.diff(q[:, :2], axis=0).T).sum()
        for f in (.9, 1.7):
            ph = U(0, 6.28, 2); amp = .036*wig*L**.8/f**.8*U(.4, 1.3)
            q = q + np.c_[amp*np.sin(6.28*f*u*max(.6, L/7)+ph[0]), amp*np.sin(6.28*f*u*max(.6, L/7)+ph[1]), 0*u]*np.minimum(1, 6*np.minimum(u, 1-u)+.15)[:, None]
        if not safe(q, 12*S): return False
    s = project(q); r = size*F/q[:, 2]
    step = np.hypot(*np.diff(s, axis=0).T); along = np.r_[0, np.cumsum(step)]
    want = np.arange(0, along[-1], max(1.6, r.mean()*.3))
    if len(want) < 6: return
    if phase is not None: phase = np.interp(want, along, phase)
    s = np.c_[np.interp(want, along, s[:, 0]), np.interp(want, along, s[:, 1])]
    r = np.interp(want, along, r); q = np.c_[[np.interp(want, along, q[:, k]) for k in range(3)]].T
    d = np.sqrt((q[:, 0]-HEART[0])**2+(q[:, 1]-HEART[1])**2+(.6*(q[:, 2]-HEART[2]))**2)
    light = (1.0*np.exp(-(d/1.7)**2)+.36*np.exp(-(d/3.6)**2)+.17*np.exp(-(q[:, 2]-4)/9)).clip(0, 1)*dim
    # calm behind the menu
    m = np.clip((s[:, 0]/S-430)/330, 0, 1); m = np.maximum(m*m*(3-2*m), np.clip((np.abs(s[:, 1]/S-405)-270)/110, 0, 1)); light = light*(.34+.66*m)
    light = light*(1-.62*np.clip((s[:, 1]/S-600)/230, 0, 1))      # the bottom sinks into the dark
    if near: light = np.full(len(d), .05)
    warm = np.exp(-(d/1.5)**2)[:, None]
    c = colour*light[:, None]*(1+warm*np.array([.07, 0, .0]))
    c += (1-np.clip(light, 0, 1))[:, None]*np.array([13, 14, 34.])
    if r.mean() > 12: r = r*(1+.045*np.cos(np.arange(len(r))*2*math.pi/9))      # each ply bulges a little
    global strand; strand += 1
    sid = strand
    if phase is not None:                                    # a braid: each pass lies over the one before it
        cut = [0]+[k for k in range(1, len(s)) if math.floor(phase[k]/math.pi+.5) != math.floor(phase[k-1]/math.pi+.5)]+[len(s)]
        leads[sid] = (key, s, r, c, [(i, j) for i, j in zip(cut, cut[1:]) if math.floor(phase[min(i+2, len(s)-1)]/math.pi+.5) % 2])
        return True
    if key is not None:                                      # a leading strand stays in one piece
        leads[sid] = (key, s, r, c, []); return s, r, c, sid
    n = max(8, int(piece*S/max(1.6, r.mean()*.3)))
    for i in range(0, len(s)-1, n):
        j = min(len(s), i+n)
        if (s[i:j, 0] < -90).all() or (s[i:j, 0] > W+90).all() or (s[i:j, 1] < -90).all() or (s[i:j, 1] > H+90).all(): continue
        chunks.append((q[i:j, 2].mean(), s, r, c, i, j, near, strand if r.mean() > 12 else 0))
    return True

def paint(draw, s, r, c, i, j):
    """A soft, fat strand: thin outline, one shaded side, one lit side, and only a few creases."""
    e = 6; a, b = max(0, i-e), min(len(s), j+e)
    lo = np.clip(r*.16, 1.3, 5.2)
    dot = lambda p, k, col: draw.ellipse((p[0]-k, p[1]-k, p[0]+k, p[1]+k), fill=col)
    tone = lambda v: tuple(int(x) for x in np.clip(v, 0, 255))+(255,)
    t = np.gradient(s[a:b], axis=0); t /= np.maximum(np.hypot(*t.T), 1e-6)[:, None]; nn = np.c_[-t[:, 1], t[:, 0]]
    fa, fb = a if a == 0 else a+4, b if b == len(s) else b-4
    def ribbon(f, off, shade, on=lambda k: True):
        off = np.array(off)
        for k in range(a, b-1):
            if not on(k): continue
            A, B, m0, m1 = s[k]+off*r[k], s[k+1]+off*r[k+1], nn[k-a], nn[k+1-a]
            draw.polygon([tuple(A+m0*r[k]*f), tuple(B+m1*r[k+1]*f), tuple(B-m1*r[k+1]*f), tuple(A-m0*r[k]*f)], fill=tone(shade(c[k])))
        for k in range(fa, fb):
            if on(k): dot(s[k]+off*r[k], r[k]*f, tone(shade(c[k])))
    for k in range(max(i, fa), min(j, fb)): dot(s[k], r[k]+lo[k], tone(INK*min(1, .3+c[k].max()/200)))
    R = r[a:b].mean()
    cool = np.array([.60, .54, .74])
    ribbon(1, (0, 0), lambda v: v*cool)
    if R > 2.2: ribbon(.80, (-.07, -.17), lambda v: v*.93)
    if R > 6:
        ribbon(.50, (-.17, -.36), lambda v: v*1.07+4)
        ribbon(.085, (-.27, -.62), lambda v: v*1.10+14*min(1, v.max()/190), lambda k: math.sin(k*.115+s[0][0]) > .45)
    if R > 9:                                                # loosely spun wool: long slanting plies, no hard rings
        for k0 in range((a//9-2)*9, b, 9):
            line = [(k, .97*math.cos(math.pi*(k-k0)/16)) for k in range(k0, k0+17) if a <= k < b]
            for (k, v), (k2, v2) in zip(line, line[1:]):
                A, B = s[k]+nn[k-a]*r[k]*v, s[k2]+nn[k2-a]*r[k2]*v2; m = 1-abs(v)**3
                if abs(v) < .84: draw.line([tuple(A+t[k-a]*r[k]*.13), tuple(B+t[k2-a]*r[k2]*.13)], fill=tone(c[k]*(1+.10*m)+5*m), width=max(1, int(r[k]*.15)))
                draw.line([tuple(A), tuple(B)], fill=tone(c[k]*np.array([.71, .62, .80])), width=max(1, int(r[k]*(.05+.075*m))))
        for k in range(a, b):
            if rng.random() < .5:
                g = rng.choice([-1, 1]); q = s[k]+nn[k-a]*g*r[k]*U(.9, 1.); e2 = q+nn[k-a]*g*r[k]*U(.10, .24)+t[k-a]*r[k]*U(-.45, .45)
                draw.line([tuple(q), tuple((q+e2)/2+t[k-a]*U(-2, 2)), tuple(e2)], fill=tone(c[k]*.66), width=1)
def pick(z):
    return [PINK, BLUE, LILAC][rng.choice(3, p=[.42, .45, .13])]
def rim(a, z): return np.array([5.6*math.cos(a), 4.7*math.sin(a), z])
def safe(q, margin=0):
    p = project(q); front = q[:, 2] < HERO_Z
    return not (front & (np.hypot(*((p-FACE[0]).T)) < FACE[1]+margin)).any()

def chord(z, through, spread, width, dim=1., near=False, tries=40, margin=26*S):
    for _ in range(tries):
        a = U(0, 2*math.pi); b = a+math.pi+U(-.8, .8)
        m = np.array([through[0]+U(-spread, spread), through[1]+U(-spread, spread), z*U(1.02, 1.1)])
        p, e = rim(a, z*U(.8, 1.12)), rim(b, z*U(.8, 1.12))
        w = .05*z**.5
        jig = lambda v: v+np.array([U(-w, w), U(-w, w), U(-.05, .05)])*1.6
        q = smooth([p, jig(p*.62+m*.38), jig(p*.22+m*.78), m, jig(e*.22+m*.78), jig(e*.62+m*.38), e], 260)
        if safe(q, margin):
            if yarn(q, pick(z), width, dim, near) is not False: return q

def P(x, y, z): return np.array([(x*S-V[0])*z/F, (y*S-V[1])*z/F, z])
def path(pts, z0=4., n=520):
    """Screen points of the 1600 x 900 picture; a third value is the depth."""
    return smooth([P(q[0], q[1], q[2] if len(q) > 2 else z0) for q in pts], n)
def swell(n, tip0=1., tip1=1.):
    u = np.linspace(0, 1, n); w = 1+.07*np.sin(u*21+U(0, 6))+.05*np.sin(u*37+U(0, 6))
    return w*np.minimum(1, tip0+(1-tip0)*u/.16)*np.minimum(1, tip1+(1-tip1)*(1-u)/.16)
def over(strand, x, y, key, reach=95):
    """Bring one stretch of a strand to the front, so that strands pass over and under each other."""
    s, r, c, sid = strand; k = int(np.hypot(*((s-np.array([x, y])*S).T)).argmin()); n = int(reach*S/(r.mean()*.3))
    chunks.append((key, s, r, c, max(0, k-n), min(len(s), k+n), False, sid))
def lead(pts, col, size, z0=4., tip0=1., tip1=1.):
    q = path(pts, z0); return yarn(q, col, size*swell(len(q), tip0, tip1), wig=0, key=z0) or None
def braid(pts, cols, size, z0=4.):
    q = path(pts, z0, 700); s = project(q); g = np.gradient(q[:, :2], axis=0); g /= np.hypot(*g.T)[:, None]; n = np.c_[-g[:, 1], g[:, 0]]
    ph = np.r_[0, np.cumsum(np.hypot(*np.diff(q[:, :2], axis=0).T))]/(size*2.7)
    for k in range(2):
        o = ph*.8+k*math.pi; w = q.copy(); w[:, :2] += n*(np.sin(o)*size*1.12)[:, None]; w[:, 2] += np.sin(2*o)*size*.9
        yarn(w, cols[k], size*np.ones(len(w)), wig=0, key=z0, phase=o)

# 1. far below: thin and quiet, net under net
for z in np.sort(np.exp(rng.uniform(math.log(7.5), math.log(34), 84))): chord(z, (0, 0), 2.9, .050*U(.6, 1.2))
for z in (6.4, 8.6, 12., 18., 26.):
    for f in (U(.40, .48), U(.62, .70), U(.86, .94)):
        n = 11; a0 = U(0, 6.28); pts = []
        for k in range(n*2+1):
            sag = 1 if k % 2 == 0 else U(.80, .87); a = a0+k*math.pi/n
            pts.append([5.3*f*sag*math.cos(a), 4.5*f*sag*math.sin(a), z*(1 if k % 2 == 0 else 1.03)])
        yarn(smooth(pts, 520), pick(0), .040*U(.8, 1.2))
# 2. middle: a few medium strands that drop from the rim into the dark
for k in range(17):
    a = k/17*6.283+U(-.15, .15); tw = U(-.7, .7); z0, z1 = U(3.6, 5.2), U(14, 26); pts = []
    for t in np.linspace(0, 1, 9):
        z = z0*(z1/z0)**t; R = 5.0*(1-.45*t); pts.append([R*1.1*math.cos(a+tw*t), R*.95*math.sin(a+tw*t), z])
    yarn(smooth(pts, 420), pick(0), .062*U(.7, 1.15))
for _ in range(7): chord(U(4.9, 6.2), HEART[:2], 1.2, .062*U(.75, 1.1))
# 3. the big ones: these carry the picture
lead([(500, -90, 3.6), (640, 70, 3.7), (860, 158, 3.9), (1090, 138), (1300, 40, 3.8), (1430, -90, 3.7)], BLUE, .112, 4.1)
lead([(1700, 170, 3.5), (1500, 190, 3.7), (1345, 300), (1290, 470), (1350, 640), (1500, 760, 3.8), (1700, 800, 3.7)], PINK, .112, 4.0)
lead([(705, -90, 3.7), (655, 80, 3.8), (735, 250), (700, 430), (610, 600), (500, 760), (380, 990, 3.7)], BLUE, .092, 3.95)
lead([(1165, -90, 3.7), (1190, 60, 3.9), (1300, 180), (1420, 330), (1400, 520), (1280, 680), (1225, 830), (1260, 990)], LILAC, .078, 4.15)
lead([(840, -90, 4.2), (850, 40, 4.2), (770, 160, 4.3), (690, 310, 4.3), (750, 470, 4.5), (900, 540, 4.7)], PINK, .092, 4.3)
lead([(1700, 420, 4.1), (1520, 400, 4.2), (1370, 440, 4.3), (1200, 380, 4.5), (1060, 420, 4.7)], BLUE, .092, 4.35)
lead([(1700, -30, 4.), (1500, 40, 4.2), (1330, 100, 4.3), (1210, 220, 4.5), (1100, 330, 4.7)], PINK, .086, 4.5)
lead([(660, 990, 4.2), (690, 850, 4.2), (650, 700, 4.3), (720, 570, 4.4), (860, 520, 4.7), (960, 500, 4.8)], PINK, .076, 4.4)
lead([(1080, 990, 4.2), (1100, 840, 4.3), (1040, 720, 4.4), (1000, 600, 4.7), (1010, 500, 4.8)], BLUE, .070, 4.5)
braid([(-120, -10, 3.7), (180, 58, 3.8), (430, 62, 3.9), (590, 170, 4.), (680, 330, 4.1), (800, 430, 4.35), (930, 480, 4.6)], [PINK, BLUE], .070)
for pts, col, w in [
    ([(-90, 560), (260, 640), (520, 610), (700, 520), (860, 500), (1000, 520), (1180, 500), (1400, 560), (1700, 620)], PINK, .060),
    ([(1420, 990), (1400, 830), (1250, 700), (1290, 540), (1390, 430), (1360, 270), (1420, 100), (1390, -90)], BLUE, .062),
    ([(940, -90), (980, 60), (1100, 150), (1260, 260), (1500, 270), (1700, 300)], LILAC, .058)]: lead(pts, col, w, 4.6)
# 4. in front of the hero: loose strands that hang across it
lead([(520, -90), (566, 90), (622, 290), (704, 450), (820, 545), (970, 580), (1120, 545), (1270, 450), (1440, 350), (1700, 290)], BLUE, .070, 3.1)
lead([(1285, -90), (1262, 90), (1290, 260), (1240, 420), (1130, 520), (1030, 610), (900, 700), (780, 760), (640, 990)], LILAC, .056, 3.0)
lead([(200, 990), (420, 820), (610, 690), (780, 655), (960, 680), (1130, 655), (1300, 590), (1480, 610), (1700, 700)], PINK, .062, 2.95)# 6. close to the lens
for x0, y0, x1, y1 in [(-60, 250, 380, -70), (-80, 690, 470, 990), (1290, -70, 1690, 300), (1330, 980, 1690, 640)]:
    z = 1.5; mid = np.array([(x0+x1)/2+U(-60, 60), (y0+y1)/2+U(-60, 60)])
    q = smooth([P(x0, y0, z), P(*(mid*.55+np.array([x0, y0])*.45), z), P(*mid, z), P(*(mid*.5+np.array([x1, y1])*.5), z), P(x1, y1, z)], 200)
    yarn(q, BLUE, .058*U(.9, 1.2), near=True)
# ---------------------------------------------------------------- hero, seen from above and looking up
# ---------------------------------------------------------------- picture
yy, xx = np.mgrid[:H, :W].astype(float); d = np.hypot((xx-V[0])/(620*S), (yy-V[1])/(470*S))
back = np.array([6, 6, 20.])+np.clip(d, 0, 1.4)[..., None]*np.array([13, 12, 27.])
canvas = Image.fromarray(back.astype("uint8"), "RGB").convert("RGBA")
def lay_down(layer, drop, dark, blur=0):
    drop = float(drop)
    if blur: layer = layer.filter(ImageFilter.GaussianBlur(blur))
    a = layer.getchannel("A").resize((W//4, H//4), Image.BILINEAR).filter(ImageFilter.GaussianBlur(drop*.32/2)).resize((W, H), Image.BILINEAR)
    m = np.roll(np.asarray(a), (int(drop), int(drop*.35)), (0, 1)).astype(float); m[:int(drop)] = m[int(drop)]; m[:, :int(drop*.35)] = m[:, [int(drop*.35)]]
    a = Image.fromarray((m*dark).astype("uint8"))
    s = Image.new("RGBA", (W, H), (4, 3, 14, 255)); s.putalpha(a); canvas.alpha_composite(s); canvas.alpha_composite(layer)
chunks.sort(key=lambda c: -c[0])
owner = np.zeros((H, W), "int32")
def one(z, s, r, c, i, j, sid):
    m = 90; lo = np.maximum(0, (s[max(0, i-6):j+6].min(0)-r.max()-m)).astype(int); hi = np.minimum([W, H], s[max(0, i-6):j+6].max(0)+r.max()+m).astype(int)
    if (hi-lo < 8).any(): return
    layer = Image.new("RGBA", tuple(int(v) for v in hi-lo)); paint(ImageDraw.Draw(layer), s-lo, r, c, i, j)
    a = layer.getchannel("A"); w, h = layer.size; drop = float(min(60., 74/z*S*.9))
    sh = np.asarray(a.resize((max(2, w//4), max(2, h//4)), Image.BILINEAR).filter(ImageFilter.GaussianBlur(drop*.16)).resize((w, h), Image.BILINEAR)).astype(float)
    dy, dx = int(drop*.8), int(drop*.3); sh = np.pad(sh, ((dy, 0), (dx, 0)))[:h, :w]
    box = (slice(lo[1], hi[1]), slice(lo[0], hi[0])); sh[owner[box] == sid] = 0
    dark = Image.new("RGBA", layer.size, (6, 3, 18, 255)); dark.putalpha(Image.fromarray((sh*.60).astype("uint8")))
    at = (int(lo[0]), int(lo[1])); canvas.alpha_composite(dark, at); canvas.alpha_composite(layer, at)
    owner[box][np.asarray(a) > 128] = sid
def run(part, slabs, near=False):
    size = max(1, len(part)//slabs); group = []
    def flush():
        if not group: return
        layer = Image.new("RGBA", (W, H)); draw = ImageDraw.Draw(layer)
        for g in group: paint(draw, *g[1:6])
        lay_down(layer, max(5, 74/group[0][0]*S*.9), .58, 4 if near else 0); owner[np.asarray(layer.getchannel("A")) > 128] = 0; group.clear()
    for item in part:
        if item[7] and not near: flush(); one(*item[:6], item[7])
        else:
            group.append(item)
            if len(group) >= size: flush()
    flush()
# ---------------------------------------------------------------- layers
OUT = Path(sys.argv[1]); v = 1-.34*np.clip(np.hypot((xx-W*.6)/(W*.72), (yy-H*.5)/(H*.8)), 0, 1)**2
def save(name):
    px = np.asarray(canvas).astype(float); px[..., :3] *= v[..., None]
    im = Image.fromarray(px.clip(0, 255).astype("uint8"), "RGBA").resize((1600, 900), Image.LANCZOS)
    (im.convert("RGB") if name == "Deep" else im).save(OUT/f"{name}.png")
SPLIT = 9.       # the falling hero passes this depth, so the thin net is two sheets
run([c for c in chunks if c[0] >= SPLIT], 22); save("Deep")
canvas = Image.new("RGBA", (W, H)); owner[:] = 0
run([c for c in chunks if HERO_Z <= c[0] < SPLIT], 14); save("Mid")
canvas = Image.new("RGBA", (W, H)); run([c for c in chunks if c[6]], 1, True); save("Near")

ATLAS = 2048; rows = []; lines = []
for number, (sid, (key, s, r, c, spans)) in enumerate(sorted(leads.items(), key=lambda e: -e[1][0])):
    arc = np.r_[0, np.cumsum(np.hypot(*np.diff(s, axis=0).T))]; total = arc[-1]
    normal_up = np.mean(np.gradient(s[:, 0])) > 0                       # light comes from above, whichever way the strand runs
    k = min(.80, (ATLAS-24)/(total+2*r.max())); half = r.max()*1.34; h = int(math.ceil(2*half*k))
    # painted at double size and reduced, like the rest
    q = np.c_[(arc+r.max())*k*2, np.full(len(s), h*1.)]
    tint = c*np.interp(s[:, 1], [0, H-1], [1, 1])[:, None]
    vy, vx = np.clip(s[:, 1], 0, H-1).astype(int), np.clip(s[:, 0], 0, W-1).astype(int); tint = tint*v[vy, vx][:, None]
    w = int((total+2*r.max())*k)+1; strip = Image.new("RGBA", (w*2, h*2)); paint(ImageDraw.Draw(strip), q, r*k*2, tint, 0, len(s)); strip = strip.resize((w, h), Image.LANCZOS)
    rows.append(strip); want = np.arange(0, total+1, 15*S); pts = np.c_[np.interp(want, arc, s[:, 0]), np.interp(want, arc, s[:, 1])]/S
    off = lambda p: not (-20 < p[0] < 1620 and -20 < p[1] < 920)
    lines.append([number, key, w, h, k*S, r.max()/S, half/S, total/S, int(normal_up), int(off(pts[0])), int(off(pts[-1])), ";".join(f"{arc[i]/S:.0f},{arc[min(j, len(arc)-1)]/S:.0f}" for i, j in spans) or "-", " ".join(f"{x:.1f},{y:.1f}" for x, y in pts)])
y = 2; tall = sum(im.height+4 for im in rows)+4; size = 2048 if tall <= 2048 else 4096; atlas = Image.new("RGBA", (ATLAS, size))
for im, line in zip(rows, lines): atlas.paste(im, (2, y)); line.insert(2, y); y += im.height+4
atlas.save(OUT/"Strands.png")
(OUT/"Strands.txt").write_text("\n".join("|".join(f"{x:.4f}" if isinstance(x, float) else str(x) for x in line) for line in lines), encoding="utf-8")
g = np.hypot(*(np.mgrid[:128, :128]-63.5))/63.5; a = np.clip(1-g, 0, 1)**1.7*255
Image.fromarray(np.dstack([np.full((128, 128, 3), 255.), a]).astype("uint8"), "RGBA").save(OUT/"Glow.png")
print(len(lines), "strands", tall, "px")