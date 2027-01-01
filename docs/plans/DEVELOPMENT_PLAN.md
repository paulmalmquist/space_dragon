# Space Dragon plan: characters and places first, then a training yard

**January 1, 2027 · SD-199 · PROPOSED, waiting for Paul's review.** Agents follow this once he approves it. Until then it changes nothing. The same plan is in a Claude Doc that Paul reads and comments on.

Luke and Lyla get finished first. Then the house does, because the opening is played inside it. Then the backyard, which becomes the training yard where abilities arrive one at a time, and each one is played before the next starts.

## What Paul asked for (CONFIRMED, January 1, 2027)

> Ok we need a revised checklist and development plan now that my freestyle ideation has given us something to work with.
>
> I've gotten Lyla and Luke 3D modeled and performing basic walking. My instinct is to proceed incrementally with the implied capabilities based on my story ideation and step through them in a training area as we go. But first and foremost, character design and environment design should take precedence.

Asked where those models came from, he said "Lenovo work". Asked whether the house should go ahead of the backyard, he said "Move the house first". Everything else on this page is PROPOSED unless it's marked as his.

## Where Luke and Lyla stand

**As of December 29, from GitHub only.** Paul, January 1: "a lot of progress is local on Lenovo". Everything this page calls built or missing gets checked against the Lenovo's report (Phase 1, first step) before anyone works on it.

