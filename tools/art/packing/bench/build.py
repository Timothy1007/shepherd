"""Redraws packing-room props at the size they are shown, so every outline has the same weight.

The room used one drawing at many sizes, which made its lines anywhere from 1 to 8 px thick. The hero and Mofu have
soft, coloured lines of 1 to 2 px at 1080p. Props beside them stay close to that; the backdrop has no outline.

Run:  python tools/art/packing/bench/build.py   (needs Pillow, numpy and Microsoft Edge)
"""
import re, subprocess, tempfile
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter

HERE = Path(__file__).resolve().parent
ART = HERE.parent
OUT = HERE.parents[3] / "pet-prototype/Assets/Resources/Cozy/Bench"
EDGE = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
PPU = 148          # pixels per world unit, a little above what 1080p shows (133)
OUTLINE = 3.2      # about 3 px on a 1080p screen, with the lower edge a little heavier
DETAIL = 2.4       # folds, grain and highlights never outweigh the outline
INK = "#32223f"    # dark plum instead of black

# name, source, region in the source's units, size in world units, layer
PIECES = [
    ("Head", "DormantMill", (0, 0, 1600, 699), (13.7, 5.4), "play"),
    ("Wheel", "DormantMill", (0, 700, 440, 440), (4.55, 4.55), "play"),
    ("Stand", "MillMotion", (0, 0, 1040, 1580), (6.05, 8.85), "play"),
    ("Hub", "MillMotion", (1216, 0, 402, 406), (1.05, 1.06), "play"),
    ("TakeUp", "MillMotion", (1226, 420, 388, 176), (1.49, .64), "play"),
    ("Needle", "MillMotion", (1058, 0, 156, 554), (.57, 2.25), "play"),
    ("Foot", "MillMotion", (0, 1600, 1022, 442), (1.53, .65), "play"),
    ("Table", "bench/Table", (0, 0, 1166, 480), (7.875, 3.24), "play"),
    ("StepLow", "bench/StepLow", (0, 0, 383, 204), (2.585, 1.38), "play"),
    ("StepHigh", "bench/StepHigh", (0, 0, 409, 204), (2.765, 1.38), "play"),
    ("StepEast", "bench/StepEast", (0, 0, 272, 204), (1.835, 1.38), "play"),
    ("Cloth", "bench/Cloth", (0, 0, 520, 300), (3.514, 2.027), "play"),
    ("ClothBack", "bench/ClothBack", (0, 0, 420, 46), (2.838, .311), "play"),
    ("StepCloth", "bench/StepCloth", (0, 0, 180, 190), (1.216, 1.284), "play"),
    ("Button", "bench/Button", (0, 0, 60, 60), (.405, .405), "play"),
    ("Bobbin", "bench/Bobbin", (0, 0, 76, 48), (.514, .324), "play"),
    ("Thimble", "bench/Thimble", (0, 0, 56, 58), (.378, .392), "play"),
    ("Drawers", "LoftWorks", (0, 1100, 1440, 620), (7, 2.51), "play"),
    ("Valance", "MillJoinery", (1024, 0, 1024, 744), (10.07, 3.32), "play"),
    ("Pennant", "LoftWorks", (1440, 508, 256, 576), (1.07, 2.06), "play"),
    ("Wrap", "BenchSilhouettes", (1510, 0, 576, 1024), (1.928, 4.49), "play"),
    ("Rolls", "MillStudio", (0, 646, 1024, 846), (6.6, 5.3), "far"),
    ("Spool", "MillJoinery", (1515, 768, 532, 648), (1.3, 1.65), "far"),
]

