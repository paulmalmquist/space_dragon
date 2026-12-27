# Decision · The Town Drive becomes the prologue: errands and the school run

**Recorded:** December 27, 2026 · **Idea:** SD-159 · **Status:** CONFIRMED owner direction for the purpose, the errands and school pickup, the buckling challenge, map accuracy, the sign and realism review, and placeholder schools. Stops, order, numbers and the challenge's rules are PROPOSED.

## Owner direction

Paul, December 27, in the space-dragon channel, after watching the ECHO clips. His message also named the two real schools; per his later answer that part is left out here.

> Drive time demo purpose should be to introduce you to the area before the ability to fly doing mundane things as Maria to set the table as an ordinary family. Initial prologue tutorial is now running errands and picking up the kids from school. [The schools named here are left out.] Dedicate resources to making the map accurate (Google Maps or whatever) and also take a look at the road signs and general realism of this video:
>
> ECHO-Unity-Windows-e8cb95c454fa-town-drive-60fps
>
> Buckling the kids in the car can be a basic challenge

Asked whether the real school names could go in the public repository:

> Use placeholders

## What it changes

- **Purpose.** The Town Drive is the game's prologue. Before anyone can fly, the player is Maria on an ordinary afternoon: errands, then picking the kids up from school. It sets the family up as ordinary people in a real place. This replaces "the family's real neighborhood at driving speed" as the purpose in the [master list](../plans/MASTER_LIST.md#g3--town-drive).
- **The tutorial is the school run.** Driving, stopping, turning, parking and getting in and out of the van are taught by doing errands, not by a lesson.
- **Buckling the kids in is a basic challenge.** The van doesn't leave a pickup until every child aboard is buckled. Rules in the [prologue plan](../world/PROLOGUE_DRIVE.md#buckling-in).
- **Map accuracy.** The drive's streets come from OpenStreetMap through the [town map pipeline](../../tools/osm_town/README.md), credited under the ODbL. Google Maps is not a data source: its terms don't allow copying its map data into a game. This supersedes the compressed arterial loop (`estimatedDistanceScale` 0.55) and the invented return connector from [SD-024](2026-10-29-neighborhood-map.md) and [SD-085](2026-10-31-town-drive-map-proportions.md): those compressed distances for a walking blockout, and Paul now asks for accuracy. How long the drive takes at real distances is handled by the stops and by skipping ahead between them (PROPOSED), not by shrinking the streets.
- **Schools are placeholders, for good.** The repository never names where the kids go to school, never places a school at a real one and never holds a route from home to a real school. The prologue's two schools are invented: "the girls' school" (Luna and Lyla) and "Luke's school". The pipeline places them on plausible streets at least 1 km from every real school and strips all school data from its output.

## Contradictions and their effect

- The drive's current goal is the dragon piece in aisle 55 at the garden center (EARTH-GC). A dragon piece is not a mundane errand. PROPOSED: in the prologue the garden center is an ordinary errand (bags of soil), and the dragon piece pickup stays its own later story beat. Reversible; the existing pickup code stays.
- The [neighborhood decision](2026-10-29-neighborhood-map.md), the [map plan](../world/NEIGHBORHOOD_MAP.md), the reference log, the ledger, status, vision and inbox named two real schools as landmarks, from Paul's October 29 words. On December 27 those names were replaced with placeholders in the current files, without mapping either name to either child; earlier commits still hold the old text, which this change doesn't rewrite. Reference rows NR-04 and NR-05 are retired.
- The [SD-052 override](2026-10-30-town-drive-detail-override.md) lifted the Town Drive's privacy rule for the house and the route. This decision narrows it for schools only, on Paul's own later word.

## Scope

Documentation, the map pipeline, engine-free rules and their tests. The Unity scene, the art and the street geometry are the Lenovo's ([prompt 15](../plans/astra/15-prologue-drive.md)). Not in scope: new story beyond the prologue's errands, dialogue, school interiors, other children or teachers as characters, or a cloud build (none until a milestone, per the [budget](../plans/quality-loop.md#cloud-build-budget)).