- They're the December 29 figures on `lenovo/shared-cast`, made in Paul's Tripo account from written descriptions. They have 30 face controls each, so they can blink and talk ([KINSHIP](https://github.com/paulmalmquist/space_dragon/blob/lenovo/shared-cast/docs/reports/2026-12-29-floorplan/kinship.md)).
- **Luke is playable** in a private test player. He walks, runs, climbs and swings, and was refitted to look five and a half ([SPRING](https://github.com/paulmalmquist/space_dragon/blob/lenovo/shared-cast/docs/reports/2026-12-29-floorplan/spring.md)).
- **Lyla walks in story scenes only.** No code lets a player control her yet.
- **Neither walks in the combined game.** On `build/together` the Tripo family appears only in the dragon's cabin. The Hum, Playground, Arena and Town Drive still use the older stand-ins.
- No branch pushed after December 29 shows newer people. `lenovo/seated` (`68e7873b`) and the MANTLE combat work are named in receipts and aren't on GitHub.

## Phase 1 · Get Luke and Lyla into the one game

- [ ] **Push what's still on the Lenovo, and get its report** (`docs/reports/LENOVO_STATE.md` on `lenovo/state`). Nothing below starts before it. Paste:

  ```
  Push every unpushed Space Dragon branch to GitHub as its own branch, including lenovo/seated and the MANTLE and CROSSING work. Commit any unfinished work to its own branch first. Merge nothing. Leave out family photos, home footage, our address and licensed store files. Then write docs/reports/LENOVO_STATE.md on a new branch, lenovo/state, and push it: the newest branch for Luke and Lyla, for the house, for the yard and for the town, and for each house room and the yard, what is built, what is a placeholder and what is missing.
  ```

- [ ] **Merge the shared family**, or a newer one if the report names it. `lenovo/shared-cast` already contains `lenovo/floorplan` and CADENCE's crew motion, so it's one merge, not three. A trial merge on January 1 conflicts in 15 files. The [notes for three of them](quality-loop.md#log) are in the log.
- [ ] **Fix the 16 of 61 walking checks that branch fails** (`tools/unity/walk-meter/run.sh`).
- [ ] **Keep one playroom.** It was rebuilt twice from Paul's clips, on `build/together` (`ba6c9437`) and on `lenovo/seated`. Start from the merged one and take over only what it lacks.
- [ ] **Make one Windows build** from `build/together` and film Luke and Lyla walking in good light.

**Done when:** one build, made from the combined game, opens with both of them in it, and all walking checks pass.

## Phase 2 · Finish the characters

Luke and Lyla all the way first. Then Paul and Maria, because the opening is played as the two of them, and then Luna. Everyone goes through the same list.

- [ ] **Faces** from the family's photos, which Paul approved on December 28. His own goes first as the trial ([shot list](CHARACTER_PHOTO_SHOT_LIST.md)). Raw photos never go in the repo.
- [ ] **Hair** with real strands in place of sculpted clumps.
- [ ] **Skin and eyes** that hold up at arm's length.
- [ ] **Movement** that fits a five-year-old and a three-year-old: walk, run, turn, stop, sit and stand still. Paul and Maria also need to be playable on foot indoors, which neither is on GitHub yet.
- [ ] **Suits** that fit close and look like fabric, with a helmet that seals. Lyla's color is OPEN.
- [ ] **Lighter versions for distance.** People have none today, so everyone draws in full detail however far away they are.
- [ ] **A yardstick.** Film Luke beside a scanned ActorCore person in the same light ([prompt 33](astra/33-actorcore-people-on-the-lenovo.md), which Paul approved).

**Done when:** Paul says yes to a close-up, a full turn and a walking film of each person, and all five up close hold 60 frames a second on the Lenovo.

**What Luke and Lyla change in the asset search:** keep them, and stop looking for scanned children. ActorCore stays as the yardstick and as a source of townspeople. Skip the Daz test ([prompt 32](astra/32-daz-person-on-the-lenovo.md)), which could lead to an estimated $750 to $1,250 for five people.

## Phase 3 · Finish one place at a time

The house first, then the backyard and lake, then one street lot. Paul chose the house first because [his opening](https://github.com/paulmalmquist/space_dragon/blob/claude/project-thread-dg5gqn/docs/plans/OPENING_PLAYTHROUGH.md) (PR 50) is played inside it. It starts once Luke and Lyla have his yes, while Paul and Maria are being finished.

- [ ] **Paul's inventory of the house and yard** (bookmarked), in [the house page](HOUSE_LAYOUT.md#pauls-inventory-room-by-room). It starts from what the Lenovo's report says is there. No room is rebuilt before he has described it.
- [ ] **Finish the house to match**, walkable from the garage to the upstairs desk.
- [ ] **Then the backyard and lake**, from his inventory too. The photo-scan test yard ([prompt 30](astra/30-real-assets-on-the-lenovo.md)) shows first what looks real and stays fast.
- [ ] **Then one street lot**, after trying one house from the pack Paul bought at street level. It's American Suburb Top Down Pack (his December 29 notes), built to be seen from above, so close up is the risk ([pilot](https://github.com/paulmalmquist/space_dragon/blob/lenovo/shared-cast/docs/plans/AMERICAN_SUBURB_INTAKE.md)).
- [ ] **Light each place for day and evening.** The Playground is night only, which hides both the people and the place.
- [ ] **Add the small stuff** that makes a place look lived in.

**Done when:** Paul says yes to three fixed views of each place beside real reference photos, with Luke and Lyla standing in them at 60 frames a second. In the house, he also walks from the kitchen to the garage as Maria, and from the desk to the playroom as Dad.

**What waits for the house:** the backyard and lake, and the training yard with them. The street lot goes last.

## Phase 4 · The training yard

**Use Luke's Playground, not a new scene.** It's already the family's yard and lake, so finishing the backyard also finishes the training area, and training starts then without waiting for the street lot. Luke's Arena shares its hero and rendering setup, and its climbing walls, battle ring, sneaking course and sidekick move in as stations.

Paul's January 1 words bring a training area back. That replaces "an ability is made where the story needs it" in [SD-156](../decisions/2026-12-25-just-make-the-game.md) and retired item D8. It stays a place to test, reached from the family's own yard, and it isn't a menu of mini games.

The abilities are Paul's ideas. The order, the "move on" marks and anything tagged *(ours)* are PROPOSED. Nobody can lose, and nothing needs reading.

- [ ] **1. Walk, run, turn, stop and sit** · Luke, Lyla, Maria and Paul. Today: only Luke is playable. This one starts inside the house. Move on when you can play any of the four and no planted foot slides more than 2 cm.
- [ ] **2. Climb and web swing** · Luke. Today: reworked December 29 after Paul called it stiff. Move on after ten clean runs with a controller.
- [ ] **3. Helmet view and scan** · In Dad's helmet, strange marks turn into English. In Lyla's, weak spots light up and she reveals what's around. Today: neither is built on foot, and only the scan's rules are written. Move on when both answer within 0.3 s, as a picture and a sound.
- [ ] **4. First team-up** · One button calls the sidekick. Lyla marks and Luke strikes *(ours)*. Today: Dad works as a sidekick in the Arena. Move on when the partner keeps up and never blocks the way.
- [ ] **5. Block, parry and boosts** · Maria covers everyone. Today: her dome works, the parry and hand-outs aren't built. Move on when Luke gets through a hard spot because of her.
- [ ] **6. Sticky goo** · Luna. Today: it only exists in the dragon fights. Move on when it makes an enemy slip and frees something stuck *(ours: the freeing)*.
- [ ] **7. Boost, repulsors and the red blade** · Paul. Today: his hands now meet Luke's boots for the boost, the weapons are only for show. Move on when each hit lands with weight and only ever on machines.
- [ ] **8. Sneaking** · Luke. Today: works in the Arena. Move on when a player can tell they've been spotted without reading anything.
- [ ] **9. Gather, craft and build up the suits** · Everyone. Today: only the packing rules exist. Move on when two or three found things make something useful from pictures alone.
- [ ] **10. Suit flight** · Dodging, flares and the ticking clock. Today: you can fly a person out of the dragon, the rest isn't built. Move on when a loop over the lake feels good and a lock can be dodged.
- [ ] **11. Board and sabotage** · Each person's own way, pulling in to small craft, and Luna on Dad's back. Today: filmed December 28. Move on when hands stay on the plate and Paul says it feels tight.
- [ ] **12. The twins' link** · Silent talk and trading places. Today: not built. Move on when one button swaps them with no jump in the picture.
- [ ] **13. The parts race** · A rough version that uses all of it against a clock and two searchers *(ours: as the final test)*. Move on when Paul wants to play it again.

**Somewhere else:** the dragon's cockpit, cabin, repairs and shield keep training in the Dogfight, and driving and buckling stay in Town Drive. **Saved for last:** the grown-up powers, riding behind the dragon's neck, healing Evenfall and Morrow.

## Phase 5 · Back into the story

- [ ] **The opening, from New Game to five suits.** It only uses abilities 1 to 6, so it can start when those pass *(ours)*. Its new parts are the switch from Maria to Dad, Dad's three typed computer jobs and the landing heard from the kitchen. It replaces the rocket launch and the narrator's line about boxes. It waits for his read of PR 50.
- [ ] **The rest of chapter one, The Hum,** with the finished people, house and yard, played to bedtime.
- [ ] **Chapter two, The Passenger,** using only abilities that passed the yard.

**Done when:** Paul or the kids play a chapter through without help.

## What has held us back, and the fix

| What happened | What changes | It's working when |
| --- | --- | --- |
| **People look made up and move stiffly.** Paul, December 29: "Movement still robotic and not photorealistic enough." | Finish two people before five, and judge them beside a real scan | Luke and Lyla get his yes up close |
| **Places look empty.** Houses are code-made boxes, and lawns are one stretched texture ([research note](../research/2026-12-31-real-looking-assets.md)) | Finish the house before touching a second place | The house gets his yes beside a real photo |
| **Good work gets stranded.** The family waits 20 commits outside the combined game, and one room was built twice | Each Lenovo session ends with its work pushed and merged, and the next starts only then | No finished Lenovo branch waits more than a day |
| **Checks got skipped.** That branch fails 16 of 61 walking checks, and its commits skip GitHub's checks | No skipping on character or movement work | Every merge shows all walking checks passing |
| **Too many jobs at once.** The master list ranks 58, and three other pages also say what's next | This page sets the order, with two jobs open at most | Every session names the step it's on |
| **Films stand in for play.** The repo holds films and scripted runs, and no play notes from Paul or the kids | Each step ends with a build and one thing to try | Every ticked step has a note from someone who played it |
| **The Lenovo ran out of disk** during the last full build of the new family. Speed wasn't the problem: short runs held 60 frames a second at 1366 × 768 | Check free space first, and make one build per milestone. Test 1080p with five people up close early | Builds finish the first time, and that close-up holds 60 |

## How this fits with the other lists

- **This page** decides what happens next.
- **[The master list](MASTER_LIST.md)** keeps every scene's standards and measurements. Its ranked gap table stops choosing jobs until Phase 5.
- **[Order of operations](../../ORDER_OF_OPERATIONS.md)** and **[current milestone](CURRENT_MILESTONE.md)** point here.
- Dogfight, sound, house and story plans keep their detail and wait for their phase. A fix for something broken can still go in.

## Paul's calls

1. Paste the Phase 1 lines on the Lenovo.
2. Should Phase 1 start? The order is his now, and nothing merges before this yes.
3. What color is Lyla's suit? She can't be finished without it.
4. Photos for the faces, his own first.
5. Later, only if the yard needs it: a free Epic account for scanned lawns, hedges and palms.
