"""Where the review cameras stand and what they look at, read from the game's own code and the model briefs.

The judge needs both to find the floor at the foot of a model. Reading them here means they can't drift apart.
"""
from __future__ import annotations

import json
import re
from functools import lru_cache
from pathlib import Path

import numpy as np

from looks import Box, View

ROOT = Path(__file__).resolve().parents[2]
CODE = ROOT / 'unity/SpaceDragon/Assets/SpaceDragon/Runtime'
GAME = ROOT / 'assets/game/night-shift'
BRIEFS = json.loads((ROOT / 'tools/night_shift/briefs.json').read_text(encoding='utf-8'))
FACING = {'+X': (1, 0, 0), '-X': (-1, 0, 0), '+Z': (0, 0, 1), '-Z': (0, 0, -1)}


def find(pattern: str, file: str) -> re.Match:
    hit = re.search(pattern, (CODE / file).read_text(encoding='utf-8'), re.S)
    if not hit:
        raise LookupError(f'{file} no longer has {pattern}. Point tools/screenshot_judge/views.py at its new place.')
    return hit


def numbers(text: str) -> list[float]:
    return [float(n) for n in re.findall(r'-?\d*\.?\d+', text)]


def foot(slot: str) -> tuple[Box, ...]:
    """What touches the ground: the lowest 6 cm of the model. A mailbox is wide at the top and stands on a small pad."""
    folder = GAME / 'v1' / BRIEFS[slot]['id']
    model, raw = json.loads((folder / 'lod0.gltf').read_text(encoding='utf-8')), (folder / 'lod0.bin').read_bytes()
    points = []
    for part in (p for mesh in model['meshes'] for p in mesh['primitives']):
        numbers_at = model['accessors'][part['attributes']['POSITION']]
        block = model['bufferViews'][numbers_at['bufferView']]
        start = block.get('byteOffset', 0) + numbers_at.get('byteOffset', 0)
        step = block.get('byteStride', 12)
        points.append(np.ndarray((numbers_at['count'], 3), '<f4', raw, start, (step, 4)))
    at = np.concatenate(points)
    low = at[at[:, 1] < at[:, 1].min() + .06]
    (x0, _, z0), (x1, _, z1) = low.min(0), low.max(0)
    # Unity's x runs the other way from glTF's.
    return Box((-(x0 + x1) / 2, 0, (z0 + z1) / 2), (0, 0, 1), (x1 - x0, at[:, 1].max(), z1 - z0)),


@lru_cache(None)
def view(slot: str) -> View | None:
    """The fixed camera for one slot, or None for a slot that has none."""
    brief = BRIEFS.get(slot)
    if not brief:
        return None
    width, depth, height = brief['size']
    if slot.startswith('home.'):
        case = find(rf'bool TryFurnitureView\(.*?case "{re.escape(slot)}":(.*?)return true;', 'ContactHome.Furniture.cs')[1]
        eye, target = (numbers(v) for v in re.findall(r'new Vector3\((.*?)\)', case))
        lens = find(r'void ReviewFurniture\(.*?fieldOfView = ([\d.]+)f;', 'FirstContactExperience.cs')
        places = [brief['anchor']] + ([brief['repeat']] if 'repeat' in brief else [])
        return View(eye, target, float(lens[1]), [Box(at, FACING[brief['forward']], (width, height, depth)) for at in places])
    place = find(rf'\["{re.escape(slot)}"\] = \(new Vector3\((.*?)\), ([\d.]+)f?\)', 'NightShift/SlotPhoto.cs')
    lens = find(r'lens\.fieldOfView = ([\d.]+)f?;', 'NightShift/SlotPhoto.cs')
    target = np.array([0, numbers(place[2])[0], 0])
    boxes = () if slot.startswith('dogfight.') else foot(slot) if brief.get('list') == 'street' else \
        (Box((0, 0, 0), (0, 0, 1), (width, height, depth)),)
    return View(target + numbers(place[1]), target, float(lens[1]), boxes, space=slot.startswith('dogfight.'))
