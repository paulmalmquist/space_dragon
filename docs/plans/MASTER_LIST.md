# Space Dragon master list

**[Watch Unity recordings by scene](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips)** · [Which build is this?](../../REVIEW_ENVIRONMENTS.md#which-version-should-i-open) · [Run the checks](../../TEST_ENVIRONMENTS.md)

**Started:** December 27, 2026 · **Branch:** `build/together` · **Kept by:** the [quality loop](quality-loop.md), every cycle · **Tracking:** SD-155, SD-156

Every place the game is played or reviewed, what it's for, the parts that make it good, a number each part has to reach, and what that number is today. The [quality loop](quality-loop.md) takes its next job from the top of the gap table and writes the new value back here.

## What Paul asked for (CONFIRMED, December 27, 2026)

> Get me a master list of review and gameplay environments and the purpose they serve. Get the purpose broken into sub features (somewhat granular) and start working off measurable progress and standards in order to perfect these features. Have all purposes and sub features tie back to a part of the story or vision I've articulated

> Then bring the list up with candidates for deprecation so we avoid this confusion and I can start to see legitimate progress

The standards, the numbers and the ranking below are PROPOSED. A number marked *(proposed)* has no earlier source and can be changed by the loop when it learns better; one with a link comes from that document. On the [deprecation list](#candidates-for-deprecation), Paul retired 12 of 14 the same evening ("Ok go with your gut"); see the [decision](../decisions/2026-12-27-retire-side-environments.md).

**This is the one list** (D10, retired December 27). [REVIEW_ENVIRONMENTS.md](../../REVIEW_ENVIRONMENTS.md) and [TEST_ENVIRONMENTS.md](../../TEST_ENVIRONMENTS.md) keep only the commands and the hand checklists.

[Gap table](#the-gap-table) · [The dragon's size](#g16--the-dragon-size-inside-and-riding) · [What each part serves](#what-each-part-serves) · [How things are measured](#how-things-are-measured) · [Gameplay environments](#gameplay-environments) · [Review environments](#review-environments) · [Candidates for deprecation](#candidates-for-deprecation) · [Change log](#change-log)

## The gap table

**Gap = distance × weight**, highest first. On a tie, the Day 1 to Day 2 route comes first, then the Dogfight.

- **Distance:** 3 = not built, or nothing can measure it yet · 2 = measured and short of the standard, or built but switched off · 1 = meets it outside Unity, or one small miss, but nobody has seen or measured it in a real build · 0 = meets the standard in a real build.
- **Weight:** 3 = Paul's own words since December 25 (photoreal, 3D assets, smooth motion, the Dogfight asks, one game) · 2 = a confirmed vision line or story beat · 1 = supports one.

Values are from the receipts linked in each row's section, read on December 27, 2026, and for G16 from the code and export receipts on December 28.

| Rank | Part | Gap | Today | Standard | Next action |
| ---: | --- | ---: | --- | --- | --- |
| 1 | [VIS-01](#g14--the-look-across-scenes) / [TD-14](#g3--town-drive) The street lit by its sky | 9 | Fixed three-colour ambient, one generated sky captured once, linear fog 210 to 420 m (`TownDriveLighting.cs`, read December 27) | Ambient and reflections from a real afternoon sky, probe volumes baked along the route, sun matched to the sky; wins the fixed-view vote ([research](../research/2026-12-27-visual-uplift.md)) | Lenovo: [prompt 19](astra/19-visual-uplift-on-the-lenovo.md) part A |
| 2 | [VIS-02](#g14--the-look-across-scenes) Ground cover and street wear | 9 | Lawns and verges are a flat tiled texture with a hard kerb line; asphalt has no cracks, stains or tyre marks; no decals in any scene | Decals placed from the road data and grass that stands up near the camera; wins the vote; street p95 under 33 ms | Lenovo: [prompt 19](astra/19-visual-uplift-on-the-lenovo.md) part B |
| 3 | [VIS-03](#g14--the-look-across-scenes) Air: haze and sun shafts | 9 | Linear fog only; distance doesn't fade toward the sky | Height haze and low-cost sun shafts on the street; wins the vote; frame time holds | Lenovo: [prompt 19](astra/19-visual-uplift-on-the-lenovo.md) part C |
| 4 | [VIS-05](#g14--the-look-across-scenes) Buildings with depth | 9 | Boxy houses and shop fronts, uniform stucco, flat windows (ECHO frames) | Trim, roof tile and stucco materials and windows with a room behind them on every building the drive passes within 30 m; wins the vote | Cloud: CC0 materials and an interior-mapping shader on an `art/facades` branch; then the Lenovo |
| 5 | [DF-12](#g5--dogfight) Orbit scenery | 9 | Soft, low-resolution nebula sky, with no star map yet. The Earth's light, air and passing ground are written and off; the light and air won 4 of 4 on sketches ([review](../reports/2026-12-28-clip-review/README.md)) | A real star map and an atmosphere rim; passes the look bar from the chase view; the dragon still reads | Lenovo: [prompt 19](astra/19-visual-uplift-on-the-lenovo.md) part E, starting with `-dogfightNewLooks all` |
| 6 | [DR-02](#g16--the-dragon-size-inside-and-riding) The cabin inside the dragon, with room for scenes (P20) | 9 | A grey-box blockout exists outside Unity ([plan](../../assets/game/dragon_cabin/v1/cabin-plan.svg)); measured from its own vertices it passes the [size check](../../tools/dragon_size/README.md#the-built-cabin-dr-02), 33 of 33. Not in Unity | 8 × 3.6 m floor, 2.7 m headroom, five seats, the Core, the panel and a galley; a camera 1.2 m from every face; one wide shot holds all five | Lenovo: import the blockout into a test scene, film the wide shot and a 1.2 m two-shot of each seat, and check people seated in it with the Tripo family figures |
| 7 | [DR-05](#g16--the-dragon-size-inside-and-riding) The dragon as one of the family (P20) | 9 | Story drafts only | A look, a sound or a move of his own in every scene where the family is together | List the family scenes and write his reaction into each, then a check that none lacks one |
| 8 | [DR-06](#g16--the-dragon-size-inside-and-riding) Food out of thin air, and the chicken fingers joke (P22) | 9 | Story plan only | On the counter within 1 s; how the family recharges and stocks the bag; back once a world and in the finale | Rules outside Unity with the cabin's counter (DR-02), together with SU-04; lines for Paul to keep or cut |
| 9 | [SU-04](#g12--mommys-block-and-supplies) Recharge and stock up at the dragon (P23) | 9 | Packing before leaving exists; no recharge | Back aboard: everyone full once per return; the bag stocked from the dragon's food | Engine-free recharge rule beside `MissionSupplies`, with tests |
| 10 | [SU-05](#g12--mommys-block-and-supplies) Out on a mission, gather and craft (P23) | 9 | A plan for gathering walks only | Two or three found things make one item on the spot, never failing, never stopping the mission | Engine-free crafting rules with picture recipes, using each world's gathered things (SD-144) |
| 11 | [FIN-09](#g15--the-finale-morrow) The dragon back to a real organic dragon (P19) | 9 | No plate-off look; the Oscar dragon is organic under its plates | Living scales and wings on the same rig, winning a blind vote against the mecha look, with flight smoothness unchanged | A switched-off organic look on the Dogfight rig, voted blind. No finale level |
| 12 | [FIN-04](#g15--the-finale-morrow) Luna makes matter of any shape and size (P19) | 9 | Not built | Five shapes at three sizes, within 0.3 s, never failing, never trapping anyone | Engine-free shape rules and tests, as PartyGuard was done. No finale level |
| 13 | [FIN-10](#g15--the-finale-morrow) The dragon and family's coordinated attack (P19) | 9 | Not built | One call, all six visible, five of six in frame, lands on a weak spot | Rules and a framing check outside Unity once control in the fight is settled (FIN-03 is OPEN). No finale level |
| 14 | [FIN-17](#g15--the-finale-morrow) Freeing the dragon starts the final fight (P21) | 9 | Not built | Straight after the blink, all five take part, one unbroken shot, ends on Morrow's arrival | Write the scene as rules outside Unity. No finale level |
| 15 | [FIN-16](#g15--the-finale-morrow) Riding behind the dragon's neck (P20) | 9 | Not built | Two riders; leap off or swing back on at any moment with no jolt growth | Mount and dismount rules and a smoothness meter outside Unity, as DF-14. No finale level |
| 16 | [RV1-03](#r1--the-lenovo-windows-players-and-phase-0) The Lenovo build is current | 6 | Four Lenovo Windows players stamped STARDUST `29429360`. The shared branch now includes SUNBEAM | The newest code word is built and timed on the Lenovo within a day of its merge *(proposed)* | Check the next combined player against its own stamp |
| 17 | [HUM-02](#g1--chapter-one-the-hum) Chapter one frame time | 6 | Lenovo at 1366 × 768, indoor p95 8.11 ms, eight frames over 33 ms in the first minute | 95% of frames under 16.7 ms at 1366 × 768 indoors, none over 33 ms in a minute ([quality loop](quality-loop.md#the-bar-as-things-a-machine-can-check)) | Check the Countdown hitch and repeat on the same device |
| 18 | [TD-24](#g3--town-drive) South Florida street realism | 6 | Road edges and wires won on v002. Four treatments remain off | The next street clip wins a blind vote against ECHO | Compare the complete matched trip to ECHO |
| 19 | [LY-01 to LY-03](#g11--lylas-scan-across-her-chapters) Lyla's scan marks weak spots and reveals enemy and area information | 6 | Rules cover five machines of two types and 12 area targets in CH03 and CH06. No playable scan in those chapters yet | Every enemy type has a weak spot the scan marks; every enemy and every chapter's open area gives its information as pictures and sound, never text | Bind the first playground iguana to a ring, tell and sound. Check how the cues read in play |
| 20 | [HUM-16](#g1--chapter-one-the-hum) Palm shade, puddle and boot flames | 6 | Written and off. Each won its blind vote on sketches, 4 of 4 ([review](../reports/2026-12-28-clip-review/README.md)) | Each wins again in a Windows player and switches on, with frame time held | Lenovo: film The Hum with `-storyNewLooks all` after [prompt 20](astra/20-calm-hands-on-the-lenovo.md), then a vote for each |
| 21 | [FC-03](#g2--first-contact-older-route-house-pod-and-space-blocks) / [TD-06](#g3--town-drive) Photoreal look tier on by default | 6 | The recovered `SD_HOUSE_LOOK` and `SD_TOWN_LOOK` trials are on `build/together` and remain off. The default DAYSTAR street surfaces are a separate change | Tier on, after the fixed views win a blind vote and frame time holds | Bake, capture the 17 fixed views on and off, then run the blind ballots on the Lenovo |
| 22 | [FC-04](#g2--first-contact-older-route-house-pod-and-space-blocks) / [TD-08](#g3--town-drive) / [DF-08](#g5--dogfight) Eight winning models in the game | 6 | 8 of 8 seen in Unity. [Seven preferred](../reports/2026-12-27-beacon/README.md), original desk retained, 0 switched on. The sofa, fighter, sedan and van were shown with [misread bump maps](../reports/2026-12-28-screenshot-judge/README.md#bump-maps-were-read-as-colors), now fixed | Each one wins again in the real game view and switches on | New pictures of those four from the next build, then `SD_NIGHT_MODELS=1` trial captures on the Lenovo and a vote per slot |
| 23 | [FC-05](#g2--first-contact-older-route-house-pod-and-space-blocks) / [TD-15](#g3--town-drive) Texture detail | 6 | The Hum room median 0.587 px/cm (0.294 estimated on web). The 439 sampled street strips reach 4.923 px/cm at the median | About 5 pixels a centimetre indoors up close, 2.5 on the street ([quality loop](quality-loop.md#the-bar-as-things-a-machine-can-check)) | Inspect the closest chapter props in a player before spending more texture memory. Check buildings separately |
| 24 | [TD-12](#g3--town-drive) Town Drive cloud build and clip | 6 | The ECHO and STARDUST 60 fps garden trips are both available | One 30-second comparison per build | Align the films by street events for a direct comparison |
| 25 | [DF-05](#g5--dogfight) Mecha armor panels | 6 | Visible with no shader failure, but held: turning them off improved p95 on both Lenovo passes | Panels on with p95 no worse than all-off plus 0.1 ms *(proposed)* | Measure audio without panels separately, as the Lenovo asked, then cut the panel cost |
| 26 | [DR-01](#g16--the-dragon-size-inside-and-riding) The ship's size (P20) | 6 | Oscar 10.8 m across, about a third of 32 m | 28 m nose to tail, 32 m across, within 5% | Compare the full scale against today in a side by side first, then rescale the export together with DR-03 and DR-04 |
| 27 | [DR-04](#g16--the-dragon-size-inside-and-riding) Flying at the new size (P20) | 6 | A 3.3 m sphere and a camera 8 m behind | Body-shaped collision; P4's layout kept at 28 m | A collision and camera rule that scales with the dragon, tested outside Unity, then one clip |
| 28 | [DR-03](#g16--the-dragon-size-inside-and-riding) The hatch opens into the cabin (P16, P20) | 6 | Hatch 1.4 m under a 10.8 m model, no cabin | The boarding run leaves and returns through the cabin floor under the neck | Move the hatch with the rescale and check it against DR-02's cabin |
| 29 | [SU-03](#g12--mommys-block-and-supplies) Packing scene (P14) | 6 | Rules pass outside Unity; no scene | Maria packs by pictures before every field mission | Design the packing moment at the front door, then build it |
| 30 | [VIS-06](#g14--the-look-across-scenes) Unity 6.7 LTS look features | 6 | Project on 6000.6.7f1. Unity 6.7 LTS (December 4, 2026) adds GTAO, screen-space reflections, Surface Cache GI and AgX to URP | A copied project on 6.7 passes every suite and the trial views win; merge decided separately | Paul said yes (December 27). Lenovo: [prompt 19](astra/19-visual-uplift-on-the-lenovo.md) part F, installed beside 6.6 and compared before switching |
| 31 | [PG-07](#g6--lukes-playground) The Playground's night can be seen | 6 | Written and off. Won its blind vote on sketches, 10 of 10 ([report](../reports/2026-12-28-playground-night/README.md)) | Wins again in the Windows player and switches on, with PG-01's frame time held | Lenovo: [prompt 19](astra/19-visual-uplift-on-the-lenovo.md) part C, step 5 |
| 32 | [FIN-05 to FIN-08](#g15--the-finale-morrow) The other evolved powers, PROPOSED | 6 | Proposed only | Each as its row in G15 | Paul keeps or cuts each one first |
| 33 | [HUM-04](#g1--chapter-one-the-hum) Feet stay planted | 3 | No planted foot moves over 2 cm at 30, 60 or 240 fps or on uneven frames, and hips dip 9 cm at most to reach a foot, not 16 ([report](../reports/2026-12-28-rolling-heels/README.md)). At rates in between, 1 to 4 of about 225 steps go up to 2.6 cm. Not yet seen in a player | Planted feet move under 2 cm per step outside cuts *(proposed)* | Lenovo: [prompt 20](astra/20-calm-hands-on-the-lenovo.md), with and without `-storyOldMotion heels` |
| 34 | [HUM-14 and HUM-15](#g1--chapter-one-the-hum) The Hum's hands and camera | 3 | Blocks and held hands touch, and no shot cuts off anybody's eyes for half a second ([review](../reports/2026-12-28-clip-review/README.md)). Not yet seen in a player | The same in a Windows film | Lenovo: [prompt 20](astra/20-calm-hands-on-the-lenovo.md) |
| 35 | [DF-16](#g5--dogfight) Boarding in the Dogfight | 3 | The suit stops at the enemy and at the hatch, and the view follows calmly ([review](../reports/2026-12-28-clip-review/README.md#measured-boarding)). Not yet seen in a player | The same in a Windows film, with the dragon in view while the suit climbs in | Lenovo: [prompt 19](astra/19-visual-uplift-on-the-lenovo.md) part E |
| 36 | [PB-03](#g12--mommys-block-and-supplies) Party block in play (P14) | 3 | Mom’s dome covered Luke and stopped the iguana as a sidekick | Maria's dome stops hits on the whole party in Luke's Arena | Check audio and coverage with Mom leading |
| 37 | [TD-07](#g3--town-drive) Poles, mailboxes and bins | 3 | The four blind winners are on. The [Windows review](../reports/2026-12-27-meteor/README.md) shows their ground contact and both detail transitions at the mailbox, bin, street light and garden fence. The white fence keeps its original shape | Each wins its blind vote and switches on | Rework the white fence and check the garden bars for shimmer on a moving approach |
| 38 | [PG-03](#g6--lukes-playground) / [AR-05](#g7--lukes-arena) Hero and arena smoothness meters | 3 | Both meet the growth target outside Unity. Arena (HALO): dodge 1.00×, lunge 1.07× from 60 to 240 Hz. Playground (METEOR): a sprint, jump, two swings and a landing peak at 1,055 m/s² at 240 Hz, 1.07× the 144 Hz value (was 9,792, 1.67×); the kerb south of the house glides instead of popping 34 cm. The Windows Arena checks passed at 60 Hz and uncapped. Playground passed both directions over the step and the two swings in the Windows player | Jolt does not grow with frame rate, as the Dogfight and Town Drive meters require | [Watch the step and two swings](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-playground-39d530063f35/playground.mp4) and check the feel by hand |
| 39 | [HEL-01 to HEL-03](#g13--helmets) Helmets (P15) | 3 | Five built; [20 of 20 views pass the judge](https://github.com/paulmalmquist/space_dragon/actions/runs/52192038248) (Maria's back 44.1 → 46.3); Paul hasn't seen them | Five pass the judge, then Paul picks which switch on | Show Paul the line-up and ask which switch on (suits are his) |
| 40 | [HUM-13](#g1--chapter-one-the-hum) The close look at the pod | 3 | Three looks, 14 voiced lines and no edit in the [yard sequence](../reports/2026-12-27-pod-up-close/README.md). The workshop recognized 13/14 | 30 to 50 s between "Everybody stay together" and the fence, with voices; every line heard clearly; no line gap over 8 s; a view per look; the seam sign sits on the pod | Have a listener check p15 at about 0:39 in the Windows film |
| 41 | [DF-06](#g5--dogfight) Recorded flight sound heard | 3 | [ECHO](../reports/2026-12-27-cloud-films/README.md#echo--dogfight) played five recorded cues. Offline mean −23.3 dBFS, 0.4 dB above the reference | Heard in a build, no 8-bit cue left in flight, mix within 2 dB of the December 25 all-on mix (−23.7 dBFS) *(proposed)* | Compare on speakers and headphones in a live Windows run with prompt 14 |
| 42 | [VIS-04](#g14--the-look-across-scenes) Steady edges (STP) | 3 | FXAA, SMAA or 2× MSAA; no temporal anti-aliasing or upscaling | STP at 0.77 render scale on Windows wins a 40 mph clip vote with no smeared text | Lenovo: [prompt 19](astra/19-visual-uplift-on-the-lenovo.md) part C |
| 43 | [TD-18](#g3--town-drive) Map detail measured, not guessed | 2 | [December 27 sources](../reports/2026-12-27-echo-street-review/README.md#lenovo) for all 56 sections, including estimates | Every street on the prologue route has a mapped or dated source | Compare the player dashboard and sign placements with the same data |
| 44 | [TD-04](#g3--town-drive) Look-around orbit (Q and E) | 2 | Chase view peaks at 180.56 rad/s² at 240 Hz and 175.90 on uneven frames. The old orbit peaked at 1,920 at 240 Hz | Same meter as the steering: peak jolt under the spring's ceiling at every frame rate | Try Q and E in the road chase view in a Windows player |

## What each part serves

Every row below points to one of these by its tag.

### Paul's words to this channel, December 25 to 27 (CONFIRMED)

| Tag | Paul's words | Where it's recorded |
| --- | --- | --- |
| **P1** | "photo realistic, gta V level (not 6) is reasonable" | [Quality loop](quality-loop.md#what-paul-asked-for-confirmed-december-25-2026), SD-155 |
| **P2** | "Just keep upgrading the 3D assets and work around whatever problems you might have" | Same |
| **P3** | "The other thing is making the motion smooth and lifelike" | Same |
| **P4** | "Yeah" to the Dogfight chase camera: behind and a little above, ship in the lower third, trails on turns, banks only part way, widens on boost, shakes only on hits | Same |
| **P5** | "the barrel roll isn't very smooth, sounds are all pretty lo fi 8 bit" | Same |
| **P6** | "Need the dragon to bit a bit more mecha and show the variation in boosting and breaking through propulsion animation" | Same |
| **P7** | "can you put a code word and list of enhancements I can expect" | [Quality loop, code words](quality-loop.md#code-words) |
| **P8** | Yes to a 30-second side by side for each build | [Quality loop, clip](quality-loop.md#the-before-and-after-clip) |
| **P9** | "Real recorded sound", from "All four" | SD-157, [ledger](../project/IDEA_LEDGER.md) |
| **P10** | "Those mini games are not helpful and not really part of the overall vision" and "Just please make the game" | [Decision](../decisions/2026-12-25-just-make-the-game.md), SD-156 |
| **P11** | The two December 27 asks above: measurable standards, and deprecation candidates "so we avoid this confusion" | This page |
| **P12** | "Lyla scans weak spots and reveals information about enemies and areas" (December 27) | This page, [G11](#g11--lylas-scan-across-her-chapters) |
| **P13** | The Town Drive "should be to introduce you to the area before the ability to fly doing mundane things as Maria"; the "prologue tutorial is now running errands and picking up the kids from school"; "making the map accurate"; "look at the road signs and general realism"; "Buckling the kids in the car can be a basic challenge"; schools: "Use placeholders" (December 27) | [Decision](../decisions/2026-12-27-prologue-drive.md), [prologue plan](../world/PROLOGUE_DRIVE.md), SD-159 |
| **P14** | "Mommy's party mechanics block for the whole party, everyone else blocks for just themselves. Mommy is in charge of supplies before embarking on a mission." (December 27) | SD-161, SD-162, [decision](../decisions/2026-12-27-party-block-supplies-helmets-boarding.md), [G12](#g12--mommys-block-and-supplies) |
| **P15** | "Put helmets on everyone (more daft punk than power ranger looking)" (December 27) | SD-163, [brief](HELMETS_BRIEF.md), [G13](#g13--helmets) |
| **P16** | "deploying a family member out of the dragon during a dogfight, docking onto an enemy, dismantling it and flying back into the dragon on demand. The camera would follow the family member" (December 27) | SD-164, [decision](../decisions/2026-12-27-party-block-supplies-helmets-boarding.md), [G5](#g5--dogfight) DF-13 to DF-17 |
| **P17** | "Ok let's also extend the scene of discovering the box and do some exposition there" (December 27) | SD-165, [ledger](../project/IDEA_LEDGER.md), [inbox](../../ideas/INBOX.md) |
| **P18** | "we are still not quite where i want to be visually and graphically", with the soulsgamedev channel for the research queue (December 27) | SD-166, [research](../research/2026-12-27-visual-uplift.md), [G14](#g14--the-look-across-scenes) |
| **P19** | "Final boss fight is against morrow with all 5 as adults with kids powers evolved. Lunas sticky goo has evolved into creating matter of any shape and size on command for example.  Coordinated attack of the space dragon vehicle (now back to a real organic dragon and the family flying around" (December 28), then: "“Flying around” was the end… they are all battling morrow who is in a controlled area but can also fly. Thinking about it, the parents should be rescued by the kids in this act" | SD-173, [decision](../decisions/2026-12-28-finale-against-morrow.md), [G15](#g15--the-finale-morrow) |
| **P20** | "The dragon is an unofficial family member … can be mounted more traditionally (let’s establish size of dragon so while mechanical, he fits the family inside of him with enough room for scenes) and also can be mounted behind the neck for this part too" (December 28) | SD-174, [decision](../decisions/2026-12-28-the-dragon-family-size-and-freedom.md), [G16](#g16--the-dragon-size-inside-and-riding) |
| **P21** | "Working backwards from this scene, it would be nice if triggering the space dragon ‘s freedom from the quiet or stasis he has found as a machine imposed by his brother morrow he is now back to an organic, mortal being and it triggers the final showdown" (December 28) | SD-175, [decision](../decisions/2026-12-28-the-dragon-family-size-and-freedom.md), [G15](#g15--the-finale-morrow) |
| **P22** | "The dragon can materialize any food and the kids request their usual staples as an inside joke (chicken fingers and French fries) ice cream etc" (December 28) | SD-177, [decision](../decisions/2026-12-28-the-dragon-family-size-and-freedom.md#food-out-of-thin-air-sd-177), [G16](#g16--the-dragon-size-inside-and-riding) |
| **P23** | "No they are the way you recharge between missions and stock up before you leave. Anything while out requires gathering and crafting" (December 28) | SD-178, [decision](../decisions/2026-12-28-the-dragon-family-size-and-freedom.md#food-out-of-thin-air-sd-177), [G12](#g12--mommys-block-and-supplies), [G16](#g16--the-dragon-size-inside-and-riding) |

### The confirmed vision and story

| Tag | Line | Source |
| --- | --- | --- |
| **V1** | Linear story: Earth builds the dragon, then four worlds and Viera with five missions each, and the family moves to Viera | [Campaign structure](../story/CAMPAIGN_STRUCTURE.md), [vision](../project/VISION.md) |
| **V2** | A small, familiar Florida neighborhood: home, the lake, the gate, Jog Road, the Home Depot at Lantana and Jog | SD-024, SD-026, SD-052, [vision](../project/VISION.md) |
| **V3** | "The game must feel right": AAA care in a bounded world | SD-022, [game feel](../engineering/GAME_FEEL.md) |
| **V4** | Nobody can lose, nothing has to be read, help always gets you through | [AGENTS.md](../../AGENTS.md), [handoff rules](STORY_TO_BUILD_HANDOFF.md#5-rules-that-hold-everywhere) |
| **V5** | A dragon-shaped spacecraft: metal, visible wing propulsion, a steady head, a closer view, controlled rolls, twin lasers and charged breath | SD-086, [vision](../project/VISION.md) |
| **V6** | Fighter-jet flight with one pilot | [Alley-oops and jet flight](../decisions/2026-10-29-alley-oops-and-jet-flight.md) |
| **V7** | Keyboard first on the Lenovo; controller as a bonus | [Input decision](../decisions/2026-10-29-keyboard-first-input.md) |
| **V8** | Live spelling while flying and dodging in the Dogfight | SD-041, [decision](../decisions/2026-10-30-live-spelling-flight.md) |
| **V9** | Dad's blade at "ghost of Tsushima combined with Darth Vader" precision; weapons only strike the gold | SD-149, SD-147, [Dojo brief](DADS_DOJO_BRIEF.md) |
| **V10** | At most three family members on a mission: a leader and a sidekick with a sidekick button | [Campaign structure](../story/CAMPAIGN_STRUCTURE.md) |

### Story beats the scenes stand in for

| Beat | Chapter | Scene that serves it today |
| --- | --- | --- |
| **CH01** The Hum, Day 1 | [Chapter 1](../story/storybook/CH01_THE_HUM.md) | G1 The Hum; G2 is the older version |
| **CH03** Space Blocks | [Chapter 3](../story/storybook/CH03_SPACE_BLOCKS.md) | G2's Space Blocks route |
| **PROLOGUE** Maria's errands and the school run, before anyone can fly | [Prologue plan](../world/PROLOGUE_DRIVE.md) | G3 Town Drive |
| **EARTH-GC** Garden-center recovery, an extra stop (in the prologue the garden center is an ordinary errand) | [Handoff](STORY_TO_BUILD_HANDOFF.md) | G3 Town Drive, later |
| **CH04** Rooftop Stars, Luke's tether to the skylight | [Chapter 4](../story/storybook/CH04_ROOFTOP_STARS.md) | G6 Playground (movement only) |
| **CH09** The Answer: assembly, first flight, the street encounter | [Chapter 9](../story/storybook/CH09_THE_ANSWER.md) | G4 Launch and Orbit, G5 Dogfight |
| **ACT II travel** The Gravel Run and the other lanes between worlds | [Front to back](../story/SPACE_DRAGON_FRONT_TO_BACK.md) | G5 Dogfight |
| **ACT II vault** Luke's stealth among sleeping Tidy-bots | [Handoff test labs](STORY_TO_BUILD_HANDOFF.md#4-test-environments) | G7 Arena |
| **Lyla's chapters** CH01 (scans the Core), CH03 (learns Scan), CH06 Parking Lot Chase (she leads; inside-scan), CH11 (scan from the sky in the first alley-oop), CH13 The Canal Gates (she leads) | [Storybook](../story/storybook/README.md), [suit abilities](../story/SUIT_REVEALS_AND_STARTING_ABILITIES.md) | G11, built inside each chapter |
| **FINALE** The last fight, at the end of the secret Earth act | [Machine god, the last fight](../story/MACHINE_GOD_AND_ELEMENTAL_SUITS.md#the-rescue-and-the-last-fight), [front to back](../story/SPACE_DRAGON_FRONT_TO_BACK.md) | G15, not built and not to be built yet |
| **THE SHIP** The family rides inside the dragon from CH09's first flight to the secret act: five seats, the Core, the planning panel, the galley | [Front to back](../story/SPACE_DRAGON_FRONT_TO_BACK.md), [size](../decisions/2026-12-28-the-dragon-family-size-and-freedom.md#the-size-proposed-numbers-confirmed-requirement) | G16; no cabin exists yet |
| **THE FAMILY'S FIGURES** All five people in every chapter, as children and, in the finale, as grown-ups and older parents (SD-176) | [Characters plan](CHARACTERS_PLAN.md), [phone shot list](CHARACTER_PHOTO_SHOT_LIST.md), [today's turnarounds](../reports/2026-12-28-character-turnarounds/README.md), [Tripo figures, off](../reports/2026-12-28-tripo-family/README.md) | Every group; G13 helmets; FIN-02; Lenovo [prompt 24](astra/24-tripo-family-figures.md) · [five rigs verified, disabled](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-28-tripo-family/README.md) |

CH02 The Passenger, the first mission, has no scene yet. That's story work, not quality work, so it isn't in the gap table.

## How things are measured

| Tool | Measures | Runs where | Today |
| --- | --- | --- | --- |
| **M1** Phase 0 timed autopilot ([runner](../../tools/phase0/README.md)) | p95, p99, frames over 33 ms, slowest 1%, load time, memory | Lenovo only | Last run December 25 |
| **M2** Smoothness meters (`SmoothnessMeterTests`, `TownDriveSmoothnessTests`, walk meter) | Peak jolt at 30, 60, 144 and 240 frames a second and on uneven frames; fails when it grows with frame rate. The walk meter adds foot slide, sinking hips, feet under the floor, turn speed and shoulder drift over all of chapter one, and whose head each shot cuts off | Cloud, outside Unity | Dogfight, Town Drive steering, chapter one walking and camera |
| **M3** Engine-free rule tests and parity harnesses | Game rules step for step | Cloud and GitHub | 430 Dogfight (ECLIPSE), 108 First Contact, 129 town journey, 22 stamp, 33 dragon size ([`tools/dragon_size`](../../tools/dragon_size/README.md)), others |
| **M4** Unity EditMode tests | The same in the real engine | Lenovo, cloud build | Last counts December 25 |
| **M5** Blind ballots ([night shift](../../tools/night_shift/README.md)) | Two fresh agent readers pick between shuffled before and after views, in both orders | Cloud | Readers 10/10 on calibration |
| **M6** Cloud WebGL verify ([runner](../../tools/unity/verify-hum.mjs)) | Title, pause, eleven beats, Day 2 after reload, one note and saved map | GitHub and Unity Build Automation | [WebGL #8](../reports/2026-12-27-beacon/README.md#aperture-webgl-8) passed all 11 beats and three reloads |
| **M7** Clip tool ([clip](../../tools/clip/README.md)) | Scripted 2–3 minute gameplay clips at 60 fps and separate 30-second comparisons | Unity Windows | [DAYBREAK](../reports/2026-12-27-cloud-films/README.md) through flight, bedtime and sunrise |
| **M8** First-night checks ([receipt](../reports/2026-12-25-first-night/README.md)) | Plays itself, idle run, body-part jumps, speech recognizer on every line | Wine, no graphics card | December 25 |
| **M10** Screenshot judge ([tool](../../tools/screenshot_judge/README.md)) | Lighting, shadow contact and texture detail from 0 to 100, for every screenshot, for the same shot in two builds, and for each old and new model. Switches a losing model off by itself, and can't switch one on | Cloud, after `build`, `fetch`, `photos` and `street-photos`, or by hand | [Agrees with all 8 blind votes](../reports/2026-12-28-screenshot-judge/README.md) on AURORA and BEACON. Compared the shots of five web builds |
| **M9** Human play | Feel, fun, being stuck, sound | The family's computer | Not yet. Kept separate from M1 to M8 always |
| **Missing** | Texel density in the scene files, camera spring outside the Dogfight, loudness per scene, picture contrast of the hero | Nowhere | See the gap table |

**Status words:** **MEETS** (a real build met it), **MEETS OUTSIDE UNITY** (tests pass, no build has shown it), **BELOW** (measured short), **OFF** (built but switched off), **NOT MEASURED** (a tool exists, nobody ran it), **NO TOOL**, **NOT BUILT**. Programs and AI readers are never a playtest ([quality gates](../engineering/QUALITY_GATES.md)).

## Gameplay environments

The places the family plays. Ordered by the story.

### G1 · Chapter one, "The Hum"

**What it is:** one continuous six-minute Unity scene from the title to bed, inside the First Contact player ([how it's built](../engineering/THE_HUM.md)). **Purpose:** the game's first chapter, played straight through. **Serves:** CH01, P10 (it is "the game", not a mini game), V4, V1.

| ID | Sub-feature | Standard | Measured by | Today | Status |
| --- | --- | --- | --- | --- | --- |
| HUM-01 | Plays from title to bed | Eleven scenes in order, no errors, under seven minutes when it plays itself | M8 | 317.9 s on Wine. [DAYBREAK Windows #3](../reports/2026-12-27-hum-timing/README.md) ran all 11 beats in 342.73 s. The title and saved map also passed | MEETS · Windows #3 |
| HUM-02 | Frame time | 95% under 16.7 ms at 1366 × 768, none over 33 ms in a minute | M1 | STARDUST `29429360`, Lenovo at 1366 × 768. Indoors p95 8.11 ms. The first minute had 8 intervals over 33 ms, peaking at 84.84 ms during Countdown | BELOW |
| HUM-03 | Bodies move smoothly | No sudden speed change in heads, hands, feet or hips except at cuts: at 240 fps no joint jumps 2 cm in a frame and no turn starts or stops by 60° a second *(proposed)* | M2 walk meter | Biggest jump 1.62 cm and sharpest turn 41° a second at 240 fps. With the old movement 99 cm and 520° ([receipt](../reports/2026-12-27-walking-meter/README.md)) | MEETS OUTSIDE UNITY |
| HUM-04 | Feet stay planted | Under 2 cm of slide per planted step. On level ground, hips dip under 10 cm for a grown-up's size at 60 fps *(proposed)* | M2 walk meter (`tools/unity/walk-meter/run.sh`) | [GRAVITY](../reports/2026-12-28-rolling-heels/README.md): longest slide 1.99 cm at 30 fps, 1.95 at 60, 1.86 at 240 and 1.87 on uneven frames. At 45, 75, 100 and 144 fps, 1 to 4 of about 225 steps go up to 2.6 cm. Hips dip 9.1 cm at most (was 15.7). Compare with `-storyOldMotion heels`. Earlier: [landings](../reports/2026-12-27-solstice/README.md), [the first fixes](../reports/2026-12-27-walking-meter/README.md). The movement suite passed and the [two sets of motion](../reports/2026-12-28-daystar-films.md) are filmed. | MEETS OUTSIDE UNITY (at four rates, not at every rate in between) |
| HUM-05 | Countdown and landing (scenes 1 to 2) | The screen breaks up and the landing reads; judged against the look bar | M5 on the Windows build | Read by one agent from frame strips only | NOT MEASURED |
| HUM-06 | Suit-up moments: fence lift, shield, silver limbs (scenes 3 to 5) | Each suit's power reads from across the yard ([priority 3](../../ORDER_OF_OPERATIONS.md#3-character-design)); blind vote | M5 | Not judged | NOT MEASURED |
| HUM-07 | Pod reveal and Lyla's scan (scene 7) | Pod lighting passes the look bar; the scan finishes with help after ten idle seconds | M5, M3 | Help timing in code; look not judged | MEETS OUTSIDE UNITY (help) · NOT MEASURED (look) |
| HUM-08 | First flight through seven rings (scene 8) | Camera follows on a spring, no snap outside cuts | A meter like M2 | HUM-15's check covers its turns: 96° a second at most inside a shot. Its path has no meter yet | NO TOOL (path) |
| HUM-09 | Voices and mix | Every line transcribed correctly by a recognizer; dialogue at least 6 dB over the music *(proposed)* | M8 | Recognizer passed every line. [ECHO samples](../reports/2026-12-27-cloud-films/README.md#echo--the-hum) include speech, music and effects. No separate dialogue level yet | MEETS OUTSIDE UNITY (words) · NOT MEASURED (mix) |
| HUM-10 | Nothing to read, nothing to lose | An idle player still reaches the end | M8 | 398.7 s with no presses; 462.2 s in the hosted chapter test after HUM-13 added its three looks | MEETS OUTSIDE UNITY |
| HUM-11 | Leads into Day 2 | The title opens The Hum. Finishing it saves the pod and map so Day 2 follows | M3, M6 | [120 contact checks](../reports/2026-12-27-daybreak/README.md) include a failed installation write and retry. Windows #3 and [WebGL #7](https://github.com/paulmalmquist/space_dragon/actions/runs/52057315100) each reopened the saved map after bedtime | MEETS · BOTH PLAYERS |
| HUM-12 | Real keyboard in every scene | Keyboard alone finishes scenes 0 to 10 | Keyboard run | Scenes 0 to 4 passed at about 10 frames a second; 5 to 10 not tested | NOT MEASURED |
| HUM-13 | The close look at the pod (scene 2, before the fence) | **Length:** 30 to 50 s from "Everybody stay together" to Dad's "Hang on", playing itself, with voices. **Lines:** 14 in order (13 new, Lyla's "Why?" again), each heard correctly by the recognizer. **What the player learns:** the shape from the screen is on the pod; it's warm, asleep and hurt; it hums the screen's tune and seems to be asking for something; it isn't from the rocket; someone far away sent it, and not to them. **Pacing:** three looks, each its own view; no stretch over 8 s without a line; each look waits at most 8 s, then goes on; an idle player still reaches the fence. Nobody touches the pod *(all proposed)* | `UpCloseTests` in the walk meter (M3), the voice workshop's recognizer (M8), M5 for the look | [Unity Editor](../reports/2026-12-27-pod-up-close/README.md) autoplay 38.25 s with 14 voiced lines, longest silence 2.45 s. Three presses 37.41 s, idle 52.01 s. Six views checked. The recognizer misheard p15 as “No, but”. [Windows film](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T02-15-52-693Z-STARDUST-Unity-Windows-29429360f692-the-hum-60fps/STARDUST-Unity-Windows-29429360f692-the-hum-60fps.mp4) keeps the yard uncut from 0:18 to Dad’s suit at 1:06 | PARTIAL · 13/14 recognized |
| HUM-14 | Hands move like a person's | A hand the scene guides (reaching, pointing, holding, carrying, letting go) goes no faster than 2.4 m/s for a grown-up's size, seen from the chest, at 60 fps. It touches what it holds: no gap over 5 mm, and never deeper than 18 mm in another hand *(proposed)* | M2 walk meter (`HandsDontFlingOut`, `TouchTests`) | 2.25 m/s at most. Old hands 4.9 m/s at 60 fps, 8.8 at 240, seen in ORBIT and ECHO as arms flung out. Blocks stay within 0.3 mm of Lyla's hand (was 15 to 33 cm). Held hands never part (was 18 cm) and sink in 5 mm typically, 15 at most (was 17 and 29). Switches `CalmHands` and `HeldThings`, `-storyOldMotion hands` and `touch` ([review](../reports/2026-12-28-clip-review/README.md)) | MEETS OUTSIDE UNITY. The [SKYLIGHT Windows comparison](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-28-nova/README.md) found the old gaps. [DAYSTAR comparison](../reports/2026-12-28-daystar-films.md) aligned by scene. The visual sample does not measure every contact |
| HUM-15 | The camera keeps people in the picture | Nobody whose chest shows has their eyes cut off for half a second, and no shot turns faster than 110° a second *(proposed)* | M2 walk meter (`ShotTests`) | 0 of 56 shots in the recorded take and 0 of 84 when it plays itself. The fastest turn is 96° a second. The old camera cut off 8 of 56, one for 6.45 s, and turned at 166°. Switch `KeepHeads`, `-storyOldShots heads` ([review](../reports/2026-12-28-clip-review/README.md)). [The Hum](../reports/2026-12-28-daystar-films.md) reached Day 2 with revised framing. | MEETS OUTSIDE UNITY |
| HUM-16 | Moonlight, puddle and flames look real | Each look wins a blind vote in a Windows player and HUM-02's frame time holds *(proposed)* | M5; shapes in M2 (`ShotTests`) | Each won 4 of 4 on sketches. The palm shade is 0.043 off the real moon's on average, against 0.143 for today's shadows. `-storyNewLooks all`, or `moon`, `puddle` and `flames`. [Windows comparison](../reports/2026-12-28-daystar-films.md) available. Blind review and timing remain open. | OFF |

### G2 · First Contact, older route: house, pod and Space Blocks

**What it is:** the house, yard, pod, scanner, Space Blocks and map in `FirstContact.unity`, which remains available for standalone Windows diagnostics with `-storyOff`. The title uses the saved map for Day 2. **Purpose:** the house the whole Earth act starts and ends in, and Space Blocks. **Serves:** CH03, the house hub ("Home is the hub", [storybook](../story/storybook/README.md)), V2, P1, P2. Its opening is superseded as Day 1 by G1 ([candidate D1](#candidates-for-deprecation)).

| ID | Sub-feature | Standard | Measured by | Today | Status |
| --- | --- | --- | --- | --- | --- |
| FC-01 | House frame pacing | None over 33 ms in a minute; 95% under 16.7 ms at 1366 × 768 | M1 | p95 3.99 ms, p99 4.79; 2 over 33 ms (33.63 at launch, 41.62 at the computer) plus a 45.08 ms cut ([Lenovo](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-25-photoreal/README.md)) | BELOW (2 frames) |
| FC-02 | Load and memory | Under 5 s and 512 MiB on the Lenovo *(proposed)* | M1 | 2.94 s, 305 MiB | MEETS |
| FC-03 | Photoreal look tier | Ambient occlusion, high dynamic range with ACES, five room probes, 2048 soft shadows; on after a blind vote | M5, M1 | `SD_HOUSE_LOOK` is on the shared branch and remains off. Bake evidence pending | OFF |
| FC-04 | Living-room models: sofa, TV, desk, shelves | Each wins a blind vote in the game view, then switches on | M5 | [AURORA](../reports/2026-12-27-first-contact-webgl/README.md) · both readers chose sofa, TV and shelves. Keep the original desk: the new one's wood is [nearly black](../reports/2026-12-28-screenshot-judge/README.md). The sofa needs new pictures, since its bump map was misread. Hardware check pending | OFF |
| FC-05 | Texture detail | About 5 px per cm up close | [Export check](../reports/2026-12-27-scene-density/README.md) | The Hum room 0.587 px/cm median across 135,470 triangles. Web estimate 0.294. No rendered sample | BELOW |
| FC-06 | Every fixed view lit | No fixed view too dark to read *(proposed: judged by M5)* | M5 | The shelves close-up is "very dark" (Lenovo, December 25) | BELOW |
| FC-07 | Pod, scan and map in the browser | Pod, scan, desk, pause, reload with one reward | M6 | Passed on WebGL #6 (AURORA, `ef58327`) | MEETS (software renderer) |
| FC-08 | Space Blocks shapes and save | One installation and one note after replay; help clears | M3, M4 | 101 First Contact rule tests, 66 Unity; the Lenovo flagged matching shapes to number keys and the cubby as places a child may need help | MEETS OUTSIDE UNITY · human NOT MEASURED |
| FC-09 | House camera and walking | Late damped follow, no snap outside cuts, gait matched to distance | M2 (none for the house yet) | `SD_HOUSE_MOTION` built, off | OFF · NO TOOL |
| FC-10 | The rest of the living room | No flat boxes beside the one real sofa | M5 | Backlog 8, not started | NOT BUILT |

### G3 · Town Drive

**What it is:** from the hall to the van, the court, the gate, Jog Road, the garden center and aisle 55, then home (`TownDrive.unity`). **Purpose (since December 27):** the game's prologue. Before anyone can fly, the player is Maria on an ordinary afternoon, running errands and picking the kids up from school, which introduces the real area and the family as ordinary people. The tutorial is the school run, and buckling the kids in is a basic challenge ([plan](../world/PROLOGUE_DRIVE.md)). The schools are invented placeholders. **Serves:** P13, PROLOGUE, V2 (N01 to N09 in the [checklist](../../TEST_ENVIRONMENTS.md#home-and-town)), P1, P2, P3; EARTH-GC later.

| ID | Sub-feature | Standard | Measured by | Today | Status |
| --- | --- | --- | --- | --- | --- |
| TD-01 | Street frame pacing | None over 33 ms in a minute; slowest 1% under 25 ms | M1 | [Mapped drive](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-27-echo-street-review/README.md#mapped-street-timing-and-blind-review) at 1366 × 768. With signs, road edges and wires the minute had p95 8.70 ms, worst 20.15 ms, slowest 1% 12.38 ms, none over 33 ms. Signs alone had six over 33 ms | MEETS ON ONE WINDOWS REPEAT |
| TD-02 | Load and memory | Under 5 s and 768 MiB *(proposed)* | M1 | 4.46 s, 591 MiB | MEETS |
| TD-03 | Steering wheel and front tyres | Peak jolt under the spring's ceiling (1,133) at every frame rate | M2 | 512, 762, 960, 1,026 at 30, 60, 144, 240 Hz. [ECHO](../reports/2026-12-27-cloud-films/README.md#echo--town-drive) verified NEBULA spring motion in the cabin at frame 1,282 | MEETS OUTSIDE UNITY · ACTIVE IN PLAYER |
| TD-04 | Look-around orbit, Q and E | Same as TD-03 | M2 | [Managed test](https://github.com/paulmalmquist/space_dragon/actions/runs/52054590500/job/160953296586) peaks at 130.88, 156.50, 174.77 and 180.56 rad/s² at 30, 60, 144 and 240 Hz. Uneven 175.90. All below 190.40 | MEETS OUTSIDE UNITY |
| TD-05 | Van body roll, brake dive, wheels | Wheels turn at the car's speed; no slip at the driveway | M3; M5 on a clip | Lean, dive and camera already exact for any frame length (read December 27); slip not measured | MEETS OUTSIDE UNITY · NOT MEASURED |
| TD-06 | Photoreal look tier on the street | As FC-03, street version | M5, M1 | `SD_TOWN_LOOK` is on the shared branch and remains off. DAYSTAR changes the street surfaces independently | OFF |
| TD-07 | Poles, mailboxes and bins | Textured, grounded, win a blind vote | M5 | The mailbox, bin, light and garden fence won the [blind vote](../reports/2026-12-27-street-props/README.md) and imported in DAYSTAR. The white fence remains original. The garden fence [scored better](../reports/2026-12-28-screenshot-judge/README.md#four-street-props-that-are-on). The [Windows review](../reports/2026-12-27-meteor/README.md) covers 28 views. Live p95 was 10.80 ms with the four replacements and 10.64 ms with the originals. Neither driving minute exceeded 33 ms per frame | VERIFIED IN WINDOWS (4 of 5) |
| TD-08 | Traffic: sedan, SUV, van | Win a vote in the game view | M5 | [BEACON](../reports/2026-12-27-beacon/README.md) · three of three preferred in both orders. The sedan and van need new pictures, since their bump maps were misread. Native speed gate pending | OFF |
| TD-09 | Known visual faults: P lamp lit while driving, road edge at the garden center turn, small red lights, the tall sign's black back, cut letters and white wires on the original route | Gone in the fixed views | M5; letters in M3 (`TownDriveLetteringTests`) | Trial `SD_TOWN_FIXES`, not voted. ECLIPSE adds `lenses` (the whole 30 cm lens instead of a 13 cm tip) and `signs` ([review](../reports/2026-12-28-clip-review/README.md)) | OFF |
| TD-10 | Finding home and aisle 55 by sight | A new player finds the shelf without the guide (N09) | M9 | Not played | NOT MEASURED |
| TD-11 | Road and cabin sound | Road noise changes inside the van | M9, recording | [ECHO](../reports/2026-12-27-cloud-films/README.md#echo--town-drive) · at 29–34 mph the chase sample measured −32.1 dBFS and the cabin −34.6 dBFS. Match traffic and location next | PARTIAL |
| TD-12 | Cloud build and clip | A side by side per build | M6, M7 | [ECHO](../reports/2026-12-27-cloud-films/README.md#echo--town-drive) and [STARDUST](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T02-22-15-962Z-STARDUST-Unity-Windows-29429360f692-town-drive-60fps/STARDUST-Unity-Windows-29429360f692-town-drive-60fps.mp4) both completed the same v001 trip with sound. Two full films are available separately | PARTIAL · no matched edit |
| TD-13 | Rule tests | All pass | M3, M4 | 128 journey and 6 state tests; 14 of 14 parity groups; 149 Unity on December 25 | MEETS |
| TD-14 | Day and night skies | Free scanned skies used for light and reflections | M5 | Not started. The afternoon sky is in [prompt 19](astra/19-visual-uplift-on-the-lenovo.md) part A, with VIS-01 | NOT BUILT |
| TD-15 | Texture detail | About 2.5 px per cm on the street | [Export check](../reports/2026-12-27-scene-density/README.md) | 4.923 px/cm median. All sampled horizontal road, verge, sidewalk, curb top and gutter area across 44 chunks meets the target. Buildings unmeasured | PARTIAL |
| TD-16 | Shade tree | A lighter tree that wins a vote | M5 | Backlog 5, waiting | NOT BUILT |
| TD-17 | Streets match the real map (P13) | Every street within 3 m of its mapped centreline at p95; 0 m invented *(proposed)* | [`tools/osm_town/check.py`](../../tools/osm_town/README.md) | [v002](../reports/2026-12-27-echo-street-review/README.md#lenovo) measured 0 m invented and 2.75 m worst p95 over 26 spans. The same route feeds the Windows drive and dashboard | VERIFIED ON THE MAPPED ROUTE |
| TD-18 | Map detail measured | Every prologue street has a mapped speed limit and lane count, or a dated source *(proposed)* | `check.py` | [December 27 sources](../reports/2026-12-27-echo-street-review/README.md#lenovo) for all 56 sections, including estimates. The estimates are dated, pending field confirmation | MEETS OUTSIDE UNITY |
| TD-19 | No real school or home route in the repository (P13, "Use placeholders") | 0 leaks; generic schools at least 1 km from real ones | `check.py`, `tests/test_osm_town.py` | 11 layout checks passed. 18 sites removed. Nearest placeholder gap 1,205.9 m. The recordings use fictional pickup sites, generic figures and cues. No private list supplied | VERIFIED ON FILTERED DATA |
| TD-20 | The afternoon's stops (P13) | Errands, the girls, Luke, home, in one drive; each stop once across repeats and reloads | `TownDrivePrologueTests` | [Windows film](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T02-26-56-373Z-STARDUST-Unity-Windows-29429360f692-town-afternoon-60fps/STARDUST-Unity-Windows-29429360f692-town-afternoon-60fps.mp4) at 60 fps. Both errands, both pickups and home at 161.30 s. Four approach shortcuts. A no-skip simulation and repeat and reload tests passed separately | VERIFIED IN WINDOWS |
| TD-21 | Buckling challenge (P13) | One well-timed press latches; every belt finishes within 15 s, pressed or not; same timing at 30 to 240 fps | `TownDrivePrologueTests` | Three unassisted actions in the Windows film at 106.87, 110.47 and 139.15 s. Manual, help and automatic completion passed timing tests | VERIFIED IN WINDOWS |
| TD-22 | The van waits for belts | Can't leave with an open belt; 0 fail states | `TownDrivePrologueTests` | The van stayed parked during each belt lock and departed after the last click. All five stops and zero Story save writes verified in the film run | VERIFIED IN WINDOWS |
| TD-23 | Real-size signs (P13) | MUTCD sizes and heights for stop, name, overhead and speed signs; 24 in stop bars | `TownDriveSignageTests`, `RealRouteSignageTests` | Plan tested. The [cabin views](https://github.com/paulmalmquist/space_dragon/blob/f1f4c905/docs/reports/2026-12-27-echo-street-review/README.md) show the stop, speed and overhead signs at 9, 14 and 22 m. Replacement signs are on in STARDUST. The log reported 15 signs and markings on v001 and 33 on v002 | REVIEWED IN WINDOWS |
| TD-24 | South Florida street realism (P13) | Wins a blind vote against ECHO on the [ranked faults](../reports/2026-12-27-echo-street-review/README.md) | M5 | [Two blind AI readers](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-27-echo-street-review/README.md#mapped-street-timing-and-blind-review) preferred the combined changes in 5/7 mapped views. Only road edges and dark wires won individually. Both default on for v002, four other treatments stay off | PARTIAL · ECHO comparison open |
| TD-25 | Florida houses on the 83 lots (SD-169) | Wins a blind vote against today's boxes in the house and drive views; no frame over 33 ms | M5, M1 | 18 houses built in Blender from source ([receipt](../reports/2026-12-28-town-realism/README.md)); the 83 lot picks match the Blender street preview (`tools/unity/houses/tests`); importer and kit compile outside Unity. Off until [prompt 19](astra/19-visual-uplift-on-the-lenovo.md) part G. [Windows preview](../reports/2026-12-28-daystar-films.md) placed 83 houses with both sources. | BUILT · OFF |
| TD-26 | Florida houses along the mapped drive (SD-169) | Same as TD-25 on the mapped street views; fewer than one house in ten facing wrong | M5, M1 | `DriveHouses.Fit` fits 684 of the 1,194 mapped buildings outside Unity; the rest stay boxes. Off until prompt 19 part H | BUILT · OFF |
| TD-27 | Tripo-made Florida houses mixed into the street (SD-172) | Each house wins its blind vote against the v1 house in the drive views; no frame over 33 ms | M5, M1 | 10 made in Tripo, sized to the lots; the offline judge kept 5 ([receipt](../reports/2026-12-28-tripo-town/README.md)); mixed street of 83 lots tested outside Unity. Off until [prompt 23](astra/23-tripo-houses-and-cars.md). [Windows preview](../reports/2026-12-28-daystar-films.md) loaded five Tripo and 18 v1 variants. Four Tripo models covered 23 of the 83 lots. | BUILT · OFF |
| TD-28 | Tripo-made street cars for traffic and parked cars (SD-172) | Wins its blind vote against today's body; no floating rack or old brake lamp; no frame over 33 ms | M5, M1 | 5 made (white minivan, silver sedan, red hatchback, navy SUV, white pickup); the offline judge kept the pickup. The player's minivan stays. Off until prompt 23. [Windows preview](../reports/2026-12-28-daystar-films.md) changed one traffic template and 56 parked cars. | BUILT · OFF |

### G4 · Launch and Orbit

**What it is:** the pad, the launch (a video insert plus a live Timeline), and the orbit scene loaded on top (`LaunchLab.unity`, `OrbitLab.unity`). **Purpose:** the dragon's first lift to space and the hand-off to live flying. **Serves:** CH09, V5, P3.

| ID | Sub-feature | Standard | Measured by | Today | Status |
| --- | --- | --- | --- | --- | --- |
| LO-01 | One hand-off of control | Velocity, pose and camera continuous across the cut | M4, M1 checks | 7 launch and 13 orbit checks passed on both takes | MEETS |
| LO-02 | Frame time | None over 33 ms | M1 | Launch p95 3.72 ms, orbit 3.43; 0 over 33 | MEETS |
| LO-03 | Video-to-live cut | No color jump at the cut | M5 | The 320 ms dissolve won 4 of 4 sequences in both orders. A post and double shadow still show briefly. Set `SD_LAUNCH_FIXES=0` to roll back both changes. [Launch](../reports/2026-12-28-daystar-films.md) passed the Windows handoff checks. | DEFAULT ON |
| LO-04 | The dragon in orbit | Not small or dark; spine and wings readable against space | M5 | Closer chase and sky bounce won both orders at a cost of 0.43 ms at p95 in the trial. Same `SD_LAUNCH_FIXES=0` rollback as LO-03. [Orbit](../reports/2026-12-28-daystar-films.md) ran at 3.010 ms p95 in the separate live pass. | DEFAULT ON |
| LO-05 | Skip, pause, resume | Input survives skip and resume | M4 | 14 of 14 Unity | MEETS |

### G5 · Dogfight

**What it is:** the Oscar dragon spacecraft, chase and cockpit views, waves, lasers, breath, missiles, repair and spelling (`Dogfight.unity`). **Purpose:** how the dragon flies and fights. **Serves:** CH09's street encounter, ACT II travel, V5, V6, V8, P3 to P9.

| ID | Sub-feature | Standard | Measured by | Today | Status |
| --- | --- | --- | --- | --- | --- |
| DF-01 | Frame pacing in combat | p95 under 33 ms ([checklist](../../TEST_ENVIRONMENTS.md#6--dogfight)); none over 33 ms in a minute | M1 | [Seven HALO flight minutes](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-27-dogfight/README.md#switch-timing) each had zero frames over 33 ms. All five switches on gave p95 16.98 ms and worst 18.12 ms. Both final METEOR boarding minutes passed too | VERIFIED IN WINDOWS |
| DF-02 | Chase camera: placement, lag, partial bank and aim zoom | Paul's P4 layout; trail spread on uneven frames under half the old; widens on boost; zoom leaves room around Oscar | M2; M5 on a clip | [APERTURE](../reports/2026-12-27-oscar-aim-zoom/README.md) raises the lowest projected ship center in a zoomed roll from 1.0% to 18.5% of frame height. Peak zoom acceleration at 240 Hz falls from 34,870 to 2,895°/s². Exact follow and aim zoom need a matched player capture. | MEETS OUTSIDE UNITY |
| DF-03 | Barrel roll smoothness | Bank jolt doesn't grow with frame rate (the old filter jolted 2.5 times harder at 240 than at 60) | M2 | Spring passes. [VECTOR](../reports/2026-12-26-vector/README.md) reduced failures in the expanded managed suite from 7 to 0. Both arcs follow the dropped wing under steering at 30 and 120 Hz. Unity player check pending | MEETS OUTSIDE UNITY |
| DF-04 | Boost and brake you can see | Plumes lengthen, whiten and ring on boost; retro jets and air brakes on braking | M3; M5 on stills | Lenovo saw "a bright blue-white core" on boost; reseated brake jets (December 26) not yet built | MEETS OUTSIDE UNITY · partly seen |
| DF-05 | More mecha armor | Seams, plate shade and vents visible, with no frame cost over 0.1 ms p95 *(proposed)* | M1, M5 | Visible, no pink shader; held because removing panels improved p95 on both passes | BELOW |
| DF-06 | Recorded engine, wind and air brake | Heard in a build with no 8-bit cue left in flight | M9, recording | [ECHO](../reports/2026-12-27-cloud-films/README.md#echo--dogfight) played all five flight recordings. Mean −23.3 dBFS against −23.7. Live device listening pending | MEETS ON FILM |
| DF-07 | Hit, threat and repair cues | Readable with the HUD reduced; repair observed in the rehearsal | M1 checks; SD-095 comparison | Repair check failed on December 25, input fixed since; SD-095's two exit criteria open | BELOW |
| DF-08 | Enemy fighter model | Wins a vote in the game view, connected before wave scaling | M5 | [BEACON](../reports/2026-12-27-beacon/README.md) · both readers preferred it in both orders. It needs new pictures, since its bump map was misread. Native speed gate pending | OFF |
| DF-09 | Live spelling while steering | No pause, autopilot or immunity during prompts | M3; M9 | Rules pass; never played | MEETS OUTSIDE UNITY |
| DF-10 | Before-and-after clip | One 30-second side by side per build | M7 | [Seven Windows comparisons](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/clips/README.md) through [METEOR to STARDUST](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-meteor-to-stardust/side-by-side.mp4). Same path and 0 restarts on both sides of the latest flight | VERIFIED THROUGH STARDUST |
| DF-11 | Rule tests | All pass | M3, M4 | 430 of 430 managed on ECLIPSE. The 383 Unity results on December 25 cover an earlier build | MEETS OUTSIDE UNITY |
| DF-12 | Orbit scenery: planet surface, clouds, atmosphere | Passes the look bar from the chase view | M5 | Newest clip: a blurry, dark Earth with no air, a nearly black dragon and a soft purple nebula. Written and off: the Earth lights the dragon and has bright air (4 of 4 on sketches; the part of the dragon too dark to see falls from 37% to 23%), and the ground passes below (no vote yet). `-dogfightNewLooks all` ([review](../reports/2026-12-28-clip-review/README.md)). A real star map is in [prompt 19](astra/19-visual-uplift-on-the-lenovo.md) part E. [Windows comparisons](../reports/2026-12-28-daystar-films.md) cover Earth light, travel and breakup. | BELOW |
| DF-13 | Boarding run (P16): out of the hatch, dock, dismantle, home on demand | Every run ends aboard: after a recall from any phase, a lost target, a 30 s run or a full-boost dragon; recalled work stays on the enemy; help after 5 idle seconds is recorded *(proposed)* | M3 (`BoardingStateTests`) | 13 rule cases pass. A whole run takes 9.1 s at 60 Hz. 648 trips from every side all end aboard, a third of them with an enemy that weaves (`BoardingTripTests` keeps a sample); home within 8 s of a recall at full boost | MEETS OUTSIDE UNITY |
| DF-14 | Boarding motion smoothness | The member's peak acceleration at 240 Hz under 1.25× the 60 Hz peak, uneven frames under 1.5×; the run ends at the same moment within 0.08 s at any rate *(proposed, as DF-03)* | M2 (`BoardingSmoothnessTests`) | Peak 122.6 m/s² at 60 Hz, 122.8 at 240, 122.8 uneven. Dismantled at 5.77 to 5.79 s and home at 9.09 to 9.12 s across 30, 60, 144, 240 Hz and uneven frames | MEETS OUTSIDE UNITY |
| DF-15 | Camera follows the member and hands back | No cut: first frame out is the chase view. Camera peak acceleration at 240 Hz under 1.25× the 60 Hz peak, uneven under 2×. A cut must read at least 2.5× harder at 240 Hz than at 60, so the meter can see one *(proposed)* | M2 | 136.5 m/s² at 60 Hz, 152.4 at 240, 136.0 uneven with ECLIPSE's calmer view (was 202.4, 204.1 and 204.2). The [Windows runs](https://github.com/paulmalmquist/space_dragon/blob/b98ff111/docs/reports/2026-12-27-boarding/README.md) measured 223.02 at 59.98 fps and 228.25 at 206.94 fps (1.023×) | MEETS OUTSIDE UNITY · the camera before it VERIFIED IN WINDOWS |
| DF-16 | Boarding in the Dogfight scene | A member model leaves and re-enters the hatch, docks on the enemy fighter, the dismantle shows on the enemy, recall on one key, camera handoff seen at 60 fps in a Windows player, and frame pacing still meets DF-01 *(proposed)* | M1, M7, M9 | [PERIGEE Windows rehearsal](../reports/2026-12-28-perigee/README.md) in SUNBEAM `ea3c2e55` · [60 fps comparison with METEOR](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-perigee-boarding-ea3c2e5/side-by-side.mp4). One dismantle and one recall, both unassisted. Zero missed suit centres across 11,307 samples. Worst frames 19.62 and 12.35 ms. Unity aim jolt at 240 Hz fell from 18,596 to 516°/s². Brief loss of the upper-left fighter at 22.65 and 34.10 s remains for DF-17. Paul, December 28: the member "doesn't look like the suit from the tutorial environment". TETHER dresses them in chapter one's own suit files and colours (placeholder helmet kept), [TETHER on the Lenovo](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-28-tether/README.md#boarding) passed 466 tests with zero missed suit centres or frames over 33 ms in both live minutes. Orange light and panel detail remain difficult to read. Its film shows the suit flying 9 m past the hatch while the dragon sweeps the picture. ECLIPSE stops it at the hatch and at the enemy (2 m/s, was 43), catches a weaving enemy on 216 of 216 trips (was 53) and turns the view away at about 100° a second (was 360 or more). Old way: `-boardingOldMotion` ([review](../reports/2026-12-28-clip-review/README.md#measured-boarding)) | VERIFIED IN WINDOWS ([DAYSTAR](../reports/2026-12-28-daystar-films.md)) · both returns and zero projected misses |
| DF-17 | Who flies the dragon while a member is out | The dragon holds its course and nothing hits it unseen, or a choice Paul makes after seeing it *(OPEN)* | M9 | Holding course made recall predictable. There was damage while the dragon was out of sight. Human steering feel and the pilot choice remain open | OPEN |

### G6 · Luke's Playground

**What it is:** the playset, swing and rooftop (`LukePlayground.exe`). **Purpose:** Luke's tether swing and landing feel. **Serves:** CH04, P3, V3 ([traversal decision](../decisions/2026-11-15-hero-traversal-polish.md)).

| ID | Sub-feature | Standard | Measured by | Today | Status |
| --- | --- | --- | --- | --- | --- |
| PG-01 | Frame time | None over 33 ms | M1 | p95 5.20 ms at 1280 × 720, 0 over 33 | MEETS |
| PG-02 | Momentum through release | Steer immediately on release | M3 parity | 16 scenarios, 35,996 assertions pass | MEETS OUTSIDE UNITY |
| PG-03 | Hero motion smoothness | Jolt doesn't grow with frame rate | M2 | [Meter](../../unity/SpaceDragon/Assets/SpaceDragon/Traversal/Tests/EditMode/PlaygroundSmoothnessTests.cs): 1,055 m/s² at 240 Hz, 1.07× the 144 Hz peak, no pop sharper than the jump itself (was 9,792 m/s², 1.67×). [SKYLIGHT on Windows](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-27-meteor/README.md), 92/92 EditMode checks. Both directions over the step and two swings passed with zero measured grip gap. Live p95 was 4.58 ms on and 4.40 ms off, with no frames over 33 ms. Worst frames were 12.50 ms on and 12.70 ms off. Kept `StepStiffness` at 22. [Watch the minute](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-playground-39d530063f35/playground.mp4) | VERIFIED IN WINDOWS |
| PG-04 | Next landing visible | Ten clean runs per input; four of five new players find the first anchor ([priority 4](../../ORDER_OF_OPERATIONS.md#4-movement)) | M9 | Not played | NOT MEASURED |
| PG-05 | Hero model | A believable generic stand-in, never a family likeness | M5 | Generic licensed stand-in, not judged | NOT MEASURED |
| PG-06 | Natural arm swing | Each arm swings opposite its leg (correlation -0.85 or lower), more with speed, in front of the chest at a run, at most 15° out, elbows 55° to 105° running; carries on when he stops and settles within 1.2 s; no snap at 240 Hz *(proposed)* | M2 ([arm meter](../../tools/unity/arm-meter/README.md)) | Paul, December 28: "his arms don't swing realistically". The baked sprint arms never came in front of the chest and flapped 38° out. TETHER `ArmSwing`: 9 of 9 meter checks, swing 28°, 53°, 75° walking, running, sprinting, at every frame rate; the meter fails the old arms. [TETHER on the Lenovo](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-28-tether/README.md) passed 101 Traversal tests including all 9 arm checks. The original and new arms are side by side at 0:04–0:06. Both routes measured zero grip gap | VERIFIED IN WINDOWS |
| PG-07 | The night can be seen | Wins a blind vote in a Windows player, under 20% of the filmed minute nearly black (lightness under 5 of 100), no wall burned out, PG-01 still meets *(proposed)* | M5; light and shape in M3 ([night check](../../tools/unity/playground-night/README.md)) | TETHER's film: 35% nearly black at nine moments. On sketches of the same moments: 29% today, 13% with the new night, which won 10 of 10. `-playgroundNewLooks night`. [Windows comparison](../reports/2026-12-28-daystar-films.md) measured 4.037 to 4.052 ms p95 with zero frames over 33 ms in both runs. | OFF |

### G7 · Luke's Arena

**What it is:** the ability course, ring and stealth yard with Dad as sidekick (`LukeArena.exe`). **Purpose:** Luke's climbing, takedowns and stealth, and the sidekick button. **Serves:** ACT II vault, V10, V4.

| ID | Sub-feature | Standard | Measured by | Today | Status |
| --- | --- | --- | --- | --- | --- |
| AR-01 | Frame time | None over 33 ms | M1 | p95 4.11 ms, 0 over 33 | MEETS |
| AR-02 | Hero visible in the yard | Hero stands out from the floor, contrast at least 3:1 *(proposed)* | None yet | The Lenovo saw the player "nearly disappears against the dark floor" | BELOW · NO TOOL |
| AR-03 | Distinct cues | Throw and stun have different keys or clearly different cues | M5 on a clip | T changes meaning with distance | BELOW |
| AR-04 | Sidekick help | Dad follows, helps, stops at the gate | M4 | 9 of 9 Unity | MEETS |
| AR-05 | Arena smoothness meter | As PG-03 | M2 | [Meter](../../unity/SpaceDragon/Assets/SpaceDragon/Traversal/Tests/EditMode/ArenaSmoothnessTests.cs) covers the first ring dodge and iguana strike. Before HALO, managed peaks at 60 → 240 Hz were 46 → 92 m/s² and 270 → 2,160 m/s². With HALO (eased lunge and a three-step drawn path) they are 46 → 46 and 152 → 163; the growth target (under 1.25×) now runs in every check. All 92 Traversal EditMode cases passed. [Windows](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-27-boarding/README.md) showed a dodge, a soft bonk and a party save both at 60 Hz with V-Sync and uncapped | VERIFIED IN WINDOWS |

### G8 · Relay Run

**What it is:** a city district with three signals, a bridge swing and a flight home (`RelayRun.exe`). **Purpose:** an experiment in city movement and boarding the dragon. **Serves:** CH04 and CH09 boarding (inferred). Overlaps G6 ([candidate D5](#candidates-for-deprecation)).

| ID | Sub-feature | Standard | Measured by | Today | Status |
| --- | --- | --- | --- | --- | --- |
| RR-01 | Frame time | None over 33 ms | M1 | p95 7.11 ms, 0 over 33 | MEETS |
| RR-02 | Practice never grants a story reward | No campaign reward from any run | M4 | 6 of 6 Unity; 17 checks | MEETS |

### G9 · The title and one program

**What it is:** "Space Dragon Story", one Windows player with a title that remembers where the family stopped ([front door](../reports/2026-12-25-front-door/README.md)). **Purpose:** one way in. **Serves:** P10, P7.

| ID | Sub-feature | Standard | Measured by | Today | Status |
| --- | --- | --- | --- | --- | --- |
| TT-01 | Opens and resumes | Three launches open the title and resume the last stop | M1 rehearsal | Two failed runs on December 25 → [three Windows launches passed](../reports/2026-12-27-daybreak/README.md) | MEETS · Windows #3 |
| TT-02 | Title leads to The Hum | Same as HUM-11 | M3 | DAYBREAK and APERTURE verified the route through bedtime and the Day 2 map | MEETS · Windows #3 and WebGL #7–8 |
| TT-03 | Code word in the corner, F2 for what's new | Show scene, platform, code word and revision in captures. Hide the automatic change list during scripted play | M3 and player frames | [APERTURE](../reports/2026-12-27-beacon/README.md#aperture-webgl-8) shows the corner label in eight of eight frames. The automatic notes covered zero controls | MEETS (scripted capture) |
| TT-04 | No practice menu | Nothing offered to play but the story (SD-156) | M3 (`FrontDoorMenuTests`) | Practice button removed December 27; 108 campaign tests pass; not seen in a build | MEETS OUTSIDE UNITY |

### G10 · Dad's Dojo

**What it is:** a brief, never built ([brief](DADS_DOJO_BRIEF.md)). **Purpose:** Dad's blade and repulsors at an AAA bar. **Serves:** V9. SD-156 says abilities are built inside the chapter that uses them, so a separate Dojo is [candidate D8](#candidates-for-deprecation). No sub-features are measured until a chapter needs the blade.

### G11 · Lyla's scan, across her chapters

**What it is:** Lyla's suit ability, built inside the chapters that use it (SD-156), not a lab of its own. **Purpose:** in Paul's words (P12), "Lyla scans weak spots and reveals information about enemies and areas". **Serves:** P12; CH01, CH03, CH06, CH11 and CH13; the team-ups Lost and Found, Scout and Sneak and Shared Sight ([team-ups](../story/TEAM_UPS.md)); V4 (results as pictures and sound, never text, per the [suit abilities](../story/SUIT_REVEALS_AND_STARTING_ABILITIES.md)); V9 (weapons only strike the gold, so a weak spot is always on the gold).

| ID | Sub-feature | Standard | Measured by | Today | Status |
| --- | --- | --- | --- | --- | --- |
| LY-01 | Marks weak spots | Every enemy type in a chapter has at least one weak spot on its gold that one scan marks with a picture and sound cue, and the mark stays until the spot is hit or the enemy is freed *(proposed)* | M3 rule test over each chapter's enemy list | [Rules](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Story/LylaScanner.cs) mark four robot iguanas and a drone swarm separately until a hit or release. No scene bindings | PARTIAL |
| LY-02 | Reveals enemy information | A scan shows each enemy's tell and who is held inside the gold (SD-147) as pictures and sound | M3; M5 judges whether the picture reads | Five sets of tell and empty-machine cue IDs plus the later Core symbol. No pictures or sounds connected | PARTIAL |
| LY-03 | Reveals area information | Each chapter's open area has at least three scan targets: a hidden route, a mechanism or a place to remember ("things for Lyla to scan", [storybook](../story/storybook/README.md)) *(proposed: three)* | M3 count per chapter | Three targets each on the walk, in the classroom, on the playground and in the parking lot. Only The Hum’s pod is playable | PARTIAL |
| LY-04 | Never stuck, nothing to read | Help finds the target after ten idle seconds; assisted and independent scans give the same result | M3, M8 | The Hum's scanner helps after ten idle seconds or fourteen seconds of unsuccessful steering ([how it's built](../engineering/THE_HUM.md)) | MEETS OUTSIDE UNITY |
| LY-05 | Feels instant | The mark appears within 0.3 s of the press, with a scan ring the player can follow *(proposed)* | A timing check like M2 | No tool | NO TOOL |
| LY-06 | Only authored targets | Scanning anything else gives a small "nothing here" sound and no answer, so it isn't a solve-everything button | M3 | [Rule tests](../../tools/unity/contact-statetest/LylaScannerTests.cs) check an unknown point and a cleared robot. The “nothing here” cue needs sound | PARTIAL |
| LY-07 | Shared Sight | Lyla's scan rings show for Luna too, through walls | M3 | Planned in the team-ups | NOT BUILT |

### G12 · Mommy's block and supplies

**What it is:** two family rules that every on-foot mission uses, built once in the engine-free campaign core ([PartyGuard](../../unity/SpaceDragon/Assets/SpaceDragon/Campaign/Core/PartyGuard.cs), [MissionSupplies](../../unity/SpaceDragon/Assets/SpaceDragon/Campaign/Core/MissionSupplies.cs)). **Purpose:** in Paul's words (P14), Maria's block covers the whole party and she is in charge of supplies before a mission. **Serves:** P14; V10 (the active party only); V4 (nobody loses, nothing to read, help gets you through); SD-140 (Mom shields Luke); SD-142 ([Mama's bag](../story/TEAM_UPS.md#mamas-bag-sd-142)).

| ID | Sub-feature | Standard | Measured by | Today | Status |
| --- | --- | --- | --- | --- | --- |
| PB-01 | Maria's block covers the party, others only themselves | 100% of active members covered while Maria's block holds; only the blocker otherwise; off-duty family never; every drafted party with Maria passes | M3 (`PartyGuardTests`) | 15 rule cases, every registry party | MEETS OUTSIDE UNITY |
| PB-02 | Same at any frame rate | Coverage begins on the frame of the press and ends within one frame of 0.6 s at 30, 60, 144 and 240 Hz and on uneven frames *(proposed)* | M3 | Managed tests pass at all four rates and uneven. The Windows dome appeared on the press frame and lasted 18, 36 and 144 updates at simulated 30, 60 and 240 Hz | VERIFIED AT THREE RATES IN WINDOWS |
| PB-03 | Party block in play | A visible dome around the whole party, a sound, and hits stopped in Luke's Arena with Maria as leader or sidekick *(proposed)* | M3 in the arena harness, M9 | [Luke and Mom in the arena](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-27-boarding/README.md#lukes-arena). V covered both and prevented a hit. C guarded Luke. Mom as leader and the sound remain unverified | PARTIAL |
| SU-01 | Every field mission sets off packed | 100% of registry missions with a party embark with a bag; an idle player gets Maria's balanced bag after 10 s *(proposed)* | M3 (`MissionSuppliesTests`) | 17 rule cases, every registry party | MEETS OUTSIDE UNITY |
| SU-02 | Never stops anyone, nothing lost | Embark always succeeds; a second embark doesn't double the bag; a bonk restores the phase-start bag; the save line reloads exactly | M3 | Passes | MEETS OUTSIDE UNITY |
| SU-03 | Packing scene | Maria packs by pictures and sound before the party leaves, whether she goes or stays; no text; under 30 s for a child who knows what they want *(proposed)* | M9, M8 idle run | Not built | NOT BUILT |
| SU-04 | Recharge and stock up at the dragon (P23) | Coming back aboard restores every suit to full and gets anyone bonked up again, once per return and never doubled by a second return; the bag is stocked from the dragon's food before every field mission; nothing from the dragon reaches a party that's out *(proposed)* | M3 | `MissionSupplies` packs before leaving; no recharge rule yet | NOT BUILT |
| SU-05 | Out on a mission, gather and craft (P23) | Two or three things found on that world make one item, on the spot, by picture cards with nothing to read; it never fails and never stops the mission; a party with an empty bag can always find something to gather within 30 s *(proposed)* | M3, M9 | Gathering walks are a plan (SD-144); no crafting rule | NOT BUILT |

### G13 · Helmets

**What it is:** one family of sleek helmets for all five suits, up for flight, hazards and combat, down in story scenes so faces show. **Purpose:** in Paul's words (P15), "more daft punk than power ranger looking". **Serves:** P15, P1, P2; the suits' retractable rule ([suit reveals](../story/SUIT_REVEALS_AND_STARTING_ABILITIES.md)). Suits are on the [protected list](../decisions/2026-12-24-assets-without-review.md#what-it-doesnt-change), so none switches on until Paul has seen it. [Brief](HELMETS_BRIEF.md).

| ID | Sub-feature | Standard | Measured by | Today | Status |
| --- | --- | --- | --- | --- | --- |
| HEL-01 | Five original candidates built from source | Rebuilt from nothing on GitHub; one-piece shell and dark wraparound visor; per-member color only; under 12,000 triangles each; no copied shapes or logos *(proposed)* | Helmet workshop (`art/helmets`) | [Five built](https://github.com/paulmalmquist/space_dragon/actions/runs/52151072711) from source in Blender on GitHub, 8,456 to 9,128 triangles. Grown-up 0.25 × 0.30 × 0.27 m, the twins' 0.21 × 0.25 × 0.23 m | MEETS OUTSIDE UNITY |
| HEL-02 | Pass the screenshot judge | Lighting at least 45 and shadow contact at least 40 on all four views of each *(proposed)*; texture is reported, not gated, because a smooth gloss shell is meant to be plain | M10 via `tools/helmets/gate.py` | [20 of 20 views pass](https://github.com/paulmalmquist/space_dragon/actions/runs/52192038248) (METEOR, December 27): a darker studio floor and sky lifted Maria's back view from 44.1 to 46.3 and shadow contact on every view; a fill light was tried first and scored lower (43.1) | MEETS OUTSIDE UNITY |
| HEL-03 | Paul has seen them | Paul looks at the five side by side and says which switch on | M9 | Not yet | NOT MEASURED |
| HEL-04 | On the suits in the game | Fits each suit's neck ring, folds up and down in under a second, no clipping in the chase or on-foot cameras | M7, M9 | Not built | NOT BUILT |

### G14 · The look across scenes

Apply [SD-167 graphics and performance standards](../engineering/GRAPHICS_AND_PERFORMANCE.md) to these trials. The [window study and timing check](../reports/2026-12-27-graphics-performance.md) provide examples. [SD-171](../decisions/2026-12-28-town-drive-defaults.md) makes the corrected [SD-168](../reports/2026-12-27-town-drive-surfaces.md) ground and façade graphics standard for Town Drive. Repeat the [lane and shadow measurements](../reports/2026-12-28-town-drive-defaults.md) when changing pavement. The Florida house trials remain independent.

**What it is:** the rendering pieces every scene shares: how light reaches a surface, what the ground and walls are made of, the air, the edges and the engine version. **Purpose:** the photoreal bar, "GTA V level (not 6)", which Paul said on December 27 still isn't met. **Serves:** P1, P18, P2, V3. The [research](../research/2026-12-27-visual-uplift.md) ranks these and lists the free resources and their licences.

| ID | Sub-feature | Standard | Measured by | Today | Status |
| --- | --- | --- | --- | --- | --- |
| VIS-01 | Street light from its sky | Ambient and reflections from a real afternoon sky picture, probe volumes baked along the route, sun matched to the picture; wins the fixed-view vote *(proposed)* | M5, M10, M1 | Fixed trilight ambient, one sky capture on load, linear fog (`TownDriveLighting.cs`) | NOT BUILT |
| VIS-02 | Ground cover and street wear | Decals (cracks, stains, tyre marks, kerb grime, leaves) placed from the road data, grass that stands up within about 40 m; wins the vote; street p95 under 33 ms *(proposed)* | M5, M10, M1 | No decals in any scene; flat lawns with a hard kerb line | NOT BUILT |
| VIS-03 | Air | Height haze toward the sky colour and low-cost sun shafts; wins the vote; frame time holds *(proposed)* | M5, M1 | Linear fog only | NOT BUILT |
| VIS-04 | Steady edges | STP at 0.77 render scale on Windows wins a 40 mph clip vote with no smeared text *(proposed)* | M5 on a clip, M1 | FXAA, SMAA or 2× MSAA; no temporal anti-aliasing | NOT BUILT |
| VIS-05 | Buildings with depth | Trim, roof tile, stucco and windows with a room behind them on every building within 30 m of the drive; wins the vote *(proposed)* | M5, M10 | Boxy houses and shop fronts, flat windows | NOT BUILT |
| VIS-06 | Unity 6.7 LTS look features | GTAO, screen-space reflections, Surface Cache GI and AgX tried in a copied project; every suite passes and the views win before any merge *(proposed)* | M4, M5, M1 | Project on 6000.6.7f1; 6.7 LTS released December 4, 2026. Paul: "Yes, add Unity 6.7" (December 27) | NOT BUILT |

### G15 · The finale: Morrow

**What it is:** the last fight of the game, at the end of the secret Earth act. **A plan, not a build:** no level goes on top of scenes nobody has played, so nothing here is built until the story reaches it. Its rules can be written and tested outside Unity, and the organic dragon can be tried as a switched-off look on the existing Dogfight rig. **Purpose:** in Paul's words (P19), "Final boss fight is against morrow with all 5 as adults with kids powers evolved. Lunas sticky goo has evolved into creating matter of any shape and size on command for example.  Coordinated attack of the space dragon vehicle (now back to a real organic dragon and the family flying around" **Serves:** P19; the secret act and the two endings (SD-119 to SD-124, SD-134, [machine god](../story/MACHINE_GOD_AND_ELEMENTAL_SUITS.md)); SD-146, which this settles for the end of the game; V4 and V9.

**What Paul's words change (CONFIRMED, December 28, SD-173):** the boss is **Morrow himself**, fought in person; the Hollow, his empty body, is retired. **All five fight as adults**, with the kids' powers evolved; Luna's example is his. The dragon is **"back to a real organic dragon"**, which settles SD-146's end state but not which version gets there. The family flies around the dragon in a **coordinated attack**. Morrow "is in a controlled area but can also fly". And in this act, **the kids rescue the parents**. Paul asked to "revise everything to fit"; the [decision](../decisions/2026-12-28-finale-against-morrow.md) lists the story drafts that changed.

**Then (CONFIRMED, December 28, SD-174 and SD-175):** the dragon is **an unofficial member of the family** who **can be ridden behind the neck** in this fight (P20). He is **Morrow's brother**; the machine he's been all game is a stasis Morrow put on him, and **freeing him makes him an organic, mortal dragon again and starts the final showdown** (P21). That settles which SD-146 version gets there: the brother. The [decision](../decisions/2026-12-28-the-dragon-family-size-and-freedom.md) has the story order and his size.

**How the act runs now (PROPOSED order):** the same-day reveal and the parents' choice to let time pass stay as confirmed. In the blink everyone gets their years but the dragon, who stays gold. All five free him; the gold falls away and he's a violet dragon with one grey scale. His freedom brings Morrow down. Morrow, refused, holds Paul and Maria in gold. The three grown kids rescue them, inside the party cap. All five then fight him inside Earth's Keep, a gold dome over the town he can't leave but can fly anywhere inside. Two of the family ride behind the dragon's neck and three fly around him. Luna's chest pat ends it, and Morrow lets go of himself and becomes the Lodestar, moved here from Viera. The final fight is the one exception to the three-member party cap, now written into the [campaign structure](../story/CAMPAIGN_STRUCTURE.md).

**Grown-up powers.** Luna's is Paul's. The other four are drafts Paul hasn't confirmed, written into the story as PROPOSED:

| Who | Power today | Evolved, PROPOSED |
| --- | --- | --- |
| Luna | Sticky goo, Splat, Unplug | **CONFIRMED:** "creating matter of any shape and size on command": walls, bridges, ramps, cages and stepping stones, from a pebble to a building |
| Lyla | Scans weak spots and reveals enemies and areas (P12) | Reads the whole fight: every weak spot on Morrow marked for the whole family at once, his next attack shown before it comes; in the rescue, she finds the parents inside the gold |
| Luke | Tether lines, swinging, Iron Spider legs, stealth | Lines that root into anything and hold it: a web across the sky that pins Morrow's gold plates in place and swings the family between them; in the rescue, they hold the gold still |
| Maria | The party block (P14), healing, wand charms from each world | *Domara*: a shield shaped like the house over the whole family and the dragon at once |
| Paul | Rocket flight, repulsors, the red-lit blade, engineering | The armor's machine parts come back alive: every power at once for one moment, the blade and Repulsor Grip tearing gold plates off, never touching what's underneath |

| ID | Sub-feature | Standard | Measured by | Today | Status |
| --- | --- | --- | --- | --- | --- |
| FIN-01 | Morrow, recognisably | Reads as Morrow from near, middle and far: the white-gold light first, then the gold star-dragon machine body when he's refused ([look](../story/MACHINE_GOD_AND_ELEMENTAL_SUITS.md)); wins a blind vote against a generic machine boss *(proposed)* | M5, M10 | Not built | NOT BUILT |
| FIN-02 | All five as adults | Grown Luke, Luna and Lyla and the older Paul and Maria, each in suit and helmet (G13), each passing the screenshot judge; likeness follows SD-125 and its separate production decision | M10, M9 | Not built | NOT BUILT |
| FIN-14 | The kids rescue the parents | Played by the three grown kids only (inside the party cap); Lyla finds both parents, Luke's lines hold the gold, Luna builds the way, and a touch frees them; never fails, never frightening, under 3 minutes for a player who knows what to do *(proposed)* | M3, M9 | Not built | NOT BUILT |
| FIN-15 | The controlled area | Morrow can fly anywhere inside Earth's Keep and never outside it; the edge is visible from every camera; nobody is ever trapped outside the fight *(proposed)* | M3 | Not built | NOT BUILT |
| FIN-03 | Who the player controls | One leader at a time, switchable at any moment; the other four act on their own and answer the sidekick button; each one helps (a hit, a save or a lift) at least every 20 s *(proposed; OPEN with Paul)* | M3 | Not built | NOT BUILT |
| FIN-04 | Luna makes matter | At least five shapes (wall, bridge, ramp, cage, stepping stone) at three sizes, appearing within 0.3 s of the press, never failing to appear, never trapping a family member *(proposed)* | M3 rule tests | Not built | NOT BUILT |
| FIN-05 | Lyla reads the fight | Every weak spot marked for everyone in one scan; each of Morrow's attacks shown at least 1.5 s before it lands *(proposed)* | M3 | LY-04 help exists in The Hum only | NOT BUILT |
| FIN-06 | Luke's rooted lines | A line holds any gold plate still for at least 3 s; the family can swing between any two lines *(proposed)* | M3, M2 for swing smoothness | Playground swing exists (PG-02) | NOT BUILT |
| FIN-07 | Maria's house shield | Covers all five and the dragon at once, as PB-01 covers a party *(proposed)* | M3 | PartyGuard covers a party (PB-01) | NOT BUILT |
| FIN-08 | Paul's every-power moment | Blade and Repulsor Grip only ever touch gold; nothing inside is touched in 100% of test hits (V9) | M3 | Not built | NOT BUILT |
| FIN-09 | The dragon, a real organic dragon again | Plates gone and living scales, skin and wings on the same rig (SD-080's organic reference), at the living size of 18 m nose to tail and 22 m across (SD-174); wins a blind vote against the mecha look; still meets DF-02 and DF-03 | M5, M2 | The Oscar dragon is organic underneath its fitted plates; no plate-off look yet | NOT BUILT |
| FIN-10 | The coordinated attack | One call starts a move by the dragon, with two riding at his neck and three flying around him (SD-174); every member's part visible; the camera keeps at least five of the six in frame; it lands on a marked weak spot *(proposed)* | M3, M7 on a clip | Not built | NOT BUILT |
| FIN-11 | Everyone flies their own way | Paul's rockets, Maria's bubble, Luke's lines, Luna's bursts and Lyla's light-wings (SD-127), each with no jolt growth across frame rates, as the smoothness meters require | M2 | Not built | NOT BUILT |
| FIN-12 | Nobody can lose, and Morrow is freed, not killed | No lose path in the fight; Morrow powers down the way every machine does; nothing has to be read | M3 | Not built | NOT BUILT |
| FIN-13 | Runs on the family computer | p95 under 16.7 ms on the Lenovo with five heroes, the dragon and Morrow on screen, or a lighter tier switches on | M1 | Not built | NOT BUILT |
| FIN-16 | Riding behind the neck (P20) | Two riders on a saddle at the base of the living dragon's neck; any member can leap off to fly or swing back on at any moment, and the landing on the saddle has no jolt growth across frame rates, as DF-14 *(proposed)* | M3, M2 | Not built | NOT BUILT |
| FIN-17 | The dragon goes free (P21) | Plays straight after the blink; all five take part (Lyla's cards, Luke's line, Luna's hand on his chest, the parents' hands on his nose); the gold falls away in one unbroken shot on the FIN-09 rig; ends on Morrow's arrival with no cut to a menu; nothing to read *(proposed)* | M3, M7 on a clip | Not built | NOT BUILT |

### G16 · The dragon: size, inside and riding

**What it is:** the dragon himself, across every scene he's in: his size as a ship, the cabin where the family lives and talks, the hatch, how his size changes the Dogfight, and the part of him that's family. **Purpose:** in Paul's words (P20), "The dragon is an unofficial family member … can be mounted more traditionally (let’s establish size of dragon so while mechanical, he fits the family inside of him with enough room for scenes) and also can be mounted behind the neck for this part too". **Serves:** P20, P21 and P22; CH09's "five seats inside its chest"; the galley (SD-144) and the planning panel; P16's boarding run; V5; FIN-16 for the living dragon. **Authority:** the requirement is CONFIRMED; the [sizes](../decisions/2026-12-28-the-dragon-family-size-and-freedom.md#the-size-proposed-numbers-confirmed-requirement) are PROPOSED.

**The size, in short:** as a ship, 28 m nose to tail, 32 m across the wings, a chest 6 m tall and 5 m wide, and a cabin with an 8 × 3.6 m floor, 2.7 m headroom (2.4 m at the sides), five seats, the Core, the planning panel and a galley. As a living dragon, 18 m and 22 m, with two riders behind the neck. The [asset contract](../engineering/DRAGON_ASSET_CONTRACT.md#story-size-sd-174) compares this with the game today.

| ID | Sub-feature | Standard | Measured by | Today | Status |
| --- | --- | --- | --- | --- | --- |
| DR-01 | The ship's size | 28 m nose to tail and 32 m across, within 5%, read from the export receipt's bounds *(proposed)* | M3: [`tools/dragon_size`](../../tools/dragon_size/README.md) reads the receipt | Oscar is normalized to a 10.8 m wingspan (`tools/prepare_oscar_dragon.py`), about a third | BELOW |
| DR-02 | The cabin, with room for scenes | Floor, headroom, five seats, the Core and panel and the galley as specified; a camera fits 1.2 m or more from every face; one wide shot from the front window holds all five seats; every seat can be walked to from the hatch *(proposed)* | M3 ([`tools/dragon_size`](../../tools/dragon_size/README.md)), then the same check on a built cabin's layout; M10 on the wide shot | The spec passes 33 of 33 checks ([first run](../reports/2026-12-28-dragon-size-check.md)). No interior anywhere in the Unity project | NOT BUILT |
| DR-03 | The hatch opens into the cabin | The boarding run (DF-13) leaves and returns through a hatch in the cabin floor under the neck, with no suit passing through a wall *(proposed)* | M3 (`BoardingState`), M7 | `HatchOffset` (0, −1.4, 1.5) on the 10.8 m model, with no cabin behind it | BELOW |
| DR-04 | Flying at the new size | Collision follows the body, not one sphere; the chase view keeps Paul's P4 layout (ship in the lower third) at 28 m; speeds and enemy sizes read the same in a side by side *(proposed)* | M2, M3 (`tools/dragon_size` reads both), M7 | One 3.3 m sphere (`DogfightEncounter.PlayerRadius`); chase camera 8 m behind and 3.1 m up (`ChaseCameraState`), which would sit inside a 28 m tail | BELOW |
| DR-05 | One of the family | In every story scene where the family is together, the dragon has a look, a sound or a move of his own, and never words (the Core speaks for the ship) *(proposed)* | A scene checklist; M9 | Story drafts only; no built scene gives him a reaction | NOT BUILT |
| DR-06 | Food out of thin air (P22, P23) | A kid asks by voice or picture and the food is on the galley counter within 1 s; the staples (chicken fingers and French fries, ice cream) always come out; it's how the family recharges and stocks the bag (SU-04); the joke returns at least once a world and in the finale callback, with the beats in the [plan](../decisions/2026-12-28-the-dragon-family-size-and-freedom.md#food-out-of-thin-air-sd-177) *(proposed)* | M3 for the rules; a scene checklist; M9 | Story plan only | NOT BUILT |

Nothing is rescaled yet. The scale, collision, cameras, speeds and enemy sizes change together, in one batch, with a before-and-after clip, so the Dogfight's feel is checked once.

## Review environments

The places where the game is built, measured, watched and judged.

### R1 · The Lenovo Windows players and Phase 0

**What it is:** the only machine with Unity today, the [Phase 0 runner](../../tools/phase0/README.md) and its offline dashboard. **Purpose:** real builds, real frame times, real pictures. **Serves:** V7, P1, P3 (every frame-time number above comes from here).

| ID | Sub-feature | Standard | Today | Status |
| --- | --- | --- | --- | --- |
| RV1-01 | Every scene builds | 9 of 9 players build (eight scenes plus the title) | 8 of 9: the title's rehearsal failed | BELOW |
| RV1-02 | Every scene timed | M1 numbers for each scene on the current code word | Timed: G2, G3, G4, G5, G6, G7, G8. Not: G1, G9 | BELOW |
| RV1-03 | The build is current | Newest code word built within a day of its merge *(proposed)* | STARDUST `29429360` on Story, Town, Arena and Dogfight. Three Story boots passed. Later gestures, PERIGEE and SUNBEAM are outside that stamped build | PARTIAL |
| RV1-04 | Captures aren't blank | No black frames in any capture | Fixed after a black capture (`88f021c`) | MEETS |

### R2 · Unity Build Automation (cloud)

**What it is:** two manual targets, First Contact WebGL and Windows x64, on `build/together` ([cloud targets](../reports/2026-12-26-cloud-targets/README.md)). **Purpose:** builds without the Lenovo. **Serves:** P8, P1 (SD-152: "so we don't need desktop plugged in"). **Builds follow the [cloud build budget](quality-loop.md#cloud-build-budget):** Paul asked on December 27 for fewer builds, one "after you feel you've reached a milestone". A milestone is a [batch](quality-loop.md#waiting-for-next-cloud-build) with a change Paul or the kids would notice while playing. Name the moment and the difference the player will see, hear or feel. A measurement or compile fix alone does not qualify. Keep batching when the free balance is unknown or insufficient.

| ID | Sub-feature | Standard | Today | Status |
| --- | --- | --- | --- | --- |
| RV2-01 | WebGL builds pass | Each requested manual build passes | #1 to #3 failed on compile errors. #4 through [#8](https://github.com/paulmalmquist/space_dragon/actions/runs/52073839898) passed | MEETS |
| RV2-02 | Windows target timed | M1 numbers from a cloud Windows player | [6,178 intervals](../reports/2026-12-27-hum-timing/README.md) at 512 × 288. [BEACON desk](../reports/2026-12-27-beacon/README.md) · 169 WARP intervals at 1366 × 768, p95 379.91 ms. Physical check pending | REFERENCE ONLY |
| RV2-03 | Scenes covered | Every gameplay environment has a target | [Windows #3](https://github.com/paulmalmquist/space_dragon/actions/runs/52057192393) verified the shared title, The Hum, Town Drive and Dogfight. WebGL #7 and #8 played The Hum through Day 2 | BELOW |
| RV2-04 | Inside the monthly limit | Free minutes only, project cap 150 per month, one request per player-visible milestone and at most one per target per UTC day | [138 minutes through WebGL #8](https://github.com/paulmalmquist/space_dragon/actions/runs/52133304039), 12 project minutes left, 18 needed. Organization balance unknown. December closed. Three of the first 13 builds failed to compile | MEETS (minutes), BELOW (pace) |

### R3 · Before-and-after clips

**What it is:** fixed routes filmed per code word ([clip tool](../../tools/clip/README.md)), published on the public [`lenovo/results` clips folder](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips). **Purpose:** Paul sees what changed without playing. **Serves:** P8, P7.

| ID | Sub-feature | Standard | Today | Status |
| --- | --- | --- | --- | --- |
| RV3-01 | Dogfight side by side | One per Dogfight build, 1920 × 540 at 30 fps, 30 s | [Six](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips), from `d633f66` to METEOR `90d79ef`. The four measured have that size, rate and length | MEETS |
| RV3-02 | First Contact preview | Retain earlier browser previews and use new WebGL builds for stills | [Eight APERTURE stills](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-27T07-37-10-062Z-APERTURE-Unity-WebGL-8774d5340173-first-contact) show Play, the family flying over water and the saved Day 2 map. Earlier previews retained | MEETS |
| RV3-03 | First Contact offline recording | 2–3 minutes at 60 fixed steps a second with game sound | [ORBIT · Windows #2](../reports/2026-12-27-offline-capture/README.md) · 9,607 frames, 160.117 seconds, bedroom through map | MEETS (capture) |
| RV3-04 | The Hum through Day 2 | 2–3 minutes at 60 fixed steps with sound and 29 chapter markers | [DAYBREAK #3 and ECHO #4](../reports/2026-12-27-cloud-films/README.md#echo--the-hum) each verified 9,959 frames, 165.983 s, all 29 markers and stereo game audio | MEETS |
| RV3-05 | Town Drive full trip | 2–3 minutes at 60 fixed steps with sound and moving spring steering | [ECHO · Windows #4](../reports/2026-12-27-cloud-films/README.md#echo--town-drive) · 10,646 frames, 177.433 s and all 14 markers. Spring motion at frame 1,282 | MEETS |
| RV3-06 | Dogfight victory and restart | 2–3 minutes at 60 fixed steps with the five recorded flight sounds | [ECHO · Windows #4](../reports/2026-12-27-cloud-films/README.md#echo--dogfight) · 9,662 frames, 161.033 s, all 15 markers and stereo game audio | MEETS |

### R4 · Code word stamp

**What it is:** the corner label and F2 list in every player ([code words](quality-loop.md#code-words)). **Purpose:** Paul knows which build he's looking at and what to look for. **Serves:** P7. Measured as TT-03.

### R5 · Smoothness meters

**What it is:** frame-rate sweeps outside Unity. **Purpose:** catch snaps and shake before anyone plays. **Serves:** P3, P5.

| ID | Sub-feature | Today | Status |
| --- | --- | --- | --- |
| RV5-01 | Dogfight bank and camera | DF-02, DF-03 | MEETS OUTSIDE UNITY |
| RV5-02 | Town Drive steering | TD-03 | MEETS OUTSIDE UNITY |
| RV5-03 | Town Drive look-around | TD-04 | BELOW |
| RV5-04 | Hero, Arena, story flight, house camera | HUM-08, PG-03, AR-05, FC-09 | PARTIAL · Playground and Arena done; story flight and house camera have no meter |
| RV5-05 | The family walking, turning and using their hands in chapter one | HUM-03, HUM-04 | MEETS OUTSIDE UNITY (at four rates) |
| RV5-06 | The Hum's camera: heads in the picture, no whip turns | HUM-15 | MEETS OUTSIDE UNITY |

### R6 · Engine-free tests and GitHub checks

**What it is:** C# rule tests, parity harnesses, compile checks, Node and Python tests, run by "Foundation and game checks" on GitHub. **Purpose:** nothing merges broken. **Serves:** V4 (rewards once, nothing lost). **Standard:** every suite passes on each merge into `build/together`. **Today:** passing at `3924b86` per the newest receipts. **Status:** MEETS.

### R7 · Asset workshop and night shift

**What it is:** GitHub machines build models in Blender on `art/<name>` branches ([workshop](../../tools/asset-workshop/README.md)); two fresh readers vote blind ([night shift](../../tools/night_shift/README.md)). **Purpose:** better models without Paul. **Serves:** P2, P1.

| ID | Sub-feature | Standard | Today | Status |
| --- | --- | --- | --- | --- |
| RV7-01 | Candidates made | One new model per cycle on the backlog *(proposed)* | 8 candidates from December 24 and [5 street props](../reports/2026-12-27-street-props/README.md) from December 27 | BELOW |
| RV7-02 | Candidates in the game | Every winner tried in the game view | [8 of 8](../reports/2026-12-27-beacon/README.md) seen and judged in Unity. Seven candidates preferred, original desk kept | MEETS (review) |
| RV7-03 | Readers qualify | 10 of 10 on calibration, both orders | 10 of 10 each | MEETS |
| RV7-04 | A losing model switches itself off | A model that looks worse than the shape it replaced in a real build is off before the next build, and stays off until newer pictures do better *(proposed)* | [M10](../../tools/screenshot_judge/README.md) agrees with all 8 votes, and switched a spoiled mailbox off in a copy of the repository. Its [cloud job](../../tools/unity/cloud/README.md#the-judge-at-the-end-of-a-run) hasn't run on GitHub yet | MEETS OUTSIDE UNITY |

### R8 · Sound workshop

**What it is:** CC0 and CC BY recordings downloaded and checked on GitHub ([sound workshop](../../tools/sound-workshop/README.md)). **Purpose:** realistic sound with licenses a public repo can carry. **Serves:** P5, P9. **Standard:** every cue has a license card and rebuilds byte for byte. **Today:** 5 cues, 2.5 MB, rebuild byte for byte. **Status:** MEETS. Hearing them is DF-06.

### R9 · Family site on Railway

**What it is:** the small family website on the `family-site` branch, pinned to one commit ([site](../../tools/family-site/README.md)). **Purpose:** a phone-friendly page for models and toys that passed their checks. **Serves:** P1 and P2 indirectly (Paul can look at winning models). No game goes there without Paul's yes. **Today:** sleeping, pinned. No standard is tracked.

### R10 · Browser labs and the portable file

**What it is:** the Babylon First Contact, Walk around, House tour, and the browser Arena, Drive, Dogfight (Three.js) and Relay pages, plus `First-Contact.html` ([commands](../../REVIEW_ENVIRONMENTS.md#browser-offline-and-hosted-builds)). **Purpose:** behavior references and rollback while Unity takes over (SD-072). **Serves:** no story beat directly. In VECTOR all five web entries display Reference, scene and engine. Dev, Offline and Local edits identify runs without a fixed release revision. See [candidates D4 and D6](#candidates-for-deprecation).

### R11 · Review registers

**What it is:** [REVIEW_ENVIRONMENTS.md](../../REVIEW_ENVIRONMENTS.md), [TEST_ENVIRONMENTS.md](../../TEST_ENVIRONMENTS.md), `npm run review:status`, and this page. **Purpose:** know what exists and what to check. **Serves:** P11. Since December 27 this page is the one list ([D10](#candidates-for-deprecation)). **SUNRISE** · `node tools/environments/board.mjs --check` now covers all eight scenes and 3,338 files. The cloud export maps to the chapter, Town Drive and Dogfight, and offline recording covers First Contact, Town Drive and Dogfight.

### R12 · Story readers and pretend players

**What it is:** the [story checker](../../tools/story-checker), cold readers and pretend players (prompts 3 and 4, done). **Purpose:** automated reads of the story and simulated input. **Serves:** V1, V4. No standard tracked here; they don't measure quality of look or motion.

### R13 · Toy box one, "Little Lights"

**What it is:** a browser toy (`toys/`), prompt 2, done. **Purpose:** a test of play ideas. **Serves:** none after SD-156. See [D3](#candidates-for-deprecation).

### R14 · Dragon inspectors and galleries

**What it is:** the browser dragon inspector, Oscar ship comparisons on `ship-gallery`, and the older dragon galleries. **Purpose:** compare dragon versions. **Serves:** V5. See [D7](#candidates-for-deprecation).

## Candidates for deprecation

Paul asked for these on December 27 and retired all but D7 and D14 the same evening. "Retired" means no longer offered, built or kept in step; code and history stay in Git. **What was done and what's still open for each one is in the [decision](../decisions/2026-12-27-retire-side-environments.md).** Kept: D7 (rollback for the dragon) and D14 (fallback until the recordings are heard).

| # | Candidate | Why | What replaces it | What would be lost |
| --- | --- | --- | --- | --- |
| D1 | RETIRED · **The older First Contact opening** as the way into Day 1 (desk, pod, scanner, map with `-storyOff`) | Two chapter ones exist. SUNRISE replaces this opening in the shared title and web export (SD-156) | G1 The Hum, via HUM-11 | The house tour views, the overhead map and the 101 rule tests' opening cases. Space Blocks (CH03) stays as a part to reuse |
| D2 | RETIRED · **The desktop play menu** of seven separate Windows programs | SD-156: "One program. Nobody picks a scene from a list" | G9, the title in one player | A quick way to open one scene for diagnosis. Keep the programs as build targets for the Lenovo only |
| D3 | RETIRED · **Practice corner and toy boxes:** the title's Practice games, toy box one ("Little Lights"), and prompt 6 (toy box two, not started) | Paul: "Those mini games are not helpful and not really part of the overall vision" | The story chapters | The toy's quiet-moment and help-without-blame experiments; their notes stay in the [toy box receipt](../reports/2026-12-24-toy-box-one/README.md) |
| D4 | RETIRED · **The browser game builds:** Babylon First Contact, Walk around, House tour, and the browser Arena, Drive and Relay | Unity owns production (SD-072, SD-110). Keeping both in step is the drift REVIEW_ENVIRONMENTS warns about | The Unity scenes and the cloud WebGL build | The fastest no-install route to try a change, and a rollback for behavior. The npm browser tests would shrink |
| D5 | RETIRED · **Relay Run as its own program** | Same movement as the Playground; it started as "a separate experiment" (draft PR 38) and serves no chapter on its own | G6 for movement; CH04's mission when built | The district, the bridge swing and the rooftop boarding. Fold those into the Playground or CH04 instead |
| D6 | RETIRED · **The browser Dogfight** (the Seele Three.js export) | Frozen Three.js environment. The experimental roll comparison stays on its reference branch. Judge the current Oscar ship in the Unity player | G5 | The original Seele reference feel from October |
| D7 | KEPT · **Older dragon versions and their tools:** the v005 and v007 cinematic dragon, heroic, violet organic and mechanical dragon builders, about 30 scripts in `tools/` | Oscar is the selected baseline (SD-086); these are rollback only | Oscar and its prepare scripts | Rollback to an earlier look, and the organic version if SD-146 (the dragon turning organic) is chosen. The dragon itself is protected, so this is Paul's call alone |
| D8 | RETIRED · **Separate labs for abilities:** Dad's Dojo, Family Training Grounds, the Gold Arena, the Quiet Room, the Galley, the Learning Stop Bench (handoff §4) | SD-156: "An ability is made where the story needs it", not in a room of its own | The chapter that uses each ability | Isolated places to tune one ability. Keep the Dojo's feel targets for the chapter with the blade. Keep the Campaign Harness, which is a test tool, not a place to play |
| D9 | RETIRED · **The proposed 24-option review menu** (SD-103) | A menu of scenes is the opposite of one program | This page plus the clips | Nothing built; it was only proposed |
| D10 | RETIRED · **Three overlapping registers:** REVIEW_ENVIRONMENTS.md, TEST_ENVIRONMENTS.md and this page | Three lists of the same scenes is the confusion Paul named | This page as the one list; the other two kept only for commands and hand checklists, each with a pointer here | Nothing, if the commands and checklists stay |
| D11 | RETIRED · **Merged branches:** 25 branches with nothing that isn't already in `build/together`, including `quality/loop-1`, `quality/dogfight-feel`, `quality/dragon-mecha`, `quality/smooth-meter`, `quality/oscar-brake-jets`, `quality/whole-game-recovery`, `quality/build-clip`, `quality/drive-smooth-steer`, `build/keep-building`, `build/front-door`, `build/campaign-memory`, `build/unity-cloud`, `test/toybox-1`, `test/pretend-players`, `test/story-checker`, `codex/first-contact-journey`, `codex/relay-run`, `story/first-night`, `fix/first-contact-webgl-player`, `art/night-shift`, `art/ship-lab`, `audio/sound-design`, `capture/offline-60` and two old `claude/project-thread-*` branches. Three are from December 27 and may still be in use | Fully merged; they make the branch list hard to read | `build/together` | Nothing; every commit is already in `build/together` |
| D12 | RETIRED · **Old side branches with unmerged work:** `feat/town-drive-lab` (October 31, 18 commits), `cloud/probe` (a temporary Blender test), `cloud/asset-workshop` and `cloud/family-site` (December 24 starts later replaced by `asset-workshop` and `family-site`) | Superseded by later branches | The later branches | Whatever those few commits hold; check each before deleting |
| D13 | RETIRED · **Finished prompts and "keep building":** [KEEP_BUILDING.md](../../KEEP_BUILDING.md) (replaced by prompt 10) and prompts 2 to 5 (done) | Done or replaced, but still read by fresh sessions | Prompts 1 and 9 to 14 | The history of how they were run; move them to an archive folder instead of deleting |
| D14 | KEPT · **The code-made Dogfight flight sound** (`DogfightSynth`) as the default | Paul called it "lo fi 8 bit"; SD-157 replaced it | The recorded cues | The fallback if a recording fails. Keep the fallback through the live device check |

Still Paul's to answer, not new here: whether to replace the five older Sonniss files that can't stay in a public repo.

## How the quality loop uses this page

1. Take the top row of the gap table that the cycle can act on. A row that waits on Paul (rank 2 today) stays at the top but is skipped by cycles that can't move it.
2. Measure the part before changing it, with the tool in its row. If nothing can measure it, building the tool is the job.
3. Change it, measure again, and write both values in the part's row.
4. Rescore the row and re-sort the gap table. A part at distance 0 leaves the table.
5. Add a line to the change log below with the code word.

## Tracking updates

Left for the inbox and ledger's writers, so two sessions don't take the same number: Paul's two December 27 asks above need an inbox entry with their date and the next unused SD number (SD-158 when this was written, check again), pointing here.

## Change log

**December 28 · Recharge and field crafting (P23).** Paul corrected the food plan: the dragon's food is how you recharge between missions and stock up before you leave, and anything while out requires gathering and crafting. DR-06 rewritten; SU-04 (recharge and stock up at the dragon) and SU-05 (gather and craft in the field) added with gap rows at 9; SD-144's crafting moves from the galley to the field.

**December 28 · Food out of thin air (P22).** Paul: the dragon can make any food, and the kids always ask for the same staples as an inside joke. Added DR-06 and its gap row at 9, after DR-05, and a PROPOSED plan of eight light beats ending in a finale callback, where grown Luna makes the dragon a French fry ([decision](../decisions/2026-12-28-the-dragon-family-size-and-freedom.md#food-out-of-thin-air-sd-177)). The galley's gathered recipes keep their job.

**December 28 · The dragon (P20, P21).** Paul made the dragon an unofficial family member who fits the family inside while he's a machine and can be ridden behind the neck in the finale, and made him Morrow's brother, freed from Morrow's stasis into an organic, mortal dragon, which starts the final fight. Added G16 with five parts and a proposed size, checked by a new [size check](../../tools/dragon_size/README.md) whose first run moved the Core beside the pilot seat (28 m ship with an 8 × 3.6 × 2.7 m cabin; 18 m living dragon), FIN-16 and FIN-17, and seven gap rows; the four at 9 come after the Dogfight's orbit scenery. The story drafts moved his freedom from Viera's Rest Garden to right after the blink ([decision](../decisions/2026-12-28-the-dragon-family-size-and-freedom.md)).

**December 28 · The finale (P19).** Paul set the final boss fight: Morrow, all five as adults with the kids' powers evolved, Luna making matter of any shape and size, and a coordinated attack of the organic dragon with the family flying around it. Added as G15 with 13 parts, a table of PROPOSED evolved powers for the others, and four gap rows. Plan only: nothing is built on unplayed scenes. Open: control in the fight, the end of Paul's sentence, which SD-146 version, and the story drafts that still have Morrow gone before the secret act.

**December 28 · The finale revised (SD-173).** Paul: the sentence ended at "flying around"; Morrow is in a controlled area but can fly; the kids rescue the parents in this act; "revise everything to fit". The story drafts now retire the Hollow and move the Lodestar to the end of the secret act ([decision](../decisions/2026-12-28-finale-against-morrow.md)). G15 gains FIN-14 (the rescue) and FIN-15 (the controlled area).

**December 28 · SD-171 · VIS-02 and VIS-05.** [Paul chose the defaults](../../ideas/INBOX.md#december-28-2026--town-drive-graphics-defaults-sd-171). The [shared DAYSTAR players](../reports/2026-12-28-town-drive-defaults.md) passed both driving minutes. The original store transition still exceeded 33 ms, and a wet gutter stands out in some views. Human review and the remaining visual work stay open.

**December 27 · SD-168 · VIS-02 and VIS-05.** [Paul chose Town Drive first](../../ideas/INBOX.md#december-27-2026--town-drive-surfaces-on-the-lenovo-sd-168). [SKYLIGHT](../reports/2026-12-27-town-drive-surfaces.md) passed the driving targets, corrected window depth and bound scanned stucco. SKYLIGHT held defaults pending better wet road shadow contact. Decals, upright grass and roof tiles remain open.

**December 27 · TD-17 through TD-24.** The [Lenovo rerun](../reports/2026-12-27-echo-street-review/README.md#lenovo) put all 26 spans under the distance target, so TD-17 moved down to the group awaiting player evidence. The source table covers every section. All 172 Town Drive EditMode cases passed. Timing, movies and a street vote are separate checks.

**December 27, 2026.** First version: 10 gameplay and 14 review environments, 89 sub-features with a standard in the tables, plus single standards for R4, R6 and R8, 16 ranked gaps and 14 deprecation candidates. Values read from the December 25 Lenovo receipts, the December 26 and 27 cloud receipts and the code. No game change.

**December 27, 2026, later.** Paul retired 12 of the 14 candidates. The default shortcut now opens Space Dragon Story, the title's Practice button is gone, and the retired documents say so at the top ([decision](../decisions/2026-12-27-retire-side-environments.md)). TT-04 moves to MEETS OUTSIDE UNITY. GitHub refused this session's branch deletion, so the 24 branches are listed for Paul. No change to how the game looks or moves.

**December 27, 2026, Lyla's scan.** Paul: "Lyla scans weak spots and reveals information about enemies and areas." Added as P12 and G11 with seven parts. The only scan in the game today is The Hum's pod scan. LY-01 to LY-03 enter the gap table at rank 5.

**VECTOR · December 27 UTC** · [DF-03 and TT-03 checks](../reports/2026-12-26-vector/README.md) on [ca0061d](https://github.com/paulmalmquist/space_dragon/commit/ca0061dc484b8ee756b459d86b00319515c20780). Seven failures on the previous roll code fell to zero in 358 managed cases. Five browser routes now label their engine at both tested sizes. The Unity Dogfight comparison count remains zero until the player is rebuilt. No new art or audio.

**QUASAR · December 27, 2026.** Three quality jobs merged. HUM-04 now has a tool: the walk meter plays all of chapter one outside Unity, and planted feet slide 3.0 m in all instead of 35.8 m, worst step 7.7 cm instead of 73 cm; still above the 2 cm standard, so BELOW and rank 5. TD-07 moves from NOT BUILT to OFF: five street props built and photographed, waiting on their blind vote (rank 7). New tool M10, the screenshot judge: on AURORA's living-room pairs it scores the sofa a WIN (shadow contact 0 to 91), the TV a WIN, the desk a TIE and the shelves MIXED (texture up, lighting down); none of the four is on, so nothing switched off. Across builds it flags shadow contact drops in `arrival` and `reveal` from PULSAR to AURORA for a look. NOT TESTED in Unity: the walking, the props and the judge on Windows captures.

**SUNRISE · December 27 UTC.** HUM-11 drops from 9 to 3. The title and web export now use The Hum, with scene checkpoints through bedtime and one Day 2 sunrise. The [managed checks](https://github.com/paulmalmquist/space_dragon/actions/runs/52052694732/job/160947239428) cover interrupted saves and duplicate rewards. Player evidence is separate.

**SUNRISE · December 27 UTC · Cloud scenes.** RV2-03 now covers three recording routes in code. [The manual export](../../tools/unity/cloud/README.md) verifies the scene list and credits. TD-12 and DF-10 remain open until real captures exist.

**SUNRISE · December 27 UTC · Offline film.** RV3-04 to RV3-06 distinguish three full routes from the older ORBIT take and 30-second comparisons. [Capture verification](../../tools/clip/README.md) includes marker order, timestamps, sound, movement and the player stamp.

**SUNRISE · December 27 UTC · LY-01 to LY-03.** The gap falls from 9 to 6 for partial coverage in [nine rule cases](../../tools/unity/contact-statetest/LylaScannerTests.cs). Two chapters now have scan definitions. The remaining chapters, visual cues, sound and in-game timing are open.

**SUNRISE · December 27 UTC · FC-05 and TD-15.** [First measurements](../reports/2026-12-27-scene-density/README.md) replace “no tool”. The combined gap stays at 6 because the room falls short of 5 px/cm. The sampled street surfaces clear 2.5 before mip selection.

**SUNRISE · December 27 UTC · TD-04 and HUM-11.** Q and E now ease into the existing chase orbit speed limit. The Day 2 test waits for a live home, playable map and neutral input. The tower gives back the physics clock when it falls or the family exits early.

**SUNRISE · December 27 UTC · TD-04 and LY-01 to LY-03.** TD-04 falls from 4 to 2. All ten steering and orbit tests pass. [117 contact tests](https://github.com/paulmalmquist/space_dragon/actions/runs/52054358175/job/160952552522) now include the nine scan cases.

**December 27 UTC · HUM-02.** Zero timed chapter routes became one instrumented Windows rehearsal with eleven beats. Six new checks cover the clock data and the three-launch procedure. The gap stays at 9 pending the physical Windows measurement. No new assets or licenses. [Method and limits](../reports/2026-12-27-hum-timing/README.md).

**DAYBREAK · December 27 UTC · HUM-11, TT-02 and RV3-02.** [Save and media checks](../reports/2026-12-27-daybreak/README.md) cover invalid files, the waiting sunrise, a mid-fall exit and the eight browser views. First Contact, Town and chapter tests rose from 249 to 266. The browser waits for a verified write before each of three reloads. The handoff gap stays at 3 until a player passes. No new art or audio.

**SUNRISE · December 27 UTC · AR-05.** The new Arena meter compares the same windup, strike and dodge at four frame rates and one uneven cadence. The combined gap stays at 6. The managed run is above the acceleration growth limit.

**SOLSTICE · December 27 UTC · HUM-04.** At 60 fps the worst slide fell from 7.75 to 1.94 cm and total slide from 2.98 to 0.97 m. A step on uneven frames still slips 2.06 cm. The uneven run has four stutters, up from three. The gap stays at 6 against the 2 cm target. [Measurements and comparison switch](../reports/2026-12-27-solstice/README.md). No new assets or licenses.

**DAYBREAK · December 27 UTC · Windows #3.** [One successful build](https://github.com/paulmalmquist/space_dragon/actions/runs/52057192393) at 9636292 verified the title and all three gameplay routes in the archive. RV2-03 advances from one verified scene to three. [Town Drive](https://github.com/paulmalmquist/space_dragon/actions/runs/52059106748) and [Dogfight](https://github.com/paulmalmquist/space_dragon/actions/runs/52059110265) both reached their first gameplay event then stopped at the first listener read. RV3-05 and RV3-06 have no usable take yet.

**December 27 UTC · Windows #3.** DAYBREAK passed the [Windows rehearsal](https://github.com/paulmalmquist/space_dragon/actions/runs/52059117056) with two cold restarts, one sunrise and a playable map. HUM-11 drops from 3 to 0. TT-01 and TT-02 pass in the player. HUM-02 remains at 9 for hardware timing. ECHO checks 800 stereo samples per picture before encoding. The ten original flight and combat WAVs passed the decoder and sample count check. No new assets or licenses.

**DAYBREAK · December 27 UTC · WebGL #7.** [The player](https://github.com/paulmalmquist/space_dragon/actions/runs/52057315100) at 9636292 opened The Hum from the title, restored flight and reopened the Day 2 map with one note and one piece. [Eight checked stills](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-27T05-14-15-067Z-DAYBREAK-Unity-WebGL-963629259ce4-first-contact) are in the gallery alongside the previous captures. RV3-02 advances from a publisher test to a real player result.

**December 27 UTC · RV3-04 and RV2-04.** [The Hum](../reports/2026-12-27-cloud-films/README.md) now has a verified title-to-sunrise movie. The ECHO Windows export passed with three named recording routes. 114 project minutes used.

**BEACON · December 27 UTC · TT-03, RV2 and RV3-02.** [DAYBREAK WebGL #7](../reports/2026-12-27-beacon/README.md) passed the route with three reloads. All eight PNGs matched the published media. One obscured title puts the build stamp below target. The new capture flag and scroll area need a player check.

**BEACON · December 27 UTC · RV7-02, FC-04, TD-08 and DF-08.** Corrected the game view baseline from 0 to 4 based on the earlier AURORA vote. The [photo runner](../../tools/unity/cloud/README.md#compare-moving-vehicles) now checks the three moving traffic types and the first enemy. The gap stays at 6. All eight defaults stay off.

**APERTURE · December 27 · DF-02.** [The aim zoom check](../reports/2026-12-27-oscar-aim-zoom/README.md) keeps more of Oscar in frame and bounds lens acceleration. The measured status stays outside Unity. Next player check covers both rolls, brake turns and the reticle against nearby asteroids.

**ECHO · December 27 UTC · RV3-06 and DF-06.** [Dogfight](../reports/2026-12-27-cloud-films/README.md#echo--dogfight) is the first verified Windows combat loop with live game events rendered to stereo. RV3-06 meets the movie target. DF-06 falls from 6 to 3 pending live listening. DF-10 needs a second build.

**BEACON · December 27 UTC · TD-08, DF-08, RV7-02 and RV2.** [Windows #5](../reports/2026-12-27-beacon/README.md) takes Unity review coverage from four to eight. Seven preferred and zero switched on. The adoption gap stays at 6. The full-minute desk check ran on WARP only.

**ECHO · December 27 UTC · HUM-01 and RV3-04.** The [second chapter movie](../reports/2026-12-27-cloud-films/README.md#echo--the-hum) reached sunrise at the same frame as DAYBREAK. The earlier live Windows player completed all 11 beats in 342.73 seconds. The physical build is now 222 commits behind the sampled integration. RV1-03 stays at 9.

**APERTURE · December 27 UTC · TT-03, RV2 and RV3-02.** [WebGL #8](../reports/2026-12-27-beacon/README.md#aperture-webgl-8) reduced obstructed captures from one to zero in the same eight views. Three reloads kept flight, the Day 2 card and the saved map in order. Project use reached 138 of 150 minutes.

**ECHO · December 27 UTC · RV3-05, TD-11 and TD-12.** The [Town Drive movie](../reports/2026-12-27-cloud-films/README.md#echo--town-drive) reached Jog Road with the piece saved once. All four recording routes now have 60 fps movies with game audio. Town Drive and Dogfight each have a first baseline for comparison.

**December 27 UTC · RV2-04, fewer cloud builds.** Paul: "Ok don't build as often then just make adjustments in a way that we can improve with fewer builds", then "After you feel you've reached a milestone". The [cloud build budget](quality-loop.md#cloud-build-budget) now governs every Unity Build Automation request, and the cloud client refuses a job that the remaining minutes can't finish. RV2-04's standard adds the pace. No game change, so the code word stays.

**December 27 UTC · RV2-04.** The [budget rules](quality-loop.md#cloud-build-budget) now require a change the family would notice and a verified free balance. The client checks the daily target limit and blocks resubmission of failed revisions. No new build or change to the historical pace score.

**December 27 UTC · TD-17 to TD-24, the prologue drive.** Paul made the Town Drive the prologue: Maria's errands and the school run before anyone can fly, with buckling the kids in as a basic challenge, an accurate map and placeholder schools (P13, [decision](../decisions/2026-12-27-prologue-drive.md)). Eight parts added. The [OpenStreetMap pipeline](../../tools/osm_town/README.md) measured the drive for the first time: residential streets within 2 to 4 m, the arterial legs 0.6 to 1.4 km off and 37% invented, so TD-17 enters at rank 3. The [ECHO review](../reports/2026-12-27-echo-street-review/README.md) ranks 12 street faults; signs are two to three times real size. `DriveSignage` and `DrivePrologue` pass 25 tests outside Unity. No scene change, no cloud build.

**December 27, 2026 · Party block, supplies, helmets and boarding (P14 to P16).** Added G12 (Mommy's block and supplies, six parts), G13 (helmets, four parts) and DF-13 to DF-17 (boarding). Rules and meters are built outside Unity: 32 new campaign cases (140 in all) and 19 new Dogfight cases (396 in all). DF-16 enters the gap table at rank 3; HEL, PB-03 and SU-03 at 6. The helmet workshop's seventh run built all five helmets; 19 of 20 views pass the screenshot judge. Boarding is off and nothing here is player-visible, so the code word is unchanged and nothing waits for a cloud build.

**HALO · December 27 UTC · AR-05.** The Arena meets the smoothness growth target outside Unity: dodge 1.00×, lunge 1.07× from 60 to 240 Hz (was 2× and 8×). Row 16 now waits on PG-03 and a player run. No new assets or licenses.

**December 27, 2026 · SD-165 · HUM-13.** Paul: "Ok let's also extend the scene of discovering the box and do some exposition there." The box is the pod in the back yard (scene 2 of The Hum). Added P17 and HUM-13 at gap 3, rank 20. Before Dad lifts the fence, the family takes three looks and works out what it can, from what the story already says: the shape from the screen, a warm, sleeping, hurt thing, the screen's tune, and that it wasn't sent to them ("We were just the closest"). The lines are PROPOSED for Paul. Outside Unity, with its voices: 37.6 s, longest quiet 3.8 s, six views; [5 new checks](../../tools/unity/walk-meter/UpCloseTests.cs), all 26 walk meter and 8 chapter tests pass. The walk meter's whole-chapter numbers held or improved: worst planted slide 1.94 cm at 60 fps, 3 stutters at 30 fps (was 4). Dad pauses 2.2 s after the last line before he moves; with a shorter pause his next step slid 2.005 cm, over the 2 cm limit. The offline film's scripted presses rise from 11 to 14 by the map and 15 to 18 by goodnight, the standalone film runs about 188 s, and HUM-10's idle run is 462.2 s. Voices come from the new voice workshop on GitHub (13 of 14 heard word for word); the Unity look check is [prompt 17](astra/17-pod-up-close.md). No cloud build.

**METEOR · December 27 UTC · PG-03.** Luke's Playground gets the Arena's smooth drawn path and a new kerb glide, so a step up or down is drawn as a 0.2-second glide instead of a 34 cm pop in one fixed step. The new meter flies one scripted run (sprint, jump, two tether swings, a landing) at 30, 60, 144, 240 Hz and on uneven frames: 240 Hz peak 9,792 → 1,055 m/s², growth from 144 to 240 Hz 1.67× → 1.07×. Rules and saves are unchanged (traversal parity 0 failures). Row 16 drops from 6 to 3, waiting on a player.

**METEOR · December 27 UTC · TD-07.** The street props' blind vote ran: two fresh readers scored 10 of 10 on the exam and turned down the decoy. Mailbox, bin, street light and garden-centre fence won in both orders and are switched on; the white post-and-rail fence kept its original because fit with the road tied. Row 9 drops from 6 to 3, waiting on a player.

**December 27, 2026 · HUM-03, HUM-04 and TD-07, records.** HUM-03 has numbers for the first time and meets its target outside Unity: at 240 fps the biggest jump is 1.62 cm and the sharpest turn 41° a second (99 cm and 520° with the old movement). HUM-04 stays at gap 6 for one step in the doorway. RV5-05 is new. The white fence's two votes disagree, so it stays off. ([Walking receipt](../reports/2026-12-27-walking-meter/README.md), [props receipt](../reports/2026-12-27-street-props/README.md))

**METEOR · December 27 UTC · HEL-02.** All five helmets now pass the screenshot judge on all 20 views. The floor under the overhead light had rendered mid-grey, close to Maria's lavender from behind; a darker floor and sky fixed it (44.1 → 46.3) and raised shadow contact everywhere. The line-up is now centred in its frame. Row 17 drops from 6 to 3: what's left is Paul's pick.

**December 27 UTC, night · code check.** The prompt 11 trial switches (`SD_HOUSE_LOOK`, `SD_TOWN_LOOK`, `SD_TOWN_FIXES`, `SD_LAUNCH_FIXES`, `SD_HOUSE_MOTION`, `SD_TOWN_MOTION`) appear on no GitHub branch; their commits are local to the Lenovo. Rows FC-03, TD-01 and LO-03/LO-04 now say so, and [prompt 18](astra/18-cloud-upgrades-on-the-lenovo.md) part 0 pushes them first and switches the launch fixes on.

**December 27, 2026, evening · SD-166 · G14 and the visual uplift.** Paul: "we are still not quite where i want to be visually and graphically", with the soulsgamedev channel for the research queue. Added P18 and G14 (VIS-01 to VIS-06). The [research](../research/2026-12-27-visual-uplift.md) read the newest Windows films and the generators: Town Drive's default light is a fixed three-colour ambient with linear fog, no default scene has decals or temporal anti-aliasing, and Unity 6.7 LTS (December 4) now brings GTAO, screen-space reflections and live indirect light to URP. VIS-01, VIS-02, VIS-03, VIS-05 and DF-12 enter the gap table at 9 (ranks 4 to 8), VIS-06 at 6 and VIS-04 at 3. The Unity steps are [prompt 19](astra/19-visual-uplift-on-the-lenovo.md). Paul then said "Yes, add Unity 6.7", so part F installs 6.7 beside 6.6, upgrades a copy on its own branch and switches only after the checks and fixed views pass. YouTube refused this session, so no soulsgamedev video was read. No game change, no cloud build.

**December 27 on the Lenovo · SD-159, SD-161, SD-164 and SD-165.** [Two mapped afternoon runs](../reports/2026-12-27-echo-street-review/README.md#lenovo) completed. Road edges and wires won their fixed views. [Boarding and the Arena dome](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-27-boarding/README.md) passed the Windows timing checks. [All three pod looks](../reports/2026-12-27-pod-up-close/README.md) played with and without input. STARDUST passed three launches. The first minute still missed the frame pacing target. One line remains unclear to the recognizer.

**ECLIPSE · December 28 UTC · SD-170.** The first [scene reviews](quality-loop.md#scene-reviews), from the newest film of every scene. HUM-14 now also asks that hands touch what they hold, and meets it outside Unity. HUM-15 is new and meets its standard outside Unity: The Hum's camera no longer cuts people's heads off. Boarding (DF-13 to DF-16) stops at the enemy and at the hatch. HUM-14, HUM-15 and DF-16 join the gap table at 3, because nobody has seen them in a build. HUM-16 is new at gap 6: palm shade, puddle and flames, written and off. DF-12 stays at 9, because the Earth's light, air and passing ground are written but the star map isn't built. TD-09 gains lenses, letters and the tall sign's back, written and off. DF-10 and RV3-01 meet their standard with six side by sides, so DF-10 leaves the gap table. HUM-08's turns are now measured. ([Receipt](../reports/2026-12-28-clip-review/README.md))

**December 28 UTC · M10, RV7-04, TD-07, FC-04, TD-08 and DF-08.** The screenshot judge is rebuilt. The first one got two of the eight voted models wrong, and this one agrees with all eight. After a cloud run it now switches a losing model off by itself (RV7-04, new). TD-07 has its first pictures from a real player: the garden fence scores better at all three stops, and the other three props are too small there to count. The sofa, fighter, sedan and van had their bump maps misread in every build so far. That's fixed in the import, so rank 13 now starts with new pictures of those four. No gap score changes. ([Receipt](../reports/2026-12-28-screenshot-judge/README.md))

**December 28 UTC · SD-170 · PG-07, new.** Luke's Playground is too dark to see in TETHER's film. A brighter night is written and off, so PG-07 joins the gap table at 6. On sketches it cuts the nearly black part of the picture from 29% to 13% and won 10 of 10 blind votes. ([Report](../reports/2026-12-28-playground-night/README.md))

**GRAVITY · December 28 UTC · HUM-04.** Gap 6 to 3, rank 10 to 19. No planted foot moves over 2 cm at the four rates the walk meter ran, and it now runs 144 fps too. The cause recorded for the last step, a foot that pivots as it lifts, was wrong: the leg was too short, and hips sank up to 16 cm to help it. Heels come up now instead. HUM-04 also limits that dip from here on. RV5-05 moves with it. At 45, 75, 100 and 144 fps, 1 to 4 steps still go up to 2.6 cm. ([Report](../reports/2026-12-28-rolling-heels/README.md))

**December 28 UTC · Prompt 18 · PG-03, TD-07, FC-03, TD-06 and LO-03/04.** The [Windows review](../reports/2026-12-27-meteor/README.md) records both live comparisons. The recovered trials reached the shared branch. Launch now uses the winning cut and orbit settings by default, so that item leaves the gap table. The older photoreal look trials still need their fixed-view comparisons.
