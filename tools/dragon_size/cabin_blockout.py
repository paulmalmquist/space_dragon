#!/usr/bin/env python3
"""Blockout of the cabin inside the dragon (DR-02), built from spec.json.

Writes a grey-box glTF model and a layout measured back from that model's own
vertices, so tools/dragon_size/check.py --layout tests the built cabin and not
the numbers it was built from. Standard library only, so it runs anywhere.

Frame: metres, x across (0 = centre line), y up (0 = cabin floor), z back from
the brow window (0 = window), the same frame as spec.json. Every node sits at
the origin with its vertices in that frame, so a bounding box is the part.

The model is rebuilt byte for byte from the spec, so Git keeps only the measured
layout and the floor plan; the .glb is ignored (it would otherwise go to Git LFS).

Usage:
  python3 tools/dragon_size/cabin_blockout.py            # rebuild the model, layout and plan
  python3 tools/dragon_size/cabin_blockout.py --check    # fail if the committed layout or plan is stale
"""
from __future__ import annotations

import argparse
import json
import math
import struct
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SPEC = Path(__file__).with_name("spec.json")
OUT = ROOT / "assets/game/dragon_cabin/v1"
GLB = OUT / "cabin-blockout.glb"
LAYOUT = OUT / "cabin-layout.json"
PLAN = OUT / "cabin-plan.svg"

WALL = 0.15  # shell thickness of the side, front and back walls

# Grey-box colours, linear RGB. Kept plain on purpose: this is for size, not looks.
COLOURS = {
    "shell": (0.32, 0.34, 0.37),
    "floor": (0.18, 0.19, 0.21),
    "seat": (0.55, 0.42, 0.25),
    "core": (0.35, 0.75, 0.95),
    "panel": (0.20, 0.55, 0.40),
    "galley": (0.70, 0.70, 0.66),
    "hatch": (0.90, 0.60, 0.15),
    "window": (0.55, 0.70, 0.85),
}


# ---------------------------------------------------------------- geometry

def box(x0, x1, y0, y1, z0, z1):
    """Twelve triangles, outward faces, flat normals (each face has its own vertices)."""
    p = [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
         (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]
    faces = [((0, 3, 2, 1), (0, 0, -1)), ((4, 5, 6, 7), (0, 0, 1)), ((0, 4, 7, 3), (-1, 0, 0)),
             ((1, 2, 6, 5), (1, 0, 0)), ((0, 1, 5, 4), (0, -1, 0)), ((3, 7, 6, 2), (0, 1, 0))]
    return quads([[p[i] for i in f] for f, _ in faces])


def quads(polys):
    """Polygons (as vertex lists, counter-clockwise seen from outside) to a flat-shaded mesh."""
    verts, norms, idx = [], [], []
    for poly in polys:
        a, b, c = poly[0], poly[1], poly[2]
        u = [b[i] - a[i] for i in range(3)]
        v = [c[i] - a[i] for i in range(3)]
        n = (u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0])
        ln = math.sqrt(sum(t * t for t in n)) or 1.0
        n = tuple(t / ln for t in n)
        base = len(verts)
        verts.extend(poly)
        norms.extend([n] * len(poly))
        for k in range(1, len(poly) - 1):
            idx.extend((base, base + k, base + k + 1))
    return verts, norms, idx


def merge(*meshes):
    verts, norms, idx = [], [], []
    for v, n, i in meshes:
        base = len(verts)
        verts.extend(v)
        norms.extend(n)
        idx.extend(j + base for j in i)
    return verts, norms, idx


def cylinder(cx, cz, r, y0, y1, sides=24):
    ring = [(cx + r * math.cos(2 * math.pi * k / sides), cz + r * math.sin(2 * math.pi * k / sides)) for k in range(sides)]
    polys = []
    for k in range(sides):
        (ax, az), (bx, bz) = ring[k], ring[(k + 1) % sides]
        polys.append([(ax, y0, az), (ax, y1, az), (bx, y1, bz), (bx, y0, bz)])
    polys.append([(x, y1, z) for x, z in ring])
    polys.append([(x, y0, z) for x, z in reversed(ring)])
    return quads(polys)


