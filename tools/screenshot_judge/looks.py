"""What the judge measures. Three questions about a picture, or about the part of it that changed, each 0 to 100.

  lighting       How much of it can be seen: neither lost in the dark nor burnt white.
  shadowContact  How much darker the floor is at the foot of things than a step away.
  texture        How much of it shows detail, not one flat color.

Brightness is CIE L*, which runs from 0 (black) to 100 (white) in even steps for the eye.
"""
from __future__ import annotations

import math
from functools import lru_cache
from pathlib import Path

import numpy as np
from PIL import Image

CAPTION_ROWS = .035    # the build stamp along the bottom edge
DARK, BURNT = 4, 97    # L* below which nothing shows on an ordinary screen, and above which it's white
GRAIN = .3             # L* that a 3 x 3 blur takes away before a cell counts as showing detail
CELL = 8               # pixels
LEAST = 40             # cells of picture before a score means anything: one more or less is then half a tie
NEAR, FAR = (0, .05), (.40, 1.0)    # meters of floor from the foot of a model
CURVE = np.array([c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4 for c in np.arange(256) / 255], np.float32)


def load(path: Path) -> np.ndarray:
    """The picture's colors as 0 to 255, without the strip that carries the build stamp."""
    with Image.open(path) as picture:
        rgb = np.asarray(picture.convert('RGB'))
    return rgb[:-max(1, round(rgb.shape[0] * CAPTION_ROWS))]


def light(rgb: np.ndarray) -> np.ndarray:
    """Luminance, 0 to 1."""
    return CURVE[rgb] @ np.array([.2126, .7152, .0722], np.float32)


def lightness(y: np.ndarray) -> np.ndarray:
    return np.where(y > .008856, 116 * np.cbrt(y) - 16, 903.3 * y).astype(np.float32)


def box(x: np.ndarray, down: int, across: int) -> np.ndarray:
    """Average over a small window."""
    p = np.pad(x, ((down + 1, down), (across + 1, across)), mode='edge').astype(np.float64).cumsum(0).cumsum(1)
    a, b = 2 * down + 1, 2 * across + 1
    return ((p[a:, b:] - p[:-a, b:] - p[a:, :-b] + p[:-a, :-b]) / (a * b)).astype(np.float32)


def cells(x: np.ndarray, how) -> np.ndarray:
    h, w = x.shape[0] // CELL, x.shape[1] // CELL
    return how(x[:h * CELL, :w * CELL].reshape(h, CELL, w, CELL).transpose(0, 2, 1, 3).reshape(h, w, -1), axis=2)


def points(share: float) -> float:
    return round(float(min(1, max(0, share))) * 100, 1)


def seen(l: np.ndarray) -> np.ndarray:
    return (l >= DARK) & (l <= BURNT)


def lighting(l: np.ndarray, area: np.ndarray, space=False) -> float | None:
    """Space is meant to be black, so there only a burnt patch counts against the light."""
    part = l[area & (l >= DARK)] if space else l[area]
    return points(seen(part).mean()) if part.size >= LEAST * CELL * CELL else None


def texture(l: np.ndarray, area: np.ndarray, space=False) -> float | None:
    """The share of small squares with detail in them. A black or white square shows none."""
    lit = seen(cells(l, np.mean))
    use = cells(area.astype(np.float32), np.mean) > .5
    if space:
        use &= lit
    if use.sum() < LEAST:
        return None
    return points((lit & (cells(np.abs(l - box(l, 1, 1)), np.median) >= GRAIN))[use].mean())


def pink(rgb: np.ndarray, area: np.ndarray) -> bool:
    """Unity draws a missing material bright pink. Nothing in the game is that color."""
    r, g, b = (rgb[..., i].astype(int) for i in range(3))
    return bool(((r > 225) & (g < 60) & (b > 225))[area].mean() > .01) if area.any() else False


# ---------------------------------------------------------------- the floor around a model whose place is known


