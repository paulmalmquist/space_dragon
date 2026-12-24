# Pretend players in Luke's Arena: a rough first try

December 24, 2026 · [SD-150](../../../ideas/INBOX.md#december-24-2026--better-story-tests-and-levels-sd-150) · [the plan it belongs to](../../plans/STORY_AND_LEVEL_TESTS.md)

**The question:** can little programs with simple habits tell us anything useful about a level before a person plays it?

**The answer:** yes, about whether a level needs the thing it's supposed to be about. They can't say whether it's fun.

## What they found

1. **One button wins the battle ring.** A player with a child's steering who mashes one button about three times a second clears it in 16 seconds. That's faster than the careful grown-up, it earns three stars 62 times out of 100, and that player never uses Dad.
2. **The stealth yard doesn't need stealth.** A player who runs at the vault and never touches a button gets there every time, typically in 7 seconds. In 60 of the 100 runs, the floodlight never caught them.
3. **Most of the smallest player's presses do nothing.** In the ring, 35% of the three-year-old's action and Dad presses did something. In the yard, 21% did.
4. **The gentle parts work.** The three-year-old finished the ring 99 times out of 100 and the yard 94 times. Two people sharing, where a grown-up only moves and a three-year-old has one button, finished the ring 99 times.

### Battle ring · 100 runs each, up to five minutes a run

| Player | Finished | Typical time | 1 star | 2 stars | 3 stars | Action and Dad presses that did something |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Three-year-old | 99 | 56 s | 33 | 60 | 6 | 35% |
| Five-year-old | 100 | 18 s | 0 | 46 | 54 | 50% |
| One-button masher | 100 | 16 s | 0 | 38 | 62 | 35% |
| Grown-up | 100 | 19 s | 0 | 2 | 98 | 59% |
| Two seats | 99 | 58 s | 0 | 73 | 26 | 23% |
| Does nothing | 0 | — | 0 | 0 | 0 | — |

### Stealth yard · 100 runs each, up to five minutes a run

| Player | Finished | Typical time | 1 star | 2 stars | 3 stars | Action and Dad presses that did something |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Three-year-old | 94 | 53 s | 26 | 53 | 15 | 21% |
| Five-year-old | 100 | 6 s | 3 | 89 | 8 | 44% |
| One-button masher | 100 | 5 s | 0 | 98 | 2 | 28% |
| Just runs | 100 | 7 s | 40 | 56 | 4 | — |
| Does nothing | 0 | — | 0 | 0 | 0 | — |

"Typical time" is the middle run of the ones that finished. In the yard, one star means the floodlight caught them at least once, two means it never did, and three means nobody noticed them at all.

## How it was done

- [players.mts](players.mts) drives the browser copy of the Arena rules at `main@44b31e6`. The Unity C# rules were ported from it. **The C# rules haven't been checked this way yet.**
- Each player is a few lines of habit: where they steer, how often they rethink, how often they press.
- To repeat it: `node --experimental-strip-types docs/reports/2026-12-24-pretend-players/players.mts`. It takes about two minutes, and the same run gives the same numbers. This run used Node 22.23.5; the repo asks for Node 24.

## What it doesn't prove

- **These are programs, not kids.** They always know where the robots are, never get bored and never look away. Real kids will be slower and less tidy.
- The names are rough sketches of a style of playing, not measurements of anyone in the family.
- The grown-up is left out of the yard because that player only knows how to fight, not how to sneak.
- "Did nothing" means the rules had no result for the press. The screen may still show that a move isn't ready.
- No person has played the Arena, and nothing here ran in Unity.

**Status:** VERIFIED for the runs above only. Unity C# rules, Unity player and human play: NOT TESTED. Next: [prompt 3](../../plans/astra/3-pretend-players.md) turns this into a real tool and fixes what it found.