SCRIPT = """
const dark=c=>{const m=c.match(/[\\d.]+/g); return m && (.3*m[0]+.59*m[1]+.11*m[2])<62;};
const shape=e=>['d','cx','cy','r','rx','ry'].map(k=>e.getAttribute(k)).join();
for(const svg of document.querySelectorAll('svg')){
  const cell=svg.dataset, far=cell.layer=='far', base=Math.sqrt(cell.sx*cell.sy);
  const outline=+cell.outline, detail=+cell.detail, fine=cell.fine=='1';
  if(cell.layer=='near') continue;      // silhouettes keep their shape and are flattened afterwards
  const all=[...svg.querySelectorAll('path,circle,ellipse,rect')];
  const plan=all.map(e=>{ const s=getComputedStyle(e), m=e.closest('defs')?null:e.getCTM();
    const k=m?Math.sqrt(Math.abs(m.a*m.d-m.b*m.c)):base;
    return {e,k,filled:s.fill!='none',line:s.stroke!='none',dark:dark(s.stroke),w:parseFloat(s.strokeWidth)*k,dash:s.strokeDasharray}; });
  plan.forEach((p,i)=>{
    const defs=p.e.closest('defs');
    if(!p.line && !defs) return;
    const set=(w,c)=>{ p.e.style.vectorEffect='non-scaling-stroke'; p.e.style.strokeWidth=w+'px'; if(c) p.e.style.stroke=c;
      if(p.dash!='none') p.e.style.strokeDasharray=p.dash.split(',').map(x=>parseFloat(x)*p.k+'px').join(' '); };
    if(p.filled){
      if(far && p.line && p.dark) p.e.style.stroke='none';
      else set(outline,p.line && p.dark?INK:null);
      return;
    }
    // In a pair the wide dark line under a narrower one is the outline of a thread, so the thread keeps its width.
    const next=plan[i+1], pair=next && !next.filled && shape(next.e)==shape(p.e) && next.w<p.w;
    const thread=w=>w>12?w:Math.min(w,detail);        // wide strokes are drawn shapes, such as a wheel's rim
    if(pair) set(fine?next.w+(far?0:2*Math.min(outline,next.w*.5)):thread(next.w)+(far?0:2*outline),p.dark?INK:null);
    else set(far && p.dark?(fine && p.w>6?p.w:Math.min(p.w,fine?3:5)):thread(p.w),p.dark && !far && p.w<=12?INK:null);
    if(far && !p.dark) p.e.style.opacity=.55;
  });
}
"""

def cell(index, name, source, region, size, layer, top, left=0, ppu=PPU, outline=OUTLINE, fine=0):
    text = (ART / f"{source}.svg").read_text(encoding="utf-8")
    text = re.sub(r"<\?xml.*?\?>", "", text)
    for key in set(re.findall(r'\bid="([^"]+)"', text)):
        text = re.sub(rf'(id="|url\(#|href="#){re.escape(key)}(?=["\)])', rf"\g<1>c{index}_{key}", text)
    head = re.search(r"<svg[^>]*>", text).group(0)
    kept = re.sub(r'\s(width|height|viewBox)="[^"]*"', "", head)[:-1]
    width, height = max(2, round(size[0] * ppu)), max(2, round(size[1] * ppu))
    view = " ".join(map(str, region))
    data = (f'data-layer="{layer}" data-sx="{width / region[2]}" data-sy="{height / region[3]}" '
        f'data-outline="{outline}" data-detail="{min(DETAIL, outline * .75):.2f}" data-fine="{fine}"')
    style = f"position:absolute;left:{left}px;top:{top}px;overflow:hidden"
    new = f'{kept} width="{width}" height="{height}" viewBox="{view}" preserveAspectRatio="none" {data} style="{style}">'
    return text.replace(head, new, 1), width, height

def noise(random, shape, radius):
    """Smooth random field with a spread of one."""
    step = max(1, 2 * radius)
    coarse = random.normal(0, 1, (int(shape[0] / step) + 4, int(shape[1] / step) + 4)).astype("float32")
    box = (1, 1, 1 + shape[1] / step, 1 + shape[0] / step)
    field = np.asarray(Image.fromarray(coarse).resize((shape[1], shape[0]), Image.BICUBIC, box=box)).astype(float)
    return field / max(.3, field.std())

