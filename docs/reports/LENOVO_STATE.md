# Lenovo state · January 1, 2027

GitHub base `build/together` at `5a041e3d`. This is a source and prior review inventory. No new player, playtest, likeness approval or release. Dates below refer to work on the feature. Today's rescue commits on older prototypes preserve earlier work.

## Where to start

| Area | Newest relevant work | What carries over |
| --- | --- | --- |
| Luke and Lyla | [art/people-first](https://github.com/paulmalmquist/space_dragon/blob/4e44796a/docs/reports/2026-12-29-floorplan/portraits.md) at `4e44796a` for Luke and `f170012a` for Lyla | Separate private courtyard walk and smile studies. The branch also retires scenes. Likeness and game integration remain open. For the playable family use `lenovo/shared-cast` at `c5832080` for shared motion and SPRING, and `lenovo/horizon` at `69983c00` for the combined player review. |
| House | [lenovo/shared-cast](https://github.com/paulmalmquist/space_dragon/blob/c5832080/docs/reports/2026-12-29-floorplan/updates.md) carries the corrected two-floor walk from FLOORPLAN. [lenovo/seated](https://github.com/paulmalmquist/space_dragon/blob/d60883fa/docs/reports/2026-12-29-floorplan/seated.md) at `d60883fa` is the Lenovo playroom and acting pass. | The newest separate playroom correction is already on `build/together` at `ba6c9437` (Dec 31). Compare the two sets before bringing over a bake. HORIZON carries SEATED. |
| Yard | `lenovo/seated` at `90646b17` for the latest packed Hum shoreline, also in HORIZON. [lenovo/shared-cast](https://github.com/paulmalmquist/space_dragon/blob/c5832080/docs/reports/2026-12-29-floorplan/shoreline.md) at `134b6054` for the shared walkable lawn and fence. | Later flight scenery and turf are separate from the ground layout. Preserve the clear lawn and lake access. |
| Town | `lenovo/veranda` at `e23cf4cc` (SKYLINE), with GRADE at `423cd644`, DEW and the 23-lot pass | Newest Town Drive ground and exterior work. Store scenery requires local licensed files. [HORIZON](https://github.com/paulmalmquist/space_dragon/blob/69983c00/docs/reports/2026-12-29-floorplan/horizon.md) used that Windows player as a base. Its Git tip alone does not contain the full VERANDA source. |

## Room inventory

The [layout](../plans/HOUSE_LAYOUT.md), [cutaway geometry](https://github.com/paulmalmquist/space_dragon/blob/c5832080/src/game/home/model.ts), [walk footprints](https://github.com/paulmalmquist/space_dragon/blob/c5832080/src/game/home/blueprint.ts) and [story set](../../tools/story/set_room.py) describe separate representations. The walk has simple furniture and collision. The Hum has dressed shots of part of the ground floor. Missing includes details still awaiting confirmation or a matching implementation across scenes.

| Space | Built | Placeholder or estimate | Missing or unresolved |
| --- | --- | --- | --- |
| Entry and front door | Entry footprint, spawn and route to stairs | Door position and approach | Confirm front orientation and actual entry furnishings |
| Garage | Walkable bay, bench and two bikes. Door at stair foot in The Hum | Bay size and storage | Match fridge, shelves, hooks, van position and kitchen exit route |
| Powder room | Walk footprint, vanity and toilet. Story doorway | Fixture shapes | Round mirror, marble finish and dressed story interior |
| Dining | Table and chairs open to theater. Six places and chandelier in The Hum | Table choice and light | Confirm exact furniture and view descending stairs |
| Theater | Large TV, sectional facing it, chaise and coffee table | Window position and upholstery | Match patio glazing, curtains and small children's table across versions |
| Kitchen | Cabinets and island in walk. Two-tone cabinets, appliances, pantry, sink, stools and pendants in The Hum | Wall runs and playroom counter join | Verify the wall blocks the yard door from the fridge and confirm route to garage |
| Kids playroom | Corner TV, sofa and slider in walk. SEATED adds checks, pink kitchen, rug, toys and yard view. Dec 31 bake adds cables, cars, rocket and laptop on play table | SEATED window, counter and original seated positions | Reconcile laptop placement, wall details, couch sightline and kitchen opening in one player |
| Stairs and landing | Two-level route, treads, turn and banister. Stair backdrop behind story sofa | Rise direction and dimensions | Confirm shaded tall window, chandelier, ironwork and sightlines |
| Upstairs hall | Bedroom connections and opening to loft | Wall lengths and door spacing | Verify doors, trim and finishes |
| Primary bedroom and work corner | Bed aligned toward desk, chair, monitor stand and bedside table | Desk assignment and window alignment | Confirm Dad's workstation, monitor arrangement and exercise bike |
| Walk-in closet | Passage to bath, rods and shelf | Basic storage | Clothing and actual shelving layout |
| Primary bath | Tub, double vanity and toilet | Simplified fittings | Confirm separate toilet enclosure, mirror and curtain |
| Loft playroom | Sofa, table, homework desk and bookcase | Basic furniture | Dress-up rack, rug and window details |
| Kids bath | Narrow room, vanity, toilet and far tub | Fixture dimensions | Blue tile and window treatment |
| Laundry closet | Open bifolds and stacked units | Appliance arrangement | Verify actual units, shelves and door finish |
| Girls' bedroom | Door at stairs, bed and side table | Bed and room proportions | Confirm pink headboard, baby gate and fan |
| Luke's room | Separate modeled bedroom over garage with bed and bedside table | Entire room assignment is provisional | Confirm whether this is a distinct room and its contents |
| Rear porch and patio | Slider, covered area, chairs and planters | Seating, posts and spacing | Confirm fans, wicker set and folding table |
| Yard and pool | Pool, screen, lawn, lake, six-foot white fence, opening and dock approach. SHORELINE removed the play structure. The Hum has a liftable section and landing action | Cap style, opening width, planting and distant homes | Match pool curve, rock waterfall, mesh, hoop and planting to inventory. Verify continuity from slider to bank across scenes |

## Branches pushed in this pass

All 42 save tips below were checked against GitHub. `lenovo/state` is the 43rd branch and contains this report and the subsequent cleanup record. MANTLE includes gameplay at `3c143d63` and capture source. CROSSING preserves the observer and capture source from the CADENCE worktree. Local recordings, private references, address additions, licensed packages, generated build caches and synthetic publishing fixtures are excluded.

| Branch | Saved commit |
| --- | --- |
| `art/people-first` | `4e44796a488d718ee18c22c933c8075ab4887bcb` |
| `feat/town-drive-lab` | `156eec4aae170ef13bf60a240cffce4c72438f5e` |
| `feat/town-drive-video-slice-v005` | `25edfadcd1d89c61e0525f001c4db1afd79ee504` |
| `integrate/story-to-build` | `a644fb24bd22e3faf4a203409bd101c27f80ed8f` |
| `lenovo/bulwark-player` | `675bffd57d9312191686abc6459c8d1a2d23e42b` |
| `lenovo/canopy-player` | `71492b13c4401481e0f9753b3c2ee70c018117ec` |
| `lenovo/close-flyer-player` | `082e5ed2fd1759b173b8e2a7680ea7dced5d35bc` |
| `lenovo/crossing` | `51f31beb54e05b59b34c7ea730f3878e83bc2ef7` |
| `lenovo/dec27-errands` | `3c89a096a9c6844ef271d831c634f9e5ed10f433` |
| `lenovo/dec27-ordered` | `f40dee36b8e17f8cfa79b9f166a688af79eec865` |
| `lenovo/dec27-road` | `f41a7ee6388c83b27c24562dbfca1b3e32d9a15d` |
| `lenovo/engine-room-player` | `9de993fd85971b20815fa0d873d7e480be26a263` |
| `lenovo/flyby` | `86d4710857c77c2a8d8662a497a65a3fbc514f66` |
| `lenovo/horizon` | `69983c004cb7a6362a94e2fb77d63ee47bb9ab51` |
| `lenovo/look` | `ed6525328eae31c88c300c861fd4a6e3890ab590` |
| `lenovo/mantle` | `ee98a75ce76895b407528092ef158ade9b9c3217` |
| `lenovo/motion` | `83c16f766630db4ccdbb46d0cbabdb7fc5a45c20` |
| `lenovo/orbit-depth-player` | `b5f805f227f5a3191571348a29be17489ee6911c` |
| `lenovo/outfit` | `b67ee8cda2a07bc01f8a84a06c87dc79012a56df` |
| `lenovo/palmetto` | `1fd083283b64bbcf673eb4b1c66738126b7fcff7` |
| `lenovo/porch` | `3baa5567bd8fb7a0ecc4dfdf8dad2e349bbe8dab` |
| `lenovo/quicksilver-player` | `d124f643afa29750af2c41f8b88c1eebbb7327d8` |
| `lenovo/roster-lit-player` | `c2c397c0bf2b9e79ea102defa38ae625459700d3` |
| `lenovo/roster-studio-player` | `57485a6bb721a4c07693d11de968cb4ba03f4e24` |
| `lenovo/roster-warm-player` | `805c6658530f9bed40921c2bf4d6d185d54d62ee` |
| `lenovo/salvo-audition` | `ba549a17e5c89ac9eec94058ef9a85ab4d3927f8` |
| `lenovo/salvo-final` | `cf18cce5aa0e1b3158079edad85476266da7f8d5` |
| `lenovo/save-city` | `d208e5958639bce8aa57c45df964ad65356d37c1` |
| `lenovo/save-detail` | `b1579bb1edbdca6326ca12b311ed988b57b793d1` |
| `lenovo/save-drive` | `2bcc561dcdd72d2eac01ce79eb396ad7abf3b05e` |
| `lenovo/save-phase-settings` | `7a2ee2c11932b7fdd1a471cdaee290b0c73c0bf1` |
| `lenovo/save-unity-setup` | `a814f8421ccc9c008e475a53d44c0c60cdf61852` |
| `lenovo/seated` | `d60883faa300641d4f9fa49848a0e2833caceae2` |
| `lenovo/slots` | `88f021c228b1ca0515de3552c14c451aa9bbbaf2` |
| `lenovo/spanner-racer` | `213f297863ced0d8c7c387b2ce2884e5ed6439bf` |
| `lenovo/velvet-hum` | `eba96bb964a69dfeea115814b469d970b6b453eb` |
| `lenovo/velvet-light-player` | `4f0e30045696e0b228ac176f2c5db037f8c3eaf9` |
| `lenovo/velvet-player` | `44d33c5eca90cffd3cdbfe81cd929aa5b6730d75` |
| `lenovo/veranda` | `e23cf4cc127305e0c2cbfd8ddc10e9aa578e6941` |
| `lenovo/visual-fixes` | `115ba4030ada813c38db73ced3003b1696035768` |
| `lenovo/watchcrew-player` | `97ab137df4bd042a53ce68d0b0c1ac913b331288` |
| `quality/photoreal` | `46b1c890bf048fc0643de8e9159c6fe5b92bffe2` |
