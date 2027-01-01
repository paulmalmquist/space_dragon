# Space Dragon · Order of operations

**Working plan · Updated December 28, 2026** · [Current milestone](docs/plans/CURRENT_MILESTONE.md) · [What works today](docs/project/STATUS.md) · [Idea inbox](ideas/INBOX.md)

**The story comes first, from the beginning (SD-156).** The next thing built is always the next part of the story: [chapter one](docs/engineering/THE_HUM.md), then The Passenger. The labs stay as code and tests, not as things to play. The longer-term goal remains a child pressing Continue the next day and recognizing the part they installed.

## Start here

| Work | Next move | What to bring back |
| --- | --- | --- |
| Town Drive graphics · Codex | [SD-171](docs/decisions/2026-12-28-town-drive-defaults.md) verified with the new defaults on Windows. | Reuse the [Lenovo Town and Story checks](docs/reports/2026-12-28-town-drive-defaults.md). Keep future builds in the shared queue. |
| The game · Claude | [Chapter one](docs/engineering/THE_HUM.md) plays from the title to bed in Unity. Fix what the Lenovo finds, then build chapter two, [The Passenger](docs/story/storybook/CH02_THE_PASSENGER.md). | One program that opens on the title and plays the story in order. |
| The Lenovo · Codex | [Play the first night](docs/plans/astra/12-play-the-first-night.md) from the copy already there, then from a fresh Unity build. | Frame rate, how it sounds, and anything that looks or feels wrong, with the second it happens. |
| Build · Astra | Two jobs at once (SD-154). On the Lenovo, [build the joined version](docs/plans/astra/1-get-it-playable.md), Dogfight first. In the cloud, [one game with a front door](docs/plans/astra/10-the-front-door.md) instead of seven programs. | One desktop icon that opens the newest version of every game, then a title screen that remembers yesterday. |
| Playability · Paul and the kids | Play what the Lenovo already has from December 21: the drive to the garden center, Luke's Arena with Dad, Relay Run and the pod. Astra's autopilot has finished each one, and no person has played any. | Which part they'd play again, and where they got stuck. |
| Story · Paul | Read [the machine and its acolytes](docs/story/THE_MACHINE_AND_ITS_ACOLYTES.md) (SD-130 to SD-132): Morrow's parts, the five yeses, the playbook, Ferro and the Appraiser. Then read [the storybook](docs/story/storybook/README.md): Act I in chapters 1–9 (The Passenger now first, everyone flying), then The Crossing and the first Market Moon chapters, 10–12 (SD-121). Say what to keep, cut or change, especially who goes on each mission and the deepened [Market Moon plan](docs/story/worlds/P1_MARKET_MOON.md). Then react to the [machine-god treatment](docs/story/MACHINE_GOD_AND_ELEMENTAL_SUITS.md) and describe the family’s first ordinary evening on Viera, where the secret act begins. | Reactions to the chapters are enough to write 7–9. Yes, no or changes on the treatment’s [open questions](docs/story/MACHINE_GOD_AND_ELEMENTAL_SUITS.md#8-open-questions). |
| The prologue · Paul | Read [Before the Hum](docs/story/storybook/CH00_BEFORE_THE_HUM.md) and [chapter 1](docs/story/storybook/CH01_THE_HUM.md) (SD-200 to SD-203, PROPOSED): a normal day, Dad on the stairs, the SOS and five suits, and [how it plays from New Game](docs/plans/OPENING_PLAYTHROUGH.md). Change them in the Claude Doc. | His read, then the [prologue plan](docs/world/PROLOGUE_DRIVE.md) and The Hum follow. Nothing is voiced or built before that. |
| Unity player · team | [Record the trip](docs/reports/2026-12-19-native-immersion.md) from the front hall to the pickup and back to Jog Road. | Four Windows player videos with a matching build ID. Compare the [minivan interior](docs/reports/2026-12-19-native-immersion.md#inside-the-minivan) with both private photos during boarding and reboarding. |
| Review environments · team | [Check the Unity scene and revision](REVIEW_ENVIRONMENTS.md#which-version-should-i-open) before comparing builds. Next, record both rolls in Unity Dogfight with the [VECTOR checks](docs/reports/2026-12-26-vector/README.md). See the [complete proposed menu](REVIEW_ENVIRONMENTS.md#proposed-review-menu). | One current launch path per build, each showing its revision, scene, save scope and last verification. Preserve rollback copies. |
| Environment · team | [Walk from home](docs/reports/2026-12-18-drive-from-home.md), drive through the neighborhood, then follow the Home Depot signal from the flowers to the covered aisle. | Mark the first break in continuity against [H09, N01, N06 and N09](ASSET_CHECKLIST.md). Compare camera height, tire contact, door timing and pedestrian motion. |
| Campaign · later | Start the story with [The Passenger](docs/story/storybook/CH02_THE_PASSENGER.md). The garden center is an extra place and its part has no assigned role. | Preserve the existing practice saves until the shared save is tested. |

**Current evidence.** The browser First Contact sequence reaches the town map. Relay Run has a separate practice save. Its [browser and simulation checks](https://github.com/paulmalmquist/space_dragon/actions/runs/50209442446) and [simulated controller checks](https://github.com/paulmalmquist/space_dragon/actions/runs/50209442442) passed on [the draft revision](https://github.com/paulmalmquist/space_dragon/commit/4062f1690f6ea0dc6d8dca3435c58fc31f4fc6b4). The connected campaign, Relay Run’s native player and physical controller feel still need evidence.

## While Paul writes

These earlier prototype plans describe the existing review routes. SD-148 sets the build order. The first recovery in the new story is The Passenger. Keep all characters generic and exclude family photos, likenesses and voices.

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

**Earlier second trip proposal.** With Assembly in the save, introduce [Rooftop Stars](docs/story/scripts/A1-04-M2_ROOFTOP_STARS.md). Keep the missed grab safe. Test the teaching ledge and the sling with Maria before joining the missions.

**Then prove it works twice.** The prototype placed Space Blocks first. A fresh player should finish both trips in order, quit and find both parts on the same unfinished dragon.

**Keep flexible for the story.** Paul can write the family’s reasons for answering and staying on Viera while the team tests the route. Wait for the relevant scene draft before recording final voices, timing cutscenes, scoring reveals or building locations that only appear in that scene.

## The first 15–20 minutes

This is the earlier connected prototype checklist. The time is a pacing target. Review it as built before changing the opening.

- [x] [Browser opening](docs/reports/2026-12-18-first-contact.md) · Begin at the living-room computer. Let the player notice the broken transmission.
- [x] [Browser opening](docs/reports/2026-12-18-first-contact.md) · Follow the crash into the backyard. Discover the equipment, meet the suits and use Lyla’s scan to open the town map.
- [ ] Choose a pictured destination and take a short trip. Keep the first journey simple enough to follow without reading.
- [ ] Control one family member and call on a sidekick. Use their abilities together to recover the first component.
- [ ] Return home and install it. Change the dragon, the room and the music in ways the player can point out.
- [ ] Quit and select Continue. The part is still there, the reward happened once and the next destination is clear.

**Previous build order.** Rooftop Stars was proposed first for its existing climb and camera. Space Blocks became playable first. [The handoff](docs/plans/STORY_TO_BUILD_HANDOFF.md) puts The Passenger first in the campaign.

## The 16 production priorities

These numbers describe where to concentrate effort. Story and device testing can run together. Put simple versions of sound, help, teamwork and transitions in the first mission, then deepen them in their own steps. Check off a result when its evidence is linked. Keep proposals distinct from [confirmed decisions](docs/project/VISION.md).

### 1. Story

Start [the parallel work](#while-paul-writes) as the outline takes shape. Review the first playable trip before polishing the mission dialogue.

Write a three-to-five-page treatment from Earth to Viera and back to Earth in the secret act. Start from the [machine-god direction](docs/story/MACHINE_GOD_AND_ELEMENTAL_SUITS.md) (SD-114). Revise the [opening and first two mission drafts](docs/story/scripts/README.md) in detail. Leave later dialogue flexible until the corresponding scenes play well.

- [ ] Explain why the family chooses to answer the SOS and why each person chooses to stay on Viera once leaving is possible.
- [ ] Give each family member a desire, a hesitation and a moment when somebody else trusts them. Connect those choices to [Morrow’s fear of letting travelers leave](docs/story/VILLAIN_ARC.md), which now drives his [machine colonization](docs/story/MACHINE_GOD_AND_ELEMENTAL_SUITS.md#3-morrow-the-machine-god).
- [ ] Mark the action the player performs at the climax, the musical answer it creates and the detail from Earth that returns in the final scene.
- [ ] Settle each world’s element and the suit change it brings, then rewrite the Act II and III treatments and scripts around the Keeps. Outline the secret Earth act once the Viera ending is drafted.

### 2. Engine

Use the [existing Unity project and C#](docs/decisions/2026-12-18-unity-authority.md) as the production source of truth. Capture reviews from the native Windows player. Retain browser labs as comparison tools.

- [ ] **Clean up and sync all review environments · [SD-103](ideas/INBOX.md#review-environment-cleanup-and-sync).** Use the [register](REVIEW_ENVIRONMENTS.md) to verify browser, portable and Unity builds against one review revision. Label intentional differences and drafts. Test every current shortcut before archiving stale ones.
- [ ] **Review menu · [proposal](REVIEW_ENVIRONMENTS.md#proposed-review-menu).** Start with First Contact, house views, movement, the audio mix and return checkpoints. The [local inventory](REVIEW_ENVIRONMENTS.md#local-review-status) opens current browser builds. Add native build evidence and shared presets for the remaining reviews.
- [ ] Generate and play [Playground and Arena](docs/engineering/UNITY_PLAYGROUND_HANDOFF.md), [Dogfight](docs/engineering/UNITY_DOGFIGHT_HANDOFF.md) and Relay Run on the same integration revision. Check actual models, materials, lighting, controls and audible cues outside the Editor.
- [ ] Capture the same route with keyboard and a physical PlayStation controller. Record load time, memory, input response and stalls. Proposed starting target at 1280 × 720 is 95% of frames within 33.3 ms over two minutes, with 16.7 ms as the stretch target.

### 3. Character design

- [ ] [SD-176 characters plan](docs/plans/CHARACTERS_PLAN.md) (December 28): checklist per character, route comparison and a [phone shot list](docs/plans/CHARACTER_PHOTO_SHOT_LIST.md). Proposed route: Character Creator 5 + Headshot 3 for the five people, Paul as the pilot. Paul picked Tripo (December 28): [five Tripo figures](docs/reports/2026-12-28-tripo-family/README.md), all off. Next: [prompt 24](docs/plans/astra/24-tripo-family-figures.md) on the Lenovo, then faces and likeness from photos if Paul allows.
- [ ] Finish one believable character in ordinary clothes and armor. Review face, proportions, hands, eye line, gait, suit reveal and silhouette in the living room and in sunlight.
- [ ] Apply the shared rig and material approach to [all five suits](docs/story/SUIT_REVEALS_AND_STARTING_ABILITIES.md). Verify each reads at gameplay distance. Keep placeholder identity, likeness approval and unresolved design choices explicit.

### 4. Movement

- [ ] Tune starts, braking, pivots, foot contact, hop, swing, release, climb and landing. Check the sprint at half speed. The reaching hand should lead the tether, and the player should steer immediately on release.
- [ ] Keep the next landing visible through doorways, beneath rails and at walls. Test manual look and reduced motion. Aim for ten clean runs per input and four of five new players finding the first anchor without an arrow. [Traversal reference](docs/decisions/2026-11-15-hero-traversal-polish.md)

### 5. Environment

- [x] **Town Drive · SD-171.** Verified defaults, signal shadows, lane visibility and both driving minutes in the [shared Lenovo queue](docs/reports/2026-12-28-town-drive-defaults.md).
- [x] **Town Drive · SD-168.** [SKYLIGHT](docs/reports/2026-12-27-town-drive-surfaces.md) verified on the Lenovo in both standalone routes.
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

- [ ] **Later · [Rooftop Stars](docs/story/scripts/A1-04-M2_ROOFTOP_STARS.md).** Start from a dedicated practice save. Follow picture flags and climb a fictional school exterior. Recover Navigation, install it and reveal the fading star. The mission must be finishable before receiving its own unlock.
- [x] **Browser trip · [Space Blocks](docs/reports/2026-12-18-space-blocks.md).** Match the shapes, find the robot, bring Assembly through the house and install it. One note returns. Native play and final script review remain open.
- [ ] Play both in story order without a developer menu. Take the second trip using the same map, travel, reward and save systems as the first.

### 8. Family teamwork

- [ ] Prove one controlled leader and one mostly autonomous companion with a single request button. The partner follows, catches up after missed jumps, helps on request and never traps the player. Respect the [three-member mission limit](docs/story/CAMPAIGN_STRUCTURE.md).
- [ ] Give each person a useful contribution. Try Paul’s flight, Maria’s healing, Luke’s tether, Luna’s slippery goo and Lyla’s stored clues in different pairs. Decide the optional third member’s behavior only when a mission needs it.

### 9. Dragon

- [ ] Check [Oscar’s private VERANDA voice](docs/reports/2026-12-30-oscar-echo/README.md) with an adult account and live mic, including a confirmed flight result and an interruption. Paul, December 30, SD-197.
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

### 13. Music and sound design

- [ ] [SD-153 · Sound design](tools/sound-design/README.md) runs alongside Phase 0. First Contact has an offline comparison. Next, make the van door audibly close off the yard. Keep changes out of the player until the existing play gate.

- [ ] Audition the SOS in Ableton as a broken phrase, a recognizable melody and an answer. Compare the draft seven-note idea with a simpler one. Let each recovered part add something the player can replay.
- [ ] Give all five characters recognizable motifs. As powers develop, [morph each instrument into a synth](docs/decisions/2026-10-30-powers-to-synth.md). Test the finale with room for a response, and give essential cues a visual equivalent. [Score plan](docs/audio/MUSIC_PLAN.md)

### 14. Cinematics

- [ ] Prove a [skippable launch](docs/engineering/CINEMATIC_TRANSITIONS.md) that hands back the same pose, velocity, controls, music and progress after watching, skipping or resuming.
- [ ] **Bookmarked · [Tunnel Run](docs/decisions/2026-11-17-tunnel-run-and-dads-flight.md).** Check existing work once both flight modes feel good. Show the opening from the saddle, follow Dad’s barrel roll, ignite his suit and return steering on the same heading. Test the first target, safe return and reduced motion before final art.

### 15. Campaign

- [ ] Finish Earth in the [storybook order](docs/story/storybook/README.md). The older [production scripts](docs/story/scripts/README.md) remain available for comparison.
- [ ] Plan the 25 off-Earth slots below. Finish one five-mission planet from arrival through departure. Prove one contrasting mission on the second planet with the same tools before scaling up.
- [ ] Play from the living-room computer through the final move to Viera. Verify every planet transition, ability, musical contribution, interrupted journey and resumed save.
- [ ] After the credits, open the secret Earth act from the same save. Keep it hidden from menus and the map until then.

### 16. Final polish

- [ ] Review voices, captions, sound balance, effects, contrast, remapping, assistance and reduced motion in full sessions. Watch a child and an adult separately. Record where they need coaching without publishing identifying observations.
- [ ] Run long sessions, clean install, update, rollback, controller disconnect and save recovery on each promised platform. Verify asset rights, credits, private references and profile isolation. Track playtest findings, fixes and release approval separately under [quality checks](docs/engineering/QUALITY_GATES.md).

## Mission board

The [campaign structure](docs/story/CAMPAIGN_STRUCTURE.md) fixes four exploration planets and Viera, five missions apiece. The first four names and the mission pitches below are proposals. The family settling on Viera is confirmed. Keep travel encounters outside these slots unless a design decision assigns one.

Each world is one Morrow’s machines have taken (SD-114, confirmed). Its fifth mission breaks the world’s Keep, and the suits learn its element. The elements are [proposed](docs/story/MACHINE_GOD_AND_ELEMENTAL_SUITS.md#which-world-teaches-what). The secret Earth act is confirmed; its row is a proposal and stays hidden until after the credits.

| World | M1 | M2 | M3 | M4 | M5 |
| --- | --- | --- | --- | --- | --- |
| P1 · Market Moon · Tide | Land in a market locked in gold | Trace a delivery | Reopen a route together | Escort a cart through danger | Restore the merchants’ rhythm and break the Keep |
| P2 · Hatchery · Bloom | Recognize the passenger’s call | Follow answering patterns | Restore a shelter route | Protect a hatchling crossing | Reunite the passenger with its family and break the Keep |
| P3 · Climbing Spires · Gale | Find the silent lift | Climb into the wind | Compare a stored sound with a tower | Rig a rescue line | Hear Morrow, learn what he fears and break the Keep |
| P4 · Forge Ring · Ember | Reach the shipyard | Find a familiar silhouette | Repair a mechanism | Change the Sweeper’s orders | Free the first fire and reveal the old design as the neighbor takes the Bridge |
| V1 · Viera · Starlight | Open a route to Farport | Shelter travelers | Recover the Bridge in the Rest Garden | Face Morrow and make room for his choice | Bring the travelers in and settle on Viera |
| E2 · Earth, secret · Hearth | The Lodestar flickers; the SOS’s last frame shows Earth | Steer home by the Lodestar | Free the town under gold | Hold out in the neighbor’s garden | Let time pass; the grown kids’ last fight; choose an ending |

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
| 2026-12-28 | [SD-171](ideas/INBOX.md#december-28-2026--town-drive-graphics-defaults-sd-171) | Paul chose the corrected graphics as the Town Drive default. | [Lenovo results](docs/reports/2026-12-28-town-drive-defaults.md) |
| 2026-12-27 | [SD-168](ideas/INBOX.md#december-27-2026--town-drive-surfaces-on-the-lenovo-sd-168) | Paul chose Town Drive for the first graphics upgrade. Story order stays unchanged. | [Local Lenovo build](docs/reports/2026-12-27-town-drive-surfaces.md) |
| 2026-12-24 | [SD-153](ideas/INBOX.md#sound-design-workstream) | Started an offline effects queue alongside music. Playable priorities stay in place. | [Compare the opening](docs/reports/2026-12-24-sound-design/README.md), then the van interior. |
| 2026-12-21 | [SD-148 evidence request](ideas/INBOX.md#phase-0-execution) | Added serial Windows checks and offline review tools. Linux checks leave all eight player runs pending. No priority change. | [Lenovo run and recordings](tools/phase0/README.md) |
| 2026-12-21 | [SD-148 follow-up](ideas/INBOX.md#phase-0-execution) | Paul confirmed both branches were idle. Merged the journey and then Relay Run. Test the combined build before extending unplayed scenes. | [Windows verification and play notes](docs/reports/2026-12-21-phase-0/README.md) |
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
| 2026-12-19 | [SD-114](ideas/INBOX.md#december-19-2026--machine-god-elemental-suits-secret-earth-act-sd-114) | Morrow became a machine god; the suits became the SOS and learn one element per world; a secret Earth act follows Viera. Added it to Start here, the story and campaign priorities and the mission board. Priority order unchanged; playability work is unaffected. | The owner’s answers to the treatment’s open questions. |
| 2026-12-19 | [SD-115](ideas/INBOX.md#december-19-2026--the-machine-gods-goal-sd-115) | Gave Morrow a goal: mechanize worlds to understand what he lacks, such as empathy and spirituality. Each planet’s last mission now ends with an act of what he can’t compute. Board and priorities unchanged. | Confirm or swap the four placeholder gaps (trust, wonder, courage, love). |
| 2026-12-19 | [SD-116](ideas/INBOX.md#december-19-2026--the-gaps-confirmed-and-the-theme-sd-116) | Confirmed all six gaps and named the theme: a commentary on AI taking over life, shown and never preached. Added to the vision. Board and priorities unchanged. | The treatment’s remaining open questions: his look, the Hollow’s name, the elements, how secret the Earth act is, its size and the old house. |
| 2026-12-19 | [SD-117](ideas/INBOX.md#december-19-2026--technology-is-a-means-to-an-end-sd-117) | Confirmed the rule under the theme: technology is a means to an end, not the main purpose. Added it to the vision and the treatment as a design test for new machines and powers. Board and priorities unchanged. | Same open questions as above. |
| 2026-12-19 | [SD-118](ideas/INBOX.md#december-19-2026--morrow-as-the-tempter-sd-118) | Made Morrow a tempter in the manner of Satan: comfort, a pleasing form, deceptive and inviting. Added the proposed statement "a machine that does everything for you keeps you small" (since revised by SD-131), worlds taken one yes at a time, "Let me do that for you" helpers and the "I can do it myself!" battle cry. Board and priorities unchanged. | Owner reaction to the statement and to the radiant first form. |
| 2026-12-19 | [SD-119](ideas/INBOX.md#december-19-2026--the-ending-letting-time-pass-sd-119) | Set the ending: back on Earth after unnamed years, Mom and Dad refuse to keep the kids small and let time pass, and the kids grow into their adult selves. Updated the secret act’s last slot. Proposed a parent unlock for the secret act and no invented adult likenesses. Priorities unchanged. | Who flies the dragon home, and whether a parent unlocks the act. |
| 2026-12-19 | [SD-120](ideas/INBOX.md#december-19-2026--earth-was-on-the-list-sd-120) | The twist: the SOS listed other worlds, and Earth was secretly threatened too. The dilemma: save Earth and lose the kids’ childhood, or stay in the Quiet and slowly succumb. Proposed the hidden clue in A1-07’s “path back” frame. Updated the secret act’s first slot. Priorities unchanged. | Whether the gold thread in A1-07 is the right clue. |
| 2026-12-19 | [SD-121](ideas/INBOX.md#december-19-2026--the-storybook-sd-121) | Started [the storybook](docs/story/storybook/README.md): Act I chapters 1–6 as readable prose with Play it boxes. Proposed a fixed linear Act I order, an even leader/sidekick rotation and “one grown-up goes, one stays.” Story priority now starts with reading it. | Owner reactions, then chapters 7–9. |
| 2026-12-19 | [SD-122, SD-123](ideas/INBOX.md#december-19-2026--multiple-endings-sd-123) | Confirmed multiple endings. Proposed a last fight played as the grown kids, then their choice: Let Them Grow, or The Long Way back to 3 and 5. Updated the secret act’s last slot. Priorities unchanged. | Which ending plays by default, and what they’re called. |
| 2026-12-19 | [SD-124](ideas/INBOX.md#december-19-2026--the-house-only-in-memory-sd-124) | Confirmed the two endings and their names. The move out of the house is a foregone conclusion, visited only in memory: boxes from chapter 1, the house another family’s in the secret act, and the post-game visit through Lyla’s archive. Priorities unchanged. | Owner reactions to the storybook. |
| 2026-12-19 | [SD-121](ideas/INBOX.md#december-19-2026--the-storybook-sd-121), owner: “Ok continue writing” | Wrote chapters 7–9 (Countdown, Across the Street, The Answer), which completes Act I. The rotation’s second round starts: Luke, then Luna. Proposed a Three Together chain for parties of three. Priorities unchanged. | Chapter 10, The Crossing, then the Market Moon. |
| 2026-12-19 | [SD-121](ideas/INBOX.md#december-19-2026--the-storybook-sd-121), owner: “Ok keep fleshing out with more detail” | Wrote chapter 10 (The Crossing) and planned the first world in detail: the [Market Moon](docs/story/worlds/P1_MARKET_MOON.md), where Morrow studies trust and the element is Tide, with five mission cards. Wrote its first two chapters: Paul’s Bells in the Gold and Maria’s The Lantern. Introduced Tidy-bots, beaten by doing their job yourself. Priorities unchanged; the story row now points at chapters 10–12. | Owner reactions, then chapters 13–15. |
| 2026-12-19 | [SD-127 to SD-132](ideas/INBOX.md#december-19-2026--adjustments-after-the-audio-overview-sd-127-to-sd-132), owner, after the audio overview | Every suit flies from the first night. No stowaway: the traveling acolyte Ferro takes the neighbor's Act II–III role. The Passenger is now the first mission, and the passenger is how the family first understands the SOS. Morrow kept himself alive part by part and preaches interchangeable parts. The theme is the loss of critical thinking. New: [the machine and its acolytes](docs/story/THE_MACHINE_AND_ITS_ACOLYTES.md), with the five yeses, the playbook of insidious machine behavior, the acolytes and an eight-step mission anatomy. The Market Moon plan was deepened, and chapters 1–12 revised. The story row now starts with the villain document. | Owner reactions, then chapters 13–15. |
| 2026-12-20 | [SD-133](ideas/INBOX.md#december-20-2026--why-the-kids-go-on-missions-sd-133), owner | The kids go on missions because aboard the dragon they unplug everything, so the parents put them to use: every kid gets a job. Chapter 11 opens on the first morning aboard; the girls get jobs in the bazaar; the twins get jobs aboard in chapter 12. The Market Moon arc runs from needing direction to giving it. A curious-sidekick note is proposed and unscheduled. Priorities unchanged. | Owner reactions, then chapters 13–15. |
| 2026-12-20 | [SD-134](ideas/INBOX.md#december-20-2026--the-time-reveal-sd-134), owner | The time reveal: home looks like the same day, Morrow's voice asks why, and reveals more than thirty years. Day stamps on chapters 1–12, and the kitchen clock (chapters 9–11). More than thirty years replaces the unnamed time. Priorities unchanged. | Owner: is the voice the Hollow speaking as Morrow, or Morrow himself? |
| 2026-12-20 | [SD-135 to SD-138](ideas/INBOX.md#december-20-2026--dads-armor-lukes-suit-marias-magic-and-putting-the-kids-to-use-sd-135-to-sd-138), owner | Dad is Iron Man mixed with Darth Vader, not a strength specialist: Heavy Lift becomes Repulsor Grip. Luke is Spider-Man with Iron Spider (restated), and he flies by swinging. Maria's elemental magic resembles Harry Potter: a wand, spoken charms with original words, and a spellbook taught world by world, starting with *Evigila* in chapter 12. Chapter 11 now opens the morning after the Crossing's calm: Paul takes Luke for a flying lesson, and Maria, alone with the twins, puts them to use, and they learn their suits fast. A know-how growth note is proposed and unscheduled. Priorities unchanged. | Owner reactions, then chapters 13–15. |
| 2026-12-20 | SD-138 follow-up, owner: “Why are you still saying chapter 11? Much earlier” | Moved Maria putting the twins to use to **chapter 3**, the morning after the first mission (The Passenger): Paul takes Luke to the garage to build the planning station, and Maria, alone with the twins and the Core, gives them jobs. They learn their suits in twenty minutes and go on their preschool mission. Chapter 11 now shows them already running the cabin. Priorities unchanged. | Owner reactions, then chapters 13–15. |
| 2026-12-20 | [SD-139](ideas/INBOX.md#december-20-2026--act-i-knowing-where-to-look-in-the-places-to-remember-sd-139), owner | Act I is the tutorial go-fetch: a canvassing of the family's usual places to remember. Chapters 2–8 now find each piece by somebody knowing the place instead of suit team-ups, with light solo obstacles and a *place to remember* in each Play it box. Alley-oops move to Act II, starting with Paul's toss in chapter 11. The Act I scripts await a production pass. Priorities unchanged. | Owner reactions, then chapters 13–15. |
| 2026-12-20 | [SD-140 to SD-143](ideas/INBOX.md#december-20-2026--team-ups-the-twins-link-mamas-bag-and-lunas-unplug-sd-140-to-sd-143), owner | New [team-ups](docs/story/TEAM_UPS.md): Luke's stealth, Dad and Luke flying, Mom shielding Luke, Dad and Luna's creative problem solving, Dad and Lyla's Replay and Rebuild (proposed), the twins' link (talk, sight, swap), every other pair, and Mama's bag of health packs and buffs. Luna stumbles onto Unplug and gumming goo in chapter 3. Chapters 11–12 and the Market Moon plan carry the pairs. Priorities unchanged. | Owner: is Replay and Rebuild right for Dad and Lyla? Then chapters 13–15. |
| 2026-12-20 | [SD-144](ideas/INBOX.md#december-20-2026--the-galley-and-gathering-walks-sd-144), owner | The galley: aboard the ship, Mom and the kids combine what they gather into food and power-ups for Mama's bag. Gentle gathering walks get the family acquainted with each world, proposed outside the five slots. Market Moon walks are planned; Tide Toffee is the first batch, in chapter 11. Priorities unchanged. | Owner: walks outside the five, or one of them? |
| 2026-12-20 | [SD-145](ideas/INBOX.md#december-20-2026--why-its-called-space-dragon-sd-145), owner | Why it's called Space Dragon: the dragon's official name and origin are heavy-handed and convoluted, and a kid just calls it the space dragon. In chapter 3, Lyla sums up the Core's long recorded introduction in two words, and the Core uses the name in chapter 9. Priorities unchanged. | Owner: is Lyla the right kid? |
| 2026-12-20 | [SD-146](ideas/INBOX.md#december-20-2026--the-dragon-turns-back-to-organic-sd-146) and [SD-147](ideas/INBOX.md#december-20-2026--morrow-binds-the-living-sd-147), owner | Morrow binds the living: every machine is a mechanical version of a person or animal, and every win frees someone. Chapters 11–12 now have otters, an old crab and the merchants inside the gold. Whether the family's dragon turns back to organic is OPEN, with two versions proposed. Priorities unchanged. | Owner: which dragon version? |
| 2026-12-20 | Owner request: "an extended session of rewriting narrative with these recent changes … front to back … as an audio overview from notebookLM" | [The whole story, front to back](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md): one listenable narrative folding in SD-127 to SD-147. It drafts the Hatchery, Spires, Forge and Viera missions for the first time, gives every world its bound creatures, and tells SD-146's recommended version (the dragon is Morrow's brother). Priorities unchanged. | Owner: listen, then react, especially to SD-146 and the new world missions |
| 2026-12-21 | Owner: "Clean up all old stuff" (scope chosen: old story docs in the repo, archived) | Moved nine out-of-date story documents into the [story archive](docs/story/archive/README.md): the October Act II and III treatments and overview, the three-act plan, the November integration notes and the A2-00, A2-03, A3-04 and A3-09 script drafts. Each has an out-of-date note and points to its replacement, and every link was rewritten. Act I, the villain arc, music and the storybook stay current. Priorities unchanged. | New Act II and III scripts when production reaches them |
| 2026-12-21 | [SD-148](ideas/INBOX.md#december-21-2026--story-to-build-handoff-sd-148) and [SD-149](ideas/INBOX.md#november-26-2026--dads-blade-and-the-dojo-sd-149), owner | The [story-to-build handoff](docs/plans/STORY_TO_BUILD_HANDOFF.md) lists the 15 technical components under the story, orders the build by dependency (consolidate and run everything, campaign spine, front door, opening, family kit in labs, Act I template, dragon, off-Earth foundation, Market Moon slice, the rest) and gives each signature system a test lab. The November Dojo brief is filed as SD-149. **Reordered:** the next build work is Phase 0 of the handoff. | Astra: Phase 0. Paul: the play gates and §6's decisions |
| 2026-12-24 | [SD-150](ideas/INBOX.md#december-24-2026--better-story-tests-and-levels-sd-150), owner | [Better story, better levels, and how to test them](docs/plans/STORY_AND_LEVEL_TESTS.md): five proposed story changes, a different shape for every world, and a way to test each idea before it's built, carried out by [seven prompts for Astra](docs/plans/astra/README.md). **Priorities unchanged:** running the merged Unity scenes on the Lenovo is still first (prompt 1). Four pieces of work that don't need Unity can now run beside it. | Owner: send prompts 1 to 5; pick the story changes. Family: a chapter at bedtime, then toy box one |
| 2026-12-24 | [SD-151](ideas/INBOX.md#december-24-2026--better-3d-assets-without-paul-sd-151), owner | Paul wants better, more realistic 3D assets without being involved. [The asset night shift](docs/plans/ASSET_NIGHT_SHIFT.md) finds, makes, checks, swaps in and undoes them, inside [limits he keeps](docs/decisions/2026-12-24-assets-without-review.md). It takes over the look review for anything not on the protected list. **Priorities unchanged:** its first part can run in the cloud now, and its nightly part waits for the merged scenes to run on the Lenovo. | Astra: [prompt 8](docs/plans/astra/8-asset-night-shift.md), part one. Owner, whenever he likes: a budget for AI-generated creatures |
| 2026-12-24 | [SD-152](ideas/INBOX.md#december-24-2026--the-cloud-instead-of-the-laptop-sd-152), owner | [The cloud does the work, not the laptop](docs/decisions/2026-12-24-cloud-not-laptop.md). GitHub's computers now [rebuild and photograph](docs/reports/2026-12-24-asset-workshop/README.md) new models for free, and its checks stopped downloading every model six times per push. **Priorities unchanged,** but running the merged scenes no longer has to wait for the Lenovo: Unity's own build service can make the web version. | Owner: the [Unity setup](docs/plans/astra/9-unity-in-the-cloud.md#pauls-setup-once), and who works nights. Astra: [prompt 9](docs/plans/astra/9-unity-in-the-cloud.md) |
| 2026-12-24 | [SD-152](ideas/INBOX.md#december-24-2026--the-cloud-instead-of-the-laptop-sd-152), owner | Paul asked to use Railway. The [family's website](https://space-dragon-production.up.railway.app) is [live there](docs/reports/2026-12-24-family-site/README.md), with the first toy to play and each new model beside today's. **Priorities unchanged.** | Family: play Little Lights. Owner: who works nights |
| 2026-12-24 | [SD-152](ideas/INBOX.md#december-24-2026--the-cloud-instead-of-the-laptop-sd-152), owner | "Just continue work now." Claude made [three more models](https://github.com/paulmalmquist/space_dragon/blob/art/night-shift/docs/reports/2026-12-24-night-shift-two/README.md) in the cloud: the Dogfight's little gold fighter, a traffic sedan and a van. All are switched off. **Priorities unchanged.** | Owner: whether it should run every night by itself. Astra: [prompt 9](docs/plans/astra/9-unity-in-the-cloud.md) connects all eight |
| 2026-12-25 | [SD-154](ideas/INBOX.md#december-25-2026--one-build-and-the-lenovo-sd-154), owner | Paul asked for a better way of working and a game that moves forward. [Finished work now goes into one build](docs/decisions/2026-12-25-one-shared-build.md), `build/together`. Six Windows games turned up on the Lenovo, built on December 21 and never reported. **Priorities change:** Astra stops polishing scenes nobody has played. In the cloud it builds the front door, which the [handoff](docs/plans/STORY_TO_BUILD_HANDOFF.md) already allowed before anyone plays. Running the scenes on the Lenovo stays first there. | Owner: play Monday's games; send prompts 1 and 10. Astra: the Dogfight first, since it has never been built there |
| 2026-12-19 | [SD-125](ideas/INBOX.md#december-19-2026--we-can-show-likeness-sd-125) | Likeness of the family is allowed, including the grown kids and older parents. Proposed the blink: all five get their years back at once and live them fast, and the parents age too. Priorities unchanged. Likeness art still needs labeled references; external generators and voices need separate approval. | Label which family member is in each reference photo before any character likeness work. |
| 2026-12-19 | [SD-126](ideas/INBOX.md#december-19-2026--a-shared-moment-in-every-mission-sd-126) | Every mission now carries a shared family moment and a keepsake card. Added [family arcs](docs/story/FAMILY_ARCS.md) with five character arcs, Act I's nine moments and a checklist for new missions, and applied it to chapters 1–9. Priorities unchanged. | Write chapter 10 with the checklist. |
| 2026-12-25 | [SD-156](ideas/INBOX.md#december-25-2026--just-make-the-game-sd-156), owner | "Just please make the game." **Priorities change:** the story is built in order, straight through, and practice rooms, toy boxes and the menu of separate programs are no longer offered as things to play. [Chapter one](docs/engineering/THE_HUM.md) plays from the title to bed in Unity, [checked here in pictures](docs/reports/2026-12-25-first-night/README.md) and not yet by a person. | Codex: [play it on the Lenovo](docs/plans/astra/12-play-the-first-night.md). Claude: fix what turns up, then The Passenger. |
| 2026-12-25 | [SD-155](ideas/INBOX.md#december-25-2026--quality-before-paul-plays-sd-155), owner | Quality before Paul plays, at about GTA V's level, without needing him. [The quality loop](docs/plans/quality-loop.md) runs beside the story work. | The loop's own log. |
| 2026-12-27 | [SD-165](ideas/INBOX.md#december-27-2026--a-longer-look-at-the-pod-sd-165), owner | A longer look at the pod in The Hum, with the story set up before the suits. Added inside chapter one's scene 2; no new scene or save. Priorities unchanged. | HUM-13 with voices and the Lenovo look check. |
| 2026-12-29 | [SD-189](ideas/INBOX.md#december-29-2026--the-hum-the-boom-dad-goes-alone-and-why-home-isnt-safe-sd-189), owner | The Hum's landing booms and shakes, Dad goes out alone, and Day 1 now gives the reason the family can't stay home: the Core's hum calls its pieces, the pieces call back, and the gold scouts follow it. [Draft script](docs/story/scripts/A1-00R_THE_HUM_DAY_1_REVISED.md), not built. **Priorities unchanged:** the code waits for Paul's read. | Owner: read the draft and keep or cut. Then voices, the scout model and The Hum's scenes 1 to 10. |
