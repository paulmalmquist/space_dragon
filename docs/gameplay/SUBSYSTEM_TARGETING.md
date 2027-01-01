# Subsystem targeting and sabotage (SD-182)

**Status:** PROPOSED tuning, [verified in the Windows lab](../reports/2026-12-28-spanner/README.md) and switched off · December 28, 2026 · [decision](../decisions/2026-12-28-subsystem-targeting-and-sabotage.md) · master list [G5](../plans/MASTER_LIST.md#g5--dogfight) DF-18 to DF-23 · Lenovo [prompt 25](../plans/astra/25-subsystem-targeting.md), code word **SPANNER**

## Paul's words (CONFIRMED)

> "To justify the mechanic of getting out of the dragon to fly as a person, certain boss fights in the air require a weak spot sabotage that the dragons artillery can't handle. You sabotage it and then target it. Work on the more specific targeting system on a larger craft like starfield" (December 28, 20:22)

> "Need tight animation on the family member flying onto the craft and sabotaging … Luna is good for these but all family members have their own ways" (December 28, 20:27)

> "This can also be used on particularly agile smaller crafts and you can lock on and sort of pull towards them as a flyer, then board and destroy in one sabotage" (December 28, 20:35)

Confirmed by these words: some air boss fights need a weak spot the dragon's weapons can't break; a family member leaves the dragon and sabotages it; then the dragon targets it; targeting picks out parts of a large craft; the flight onto the craft and the sabotage are tightly animated; Luna is especially good at it; every member sabotages their own way; agile small craft get a lock-on pull for the flyer and die to one sabotage.

Paul also [confirmed close third-person control](../decisions/2026-12-28-suit-flight.md) as the person leaves the hatch.

Everything else below (the parts, numbers, each member's way except Luna's goo, the beats, the keys, the names) is PROPOSED. The game names nothing after Starfield; it borrows only the general idea of picking off a ship's parts.

## The loop

1. **Scan.** When a large craft comes within 450 m, Lyla scans it (0.6 s) and every part is marked, including the armoured weak spot under its belly, which can't be picked before. Without Lyla aboard, the dragon's own sensors take 6 s, recorded as help (V4: never stuck).
2. **Pick.** The aim picks the visible part nearest it within 12°, and only moves to another part that is nearer by 1.5°, so it never flickers. `[` and `]` (or the mouse wheel) cycle bow to stern; a manual pick holds against the aim for 2.5 s. The reticle slides between parts on two critically damped springs in the craft's own frame, arriving in about 0.8 s, the same at any frame rate.
3. **Lock.** Holding the aim within 4° of the picked part for 0.35 s locks it; the dragon's lasers then go straight to it and its plasma is led ahead of it.
4. **Wear it down.** Shield emitters soften hits on the turrets and engine to a quarter until both fall. Turrets fire at the dragon every 2.2 s and **hold fire while a family member is outside** (nobody is hurt; DF-17). Losing the engine slows the craft smoothly to 45%, which makes boarding easier.
5. **The weak spot.** The dragon's weapons glance off it (a spark, no damage), however long you shoot.
6. **Sabotage.** With the weak spot picked, B sends a family member out of the hatch. They fly to it, land just outside its surface, and work it open their own way. Work is the same hold as boarding a fighter (Space or R2); the suit helps after 5 idle seconds, recorded as help. Recall (B again) brings them home any time, and their work stays on the plate.
7. **Target it.** The plate swings open for 12 s. The locked dragon finishes the gold heart (V9: weapons only strike the gold). Damage done in a window is kept when it closes; it can be sabotaged again; after two closed windows each hit counts double, recorded as help. Nothing can be lost.

### Agile small craft

A racer jinks too hard to chase. With the pull on, a member sent to a racer is **pulled on a tether** once within 70 m: the tether eases in over 0.35 s, adds up to 30 m/s of closing speed and stiffens the suit's thrusters (response 5 to 8 per second, with the leads scaled to match so a jink isn't over-led). They land, and **one sabotage takes it apart**, at their own pace. Measured outside Unity on 28 trips against a racer 35% faster than the dragon, jinking up to 90° a second: pulled, all 28 reached it (mean 4.6 s), landing at no more than 4.9 m/s; without the pull, 16 of 28 (landing up to 10.2 m/s).

## Each member's way (Luna's goo is Paul's; the rest PROPOSED)

