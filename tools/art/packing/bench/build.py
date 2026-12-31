"""Redraws packing-room props at the size they are shown, so every outline has the same weight.

The room used one drawing at many sizes, which made its lines anywhere from 1 to 8 px thick. The hero and Mofu have
soft, coloured lines of about 2 px at 1080p. Everything beside them now follows that; the backdrop has no outline.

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
OUTLINE = 2.4      # about 2 px on a 1080p screen
DETAIL = 2.0       # folds, grain and highlights never outweigh the outline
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
    ("Drawers", "LoftWorks", (0, 1100, 1440, 620), (7, 2.51), "play"),
    ("Valance", "MillJoinery", (1024, 0, 1024, 744), (10.07, 3.32), "play"),
    ("Pennant", "LoftWorks", (1440, 508, 256, 576), (1.07, 2.06), "play"),
    ("Wrap", "BenchSilhouettes", (1550, 0, 496, 1024), (1.66, 4.49), "play"),
    ("Rolls", "MillStudio", (0, 646, 1024, 846), (6.6, 5.3), "far"),
    ("Spool", "MillJoinery", (1515, 768, 532, 648), (1.3, 1.65), "far"),
]

SCRIPT = """
const dark=c=>{const m=c.match(/[\\d.]+/g); return m && (.3*m[0]+.59*m[1]+.11*m[2])<62;};
const shape=e=>['d','cx','cy','r','rx','ry'].map(k=>e.getAttribute(k)).join();
for(const svg of document.querySelectorAll('svg')){
  const cell=svg.dataset, far=cell.layer=='far', base=Math.sqrt(cell.sx*cell.sy);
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
      else set(OUTLINE,p.line && p.dark?INK:null);
      return;
    }
    const next=plan[i+1], pair=next && !next.filled && shape(next.e)==shape(p.e) && next.w<p.w;
    const thread=w=>w>12?w:Math.min(w,DETAIL);        // wide strokes are drawn shapes, such as a wheel's rim
    if(pair) set(thread(next.w)+(far?0:2*OUTLINE),p.dark?INK:null);
    else set(far && p.dark?Math.min(p.w,5):thread(p.w),p.dark && !far && p.w<=12?INK:null);
    if(far && !p.dark) p.e.style.opacity=.55;
  });
}
"""

def cell(index, name, source, region, size, layer, top):
    text = (ART / f"{source}.svg").read_text(encoding="utf-8")
    text = re.sub(r"<\?xml.*?\?>", "", text)
    for key in set(re.findall(r'\bid="([^"]+)"', text)):
        text = re.sub(rf'(id="|url\(#|href="#){re.escape(key)}(?=["\)])', rf"\g<1>c{index}_{key}", text)
    head = re.search(r"<svg[^>]*>", text).group(0)
    kept = re.sub(r'\s(width|height|viewBox)="[^"]*"', "", head)[:-1]
    width, height = round(size[0] * PPU), round(size[1] * PPU)
    view = " ".join(map(str, region))
    data = f'data-layer="{layer}" data-sx="{width / region[2]}" data-sy="{height / region[3]}"'
    style = f"position:absolute;left:0;top:{top}px;overflow:hidden"
    new = f'{kept} width="{width}" height="{height}" viewBox="{view}" preserveAspectRatio="none" {data} style="{style}">'
    return text.replace(head, new, 1), width, height

def felt(image, seed):
    """The hero is painted with a soft cloth grain. A trace of it keeps flat fills from looking cut out."""
    pixels = np.asarray(image).astype(float)
    noise = np.random.default_rng(seed).normal(128, 60, (image.height, image.width)).clip(0, 255).astype("uint8")
    fine = np.asarray(Image.fromarray(noise).filter(ImageFilter.GaussianBlur(1.1))).astype(float) - 128
    broad = np.asarray(Image.fromarray(noise).filter(ImageFilter.GaussianBlur(9))).astype(float) - 128
    grain = 1 + .035 * fine / max(1, fine.std()) * .7 + .014 * broad / max(1, broad.std())
    pixels[..., :3] = (pixels[..., :3] * grain[..., None]).clip(0, 255)
    return Image.fromarray(pixels.astype("uint8"), "RGBA")

def main():
    OUT.mkdir(parents=True, exist_ok=True)
    top, body, spots = 0, [], []
    for index, piece in enumerate(PIECES):
        markup, width, height = cell(index, *piece, top)
        body.append(markup)
        spots.append((piece[0], top, width, height))
        top += height + 8
    script = f"const OUTLINE={OUTLINE},DETAIL={DETAIL},INK='{INK}';{SCRIPT}"
    page = f'<!doctype html><meta charset="utf-8"><body style="margin:0;background:transparent">{"".join(body)}<script>{script}</script>'
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as folder:
        source, shot = Path(folder) / "sheet.html", Path(folder) / "sheet.png"
        source.write_text(page, encoding="utf-8")
        subprocess.run([EDGE, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--force-device-scale-factor=1",
            "--default-background-color=00000000", f"--user-data-dir={folder}/profile", f"--window-size=2100,{top}",
            f"--screenshot={shot}", source.as_uri()], check=True, timeout=60, stderr=subprocess.DEVNULL, stdout=subprocess.DEVNULL)
        sheet = Image.open(shot).convert("RGBA")
        for index, (name, y, width, height) in enumerate(spots):
            felt(sheet.crop((0, y, width, y + height)), index).save(OUT / f"{name}.png", optimize=True)
            print(name, width, height)

if __name__ == "__main__":
    main()