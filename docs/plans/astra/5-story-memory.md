# 5. The story's memory

**Retired December 27 (master list D13):** done. Don't run this prompt. Kept in place as history, because the generated checklist links some of these files.

**Run this in the cloud.** Branch: `build/campaign-memory`. The [shared rules](README.md#rules-every-prompt-shares) apply.

## The goal

Build the campaign core from Phase 1 of [the handoff](../STORY_TO_BUILD_HANDOFF.md), plus one thing the handoff missed: the save remembers what *this* family did, so later worlds and the endings can use it.

Paul sending you this is his OK to start Phase 1 before the play gate. It's rules only. Don't touch a scene.

## Read first

- The handoff: component 1 and Phase 1.
- [The plan](../STORY_AND_LEVEL_TESTS.md), sections 2 and 3: the ideas this has to be ready for. They're proposals, so store facts and keep the story text out.
- [Architecture](../../engineering/ARCHITECTURE.md), [interaction contracts](../../gameplay/INTERACTION_CONTRACTS.md) and [family arcs](../../story/FAMILY_ARCS.md).

## What it remembers, on top of the handoff's list

- What the family showed Morrow on each world. His copies on the next world come from it.
- Each Offer: refused, taken, or taken and later done by hand.
- Promises made and kept.
- The egg they carried, and how.
- How this player tends to move, dodge and choose, for the Forge's machine to learn from.
- Each keepsake card, with the real date it was earned.
- The real date the save began. The secret act may be opened years from now, and the game should know how long it's really been.

These are facts about a save, not a record of a child. The dragon's own help is never stored as an Offer and never shown back as a score. Everything stays on this computer.

## Done looks like

- `SpaceDragon.Campaign.Core` has no `UnityEngine` reference and is tested with `dotnet test`.
- Rewards land once, through reloads, repeats and quitting in the middle of anything. A broken or half-written save never costs the last good one.
- **Saves last for years.** A sample save from this version stays in the tests for good, and every later version has to open it. Write that rule where the next person will see it.
- **Three families.** One command plays the story's choices from Day 1 to Day 47, in seconds, for three made-up families: one does everything by hand, one takes every Offer, and one is in between. It prints, in plain sentences, what each family would see differently on each world and in the ending. That's the part Paul will read, so write it for him.

## Check it

- Try to break it: corrupt saves, cut one off halfway through writing, offer the same reward twice, move the clock backward, and open a save from an older version.
- Run the whole existing C# and Node test set. Nothing else should have changed.