**Where Luna's way comes from (SD-186, December 28):** in the Gravel Run she rides out on Daddy's back after being told to stay put, and Paul turns her mayhem into a job: sabotage in the critical places. After that, Paul's deployments can carry her ([decision](../decisions/2026-12-29-luna-rides-daddys-back.md)).

| Member | Their way | Work time | Land beat | Stroke | Cues |
| --- | --- | --- | --- | --- | --- |
| Luna | Goo in the seams: she pumps sticky goo into the plate's edges, it swells and pops the plate up | 1.87 s (quickest) | 0.45 s | 0.4 s | goo-seam, goo-stretch |
| Luke | Lines round the plate: tether lines under its edge, then a yank | 2.04 s | 0.5 s | 0.55 s | tether-lash, line-snap |
| Paul | Armour and leverage: boots planted, gauntlets in, pry | 2.16 s | 0.55 s | 0.7 s | gauntlet-pry, metal-groan |
| Maria | A wedge of her block: a sliver of shield under the plate, grown | 2.4 s | 0.5 s | 0.6 s | shield-wedge, shield-hum |
| Lyla | Finds the latch: scans for the plate's lock and taps it open | 2.4 s | 0.5 s | 0.5 s | scan-latch, rising-ding |

Work time is `BoardingTuning.DismantleSeconds` (2.4 s) times the member's `WorkScale`. Cues are picture and sound ids for the scene to bind; nothing is written on screen.

## The beats

`SabotageBeats` reads the boarding run as five beats and eases three pose weights (fly, crouch, work) between them on two critically damped springs, so no pose changes in one frame at any rate:

| Beat | When | Target |
| --- | --- | --- |
| Launch | Out of the hatch (`Deploying`) | 0.7 s, pushed down and clear at the dragon's speed |
| Approach | Flying to the part, leaning by the member's own amount (32° to 44°) | Under 6 s from 110 m; the suit brakes early and arrives at walking pace |
| Land | Docking and the member's land beat | Touch down under 2.5 m/s relative to the part; within 0.12 m of the latch before work shows |
| Sabotage | Working, one stroke per `StrokeSeconds` | Hands on the plate the whole time: within 0.12 m while the craft turns |
| Exit | Home to the hatch | As boarding today (DF-13 to DF-16) |

**Measured outside Unity (December 28), every member against the lab craft turning 4° a second:** landed 3.48 s after leaving, at 1.64 m/s; held within 0.025 to 0.077 m while working; worked 1.45 s (Luna) to 2.42 s (Maria, Lyla); home 8.1 to 9.2 s. Luna's run at 30, 60, 144, 240 Hz and uneven frames: landing within 0.03 s, member peak 115.2 to 115.7 m/s², pose peak 49.1 to 52.2 per s² (none grows with the frame rate). Reticle peak 425.3 m/s² at 60 Hz, 430.2 at 240.

## The lab craft (placeholder)

A 64 m capsule hull with two shield emitters on its back (24 each), a turret either side (20 each), an engine at the stern (30) and the armoured gold weak spot under its belly (60). It cruises at 40 m/s in a wide circle, appears 320 m ahead and 25 m below, and returns 8 s after it falls. No final art. The final craft and which fights use it wait on Paul's story; nothing here adds a level.

## Where it lives

| Part | File |
| --- | --- |
| Rules: parts, scan, pick, lock, shots, windows, turrets | `Runtime/Dogfight/LargeCraftState.cs` |
| Each member's way and the beats | `Runtime/Dogfight/SabotageStyle.cs` |
| Per-part latch, member work pace, cling, tether pull | `Runtime/Dogfight/BoardingState.cs` (fighters unchanged with the pull off) |
| Scene, keys, shots, plate, cue | `Runtime/Dogfight/DogfightLargeCraft.cs`, hooks in `DogfightEncounter.cs`, `DogfightBoarding.cs`, HUD in `DogfightHud.cs` |
| Review pilot `-phase0Route sabotage` | `Runtime/Dogfight/DogfightSabotagePilot.cs` |
| Tests | `Tests/EditMode/Dogfight/LargeCraftStateTests.cs`, `LargeCraftSabotageTests.cs`, `AgileCraftPullTests.cs` |

