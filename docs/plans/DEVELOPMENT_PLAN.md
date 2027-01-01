# Space Dragon plan: characters and places first, then a training yard

**January 1, 2027 · SD-209 · PROPOSED, waiting for Paul's review.** Agents follow this once he approves it. Until then it changes nothing. The same plan is in a Claude Doc that Paul reads and comments on.

Luke and Lyla get finished first, walking down one finished stretch of street. Then the house, because the opening is played inside it. Then the backyard, which becomes the training yard where abilities arrive one at a time, and each one is played before the next starts.

## What Paul asked for (CONFIRMED, January 1, 2027)

> Ok we need a revised checklist and development plan now that my freestyle ideation has given us something to work with.
>
> I've gotten Lyla and Luke 3D modeled and performing basic walking. My instinct is to proceed incrementally with the implied capabilities based on my story ideation and step through them in a training area as we go. But first and foremost, character design and environment design should take precedence.

Asked where those models came from, he said "Lenovo work". Asked whether the house should go ahead of the backyard, he said "Move the house first". Later that day he set the next Lenovo work himself: "perfecting the town from town drive and getting that photo realistic along with motion from Luke and Lyla". Everything else on this page is PROPOSED unless it's marked as his.

## Where Luke and Lyla stand

Read from [the Lenovo's report](https://github.com/paulmalmquist/space_dragon/blob/lenovo/state/docs/reports/LENOVO_STATE.md) and its branches on January 1.

- **The newest pair is Paul's Daz Genesis 9 work**, reshaped in Blender on `art/people-first` (Luke `4e44796a`, Lyla `f170012a`, [notes](https://github.com/paulmalmquist/space_dragon/blob/art/people-first/docs/reports/2026-12-29-floorplan/portraits.md)). Each has a 5-second walking clip with blinks, glances and a smile.
- **It isn't in the game.** The clips are Blender renders at about 3 seconds a frame, with 81,652 hair strands on Lyla and 121,612 on Luke. The models and clips are only on the Lenovo. Paul hasn't approved a likeness.
- **The playable pair is older**: the Tripo figures from December 29. Luke walks, runs, climbs and swings. Lyla only walks in story scenes, and no code lets a player control her yet.

## Phase 1 · Luke and Lyla on one finished street

The first four are the Lenovo's (code word SIDEWALK, branch `lenovo/sidewalk` from `lenovo/veranda`, not pushed yet on January 1). The last two can run in the cloud at the same time, once Paul says yes.

- [ ] **One stretch of 6 to 8 Town Drive lots that looks like a photo**, from the sidewalk and from the van. Of the 83 houses, 60 are still the old models ([VERANDA](https://github.com/paulmalmquist/space_dragon/blob/lenovo/veranda/docs/reports/2026-12-30-veranda.md)). The other 23 use the pack Paul bought, American Suburb Top Down Pack.
- [ ] **The Daz Luke and Lyla in real time in Unity:** skin and eyes that hold up at 1.5 m, hair cards or a light strand version, one rig the game's shared movement can drive, and lighter versions for distance.
- [ ] **Captured movement fitted to their size.** Luke is quick and athletic, and Lyla watches everything.
- [ ] **A side-by-side with the Tripo pair.** If the Daz faces or hair look worse in Unity, the Tripo pair stays in the game with the new movement until that's fixed.
- [ ] **Combine the Lenovo's newest game into `build/together`.** `lenovo/horizon` holds the fight, cabin, house and yard work (21 files conflict in a trial merge). Add SPRING from `lenovo/shared-cast` and the town from `lenovo/veranda`. What comes from `art/people-first` is listed below. Keep one playroom: start from `ba6c9437` and take over what SEATED has that it lacks.
- [ ] **Get the walking checks running.** On HORIZON `tools/unity/walk-meter/run.sh` doesn't compile (tried January 1), because the scene code now uses Unity calls its stand-ins lack. An earlier note had 16 of 61 failing on `lenovo/shared-cast`.

**From `art/people-first`, bring** `tools/asset-review`, its notes, Paul's words in the inbox, and the removal of Launch and Relay, which he asked for on December 30. **Leave out** its pause on building, which he has since lifted for SIDEWALK, and its changes to the milestone and status pages. The solo arena he asked for belongs to Phase 4. The `lenovo/*-player` and `lenovo/save-*` branches are built players and older saved work, so nothing merges from them unless a step needs it.

**Done when:** Paul walks down that stretch as Luke, switches to Lyla, and says yes to how they look and move, at 60 frames a second.

## Phase 2 · Finish the characters

Luke and Lyla all the way first. Then Paul and Maria, because the opening is played as the two of them, and then Luna. Everyone goes through the same list.

- [ ] **Faces** from the family's photos, which stay on the Lenovo and never go in the repo. Luke and Lyla are fitted, and Paul's own is there for when he's ready. The girls share one face, and pigtails tell them apart (his call, December 31).
- [ ] **Hair** with real strands in place of sculpted clumps.
- [ ] **Skin and eyes** that hold up at arm's length.
- [ ] **Movement** that fits a five-year-old and a three-year-old: walk, run, turn, stop, sit and stand still. All five need to be playable on foot, because the opening now plays each of them.
- [ ] **Suits** that fit close and look like fabric, with a helmet that seals. Paul sees each person in everyday clothes and suited up. Lyla's color is OPEN.
- [ ] **Lighter versions for distance.** People have none today, so everyone draws in full detail however far away they are.
- [ ] **A yardstick.** Film Luke beside a scanned ActorCore person in the same light ([prompt 33](astra/33-actorcore-people-on-the-lenovo.md), which Paul approved).

**Done when:** Paul says yes to a close-up, a full turn and a walking film of each person, and all five up close hold 60 frames a second on the Lenovo.

**What Daz costs:** the base figure is free, and [its page](https://www.daz3d.com/genesis-9-starter-essentials) lists a $50 interactive license, which Daz requires [for use in a game](https://www.daz3d.com/interactive-license-info). Buy it only once the Unity versions look right, and only Paul buys. Anything else from Daz needs its own. This replaces the earlier advice to skip Daz. ActorCore stays as the yardstick and for townspeople.

## Phase 3 · Finish one place at a time

The house first, then the backyard and lake, then the classrooms, then the rest of the street. Paul chose the house first because [his opening](https://github.com/paulmalmquist/space_dragon/blob/claude/project-thread-dg5gqn/docs/plans/OPENING_PLAYTHROUGH.md) (PR 50) is played inside it. It starts once Luke and Lyla have his yes, while Paul and Maria are being finished.

- [ ] **Paul's inventory of the house and yard** (bookmarked), in [the house page](HOUSE_LAYOUT.md#pauls-inventory-room-by-room). It starts from what the Lenovo's report says is there. No room is rebuilt before he has described it.
- [ ] **Finish the house to match**, walkable from the garage to the upstairs desk.
- [ ] **Then the backyard and lake**, from his inventory too. The photo-scan test yard ([prompt 30](astra/30-real-assets-on-the-lenovo.md)) shows first what looks real and stays fast.
- [ ] **Then the two classrooms.** Playing the kids in class is Paul's. Luke's school yard with a tree to climb, two teachers and about eight classmates are PROPOSED in PR 50.
- [ ] **Then the rest of the street**, using what worked on the first stretch.
- [ ] **Light each place for day and evening.** The Playground is night only, which hides both the people and the place.
- [ ] **Add the small stuff** that makes a place look lived in.

**Done when:** Paul says yes to three fixed views of each place beside real reference photos, with Luke and Lyla standing in them at 60 frames a second. In the house, he also walks from the kitchen to the garage as Maria, and from the desk to the playroom as Dad.

**What waits for the house:** the backyard and lake, and the training yard with them. The rest of the street goes last.

## Phase 4 · The training yard

**Use Luke's Playground, not a new scene.** It's already the family's yard and lake, so finishing the backyard also finishes the training area, and training starts then without waiting for the rest of the street. Luke's Arena moves in the way Paul asked on December 30: "a general arena where you choose a person and we can just see what they are able to do", with no parents helping.

Paul's January 1 words bring a training area back. That replaces "an ability is made where the story needs it" in [SD-156](../decisions/2026-12-25-just-make-the-game.md) and retired item D8. It stays a place to test, reached from the family's own yard, and it isn't a menu of mini games.

The abilities are Paul's ideas. The order, the "move on" marks and anything tagged *(ours)* are PROPOSED. Nobody can lose, because an empty suit takes everyone back to the dragon (his, January 1). Nothing needs reading.

- [ ] **1. Walk, run, turn, stop and sit** · Everyone. Today: only Luke is playable. This one starts on the finished street, then the house. Move on when you can play any of the five and no planted foot slides more than 2 cm.
- [ ] **2. Climb and web swing** · Luke. Today: reworked December 29 after Paul called it stiff. Move on after ten clean runs with a controller.
- [ ] **3. Helmet view and scan** · In Dad's helmet, strange marks turn into English. In Lyla's, weak spots light up and she reveals what's around. Today: neither is built on foot, and only the scan's rules are written. Move on when both answer within 0.3 s, as a picture and a sound.
- [ ] **4. First team-up** · One button calls the sidekick. Lyla marks and Luke strikes *(ours)*. Today: the partner button only works with Dad. The arena is now one person at a time, so team-ups train in the yard. Move on when the partner keeps up and never blocks the way.
- [ ] **5. Block, parry and boosts** · Maria covers everyone. Today: her dome works, the parry and hand-outs aren't built. Move on when Luke gets through a hard spot because of her.
- [ ] **6. Sticky goo** · Luna. Today: it only exists in the dragon fights. Move on when it makes an enemy slip and frees something stuck *(ours: the freeing)*.
- [ ] **7. Boost, repulsors and the red blade** · Paul. Today: his hands now meet Luke's boots for the boost, the weapons are only for show. Move on when each hit lands with weight and only ever on machines.
- [ ] **8. Sneaking** · Luke. Today: works in the Arena. Move on when a player can tell they've been spotted without reading anything.
- [ ] **9. Gather, craft and build up the suits** · Everyone. Today: only the packing rules exist. Move on when two or three found things make something useful from pictures alone.
- [ ] **10. Suit flight** · Dodging, flares and the ticking clock. Today: you can fly a person out of the dragon, the rest isn't built. Move on when a loop over the lake feels good and a lock can be dodged.
- [ ] **11. Board and sabotage** · Each person's own way, pulling in to small craft, and Luna on Dad's back. Today: filmed December 28. Move on when hands stay on the plate and Paul says it feels tight.
- [ ] **12. The twins' link** · Silent talk, trading places, then Hand-off, Echo and Borrow ([PR 51](https://github.com/paulmalmquist/space_dragon/blob/story/twins-swap/docs/project/IDEA_LEDGER.md)). Today: not built. Later in the game they trade places by themselves. Move on when no swap makes the picture jump.
- [ ] **13. The parts race** · A rough version that uses all of it against a clock and two searchers *(ours: as the final test)*. Move on when Paul wants to play it again.

**Somewhere else:** the dragon's cockpit, cabin, repairs and shield keep training in the Dogfight, and driving and buckling stay in Town Drive. **Saved for last:** the grown-up powers, Lyla's blade, riding behind the dragon's neck, healing the dragon and the final boss. The dragon and the boss are getting new names.

## Phase 5 · Back into the story

- [ ] **The opening, from New Game to five suits.** It only uses abilities 1 to 6, so it can start when those pass *(ours)*. Its new parts are the switches from Maria to the kids in class and then to Dad, Dad's three typed computer jobs and the landing heard from the kitchen. It replaces the rocket launch and the narrator's line about boxes. It waits for his read of PR 50.
- [ ] **The rest of chapter one, The Hum,** with the finished people, house and yard, played to bedtime.
- [ ] **Chapter two, The Passenger,** using only abilities that passed the yard.

**Done when:** Paul or the kids play a chapter through without help.

## What has held us back, and the fix

| What happened | What changes | It's working when |
| --- | --- | --- |
| **People look made up and move stiffly.** Paul, December 29: "Movement still robotic and not photorealistic enough." | Finish two people before five, use captured movement, and judge them beside a real scan | Luke and Lyla get his yes up close |
| **Places look empty.** Houses are code-made boxes, and lawns are one stretched texture ([research note](../research/2026-12-31-real-looking-assets.md)) | Finish one stretch of street before widening | That stretch gets his yes beside a real photo |
| **Good work gets stranded.** Until January 1, 42 Lenovo branches weren't saved on GitHub, and one room was built twice | Each Lenovo session ends with its work pushed and merged, and the next starts only then | No finished Lenovo branch waits more than a day |
| **Checks got skipped.** The Lenovo's newest game changed enough that the walking checks no longer compile, and its commits skip GitHub's checks | No skipping on character or movement work | Every merge shows all walking checks passing |
| **Too many jobs at once.** The master list ranks 58, and three other pages also say what's next | This page sets the order, with two jobs open at most | Every session names the step it's on |
| **Films stand in for play.** The repo holds films and scripted runs, and no play notes from Paul or the kids | Each step ends with a build and one thing to try | Every ticked step has a note from someone who played it |
| **The Lenovo ran out of disk** during the last full build of the new family. Speed wasn't the problem: short runs held 60 frames a second at 1366 × 768 | Check free space first, and make one build per milestone. Test 1080p with five people up close early | Builds finish the first time, and that close-up holds 60 |

## How this fits with the other lists

- **This page** decides what happens next.
- **[The master list](MASTER_LIST.md)** keeps every scene's standards and measurements. Its ranked gap table stops choosing jobs until Phase 5.
- **[Order of operations](../../ORDER_OF_OPERATIONS.md)** and **[current milestone](CURRENT_MILESTONE.md)** point here.
- Dogfight, sound, house and story plans keep their detail and wait for their phase. A fix for something broken can still go in.

## Paul's calls

1. Should the Lenovo's newest game be combined while SIDEWALK runs? Nothing merges before this yes.
2. What color is Lyla's suit? She can't be finished without it.
3. Daz's $50 game license, once Luke and Lyla look right in Unity.
4. Later, only if the yard needs it: a free Epic account for scanned lawns, hedges and palms.
