"""Redraws every other drawing of the packing room, each at the size it is shown and in the manner of its layer.

  play  things the hero can touch or stand beside: one soft plum outline, modelled form, uneven edges
  far   backdrop: tone only, no outline
  near  in front of the hero: plain dark silhouettes

The room reports what it draws (GiftShelfStudy.Redraw.cs, ArtRequests). That list is room.txt:
atlas, region in ten-thousandths from the top left, shown size in centimetres, layer.

Run:  python tools/art/packing/bench/room.py
"""
import subprocess, tempfile, re
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter
import build

OUT = build.OUT.parent / "Room"
COZY = build.OUT.parent
SHEET, GAP = 2048, 12
# Silhouettes are shown slightly soft and the backdrop has no lines, so neither needs the full resolution.
SCALE = {"play": build.PPU, "far": 104, "near": 74}
NEAR_BASE = np.array([.40, .34, .52])

def units(source):
    head = re.search(r"<svg[^>]*>", (build.ART / f"{source}.svg").read_text(encoding="utf-8")).group(0)
    box = re.search(r'viewBox="([^"]+)"', head)
    if box: return [float(v) for v in box.group(1).split()]
    return [0, 0] + [float(re.search(rf'\s{side}="([\d.]+)', head).group(1)) for side in ("width", "height")]

def pack(items):
    """Shelf packing, tallest first. Returns the number of sheets."""
    sheet = x = y = row = 0
    for item in sorted(items, key=lambda i: (i["layer"], -i["h"], i["key"])):
        if x + item["w"] > SHEET: x, y, row = 0, y + row + GAP, 0
        if y + item["h"] > SHEET: sheet, x, y, row = sheet + 1, 0, 0, 0
        item.update(sheet=sheet, x=x, y=y)
        x, row = x + item["w"] + GAP, max(row, item["h"])
    return sheet + 1

def flatten(image):
    """One dark tone for everything close to the lens. The drawing inside is only just visible."""
    pixels = np.asarray(image).astype(float) / 255
    tone = pixels[..., :3] @ [.3, .59, .11]
    solid = pixels[..., 3] > .5
    middle = tone[solid].mean() if solid.any() else .3
    pixels[..., :3] = NEAR_BASE * (1 + .55 * np.clip((tone - middle) / .3, -1, 1))[..., None]
    return Image.fromarray((pixels.clip(0, 1) * 255).round().astype("uint8"), "RGBA")

def draw(job):
    number, items = job
    body = []
    for item in items:
        markup, _, _ = build.cell(item["index"], "", item["source"], item["region"], item["size"], item["layer"],
            item["y"], item["x"], item["ppu"], item["outline"], 1)
        # The shown size is rounded to the packed cell.
        body.append(markup)
    script = f"const INK='{build.INK}';{build.SCRIPT}"
    page = f'<!doctype html><meta charset="utf-8"><body style="margin:0;background:transparent">{"".join(body)}<script>{script}</script>'
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as folder:
        source, shot = Path(folder) / "sheet.html", Path(folder) / "sheet.png"
        source.write_text(page, encoding="utf-8")
        subprocess.run([build.EDGE, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--force-device-scale-factor=1",
            "--default-background-color=00000000", f"--user-data-dir={folder}/profile", f"--window-size={SHEET},{SHEET}",
            f"--screenshot={shot}", source.as_uri()], check=True, timeout=90, stderr=subprocess.DEVNULL, stdout=subprocess.DEVNULL)
        sheet = Image.open(shot).convert("RGBA")
        sheet.load()
    done = Image.new("RGBA", (SHEET, SHEET))
    for item in items:
        x, y = item["x"], item["y"]
        art = build.by_hand(sheet.crop((x, y, x + item["w"], y + item["h"])), item["index"], item["layer"], True)
        done.paste(flatten(art) if item["layer"] == "near" else art, (x, y))
    used = max(i["y"] + i["h"] for i in items)
    done.crop((0, 0, SHEET, min(SHEET, (used + 3) // 4 * 4))).save(OUT / f"Room{number}.png", optimize=True)
    return number

def backdrop(name):
    """The painted wall behind everything has thin dark lines. Close them, so that only tone is left."""
    image = Image.open(COZY / f"{name}.png").convert("RGB")
    image.filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.MinFilter(7)).filter(ImageFilter.MedianFilter(5)).save(
        OUT / f"Room{name}.png", optimize=True)
    return image.size

def main():
    OUT.mkdir(parents=True, exist_ok=True)
    items, index, kept = [], [], []
    keys = sorted(set((build.HERE / "room.txt").read_text(encoding="utf-8").split("\n")) - {""})
    for number, key in enumerate(keys):
        source, *numbers, layer = key.split()
        x, y, w, h, wide, tall = map(int, numbers)
        if source == "ParcelLoft":
            index.append(f"{key} = Room{source} 0 0 {' '.join(map(str, backdrop(source)))}")
            continue
        if not (build.ART / f"{source}.svg").exists():
            kept.append(key)
            continue
        box = units(source)
        region = (box[0] + x / 1e4 * box[2], box[1] + y / 1e4 * box[3], w / 1e4 * box[2], h / 1e4 * box[3])
        ppu = min(SCALE[layer], (SHEET - 4) * 100 / max(wide, tall))
        small = min(wide, tall) / 100 * build.PPU
        item = dict(key=key, index=number, source=source, region=region, size=(wide / 100, tall / 100), layer=layer, ppu=ppu,
            outline=round(build.OUTLINE * min(1, max(.5, (small / 90) ** .5)) * ppu / build.PPU, 2))
        item.update(w=max(2, round(wide / 100 * ppu)), h=max(2, round(tall / 100 * ppu)))
        items.append(item)
    sheets = pack(items)
    with ProcessPoolExecutor(4) as pool:
        list(pool.map(draw, [(n, [i for i in items if i["sheet"] == n]) for n in range(sheets)]))
    index += [f"{i['key']} = Room{i['sheet']} {i['x']} {i['y']} {i['w']} {i['h']}" for i in items]
    (OUT / "Index.txt").write_text("\n".join(sorted(index)) + "\n", encoding="utf-8", newline="\n")
    print(sheets, "sheets,", len(items), "drawings; kept as they are:", kept)

if __name__ == "__main__":
    main()