**Switches:** `DogfightTuning.EnableLargeCraft` and `EnableAgilePull`, both off. `-largeCraft` turns both on in a Windows player. Who scans (`LargeCraftScanner`, Lyla) and who boards in the lab (`LargeCraftSaboteur`, Luna) are tuning fields; a campaign's sidekick replaces the saboteur.

## Flying the member

In the boarding lab, press **B** on a locked fighter or the marked weak spot. The view eases behind the member during the drop. Fly with **WASD** or the **arrow keys**, accelerate with **R** and brake with **F**. In mouse flight mode, moving the mouse after launch also steers the suit. Centre it to let go. Release flight inputs to follow the selected latch. The gold marker points to that latch even when it leaves the screen. The dragon coasts while the member is away. On a large-craft sortie it eases down to cruise if flying faster, leaving enough room to turn back and shoot. Your throttle setting returns after pickup.

A racer pulls the suit in near the target. The gold latch marker stays on during the pull, and the close follow camera eases toward the deck while keeping the suit in view. Reduced Motion keeps the normal follow aim. The final dock and the return are guided. Hold **Space** to work or press **B** to return. The guided return shows a cyan distance and direction marker for Oscar’s hatch. Near the bay, the camera shares the view between the suit and hatch. The cue clears up close so the cradle is easy to see. Controls return to the dragon once the suit boards. On a controller the corresponding controls are D-pad down, left stick, D-pad right and left for speed, and the right trigger to work. See the [prior Windows check](../reports/2026-12-28-close-flight/README.md) and [racer deck](../reports/2026-12-29-racer-deck/README.md) and [hatch projection checks](../reports/2026-12-29-hatch-view/README.md).

On the stock drone and racer, Luke folds his legs above the raised rear panel and braces both gloves on the lower deck. His arms move at the elbows as the fighter rolls. The visible pose follows the hull through the turn while the existing spring still controls the flight rules. The large craft uses its separate overhead pose. See the [deck contact measurements](../reports/2026-12-28-quicksilver/README.md#luke-on-the-racer).

## Boarding choreography

The [December 28 direction](../decisions/2026-12-28-boarding-choreography.md) applies in the suited boarding lab. The belly shutters open first. Two grips lower the member, who folds their legs to clear the frame. A second **B** during the lowering stroke reverses it. Once clear, the member flies head first. Boot thrust straightens the legs, a coast relaxes them, and braking spreads the arms for palm thrust. The view follows just above the back, scaled to the suit. The helmet turns up to look ahead. Reduced motion limits the bank and pull reaction.

On the racer the line takes up slack within 70 m. A short burst of closing speed passes through the existing thruster response and stopping limit. The pilot has to match the deck to within 5 m/s before work begins. On the deck Luke braces both hands. When assigned to the large craft he draws the plate lock down on two lines. Releasing **Space** holds the pull until work resumes or the existing help intervenes. The last stroke draws the elbows in, kicks the knees up and releases the lock. Only completed work opens the plate. Luna remains the lab's default saboteur. Use `-largeCraft -lukePlate` in a Windows development player to try Luke's plate yank without editing the scene.

On return, the suit aims below the moving hatch. Its lights turn cyan and both grips extend. The carriage takes over within 40 cm at less than 3.17 m/s relative speed, centres the suit, draws it in and closes. The dragon's chase view resumes.

### Pumping the pressure lock

Hold **Space** at the armoured panel. Luna braces with her left glove and drives three strokes into the inlet with her right. Each stroke pushes the gel farther around the seam. Releasing the control holds the piston and the existing fill until work resumes or help takes over. The lock swells, the lid ejects sideways and Luna kicks away from the exposed gold core. The dragon still has to finish it. An early recall leaves the cover on.

The carrier uses the Tripo gunship with a new Tripo pressure plate. Both sit on the existing target points. The sealed suits show a hot centre and blue exhaust at each palm and sole. Banking changes the balance between sides and braking redirects power to the palms. Luke’s blue helmet follows his suit paint. On a fast approach his wrist casts a grapnel ahead of the catch. Two wound strands track the slack, load and rewind. Only confirmed tether contact can pull him toward the racer.

## Not yet

- The member poses are procedural. The gauntlets, wedge and scan still share the pulsing seam cue.
- The member doesn't collide with the hull on the way in; a path round the hull is open.
- Missiles and breath don't hit the large craft yet.
- Controller cycling (D-pad left and right) is not bound.