def sphere(cx, cy, cz, r, rings=12, sides=24):
    polys = []
    for a in range(rings):
        t0, t1 = math.pi * a / rings, math.pi * (a + 1) / rings
        for b in range(sides):
            p0, p1 = 2 * math.pi * b / sides, 2 * math.pi * (b + 1) / sides

            def pt(t, p):
                return (cx + r * math.sin(t) * math.cos(p), cy + r * math.cos(t), cz + r * math.sin(t) * math.sin(p))
            q = [pt(t0, p0), pt(t0, p1), pt(t1, p1), pt(t1, p0)]
            polys.append(q[:3] if a == rings - 1 else q[1:] if a == 0 else q)
    return quads(polys)


def roof_profile(cab):
    """Cross-section of the ceiling's underside, from the left wall to the right: flat over the aisle, sloping to the sides."""
    hw, ha = cab["width"] / 2, cab["aisle_width"] / 2
    return [(-hw, cab["side_headroom"]), (-ha, cab["centre_headroom"]), (ha, cab["centre_headroom"]), (hw, cab["side_headroom"])]


def roof(cab):
    prof, t, L = roof_profile(cab), cab["roof_thickness"], cab["length"]
    polys = []
    for (x0, y0), (x1, y1) in zip(prof, prof[1:]):
        polys.append([(x0, y0, 0), (x1, y1, 0), (x1, y1, L), (x0, y0, L)])          # underside, faces down
        polys.append([(x0, y0 + t, 0), (x0, y0 + t, L), (x1, y1 + t, L), (x1, y1 + t, 0)])  # top
        polys.append([(x0, y0, 0), (x0, y0 + t, 0), (x1, y1 + t, 0), (x1, y1, 0)])   # front edge
        polys.append([(x0, y0, L), (x1, y1, L), (x1, y1 + t, L), (x0, y0 + t, L)])   # back edge
    return quads(polys)


