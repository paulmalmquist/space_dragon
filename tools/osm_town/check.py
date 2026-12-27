"""Check a Town Drive layout built by build.py. Prints counts only, never place names.

    python3 tools/osm_town/check.py --layout /tmp/osm/town-osm-layout.json [--min-roads 50] [--report out.json]

Hard checks (exit 1): OpenStreetMap credit, no school or address data, generic schools far from
real ones, every stop reached on the road network, finite coordinates. Measurements (reported,
never failing): how much of the road length carries mapped speeds and lanes, and how far the
current drive sits from the mapped streets.

An optional local deny list (one word or phrase per line) at tools/osm_town/private/deny.txt is
git-ignored. Put the real school names there on the Lenovo; the check fails if any appears.
"""
import argparse
import json
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import osm_town  # noqa: E402

DENY = Path(__file__).resolve().parent / "private" / "deny.txt"


def walk(value, path=""):
    if isinstance(value, dict):
        for k, v in value.items():
            yield f"{path}.{k}", k, v
            yield from walk(v, f"{path}.{k}")
    elif isinstance(value, list):
        for i, v in enumerate(value):
            yield from walk(v, f"{path}[{i}]")


def run(layout: dict, min_roads: int = 1, deny: list[str] | None = None) -> dict:
    results = []

    def check(name, ok, detail=""):
        results.append({"check": name, "pass": bool(ok), "detail": detail})

    check("credit", layout.get("attribution") == osm_town.ATTRIBUTION
          and layout.get("attributionUrl") == osm_town.ATTRIBUTION_URL and layout.get("license") == "ODbL-1.0")
    keys = [k for _, k, _ in walk(layout)]
    check("no address tags", not any(str(k).startswith("addr") for k in keys))
    text = json.dumps(layout, ensure_ascii=False).lower()
    kinds = {b["kind"] for b in layout["buildings"]}
    check("no school features", '"amenity"' not in text and not (kinds & osm_town.PRIVATE_BUILDING_KINDS)
          and "kindergarten" not in text)
    hits = sum(1 for word in (deny or []) if word and word.lower() in text)
    check("local deny list", hits == 0, f"{len(deny or [])} entries, {hits} found")
    schools = [s for s in layout["stops"] if s["role"].startswith("school")]
    check("schools are generic", schools and all(s.get("generic") and not s.get("missing") for s in schools),
          f"{len(schools)} placed")
    privacy = layout["privacy"]
    gap = privacy.get("minGenericToRealSchoolM")
    check("schools away from real ones",
          privacy["schoolsRemovedFromOutput"] == 0 or (gap is not None and gap >= privacy["schoolExclusionM"]),
          f"{privacy['schoolsRemovedFromOutput']} removed, nearest gap {gap} m, limit {privacy['schoolExclusionM']} m")
    coords = [v for p, k, v in walk(layout) if k in ("x", "z")]
    for r in layout["roads"]:
        coords.extend(c for p in r["points"] for c in p)
    check("finite coordinates", all(isinstance(c, (int, float)) and math.isfinite(c) for c in coords))
    check("enough roads", len(layout["roads"]) >= min_roads, f"{len(layout['roads'])} roads")
    route = layout["route"]
    check("every stop reached", route["complete"] and all(leg["found"] for leg in route["legs"]),
          f"{len(route['legs'])} legs, {route['lengthM']} m, {route['seconds']} s at mapped or default limits")
    check("route no shorter than straight lines",
          all(leg["lengthM"] + 1 >= leg["straightM"] for leg in route["legs"] if leg["found"]),
          "; ".join(f"{leg['from']}→{leg['to']} {leg['lengthM']:.0f} m road / {leg['straightM']:.0f} m straight"
                    for leg in route["legs"] if leg["found"]))
    missing = [s["role"] for s in layout["stops"] if s.get("missing")]
    check("every stop found", not missing, f"missing roles: {missing}")

    total = sum(osm_town.polyline_length(r["points"]) for r in layout["roads"]) or 1.0

    def share(key):
        return round(sum(osm_town.polyline_length(r["points"]) for r in layout["roads"] if r[key] == "osm") / total, 3)

    measures = {"roadKm": round(total / 1000, 2), "speedMappedShare": share("speedSource"),
                "lanesMappedShare": share("lanesSource"), "buildings": len(layout["buildings"]),
                "buildingsWithHeight": sum(1 for b in layout["buildings"] if b["heightSource"] != "default"),
                "trafficSignals": len(layout["trafficSignals"]), "stopSigns": len(layout["stopSigns"]),
                "streetLimitsMph": layout.get("streetLimitsMph", {})}
    route_names = {n for leg in route["legs"] for n in leg.get("streets", [])}
    measures["routeStreetLimitsMph"] = {n: v for n, v in measures["streetLimitsMph"].items() if n in route_names}
    measures.pop("streetLimitsMph")
    if "driveComparison" in layout:
        dc = layout["driveComparison"]
        measures["driveInventedShare"] = dc["inventedShare"]
        measures["driveSpans"] = [{k: s.get(k) for k in ("label", "lengthM", "mapped", "offsetP95M")}
                                  for s in dc["spans"]]
    return {"pass": all(r["pass"] for r in results), "checks": results, "measures": measures}


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--layout", required=True)
    parser.add_argument("--min-roads", type=int, default=1)
    parser.add_argument("--report")
    args = parser.parse_args()
    layout = json.loads(Path(args.layout).read_text(encoding="utf-8"))
    deny = [line.strip() for line in DENY.read_text(encoding="utf-8").splitlines()] if DENY.exists() else []
    report = run(layout, args.min_roads, [d for d in deny if d and not d.startswith("#")])
    for r in report["checks"]:
        print(("PASS " if r["pass"] else "FAIL ") + r["check"] + (f" · {r['detail']}" if r["detail"] else ""))
    print(json.dumps(report["measures"], indent=1))
    if args.report:
        Path(args.report).write_text(json.dumps(report, indent=1), encoding="utf-8")
    return 0 if report["pass"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
