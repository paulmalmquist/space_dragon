# Campaign structure — Earth, four planets, then Viera

**Updated:** December 19, 2026 · **Tracking:** SD-034 (mission party), SD-035 (campaign), SD-114 (secret Earth act and world-by-world powers).

**CONFIRMED structure:** Earth equips the family and builds the dragon. The dragon then carries them through four planets with five missions each, followed by the fifth and final planet, Viera, with five missions. The family moves to Viera. There are **25 off-Earth missions**, plus the Earth opening whose mission count is **OPEN**.

**CONFIRMED secret act (SD-114):** after the Viera settlement and the credits, a hidden act takes the family back to Earth to undo the machine colonization there. Viera remains their home, and the 25 off-Earth missions are unchanged. The act's mission count is **OPEN**; five slots, `E2-M1` to `E2-M5`, are **PROPOSED** in [the machine-god treatment](MACHINE_GOD_AND_ELEMENTAL_SUITS.md#6-the-secret-act--earthrise-working-title).

**CONFIRMED world purpose (SD-114, SD-115):** Morrow mechanizes worlds to understand what he lacks, such as empathy and spirituality. Each planet is an attempt to undo his machine colonization of that world, and the suits gain that world's powers, elemental and magical, after starting mechanical on Earth. The element for each world is PROPOSED in [the treatment](MACHINE_GOD_AND_ELEMENTAL_SUITS.md#5-each-world-undo-the-colonization-learn-the-world).

**CONFIRMED mission party:** at most **three family members** in a mission. The player directly controls one; one autonomous sidekick has a sidekick button. An optional third autonomous support member is a **PROPOSED interpretation**, not a confirmed additional button or control scheme.

This file and [the owner decision](../decisions/2026-10-30-campaign-and-mission-party.md) own these constraints when older treatments differ. Names, mission content and lore remain at their individual authority levels. The current room/yard prototype does not implement the campaign or sidekick system; [project status](../project/STATUS.md) owns actual implementation evidence.

## The story spine

| Act | Confirmed outcome | Count and boundary |
| --- | --- | --- |
| I — Earth | Begin at the living-room computer, receive the backyard equipment and suits, recover parts and assemble the existing dragon design, then choose to answer the SOS. | Earth mission count is OPEN. Earth is the opening, outside the five-planet off-Earth count. |
| II — Four planets | Travel by dragon, explore each planet through five missions, and continue along the linear route. Dogfights interrupt travel. | Four planets × five missions = 20 missions. |
| III — Viera | Reach the fifth and final planet, complete five missions, and establish the family's new home there. | Five Viera missions. `V1-M5` ends with the family settling on Viera. |
| Secret — Earth | After the credits, the twist: the SOS listed other worlds, and Earth was secretly threatened too (SD-120). The family flies home to find that an unnamed amount of time has passed. The choice is to save Earth and lose the kids' childhood, or stay in the Quiet and slowly succumb to the machine god. They free Earth from the last of Morrow's machines: Mom and Dad refuse the temptation to keep the kids the same age, let time pass, and the kids grow into their adult selves (SD-119). The game has multiple endings (SD-123). PROPOSED: a last fight played as the grown kids, then their choice between Let Them Grow and The Long Way, in which time returns to the kids being 3 and 5. Both end with the family home on Viera. | Hidden until the credits. Count OPEN; `E2-M1` to `E2-M5` PROPOSED. Outside the 25 off-Earth slots. |

The rescue equipment was deliberately sent and reached this family accidentally. They were not preselected and did not invent the dragon. The adventure explores planets in other universes; the original SOS still comes from another universe. Universe crossing remains distinct from ordinary fast flight. Exact assignments of planets to universes and additional crossing points are **OPEN**. A planet is not automatically a separate universe.

The route remains linear: finish a planet's five missions, travel onward, then enter the next planet's sequence. Travel may contain dogfights and other already proposed flight encounters. **PROPOSED count handling:** between-planet dogfights are travel encounters and do not automatically replace one of the five planet missions. A later design must explicitly identify a flight encounter as a numbered mission before counting it that way.

## The 25 stable mission slots

These are planning IDs, not existing runtime checkpoints or learning-challenge IDs. Keep the IDs stable when titles and planet names are selected. Every slot's mission content is **OPEN**; the final settlement outcome is confirmed.

| Planet | Name authority | Mission 1 | Mission 2 | Mission 3 | Mission 4 | Mission 5 |
| --- | --- | --- | --- | --- | --- | --- |
| First | **PROPOSED:** Market Moon | `P1-M1` — OPEN | `P1-M2` — OPEN | `P1-M3` — OPEN | `P1-M4` — OPEN | `P1-M5` — OPEN |
| Second | **PROPOSED:** Hatchery | `P2-M1` — OPEN | `P2-M2` — OPEN | `P2-M3` — OPEN | `P2-M4` — OPEN | `P2-M5` — OPEN |
| Third | **PROPOSED:** Climbing Spires | `P3-M1` — OPEN | `P3-M2` — OPEN | `P3-M3` — OPEN | `P3-M4` — OPEN | `P3-M5` — OPEN |
| Fourth | **PROPOSED:** Forge Ring | `P4-M1` — OPEN | `P4-M2` — OPEN | `P4-M3` — OPEN | `P4-M4` — OPEN | `P4-M5` — OPEN |
| Fifth and final | **CONFIRMED:** Viera | `V1-M1` — OPEN | `V1-M2` — OPEN | `V1-M3` — OPEN | `V1-M4` — OPEN | `V1-M5` — settlement; mission details OPEN |

