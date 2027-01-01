# Scripts

**Current campaign contract (October 30):** [the canonical structure](../CAMPAIGN_STRUCTURE.md) fixes 25 off-Earth mission slots: five missions on each of four exploration planets, then five on Viera ending in relocation. Script scene IDs below are beat references, not one-to-one mission IDs. Every mission must respect the three-family-member cap, one controlled leader and one mostly autonomous sidekick/button. Existing full-family sequences and planet-sized set pieces need adaptation into those slots before implementation; they are not exceptions or a completed 25-mission script set.

Draft production scripts: dialogue, music and sound cues, interactions with hint ladders, state changes and checkpoints. All **PROPOSED**. See the [story index](../README.md) for status and placeholder names.

**Order update (October 29–30, 2026):** the story is linear by [owner decision](../../decisions/2026-10-29-three-acts-linear-and-viera.md), in three acts. The proposed fixed order follows the table numbering. Count-based beats (install count, dragons awake) still work in a fixed order. On October 30 the Silent Center and Encore and Home scripts moved to Act III on Viera and were renamed; Act II now ends with A2-07 The Temptation.

## Act I, in play order

| # | Script | Covers | Order |
| --- | --- | --- | --- |
| 1 | [A1-00 First Contact](A1-00_FIRST_CONTACT.md) | Living room → backyard → five suits → Five Together → town map → bedtime. Marks the SD-M1 beats. | Fixed |
| 1R | [A1-00R The Hum, Day 1, revised](A1-00R_THE_HUM_DAY_1_REVISED.md) | PROPOSED (SD-189): the boom, Dad alone, the call, a gold scout over the yard, why home isn't safe, and the yes. Waits for Paul's read | Replaces parts of 1 |
| 2 | [Mission 1: Space Blocks](A1-04-M1_SPACE_BLOCKS.md) | The preschool: shape matching, the robot iguana, the first alley-oop, Builder Bugs | Fixed (1st install) |
| 3 | [Mission 2: Rooftop Stars](A1-04-M2_ROOFTOP_STARS.md) | Luke's school (outside only): trail flags, the climb, the fading star | Fixed (2nd; was any order) |
| 4 | [Mission 3: Heavy Haul](A1-04-M3_HEAVY_HAUL.md) | The warehouse store: the pallet-ramp puzzle, power cells, Mow-Bot, cart race | Fixed (3rd; was any order) |
| 5 | [Mission 4: The Passenger](A1-04-M4_THE_PASSENGER.md) | The grocery: sorting, hide-and-seek, the passenger, flamingo decoys | Fixed (4th; was any order) |
| 6 | [Mission 5: Parking Lot Chase](A1-04-M5_PARKING_LOT_CHASE.md) | The big-box store: pure action, mosquito drones, Tiny Launch, the symbol inside the iguana | Fixed (5th; was any order) |
| 7 | [Mission 6: Countdown](A1-04-M6_COUNTDOWN.md) | The fictional rocket facility: the test sequence, the countdown reaching zero, the Armored Alligator | Always 6th |
| — | [Install parties](A1-05_INSTALL_PARTIES.md) | Shared, by **install count**: the SOS layers, Core vocabulary, the baker gag, the neighbor's escalation | Used by every mission |
| 8 | [A1-06b Across the Street](A1-06B_ACROSS_THE_STREET.md) | The Bridge: the backyard boss, then empathy, and the march becomes a waltz | Fixed |
| 9 | [A1-07 The Answer](A1-07_THE_ANSWER.md) | Assembly, first flight and the send-off dogfight, the full message, the decision, liftoff | Fixed |

## Act II, in play order

**Archived December 21, 2026:** the Act II and III script drafts below were moved to the [story archive](../archive/README.md). They still have the stowaway and gold copies. Until new scripts are written, the current Act II and III story is in the [whole story, front to back](../SPACE_DRAGON_FRONT_TO_BACK.md) and the [Market Moon plan](../worlds/P1_MARKET_MOON.md).

These revised scripts follow the confirmed linear structure: four proposed Act II restoration worlds lead to the Forge Ring, then Act III continues to Viera and the Rest Garden. The retained [planet-missions source](../PLANET_MISSIONS_AND_SOS_COMPOSITION.md) has candidate extra worlds and different prerequisites; its selectable order is superseded. Composition is partly incorporated, but its full six-world route/constellation is not implemented or adopted wholesale. Consult [the reconciliation receipt](../../reports/2026-10-29-planet-missions-filing.md) before adding campaign state/checkpoints.

