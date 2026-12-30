# The full dogfight: four views, repairs, Maria's shield and the flyer (SD-185)

**December 30 · SD-198 · [Close pursuit](../decisions/2026-12-30-close-pursuit.md).** Fighters and racers should cross the dragon’s path and draw a turn back onto their tails. The original standoff behavior is superseded for these ships in normal waves.

**Status:** plan, December 28, 2026 (evening). Paul's words are CONFIRMED; every number, key, puzzle and name below is PROPOSED until he plays it. · Master list [G5](MASTER_LIST.md#g5--dogfight) rows DF-24 to DF-37 · Lenovo [prompt 26](astra/26-rapid-laser-and-enemy-craft.md), code word **QUICKSILVER** · [decision](../decisions/2026-12-28-full-dogfight-plan.md)

## Paul's words (CONFIRMED, December 28, 2026)

> "instead of one long beam, make it a rapid laser shot. not repeating."

> "lets scope out gameplay of switching views from inside the dragon (for repairs and hyperspace travel, other operations mid-dogfight), regular dogfight behind the dragon and then deploying a person. we should encourage different playstyles and dynamic tasks. should be balanced and somewhat challenging (we can raise and lower difficulty and make the repairs little puzzles). also scope out a shield that maria can augment from inside with her suit."

> "i really dont want to see the lazy visuals either in the dog fight. we now have tripo and the planet should also be high quality … i want dogfight (which is going well) inside repair puzzles) and an iron man like experience, acrobatic dodging when targetted, countermeasure deployment and a ticking clock when the person is deployed so that when there are a lot of enemies, you are incentivized to be quick or else the enemies will group target you and the plausible outcome would be that an individual would be overwhelmed by competent enemies"

> "gonna also need the cockpit view"

> "so the more sophisticated combat should be done through the cockpit (multi targeting and additional information on the targets) where the 3rd person should be better for maneuvering and understanding where the dragon is in relation to the environment"

> "the left burner on the dragon is asymmetrical with the one on the right." · "Add rumble" (for his PlayStation controller over USB)

> A gameplay video of *Star Wars: Squadrons* (jackfrags, "Star Wars Squadrons Gameplay is NOT what I expected!"): "lets borrow some details from this". The video itself couldn't be watched from here (YouTube blocks this session's fetches), so the details borrowed below are the publicly known mechanics of that game, which the video shows, not anything specific to this commentary. The game borrows mechanics only; no names, ships, sounds or looks.

Confirmed by these words: the primary laser is a rapid single shot per press with no auto-repeat; four views (cockpit, chase behind the dragon, inside the dragon, the deployed flyer) and switching between them mid-fight; inside the dragon you repair (as little puzzles), travel by hyperspace and run other operations; different playstyles and dynamic tasks; balanced, somewhat challenging, with difficulty you can raise and lower; a shield Maria augments from inside with her suit; the flyer feels like Iron Man, dodges acrobatically when targeted, deploys countermeasures, and runs against a clock, after which many competent enemies group-target and overwhelm a lone flyer; no lazy visuals, Tripo for models, a high-quality planet.

## 1. The rapid laser (done today, SD-185)

| Before | After |
| --- | --- |
| Holding the mouse or R2 fired twin hitscan rays every 0.19 s, drawn as two lines from the wings all the way to the hit, held 0.23 s so they overlapped into two **steady long beams** | **One press is one twin shot.** Holding never repeats. Each shot is two short bolts, 30 m streaks travelling 1,600 m/s, with a 0.06 s flash on each live wing. The hit is decided when you fire and lands when the bolt arrives (0.19 s at 300 m), on the ship it hit, even as that ship moves |

