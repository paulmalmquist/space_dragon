"""The first judge's picture-only measures, kept as they were for the asset workshops.

The helmet and house workshops (tools/helmets/gate.py, tools/houses/gate.py) score their Blender renders with these, and
their floors were set against these numbers. Game screenshots use looks.py, which agrees with the blind votes. These
two call the wrong winner on two of the eight voted pairs.
"""
from __future__ import annotations

from pathlib import Path

import numpy as np
from PIL import Image

MARGIN = 5.0          # points on a 0-100 scale; smaller differences are a tie
CAPTION_ROWS = 0.035  # the build stamp along the bottom edge is ignored

# ---------------------------------------------------------------- pixels


def load(path: Path) -> np.ndarray:
    """Linear-ish luminance and RGB in 0..1, with the caption strip at the bottom cut off."""
    rgb = np.asarray(Image.open(path).convert('RGB'), dtype=np.float32) / 255.0
    cut = max(1, int(round(rgb.shape[0] * CAPTION_ROWS)))
    return rgb[:-cut]


def luma(rgb: np.ndarray) -> np.ndarray:
    return rgb @ np.array([0.2126, 0.7152, 0.0722], dtype=np.float32)


def blur(img: np.ndarray, radius: int) -> np.ndarray:
    """Box blur by summed-area table; good enough for local averages."""
    if radius <= 0:
        return img
    pad = np.pad(img, radius + 1, mode='edge')
    s = pad.cumsum(0).cumsum(1)
    k = 2 * radius + 1
    out = s[k:, k:] - s[:-k, k:] - s[k:, :-k] + s[:-k, :-k]
    h, w = img.shape
    return (out / (k * k))[:h, :w]


def clamp(x: float) -> float:
    return float(max(0.0, min(100.0, x)))


# ---------------------------------------------------------------- the three scores


def lighting(y: np.ndarray, mask: np.ndarray | None = None) -> dict:
    """Good lighting: little burnt-out or crushed area, a full tonal range, and shape in the mid-tones."""
    v = y[mask] if mask is not None else y.ravel()
    clipped = float((v > 0.98).mean())
    crushed = float((v < 0.015).mean())
    lo, hi = np.percentile(v, [5, 95])
    spread = float(hi - lo)
    local = np.abs(y - blur(y, 8))
    shape = float((local[mask] if mask is not None else local).mean())
    score = 100 * min(1.0, spread / 0.55) * 0.45 + 100 * min(1.0, shape / 0.035) * 0.35 \
        + 20 * (1 - min(1.0, (clipped + crushed) / 0.25))
    return {'score': clamp(score), 'clipped': round(clipped, 4), 'crushed': round(crushed, 4),
            'range': round(spread, 3), 'midShape': round(shape, 4)}