def build(spec):
    """Named parts of the blockout: (node name, colour key, mesh)."""
    cab = spec["cabin"]
    hw, L, ft = cab["width"] / 2, cab["length"], cab["floor_thickness"]
    side, top = cab["side_headroom"], cab["centre_headroom"] + cab["roof_thickness"]
    h = cab["hatch"]
    hx0, hx1, hz0, hz1 = h["x"] - h["size"] / 2, h["x"] + h["size"] / 2, h["z"] - h["size"] / 2, h["z"] + h["size"] / 2
    parts = []

    # Floor in four pieces round the hatch opening, so the hole is real.
    parts.append(("Floor", "floor", merge(
        box(-hw, hw, -ft, 0, 0, hz0), box(-hw, hw, -ft, 0, hz1, L),
        box(-hw, hx0, -ft, 0, hz0, hz1), box(hx1, hw, -ft, 0, hz0, hz1))))
    parts.append(("Hatch rim", "hatch", merge(
        box(hx0 - 0.05, hx1 + 0.05, 0, 0.03, hz0 - 0.05, hz0), box(hx0 - 0.05, hx1 + 0.05, 0, 0.03, hz1, hz1 + 0.05),
        box(hx0 - 0.05, hx0, 0, 0.03, hz0, hz1), box(hx1, hx1 + 0.05, 0, 0.03, hz0, hz1))))
    parts.append(("Wall left", "shell", box(-hw - WALL, -hw, -ft, side, 0, L)))
    parts.append(("Wall right", "shell", box(hw, hw + WALL, -ft, side, 0, L)))
    parts.append(("Wall back", "shell", box(-hw - WALL, hw + WALL, -ft, top, L, L + WALL)))
    parts.append(("Roof", "shell", roof(cab)))
    # Brow window: a sill and two pillars round a glass pane that fills the front.
    parts.append(("Window frame", "shell", merge(
        box(-hw - WALL, hw + WALL, -ft, 0.9, -WALL, 0),
        box(-hw - WALL, -hw + 0.2, 0.9, top, -WALL, 0), box(hw - 0.2, hw + WALL, 0.9, top, -WALL, 0))))
    parts.append(("Window glass", "window", box(-hw + 0.2, hw - 0.2, 0.9, cab["side_headroom"], -0.06, -0.04)))

    sw, sd = cab["seat_width"], cab["seat_depth"]
    for s in cab["seats"]:
        x0, x1, z0, z1 = s["x"] - sw / 2, s["x"] + sw / 2, s["z_front"], s["z_front"] + sd
        # Pan and back. The seat faces the window, so the back rest is at the rear of its footprint.
        parts.append((f"Seat · {s['name']}", "seat", merge(
            box(x0, x1, 0.0, 0.45, z0, z1), box(x0, x1, 0.45, 1.25, z1 - 0.12, z1))))

    c = cab["core"]
    parts.append(("Core", "core", merge(
        cylinder(c["x"], c["z"], c["radius"] * 0.5, 0, 0.7),
        sphere(c["x"], 0.7 + c["radius"], c["z"], c["radius"]))))
    p = cab["planning_panel"]
    parts.append(("Planning panel", "panel", box(p["x"] - p["width"] / 2, p["x"] + p["width"] / 2, 0.9, 1.9,
                                                 p["z"] - p["depth"] / 2, p["z"] + p["depth"] / 2)))
    parts.append(("Galley counter", "galley", box(-hw, hw, 0, 0.95, cab["galley_counter"]["z_front"], L)))
    return parts


# ---------------------------------------------------------------- glTF

def write_glb(parts, path: Path):
    blob = bytearray()
    views, accessors, meshes, nodes, materials = [], [], [], [], []
    mat_index = {}

    def add_view(data: bytes, target: int) -> int:
        while len(blob) % 4:
            blob.append(0)
        views.append({"buffer": 0, "byteOffset": len(blob), "byteLength": len(data), "target": target})
        blob.extend(data)
        return len(views) - 1

    for name, colour, (verts, norms, idx) in parts:
        if colour not in mat_index:
            mat_index[colour] = len(materials)
            materials.append({"name": f"blockout {colour}", "pbrMetallicRoughness": {
                "baseColorFactor": [*COLOURS[colour], 1.0], "metallicFactor": 0.0, "roughnessFactor": 0.8}})
        r = lambda v: round(v, 6)
        pos = b"".join(struct.pack("<3f", *map(r, v)) for v in verts)
        nor = b"".join(struct.pack("<3f", *map(r, n)) for n in norms)
        ind = b"".join(struct.pack("<I", i) for i in idx)
        pv, nv, iv = add_view(pos, 34962), add_view(nor, 34962), add_view(ind, 34963)
        mins = [min(r(v[k]) for v in verts) for k in range(3)]
        maxs = [max(r(v[k]) for v in verts) for k in range(3)]
        accessors.append({"bufferView": pv, "componentType": 5126, "count": len(verts), "type": "VEC3", "min": mins, "max": maxs})
        accessors.append({"bufferView": nv, "componentType": 5126, "count": len(norms), "type": "VEC3"})
        accessors.append({"bufferView": iv, "componentType": 5125, "count": len(idx), "type": "SCALAR"})
        a = len(accessors) - 3
        meshes.append({"name": name, "primitives": [{"attributes": {"POSITION": a, "NORMAL": a + 1}, "indices": a + 2,
                                                     "material": mat_index[colour]}]})
        nodes.append({"name": name, "mesh": len(meshes) - 1})

    while len(blob) % 4:
        blob.append(0)
    gltf = {"asset": {"version": "2.0", "generator": "space_dragon tools/dragon_size/cabin_blockout.py"},
            "scene": 0, "scenes": [{"name": "Dragon cabin blockout (DR-02)", "nodes": list(range(len(nodes)))}],
            "nodes": nodes, "meshes": meshes, "materials": materials, "accessors": accessors,
            "bufferViews": views, "buffers": [{"byteLength": len(blob)}]}
    js = json.dumps(gltf, separators=(",", ":")).encode()
    js += b" " * (-len(js) % 4)
    out = struct.pack("<III", 0x46546C67, 2, 12 + 8 + len(js) + 8 + len(blob))
    out += struct.pack("<II", len(js), 0x4E4F534A) + js + struct.pack("<II", len(blob), 0x004E4942) + bytes(blob)
    path.write_bytes(out)


