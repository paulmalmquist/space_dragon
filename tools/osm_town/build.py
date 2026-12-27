"""Build the Town Drive layout from a saved Overpass answer.

    python3 tools/osm_town/build.py --config tools/osm_town/config/area.json --raw /tmp/osm/raw.json \
        --out /tmp/osm/town-osm-layout.json [--drive unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Data/town-drive-v001.json]
"""
import argparse
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import osm_town  # noqa: E402

ROOT = Path(__file__).resolve().parents[2]


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--config", required=True)
    parser.add_argument("--raw", required=True)
    parser.add_argument("--out", required=True)
    parser.add_argument("--drive", help="compare the current Town Drive route with the mapped streets")
    args = parser.parse_args()
    config = json.loads(Path(args.config).read_text(encoding="utf-8"))
    raw = json.loads(Path(args.raw).read_text(encoding="utf-8"))
    layout = osm_town.build_layout(raw, config, ROOT)
    if args.drive:
        layout["driveComparison"] = osm_town.compare_with_drive(layout, json.loads(Path(args.drive).read_text(encoding="utf-8")))
    Path(args.out).parent.mkdir(parents=True, exist_ok=True)
    Path(args.out).write_text(json.dumps(layout, indent=1, ensure_ascii=False), encoding="utf-8")
    print(json.dumps({"roads": len(layout["roads"]), "buildings": len(layout["buildings"]),
                      "water": len(layout["water"]), "stops": len(layout["stops"]),
                      "routeComplete": layout["route"]["complete"], "routeM": layout["route"]["lengthM"],
                      "routeSeconds": layout["route"]["seconds"], "hash": layout["contentHash"][:12]}))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