| # | Script | Covers | Order |
| --- | --- | --- | --- |
| 1 | [A2-00 The Crossing](../archive/scripts/A2-00_THE_CROSSING.md) | Flight out, light speed, the crossing, the stowaway, arrival in the Quiet and Morrow's gold line, meeting the Caller ("How can we understand you?" "The suits."), the star map and lane books, **the Old Song**, the Caller's first voyage | ARCHIVED; see [chapter 10](../storybook/CH10_THE_CROSSING.md) |
| 2 | [A2-03 Waking the Worlds](../archive/scripts/A2-03_WAKING_THE_WORLDS.md) | Market Moon, Hatchery (the passenger's reunion), Climbing Spires (**Morrow's voice**), Forge Ring (his name on the blueprints, the Sweeper's rewritten rule, Song-breath), waking beats by **dragons-awake count**, and **A2-07 The Temptation**, the Act II ending | ARCHIVED |
| — | Lane levels between worlds | The Gravel Run, the Fog, hatchling escort and Shardstorm, the Sweeper Picket | Drafted in the [overview](../archive/ACTS_II_III_THE_ROAD_TO_VIERA.md); not scripted yet |

## Act III, in play order

| # | Script | Covers | Order |
| --- | --- | --- | --- |
| — | A3-00 to A3-03 | The Snag Net, the Waystation, the Drift, the Battle of the Mooring Ring | Drafted in [Act III](../archive/ACT_III_THE_ROAD_TO_VIERA.md); not scripted yet |
| 1 | [A3-04 The Rest Garden](../archive/scripts/A3-04_THE_REST_GARDEN.md) | Landfall (Morrow calls the dragon *brother*), Farport on foot with the Farport upgrades and Morrow's gaze, then **Listen → Shelter → Heartnote** in the Rest Garden with Morrow, the neighbor's turn and the Bridge returned | ARCHIVED |
| 2 | [A3-09 The Final Landing](../archive/scripts/A3-09_THE_FINAL_LANDING.md) | Your Own Note (powers and synth voices), the Great Launch and **the Last Hold** against Morrow, the Lodestar, formation home, lane books, the dragon chooses, the Bridge and the lane home, "Hold them," the post-credits block party, the post-game | ARCHIVED |

## Learning challenges in Act I

| ID | Mission | Skill | Notes |
| --- | --- | --- | --- |
| `a1m1_space_blocks_v1` | 1 | `shape_matching` (proposed ID) | |
| `a1m2_trail_flags_v1` | 2 | `picture_matching` (proposed ID). `letter_matching` is an optional setting. | |
| `a1m3_power_cells_v1` | 3 | `counting_objects` (proposed ID) | |
| `a1m4_produce_sort_v1` | 4 | `category_sorting` (proposed ID) | |
| — | 5 | None | A pure-action mission, by design |
| — | 6 | None graded | Countdown participation only |

**Act II:** `a2w1_stall_letters_v1` (`letter_matching`), `a2w2_count_hatchlings_v1` (`counting_objects`) and `a2w3_resonator_pattern_v1` (`pattern_repeat`, a proposed ID). The Forge Ring has none, by design. The English word cards from waking beats (HELLO, FRIEND, HOME, REST) are optional `letter_matching` and `word_decoding` practice.

**Act III:** Dock Match (`shape_matching`), Count Them Home (`counting_objects`), Pattern Fit (`pattern_repeat`) and The Big Board (`letter_matching`, matching only), as drafted in [Act III](../archive/ACT_III_THE_ROAD_TO_VIERA.md) §7. Challenge IDs are not assigned yet.

The [curriculum puzzle plan](../../learning/CURRICULUM_PUZZLE_PLAN.md) proposes a numbers-and-letters track and a math-and-reading track for each of these stops, as `_v2` versions.

Proposed skill IDs need parent/educator review before any claims about learning, per the [learning rules](../../learning/LEARNING_RULES.md). Every challenge has an assisted path that gives the identical story reward.

## Conventions

- Tags: **[CINE] [PLAY] [HINT] [MUSIC] [SFX] [STATE] [SAVE]**.
- Lines marked ★ are canon draft dialogue from [Act I](../ACT_I_BUILD_THE_DRAGON.md).
- No line requires reading, and every line is a placeholder for voice casting, with no cloning.