def read_glb(path: Path) -> dict[str, list[tuple[float, float, float]]]:
    """Every node's vertices, read back from the file."""
    data = path.read_bytes()
    magic, version, _ = struct.unpack_from("<III", data, 0)
    if magic != 0x46546C67 or version != 2:
        raise ValueError(f"{path} is not a glTF 2 binary")
    jl, _ = struct.unpack_from("<II", data, 12)
    gltf = json.loads(data[20:20 + jl])
    bl, _ = struct.unpack_from("<II", data, 20 + jl)
    blob = data[28 + jl:28 + jl + bl]
    out = {}
    for node in gltf["nodes"]:
        if any(k in node for k in ("translation", "rotation", "scale", "matrix")):
            raise ValueError(f"node {node['name']} is transformed; the blockout keeps every vertex in the cabin frame")
        acc = gltf["accessors"][gltf["meshes"][node["mesh"]]["primitives"][0]["attributes"]["POSITION"]]
        view = gltf["bufferViews"][acc["bufferView"]]
        off = view.get("byteOffset", 0) + acc.get("byteOffset", 0)
        out[node["name"]] = [struct.unpack_from("<3f", blob, off + 12 * i) for i in range(acc["count"])]
    return out


# ---------------------------------------------------------------- measuring

def bounds(vs):
    return [min(v[k] for v in vs) for k in range(3)], [max(v[k] for v in vs) for k in range(3)]


