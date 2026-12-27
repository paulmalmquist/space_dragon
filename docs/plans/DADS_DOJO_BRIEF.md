# Dad's Blade: AAA movement brief and the Dojo test lab

**Retired as a separate lab, December 27 (master list D8).** The blade gets built in the chapter that uses it (SD-156). Keep this brief's feel targets and gold-only rule for that chapter.

**Updated December 21, 2026 (SD-148, SD-149):** this brief was written in the Space Dragon chat on November 26 and kept in the claude.ai Project. It's now in the repo so the coding agent can read it.
- **Intake is done.** The owner's request is recorded as **SD-149** in the [inbox](../../ideas/INBOX.md#november-26-2026--dads-blade-and-the-dojo-sd-149). The "SD-101" mentioned in §0 below went to Relay Run on another branch.
- **What changed since November:**
  - **SD-135:** Dad is Iron Man mixed with Darth Vader, not a strength specialist. His kit is flight like a rocket, repulsors, the red-lit blade and engineering. **Repulsor Grip** replaces Heavy Lift.
  - **SD-147:** every enemy off Earth is a person or animal turned to gold, and the blade and repulsors only ever strike the gold. Add **gold sparring targets** to the Sparring Ring that crack open and free whoever is inside when powered down, and test that no contact ever reaches what's inside.
  - **SD-110:** Unity and C# own production gameplay.
- **When to start:** the [story-to-build handoff](STORY_TO_BUILD_HANDOFF.md) places the Dojo in its Phase 4. Begin it only after Phase 0's owner gate and when Paul says to start.

**For:** the coding agent working in `paulmalmquist/space_dragon` on Paul's Windows machine.
**Written:** November 26, 2026, against `main@e291f09`.
**Owner request (verbatim, for the inbox):**

> Write directions for my coding agent to pursue a goal of getting dad's light saber movements down to the degree of ghost of Tsushima combined with Darth Vader . Need a test environment to iteratively test. Make AAA worthy

---

## 0. Before you write code

1. **Read `AGENTS.md` first.** This brief works inside its rules and does not override them. Then read `docs/decisions/2026-11-17-dads-armor-and-weapons.md` (SD-092), `docs/gameplay/COMBAT_SYSTEM.md`, `docs/combat/README.md` plus CB-002, CB-003 and CB-006, `docs/engineering/VR_READINESS.md` and `docs/engineering/QUALITY_GATES.md`.
2. **Do the intake.** Put the owner's words above in `ideas/INBOX.md` with the date. Allocate the next unused `SD-###` (the ledger said **SD-101** at `e291f09`; check again). This request meets SD-092's revisit trigger ("the owner asks for Dad's weapons to be playable"). Write `docs/decisions/2026-11-26-dads-blade-dojo.md`.
3. **Authority labels:**
   - **CONFIRMED:**
     - the goal: Dad's blade movement at a level that combines Ghost of Tsushima's precision and flow with a dark-lord weight and menace;
     - a dedicated test environment for iterating;
     - an AAA quality bar.
   - **PROPOSED:** everything in this brief (moves, numbers, architecture and names).
   - **OPEN:** SD-092's open questions and the new ones in §9.
4. **Where it lives:** Unity-native (SD-072, SD-088), as a **new generated lab scene, "Dad's Dojo"** (working name). Do not add it to Luke's Arena. The current milestone says nothing more goes onto the arena until a person has played it. Do not edit other channels' generators or scenes.
5. **You need the Editor.** Movement quality cannot be judged from compilation. Run on the machine with the pinned **Unity 6000.6.7f1**, and own the Editor exclusively. If no Editor is available, build only the engine-free core and its tests (§4), mark everything else NOT TESTED and stop. Report back rather than piling up unverified presentation code: the repo already carries several Unity scenes that have never been opened.

---

## 1. The feel target, translated into mechanics

The two references are **inspirations for a feeling**. They are not assets to copy. Take the design lessons and leave out every name, mark, sound, costume element and frame-for-frame motion.

### From Ghost of Tsushima: precision and flow

