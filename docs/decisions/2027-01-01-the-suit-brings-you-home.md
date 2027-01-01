# The suit brings you home (SD-207)

**Date:** January 1, 2027 · **Source:** Paul, the space-dragon channel, 1:53 PM ET.

> If the suit runs out of health, it automatically teleports you back to the dragon to avoid “death” scenes

## What is decided

**CONFIRMED (Paul's words):** when a suit runs out of health, it automatically teleports its wearer back to the dragon, so the game never shows anything like a death scene.

This replaces **bonked** (a dizzy stop in the field until Maria's drones, a health pack or a dizzy timer brings you back) as what happens at zero. A single hit can still be called a bump; a brave sticker still takes one.

## How it plays (PROPOSED)

- **The moment:** at zero the suit glows in its wearer's color for about half a second, then lifts them away in a sparkle. No falling down, no slumped body, no sad sound.
- **Arriving:** they land in the dragon's cabin. The suit refills to full at once, the same as coming back aboard between missions ([SU-04](../plans/MASTER_LIST.md)), and the dragon says something short and kind through the Core.
- **Going back:** after a few seconds, or when they press the button, the suit drops them back where they left off, or at the nearest safe spot, with everything earned kept. Nothing is lost: not items, not removed sparks, not beaten enemies, not mission progress.
- **Maria's help keeps you out there:** a health pack, a hug or Maria's parry and party block still refill or protect a suit before it empties, so she keeps the family from being sent back. This is what her drones and dome do now, in place of reviving.
- **Before the family has the dragon** (Earth, before the dragon is built), the suit takes its wearer home to the house instead.
- **If everyone runs out at once:** the whole party lands in the cabin together, and the encounter starts again from the start of its current phase with everything kept. This replaces the "family huddle" fade.

## Asked and not yet answered (OPEN)

- **Who goes back:** only the person who ran out (the suggestion), or the whole party. Until Paul answers, the docs describe only the wearer going, with the whole party going only when everyone is out.

## Where it meets other rules (PROPOSED answers)

| Case | What happens |
| --- | --- |
| **A child with the party's grown-up** | A child is never left on a mission without a grown-up. If the grown-up is sent back and only children are left, the whole party goes back together and returns together. |
| **A solo walk or mission** | The one person goes to the cabin and drops back where they left off; the mission waits for them. |
| **The twins' Swap** | An automatic Swap can save a twin from the hit that would empty her suit; it never moves anyone off a mission, and being sent home is not a Swap. |
| **Flying the dragon** | The dragon's own wing-energy rule stays: it tumbles, rights itself and rejoins the wave. Nobody is teleported out of the pilot seat. |
| **A family member on an enemy craft** (boarding in a dogfight) | Their suit brings them back to the cabin, the same as the fly-back after a dismantle. |
| **The finale** | The dragon is no longer a ship by then. The suit brings its wearer to wherever the dragon is, at his side, and the family can heal him from there as well. OPEN until the finale is written. |
| **The Hold** (Tidy-bots) | Unchanged: a Hold is not health. |

## Work to do (nothing is changed yet)

**Docs and story that still say bonked or revived:**

- `docs/gameplay/COMBAT_SYSTEM.md`: updated in this change (Bonked, not beaten; Maria's Shield Drop; the rules list). Other mentions are marked as work to do there.
- `docs/combat/README.md` (the family-safe baseline line)
- `docs/story/MUSIC_EMPATHY_AND_PACING.md` ("A bonked family member is revived")
- `docs/story/scripts/A1-04-M2_ROOFTOP_STARS.md` (Bonk and revive) and `A1-04-M1_SPACE_BLOCKS.md` (where bonk and revive are introduced)
- `docs/story/worlds/P1_MARKET_MOON.md` (Bubble Biscuit "takes one bonk": can stay as a bump)
- `docs/engineering/UNITY_PLAYGROUND_HANDOFF.md`, `docs/plans/astra/16-boarding-and-party-guard.md`
- `docs/decisions/2026-12-29-luke-and-maria-missions.md` (brave sticker "one free bonk": can stay as a bump)
- Archived scripts under `docs/story/archive/` say "a bonk rejoins": leave them as history.

**Code that still plays bonked and revived** (change nothing until the rule is settled):

- Unity arena: `Traversal/Core/ArenaSimulation.cs`, `ArenaTypes.cs`, `LukeArenaData.cs`, `ArenaSession.cs`, `Traversal/Tests/EditMode/ArenaCoreTests.cs`, and `Playground/Runtime/ArenaGame.cs` (it says "Bonked! Shake it off.")
- Unity party and supplies: `Campaign/Core/PartyGuard.cs`; `Campaign/Core/MissionSupplies.cs` (a bonk restores the phase-start bag; keep that, for being sent back)
- The dizzy pose: `Playground/Runtime/PersonAvatar.cs`, `src/game/hero/person-motion.ts`, `src/game/hero/hero-avatar.ts`
- Browser arena: `src/game/arena/arena.ts` (including "two stars without being bonked"), `arena-view.ts`, `main.ts`
- Not this rule: Town Drive's "bonked" is the minivan bumping a kerb.

## Supersedes

The bonk-and-revive recovery in `docs/gameplay/COMBAT_SYSTEM.md` ("Bonked, not beaten") and Maria's drone or dome revival. "Nobody gets hurt and nothing is lost" is unchanged; this is a new way to keep it.