def measure(glb: Path) -> dict:
    """The cabin's layout, measured from the model's vertices in the same shape as spec.json's cabin."""
    nodes = read_glb(glb)
    r3 = lambda v: round(v, 3)
    (lo_l, hi_l), (lo_r, hi_r) = bounds(nodes["Wall left"]), bounds(nodes["Wall right"])
    lo_b, _ = bounds(nodes["Wall back"])
    _, hi_win = bounds(nodes["Window frame"])
    width = lo_r[0] - hi_l[0]
    length = lo_b[2] - hi_win[2]
    # The roof's underside: the lowest roof vertex over the aisle is the centre headroom, the lowest at a wall the side headroom.
    roof = nodes["Roof"]
    hw = width / 2
    inner = min(abs(v[0]) for v in roof)
    centre = min(v[1] for v in roof if abs(v[0]) <= inner + 1e-3)
    side = min(v[1] for v in roof if abs(abs(v[0]) - hw) < 1e-3)
    under: dict[float, float] = {}  # lowest roof point at each x: the underside, not the top
    for v in roof:
        k = round(v[0], 4)
        under[k] = min(under.get(k, v[1]), v[1])
    flat = [abs(x) for x, y in under.items() if abs(y - centre) < 1e-4]
    aisle = 2 * max(flat)
    lo_f, _ = bounds(nodes["Floor"])
    (lo_h, hi_h) = bounds(nodes["Hatch rim"])
    seats = []
    for name, vs in nodes.items():
        if name.startswith("Seat · "):
            lo, hi = bounds(vs)
            seats.append({"name": name[len("Seat · "):], "x": r3((lo[0] + hi[0]) / 2), "z_front": r3(lo[2]),
                          "_measured_width": r3(hi[0] - lo[0]), "_measured_depth": r3(hi[2] - lo[2]),
                          "_measured_back_top": r3(hi[1])})
    seats.sort(key=lambda s: (s["z_front"], s["x"]))
    lo_c, hi_c = bounds(nodes["Core"])
    lo_p, hi_p = bounds(nodes["Planning panel"])
    lo_g, _ = bounds(nodes["Galley counter"])
    widths = {s["_measured_width"] for s in seats}
    depths = {s["_measured_depth"] for s in seats}
    return {
        "_about": "Measured from cabin-blockout.glb's vertices by tools/dragon_size/cabin_blockout.py, in spec.json's cabin frame. "
                  "tools/dragon_size/check.py --layout reads this in place of spec.json's cabin. Stand spots are where a person stands, not geometry, so they come from the spec.",
        "source": GLB.name,
        "length": r3(length), "width": r3(width),
        "centre_headroom": r3(centre), "side_headroom": r3(side), "aisle_width": r3(aisle),
        "floor_thickness": r3(-lo_f[1]),
        "hatch": {"x": r3((lo_h[0] + hi_h[0]) / 2), "z": r3((lo_h[2] + hi_h[2]) / 2), "size": r3(hi_h[0] - lo_h[0] - 0.1)},
        "seats": seats,
        "seat_width": max(widths), "seat_depth": max(depths),
        "core": {"x": r3((lo_c[0] + hi_c[0]) / 2), "z": r3((lo_c[2] + hi_c[2]) / 2), "radius": r3((hi_c[0] - lo_c[0]) / 2)},
        "planning_panel": {"x": r3((lo_p[0] + hi_p[0]) / 2), "z": r3((lo_p[2] + hi_p[2]) / 2),
                           "width": r3(hi_p[0] - lo_p[0]), "depth": r3(hi_p[2] - lo_p[2])},
        "galley_counter": {"z_front": r3(lo_g[2])},
        "vertices": sum(len(vs) for vs in nodes.values()),
    }