def sample(pixels, x, y):
    """Bilinear lookup of premultiplied pixels. Outside the picture is empty."""
    padded = np.pad(pixels, ((1, 2), (1, 2), (0, 0)))
    x, y = np.clip(x + 1, 0, pixels.shape[1] + 1), np.clip(y + 1, 0, pixels.shape[0] + 1)
    left, top = np.floor(x).astype(int), np.floor(y).astype(int)
    across, down = (x - left)[..., None], (y - top)[..., None]
    upper = padded[top, left] * (1 - across) + padded[top, left + 1] * across
    lower = padded[top + 1, left] * (1 - across) + padded[top + 1, left + 1] * across
    return upper * (1 - down) + lower * down

def by_hand(image, seed, layer, steady=False):
    """Ruler-straight vectors look flat beside the hero. Bend them slightly, weigh the lower line and model the form."""
    random = np.random.default_rng(seed)
    pixels = np.asarray(image).astype(float) / 255
    pixels = np.dstack([pixels[..., :3] * pixels[..., 3:], pixels[..., 3]])
    shape = pixels.shape[:2]
    rows, columns = np.mgrid[:shape[0], :shape[1]].astype(float)
    bend = min(.8 if layer == "far" and steady else 1.7, min(shape) / 150)
    pixels = sample(pixels, columns + bend * noise(random, shape, 26), rows + bend * noise(random, shape, 30))
    alpha = pixels[..., 3]
    body = np.asarray(Image.fromarray((alpha * 255).astype("uint8")).filter(ImageFilter.GaussianBlur(6))).astype(float) / 255
    def moved(x, y):
        return sample(body[..., None], columns + x, rows + y)[..., 0]
    light = 1 - .30 * (1 - moved(5, 9)) + .16 * (1 - moved(-3, -8))
    if steady:      # threads and wires are too thin to have a shaded side
        thick = np.clip((body - .2) / .35, 0, 1)
        light = 1 + (light - 1) * thick * thick * (3 - 2 * thick)
    grain = 1 + (0 if layer == "far" and steady else .024) * noise(random, shape, 1.1) + .030 * noise(random, shape, 13)
    pixels[..., :3] *= (light * grain)[..., None]
    if layer == "play":
        ink = [int(INK[i:i + 2], 16) / 255 for i in (1, 3, 5)]
        under = sample(alpha[..., None], columns - .5, rows - 1.1)[..., 0]
        pixels = np.dstack([pixels[..., k] + (1 - alpha) * under * ink[k] for k in range(3)] + [alpha + (1 - alpha) * under])
    colour = pixels[..., :3] / np.maximum(pixels[..., 3:], 1e-4)
    result = np.dstack([colour, pixels[..., 3]]).clip(0, 1) * 255
    return Image.fromarray(result.round().astype("uint8"), "RGBA")
def main():
    OUT.mkdir(parents=True, exist_ok=True)
    top, body, spots = 0, [], []
    for index, piece in enumerate(PIECES):
        markup, width, height = cell(index, *piece, top)
        body.append(markup)
        spots.append((piece[0], top, width, height))
        top += height + 8
    script = f"const INK='{INK}';{SCRIPT}"
    page = f'<!doctype html><meta charset="utf-8"><body style="margin:0;background:transparent">{"".join(body)}<script>{script}</script>'
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as folder:
        source, shot = Path(folder) / "sheet.html", Path(folder) / "sheet.png"
        source.write_text(page, encoding="utf-8")
        subprocess.run([EDGE, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--force-device-scale-factor=1",
            "--default-background-color=00000000", f"--user-data-dir={folder}/profile", f"--window-size=2100,{top}",
            f"--screenshot={shot}", source.as_uri()], check=True, timeout=60, stderr=subprocess.DEVNULL, stdout=subprocess.DEVNULL)
        sheet = Image.open(shot).convert("RGBA")
        for index, (name, y, width, height) in enumerate(spots):
            by_hand(sheet.crop((0, y, width, y + height)), index, PIECES[index][4]).save(OUT / f"{name}.png", optimize=True)
            print(name, width, height)

if __name__ == "__main__":
    main()