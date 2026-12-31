"""The title hero seen from above. The team's own drawing is bent into the view, never redrawn, so line, paper grain and
face stay the original's. Usage: python hero.py <output folder> [strength 0-1]"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
OUT = Path(sys.argv[1]); K = float(sys.argv[2]) if len(sys.argv) > 2 else .6
W, H = 960*2, 720*2
src = Image.open(Path(__file__).resolve().parents[3]/"pet-prototype/Assets/Resources/Cozy/SidePillow.png").convert("RGBA")
src = src.crop(src.getchannel("A").getbbox()).transpose(Image.FLIP_LEFT_RIGHT); w, h = src.size

def eyes_of(im):
    """Both eyes as boxes, found by their darkness inside the face."""
    a = np.asarray(im).astype(int); yy, xx = np.mgrid[:h, :w]
    dark = (a[..., :3].sum(2) < 230) & (a[..., 3] > 200) & (yy > h*.2) & (yy < h*.46) & (xx > w*.03) & (xx < w*.36)
    cols = np.where(dark.sum(0) > h*.012)[0]; parts = np.split(cols, np.where(np.diff(cols) > w*.012)[0]+1)
    parts = sorted(sorted(parts, key=len)[-2:], key=lambda p: p[0]); out = []
    for p in parts:
        rows = np.where(dark[:, p[0]:p[-1]+1].sum(1) > 2)[0]; out.append((int(p[0]), int(rows[0]), int(p[-1]), int(rows[-1])))
    return out

# --- turned to face us. The drawing is a three-quarter view, so its complete side is levelled and mirrored, and the face,
# also mirrored from its complete side, goes in the middle. Every stroke is still the original's.
AXIS, LEVEL, FACE, APART = .42, .21, 1.24, .165
pre = np.asarray(src).astype(float); pre[..., :3] *= pre[..., 3:]/255
def take(a, y, x):
    ok = (x >= 0) & (x < a.shape[1]-1.01) & (y >= 0) & (y < a.shape[0]-1.01); x, y = np.where(ok, x, 0), np.where(ok, y, 0)
    i, j = y.astype(int), x.astype(int); fy, fx = (y-i)[..., None], (x-j)[..., None]
    return (a[i, j]*(1-fy)*(1-fx)+a[i+1, j]*fy*(1-fx)+a[i, j+1]*(1-fy)*fx+a[i+1, j+1]*fy*fx)*ok[..., None]
def solid(a):
    a = a.copy(); a[..., :3] = a[..., :3]*255/np.maximum(a[..., 3:], 1e-6); return Image.fromarray(a.clip(0, 255).astype("uint8"), "RGBA")
yy, xx = np.mgrid[:h, :w]; rgb = np.asarray(src).astype(int)
cream = (rgb[..., 0] > 225) & (rgb[..., 1] > 185) & (rgb[..., 2] > 140) & (yy > h*.15) & (yy < h*.52) & (xx < w*.52)
ys, xs = np.where(np.asarray(Image.fromarray((cream*255).astype("uint8")).filter(ImageFilter.MinFilter(9)).filter(ImageFilter.MaxFilter(9))) > 0)
fx0, fx1, fy0, fy1 = xs.min(), xs.max(), ys.min(), ys.max(); mid = (fx0+fx1)/2; print("face", fx0, fx1, fy0, fy1)
ax = AXIS*w; half = 690; top = int(LEVEL*(w-ax)*.6)+4; NW, NH = half*2, h+top
gy, gx = np.mgrid[:NH, :NW].astype(float); gx += 9*np.sin(gy/230+.6); side = gx-half; gy -= .022*side*np.clip(1-gy/700, 0, 1)      # nobody sits perfectly even
# facing us the belly is broader and the sleeves nearer to it than in the turned drawing
at = np.arange(0, 900.); reach = np.interp(at, [0, 168, 388, 632, 900], [0, 156, 403, 710, 978]); pad = np.r_[-reach[60:0:-1], reach, np.full(60, reach[-1])]
reach = np.convolve(pad, np.hanning(91)/np.hanning(91).sum(), "same")[60:-60]; away = np.interp(np.abs(side), at, reach)
level = LEVEL*(1-.62*np.clip((gy-top-h*.35)/(h*.5), 0, 1))
base = solid(take(pre, gy-top+level*away, ax+away))
# the face layer: clean skin and its thin line
rx, ry = (fx1-fx0)/2*FACE, (fy1-fy0)/2*1.06; cy0 = (fy0+fy1)/2; cy = cy0+top-LEVEL*.55*(mid-ax)-6
skin = solid(take(pre, (gy-cy)*.62+cy0+6, mid+6+np.abs(side)*.46)); LINE = (128, 40, 92, 255)
def oval(grow, dy=0., soft=1.2):
    m = Image.new("L", (NW*2, NH*2)); ImageDraw.Draw(m).ellipse((2*(half-rx-grow), 2*(cy-ry-grow+dy), 2*(half+rx+grow), 2*(cy+ry+grow+dy)), fill=255)
    return m.resize((NW, NH), Image.LANCZOS).filter(ImageFilter.GaussianBlur(soft))
def fill(m, colour, strength=1.):
    l = Image.new("RGBA", (NW, NH), colour); l.putalpha(m.point(lambda q: int(q*strength))); return l
front = base.copy(); shade = np.minimum(np.asarray(oval(2, 26, 9)), np.asarray(base.getchannel("A")))
front.alpha_composite(fill(Image.fromarray(shade), (160, 45, 100, 255), .42)); front.alpha_composite(fill(oval(5), LINE))
skin.putalpha(oval(0)); front.alpha_composite(skin)
low = np.clip(np.asarray(oval(0)).astype(int)-np.asarray(oval(0, -20, 5)), 0, 255).astype("uint8"); front.alpha_composite(fill(Image.fromarray(low), (214, 160, 146, 255), .55))
x0, y0, x1, y1 = EYES = eyes_of(src)[1]; INK = tuple(int(q) for q in np.median(rgb[y1-30:y1-15, (x0+x1)//2-4:(x0+x1)//2+4, :3].reshape(-1, 3), 0))+(255,)
def face(kind):
    im = front.copy(); grow = {"": (1.12, 1.08), "Blink": (1, 1), "Fall": (1.36, 1.22)}[kind]
    for s in (-1, 1):
        ex, ey = half+s*APART*(fx1-fx0)*FACE, cy+.005*h
        if kind == "Blink":
            r = (x1-x0)*.72; big = Image.new("RGBA", (NW*2, NH*2)); ImageDraw.Draw(big).arc((2*(ex-r), 2*(ey-r*1.25), 2*(ex+r), 2*(ey+r*.75)), 20, 160, fill=INK, width=17); im.alpha_composite(big.resize((NW, NH), Image.LANCZOS)); continue
        eye = src.crop((x0-9, y0-9, x1+10, y1+10)); a = np.asarray(eye).astype(float); lum = a[..., :3].sum(2)
        q = Image.new("L", eye.size); ImageDraw.Draw(q).ellipse((6, 6, eye.width-7, eye.height-7), fill=255)
        size = (int(eye.width*grow[0]), int(eye.height*grow[1])); im.paste(eye.resize(size, Image.LANCZOS), (int(ex-size[0]/2), int(ey-size[1]/2)), q.filter(ImageFilter.GaussianBlur(1.5)).resize(size))
    return im
# How much of the picture each band of the drawing takes. From above the crown opens up, the face tips back and the body shortens.
V = np.array([0, .07, .13, .20, .44, .52, .75, 1.]); rate = 1+K*(np.array([1.05, 1.5, 1.75, .92, .74, .60, .52])-1)
Y = np.r_[0, np.cumsum(np.diff(V)*rate)]; fine = np.linspace(0, 1, 400); warped = np.interp(fine, V, Y)
kernel = np.hanning(41); kernel /= kernel.sum(); pad = np.r_[2*warped[0]-warped[20:0:-1], warped, 2*warped[-1]-warped[-2:-22:-1]]; warped = np.convolve(pad, kernel, "valid"); warped = (warped-warped[0]); tall = warped[-1]
unit = H*.90/(tall+.07*K)
yy, xx = np.mgrid[:H, :W].astype(float); y = (yy-H*.045)/unit; x = (xx-W/2)/unit

v = np.interp(y, warped, fine, left=-1, right=2)
for _ in range(6):                                   # the hem bows towards the viewer and the crown bows away
    u = x/(1+K*(.30-.50*np.clip(v, 0, 1)))
    bow = K*(.07*np.clip(v, 0, 1)**2*(1-(u/.5)**2)-.02*(1-np.clip(v, 0, 1))**2*(1-(u/.5)**2))
    v = np.interp(y-bow, warped, fine, left=-1, right=2)
sx, sy = u*h+NW/2, v*NH
def bend(im):
    a = np.asarray(im).astype(float); a[..., :3] *= a[..., 3:]/255
    ok = (sx > 0) & (sx < NW-1.01) & (sy > 0) & (sy < NH-1.01); i, j = np.where(ok, sy, 0).astype(int), np.where(ok, sx, 0).astype(int); fy, fx = (np.where(ok, sy, 0)-i)[..., None], (np.where(ok, sx, 0)-j)[..., None]
    o = (a[i, j]*(1-fy)*(1-fx)+a[i+1, j]*fy*(1-fx)+a[i, j+1]*(1-fy)*fx+a[i+1, j+1]*fy*fx)*ok[..., None]
    t = np.clip(v, 0, 1)[..., None]; o[..., :3] *= 1-np.clip((t-.5)/.5, 0, 1)*np.array([.20, .26, .12])      # the far end lies deeper
    o[..., :3] = np.where(o[..., 3:] > 0, o[..., :3]*255/np.maximum(o[..., 3:], 1e-6), 0)
    return Image.fromarray(o.clip(0, 255).astype("uint8"), "RGBA").resize((W//2, H//2), Image.LANCZOS)
for kind in ("", "Blink", "Fall"): bend(face(kind)).save(OUT/f"Hero{kind}.png")
base = Image.open(OUT/"Hero.png"); s = Image.new("RGBA", base.size, (5, 3, 16, 255)); s.putalpha(base.getchannel("A").filter(ImageFilter.GaussianBlur(16.))); s.resize((240, 180), Image.LANCZOS).save(OUT/"HeroShade.png")