- **Readable duel rhythm.** Every robot attack is telegraphed. Parryable, unblockable and feint attacks each have their own cue, carried by shape, motion and sound and never by colour alone (CB-002). A perfect parry has an unmistakable flash, sound and brief slow-down.
- **Stances.** Holding a modifier and pressing a face button changes stance, even in the middle of a combo. Each stance is clearly better against one kind of robot. That gives the player a decision, not just a cosmetic change.
- **Standoffs.** Before a fight there is a face-off. The player holds a button, robots feint, and releasing on the real attack gives a one-cut power-down. Successful standoffs can chain.
- **Weight from feedback.** Hits use hit-stop, robots react in the direction they were struck, and the camera keeps both fighters framed. After the fight Dad flicks the blade clean and sheathes it.
- **Flow.** Every attack can be cancelled into a dodge or parry inside a defined window. Combos branch on timing, so a pause in the middle gives a different finisher.
- **The world responds.** Cloth, grass, leaves and dust react to how fast the blade is moving. This is presentation only and must never affect rules.

### From the dark-lord inspiration: weight and inevitability

- **He never hurries.** Dad advances at a walk and deflects incoming bolts with small, efficient blade movements. A perfect deflect sends the bolt back to the robot that fired it.
- **Committed power.** Heavy overhead cleaves, little footwork, strength over speed, one-handed blocks.
- **Control at a distance, through Dad's canon repulsors.** An open-palm **Repulsor Push** (a cone) and **Repulsor Pull** (draws one robot onto the blade). There is no choking and nothing that harms a living thing.
- **Presence.** At idle the shoulders rise and fall with a slow breath, the helmet tracks threats, the blade is held low and ignition is a statement. Cape, voice and breathing sound are OPEN (§9). Do not add them.
- **Stretch goal:** a blade throw that arcs out and returns.

### Putting them together: one fighter, two gears

| Gear | Inspired by | Verbs | Best against |
| --- | --- | --- | --- |
| **Flow** | GoT | Quick-draw cut, light chains, sidesteps, perfect parries, counters | Fast drones, the Duelist bot |
| **Dread** | Dark lord | Walking advance, deflect-return, heavy cleave, Repulsor Push/Pull | Shielded and heavy bots, turret volleys |

The best play mixes the two gears. **Presence** builds from perfect parries and deflects and is spent on signature moves. Show it **diegetically only**, as a brighter red trim pulse and a hotter blade core. Do not add a HUD meter: the combat notes forbid unapproved meters and a required stamina bar.

### Guardrails that apply everywhere

- **Originality (SD-092, SD-087):**
  - The suit, helmet, blade, sounds and names are the game's own.
  - "Lightsaber" is a trademark, so the blade's on-screen name is OPEN. Use `Blade` in code and "Dad's blade" in debug text.
  - Reference footage stays in an ignored local folder. It never goes into git, a build or a capture.
- **Family-safe defaults (PROPOSED in SD-092, kept until the owner says otherwise):**
  - The blade and repulsors only meet machines and marked objects.
  - Robots power down: sparks, a slump, eyes fading and a sad boop.
  - Nobody is hurt and there is no fail state. When Dad is hit, his armor sparks and he staggers, and that is all.
  - The precision profile is opt-in. An assist or tap-only profile must reach the same outcomes.
  - Nothing has to be read.

---

## 2. Move set

Keep the move set **deep rather than wide**. v1 must be excellent before v2 starts.

### v1 (Phases 2–3)

| Group | Moves |
| --- | --- |
| Locomotion with blade | Idle (sheathed and drawn), walk advance, run, 8-way strafe under lock-on, turn-in-place led by the blade, starts and stops that shift weight |
| Draw and sheathe | **Quick-draw cut** (iaido: draws straight into the strike, the fastest move he has), ignition flourish, post-fight **flick and sheathe** |
| Offense | Four-hit light chain plus a pause-branch finisher; charged **heavy cleave** that breaks guard |
| Defense | Guard (hold); parry and perfect parry with a counter opportunity (CB-003); **bolt deflect**, where a perfect deflect returns the bolt; sidestep and roll; response to unblockables |
| Repulsors | Push (cone); stun at range (the existing PROPOSED role) |
| Finishers | Posture-break **power-down finisher**, 2–3 variants chosen by angle |
| Hit reactions | Dad: armor sparks, directional stagger, recover. Robots: directional reactions, posture break, power-down |

### v2 (Phases 4–5)

Flow/Dread stance switching mid-combo, standoff with feints, Repulsor Pull into a cut, blade lock against the Duelist bot, the returning blade throw and environment cuts on marked cables and barriers.

---

## 3. The AAA bar, as numbers

