#!/usr/bin/env python3
"""Engine-free check of the dragon's story size (SD-174).

Tests the PROPOSED spec in spec.json: the cabin fits in the chest above the
sleeping dragon, all five seats can be walked to from the hatch, there's
headroom and camera room for scenes, one wide shot holds every seat, and the
living dragon fits curled in his own belly. Then it reads what the game has
today (the Oscar export receipt and three Dogfight constants) and reports how
far each is from the spec.

Usage: python3 tools/dragon_size/check.py [--json] [--layout assets/game/dragon_cabin/v1/cabin-layout.json]

With --layout, the cabin is the one measured from the built blockout model
(tools/dragon_size/cabin_blockout.py), not the spec's numbers (DR-02).
Exit code 1 only when the spec itself fails. The game today being short of
the spec is reported, not a failure: that's the gap the master list tracks.
"""
from __future__ import annotations

import argparse
import json
import math
import re
import sys
from collections import deque
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SPEC = Path(__file__).with_name("spec.json")
RECEIPT = ROOT / "unity/SpaceDragon/Assets/SpaceDragon/Dogfight/oscar-export-receipt-v001.json"
DOGFIGHT = ROOT / "unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight"
BLOCKOUT_LAYOUT = ROOT / "assets/game/dragon_cabin/v1/cabin-layout.json"

# Cabin keys a measured layout replaces. Stand spots and eye heights are about people, so they stay the spec's.
MEASURED_KEYS = ("length", "width", "centre_headroom", "side_headroom", "aisle_width", "floor_thickness",
                 "hatch", "seats", "seat_width", "seat_depth", "galley_counter")


def spec_with_layout(spec: dict, layout: dict) -> dict:
    """The spec with its cabin replaced by a layout measured from a built model."""
    out = json.loads(json.dumps(spec))
    cab = out["cabin"]
    for k in MEASURED_KEYS:
        cab[k] = json.loads(json.dumps(layout[k]))
    cab["seats"] = [{k: v for k, v in s.items() if not k.startswith("_")} for s in cab["seats"]]
    for k in ("core", "planning_panel"):
        cab[k].update({kk: layout[k][kk] for kk in layout[k]})
    return out


def ceiling(cab: dict, x: float) -> float:
    """Headroom at distance x from the centre line: flat over the aisle, then sloping to the sides."""
    half_aisle, half_w = cab["aisle_width"] / 2, cab["width"] / 2
    ax = abs(x)
    if ax <= half_aisle:
        return cab["centre_headroom"]
    t = min(1.0, (ax - half_aisle) / (half_w - half_aisle))
    return cab["centre_headroom"] + t * (cab["side_headroom"] - cab["centre_headroom"])


def seat_box(cab: dict, seat: dict) -> tuple[float, float, float, float]:
    hw = cab["seat_width"] / 2
    return (seat["x"] - hw, seat["x"] + hw, seat["z_front"], seat["z_front"] + cab["seat_depth"])


def obstacles(cab: dict) -> list[tuple[str, tuple[float, float, float, float]]]:
    out = [(s["name"], seat_box(cab, s)) for s in cab["seats"]]
    c = cab["core"]
    out.append(("Core", (c["x"] - c["radius"], c["x"] + c["radius"], c["z"] - c["radius"], c["z"] + c["radius"])))
    p = cab["planning_panel"]
    out.append(("Planning panel", (p["x"] - p["width"] / 2, p["x"] + p["width"] / 2, p["z"] - p["depth"] / 2, p["z"] + p["depth"] / 2)))
    out.append(("Galley counter", (-cab["width"] / 2, cab["width"] / 2, cab["galley_counter"]["z_front"], cab["length"])))
    return out