def unit(v) -> np.ndarray:
    v = np.asarray(v, float)
    return v / np.linalg.norm(v)


class View:
    """A camera, and the boxes on the floor it looks at. Unity's axes: x right, y up, z forward."""

    def __init__(self, eye, target, fov: float, boxes, space=False):
        self.eye, self.boxes, self.space = np.asarray(eye, float), boxes, space
        self.forward = unit(np.asarray(target, float) - self.eye)
        self.right = unit(np.cross((0, 1, 0), self.forward))
        self.up = np.cross(self.forward, self.right)
        self.zoom = 1 / math.tan(math.radians(fov) / 2)

    def pixel(self, at, size) -> np.ndarray:
        """Where points in the scene land, for a picture `size` = (height, width) that still has its caption."""
        h, w = size
        d = np.asarray(at, float) - self.eye
        z = d @ self.forward
        return np.stack([w / 2 + h / 2 * self.zoom * (d @ self.right) / z, h / 2 - h / 2 * self.zoom * (d @ self.up) / z], -1)

    def rays(self, size, rows) -> np.ndarray:
        h, w = size
        x = (np.arange(w) + .5 - w / 2) / (h / 2 * self.zoom)
        y = (h / 2 - np.arange(rows) - .5) / (h / 2 * self.zoom)
        return self.forward + x[None, :, None] * self.right + y[:, None, None] * self.up


class Box:
    """A model's size on the floor: middle of its foot, the way its front faces, and width, height, depth in meters."""

    def __init__(self, foot, front, size):
        self.foot, self.size = np.asarray(foot, float), size
        self.front = unit(front)
        self.side = np.cross((0, 1, 0), self.front)

    def local(self, at):
        d = np.asarray(at, float) - self.foot
        return d @ self.side, d[..., 1], d @ self.front


def hidden(view: View, points: np.ndarray, box: Box, room=0.) -> np.ndarray:
    """Whether the box, with a little room around it, stands between the eye and a point."""
    a, b = box.local(view.eye), box.local(points)
    low, high = np.zeros(points.shape[:-1]), np.full(points.shape[:-1], .999)
    w, h, d = (n + 2 * room for n in box.size)
    for start, end, least, most in ((a[0], b[0], -w / 2, w / 2), (a[1], b[1], .02, h - room), (a[2], b[2], -d / 2, d / 2)):
        way = end - start
        way = np.where(np.abs(way) < 1e-9, 1e-9, way)
        t0, t1 = (least - start) / way, (most - start) / way
        low, high = np.maximum(low, np.minimum(t0, t1)), np.minimum(high, np.maximum(t0, t1))
    return low < high


@lru_cache(None)
def model(view: View, size, rows) -> np.ndarray:
    """The pixels that can show the model itself, not the floor or the wall behind it."""
    far = view.eye + view.rays(size, rows) * 1000
    return np.logical_or.reduce([hidden(view, far, box, .05) for box in view.boxes])


@lru_cache(None)
def rings(view: View, size, rows):
    """For each side of each box, the pixels that show the floor at its foot and a step away."""
    ray = view.rays(size, rows)
    down = np.where(ray[..., 1] < -1e-4, ray[..., 1], np.nan)
    found = []
    for box in view.boxes:
        floor = view.eye + ray * ((box.foot[1] - view.eye[1]) / down)[..., None]
        clear = ~np.isnan(down)
        for other in view.boxes:
            clear &= ~hidden(view, floor, other)
        across, _, along = box.local(floor)
        w, _, d = box.size
        for out, beside in ((along - d / 2, np.abs(across) < w / 2), (-along - d / 2, np.abs(across) < w / 2),
                            (across - w / 2, np.abs(along) < d / 2), (-across - w / 2, np.abs(along) < d / 2)):
            strip = clear & beside
            found.append((strip & (out >= NEAR[0]) & (out <= NEAR[1]), strip & (out >= FAR[0]) & (out <= FAR[1])))
    return found