Market, Hatchery, Spires and Forge are the current [Act II treatment's](archive/ACT_II_ANSWER_THE_CALL.md) proposed names/order, not newly confirmed destinations. The [Act III treatment](archive/ACT_III_THE_ROAD_TO_VIERA.md) supplies Viera ideas to adapt into its five slots. Existing script scene IDs remain references to draft scenes; do not assume one old scene equals one new mission.

**Optional planning aid — PROPOSED:** vary a planet's five slots around arrival/discovery, exploration/learning, suit-assisted traversal, a rescue/action challenge and a local payoff. This is a flexible way to distribute existing ideas, not five mandatory activity types or 25 approved quest outlines. Viera's fifth slot closes with settlement rather than departure to another planet.

## The mission party

Paul, Maria, Luke, Luna and Lyla remain the five-person family cast. The active mission roster contains at most three of them; the cap does not remove anyone from the campaign or from the family's move to Viera.

| Role | Authority | Boundary |
| --- | --- | --- |
| Controlled member | CONFIRMED | Exactly one family member receives direct player control at a time. |
| Sidekick | CONFIRMED | Largely autonomous, with one sidekick button for the player's request. Exact assistance and button mapping are OPEN. |
| Third member, if used | PROPOSED interpretation | Autonomous support within the three-member cap. No extra support button is confirmed. |

Do not require all five family members to perform a playable puzzle, combo or rescue in one mission. Adapt older five-suit set pieces to the selected roster; preserve everyone's story importance across missions. Party selection, swaps, support behavior and where nonactive family members are staged remain **OPEN**. The cap is not an authorization to invent a forced split-party system or leave a child alone in a sad/scary sequence.

**One exception (CONFIRMED, December 28, [SD-173](../decisions/2026-12-28-finale-against-morrow.md)):** the final fight against Morrow in the secret act has all five, as adults. The rescue just before it, where the grown kids free their parents, stays within the cap.

**Why the kids go (CONFIRMED, SD-133, SD-138):** left with nothing to do around the dragon ship, the kids unplug and mess with everything, and they need to explore, so the parents put them to use. At first they're a handful; given direction, they're helpful. PROPOSED: **every kid gets a job**, on a mission or aboard. This answers part of the staging question above: family members not on the mission wait at the planning station (Act I) or aboard the dragon with a job, such as the planning station, the radio, the lookout screen or the bell. It starts right after the first mission (SD-138). Those jobs are story beats and radio lines, never playable stations. A [sidekick note](../decisions/2026-12-20-kids-go-on-missions.md#sidekick-note-proposed-unscheduled) proposes, unscheduled, how a curious kid sidekick and the sidekick button could express this.

**Gathering walks (SD-144):** aboard the ship, Mom and the kids combine what they find on each planet into food and power-ups. The gentle, low-drama walks that gather it are PROPOSED as optional outings outside each world's five slots, like travel dogfights, so the counts here don't change. Whether one of the five should be a gentle walk instead is OPEN ([decision](../decisions/2026-12-20-the-galley-and-gathering-walks.md)).

Dragon flight retains **one pilot and no crew-role minigames**. Do not use flight, a cinematic or a background contributor as an undocumented exception to the mission cap. Review the staging of existing full-family scenes when adapting them.

Learner identity, selected avatar and action assistance remain separate under [the interaction contracts](../gameplay/INTERACTION_CONTRACTS.md) and [learning rules](../learning/LEARNING_RULES.md). A sidekick's help cannot fabricate independent learning mastery, and repeated assistance cannot duplicate a story reward. Autonomous companions do not require multiplayer or a backend.

## Reconcile older drafts without adding planets

- The six-world/Stillheart [source proposal](PLANET_MISSIONS_AND_SOS_COMPOSITION.md) remains preserved as an input. Its extra worlds, selectable middle group and ending do not override the confirmed five-planet route and Viera settlement.
- Whisperwood and Tideglass can be considered as settings or mission ideas within the fixed slots. That reuse is **PROPOSED** and does not create a sixth planet.
- The Waystation, Drift, additional beacons and similar [overview](archive/ACTS_II_III_THE_ROAD_TO_VIERA.md) settings can become mission locations or travel encounters if useful. They do not automatically become additional campaign planets.
- Earlier one-set-piece-per-world scripts need expansion or redistribution into five mission slots each. Existing five-family-member interactions need adaptation to the party cap; they do not receive an automatic exception.
- Earlier finale/coda language that makes Earth the family's final home is superseded by moving to Viera. The return to Earth is now the secret act after the settlement (SD-114); Earth is visited, not moved back to.

No new canon mission, named character assignment, power or lore explanation follows merely from giving it a slot.

## Continue from a fresh chat

Read this file, [the decision](../decisions/2026-10-30-campaign-and-mission-party.md), [status](../project/STATUS.md), [the idea inbox](../../ideas/INBOX.md) and [the current milestone](../plans/CURRENT_MILESTONE.md). Preserve the fixed counts, linear route, Viera settlement and party cap while routing new ideas into the existing slots.

Story order is not implementation order. Select one authorized increment, record its roster and slot when relevant, then update its state/save rules and evidence. The 25 slots are a campaign plan, not a claim that those missions, planets, sidekick controls or final art have been built.