def walk_to(cab: dict, people: dict, goals: dict[str, tuple[float, float]], step: float = 0.05) -> dict[str, bool]:
    """Breadth-first search on a floor grid from the hatch, keeping a body's clearance from walls and furniture."""
    r = people["walking_clearance_radius"]
    stand = people["standing_height_in_suit_and_helmet"]
    nx, nz = int(cab["width"] / step) + 1, int(cab["length"] / step) + 1
    obs = obstacles(cab)

    def free(i: int, k: int) -> bool:
        x, z = -cab["width"] / 2 + i * step, k * step
        if abs(x) > cab["width"] / 2 - r or z < r or z > cab["length"] - r:
            return False
        if ceiling(cab, x) < stand:
            return False
        return all(not (x0 - r < x < x1 + r and z0 - r < z < z1 + r) for _, (x0, x1, z0, z1) in obs)

    def cell(x: float, z: float) -> tuple[int, int]:
        return round((x + cab["width"] / 2) / step), round(z / step)

    h = cab["hatch"]
    start = cell(h["x"], h["z"])
    if not free(*start):
        return {g: False for g in goals}
    seen = {start}
    q = deque([start])
    while q:
        i, k = q.popleft()
        for di, dk in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            n = (i + di, k + dk)
            if 0 <= n[0] < nx and 0 <= n[1] < nz and n not in seen and free(*n):
                seen.add(n)
                q.append(n)
    reach = {}
    for name, (gx, gz) in goals.items():
        gi, gk = cell(gx, gz)
        reach[name] = any((gi + a, gk + b) in seen for a in range(-3, 4) for b in range(-3, 4))
    return reach


