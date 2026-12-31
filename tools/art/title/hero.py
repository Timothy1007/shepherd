"""The title hero seen from above. The team's own drawing is bent into the view, never redrawn, so line, paper grain and
face stay the original's. Usage: python hero.py <output folder> [strength 0-1]"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
OUT = Path(sys.argv[1]); K = float(sys.argv[2]) if len(sys.argv) > 2 else 1.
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

def face(kind):
    if not kind: return src
    im = src.copy(); a = np.asarray(im).astype(float)
    for x0, y0, x1, y1 in EYES:
        cx, cy, rx, ry = (x0+x1)/2, (y0+y1)/2, (x1-x0)/2, (y1-y0)/2
        if kind == "Blink":
            # cover the eye with skin taken from just beside it, then close it with the same dark line
            m = Image.new("L", im.size); ImageDraw.Draw(m).ellipse((x0-7, y0-7, x1+7, y1+7), fill=255); m = m.filter(ImageFilter.GaussianBlur(2.5))
            shift = 148 if x0 == EYES[0][0] else 92; im.paste(Image.fromarray(np.roll(a, -shift, 1).astype("uint8"), "RGBA"), (0, 0), m)
            big = Image.new("RGBA", (w*2, h*2)); ImageDraw.Draw(big).arc((2*(cx-rx*1.25), 2*(cy-ry*.55), 2*(cx+rx*1.25), 2*(cy+ry*.35)), 20, 160, fill=INK, width=17); im.alpha_composite(big.resize((w, h), Image.LANCZOS))
        else:
            box = (x0-9, y0-9, x1+10, y1+10); eye = im.crop(box); m = Image.new("L", eye.size); ImageDraw.Draw(m).ellipse((5, 5, eye.width-6, eye.height-6), fill=255)
            eye = eye.resize((int(eye.width*1.22), int(eye.height*1.14)), Image.LANCZOS); m = m.resize(eye.size).filter(ImageFilter.GaussianBlur(1.5)); im.paste(eye, (int(cx-eye.width/2), int(cy-eye.height/2)), m)
    return im
EYES = eyes_of(src); print("eyes", EYES); INK = tuple(np.median(np.asarray(src)[EYES[0][3]-30:EYES[0][3]-15, (EYES[0][0]+EYES[0][2])//2-4:(EYES[0][0]+EYES[0][2])//2+4, :3].reshape(-1, 3), 0).astype(int))+(255,)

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
sx, sy = (u+.5)*w, v*h
def bend(im):
    a = np.asarray(im).astype(float); a[..., :3] *= a[..., 3:]/255
    ok = (sx > 0) & (sx < w-1.01) & (sy > 0) & (sy < h-1.01); i, j = np.where(ok, sy, 0).astype(int), np.where(ok, sx, 0).astype(int); fy, fx = (np.where(ok, sy, 0)-i)[..., None], (np.where(ok, sx, 0)-j)[..., None]
    o = (a[i, j]*(1-fy)*(1-fx)+a[i+1, j]*fy*(1-fx)+a[i, j+1]*(1-fy)*fx+a[i+1, j+1]*fy*fx)*ok[..., None]
    t = np.clip(v, 0, 1)[..., None]; o[..., :3] *= 1-np.clip((t-.5)/.5, 0, 1)*np.array([.20, .26, .12])      # the far end lies deeper
    o[..., :3] = np.where(o[..., 3:] > 0, o[..., :3]*255/np.maximum(o[..., 3:], 1e-6), 0)
    return Image.fromarray(o.clip(0, 255).astype("uint8"), "RGBA").resize((W//2, H//2), Image.LANCZOS)
for kind in ("", "Blink", "Fall"): bend(face(kind)).save(OUT/f"Hero{kind}.png")
base = Image.open(OUT/"Hero.png"); s = Image.new("RGBA", base.size, (5, 3, 16, 255)); s.putalpha(base.getchannel("A").filter(ImageFilter.GaussianBlur(16.))); s.resize((240, 180), Image.LANCZOS).save(OUT/"HeroShade.png")