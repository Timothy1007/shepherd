"""Bake Mofu's bodies and one separate tail out of the original drawings.

The original idle, chase and turn drawings grow the tail from the back of the head. Only the rising
pose has it at the hips. So every body loses its painted tail, and the rising pose's tail becomes a
sprite of its own that the game hangs behind the hips and swings.

    python tools/art/mofu/build.py

Reads MofuTurn.png and MofuFlight.png, writes MofuBody.png, MofuPose.png and MofuTail.png next to them.
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

from parts import is_ink, label, load

COZY = Path(__file__).resolve().parents[3] / "pet-prototype/Assets/Resources/Cozy"
INK = np.array([26, 6, 64], np.float32)
CREAM = (254, 222, 184, 255)
INDIGO = (87, 66, 170, 255)

# One point inside every patch of painted tail.
TURN_TAILS = [
    (263, 170), (237, 198), (624, 163), (600, 197), (981, 151), (961, 192), (1336, 137), (1325, 186),
    (278, 524), (244, 561), (249, 587), (638, 521), (609, 561), (610, 585), (990, 521), (965, 581),
    (1357, 500), (1333, 547), (1321, 570),
    (236, 814), (275, 881), (237, 893), (619, 851), (593, 895), (960, 813), (994, 891), (950, 898),
    (1326, 811), (1355, 898), (1315, 904),
]
RISING_TAIL = [(1007, 703), (972, 690)]
FLIGHT_TAILS = RISING_TAIL + [
    (439, 140), (399, 177), (1063, 262), (988, 273), (475, 605), (408, 653), (422, 692),
    (425, 941), (393, 1015), (1048, 958), (1037, 1098), (996, 1078),
]
# Carrying: the belly and legs lie behind the hero's head, only head, wing and paws show in front.
CARRY_HIDDEN = [(277, 1184)]
OUTLINE = 5.0
TAIL_ROOT = (846, 680)


def distance(mask, reach):
    """Distance to the mask in pixels, exact up to reach and reach+1 beyond."""
    far = np.full(mask.shape, reach + 1.0, np.float32)
    size = int(np.ceil(reach))
    height, width = mask.shape
    for dy in range(-size, size + 1):
        for dx in range(-size, size + 1):
            d = (dx * dx + dy * dy) ** 0.5
            if d > reach:
                continue
            to = (slice(max(0, dy), height + min(0, dy)), slice(max(0, dx), width + min(0, dx)))
            frm = (slice(max(0, -dy), height + min(0, -dy)), slice(max(0, -dx), width + min(0, -dx)))
            far[to] = np.where(mask[frm], np.minimum(far[to], d), far[to])
    return far


def patches(art):
    ids = label((art[..., 3] > 100) & ~is_ink(art))
    return ids, np.bincount(ids.ravel())


def at(ids, point):
    found = ids[point[1], point[0]]
    assert found, f"no patch at {point}"
    return found


def split(art, ids, sizes, seeds):
    """Pixels of the seeded patches, and of the rest. Slivers go with the larger patch they touch."""
    taken = np.isin(ids, [at(ids, p) for p in seeds])
    big = np.isin(ids, np.flatnonzero(sizes > 250)) & (ids > 0)
    rest = big & ~taken
    small = (ids > 0) & ~big
    to_taken, to_rest = distance(taken, 9), distance(rest, 9)
    return taken | (small & (to_taken < to_rest)), rest | (small & (to_taken >= to_rest))


def keep(art, wanted, unwanted, clean_seams=False):
    """Drop the unwanted patches but leave a clean outline around the wanted ones."""
    out = art.copy()
    zone = distance(unwanted, 9) <= 9
    edge = distance(wanted, 9)
    cover = np.clip(OUTLINE + 0.5 - edge, 0, 1) * 255
    # Where the unwanted fill met the outline its colour bleeds in, so repaint that rim with ink.
    bleed = zone & ~wanted & ~is_ink(art)
    out[..., :3] = np.where((bleed & (art[..., 3] > 100))[..., None], INK, out[..., :3])
    out[..., 3] = np.where(zone & ~wanted, np.minimum(out[..., 3], cover), out[..., 3])
    # Faint specks far from the drawing are leftovers of the painted background.
    # Loose crumbs of a removed part go too: every drawing hangs together as one large island.
    islands = label(out[..., 3] > 100)
    large = np.isin(islands, np.flatnonzero(np.bincount(islands.ravel()) > 3000)) & (islands > 0)
    out[..., 3] = np.where(distance(large, 3) > 3, 0, out[..., 3])
    if clean_seams:
        # Ink attached to the ear survives island filtering. Only clean the old tail boundary.
        radius = 6
        inside = distance(out[..., 3] < 128, radius) > radius
        rounded = np.clip(radius + 0.5 - distance(inside, radius + 1), 0, 1) * 255
        seam = distance(unwanted, 12) <= 12
        out[..., 3] = np.where(seam, np.minimum(out[..., 3], rounded), out[..., 3])
    return out


def close_root(image):
    """The leg in front left a notch in the root. Fill it with a rounded stump the hips can cover."""
    scale = 4
    stump = Image.new("RGBA", (image.width * scale, image.height * scale), (0, 0, 0, 0))
    fill = stump.copy()
    for layer, radius, colour in ((stump, 27, (26, 6, 64, 255)), (fill, 21, INDIGO)):
        pen = ImageDraw.Draw(layer)
        for step in range(41):
            x, y = 846 + 10 * step / 40, 672 + 32 * step / 40
            pen.ellipse([v * scale for v in (x - radius, y - radius, x + radius, y + radius)], fill=colour)
    stump = stump.resize(image.size, Image.LANCZOS)
    stump.alpha_composite(image)
    stump.alpha_composite(fill.resize(image.size, Image.LANCZOS))
    return stump


def picture(art):
    return Image.fromarray(np.clip(art, 0, 255).astype(np.uint8), "RGBA")


def worried(image, cover, mouth):
    """Paint over an open smile and draw a small worried mouth instead."""
    scale = 6
    left, top, right, bottom = cover
    patch = Image.new("RGBA", ((right - left) * scale, (bottom - top) * scale), (0, 0, 0, 0))
    pen = ImageDraw.Draw(patch)
    pen.ellipse((0, 0, patch.width - 1, patch.height - 1), fill=CREAM)
    x, y, w, h = [v * scale for v in (mouth[0] - left, mouth[1] - top, mouth[2], mouth[3])]
    pen.arc((x - w / 2, y, x + w / 2, y + h * 2), 200, 340, fill=(26, 6, 64, 255), width=int(3.4 * scale))
    image.alpha_composite(patch.resize((right - left, bottom - top), Image.LANCZOS), (left, top))


def main():
    turn = load(COZY / "MofuTurn.png")
    ids, sizes = patches(turn)
    tail, body = split(turn, ids, sizes, TURN_TAILS)
    picture(keep(turn, body, tail, clean_seams=True)).save(COZY / "MofuBody.png", optimize=True)

    flight = load(COZY / "MofuFlight.png")
    ids, sizes = patches(flight)
    tail, body = split(flight, ids, sizes, FLIGHT_TAILS + CARRY_HIDDEN)
    pose = picture(keep(flight, body, tail, clean_seams=True))
    worried(pose, (164, 253, 204, 287), (184, 264, 17, 7))
    worried(pose, (752, 220, 790, 252), (770, 231, 17, 7))
    pose.save(COZY / "MofuPose.png", optimize=True)

    tail, body = split(flight, ids, sizes, RISING_TAIL)
    # The root sits in the middle of a square, so the tail can swing right round without being clipped.
    x, y = TAIL_ROOT
    close_root(picture(keep(flight, tail, body))).crop((x - 320, y - 320, x + 320, y + 320)) \
        .save(COZY / "MofuTail.png", optimize=True)


if __name__ == "__main__":
    main()
