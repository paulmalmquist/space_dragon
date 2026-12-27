"""Download the Town Drive area from the Overpass API (OpenStreetMap, ODbL).

Runs where OpenStreetMap is reachable: GitHub's machines (.github/workflows/osm-town.yml) or the
Lenovo. The raw answer holds every mapped school, so it is written outside the repository and is
never uploaded: only build.py's filtered layout leaves the machine.

    python3 tools/osm_town/fetch.py --config tools/osm_town/config/area.json --out /tmp/osm/raw.json
"""
import argparse
import json
import time
import urllib.parse
import urllib.request
from pathlib import Path

# The main public server first, then two public mirrors of the same API.
ENDPOINTS = ["https://overpass-api.de/api/interpreter", "https://overpass.kumi.systems/api/interpreter",
             "https://overpass.private.coffee/api/interpreter"]
HIGHWAYS = "motorway|motorway_link|trunk|trunk_link|primary|primary_link|secondary|secondary_link|" \
           "tertiary|tertiary_link|unclassified|residential|living_street|service"


def query(bbox: dict) -> str:
    b = f'({bbox["south"]},{bbox["west"]},{bbox["north"]},{bbox["east"]})'
    return f"""[out:json][timeout:120];
(
  way["highway"~"^({HIGHWAYS})$"]{b};
  way["building"]{b};
  way["natural"="water"]{b};
  way["landuse"="reservoir"]{b};
  nwr["amenity"~"^(school|kindergarten|childcare|college|prep_school)$"]{b};
  nwr["shop"~"^(supermarket|doityourself|hardware|garden_centre|department_store)$"]{b};
  node["highway"~"^(traffic_signals|stop)$"]{b};
);
out body geom;"""


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--config", required=True)
    parser.add_argument("--out", required=True)
    args = parser.parse_args()
    config = json.loads(Path(args.config).read_text(encoding="utf-8"))
    body = urllib.parse.urlencode({"data": query(config["bbox"])}).encode()
    for attempt in range(6):
        endpoint = ENDPOINTS[attempt % len(ENDPOINTS)]
        request = urllib.request.Request(endpoint, data=body, headers={"User-Agent": "space-dragon-town-drive/1"})
        try:
            with urllib.request.urlopen(request, timeout=180) as response:
                data = json.loads(response.read().decode("utf-8"))
            break
        except Exception as error:  # rate limits and timeouts are routine on the public server
            if attempt == 5:
                raise
            print(f"Overpass attempt {attempt + 1} at {endpoint} failed ({type(error).__name__}); trying the next server")
            time.sleep(10 * (attempt + 1))
    Path(args.out).parent.mkdir(parents=True, exist_ok=True)
    Path(args.out).write_text(json.dumps(data), encoding="utf-8")
    print(f"{len(data.get('elements', []))} elements saved")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