- **Rate:** fastest 7 shots a second (0.14 s recovery). A tap during recovery is kept for 0.12 s and fires when the wings are ready, so fast tapping is never swallowed.
- **Damage:** 12 a shot (was 8 a held pulse). Tapping four times a second matches the old held stream (48 against 42 a second); hard tapping tops out near 85. A fighter (216) takes 18 shots.
- **Code:** `LaserTrigger` and `LaserBolt` in [`LaserShot.cs`](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/LaserShot.cs), wired in `DogfightEncounter` (`LandLaserShots`) and drawn by `ShipWeaponsVfx.FireBolt`. Large craft shots land the same way. The plasma mouth shot (no spacecraft) follows the same one-press rule.
- **Checked here:** 8 new rule tests pass among 467 (`tools/unity/dogfight-statetest`); the runtime and EditMode tests compile against Unity's reference assemblies (`tools/unity/dogfight-compile`). **Not seen in Unity.** The two Windows autopilots now tap instead of holding; the WebGL verifiers tap too.

## 2. The four views and switching

**December 29 · [CANOPY](../reports/2026-12-29-canopy/README.md)** implements the chase and pilot-seat switch. Press V or R3. In the seat, the wheel and brackets pick contacts, Y toggles a tag and Alt with the wheel or brackets picks large-craft parts. Hold L2 with a shoulder to pick a ship, Triangle to tag or R3 to center aim. The panel shows actual recovery, charges and enemy front shields. A tagged launch can use both available charges if a second target earns lock. Tag damage and heat remain proposals. See JUMPSTART and BULWARK below for cabin and shield work. Deployment takes the pilot to suit flight and returns to chase.

Paul's rule (CONFIRMED): **the cockpit is where the sophisticated combat is done, with multi-targeting and more information on the targets; the chase view is better for manoeuvring and seeing where the dragon is in its surroundings.** Each view has one job, so there's always a reason to switch.

| View | Key (keyboard / pad) | Its job, and why you switch to it | Who flies the dragon |
| --- | --- | --- | --- |
| **Chase** (behind the dragon, today's view) | `V` toggles chase and cockpit / R3 | **Manoeuvring.** Wide view of the dragon against rocks, the planet and the large craft; drift turns, rolls, threading gaps, dodging, flares. The lasers and missiles still work, with today's single lock and no extra target information, so it's the view for flying, not for picking targets apart | You |
| **Cockpit** (first person from the pilot seat, new) | `V` / R3 | **Sophisticated combat.** Multi-targeting: tag up to three targets (`[` and `]` or the mouse wheel move the pick, as SPANNER's part picking does, and `Y` tags it; pad: hold L2 and press L1/R1 to move, Triangle to tag) for a missile ripple or the breath's three beams. Target cards on the glass: each tag shows its role, health, shield arc and whether it's locked on you. Subsystem picking on a large craft (SPANNER's `[` and `]`) lives here. The lead pip, laser heat and missile ripple are cockpit-only. Instruments are in the glass and on the panel, not floating: hull, shields by arc, power, heat, missile warning. Lyla's scan results show here | You |
| **Inside** (the cabin, DR-02) | `G` / hold View | Repair puzzles, the power panel, Maria's shield station, Lyla's scan seat, the hyperspace drive | Evenfall, on autopilot (below) |
| **Flyer** (a family member outside, DF-13) | `B` / Square (exists) | Iron Man flight, dodges, countermeasures, sabotage, repulsor shots, against the swarm clock | Evenfall, on autopilot |

**Switching (PROPOSED numbers):**
- Chase to cockpit and back: one spring move of the camera, 0.35 s, no cut, no roll added. The cockpit keeps the horizon level unless you roll ([VR readiness](../engineering/VR_READINESS.md): no forced camera roll, comfort first).
- To inside: the pilot seat swivels and the camera rises into the cabin, 0.6 s. Out again: `G` or a station's exit, 0.5 s back to the view you left.
- Flyer: the existing boarding camera (DF-15) out of the hatch, which moves to the cabin floor with DR-03.
- Every switch is locked for 0.25 s after the last, so mashing can't stutter the camera. Smoothness meter M2 applies to every switch (peak at 240 Hz under 1.25× the 60 Hz peak).

**Autopilot while you're inside or outside (answers DF-17's open question with a proposal):** Evenfall holds course with a gentle weave (±12° every 3 s), keeps 60% throttle, doesn't shoot, and takes hits 1.25× as hard on Normal (he's not dodging like you would). The cabin tilts and sparks when he's hit, so you feel it. Paul makes the final call on DF-17 after playing it.

