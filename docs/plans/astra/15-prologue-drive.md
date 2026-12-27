# Prompt 15: the prologue drive on the Lenovo

**Tracking:** SD-159 · written December 27, 2026 · the Lenovo, **Local** · start from `build/together`

**Paste:** `Read docs/plans/astra/15-prologue-drive.md on build/together and do it.`

Paul made the Town Drive the game's prologue: Maria runs errands and picks the kids up from school before anyone can fly, buckling the kids in is a basic challenge, and the map should be accurate. He also asked for a look at the road signs and realism of the ECHO clip. The cloud did the plan, the map pipeline and the engine-free rules; this is the Unity half. All rules from [this folder's README](README.md#rules-every-prompt-shares) hold. Read the [prologue plan](../../world/PROLOGUE_DRIVE.md), the [decision](../../decisions/2026-12-27-prologue-drive.md) and the [ECHO review](../../reports/2026-12-27-echo-street-review/README.md) first.

## Privacy, before anything else

Paul: "Use placeholders". The repository is public. Never write a real school's name, its location, or a route from the house to a real school into a file, a commit, a log, a screenshot or a clip. The prologue's schools are invented ("the girls' school", "Luke's school") and the pipeline already places them at least 1 km from every real one.

On this machine only, if Paul gives you the real names, put them one per line in `tools/osm_town/private/deny.txt` (git-ignored). The layout check then fails if any of them leaks in.

## What's ready

- **Map pipeline**, [`tools/osm_town`](../../../tools/osm_town/README.md): fetches OpenStreetMap, builds the layout in the drive's frame (metres, +x east, +z north, the existing origin), drops all school and address data, places the generic schools, routes the afternoon and measures the current drive against the mapped streets. The first run found the residential streets within 2 to 4 m, Hypoluxo 8 m off, and Jog, Lantana and Hagen Ranch 0.6 to 1.4 km off because the loop is shrunk to 55%; 37% of the route is an invented road.
- **`DriveSignage`** (`TownDrive/Core`): plans every stop sign, stop bar, street-name blade, overhead name and speed limit sign from the route data, at MUTCD sizes and heights. `PostedMph` takes the layout's `streetLimitsMph`; `Plan` takes the turn ids where the map has a stop sign.
- **`DrivePrologue`** and **`BuckleChallenge`** (`TownDrive/Core`): the afternoon's stops in order (grocery store, garden center, the girls' school, Luke's school, home), who's aboard, the van waiting for belts, the buckle's timing, help and auto-finish, save and load.
- Tests outside Unity: `tools/unity/town-drive-statetest` (25) and `tests/test_osm_town.py` (17).

## Do

1. **Build the layout here.** `python tools/osm_town/fetch.py --config tools/osm_town/config/area.json --out %TEMP%\osm\raw.json`, then `build.py` with `--drive` and `check.py` as in the pipeline README. Keep `raw.json` out of the repository. Record the check's measures in the receipt.
2. **Real streets.** Write `town-drive-v002.json` beside v001, with the arterial legs and the way home taken from the layout's mapped streets, not the compressed loop or the invented connector. Keep v001 and a switch (`SD_TOWN_MAP=v001`) for comparison. Re-run the Town Drive smoothness and journey tests and `check.py`'s drive comparison on v002: the target is under 3 m at the 95th percentile on every street and 0 m invented (TD-17). The dashboard map draws the same streets.
3. **Signs.** Hide the imported street-blade, checkpoint street-sign and court stop-plate meshes (named `drive.home.street.*`, `*.street-sign.*`, `drive.home.stop-face`) and build the `DriveSignage.Plan` placements instead: green D3-1 blades with white mixed-case lettering, red R1-1 octagons, white R2-1 speed limits, 24 in white stop bars, the overhead name on the signal arm. Behind `SD_TOWN_SIGNS`, on by default once the fixed views show them at the right size.
4. **The afternoon.** Wire `DrivePrologue` into the Town Drive: the stops as places to pull into, the guide naming the next one by picture and voice, never text. At each school the kids walk to the van and climb in; the buckle shows the tongue sliding over the latch with a glow and clicks on Space or F, with each child's reaction. The van won't move with an open belt. Use generic placeholder figures for the kids, never a family likeness. The garden center is an ordinary errand here; leave the aisle 55 dragon piece code in place but off for the prologue.
5. **Street fixes from the review**, in this order: curbs, gutters, sidewalks and edge lines on the arterials (5); dark wires (6); signal back plates (7); palms, live oaks and lawn variation (8); barricades only at closures (10); height fog instead of the white wall (11). Each behind the existing `SD_TOWN_FIXES` switch, off until its fixed view wins a vote.
6. **Measure and film.** Run the Town Drive EditMode tests and Phase 0 on the street. Film the same trip as ECHO with the [clip tool](../../../tools/clip/README.md), then the prologue afternoon on v002, and push both to `lenovo/results` under `docs/reports/clips`. No cloud build: the [budget](../quality-loop.md#cloud-build-budget) is spent for December.
7. Write the receipt in `docs/reports/2026-12-27-echo-street-review/README.md` under "Lenovo", with the commit, the check's numbers, frame times and the clip links. Update TD-17 to TD-24 in the [master list](../MASTER_LIST.md). If the afternoon plays from home through both pickups and back, say so in one line: that's what tells Paul there's something new to try.

## Don't

- Don't use Google Maps data, tiles or screenshots as geometry or textures. OpenStreetMap only, credited.
- Don't model a real school, its sign or its layout, and don't show teachers or other children.
- Don't change the house, the dragon or the family's likeness.