def contact(y: np.ndarray, view: View, size) -> float | None:
    """Averaged over the sides whose floor is in the picture and light enough to tell."""
    sides = []
    for near, far in rings(view, size, y.shape[0]):
        if near.sum() < 40 or far.sum() < 80:
            continue
        there = float(np.median(y[far]))
        if lightness(np.float32(there)) < DARK:
            continue
        sides.append(min(1, max(0, 1 - float(np.median(y[near])) / there)))
    return points(float(np.mean(sides))) if sides else None


# ---------------------------------------------------------------- pictures where nobody recorded what stands where


def feet(l: np.ndarray) -> np.ndarray:
    """Long, level edges with something plain below them: where things may stand on a floor, a shelf or a wall."""
    s = box(l, 0, 3)
    step = np.zeros_like(s)
    step[2:-2] = np.abs(s[4:] - s[:-4])
    top = step.copy()
    for k in (1, 2, 3):
        top = np.maximum(top, np.maximum(np.roll(step, k, 0), np.roll(step, -k, 0)))
    edge = (step >= 5) & (step >= top)
    wide = np.maximum(edge, np.maximum(np.roll(edge, 1, 0), np.roll(edge, -1, 0))).astype(np.float32)
    edge &= box(wide, 0, 4) > .99
    edge[-34:] = False
    edge[:4] = False
    return edge


def below(y: np.ndarray, edge: np.ndarray):
    """For each edge, how much darker it is just below than farther down. NaN where that ground isn't plain and lit."""
    r, c = np.nonzero(edge)
    column = np.concatenate([np.zeros((1, y.shape[1])), np.cumsum(y, 0, dtype=np.float64)])
    near = (column[r + 7, c] - column[r + 3, c]) / 4
    far = (column[r + 31, c] - column[r + 19, c]) / 12
    a = (column[r + 25, c] - column[r + 19, c]) / 6
    plain = np.abs(lightness(a.astype(np.float32)) - lightness(((far * 12 - a * 6) / 6).astype(np.float32))) < 3
    good = plain & (lightness(far.astype(np.float32)) >= DARK)
    return r, c, np.where(good, np.clip(1 - near / np.maximum(far, 1e-6), 0, 1), np.nan)


def contact_by_eye(y: np.ndarray, area: np.ndarray, places: np.ndarray | None = None) -> float | None:
    """Without a recorded floor this is a guess, so it's only good for the same shot in two builds."""
    _, _, d = below(y, feet(lightness(y)) & area if places is None else places)
    d = d[~np.isnan(d)]
    return points(float(d.mean())) if d.size >= 200 else None


def shared_feet(a: np.ndarray, b: np.ndarray, area: np.ndarray) -> np.ndarray:
    """Edges that both pictures have in the same place."""
    ea, eb = feet(a), feet(b)
    close = eb | np.roll(eb, 1, 0) | np.roll(eb, -1, 0)
    return ea & close & area


def outlines(l: np.ndarray) -> np.ndarray:
    s = box(l, 1, 1)
    across, down = np.zeros_like(s), np.zeros_like(s)
    across[:, 1:-1] = s[:, 2:] - s[:, :-2]
    down[1:-1] = s[2:] - s[:-2]
    return np.hypot(across, down)


def same_view(a: np.ndarray, b: np.ndarray) -> float:
    """The share of one picture's outlines that the other has in the same place, whichever way round is higher. New light
    or a new model leaves most of them alone, and a picture that went dark still has its last few where they were. A camera
    that moved keeps about half, by chance and because the buttons stay put."""
    def kept(one, two):
        near = two > 4
        near = near | np.roll(near, 1, 0) | np.roll(near, -1, 0) | np.roll(near, 1, 1) | np.roll(near, -1, 1)
        return (near & (one > 8)).sum() / max(1, (one > 8).sum())
    a, b = outlines(a), outlines(b)
    return float(max(kept(a, b), kept(b, a)))