## 3. Inside the dragon: stations and little puzzles

**December 29 · [JUMPSTART](../reports/2026-12-29-jumpstart/README.md)** implements the cabin, three repairs, routing and a mid-fight fold. Press G or F4 from chase or cockpit. G still types a requested G. L3 leaves View available for quick repair. Use 1–5, bumpers or the screens. The short jump returns you to your prior flight view. Its original hull bracing was superseded by shield recharge in BULWARK. The treatment below retains the original proposals, including difficulty variants, dynamic tasks and story travel.

The cabin (DR-02: 8 × 3.6 m floor, five seats, the Core, the panel, the galley) gets five working stations. You walk (or jump with 1 to 5 keys) to a station; each puzzle is pictures, colours and sound, never reading (learning rules), and never fails: a puzzle can only be slower.

| Station | Job | The puzzle (PROPOSED) | Normal time | Reward |
| --- | --- | --- | --- | --- |
| Hull bay | Fix the **Hull** | **Plates:** 3 to 6 glowing breach holes on a hull diagram; drag (or pad-select) plate tiles of matching shape over them. Wrong shapes slide back | 8 to 12 s | Hull +35; patch shows on the outside (existing `damageVfx` patches) |
| Engine room | Fix **Propulsion** | **Flow:** a 4 × 4 grid of pipe pieces; rotate tiles until blue light runs from the Core to the engines. Hard adds a second engine and a leaking tile | 8 to 14 s | Propulsion +40; boost refilled |
| Weapons rack | Fix **Weapons** | **Tune:** three dials each hum a note; turn each until it matches the Core's pulse (colour ring closes, the note settles). Easy has one dial | 6 to 10 s | Weapons +40; laser heat cleared |
| Power panel | Route power (borrowed from Squadrons) | **Three bars:** Engines, Weapons, Shields share 6 pips; tap a bar to pull two pips from the others. Max one bar = that system boosted (engines +25% speed, weapons +40% fire rate cap, shields +50% regen) and the others dim | 1 s | Lasting until changed |
| Hyperspace drive | Jump (below) | **Rings:** three nested rings with a glyph each; rotate each to line its glyph with the Core's beam. Each ring takes about 2 s; a hit during alignment knocks one ring back | 6 to 8 s | Jump |

**Dynamic tasks** pull you inside: a breach (hull under 40) sparks the hull bay and the Core says where; a jammed launcher stops missiles until the weapons rack is tuned; an overheated Core dims the power panel until rerouted. Each first appearance is taught by one Evenfall line (DR-08), cold at first: *"Breach. Aft. Below."*, later warmer.

Today's Tab repair (hold Tab, pick 1 to 3, a timed repair with the optional digits code) stays as the **quick repair** from the pilot seat: slower (the old timer) and smaller (+20). Going inside is the faster, bigger fix, at the cost of autopilot time.

**Hyperspace mid-fight:** a short fold, not travel. After the rings, the dragon jumps 2 to 4 km along the nose, every lock on you breaks, missiles in flight lose you, and enemies take 6 s to regroup. Cooldown 60 s; one charge per wave on Hard. The same drive, with the same rings, makes the long jumps between worlds in the story (no fight).

## 4. Maria's shield

