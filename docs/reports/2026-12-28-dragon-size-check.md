# Dragon size check, first run (December 28, 2026)

**Tracking:** SD-174 · [Master list G16](../plans/MASTER_LIST.md#g16--the-dragon-size-inside-and-riding) · [Tool](../../tools/dragon_size/README.md)  
**What this is:** the output of `python3 tools/dragon_size/check.py` on `build/together`, run in the cloud sandbox. It checks a PROPOSED floor plan, not a model; nothing was run in Unity.

**What the first run changed in the spec:** the first draft put the Core on a pillar in the aisle behind the back seats. The check found no walking path past it to the Core, the planning panel or the galley, so the Core now stands beside the pilot seat, with the planning panel on the wall beside it. The first draft also had the wide shot from the galley end, where the back row is too close to frame; it now comes from the front window, looking back.

## Output

Spec: PASS · 33 of 33 checks

- PASS · Cabin and sleeping dragon fit the chest's height · 5.80 m stacked in a 6.0 m chest
- PASS · Cabin fits the chest's width · 3.6 m cabin in a 5.0 m chest, at least 0.3 m of wall each side
- PASS · Cabin fits the body's length · 8.0 m cabin in a 28.0 m dragon
- PASS · Room for a high camera over a standing grown-up · 0.75 m above a 1.95 m head, needs 0.7
- PASS · Five seats · 5 seats
- PASS · Pilot (Paul): inside the cabin and clear of everything · ok
- PASS · Pilot (Paul): 1.5 m clear ahead · ok
- PASS · Pilot (Paul): a camera 1.2 m from the face · camera at z 0.55 m
- PASS · Row 1 left: inside the cabin and clear of everything · ok
- PASS · Row 1 left: 1.5 m clear ahead · ok
- PASS · Row 1 left: a camera 1.2 m from the face · camera at z 2.65 m
- PASS · Row 1 right: inside the cabin and clear of everything · ok
- PASS · Row 1 right: 1.5 m clear ahead · ok
- PASS · Row 1 right: a camera 1.2 m from the face · camera at z 2.65 m
- PASS · Row 2 left: inside the cabin and clear of everything · ok
- PASS · Row 2 left: 1.5 m clear ahead · ok
- PASS · Row 2 left: a camera 1.2 m from the face · camera at z 4.75 m
- PASS · Row 2 right: inside the cabin and clear of everything · ok
- PASS · Row 2 right: 1.5 m clear ahead · ok
- PASS · Row 2 right: a camera 1.2 m from the face · camera at z 4.75 m
- PASS · Walk from the hatch to Pilot (Paul) without climbing over anyone · reached
- PASS · Walk from the hatch to Row 1 left without climbing over anyone · reached
- PASS · Walk from the hatch to Row 1 right without climbing over anyone · reached
- PASS · Walk from the hatch to Row 2 left without climbing over anyone · reached
- PASS · Walk from the hatch to Row 2 right without climbing over anyone · reached
- PASS · Walk from the hatch to Core without climbing over anyone · reached
- PASS · Walk from the hatch to Planning panel without climbing over anyone · reached
- PASS · Walk from the hatch to Galley counter without climbing over anyone · reached
- PASS · One wide shot holds all five seats · from z 0.3 m looking back at 54.0°
- PASS · The living dragon fits curled under the cabin floor · about 38.6 m³ of dragon in 44.9 m³ of curl (rough cylinders)
- PASS · The living dragon is smaller than the ship · 18.0 m inside 28.0 m
- PASS · Body, neck and tail add up to his length · 18.0 m against 18.0 m
- PASS · Two riders fit behind the neck · 1.5 m of saddle on a 7.0 m body

## The game today against the spec

| Part | What | Spec | Today | Meets |
| --- | --- | --- | --- | --- |
| DR-01 | Ship's wingspan | 32.0 m | 10.8 m (34% of the spec) | no |
| DR-02 | Cabin | 8.0 × 3.6 m, 2.7 m headroom | no cabin in the Unity project | no |
| DR-03 | Hatch | in the cabin floor under the neck | [0.0, -1.4, 1.5] m from the centre of a 10.8 m dragon, nothing behind it | no |
| DR-04 | Collision and chase camera | body-shaped collision; camera outside the tail at 28 m | one 3.3 m sphere; camera 8.0 m behind and 3.1 m up, inside a 28 m tail | no |

The game being short of the spec is the gap the master list tracks, not a failure of this check.