All numbers below are **PROPOSED starting points**. They live in one tuning profile, and changes are recorded in receipts. Write timing in simulation milliseconds, with 60 Hz frames in brackets. Use simulation time, never rendered frames.

### Frame data

| Move | Startup | Active | Recovery | Cancel rules |
| --- | --- | --- | --- | --- |
| Light 1–3 | 117 ms (7f) | 50 ms (3f) | 233 ms (14f) | Dodge or parry from 2f after active; next light buffered from recovery 4f onward |
| Light 4 / pause branch | 150 ms (9f) | 67 ms (4f) | 333 ms (20f) | Dodge only |
| Heavy cleave | 367 ms (22f), including an 8f held coil | 67 ms (4f) | 467 ms (28f) | Dodge after recovery 14f |
| Quick-draw (from sheathed) | 83 ms (5f) | 50 ms (3f) | 500 ms (30f) | None; the slow re-sheathe is the price of the fast draw |
| Repulsor Push | 200 ms (12f) | 33 ms (2f) | 300 ms (18f) | Dodge after 8f |
| Sidestep | Total 300 ms (18f); evasion frames 3–12 | | | Attack from 12f |

- **Parry and deflect windows:** use CB-002 exactly. Perfect is [0, 80) ms, ordinary is [80, 180) ms, guard fallback applies from 180 ms, and a new press arms no sooner than 300 ms. No retroactive parries, and a key that is held or auto-repeating must not re-arm.
- **Counter opportunity:** 600 ms, consumed once (CB-003).
- **Input buffer:** 150 ms, one action deep.

### Hit-stop and slow-down

Declare these as **simulation events**: CB-006 forbids render-only freezes of authoritative timers.

| Event | Hit-stop | Slow-down |
| --- | --- | --- |
| Light hit | 50 ms | none |
| Heavy hit | 100 ms | none |
| Perfect parry or deflect | 130 ms | then 400 ms at 0.3× |
| Finisher | none | Its own camera and timing, always skippable |

### Motion-quality metrics

These are computed automatically from baked data and run as tests that fail when a threshold is breached.

| Metric | Target | What it catches |
| --- | --- | --- |
| Input to first pose change | ≤ 1 sim step + 1 render frame | Sluggishness |
| Peak blade-tip speed at contact | Light ≥ 12 m/s; heavy ≥ 18 m/s | Floaty swings |
| Speed contrast for heavies (peak tip speed ÷ mean startup tip speed) | ≥ 4 | Missing slow–fast–slow |
| Anticipation | The heavy's tip speed falls below 25% of peak in the last third of startup | Missing coil |
| Follow-through | Tip speed decays over ≥ 6 frames after active | Abrupt stops |
| Arc quality | The tip path during active frames is closer to an arc than to a straight chord; report a score | Robotic, linear swings |
| Foot slide | A planted foot moves < 0.05 m/s | Skating |
| Blade passing through Dad's body | 0 frames (the sheath excepted) | Clipping |
| Off-hand grip IK error | ≤ 1.0 cm on two-handed poses | A floating hand |
| Pose pops | No bone angular-velocity spike above a threshold at crossfades | Snapping between clips |
| Hitbox agreement | Baked hit volumes match the rendered blade within 3 cm | "It hit, but I missed" |
| Determinism | The same recording produces the same event-stream hash | Flaky replays |
| Performance | 6 robots, blade VFX, 2 blade lights and a wet floor at 1920×1080 in the Windows player on the named machine: median ≥ 60 fps, p95 frame time ≤ 20 ms | Cost of the visuals |

### Animation principles checklist

Write a critique of every move against these on each iteration:

- a clear line of action;
- anticipation;
- slow–fast–slow timing;
- weight moving through the hips;
- arcs for the tip and the hands;
- overlap and follow-through in the helmet, shoulders and armor plates;
- a silhouette that reads at gameplay distance;
- a held pose at the end of a strike that shows intent.

---

## 4. Architecture

Follow the repo's pattern: authoritative state is separate from animation and rendering, and presentation reads state but never writes it.

**`Assets/SpaceDragon/Blade/Core`** (asmdef `SpaceDragon.Blade.Core`) contains no `UnityEngine` reference. It holds:

