# The prologue drive: errands and the school run

**Recorded:** December 27, 2026 · **Idea:** SD-159 · **Decision:** [prologue drive](../decisions/2026-12-27-prologue-drive.md) · **Scene:** `TownDrive.unity` · **Tracked in:** [master list G3](../plans/MASTER_LIST.md#g3--town-drive), TD-17 to TD-24

**Authority.** CONFIRMED: the purpose, errands and school pickup as the first tutorial, buckling the kids in as a basic challenge, an accurate map, and placeholder schools (Paul, December 27). PROPOSED: everything below that says how.

## What it's for

Before anyone can fly, you're Maria on an ordinary afternoon. You drive real streets, stop at real stores and pick the kids up from school. It shows who this family is before anything strange happens, and it teaches the van by using it: pulling out, stopping, turning, parking, getting out and back in.

Nothing here is a lesson screen, nothing has to be read, and nothing can be failed (the [rules that hold everywhere](../plans/STORY_TO_BUILD_HANDOFF.md#5-rules-that-hold-everywhere)).

## The afternoon (PROPOSED)

**Story copy:** [Before the Hum](../story/storybook/CH00_BEFORE_THE_HUM.md) (SD-200 to SD-205, PROPOSED, waits for Paul's read) gives these stops their words. Paul, January 1: "I think the mental portrait of a normal day is what I'm after". So it's an ordinary afternoon: Dad is working upstairs and calls about nothing much, Maria runs late for Luke, and everyone ends up on the sofa. What the day leaves on them (soil, a pink handprint, one sock, a leaf) is what Dad sees when he comes down ([decision](../decisions/2027-01-01-a-normal-day-and-an-emergency.md)). Paul also set how it starts (SD-203, CONFIRMED): New Game puts you in control of Maria, walking in third person from the kitchen and leaving from the garage, and Dad takes over once she's home with the kids ([play-through](../plans/OPENING_PLAYTHROUGH.md)).

| Stop | What Maria does | Teaches | Who's aboard after |
| --- | --- | --- | --- |
| Home | Walks out to the van, backs out of the driveway, stops at the end of the court | Gas, brake, steering, the stop sign | Nobody |
| The grocery store | Parks, carries two bags back, loads the trunk | Parking in a marked space, walking, the trunk | Nobody |
| The Home Depot garden center | Picks up bags of soil (the dragon piece stays a later beat) | A signalled left turn, a busy lot | Nobody |
| *On the way* | *You play Luna and Lyla in their classroom (SD-205)* | Stomping, looking, switching | |
| The girls' school | Joins the pickup line, Luna and Lyla climb in, buckles them | Waiting in a queue, the buckling challenge | Luna, Lyla |
| *On the way* | *You play Luke in his (SD-205)* | Running, climbing | |
| Luke's school | Same, for Luke | The challenge again, faster | Luna, Lyla, Luke |
| Home | Pulls into the driveway | Parking at home | Everyone |

The schools are invented ("Use placeholders"): generic buildings with an invented name sign, at sites the [map pipeline](../../tools/osm_town/README.md) picks on plausible streets at least 1 km from every real school. No real school, its name, its layout or a route to it appears anywhere in the repository. Two invented classrooms, with invented teachers and classmates, are shown since January 1, when Paul asked to play the kids in class while Maria drives ([SD-205](../decisions/2027-01-01-play-the-kids-in-class.md)). Nothing in them copies a real school.

At real distances the whole afternoon is about 22 km, or 22 minutes at the speed limits (the pipeline's December 27 run). After the first leg, the player can skip ahead to the next stop with a short drive-by shot (PROPOSED); the first leg is always driven.

## Buckling in

Each child climbs in on their own. Maria leans in and buckles them. The van doesn't leave until everyone aboard is buckled.

The challenge, as plain rules in [`DrivePrologue.cs`](../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Core/DrivePrologue.cs):

- The buckle's tongue slides back and forth over the latch, once every 1.6 seconds. One press while it's over the latch clicks it in.
- A miss costs nothing. After two misses or 6 seconds the latch zone grows. After four misses or 12 seconds the tongue slows and settles over the latch, so any press clicks it. With no press at all, Maria's hands click it at 15 seconds.
- Every cue is a picture or a sound: the tongue, a glow over the latch, the click and the child's reaction. No text.
- Help is recorded as help, never as mastery.
- A reload keeps who's aboard and who's buckled, and can't board anyone twice.

## Standards

Each part has a number, so the [quality loop](../plans/quality-loop.md) can measure it. *(proposed)* marks a number with no earlier source.

| ID | Part | Standard | Measured by | Today |
| --- | --- | --- | --- | --- |
| TD-17 | Streets match the map | Every street the drive uses within 3 m of its mapped centreline at the 95th percentile; 0 m of invented road *(proposed)* | [`check.py`](../../tools/osm_town/check.py) drive comparison | Residential streets 2.1 to 4.4 m. Hypoluxo 8.3 m. Jog 620 m, Lantana 1,389 m, Hagen Ranch 1,134 m off, because the loop is shrunk to 55%. 37% of the route (1,656 m) is invented. December 27 OpenStreetMap run |
| TD-18 | Map detail measured, not guessed | Every street on the prologue route has a mapped speed limit and lane count, or a dated note of where the number came from *(proposed)* | `check.py` measures | 20% of road length has a mapped limit and 21% mapped lanes in the whole area. On the route, the map gives 45 mph for Hypoluxo, Jog and Hagen Ranch Roads and 25 mph for Green Island Boulevard |
| TD-19 | No school or home route in the repository | 0 real school names, sites or school building types in any committed file or uploaded artifact; generic schools at least 1 km from real ones | `check.py` privacy checks, `tests/test_osm_town.py` | 18 mapped schools removed from the layout. Nearest generic site 1.2 km from a real one |
| TD-20 | The afternoon's stops | Errands, then the girls, then Luke, then home, in one drive. Each stop counts once across repeats and reloads | `TownDrivePrologueTests` | MEETS OUTSIDE UNITY. Not in the scene |
| TD-21 | Buckling challenge | One well-timed press latches. Any player, including one who never presses, finishes each belt within 15 s. The same timing at 30, 60, 144 and 240 frames a second | `TownDrivePrologueTests` | MEETS OUTSIDE UNITY. Not in the scene |
| TD-22 | The van waits for belts | Can't leave a pickup with an open belt; 0 fail states | `TownDrivePrologueTests` | MEETS OUTSIDE UNITY |
| TD-23 | Real signs | Stop signs 30 in (36 in multi-lane) with the bottom at 7 ft; 24 in stop bars; name blades 6 to 10 in tall with 4 to 8 in letters; overhead names 18 in; a speed limit after each turn ([MUTCD](https://mutcd.fhwa.dot.gov/), FDOT) | `TownDriveSignageTests`, `RealRouteSignageTests`; the ECHO measurements | Plan MEETS OUTSIDE UNITY. In the scene, blades are 0.48 to 0.94 m tall and 2.2 to 5 m long, two to three times real |
| TD-24 | South Florida street realism | Wins a blind vote against ECHO on the [ranked faults](../reports/2026-12-27-echo-street-review/README.md) | M5 on the next clip | ECHO is the baseline |
