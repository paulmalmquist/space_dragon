# Town map from OpenStreetMap

**Started:** December 27, 2026 · **Serves:** Paul's December 27 ask to make the Town Drive map accurate ([prologue drive](../../docs/world/PROLOGUE_DRIVE.md), master list TD-17 to TD-19).

Turns the real streets, buildings and water around the drive into a layout the Town Drive can use: metres, +x east, +z north, the same projection and origin as `src/game/drive/neighborhood.ts`. Standard library Python only; nothing here opens Unity.

**Map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0.** Every layout carries that credit, and the check fails without it. The game's credits already list OpenStreetMap for the town ([NOTICE](../../unity/SpaceDragon/StoryData/NOTICE.md)). Google Maps data isn't used: its terms don't allow copying map data into a game. Google screenshots stay what they were, a visual reference kept off the repo.

## Privacy

Paul, December 27: "Use placeholders". The repository is public, so it never holds where the kids go to school.

- The pipeline drops every school, kindergarten and childcare feature from its output: no name, no tag, no shape. House numbers and building names are dropped too.
- The two schools in the prologue are invented: "the girls' school" and "Luke's school". The pipeline places them on a plausible street frontage, at least 1,000 m from every real school in the data and 800 m from each other. The layout keeps only that distance, never a real location.
- The raw download lists real schools, so it's written outside the repository and never uploaded. On GitHub it's deleted with the runner; only the filtered layout and the check report become the run's artifact.
- `private/` is git-ignored. On the Lenovo, put a `deny.txt` there (one name per line) and the check fails if any of those words appears in a layout.

## Run it

```sh
python3 -m unittest tests/test_osm_town.py -v           # invented town, no network
python3 tools/osm_town/fetch.py --config tools/osm_town/config/area.json --out /tmp/osm/raw.json
python3 tools/osm_town/build.py --config tools/osm_town/config/area.json --raw /tmp/osm/raw.json \
  --out /tmp/osm/town-osm-layout.json \
  --drive unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Data/town-drive-v001.json
python3 tools/osm_town/check.py --layout /tmp/osm/town-osm-layout.json --min-roads 200
```

The cloud sandbox can't reach OpenStreetMap, so the [workflow](../../.github/workflows/osm-town.yml) runs the same four steps on GitHub's machines on every change here, and uploads `town-osm-layout` as the run's artifact for 14 days.

## What the layout holds

| Part | From | Notes |
| --- | --- | --- |
| Roads | `highway=*` ways, driveways left out | Class, lanes, width and speed limit from the map where tagged; otherwise FDOT defaults (11 ft arterial and collector lanes, 10 ft local), marked `"default"` so the check can report how much is measured |
| Buildings | `building=*` | Footprint and height from `height` or `building:levels` × 3.2 m, else 4.5 m, marked by source |
| Water | `natural=water`, `water=*`, reservoirs | Outlines |
| Signals and stop signs | `highway=traffic_signals`, `highway=stop` nodes | Points, used to place signs and stop bars |
| Stops | Config | Home (the drive's origin), the grocery store and the Home Depot garden center from the map, then the two generic schools |
| Route | Fastest path on the road network through every stop in order | Respects one-way streets. Length and time at the mapped or default limits |
| Drive comparison | `--drive` | For each street of the current route: p50, p95 and largest distance to the mapped street of the same name, and the share of the route that's invented |

## Checks

Hard checks, exit code 1: credit, no address tags, no school features, the local deny list, generic schools placed and far enough from real ones, finite coordinates, enough roads, every stop found and reached. Measurements that never fail: mapped share of speeds and lanes, buildings with heights, signal and stop counts, and the drive comparison. The master list's TD-17 and TD-18 take their numbers from these.

## Next

The Lenovo turns the layout into geometry: [prompt 15](../../docs/plans/astra/15-prologue-drive.md) replaces the compressed loop and the invented return connector with the mapped streets, then re-runs the Town Drive meters and films the same trip.