def check_spec(spec: dict) -> list[dict]:
    m, cab, ppl, room, liv = spec["machine"], spec["cabin"], spec["people"], spec["scene_room"], spec["living"]
    res: list[dict] = []

    def add(name: str, ok: bool, detail: str) -> None:
        res.append({"check": name, "pass": bool(ok), "detail": detail})

    stack = cab["sleeping_dragon_envelope"]["height"] + cab["floor_thickness"] + cab["centre_headroom"] + cab["roof_thickness"]
    add("Cabin and sleeping dragon fit the chest's height", stack <= m["chest_height"],
        f"{stack:.2f} m stacked in a {m['chest_height']} m chest")
    add("Cabin fits the chest's width", cab["width"] <= m["chest_width"] - 0.6,
        f"{cab['width']} m cabin in a {m['chest_width']} m chest, at least 0.3 m of wall each side")
    add("Cabin fits the body's length", cab["length"] <= m["length"] / 3,
        f"{cab['length']} m cabin in a {m['length']} m dragon")

    high = cab["centre_headroom"] - ppl["standing_height_in_suit_and_helmet"]
    add("Room for a high camera over a standing grown-up", high >= room["high_camera_above_standing_head"] - 1e-9,
        f"{high:.2f} m above a {ppl['standing_height_in_suit_and_helmet']} m head, needs {room['high_camera_above_standing_head']}")
    add("Five seats", len(cab["seats"]) == 5, f"{len(cab['seats'])} seats")

    obs = obstacles(cab)
    for s in cab["seats"]:
        x0, x1, z0, z1 = seat_box(cab, s)
        inside = -cab["width"] / 2 <= x0 and x1 <= cab["width"] / 2 and 0 <= z0 and z1 <= cab["galley_counter"]["z_front"]
        overlap = [n for n, (a0, a1, b0, b1) in obs if n != s["name"] and a0 < x1 and x0 < a1 and b0 < z1 and z0 < b1]
        add(f"{s['name']}: inside the cabin and clear of everything", inside and not overlap,
            "ok" if inside and not overlap else f"outside={not inside}, overlaps={overlap}")
        # Clear space ahead of the seat (toward the window) for a camera facing the seat.
        ahead = [n for n, (a0, a1, b0, b1) in obs if n != s["name"] and a0 < x1 and x0 < a1 and z0 - room["clear_ahead_of_each_seat"] < b1 <= z0]
        room_ahead = z0 >= room["clear_ahead_of_each_seat"] - 1e-9 and not ahead
        add(f"{s['name']}: {room['clear_ahead_of_each_seat']} m clear ahead", room_ahead,
            "ok" if room_ahead else f"{z0:.2f} m to the window, blocked by {ahead}")
        face_z = z0 + cab["face_ahead_of_seat_front"]
        cam_z = face_z - room["two_shot_camera_distance"]
        cam_free = cam_z > 0 and not any(a0 < s["x"] < a1 and b0 < cam_z < b1 for _, (a0, a1, b0, b1) in obs)
        add(f"{s['name']}: a camera {room['two_shot_camera_distance']} m from the face", cam_free,
            f"camera at z {cam_z:.2f} m")

    goals = {s["name"]: (s["x"] + (0.45 if s["x"] < 0 else -0.45 if s["x"] > 0 else 0), s["z_front"] - 0.3) for s in cab["seats"]}
    goals["Core"] = tuple(cab["core"]["stand"])
    goals["Planning panel"] = tuple(cab["planning_panel"]["stand"])
    goals["Galley counter"] = (0.0, cab["galley_counter"]["z_front"] - 0.3)
    for name, ok in walk_to(cab, ppl, goals).items():
        add(f"Walk from the hatch to {name} without climbing over anyone", ok, "reached" if ok else "no path")

    w = room["wide_shot"]
    half_h = math.radians(w["horizontal_fov_degrees"]) / 2
    half_v = math.atan(math.tan(half_h) * w["aspect"][1] / w["aspect"][0])
    missed = []
    for s in cab["seats"]:
        fz = s["z_front"] + cab["face_ahead_of_seat_front"]
        d = (fz - w["z"]) if w["look"] == "back" else (w["z"] - fz)
        if d <= 0 or abs(s["x"]) + cab["seat_width"] / 2 > d * math.tan(half_h) or abs(cab["seated_eye_height"] - w["y"]) > d * math.tan(half_v):
            missed.append(s["name"])
    add("One wide shot holds all five seats", not missed,
        f"from z {w['z']} m looking {w['look']} at {w['horizontal_fov_degrees']}°" + (f"; misses {missed}" if missed else ""))

    vol = sum(math.pi * (p["diameter"] / 2) ** 2 * p["length"] for p in (liv["body"], liv["neck"], liv["tail"]))
    env = cab["sleeping_dragon_envelope"]
    cap = env["length"] * env["width"] * env["height"] * liv["curl_packing"]
    add("The living dragon fits curled under the cabin floor", vol <= cap,
        f"about {vol:.1f} m³ of dragon in {cap:.1f} m³ of curl (rough cylinders)")
    add("The living dragon is smaller than the ship", liv["length"] < m["length"] and liv["wingspan"] < m["wingspan"],
        f"{liv['length']} m inside {m['length']} m")
    parts = liv["body"]["length"] + liv["neck"]["length"] + liv["tail"]["length"]
    add("Body, neck and tail add up to his length", abs(parts - liv["length"]) <= spec["tolerance"] * liv["length"],
        f"{parts} m against {liv['length']} m")
    sad = liv["saddle"]
    need = (sad["riders"] - 1) * sad["rider_spacing"] + sad["seat_length"]
    add("Two riders fit behind the neck", sad["riders"] >= 2 and need <= liv["body"]["length"] / 3,
        f"{need:.1f} m of saddle on a {liv['body']['length']} m body")
    return res