**December 29 · [BULWARK](../reports/2026-12-29-bulwark/README.md)** adds first-person walking with WASD, arrows or right drag to look and E to work nearby. Press 0 to stand up again. The five station shortcuts still work. Station 6 is beside the Core. Use Space to augment, trace five lit points with the mouse or their digits to mend, and route power at station 4 for 50% faster recharge. Comma and period favor front and rear in flight. Repeat to balance. Pad focus uses LT with left or right to keep throttle and deployment available. In the lab Maria operates the station by default. Sidekick mode uses H or LT with down for Augment and automatically mends broken arcs. Balance, full campaign party selection and human playtesting remain open.

**December 29 · [VELVET](../reports/2026-12-29-velvet/README.md)** adds shared skin detail and directional hair highlights. The same five Tripo heads use station lights on the flight deck and room lighting in the UNISON build of The Hum. The material controls and the mesh reader are shared. Characters still use text-based features pending the labeled reference set.

**December 29 · [ROSTER](../reports/2026-12-29-roster/README.md)** puts the five Tripo characters at work in the walkable cabin. Paul pilots, Maria works the shield, Lyla scans, Luna monitors propulsion and Luke tracks targets. These are local lab roles. Their motions follow their controls without solving a puzzle, firing a weapon or changing the mission party. Walk up to the shield to see Maria at work. Using it takes her first-person view. The models use written descriptions. Matching the family's faces still needs labeled references and a separate review.

Maria's block covers the party on foot (PB-01 to PB-03); aboard, her suit powers the dragon's shield.

- **The shield:** a bubble around the dragon with four arcs (front, back, left, right), 100 points each, regenerating 8 a second after 3 s without a hit. Hits take shields first, then hull. Squadrons' idea of pushing shields to one side is kept: from the chase or cockpit view, `,` and `.` (D-pad left/right) **focus** front or back: the focused arc gets 150, the opposite 50.
- **Maria augments from inside:** at her station (beside the Core), she presses her gauntlets into the emitter. **Augment** lasts 6 s: every arc doubles, regeneration starts at once, and a quarter of incoming bolts reflect back at their shooter. It drains her suit charge (one full charge per return to the dragon, SU-04), cooldown 30 s. **Mend** an arc that has fallen to zero: trace the hexagon pattern that lights on the dome (five points, never wrong, only slower), about 3 s.
- **Reaches the flyer:** while augmented, the dome stretches to cover a family member within 40 m of the hatch, so a flyer coming home under fire is covered for the last stretch.
- **Who works it:** if Maria is the controlled leader, the player does. If she's the sidekick, she mends arcs on her own, and the **sidekick button** calls Augment. If she isn't in the party of three, the shield regenerates but nobody can augment or mend: a reason to bring her.

## 5. The chase and cockpit fight (going well; small additions)

**Why each view earns its time (PROPOSED numbers):** the cockpit's tagged targets take 15% more damage from the dragon (you're aiming at the part that matters), and a missile ripple at three tags needs the cockpit. The chase view's wider field of view (+20°) and the dragon in frame make rock and debris near-misses readable, and a drift turn or a roll near a rock earns evasion only there, where you can see the margin.

Borrowed from Squadrons (PROPOSED):
- **Lead pip:** a small diamond ahead of the locked target where a shot will meet it. Bolts now travel, so leading matters at range.
- **Laser heat:** each shot adds 6% heat, cooling 30% a second after 0.5 s without firing; at 100% the wings lock for 1.5 s with a hiss. Seven shots a second overheats in about 3 s; four a second never does. Max weapons power raises the cap.
- **Drift turn:** hold boost, then break: the dragon slides with its nose free for up to 1.2 s, keeping speed, then snaps back to straight flight. Built on today's break (B) and boost (Shift).
- **Countermeasures for the dragon:** `X` (Circle) drops three flare pods that pull any missile within 400 m off you within 0.5 s. Three charges, one back every 20 s.
- **Missile warning:** a rising three-step tone as a lock builds, and a hard tone when one is in flight, with an arrow on the screen's edge. Sound does the work; nothing to read.
- **Big ships' parts:** already built as SPANNER (DF-18 to DF-23), much like Squadrons' capital ship subsystems.

