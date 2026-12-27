# 4. Cold readers and a story checker

**Retired December 27 (master list D13):** done. Don't run this prompt. Kept in place as history, because the generated checklist links some of these files.

**Run this in the cloud.** Branch: `test/story-checker`. The [shared rules](README.md#rules-every-prompt-shares) apply.

## The goal

Two ways to test the story before anyone builds it: a checker that finds dropped threads, and fresh readers who show us what the story makes people expect.

## Read first

- [The whole story, front to back](../../story/SPACE_DRAGON_FRONT_TO_BACK.md).
- The [storybook guide](../../story/storybook/README.md) and [team-ups](../../story/TEAM_UPS.md).
- Section 1 of [the plan](../STORY_AND_LEVEL_TESTS.md): the problems already found by hand.
- Paul's own words, quoted in [the inbox](../../../ideas/INBOX.md).

## The story checker

One command and a short list of the story's threads: each setup, and where it pays off. It reports in plain words:

- setups that never pay off, and payoffs nobody set up;
- Paul's directions that never made it into the story;
- powers, spells and team-ups that appear once and vanish;
- who leads each mission, and who's missing from a round;
- lines and beats that repeat from world to world;
- the longest stretches where somebody talks and the player has nothing to do.

**It has to catch what we already know.** Run it on the story as it was at commit `44b31e6`. There it must find:

- Luna's "The store said that," with no store scene before it;
- an alligator "they'd beaten before," with no first fight;
- Maria's promise to keep waving, never kept;
- the crayon in the clock, never used;
- four spells learned and never used again;
- the missing Tunnel Run;
- Luke leading nothing on the Hatchery, and Luna nothing at the Forge.

The first two are fixed on main, so there it must stop reporting them.

## The cold readers

Use fresh sessions that have never seen this repo or this prompt. Give each one the story only up to a stopping point, then ask:

- What do you think happens next?
- What is the dragon? What does Morrow want?
- If you were holding the controller right now, what would you want to do?
- Where did your mind wander?

Stop them at the end of Day 3, Lantern Rock, the end of the Market Moon, the end of the Hatchery, the Forge's blueprints, Landfall just before Lyla looks inside the dragon, and the landing on "the same day." Use at least five readers at each stop. Then show them what comes next and ask whether it was fair.

What good looks like:

- **The dragon's secret:** a few guess it by the Forge. Afterward, nearly everyone agrees the clues were there.
- **The thirty years:** almost nobody guesses. Nearly everyone agrees it was fair.
- **The next world:** if readers who've finished the Hatchery can predict how the Spires will go, the worlds are too alike.

If you can't start sessions that are truly cut off from the repo, say so, and give Paul a folder of reading packs he can paste into new chats instead.

## Done looks like

- One page for Paul: the five most useful findings, each with the passage and a suggested fix. Don't edit the story.
- The checker runs in under a minute and passes its own test on both versions of the story.
- Every reader's answers are kept, labeled as AI readers.