def read_game_today() -> dict:
    """What the game has now, read from the export receipt and the Dogfight source."""
    out: dict = {}
    if RECEIPT.exists():
        norm = json.loads(RECEIPT.read_text()).get("normalization", {})
        out["oscar_wingspan_m"] = norm.get("targetPoseWingspan")
    def grab(file: str, pattern: str):
        p = DOGFIGHT / file
        if not p.exists():
            return None
        m = re.search(pattern, p.read_text())
        return m.groups() if m else None
    g = grab("DogfightEncounter.cs", r"PlayerRadius\s*=\s*([\d.]+)f")
    out["collision_radius_m"] = float(g[0]) if g else None
    g = grab("ChaseCameraState.cs", r"CruiseDistance\s*=\s*([\d.]+)f\s*,\s*CruiseHeight\s*=\s*([\d.]+)f")
    out["chase_camera_m"] = [float(v) for v in g] if g else None
    g = grab("BoardingState.cs", r"HatchOffset\s*=\s*new Vector3\(\s*([-\d.]+)f?\s*,\s*([-\d.]+)f\s*,\s*([-\d.]+)f\s*\)")
    out["hatch_offset_m"] = [float(v) for v in g] if g else None
    out["cabin_blockout"] = BLOCKOUT_LAYOUT.exists()
    out["cabin_in_unity"] = any(
        re.search(r"\b(DragonCabin|CabinInterior)\b", p.read_text(errors="ignore"))
        for p in (ROOT / "unity/SpaceDragon/Assets").rglob("*.cs"))
    return out


def compare(spec: dict, game: dict) -> list[dict]:
    m = spec["machine"]
    rows = []
    w = game.get("oscar_wingspan_m")
    rows.append({"part": "DR-01", "what": "Ship's wingspan", "spec": f"{m['wingspan']} m",
                 "today": f"{w} m ({w / m['wingspan']:.0%} of the spec)" if w else "not found",
                 "meets": bool(w) and abs(w - m["wingspan"]) <= spec["tolerance"] * m["wingspan"]})
    rows.append({"part": "DR-02", "what": "Cabin", "spec": f"{spec['cabin']['length']} × {spec['cabin']['width']} m, {spec['cabin']['centre_headroom']} m headroom",
                 "today": ("a cabin script exists" if game.get("cabin_in_unity") else "no cabin in the Unity project")
                 + ("; a grey-box blockout is built outside Unity" if game.get("cabin_blockout") else ""), "meets": False})
    h = game.get("hatch_offset_m")
    rows.append({"part": "DR-03", "what": "Hatch", "spec": "in the cabin floor under the neck",
                 "today": f"{h} m from the centre of a {w} m dragon, nothing behind it" if h else "not found", "meets": False})
    r, cam = game.get("collision_radius_m"), game.get("chase_camera_m")
    inside = bool(cam) and cam[0] < m["length"] / 2
    rows.append({"part": "DR-04", "what": "Collision and chase camera", "spec": "body-shaped collision; camera outside the tail at 28 m",
                 "today": f"one {r} m sphere; camera {cam[0]} m behind and {cam[1]} m up" + (", inside a 28 m tail" if inside else "") if cam else "not found",
                 "meets": False})
    return rows


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--json", action="store_true")
    ap.add_argument("--layout", type=Path, help="check a cabin measured from a built model in place of the spec's")
    a = ap.parse_args(argv)
    spec = json.loads(SPEC.read_text())
    if a.layout:
        spec = spec_with_layout(spec, json.loads(a.layout.read_text()))
    checks, game = check_spec(spec), read_game_today()
    rows = compare(spec, game)
    ok = all(c["pass"] for c in checks)
    if a.json:
        print(json.dumps({"spec_pass": ok, "checks": checks, "game_today": game, "compare": rows}, indent=2))
    else:
        print(f"# Dragon size check (SD-174)\n\n{'Built cabin ' + a.layout.name if a.layout else 'Spec'}: {'PASS' if ok else 'FAIL'} · {sum(c['pass'] for c in checks)} of {len(checks)} checks\n")
        for c in checks:
            print(f"- {'PASS' if c['pass'] else 'FAIL'} · {c['check']} · {c['detail']}")
        print("\n## The game today against the spec\n\n| Part | What | Spec | Today | Meets |\n| --- | --- | --- | --- | --- |")
        for r in rows:
            print(f"| {r['part']} | {r['what']} | {r['spec']} | {r['today']} | {'yes' if r['meets'] else 'no'} |")
        print("\nThe game being short of the spec is the gap the master list tracks, not a failure of this check.")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
