# A guided story in open areas, powers that grow, missions shared evenly — SD-121

**Date:** December 19, 2026 (America/New_York)  
**Authority:** CONFIRMED owner direction for the points under "Decision". The [storybook](../story/storybook/README.md) chapters, the mission rotation and the "one grown-up goes" rule are PROPOSED.  
**Work state:** documentation only. No gameplay, scene or save changed.

## Source

Owner, Space Dragon chat, December 19, 2026:

> Ok get a few chapters going with companion puzzles and combat setups. It’s somewhat of an open world environment but the narrative is guided. We can’t develop a true open world experience so tell the story linear and augment powers as they go, distribute missions amongst the family evenly. I’d like to start reading this as a story

## Decision

1. **Somewhat open-world environments, with a guided narrative.** The game is not a true open world. The story is told linearly.
2. **Powers are augmented as the family goes.** This refines SD-016 and SD-114: mechanical additions on Earth, then one element per freed world.
3. **Missions are distributed evenly among the family.**
4. **The story is written to be read as a story,** in chapters, each with companion puzzles and combat setups.

## Proposed in the storybook

- **Open areas, one road through them:**
  - each chapter has an open area with optional finds, and one guided path;
  - home is the hub, and each module changes it.
- **Rotation:**
  - every family member leads one mission per round and is the sidekick on one;
  - parties of three at most;
  - one grown-up goes and one stays at the planning station, so no child is on a mission or at home without a parent.
- **Act I order:** preschool, Luke's school, warehouse store, grocery, big-box store, rocket test site, across the street, the answer.
- **Six chapters written:**
  - The Hum;
  - Space Blocks (Luna);
  - Rooftop Stars (Luke);
  - Heavy Haul (Paul);
  - The Passenger (Maria);
  - Parking Lot Chase (Lyla).

## What it supersedes

| Earlier guidance | Now |
| --- | --- |
| Act I missions 2–5 could be played in any order ([Act I refinements](../story/ACT_I_CRITIQUE_AND_REFINEMENTS.md); the [combat system](../gameplay/COMBAT_SYSTEM.md) already deferred to the campaign structure) | The story is linear. The proposed fixed order is listed above. |
| Featured cast in the mission scripts: M2 Luke; M3 Paul; M4 Maria; M5 Luke and Luna | PROPOSED rebalanced parties in the [storybook](../story/storybook/README.md#who-goes-on-each-mission). M5 becomes Lyla's mission with Paul. The scripts stay as build references until they're revised. |
| The treatment's line in which the Core answers "It's what your world makes when it wants to be brave" in the backyard | The Core can't speak until the first module is installed ([install parties](../story/scripts/A1-05_INSTALL_PARTIES.md)), so Paul says it instead: "It made us what we'd build, if we had to be brave." |

**Still binding:**

- the campaign counts and the party cap of three;
- nobody is hurt, there is no fail state, and enemies are machines that power down;
- real animals are never targets;
- schools, stores and workplaces are fictionalized, with no other children present at the schools;
- nothing requires reading while moving;
- no voice cloning or likeness generation.

## Update — a shared moment in every mission (SD-126)

**Owner, same chat, December 19:**

> Ok so if we are driving at this ending or ending dynamic, make sure each mission hammers home an experience that’s shared between the family or members that resonates with the audience and builds their character to the audience/player

**CONFIRMED:** every mission hammers home one experience shared between family members or the whole family, one that resonates with the audience and builds character toward the ending.

**PROPOSED** in [family arcs](../story/FAMILY_ARCS.md):

- **Arcs for all five.** Paul goes from carrying everyone to being carried. Maria goes from holding them close to letting go. Luke goes from wanting to be big to carrying others. Luna goes from "I do it myself" to "in here." Lyla goes from asking "why?" to keeping what matters.
- **Each moment becomes a keepsake,** one of Lyla's archive cards. The ending's flip-book is built from the keepsakes each family actually played.
- **Act I's nine moments are named,** with a keepsake *ding* added to each chapter's prose and two rows added to each Play it box.
- **A five-question checklist** is set for writing new missions.

## Next

- The owner reads the chapters and reacts.
- Then write chapters 7–9 (Countdown, Across the Street, The Answer).
- Revise the mission scripts' party notes to match the rotation once it's approved.

## Verification

Documentation checks only: `python3 tools/check_foundation.py`, the unit tests, `python3 tools/verify_family_references.py` and a local Markdown link and anchor check. Gameplay is NOT TESTED by this decision.
