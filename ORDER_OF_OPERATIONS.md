# Space Dragon · Order of operations

**Working plan · Updated December 19, 2026** · [Current milestone](docs/plans/CURRENT_MILESTONE.md) · [What works today](docs/project/STATUS.md) · [Idea inbox](ideas/INBOX.md)

**The next milestone is a child coming back tomorrow.** They press Continue, see yesterday’s part on the unfinished dragon, hear a little more of the SOS and know where to go next.

## Start here

| Work | Next move | What to bring back |
| --- | --- | --- |
| Unity player · team | [Record the trip](docs/reports/2026-12-19-native-immersion.md) from the front hall to the pickup and back to Jog Road. | Four Windows player videos with a matching build ID. Compare the [minivan interior](docs/reports/2026-12-19-native-immersion.md#inside-the-minivan) with both private photos during boarding and reboarding. |
| Story · Paul | Describe the family’s first ordinary evening on Viera. Pick a sound, line or ritual we can plant in the living room on Earth. | A paragraph or voice memo is enough to start the full outline. |
| Review environments · team | [Clean up and sync the review builds](REVIEW_ENVIRONMENTS.md#cleanup-and-sync-checklist) before comparing them. See the [complete proposed menu](REVIEW_ENVIRONMENTS.md#proposed-review-menu). | One current launch path per build, each showing its revision, scene, save scope and last verification. Preserve rollback copies. |
| Playability · team | [Play the opening minute](docs/reports/2026-12-18-first-contact.md). Regenerate First Contact on Windows. Compare Luke’s movement with the [Relay Run draft](https://github.com/paulmalmquist/space_dragon/pull/38). | One uncut controller recording, performance measurements and the first three things that broke the illusion. |
| Campaign · team | [Bring Assembly home](docs/reports/2026-12-18-space-blocks.md). Resume after the first note. Build the second trip with Luke and Maria. | Two distinct parts restored once each in the same save. |
| Environment · team | [Walk from home](docs/reports/2026-12-18-drive-from-home.md), drive through the neighborhood, then follow the Home Depot signal from the flowers to the covered aisle. | Mark the first break in continuity against [H09, N01, N06 and N09](ASSET_CHECKLIST.md). Compare camera height, tire contact, door timing and pedestrian motion. |

**Current evidence.** The browser First Contact sequence reaches the town map. Relay Run has a separate practice save. Its [browser and simulation checks](https://github.com/paulmalmquist/space_dragon/actions/runs/50209442446) and [simulated controller checks](https://github.com/paulmalmquist/space_dragon/actions/runs/50209442442) passed on [the draft revision](https://github.com/paulmalmquist/space_dragon/commit/4062f1690f6ea0dc6d8dca3435c58fc31f4fc6b4). The connected campaign, Relay Run’s native player and physical controller feel still need evidence.

## While Paul writes

**SD-108–110 · From the hall to a dragon piece.** [Unity and C# own the trip](docs/decisions/2026-12-18-unity-authority.md). The [browser study](docs/reports/2026-12-18-drive-from-home.md) remains available for comparison. Record control feel and visual feedback from the native player.

**SD-106 and SD-107 · Home and Town Drive.** The first component trip uses the house plan. Compare the furnished cutaway to the driving hall before replacing either. The [opening and Assembly](docs/reports/2026-12-18-space-blocks.md) keep their own campaign save.

**[SD-105 · Launch night and the front walk](docs/reports/2026-12-18-launch-and-street.md).** Watch the computer, then let the pod land or take control early. Hold **W** to go out with Dad. In **Walk around**, go through the opening by the TV, cross the kitchen, turn through the hall into the garage, walk around the parked car and return through the front door. Repeat the loop in reverse. Keep the eight checks for this build separate from the numbered production priorities below.

**Now playable in the browser · [SD-102](ideas/INBOX.md#play-the-first-minute-while-paul-writes).** The player can walk from the desk to the pod and take the stored scan back. The [build and checks](docs/reports/2026-12-18-first-contact.md) cover the room, family, camera, dragon, save and sound. The next test is whether a child can find the pod and get home without a spoken direction. Repeat the trip in the regenerated Unity candidate.

The [parallel work proposed under SD-001](ideas/INBOX.md#work-while-the-story-is-being-written) continues beyond the opening.

| Work | First pass | What to show |
| --- | --- | --- |
| Home and street · 3, 5 | Compare [H01–H09 and N01](ASSET_CHECKLIST.md#house-register) with the two videos. Review where a player turns from the kitchen into the hall. | Check door clearance, sightlines and the front of the house at a child’s eye height. |
| Controls and companion · 2, 4, 8 | Use Luke’s existing practice course for starts, stops, swing release, missed grabs and landing. Walk the same character through the patio door with a sidekick. | An uncut pass showing the next landing, immediate steering after release and a companion who catches up without blocking the door. Compare keyboard and physical controller on Windows when available. |
| Progress and sound · 6, 9, 13 | Compare the first SOS note with the module seating on the Core. Interrupt sorting, carrying and the reveal. | Reopening the game keeps the same part count, assistance record and note. |

**Make the second trip different.** With Assembly in the save, introduce [Rooftop Stars](docs/story/scripts/A1-04-M2_ROOFTOP_STARS.md). Keep the missed grab safe. Test the teaching ledge and the sling with Maria before joining the missions.

**Then prove it works twice.** Keep Space Blocks first for players. A fresh player should finish both trips in order, quit and find both parts on the same unfinished dragon.

**Keep flexible for the story.** Paul can write the family’s reasons for answering and staying on Viera while the team tests the route. Wait for the relevant scene draft before recording final voices, timing cutscenes, scoring reveals or building locations that only appear in that scene.

## The first 15–20 minutes

This is the **player’s order** for the proposed first connected session. The time is a pacing target.

- [x] [Browser opening](docs/reports/2026-12-18-first-contact.md) · Begin at the living-room computer. Let the player notice the broken transmission.
- [x] [Browser opening](docs/reports/2026-12-18-first-contact.md) · Follow the crash into the backyard. Discover the equipment, meet the suits and use Lyla’s scan to open the town map.
- [ ] Choose a pictured destination and take a short trip. Keep the first journey simple enough to follow without reading.
- [ ] Control one family member and call on a sidekick. Use their abilities together to recover the first component.
- [ ] Return home and install it. Change the dragon, the room and the music in ways the player can point out.
- [ ] Quit and select Continue. The part is still there, the reward happened once and the next destination is clear.

**Build order differs from play order.** Prototype Luke’s *Rooftop Stars* first because the climb and camera already have a reference. Put Luna and Lyla’s *Space Blocks* first in the playable story, as drafted. Keep dragon flight in a separate rehearsal until assembly is complete in the campaign.

## The 16 production priorities

These numbers describe where to concentrate effort. Story and device testing can run together. Put simple versions of sound, help, teamwork and transitions in the first mission, then deepen them in their own steps. Check off a result when its evidence is linked. Keep proposals distinct from [confirmed decisions](docs/project/VISION.md).

### 1. Story

Start [the parallel work](#while-paul-writes) as the outline takes shape. Review the first playable trip before polishing the mission dialogue.

Write a three-to-five-page treatment from Earth to Viera. Revise the [opening and first two mission drafts](docs/story/scripts/README.md) in detail. Leave later dialogue flexible until the corresponding scenes play well.

- [ ] Explain why the family chooses to answer the SOS and why each person chooses to stay on Viera once leaving is possible.
- [ ] Give each family member a desire, a hesitation and a moment when somebody else trusts them. Connect those choices to [Morrow’s fear of letting travelers leave](docs/story/VILLAIN_ARC.md).
- [ ] Mark the action the player performs at the climax, the musical answer it creates and the detail from Earth that returns in the final scene.

### 2. Engine

Use the [existing Unity project and C#](docs/decisions/2026-12-18-unity-authority.md) as the production source of truth. Capture reviews from the native Windows player. Retain browser labs as comparison tools.

- [ ] **Clean up and sync all review environments · [SD-103](ideas/INBOX.md#review-environment-cleanup-and-sync).** Use the [register](REVIEW_ENVIRONMENTS.md) to verify browser, portable and Unity builds against one review revision. Label intentional differences and drafts. Test every current shortcut before archiving stale ones.
- [ ] **Review menu · [proposal](REVIEW_ENVIRONMENTS.md#proposed-review-menu).** Start with First Contact, house views, movement, the audio mix and return checkpoints. The [local inventory](REVIEW_ENVIRONMENTS.md#local-review-status) opens current browser builds. Add native build evidence and shared presets for the remaining reviews.
- [ ] Generate and play [Playground and Arena](docs/engineering/UNITY_PLAYGROUND_HANDOFF.md), [Dogfight](docs/engineering/UNITY_DOGFIGHT_HANDOFF.md) and Relay Run on its own revision. Check actual models, materials, lighting, controls and audible cues outside the Editor.
- [ ] Capture the same route with keyboard and a physical PlayStation controller. Record load time, memory, input response and stalls. Proposed starting target at 1280 × 720 is 95% of frames within 33.3 ms over two minutes, with 16.7 ms as the stretch target.

### 3. Character design

- [ ] Finish one believable character in ordinary clothes and armor. Review face, proportions, hands, eye line, gait, suit reveal and silhouette in the living room and in sunlight.
- [ ] Apply the shared rig and material approach to [all five suits](docs/story/SUIT_REVEALS_AND_STARTING_ABILITIES.md). Verify each reads at gameplay distance. Keep placeholder identity, likeness approval and unresolved design choices explicit.

### 4. Movement

- [ ] Tune starts, braking, pivots, foot contact, hop, swing, release, climb and landing. Check the sprint at half speed. The reaching hand should lead the tether, and the player should steer immediately on release.
- [ ] Keep the next landing visible through doorways, beneath rails and at walls. Test manual look and reduced motion. Aim for ten clean runs per input and four of five new players finding the first anchor without an arrow. [Traversal reference](docs/decisions/2026-11-15-hero-traversal-polish.md)

### 5. Environment

- [ ] **Departure · SD-108.** Check all five areas on one route. Walk from the hall, watch the van come into view, check the driver door and listen to the cabin, look for movement along the curb, and measure frame times at the worst corner on the family PC. Review both turn assistance and manual steering. Resolve parking and exiting the van before making this a campaign requirement.
- [ ] **Immersion · [SD-112](docs/reports/2026-12-19-native-immersion.md).** Check for repetitive planting, floating street furniture, washed out or sparkling surfaces, moving shadow seams, traffic repetition and wheel slip at the driveway. Preserve the player captures locally.
- [ ] **Native trip · [SD-111](docs/reports/2026-12-18-unity-immersion.md).** Compare the entry glass, van motion and neighborhood sound against the references. Interrupt the return walk and board again. Record the first break with the build ID. Keep player evidence local.
- [ ] **Garden center · SD-109 and SD-110.** Compare [NR-10](docs/world/REFERENCE_LOG.md#nr-10--garden-center-walkthrough) with the Unity player. Check the parking handoff, crossing and signal through the covered aisle. Decide which part this is with Paul before wiring it to the return and Assembly.

- [ ] **Every scene · SD-107.** Run the [immersion review](REVIEW_ENVIRONMENTS.md#what-breaks-the-illusion) on the actual player path, in both directions. Fix the first impossible thing a player sees or hears. Add one specific sign of everyday life, then check it while moving. Record what changed and any remaining break in the [scene log](docs/reports/2026-12-18-town-drive.md).

The [opening route](docs/reports/2026-12-18-first-contact.md) covers H01–H06. Review H07–H09 with the [front loop](docs/reports/2026-12-18-launch-and-street.md) and N01 from the pavement. Check whether a player can identify home from across the road and walk back to the computer unaided.

- [ ] **Photorealistic surroundings · [SD-104](ideas/INBOX.md#photorealistic-surroundings).** Compare the [twilight build](docs/reports/2026-12-18-home-light.md) with the walkthrough at the workstation, patio and lawn. Align the structure first. Recheck foliage, reflections, shadow contact and frame time in motion on the target machine.

- [ ] Review [house and neighborhood assets](ASSET_CHECKLIST.md) in groups (SD-020, SD-024). Begin with the computer-to-yard walk and its reverse. Settle the layout before finishing materials, then compare the result in the Unity player.

- [ ] Finish one connected minute through the house, yard and street. Compare fixed views in interior light, sun and shadow. Keep the destination readable from the ground and above it.
- [ ] Reuse [Blender assets](docs/ASSET_PIPELINE.md) for curbs, entrances, stairs, railings and signs. Add a passing vehicle, a person reacting and a moving shadow. Check scale, collision, distant detail and frame time before expanding the town.

### 6. Core game

- [ ] Connect New Game, Continue, pause, settings, help, travel, checkpoints and recovery. Keep practice and campaign progress separate. Use the same save rules for every recovery.
- [ ] Interrupt before pickup, after pickup, during installation and after the reveal. Verify one reward, the correct next objective and the same result after a skip or retry. Test a damaged save and unavailable storage. [Integration plan](docs/engineering/INTEGRATION_TEST_PLAN.md)

### 7. First missions

- [ ] **Build next · [Rooftop Stars](docs/story/scripts/A1-04-M2_ROOFTOP_STARS.md).** Start from a test save at the second recovery. Follow picture flags and climb a fictional school exterior. Recover Navigation, install it and reveal the fading star. The mission must be finishable before receiving its own unlock.
- [x] **Browser trip · [Space Blocks](docs/reports/2026-12-18-space-blocks.md).** Match the shapes, find the robot, bring Assembly through the house and install it. One note returns. Native play and final script review remain open.
- [ ] Play both in story order without a developer menu. Take the second trip using the same map, travel, reward and save systems as the first.

### 8. Family teamwork

- [ ] Prove one controlled leader and one mostly autonomous companion with a single request button. The partner follows, catches up after missed jumps, helps on request and never traps the player. Respect the [three-member mission limit](docs/story/CAMPAIGN_STRUCTURE.md).
- [ ] Give each person a useful contribution. Try Paul’s flight, Maria’s healing, Luke’s tether, Luna’s slippery goo and Lyla’s stored clues in different pairs. Decide the optional third member’s behavior only when a mission needs it.

### 9. Dragon

- [ ] Use the [selected Oscar spacecraft design](docs/decisions/2026-11-01-dragon-shaped-spacecraft.md) for production. Compare it with the older practice model. Set scale beside the family, cockpit access, sockets, hinges, folded wings, visible propulsion and a stable head.
- [ ] Make every [installation](docs/story/scripts/A1-05_INSTALL_PARTIES.md) visibly change the ship. Reload every assembly stage. Save the full awakening and first campaign flight for the completed design.

### 10. Flight

- [ ] Rehearse boarding, takeoff, atmosphere, space, one encounter, landing and walking again using a separate assembled save. Preserve heading and speed when controls change. Keep one pilot and one active camera.
- [ ] Test aiming, banking, held evasive turns, controlled rolls, boost and recovery. Verify that the player can still see the target and distinguish ordinary travel from a universe crossing.

### 11. Combat

- [ ] On foot, make an enemy’s warning, dodge, teamwork response and recovery readable. Test the proposed parry as an optional reward for timing. Keep a forgiving path through each encounter. [Combat design](docs/gameplay/COMBAT_SYSTEM.md)
- [ ] In flight, test wing lasers, charged breath, missile lock, damage warnings, salvage and repairs. Compare [impact, hit feedback, destruction and HUD changes](docs/decisions/2026-11-20-dogfight-feel-and-clarity-pass.md) separately. A new player should know what hit them and how to recover before we add another boss.

### 12. Education

- [ ] Tune pictured instructions, narrated prompts, repeat, hints and supported completion. Use letters, numbers, reading and arithmetic where the mission gives them a purpose. Preserve steering and dodging in the designated [live spelling mode](docs/decisions/2026-10-30-live-spelling-flight.md).
- [ ] Test two local learner profiles. Keep learner, avatar and action assistance independent. Help advances the same story without recording independent mastery. [Learning rules](docs/learning/LEARNING_RULES.md)

### 13. Music

- [ ] Audition the SOS in Ableton as a broken phrase, a recognizable melody and an answer. Compare the draft seven-note idea with a simpler one. Let each recovered part add something the player can replay.
- [ ] Give all five characters recognizable motifs. As powers develop, [morph each instrument into a synth](docs/decisions/2026-10-30-powers-to-synth.md). Test the finale with room for a response, and give essential cues a visual equivalent. [Score plan](docs/audio/MUSIC_PLAN.md)

### 14. Cinematics

- [ ] Prove a [skippable launch](docs/engineering/CINEMATIC_TRANSITIONS.md) that hands back the same pose, velocity, controls, music and progress after watching, skipping or resuming.
- [ ] **Bookmarked · [Tunnel Run](docs/decisions/2026-11-17-tunnel-run-and-dads-flight.md).** Check existing work once both flight modes feel good. Show the opening from the saddle, follow Dad’s barrel roll, ignite his suit and return steering on the same heading. Test the first target, safe return and reduced motion before final art.

### 15. Campaign

- [ ] Finish Earth. The [draft order](docs/story/scripts/README.md) continues through *Heavy Haul*, *The Passenger*, *Parking Lot Chase* and *Countdown*, then *Across the Street* and *The Answer*. The Earth mission count remains open. Let the family hear the full SOS and decide together before departure.
- [ ] Plan the 25 off-Earth slots below. Finish one five-mission planet from arrival through departure. Prove one contrasting mission on the second planet with the same tools before scaling up.
- [ ] Play from the living-room computer through the final move to Viera. Verify every planet transition, ability, musical contribution, interrupted journey and resumed save.

### 16. Final polish

- [ ] Review voices, captions, sound balance, effects, contrast, remapping, assistance and reduced motion in full sessions. Watch a child and an adult separately. Record where they need coaching without publishing identifying observations.
- [ ] Run long sessions, clean install, update, rollback, controller disconnect and save recovery on each promised platform. Verify asset rights, credits, private references and profile isolation. Track playtest findings, fixes and release approval separately under [quality checks](docs/engineering/QUALITY_GATES.md).

## Mission board

The [campaign structure](docs/story/CAMPAIGN_STRUCTURE.md) fixes four exploration planets and Viera, five missions apiece. The first four names and the mission pitches below are proposals. The family settling on Viera is confirmed. Keep travel encounters outside these slots unless a design decision assigns one.

| World | M1 | M2 | M3 | M4 | M5 |
| --- | --- | --- | --- | --- | --- |
| P1 · Market Moon | Land in a frozen market | Trace a delivery | Reopen a route together | Escort a cart through danger | Restore the merchants’ rhythm |
| P2 · Hatchery | Recognize the passenger’s call | Follow answering patterns | Restore a shelter route | Protect a hatchling crossing | Reunite the passenger with its family |
| P3 · Climbing Spires | Find the silent lift | Climb into the wind | Compare a stored sound with a tower | Rig a rescue line | Hear Morrow and learn what he fears |
| P4 · Forge Ring | Reach the shipyard | Find a familiar silhouette | Repair a mechanism | Change the Sweeper’s orders | Reveal the old design as the neighbor takes the Bridge |
| V1 · Viera | Open a route to Farport | Shelter travelers | Recover the Bridge in the Rest Garden | Face Morrow and make room for his choice | Bring the travelers in and settle on Viera |

When developing a slot, give it a short card in the [story drafts](docs/story/scripts/README.md). Keep its stable ID, for example **P1-M2**. Record why the player cares, who leads, what the partner does, available help, the lasting change, the musical contribution and the entry and exit saves. Link the card from its cell.

## How this plan grows

Paul can send a sentence, a scene, a correction, a reference or a playtest observation in any order. The person or agent working on the project maintains the plan.

1. Preserve the dated original in the [inbox](ideas/INBOX.md). Reuse a matching [ledger entry](docs/project/IDEA_LEDGER.md) or allocate the next available ID after checking active branches.
2. Put the useful change under the relevant priority or mission slot. Link the detailed decision, draft or test there. Keep the owner’s confirmed direction separate from suggested staging and from what has actually passed.
3. Update **Start here** when the next action changes. If a new decision changes the order, record the date, reason and affected work below. For later ideas, name the event that should bring them back.
4. Close a checkbox with a link to a playtest, build, decision or [verification receipt](docs/templates/VERIFICATION_RECEIPT.md). Keep the [roadmap](docs/project/ROADMAP.md) for technical sequencing and the [status page](docs/project/STATUS.md) for evidence and limitations.

**Examples already on the board.** A note about Dad’s ejection belongs under 10 and 14. A change to Lyla’s recorded sound belongs under 8, 13 and the affected mission. A new flight idea can be captured today without moving flight ahead of the backyard opening.

### Change history

| Date | Source | Change | Next review |
| --- | --- | --- | --- |
| 2026-12-19 | [SD-113](ideas/INBOX.md#minivan-cockpit-references) | Added N06 to the same rehearsal. Priorities unchanged. | Compare the driver doorway and the center stack in one build. |
| 2026-12-19 | [SD-112](ideas/INBOX.md#native-immersion-and-player-videos) | Focused the next review on all six immersion changes together. Priority order unchanged. | [Record and review the Windows player](docs/reports/2026-12-19-native-immersion.md). |
| 2026-12-18 | [SD-111](ideas/INBOX.md#unity-journey-immersion) | Extended the Unity trip through reboarding. Native review remains first. | [Review the new light, sound and motion](docs/reports/2026-12-18-unity-immersion.md) on Windows. |
| 2026-12-18 | [SD-110](ideas/INBOX.md#unity-and-c-as-the-source-of-truth) | Paul chose Unity and C# as production authority. Verify the full native trip before expanding the world. The story priorities remain in place. | [Windows rehearsal](docs/reports/2026-12-18-unity-journey.md) and family playtest. |
| 2026-12-18 | [SD-001 follow-up](ideas/INBOX.md#december-18-2026--living-production-order-sd-001) | Established the 16 priorities, the return-home milestone and a proposed mission board. | Incorporate the next story idea or the first native playtest findings. |
| 2026-12-18 | [SD-020 and SD-024](ideas/INBOX.md#home-and-neighborhood-asset-reviews-december-18-2026) | Added the asset checklist under environment. Priority order unchanged. | Compare H01–H06 against the home walkthrough. |
| 2026-12-18 | [SD-001 planning question](ideas/INBOX.md#work-while-the-story-is-being-written) | Identified three efforts that can run alongside writing. The 16 priorities and story order stay in place. | Review the three house views, the movement pass and the interrupted return trip. |
| 2026-12-18 | [SD-102 implementation request](ideas/INBOX.md#play-the-first-minute-while-paul-writes) | Joined six efforts in one playable opening. Kept all 16 priorities in order. | Verify the Unity trip, then connect a physical component to the dragon. |
| 2026-12-18 | [SD-103](ideas/INBOX.md#review-environment-cleanup-and-sync) | Added environment cleanup under Engine before cross-build review. Current releases and comparison builds need distinct launch paths. | Audit actual build receipts and test each shortcut. |
| 2026-12-18 | [SD-103 menu request](ideas/INBOX.md#proposed-review-menu) | Mapped all 16 priorities to six proposed sections. Priority order unchanged. | Check the opening presets against the same revision before expanding. |
| 2026-12-18 | [SD-104](ideas/INBOX.md#photorealistic-surroundings) | Added a lighting and material review to the opening under Environment. Priority order unchanged. | Compare H01–H06, then verify the regenerated Unity player. |
| 2026-12-18 | [SD-104 follow-up](ideas/INBOX.md#another-pass-at-the-house) | Added the dining room and kitchen to the browser review under Environment. Priority order unchanged. | Compare the layout and return walk, then trace the hall and garage. |
| 2026-12-18 | [SD-107](ideas/INBOX.md#driving-after-the-house) | Follow the home pass with [driving refinement](docs/reports/2026-12-18-town-drive.md). | Check the same turn in both camera modes, then the curb-to-walk handoff. |
| 2026-12-18 | [SD-106](ideas/INBOX.md#bringing-the-part-home) | Built [Space Blocks](docs/reports/2026-12-18-space-blocks.md) before the planned standalone Rooftop test so the existing preschool signal leads directly to the requested return through the house. | Keep player order unchanged. Review the estimated interior before moving stunt collisions. |
| 2026-12-18 | [SD-105](ideas/INBOX.md#four-parallel-tracks-for-the-first-minute) | Connected the kitchen, garage and street, staged the signal and impact, refined both characters and added a local review launcher. | Keep the first installation and changed save next in the campaign. |
