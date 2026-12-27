# Story to build: the handoff to Astra

**For:** Astra, the coding agent picking up Space Dragon on Paul's Windows machine (the Lenovo, with the pinned Unity Editor).
**Written:** December 21, 2026, against `main@038e7ec`, `codex/first-contact-journey@cf24d5b` and `codex/relay-run@4062f16`.
**Tracking:** SD-148 ([inbox](../../ideas/INBOX.md#december-21-2026--story-to-build-handoff-sd-148)). Dad's blade and Dojo are SD-149 ([brief](DADS_DOJO_BRIEF.md)).
**Updated December 24, 2026 (SD-150):** new ideas now get tested before they're built. [Better story, better levels, and how to test them](STORY_AND_LEVEL_TESTS.md) proposes a shape for each world and a test for each idea, and [seven prompts](astra/README.md) carry it out. Prompt 1 finishes Phase 0, prompt 5 is Phase 1, and prompt 7 starts Dad's Dojo. The build order below hasn't changed.
**Status:** the owner's request is CONFIRMED. The component list, build order, lab designs and defaults below are PROPOSED. Change them if the code shows a better path, and record why.

**Owner request (verbatim, December 21, 2026):**

> Handoff to astra to start working on the game again based on these story changes. What are the technical components underlying this story … build what's needed in order. Prompt to do this
>
> What type of test environments? For instance dad needs light saber combat and Luke needs stealth etc

---

## 0. Before you write code

1. **Read [AGENTS.md](../../AGENTS.md) first.** This plan works inside its rules and doesn't override them.
2. **Read the story, in this order:**
   - [the whole story, front to back](../story/SPACE_DRAGON_FRONT_TO_BACK.md) (about 23,000 words; it's the fastest way to understand what the game is now);
   - the [treatment](../story/MACHINE_GOD_AND_ELEMENTAL_SUITS.md) (suits, elements, Maria's magic, the time reveal, endings);
   - [the machine and its acolytes](../story/THE_MACHINE_AND_ITS_ACOLYTES.md) (the five yeses, the machines table, mission anatomy);
   - the [bound-living decision](../decisions/2026-12-20-morrow-binds-the-living.md) (every machine is someone; every win is a rescue);
   - [team-ups](../story/TEAM_UPS.md), the [Market Moon plan](../story/worlds/P1_MARKET_MOON.md) and the [campaign structure](../story/CAMPAIGN_STRUCTURE.md).
3. **Read the engineering rules:**
   - [architecture](../engineering/ARCHITECTURE.md) and the [interaction contracts](../gameplay/INTERACTION_CONTRACTS.md);
   - [quality gates](../engineering/QUALITY_GATES.md) and [VR readiness](../engineering/VR_READINESS.md);
   - the [combat system](../gameplay/COMBAT_SYSTEM.md) and `docs/combat/`;
   - the [Unity project README](../../unity/SpaceDragon/README.md);
   - this file's sibling, the [current milestone](CURRENT_MILESTONE.md), on main *and* on `codex/first-contact-journey`.
4. **You need the Editor.** Run on the machine with **Unity 6000.6.7f1** (URP 17.6.0). Own the Editor exclusively, and only one Editor at a time. If no Editor is available, build only the engine-free cores and their tests, mark everything else NOT TESTED, and stop.
5. **Check for another writer.** Codex built the two open branches below. Before touching them, confirm with Paul that Codex isn't still working on them. Never run two Editors on this project.

## 1. Where the code stands today

**On `main`:**
- the story through SD-147;
- the Unity labs:
  - **Dogfight:** verified on November 1 at `combat-upgrades-v002`. The SD-095 feel pass on top of it has never been run in Unity.
  - **Luke's Playground and Luke's Arena:** implemented but never run in the Editor, and the Arena has never been played by a person. The Arena has an ability course, a battle ring, a **stealth yard**, and Dad as a placeholder sidekick.
  - **LaunchLab** and the **First Contact** Unity candidate.

**On `codex/first-contact-journey`** (10 commits ahead of main, 29 behind; about 40,000 lines):
- First Contact playable from the desk to the pod;
- the rebuilt family home, and launch night;
- Space Blocks assembly through two floors;
- the walk to the van and the drive through the neighborhood;
- a recovery at the **garden center** (Home Depot, SD-109);
- the minivan cockpit;
- the decision **Unity and C# own production gameplay** (SD-110).

Windows player reviews are pending, and its review menu is in `REVIEW_ENVIRONMENTS.md`.

**On `codex/relay-run`** (1 commit ahead): **Relay Run** (SD-101), a district scene extending the Playground.

**What doesn't exist anywhere yet** is the campaign layer that the story runs on:
- a shared save, the day count, mission slots and a party;
- four of the five family members' abilities;
- the gold machines with someone inside;
- the Quiet;
- any off-Earth world.

## 2. The technical components underlying the story

Each component below is something the story can't happen without. The "Today" column says what exists.

| # | Component | What the story needs from it | Today |
| --- | --- | --- | --- |
| 1 | **Campaign state** (engine-free C#) | Days (Day 1, Day 2… shown at each sunrise), chapters and mission slots (Earth's chapters, the Crossing, 4 worlds × 5 missions, Viera's 5, the secret act), the party, installed dragon pieces and the Core's vocabulary, story flags (the dragon named, the kitchen clock taken), keepsake cards, lane-book stamps, inventory, a **registry of everyone freed**, each world's broken yeses, endings unlocked. Rewards apply exactly once and survive reloads. | Each lab has its own small state. No shared campaign. |
| 2 | **Save and the front door** | One versioned save shared by missions and labs; title, continue, mission select, pause, settings (assist profiles, reduced motion), a parents' page (the secret act's unlock lives there later) | Per-lab saves; a review menu on the branch |
| 3 | **The family kit** | Five heroes on one ability interface with the same controls from Earth to Viera. Every suit flies, each its own way. Holds, freed by a family member's touch. Leader switch, an autonomous sidekick and a sidekick button. An **element slot** on every ability (Machine now; Tide, Bloom, Gale, Ember, Starlight and Hearth later change the *effect*, never the button). | Luke's traversal core; Dad as a placeholder sidekick |
| 4 | **The find-out toolkit** | Lyla's visor: scan, **see-through mode** (into machines, and the sleeper inside the gold), tell callouts and archive cards. The picture-based **Ask** prompt, which never fails. Compare and spot the difference. A hint ladder of questions and pictures, where an assisted path still has the child press the button. | First Contact's scan |
| 5 | **Learning stops** | Letters and numbers, never at speed. Assisted completion records no mastery. | First Contact challenges; browser learning rules |
| 6 | **Voice, dialogue and cinematics** | Voice-led lines, so nothing needs reading. The Core's words unlock one install at a time. Recordings can be skipped (the dragon's long official name). Cinematics are never the database. | Placeholder voice in First Contact |
| 7 | **Machines** | **On Earth**, the neighbor's *built* robots (iguanas, mosquito drones, the alligator): power down, Unplug and replug, nobody inside. **Off Earth**, *bound* machines (SD-147). A gold shell over a creature or person, with one job, a tell and a hold. Ways to beat one: fight it, do its job yourself, ignore it, Ask it, or Unplug it. When it powers down, the gold cracks and whoever was inside comes out unharmed, with a persistent ID. Long-bound people need Maria's *Evigila* or the world's undo. Weapons strike only the gold. | Arena robots; Dogfight drones |
| 8 | **The Quiet and the song** | Grey worlds where **noise paints color back** (laughter, roars, boosts), and Hush-moths that noise scatters. The SOS motif and the family's five-note chord. Later, the Heartnote: sing, then rest together. | Score sketches, the SOS motif in Relay Run |
| 9 | **The dragon** | Assembly state (pieces, notes, eyes). The wake, flight school, the first dogfight over the street, travel between missions. Abilities that arrive with the story: roar sonar, Song-breath, tow-line, wingmen, Lane Wings. A **plate-layer visual state** from mechanical to organic (SD-146 is still OPEN, but both versions need it). Eating galley treats. | Unity Dogfight; the Oscar dragon is already an organic model with additive mechanical plates; the organic purple dragon exists too |
| 10 | **World framework** | A hub plus five missions per world, undoing the five yeses in reverse. Undo states persist: a rebuilt stall stays rebuilt. A Keep-heart boss, gathering walks with no enemies, lane levels between worlds, word cards. | Nothing |
| 11 | **Team-ups** (from the Market Moon) | Alley-oop launches. **The twins' link:** talk, shared sight, swap within the same area, slip a hold. **Replay and Rebuild:** Lyla's replay places ghosts that Dad's beams rebuild. **Mom shields Luke** during stealth. Luke's solo stealth. | Arena sidekick's one alley-oop (Act I must stay solo, SD-139) |
| 12 | **Mama's bag and the galley** | Consumables (snacks restore; a juice box, brave sticker, high five and hug are boosts), ingredients from gathering walks, picture recipes, kitchen jobs | Nothing |
| 13 | **Maria's wand** | Spoken charms on her existing ability button, as voice lines (*Evigila* wakes one held person; *Undara* floats a bubble), plus their element versions | Nothing |
| 14 | **Time and endings** | The day count and the kitchen clock (blurs at the crossing, stops, spins at the reveal). The parent-unlocked secret act. A keepsake flip-book. The Holo Replay living room you can walk into and out of. Two endings. | Nothing |
| 15 | **Likeness and aging** | The grown kids and older parents | Blocked on owner approvals; see §6 |

## 3. Build order

Story order isn't build order. This is dependency order, with the open gates honored. Each phase ends with evidence in a [verification receipt](../templates/VERIFICATION_RECEIPT.md), using the exact words IMPLEMENTED, VERIFIED, REVIEWED and APPROVED FOR RELEASE.

### Phase 0: one tree, and see what runs (no new features)

1. **Integrate.** Make `integrate/story-to-build` from main and merge `codex/first-contact-journey`, then `codex/relay-run`.
   - Story documents: main's versions win.
   - Unity code and engineering documents: the branches' versions win.
   - Milestone, roadmap and status: keep both histories.
   - IDs don't collide: the branches used SD-101 to SD-113, and main used SD-114 to SD-149.
   - Keep every receipt. Don't squash away Codex's history.
2. **Run every Unity entry on the pinned Editor:**
   - the First Contact journey and Town Drive trip, including the 17-view rehearsal (SD-112, SD-113);
   - Luke's Playground and Luke's Arena;
   - Relay Run;
   - the Dogfight: SD-095 exit criteria 1 and 2.

   Fix first-run breaks only. Record frame times on this machine.
3. **Owner gate.** Paul plays the journey, the Arena (sidekick included) and the Dogfight. Write down what he and the kids actually do.
   - Phases 1 and 2 are engine-free or framework work, so they can start before this gate.
   - Don't build new presentation layers on any scene nobody has run.

### Phase 1: the campaign spine

- **The engine-free C# core** (`SpaceDragon.Campaign.Core`, no `UnityEngine` reference) holds component 1:
  - `CampaignState`, `DayCount`, `MissionRegistry`, `Party`;
  - the reward ledger with idempotency keys;
  - `FreedRegistry`, `KeepsakeCards` and `Inventory`.
- **Content definitions** come from the storybook and world plan: Earth's chapters, the Crossing, and Market Moon M1–M5 with their parties. Use stable IDs (`paul`, `maria`, `luke`, `luna`, `lyla`).
- **Tests run in `dotnet test`**, like the Dogfight state tests. They cover:
  - migration;
  - corrupt input;
  - an interrupted save;
  - the same reward offered twice;
  - reloading in the middle of a mission.

### Phase 2: the front door

- **Screens:** title, continue, mission select, pause and settings, and a sunrise day card ("Day 4") between days.
- **It routes into the existing scenes:** First Contact, the house, the journey and Space Blocks. Then it brings you home.
- **The labs move into the menu as practice entries.** Practice never grants story rewards.
- *Proof:* a cold start goes to a mission and back without a keyboard shortcut, then quits, resumes and lands on the right objective.

### Phase 3: bring the opening up to the new story

The Act I production scripts are the build reference until a production pass. This is that pass, for Act I only, and it starts with these changes:

- **First Contact** gets the family's first flight together on the first night (SD-127), the five fixes to the pod, and Lyla's "Why is it a *robot*?"
- **The Passenger is the first mission** (SD-129): it's at the grocery store, and the passenger sings the SOS back.
- **Space Blocks** opens with the "jobs" morning (SD-138) and the Core's long recorded name, which Lyla interrupts with "Space dragon" (SD-145).
- **Each chapter is a "place to remember"** (SD-139).

Update the scripts to match the [storybook](../story/storybook/README.md), and update the review menu.

### Phase 4: the family kit, in labs

- **Build component 3** on one shared ability interface, extending the traversal core and the Arena's sidekick slice.
- **Build each person's kit in their own lab first** (§4), then in missions:
  - **Dad:** flight like a rocket, and **Repulsor Grip** (beams that lift and hold, never muscle).
  - **Mom:** her shield and floating bubble.
  - **Luke:** tether, swing and spider legs, all of which already exist.
  - **Luna:** goo, slippery or sticky, and **Unplug**.
  - **Lyla:** her visor's scan, see-through mode and archive cards.
- **The holds and the sidekick** come in the same phase.
- **Dad's blade** follows its own brief in the Dojo, and only after Paul says to start it.

### Phase 5: the Act I mission template, then Act I

- **One template,** run as an **engine-free state machine** with tests:
  1. go to the place;
  2. whoever the place belongs to knows where to look;
  3. a light obstacle, beaten with one person's own power;
  4. recover the piece;
  5. bring it home;
  6. the install party at the Core, where the Core learns a new word;
  7. a keepsake card.
- **Build The Passenger end to end first.** Then fold the existing garden-center recovery into the template (where it belongs in Act I is §6's first question). Then the remaining chapters, as content passes.
- **Earth's robots** are the neighbor's built machines, which can be Unplugged and plugged back in.
- **Learning stops** (component 5) arrive here.

### Phase 6: the dragon wakes and joins the pillars

- **The dragon's state** follows the assembly: one more note and a little more light with each piece.
- **The wake,** flight school with the Builder Bugs, and the first dogfight over the street, reusing the Dogfight systems once its SD-095 gate has passed.
- **Travel by dragon** between missions.
- **Build the plate-layer system now:** plates removable per stage and materials blended, from the Oscar dragon toward the organic one. It's needed whichever version of SD-146 Paul picks.

### Phase 7: the off-Earth foundation

- **The Crossing:** the color inversion and the kitchen clock stopping.
- **The Quiet,** where noise paints color, and the Hush-moths.
- **The bound-machine framework** (component 7), with freed creatures that stay freed.
- **The Ask prompt** and the sleeper reveal in Lyla's see-through mode.
- **The *Evigila* charm.**
- **The world-ladder framework** (component 10) and lane-book stamps.

### Phase 8: the Market Moon vertical slice

Build all five missions from the [world plan](../story/worlds/P1_MARKET_MOON.md), with the team-ups arriving in story order:
- **The Gravel Run** dogfight comes first: the downed fighters let out star-swifts.
- **M1:** the first alley-oop, Paul throwing Lyla, and Replay and Rebuild.
- **M2:** Mom shields Luke while he sneaks through the vault. The Scales boss is the old sorting crab, and Maria's wand forms here.
- **M3:** the twins' link wakes at the canal gates.
- **M4:** the Collector, and the cart race.
- **M5:** the Great Scale, and Tide arriving in every suit.

The gathering walks, the galley and Mama's bag come in this phase too.

**Owner gate after M1:** Paul and the kids play it before M2 is built.

### Phase 9: the rest, once the slice is played

- the Hatchery, the Spires, the Forge, the Temptation;
- Viera, with Landfall, the Rest Garden and the Last Hold;
- then the secret act's systems (component 14) and the endings.

Templates and content only. No new core system should be needed here. If one is, that's a sign an earlier phase missed something.

## 4. Test environments

**Retired December 27 (master list D8):** the separate labs below that were never built (Dad's Dojo, Family Training Grounds, the Gold Arena, the Quiet Room, the Dragon Hangar, the Galley and the Learning Stop Bench). Each ability is built in the chapter that needs it (SD-156). The **Campaign Harness** stays, because it's a test tool, not a place to play. Built scenes stay as code and tests.

Every signature system gets a place to be tested on its own before it goes into a mission. That's the same pattern as the [Dojo brief](DADS_DOJO_BRIEF.md) for Dad's blade, applied to everyone. **Shared rules for every lab:**

- **How labs are built:**
  - a generated scene, never handwritten YAML;
  - its own `npm run unity:<lab>:setup | test | play | windows` scripts;
  - an entry in the review menu.
- **Tooling in every lab:**
  - a developer overlay (state, timers, the event log, frame time);
  - record and replay, with golden event streams that must match on every build;
  - capture to contact sheets for review;
  - a switch for each feature, for A/B comparisons.
- **Feel:**
  - metrics run as tests;
  - a short owner feel session, with written questions;
  - human ratings are recorded separately from test results.
- **Limits:** practice never grants story rewards, and no lab has a fail state.

| Lab | Who and what | Stations | What it proves | Status · phase |
| --- | --- | --- | --- | --- |
| **Dad's Dojo** | Paul: the blade, Repulsor Grip, Push and Pull, rocket flight | Move Theater, Sparring Ring, Standoff Line, Hallway Advance (deflects), Gauntlet. **New:** gold sparring targets that crack open and free someone, proving the blade only ever strikes gold | Ghost of Tsushima precision plus a dark lord's weight, at an AAA bar | [Brief](DADS_DOJO_BRIEF.md) only, never built · Phase 4, when Paul starts it |
| **Luke's Arena** | Luke: stealth, climbing, takedowns | The existing ability course, battle ring and **stealth yard**. After the playtest, add **the vault**: rows of sleeping Tidy-bots, vision cones, a vent entrance, and **Mom shielding him from outside** | Stealth a five-year-old can read; one-button sidekick help | Built, never played · the playtest gate comes first, then Phases 4 and 8 |
| **Luke's Playground and Relay Run** | Luke: swinging flight, tether, spider climb | The existing playset and district | Movement feel | Built · Phase 0 runs them |
| **Family Training Grounds** (new, one scene) | Maria, Luna, Lyla, the twins, everyone's flight | **Maria's range:** shield timing, a bubble with a passenger, wand charms (with *Evigila* on a held dummy), shielding a partner, Mama's bag hand-offs. **Luna's goo sandbox:** slippery and sticky goo on physics props, goo stripes, Splat, finding plugs and Unplugging. **Lyla's lookout:** scan, see-through mode, calling out tells, archive cards, Replay and Rebuild with Dad, spot the difference, the Ask prompt. **The twins' link course:** a gate that separates them, then talk, shared sight, swap and slip a hold. **The flight course:** five flight styles, leader switching, the sidekick button, holds and the touch that frees them, and an alley-oop launcher (marked as a Market Moon move) | That each kit reads on its own, with the same controls for everyone | New · Phase 4; link and alley-oop stations in Phase 8 |
| **The Gold Arena** (new) | Every bound machine | One pen per type: Tidy-bot, Scales, Prompter, Lock-keeper, Collector, stand-in. Each one has its tell, its hold, every way to beat it, and the crack that frees whoever was inside | Weapons hit only gold; every win frees someone; the freed stay freed after a reload; no fail state | New · Phase 7 |
| **The Quiet Room** (new) | The grey world, sound and the song | Noise sources that paint color back, Hush-moths, the family chord, a sing-then-rest test | Readable color recovery, performance of the color effect | New · Phase 7 |
| **The Dragon Hangar** (new; reuses LaunchLab) | The dragon on the ground | Assembly states, a **plate slider from mechanical to organic**, feeding, roar sonar, the wake, flight school rings | Assembly reads; the plate system works for either version of SD-146 | New · Phase 6. **The Dogfight Lab** stays the place for air combat. |
| **The Galley** (new, small) | Mom and the kids aboard | Gathering pickups, picture recipes, kitchen jobs, a counting stop, the bag | Inventory never duplicates; nothing needs reading | New · Phase 8 |
| **Learning Stop Bench** (new) | Letters and numbers | Every stop type, the hint ladder, assisted versus independent paths | Help gives the same result; assisted play records no mastery | New · Phase 5 |
| **Campaign Harness** (new) | The whole spine | Jump to any mission with a seeded save, pick the party, step the day count, soak test rewards, corrupt the save on purpose | Saves are honest and rewards apply exactly once | New · Phases 1–2 |
| **Mission rehearsal** | Real places | The house, the street, the van, the garden center (all existing); a Market Moon greybox later | The whole story beat works where it really happens | Partly built · Phases 3, 5 and 8 |

## 5. Rules that hold everywhere

- **Nobody can lose.** There's no fail state. A held family member is freed by another one's touch. Nothing needs reading. Help always gets you through.
- **Every win is a rescue.** Blades, beams, goo and lasers only ever strike the gold. When a bound machine powers down, someone comes out, unharmed. Earth's robots have nobody inside.
- **Game state stays apart from presentation.** Rewards apply exactly once and survive reloads. Saves are versioned and honest. The learner profile, the avatar and assistance stay separate, and assisted play is never recorded as mastery. Simulation never reads the camera.
- **The same controls on every world.** Elements change what an ability does, never which button does it. Keyboard comes first, with PlayStation pads supported (SD-089). Input is semantic actions. Follow VR readiness, and add no XR packages.
- **Parties:** at most three, one grown-up per mission, a leader and a sidekick with a button. **Act I powers are solo:** the Arena's alley-oop stays in the lab, and Act I missions don't use it. Team-ups start on the Market Moon.
- **The Windows player is the review target.** Keep p95 frame time under 33 ms in combat on this machine, and author assets above what it can show (quality tiers).
- **Likeness:** hero stand-ins stay generic and licensed. No family likeness, photos, voices or voice clones in source or builds without Paul's approval. The repo is public.
- **Originality:** no franchise names, moves, costumes or sounds.
- **Working practice:**
  - Don't change canon. Record contradictions and their practical effect, and ask only for consequential creative decisions.
  - One Editor at a time. One writer per `.blend`.
  - Preserve user changes. No force-pushes or blanket staging.
  - Re-read the remote head before every commit.

## 6. Decisions Paul owes, with the defaults to use until then

| # | Question | Default |
| --- | --- | --- |
| 1 | The garden center (SD-109) was confirmed as a place to find a piece, but it isn't one of the storybook's Act I places. Where does it go? | An extra "place to remember" alongside the storybook's chapters. It replaces nothing, and its piece's role stays open (SD-110). |
| 2 | Is the dragon always a dragon (Morrow's brother), or does it grow alive (SD-146)? | Build the plate-layer system, which serves both |
| 3 | Lyla's suit color | A placeholder |
| 4 | Charm words, Keeper names, Ferro, Rook | The working names in the story documents |
| 5 | When should the Dojo start? | Not before Phase 0's owner gate |
| 6 | Real motion capture for Dad's blade or Luke's takedowns | Agent keyframing, per the Dojo brief |
| 7 | Likeness for the grown kids and older parents | Nothing built until Paul approves a method |

## 7. Reporting

- **Keep reports to Paul short:** what changed, what actually passed (on which build and machine), one capture worth seeing, and the next decision.
- **Keep the record current:**
  - detail goes in receipts;
  - update the [order of operations](../../ORDER_OF_OPERATIONS.md), the [status](../project/STATUS.md), the [roadmap](../project/ROADMAP.md) and the ledger as phases close;
  - put each new lab in the review menu.
