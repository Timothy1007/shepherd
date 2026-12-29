"""Split the flat-coloured Mofu drawings into the patches enclosed by their dark outlines."""
import numpy as np
from PIL import Image


def load(path):
    return np.asarray(Image.open(path).convert("RGBA")).astype(np.float32)


def is_ink(art):
    """Outline pixels: opaque and dark. The palest indigo fill is far brighter than this."""
    return (art[..., 3] > 100) & (art[..., :3].max(axis=2) < 118)


def label(mask):
    """4-connected patches of a boolean mask, by joining the horizontal runs of neighbouring rows."""
    height, width = mask.shape
    ids = np.zeros((height, width), np.int32)
    parent = [0]

    def root(i):
        while parent[i] != i:
            parent[i] = parent[parent[i]]
            i = parent[i]
        return i

    above = []
    for y in range(height):
        edge = np.flatnonzero(np.diff(np.concatenate(([0], mask[y].astype(np.int8), [0]))))
        here = []
        k = 0
        for start, end in zip(edge[::2], edge[1::2]):
            while k < len(above) and above[k][1] <= start:
                k += 1
            mine, j = 0, k
            while j < len(above) and above[j][0] < end:
                other = root(above[j][2])
                if not mine:
                    mine = other
                elif other != mine:
                    parent[other] = mine
                j += 1
            if not mine:
                mine = len(parent)
                parent.append(mine)
            here.append((start, end, mine))
            ids[y, start:end] = mine
        above = here
    flat = np.array([root(i) for i in range(len(parent))])
    return flat[ids]


def near(mask, reach):
    """Grow a mask by a round brush of the given radius."""
    grown = mask.copy()
    size = int(np.ceil(reach))
    height, width = mask.shape
    for dy in range(-size, size + 1):
        for dx in range(-size, size + 1):
            if dx * dx + dy * dy > reach * reach:
                continue
            ys, xs = slice(max(0, dy), height + min(0, dy)), slice(max(0, dx), width + min(0, dx))
            yt, xt = slice(max(0, -dy), height + min(0, -dy)), slice(max(0, -dx), width + min(0, -dx))
            grown[ys, xs] |= mask[yt, xt]
    return grown