- a fixed-step simulation, matching the traversal step unless you record a reason for 120 Hz;
- a data-driven move state machine. Each `MoveDef` carries phases, cancel windows, root-displacement curves, swept hit capsules over time, flags (parryable, blockable, unblockable, feint) and posture and spark effects;
- defense resolution (CB-002), counters and posture (CB-003), deflect-and-return, Presence;
- robot behaviors with an **attack-token** system, so robots take turns;
- seeded randomness;
- a semantic event stream: `AttackStarted`, `Contact`, `Parried`, `PerfectParry`, `Deflected`, `Returned`, `PostureBroken`, `PoweredDown`, `HitStop`, `SlowMo`.

Test it outside the Editor with `dotnet test`, like `unity:dogfight:statetest`. Add the scripts `unity:blade:coretest` and `unity:blade:compile`.

**Gameplay is baked from the animation.** An Editor tool samples each clip's blade sockets and root at sim rate and writes the hit capsules and root displacement into the `MoveDef`. The rules then move Dad deterministically, and gameplay always matches what is on screen. A test asserts the agreement (§3). Trails are cosmetic and never act as hitboxes (CB-006).

**`Assets/SpaceDragon/Blade/Runtime`** is presentation:

- **Animation graph:**
  - Mecanim **Humanoid** plus a Playables graph;
  - base locomotion blend tree;
  - full-body action layer crossfaded by move phase.
- **Procedural layers** (add the `com.unity.animation.rigging` package):
  - two-bone IK for the off-hand grip;
  - foot IK planting;
  - helmet look-at to the target;
  - distributed spine twist led by the blade;
  - spring-driven secondary motion on armor plates.
- **Input:**
  - an Input System action map `Blade` with semantic actions (VR R4): Move, Look, Light, Heavy, Guard, Dodge, Repulsor, StanceModifier, LockOn, Sheathe;
  - keyboard comes first, Xbox and PlayStation opportunistically;
  - gameplay never polls devices.
- **Camera (Cinemachine 6.6, already pinned):**
  - an exploration camera;
  - a lock-on duel camera with a group target;
  - a standoff camera;
  - finisher shots;
  - gameplay moves only the rig root (R1, R2), and every view-motion effect gets a row in the VR comfort register (R6);
  - a reduced-motion setting disables shake and lens pulses without changing any timing.
- **One event bus feeds VFX, audio and haptics** (CB-006).

**Blade look.** Use a URP Shader Graph so it stays stereo-safe (R8):

- a white-hot HDR core with a red falloff and tuned bloom;
- a **mesh-ribbon trail** built from tip and base samples interpolated 4–8 times between frames, so arcs are never polygonal at 60 fps;
- 2–3 budgeted point lights that ride the blade and light the armor and the wet floor;
- clash sparks along the contact normal;
- scorch decals only on marked objects;
- separate ignition and retraction sequences.

**Blade sound:**

- an **original** layered hum: a low drone plus a modulated crackle;
- a continuous swing sound whose pitch and volume follow the blade's angular velocity, not one-shot whooshes;
- clash, deflect ping, ignition and retraction sounds;
- follow **SD-100** ("as we get powers morph them into synth"), so the blade's voice leans synth, matching the Classical Synthwave score, and never imitates any film sound;
- use the licensed Sonniss library already in the repo for foley.

**Tuning:**

- every number lives in tuning profiles (JSON or ScriptableObject), not in code;
- profiles **hot-reload in Play Mode**;
- each profile has a fingerprint that is shown in the debug HUD and recorded in receipts.

### Dad's animation proxy

- Use a **generic adult humanoid**: for example, an MIT-licensed Microsoft Rocketbox adult from the same upstream and intake tooling as the playground kid, with its own `PROVENANCE.json`.
- Import it as a Unity Humanoid. It is about 1.85 m tall, has placeholder black armor shells with red glowing trim parented to its bones, and wears a faceless helmet. **It is never a likeness.**
- **Blade:** a katana hilt (guard and wrapped grip) with a red light blade of about 0.95 m.
- **Sockets:** `socket_blade_grip_r`, `socket_blade_base`, `socket_blade_tip`, `socket_offhand_grip`, `socket_sheath`.
- Everything targets the Humanoid avatar, so the real suit, made later through the Blender handoff, swaps in without redoing the animation.

### Where the motion comes from

**Track A starts now and needs no approval: blade-first, pose-to-pose authoring.**

