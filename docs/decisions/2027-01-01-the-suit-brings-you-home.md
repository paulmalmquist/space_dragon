# The suit brings you home (SD-207)

**Date:** January 1, 2027 · **Source:** Paul, the space-dragon channel, 1:53 PM ET, and his answer at 2:35 PM ET to who goes back.

> If the suit runs out of health, it automatically teleports you back to the dragon to avoid “death” scenes

> Everyone goes back

## What is decided

**CONFIRMED (Paul's words):** when a suit runs out of health, it automatically teleports you back to the dragon, so the game never shows anything like a death scene. When one person's suit runs out, **everyone** on that mission goes back together.

This replaces **bonked** (a dizzy stop in the field until Maria's drones, a health pack or a dizzy timer brings you back) as what happens at zero. A single hit can still be called a bump; a brave sticker still takes one.

## How it plays (PROPOSED)

- **The moment:** at zero the suit glows in its wearer's color for about half a second, then the whole party lifts away together in a sparkle, each in their own color. No falling down, no slumped body, no sad sound.
- **Arriving:** everyone lands in the dragon's cabin. Every suit refills to full at once, the same as coming back aboard between missions ([SU-04](../plans/MASTER_LIST.md)), and the dragon says something short and kind through the Core.
- **Going back:** after a few seconds, or when they press the button, the suits drop the party back together at the start of the encounter's current phase, with everything earned kept. Nothing is lost: not items, not removed sparks, not beaten enemies, not mission progress. This replaces the "family huddle" fade.
- **Maria's help keeps you out there:** a health pack, a hug or Maria's parry and party block still refill or protect a suit before it empties, so she keeps the family from being sent back. This is what her drones and dome do now, in place of reviving.
- **Before the family has the dragon** (Earth, before the dragon is built), the suits take everyone home to the house instead.

## Where it meets other rules (PROPOSED answers)

| Case | What happens |
| --- | --- |
| **A solo walk or mission** | The party is one person, so that one person goes to the cabin and drops back in; the mission waits. |
| **Someone already aboard** (a twin helping from the dragon, or Maria staying to pack) | They are already on the dragon, so only the party on the mission is sent back; they meet in the cabin. |
| **The twins' Swap** | An automatic Swap can save a twin from the hit that would empty her suit; it never moves anyone off a mission, and being sent home is not a Swap. |
| **Flying the dragon** | In a dogfight the whole family is already aboard, so there is nowhere to send them. The dragon's own wing-energy rule stays: it tumbles, rights itself and rejoins the wave, and nobody is teleported out of the pilot seat. |
| **A family member on an enemy craft** (boarding in a dogfight) | Their suit brings them back to the cabin, the same as the fly-back after a dismantle. Everyone else is already aboard, so this is the whole party going back. |
| **The finale** | The dragon is no longer a ship by then. The suits bring the party to wherever the dragon is, at his side, and the family can heal him from there as well. OPEN until the finale is written. |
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

**Code that still plays bonked and revived** (not changed in this note; the rule is now settled, so this is ready to pick up):

- Unity arena: `Traversal/Core/ArenaSimulation.cs`, `ArenaTypes.cs`, `LukeArenaData.cs`, `ArenaSession.cs`, `Traversal/Tests/EditMode/ArenaCoreTests.cs`, and `Playground/Runtime/ArenaGame.cs` (it says "Bonked! Shake it off.")
- Unity party and supplies: `Campaign/Core/PartyGuard.cs`; `Campaign/Core/MissionSupplies.cs` (a bonk restores the phase-start bag; keep that, for being sent back)
- The dizzy pose: `Playground/Runtime/PersonAvatar.cs`, `src/game/hero/person-motion.ts`, `src/game/hero/hero-avatar.ts`
- Browser arena: `src/game/arena/arena.ts` (including "two stars without being bonked"), `arena-view.ts`, `main.ts`
- Not this rule: Town Drive's "bonked" is the minivan bumping a kerb.

## Supersedes

The bonk-and-revive recovery in `docs/gameplay/COMBAT_SYSTEM.md` ("Bonked, not beaten") and Maria's drone or dome revival. "Nobody gets hurt and nothing is lost" is unchanged; this is a new way to keep it.