## 6. The flyer: Iron Man, against the clock

Today the flyer (boarding, DF-13 to DF-23) docks and sabotages; nothing shoots at them (DF-18: "turrets hold fire while a family member is outside"). Paul's new words replace that rule: after the clock, they're shot at. **Nobody is hurt and nothing is lost:** being overwhelmed sends the suit home, it never injures anyone (family safeguards hold).

**Flight (PROPOSED):** full 3D like a jetpack: steer with the stick or arrows, `R`/`F` up and down, boost (Shift) to 90 m/s, hover when you let go. The camera trails 4 m behind and 1 m above the suit and swings wide to keep incoming fire in view. **Repulsor shot** (left mouse / R2): one press, one palm blast, 10 damage at up to 120 m; enough to finish a racer's thrusters, not to fight a wave.

**Acrobatic dodge:** double-tap a direction (or flick the right stick) for a barrel-roll dash, 12 m in 0.25 s. Two charges, one back every 2 s. Dodging inside 0.35 s of a bolt or missile reaching you is a **perfect dodge**: 0.3 s of slow motion (as the dragon's PerfectRoll), a charge back, and the shot passes through.

**Countermeasures:** `X` (Circle) pops a flare ring (breaks missile locks on you, 2 charges); `Z` (L1) drops a **decoy** (a hologram of the suit that draws fire for 3 s, 1 charge). Refilled aboard.

**The swarm clock:** a ring on the suit's helmet display empties while you're out.
- **Length:** `T = max(6, 20 − 2.5 × N)` seconds on Normal, where N is the number of enemies within 300 m that have seen you. One enemy gives 17.5 s; four give 10 s; six or more give 6 s. The clock is set when you leave the hatch and shortens live if more enemies notice you; it never lengthens while you're out. Lyla's scan from inside shows N before you go.
- **Before it runs out:** enemies keep fighting the dragon; a racer or grappler that sees you may take a single shot at you (every 4 s).
- **When it runs out:** every enemy within 300 m **group-targets** the flyer: fighters fire every 1.2 s (they fire every 4.4 s at the dragon today), gunships add a missile every 5 s, grapplers try to latch. Competent, so their shots lead you; only dodges and decoys save you.
- **Suit charge:** 100; a bolt takes 12, a missile 30. At zero the suit is **overwhelmed**: Evenfall yanks them home on the tether (2.5 s, the camera follows, as recall today); the work they did stays on the plate (DF-13 rule kept); they can't go out again for 25 s. The dragon is unhurt by this, but it's lost the time.
- **Why be quick:** a sabotage that finishes inside the clock earns +1 salvage and refills one dodge charge; coming home on your own (B) before the clock ends refills countermeasures.

**Piggyback (SD-186, PROPOSED):** from the Gravel Run on, Paul can go out with Luna on his back. He flies; she sabotages, and on a part Lyla marks as critical her work takes the whole part out. Dodges cost one charge more with two aboard; the swarm clock is the same ([decision](../decisions/2026-12-29-luna-rides-daddys-back.md)).

**Each member's own flyer flavour** (from the SPANNER table, PROPOSED): Luna's goo can be thrown to glue a fighter's guns for 4 s; Luke's tether can yank a racer into a rock; Paul's armour takes bolts at 8 instead of 12; Maria's dome is a 2 s personal block (one per trip); Lyla's scan from outside resets the clock's N count for 3 s by ghosting her.

## 7. Playstyles and balance

Three ways to clear a wave, each built to take about the same time (±20%) on Normal:

| Style | Leans on | Best against |
| --- | --- | --- |
| **Ace** (chase or cockpit) | Lead pip, tapping, drift turns, rolls, flares | Fighters and racers in the open |
| **Engineer** (inside) | Power routing, fast repairs, Maria's augment, hyperspace to reset a bad fight | Long fights, missile-heavy waves, gunships |
| **Infiltrator** (flyer) | Sabotage, tether pull, quick trips inside the clock | Large craft weak spots (required), racers |

Large craft still require a flyer (Paul's SD-182). Otherwise no wave requires one style. A wave's mix nudges: a missile wave sparks hull breaches (inside), a racer pack is slow to shoot down (flyer is faster), an armoured gunship wave rewards max-weapons power.

**Difficulty** (Options; can change any time; never records mastery):

| Setting | Enemy fire every | Enemy aim | Swarm clock (N = 4) | Autopilot damage taken | Puzzle size | Help |
| --- | --- | --- | --- | --- | --- | --- |
| Gentle | 6.0 s | Wide spread, no lead | 18 s, never group-targets | 0.75× | Smallest (3 holes, 3 × 3 grid, 1 dial) | Auto-solve after 8 idle s |
| Normal | 4.4 s (today) | Leads half the time | 10 s | 1.25× | Middle (4 holes, 4 × 4, 2 dials) | Hint after 6 idle s |
| Hard | 3.4 s | Leads always | 7 s | 1.5× | Large (6 holes, 4 × 4 with leak, 3 dials) | Hint after 12 idle s |
| Ace | 2.8 s | Leads and predicts dodges | 6 s | 1.75× | As Hard, one hit knocks a ring back | None |

The comeback (SONG) and "nothing can be lost" stay at every level: the dragon can be disabled and restarted, never ends a family's run.

## 8. Visual quality: what's on screen today, and the upgrade for each

[SALVO comparisons](../reports/2026-12-28-orbit-depth/README.md) show the new chase sky, Earth, four Tripo enemy hulls and rock detail. Use `-orbitLegacy` to compare the earlier view. Close coastlines, the racer at 200 m and real star positions still need work. CANOPY adds the pilot seat. The station view remains planned.

The table records the baseline from the code and imported files on December 28 (evening). Each line is an upgrade with a source. Licences are fine; the repo is public (Paul, December 27 and 28).

| On screen today | What's wrong with it | Upgrade (PROPOSED) | Source |
| --- | --- | --- | --- |
| Enemy ships: Seele's `drone.glb` (one shape for all four roles), scaled 3×, named "LAB PLACEHOLDER"; the BEACON gold fighter is built but off (DF-08) | Every role looks the same; nothing reads as Morrow's | **Five Tripo craft started tonight** in Paul's account: gold fighter (e01), needle racer (e02), clawed grappler (e03), shielded gunship (e04), and the large craft (e05) with a belly weak spot, all HD v3.5, PBR 2K, de-lit. Off until judged ([made.json](../../tools/tripo/made.json)) | Tripo |
| Enemy plasma and every missile: Unity capsule primitives with a flat material | Reads as grey pills | Hostile bolts as short amber streaks like ours (same `LaserBolt` streak, different colour); missiles as a small Tripo body with a smoke trail (particle ribbon) and an engine flare | Tripo + own VFX |
| Laser hits: 3 particles (`damageVfx.Burst(…,3)`) | A puff, not a hit | Hit spark flipbook, a decal-free scorch glow on the hull for 2 s, and a bright metal ping | Unity VFX Graph samples (free), recorded sound (Sonniss) |
| Kills: 36 particles, or the kill sequence | Better, but no debris that keeps flying | Tripo enemy split into 4 to 6 parts (Tripo segment) that tumble with spin and burn out, plus a shock ring | Tripo segment_model |
| Earth: `planet.jpg` 1024 × 512 | About 2.8 pixels a degree: a blurry, dark ball (DF-12) | NASA **Blue Marble Next Generation** day colour (21,600 × 10,800, cropped to the part on screen), **Black Marble** night lights on the dark side, a separate moving **cloud** layer, a water-shine mask and an atmosphere rim shader. The written Earth light (off) uses its colour | NASA Visible Earth (public domain) |
| Sky: `nebula-sky.jpg` 2048 × 1024 over the whole sky | 5.7 pixels a degree, soft purple, no stars that hold up | **NASA SVS Deep Star Maps 2020** (8K or 16K cube, real star positions and Milky Way), the nebula kept as a faint layer | NASA Scientific Visualization Studio (public domain) |
| Off-Earth planets (later worlds) | None in the Dogfight yet | Per-world planet built the same way from **Solar System Scope** maps or generated in Substance-like noise, chosen when each world is built | solarsystemscope.com (CC BY 4.0) |
| Asteroids: generated rocks with one material | Fine at distance, plain up close | Megascans rock scans with a triplanar blend, three sizes | Fab / Megascans |
| The cockpit view | [CANOPY](../reports/2026-12-29-canopy/README.md) | A 3D canopy, pilot gloves, two Tripo switchboxes and a panel with the selected ship and three target tracks | Original cockpit meshes, a Tripo rail and the distant enemy meshes |

**Bar for "not lazy" (PROPOSED, checked by the screenshot judge and a blind vote):** no Unity primitive visible in any frame of the 64 s flight film; every enemy role has its own silhouette at 200 m; the Earth shows at least 15 pixels a degree from the chase view; stars stay points (no smear) at 60 fps.

## 8b. Fixed with this plan

- **The left burner (Paul, December 28):** the dragon's rest rig is an exact mirror, but its Flight, Glide and Boost clips pose the two wings differently, and the burners hang from the wingtips: the right one sat about 0.6 m (model scale; about 2.2 m in the game) off the mirror of the left. `WingMirror` gives the left wing chain the right one's pose, mirrored, after every clip pose (22 bone pairs). `-wingMirror left` takes the left as the master instead and `-wingMirror off` shows the clips as authored. Checks: [tools/dragon_wing_symmetry](../../tools/dragon_wing_symmetry/README.md) (0.00 mm after the fix in all three clips), `WingMirrorMathTests`, and the Dogfight snapshot's `burnerMirrorGap`.
- **Rumble (Paul: "Add rumble"):** `RumbleState` plus `DogfightRumble`, through the Input System's `SetMotorSpeeds` on the pad in use. A light tick per laser shot, a heavier thump for a hit taken (scaled by damage), a hard jolt on a rock collision, a pulse for missiles away, rolls, a perfect roll, nearby explosions and kills (fading with distance), the flyer leaving and coming home, a long jolt when the dragon is disabled; a steady hum while boosting or breathing; a double tap every 0.6 s while a missile is locked on. Pause menu row **CONTROLLER RUMBLE: FULL / HALF / OFF** (also `-rumble off|half|full`). The motors stop on pause, focus loss, when the keyboard is in use, when the pad changes and when the scene unloads. No adaptive triggers or light bar.

## 9. Order of work

1. **Now, outside Unity (done or running):** rapid laser (§1), this plan, five Tripo craft generating.
2. **Next, outside Unity:** rules for the shield arcs and Maria's augment, the swarm clock and suit charge, the flyer dodge and countermeasures, the three repair puzzles, the power panel and the hyperspace rings, each a state class with tests (`dogfight-statetest`), switched off. Then the view switcher as a camera state with the M2 meter.
3. **Lenovo, batched (Paul asked for fewer builds):** [prompt 26](astra/26-rapid-laser-and-enemy-craft.md) carries the laser and the Tripo craft for judging. CANOPY implements the cockpit. Cabin stations and the remaining flyer rules wait for a later pass.

## What Paul may want to choose (short options)

- **Who flies when you're inside or outside (DF-17):** autopilot as above / the dragon stops and hovers / a sidekick flies.
- **Laser heat:** on (Squadrons-style overheat) / off (only the 0.14 s recovery).
- **The flyer being shot at:** as above, after the clock / only on Hard and Ace.