1. Author each move the way a sword animator thinks. Keyframe the **blade** (hilt position and blade direction) and the large masses: pelvis height and yaw, chest twist, head aim and foot placements.
2. Solve the arms with two-hand IK on the hilt and spread the spine twist across the spine.
3. Give every key its own easing, with overshoot and settle.
4. Bake the result to Humanoid clips with `Space Dragon > Dad's Dojo > Bake moves`.

Authoring the blade path directly is what produces good arcs. Review each move first in **stepped mode** (poses only, as animators block), then splined. Use the existing Rocketbox clips as the base for walking and running.

**Track B needs an owner decision (§9): higher-fidelity motion.**

- Paul performs the moves with a broom handle on video, converted by a video mocap service;
- a purchased sword mocap pack; or
- Mixamo.

Each of these crosses a repo boundary (a new external service, a purchase or family media). The pipeline does not depend on the source: retarget through Humanoid and keep Track A's baking, procedural layers and metrics.

---

## 5. The test environment: Dad's Dojo

### The scene

- **Generated, never handwritten YAML.** Menu: `Space Dragon > Dad's Dojo > Generate scene`.
- **Scripts:** `npm run unity:dojo:setup | test | play | windows`, through a `run-dojo.ps1` modelled on `run-playground.ps1`. It writes only to `Assets/SpaceDragon/Dojo/Generated`.
- **Setting:** a fictional night courtyard. Wet stone reflects the red blade, lanterns light the scene, and banners, grass and leaves react to swings. Marked cables and barriers stand ready for cuts.

### Five stations

Switch between them with hotkeys and a debug menu.

1. **Move Theater.** Dad alone, for looking at motion.
   - Play any move by name and loop it.
   - Speed from 0.05× to 1×, single sim-step frame advance, stepped or splined playback, and a mirror view.
   - **Camera presets:** gameplay, side profile, front, top-down and orbit.
   - **Overlays:**
     - onion-skin ghosts of the last N poses;
     - blade-tip and hand trajectory lines, colored by phase;
     - foot-contact and root markers;
     - a grid floor that makes skating obvious.