def plan_svg(layout: dict, spec: dict) -> str:
    """Top-down floor plan of the measured cabin, window at the top, for the report."""
    s, pad = 80, 40
    W, L = layout["width"], layout["length"]
    X = lambda x: pad + (x + W / 2) * s
    Z = lambda z: pad + z * s
    out = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{int(W * s + 2 * pad + 260)}" height="{int(L * s + 2 * pad)}" '
           f'font-family="sans-serif" font-size="11">',
           '<rect width="100%" height="100%" fill="#14161a"/>',
           f'<rect x="{X(-W / 2)}" y="{Z(0)}" width="{W * s}" height="{L * s}" fill="#2b2e33" stroke="#8a8f99"/>',
           f'<rect x="{X(-W / 2 + .2)}" y="{Z(0) - 4}" width="{(W - .4) * s}" height="4" fill="#8cb4d9"/>',
           f'<text x="{X(0)}" y="{Z(0) - 10}" fill="#8cb4d9" text-anchor="middle">brow window</text>',
           f'<rect x="{X(-layout["aisle_width"] / 2)}" y="{Z(0)}" width="{layout["aisle_width"] * s}" height="{L * s}" fill="#33373d"/>']
    h = layout["hatch"]
    out.append(f'<rect x="{X(h["x"] - h["size"] / 2)}" y="{Z(h["z"] - h["size"] / 2)}" width="{h["size"] * s}" height="{h["size"] * s}" '
               f'fill="none" stroke="#e69926" stroke-dasharray="4 3"/><text x="{X(h["x"])}" y="{Z(h["z"]) + 4}" fill="#e69926" text-anchor="middle">hatch</text>')
    for st in layout["seats"]:
        out.append(f'<rect x="{X(st["x"] - layout["seat_width"] / 2)}" y="{Z(st["z_front"])}" width="{layout["seat_width"] * s}" '
                   f'height="{layout["seat_depth"] * s}" fill="#8c6b40"/>')
        out.append(f'<text x="{X(st["x"])}" y="{Z(st["z_front"] + layout["seat_depth"]) + 12}" fill="#d9cbb3" text-anchor="middle">{st["name"]}</text>')
    c = layout["core"]
    out.append(f'<circle cx="{X(c["x"])}" cy="{Z(c["z"])}" r="{c["radius"] * s}" fill="#59bff2"/><text x="{X(c["x"]) + c["radius"] * s + 4}" y="{Z(c["z"]) + 4}" fill="#59bff2">Core</text>')
    p = layout["planning_panel"]
    out.append(f'<rect x="{X(p["x"] - p["width"] / 2)}" y="{Z(p["z"] - p["depth"] / 2)}" width="{p["width"] * s}" height="{p["depth"] * s}" fill="#338c66"/>')
    out.append(f'<text x="{X(p["x"]) + 10}" y="{Z(p["z"]) + 4}" fill="#5cbf8f">panel</text>')
    g = layout["galley_counter"]["z_front"]
    out.append(f'<rect x="{X(-W / 2)}" y="{Z(g)}" width="{W * s}" height="{(L - g) * s}" fill="#b3b3a8"/><text x="{X(0)}" y="{Z(g) + 30}" text-anchor="middle">galley</text>')
    ws = spec["scene_room"]["wide_shot"]
    half = math.radians(ws["horizontal_fov_degrees"]) / 2
    reach = L - ws["z"]
    out.append(f'<polygon points="{X(ws["x"])},{Z(ws["z"])} {X(ws["x"] - reach * math.tan(half))},{Z(L)} {X(ws["x"] + reach * math.tan(half))},{Z(L)}" '
               'fill="#ffffff10" stroke="#ffffff55"/>')
    tx = X(W / 2) + 30
    lines = [f'Dragon cabin blockout (DR-02)', f'{L:.2f} × {W:.2f} m floor', f'headroom {layout["centre_headroom"]:.2f} m centre,',
             f'{layout["side_headroom"]:.2f} m at the walls', f'{len(layout["seats"])} seats, Core, panel, galley',
             'pale wedge: the wide shot', 'grid 1 square = 1 m']
    for i, t in enumerate(lines):
        out.append(f'<text x="{tx}" y="{pad + 16 * i + 10}" fill="#d0d3d9">{t}</text>')
    for k in range(int(L) + 1):
        out.append(f'<line x1="{X(-W / 2) - 6}" y1="{Z(k)}" x2="{X(-W / 2)}" y2="{Z(k)}" stroke="#8a8f99"/>')
    out.append("</svg>")
    return "\n".join(out) + "\n"


def main(argv=None) -> int:
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--check", action="store_true", help="fail if the committed files differ from a fresh build")
    a = ap.parse_args(argv)
    spec = json.loads(SPEC.read_text())
    OUT.mkdir(parents=True, exist_ok=True)
    tmp = OUT / ".fresh.glb"
    write_glb(build(spec), tmp)
    layout = measure(tmp)
    fresh = {GLB: tmp.read_bytes(), LAYOUT: (json.dumps(layout, indent=2) + "\n").encode(), PLAN: plan_svg(layout, spec).encode()}
    tmp.unlink()
    if a.check:
        stale = [p.name for p, b in fresh.items() if p != GLB and (not p.exists() or p.read_bytes() != b)]
        print("cabin blockout up to date" if not stale else f"stale: {stale}; run tools/dragon_size/cabin_blockout.py")
        return 1 if stale else 0
    for p, b in fresh.items():
        p.write_bytes(b)
    print(f"wrote {GLB.relative_to(ROOT)} ({len(fresh[GLB]):,} bytes, {layout['vertices']:,} vertices), {LAYOUT.name}, {PLAN.name}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