def texture(y: np.ndarray, mask: np.ndarray | None = None) -> dict:
    """Fine detail: band-pass energy, minus the share of surfaces that are bald (one flat colour)."""
    fine = np.abs(y - blur(y, 1))
    tile = 12
    h, w = (y.shape[0] // tile) * tile, (y.shape[1] // tile) * tile
    t = fine[:h, :w].reshape(h // tile, tile, w // tile, tile).mean((1, 3))
    lit = blur(y, 6)[:h, :w].reshape(h // tile, tile, w // tile, tile).mean((1, 3))
    use = lit > 0.04  # pitch black reads as bald whatever the art is
    if mask is not None:
        m = mask[:h, :w].reshape(h // tile, tile, w // tile, tile).mean((1, 3)) > 0.5
        use &= m
    if use.sum() < 20:  # too little lit surface to say anything
        return {'score': None, 'detail': None, 'bald': None, 'tiles': int(use.sum())}
    rel = t[use] / np.maximum(lit[use], 0.04)  # detail relative to brightness, so a dark room isn't punished
    bald = float((rel < 0.012).mean())
    detail = float(np.median(rel))
    score = 100 * min(1.0, detail / 0.06) * 0.7 + 30 * (1 - bald)
    return {'score': clamp(score), 'detail': round(detail, 4), 'bald': round(bald, 3), 'tiles': int(use.sum())}


def contact(y: np.ndarray, mask: np.ndarray | None = None, limit: np.ndarray | None = None) -> dict:
    """Shadow contact: under the bottom edge of things, the floor should get darker right at the edge.

    For each column, the lowest strong horizontal edge inside the area is taken as where an object meets
    the floor (for a swap, no lower than the changed pixels reach in that column, so a rug edge below
    the model isn't mistaken for it). Floor brightness 2-10 px below it is compared with 18-40 px below. A grounded object darkens
    the near band (ratio well under 1); a floating one leaves it the same (about 1) or lighter."""
    h, w = y.shape
    gy = np.abs(np.diff(blur(y, 1), axis=0))
    rows = np.arange(h - 1)
    area = mask[:-1] if mask is not None else np.ones_like(gy, dtype=bool)
    strong = gy > 0.04
    strong = strong & np.roll(strong, 1, 1) & np.roll(strong, -1, 1) & area  # an edge, not a speck of grain
    ratios = []
    step = max(1, w // 256)
    for x in range(0, w, step):
        hits = rows[strong[:, x]]
        if limit is not None:
            if limit[x] < 0:
                continue
            hits = hits[hits <= limit[x] + 4]
        if not hits.size:
            continue
        edge = int(hits.max())
        if edge + 40 >= h:
            continue
        near = y[edge + 2: edge + 10, x].mean()
        far = y[edge + 18: edge + 40, x].mean()
        if far < 0.02:
            continue
        ratios.append(near / far)
    if len(ratios) < 8:
        return {'score': None, 'ratio': None, 'columns': len(ratios)}
    r = float(np.median(ratios))
    # 0.6 or darker under the edge scores 100; no darkening (1.0) scores 20; lighter than the floor scores 0.
    score = 100 - (r - 0.6) / 0.4 * 80 if r >= 0.6 else 100
    return {'score': clamp(score), 'ratio': round(r, 3), 'columns': len(ratios)}


def score(path: Path, mask: np.ndarray | None = None, limit: np.ndarray | None = None) -> dict:
    y = luma(load(path))
    return {'lighting': lighting(y, mask), 'shadowContact': contact(y, mask, limit), 'texture': texture(y, mask)}


def changed(a: Path, b: Path) -> tuple[np.ndarray | None, np.ndarray | None]:
    """Where an original and a candidate from the same camera differ, grown a little to take in the floor below,
    and for each column the lowest changed row (-1 where nothing changed)."""
    ya, yb = luma(load(a)), luma(load(b))
    if ya.shape != yb.shape:
        return None, None
    d = blur(np.abs(ya - yb), 2) > 0.035
    if d.mean() < 0.002:
        return None, None
    any_col = d.any(0)
    lowest = np.where(any_col, d.shape[0] - 1 - np.argmax(d[::-1], axis=0), -1)
    rows, cols = np.nonzero(d)
    top, bottom = rows.min(), min(ya.shape[0], rows.max() + 48)
    left, right = max(0, cols.min() - 8), min(ya.shape[1], cols.max() + 9)
    m = np.zeros_like(d)
    m[top:bottom, left:right] = True
    return m, lowest


# ---------------------------------------------------------------- verdicts

CRITERIA = ('lighting', 'shadowContact', 'texture')


def compare(old: dict, new: dict) -> dict:
    out, better, worse = {}, [], []
    for c in CRITERIA:
        a, b = old[c]['score'], new[c]['score']
        if a is None or b is None:
            out[c] = 'unmeasured'
            continue
        d = b - a
        out[c] = 'better' if d > MARGIN else 'worse' if d < -MARGIN else 'tie'
        (better if d > MARGIN else worse if d < -MARGIN else []).append(c)
    if worse and not better:
        verdict = 'LOSES'
    elif better and not worse:
        verdict = 'WINS'
    elif better or worse:
        verdict = 'MIXED'
    else:
        verdict = 'TIE'
    return {'verdict': verdict, 'by': out, 'better': better, 'worse': worse}