2. **Sparring Ring.** Scripted robots driven by a **pattern sequencer**, using pattern files such as `slash@0.0, feint@1.2, unblockable@2.0`, so every defense window can be reproduced.
   - **Training Drone:** parryable bolts at an adjustable cadence and in volleys.
   - **Bulwark Bot:** shielded; needs a heavy or a guard break; its telegraphed slam is unblockable.
   - **Duelist Bot:** a blade-armed robot with light, heavy, feint and unblockable strings, used for parries, counters and later the blade lock.
   - **Swarm:** 3–6 mixed robots under attack tokens.
   - A **boundary-sweep mode** steps input-to-contact offsets across every timing boundary (CB-002's smallest experiment).
3. **Standoff Line.** Face-offs with feints, hold and release, and chain counting.
4. **Hallway Advance.** The dark-lord test: a corridor with 6–10 turrets.
   - Dad walks at a fixed pace and deflects as he goes.
   - **Measured:** deflect rate, return hits and the auto-aim cone.
5. **Gauntlet.** A mixed encounter for flow.
   - **Measured:** idle gaps, cancels used, how often hit-stop occurs and switches between gears.

### Developer HUD

This is a developer overlay toggled with the F-keys, never game UI. It shows:

- the move, phase and frame counter;
- the input buffer, with timestamps;
- the parry press ID, contact age and facing dot (the CB-002 overlay);
- posture, counter and Presence timers;
- swept hit volumes, drawn each step;
- a live event log;
- frame time;
- the profile fingerprint.

### Iteration tools: the heart of the lab

- **Live tuning.** Edit a profile and press `Ctrl+R`: the move restarts from the same seed with the new numbers.
- **Record and replay:**
  - Input recordings are stamped with sim steps.
  - A recording can be scrubbed.
  - **A/B mode** runs one recording under two profiles side by side or as a ghost.
  - **Golden recordings** have event streams that must match on every build, as with the existing recorded-run checkpoints.
- **Capture for review: your eyes.**
  - **What it renders:** the `Bake & capture` batch tool renders every move from 3 fixed cameras at sim rate.
  - **What it writes:**
    - a numbered **PNG contact sheet** with a phase-colored bar;
    - a short MP4 or GIF;
    - a **blade-tip speed graph** PNG;
    - `metrics.json`.
  - **Where it goes:** `artifacts/dojo/<build-id>/<move>/`.
  - **Every iteration:**
    1. Open the sheets and look at them.
    2. Write a critique against the §3 checklist.
    3. Change one thing.
    4. Capture again.
    5. Keep the before and after sheets side by side in the receipt.
- **Automated feel tests.** The §3 metrics run as EditMode and PlayMode tests against the baked data. Connect the applicable combat cases (CB-002-T01…T06, CB-003, CB-006) to real simulation code, execute them and record the results. Never weaken a threshold without recording a decision.
- **Owner feel session.** A 10-minute script in `docs/combat/DOJO_FEEL_SESSION.md` with concrete prompts, for example: "Parry ten drone bolts. Was the perfect cue unmistakable? 1–5." Record the run, save the answers in the receipt, and keep human ratings separate from test results.

---

## 6. Phases and exit gates

Commit each stage behind a **default-on switch**, as SD-090 did, so you can A/B it with the switch off. Write one verification receipt per phase.

| Phase | Build | Exit evidence |
| --- | --- | --- |
| **0. Ground truth** | Intake and decision record. On the pinned Editor, run the existing Playground and Arena setup, test and play (this clears milestone criterion 1, and the Dojo reuses that pipeline). | Receipt with Editor version, test counts and observations. With no Editor, stop after the core and say so. |
| **1. Skeleton** | Dojo scene, Dad proxy with armor shells, sockets and blade; locomotion; lock-on camera; developer HUD; record and replay; capture tool; metrics harness | Contact sheets produced, determinism test green, Windows player fps measured on named hardware |
| **2. Core verbs** (Track A) | Draw, sheathe, light chain, heavy, guard, parry and perfect parry with counter, dodge, hit-stop; Drone and Duelist bots; blade VFX and audio v1 | Every §3 metric green for these moves; CB cases executed; critique log; **owner feel session 1** |
| **3. Dread** | Walking deflect, deflect-return, Repulsor Push, power-down finishers, Hallway Advance | Hallway metrics; **owner session 2** |
| **4. Flow** | Two gears with mid-combo switching, standoffs with feints, flick-and-sheathe ritual, wind response, finisher cameras | **Owner session 3**, rating each axis in §8 |
| **5. AAA polish** | Upgraded motion source if approved, secondary motion, audio mix, camera polish, performance, assist and reduced-motion profiles | §8 scorecard met. Then **propose** the SD-092 first slice, Dad as the controlled hero in the arena's ring, once the arena has been played. |

---

## 7. Rules of engagement

- Use the exact status words: IMPLEMENTED, VERIFIED, REVIEWED, APPROVED FOR RELEASE. Compiling proves compilation, nothing more.
- Run one Editor at a time. Preserve user changes. Re-read the remote head before committing. Do not use blanket staging.
- Do not make purchases, use new external services, upload family media, add likeness assets, or add a cape, voice or breathing sound without the owner's say-so.
- Never add a fail state. The assist profile must reach every outcome that precision play reaches.
- Keep reports to the owner short: what changed, what actually passed, the contact sheet worth seeing, and the next decision.

---

## 8. Definition of done: the AAA scorecard

Done means **every metric in §3 is green**, and the owner rates each axis **≥ 8/10 in two separate sessions**:

| Axis | Owner question |
| --- | --- |
| Precision and flow | "Does it feel like a samurai duel?" |
| Weight and menace | "Does Dad feel unstoppable?" |
| Responsiveness | "Did it always do what I pressed?" |
| Readability | "Could I tell what was coming, and what I could parry?" |
| Spectacle | "Does it look expensive?" |
| Kid-playable | "Could the kids play it on assist and have fun?" |

---

## 9. Questions for the owner

Proceed on the default and flag it until the owner answers.

| # | Question | Default |
| --- | --- | --- |
| 1 | One sword or two (SD-092 Q1)? | One katana-shaped red light blade |
| 2 | Machines and marked objects only (SD-092 Q2)? | Yes |
| 3 | Can finishers cut robots apart (sparks, halves), or do they only power down? | Power down only |
| 4 | Upgrade the motion source? Options: film Paul doing the moves; buy a mocap pack; Mixamo; or keep agent keyframing. | Keep agent keyframing (Track A) |
| 5 | Cape, mechanical breathing, voice? | None |
| 6 | The blade's name on screen? Could the kids choose it? | Working name in debug text only |
