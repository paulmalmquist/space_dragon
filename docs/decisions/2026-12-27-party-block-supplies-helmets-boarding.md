# Mommy's party block, her supplies, helmets and dragon boarding

**Date:** December 27, 2026 · **IDs:** SD-161 to SD-164 · **Branch:** `build/together` · **Source:** Paul, in the space-dragon channel

## Paul's words (CONFIRMED)

> Mommy's party mechanics block for the whole party, everyone else blocks for just themselves. Mommy is in charge of supplies before embarking on a mission.

> Put helmets on everyone (more daft punk than power ranger looking)

> Let's get the mechanics ready for deploying a family member out of the dragon during a dogfight, docking onto an enemy, dismantling it and flying back into the dragon on demand. The camera would follow the family member

The same message also asked for the Town Drive prologue and map. Another thread handles that part.

## What it means (PROPOSED treatment, CONFIRMED direction)

### SD-161 · Mommy's block covers the party

- **Rule:** when Maria blocks, every member of the active party is covered for the block's window. When anyone else blocks, only they are covered.
- **Built:** [PartyGuard.cs](../../unity/SpaceDragon/Assets/SpaceDragon/Campaign/Core/PartyGuard.cs), engine-free, with [tests](../../tools/unity/campaign/tests/PartyGuardTests.cs).
- **Numbers (PROPOSED):** a block holds 0.6 s and stops every hit inside it. Anyone rests 0.35 s before blocking again. Maria rests 1.2 s, because her block covers everyone.
- **Holds:** only active members are covered. Off-duty family is never covered, and Maria at home can't block for the party. Every member can still block for themselves, so no mission depends on Maria (the party rule and "nobody can lose").
- **Parry (SD-188, December 28):** in Luke-and-Maria missions her block, timed at the last moment, also knocks the attacker back ([missions](2026-12-29-luke-and-maria-missions.md)).
- **Fits with:** Maria's Shield Drop, Bubble Bounce and auto-shield proposals in the [combat design](../gameplay/COMBAT_SYSTEM.md) and SD-140's "Mom and Luke do shared missions where she shields him". This is the everyday button under those bigger moves.

### SD-162 · Mommy packs the supplies before a mission

- **Rule:** before every field mission, Maria packs the bag. She packs it whether she goes or stays home, which matches [Mama's bag](../story/TEAM_UPS.md#mamas-bag-sd-142) ("Mama packed you snacks").
- **Built:** [MissionSupplies.cs](../../unity/SpaceDragon/Assets/SpaceDragon/Campaign/Core/MissionSupplies.cs), engine-free, with [tests](../../tools/unity/campaign/tests/MissionSuppliesTests.cs). The items are Mama's bag's PROPOSED list.
- **Numbers (PROPOSED):** six slots, at most three of any item and one hug. After ten idle seconds Maria packs a balanced bag herself: three health packs, a brave sticker, a juice box and a hug. That counts as help, not as the player's own packing.
- **Where the food comes from (SD-178, December 28):** the dragon's food. Maria stocks the bag from it before the party leaves, and coming back aboard recharges everyone. Out on a mission, more comes only from gathering and crafting. `MissionSupplies` already holds the before-you-leave rule and needs no change; the recharge and the field crafting are not built.
- **Holds:** packing never stops a mission. No mission needs any item. Setting off twice can't double the bag. A bonk puts the bag back as it was at the start of the phase, so nothing is lost. The bag saves as one line and reloads exactly. Packing is pictures and sounds, with nothing to read.

### SD-163 · Helmets on everyone, sleek rather than toy-like

- **Direction:** smooth one-piece shells with a dark wraparound visor, closer in feel to the sleek robot-helmet look Paul named than to costume-hero helmets with sculpted mouths and fins. Original designs only: no copied shapes, visor cuts, colors or logos from any real act or show.
- **Reconciles:** the [suit reveals](../story/SUIT_REVEALS_AND_STARTING_ABILITIES.md) proposed five different helmets, two of them with the face showing through. Paul's line replaces that for the **helmet-up** look: all five get the same sleek family, set apart by color and one detail each. The retractable rule stays: helmets are **down by default in story scenes, so faces show**, and come up for flight, hazards and combat.
- **Colors:** Paul black with red glowing trim (SD-092), Maria purple, Luna pink, Luke red and blue with gold (the v0.1 candidate, not locked). Lyla's suit color is still OPEN, so hers uses a neutral pearl placeholder.
- **Gate:** helmets are part of the suits, which are on Paul's [protected list](2026-12-24-assets-without-review.md#what-it-doesnt-change). The workshop may build and photograph candidates, and the screenshot judge may reject them, but none switches on until Paul has seen it. The brief is [HELMETS_BRIEF.md](../plans/HELMETS_BRIEF.md).

### SD-164 · Boarding an enemy from the dragon

- **Rule:** in a dogfight, a family member leaves the dragon through a hatch, flies to a chosen enemy, docks onto it, takes it apart and flies back in. The player can call them back at any time. The camera follows the member out and hands back to the dragon's chase view when they're home.
- **Built:** [BoardingState.cs](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/BoardingState.cs) and [BoardingCameraState.cs](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/BoardingCameraState.cs), with [rule tests](../../unity/SpaceDragon/Assets/SpaceDragon/Tests/EditMode/Dogfight/BoardingStateTests.cs) and a [smoothness meter](../../unity/SpaceDragon/Assets/SpaceDragon/Tests/EditMode/Dogfight/BoardingSmoothnessTests.cs). `DogfightTuning.EnableBoarding` is **off** until a Lenovo player run shows it.
- **Phases:** aboard, deploying, flying, docking, dismantling, returning, boarding, aboard again.
- **Holds:** nobody is hurt or lost. A lost target, a recall or a run longer than 30 seconds brings the member home, and work already done on an enemy stays on it. The member always catches the dragon, even at full boost. A member left idle on an enemy gets the suit's help after five seconds, and the help is recorded so it never counts as mastery. One member is out at a time.
- **Who flies the dragon meanwhile (PROPOSED):** it holds its course, and the player's controls steer the member. The Lenovo prompt asks for this to be checked in play before anyone builds on it.
- **Open:** which members can board (one grown-up per party means a kid often goes; Luke's tether and Luna's goo suggest themselves), whether the dragon's pilot is Paul, Oscar or the player, the dismantle presses, and what a dismantled enemy looks like. Live spelling (SD-041) is not touched.

## What it doesn't change

- No family likeness. Helmets are generic shapes on placeholder heads.
- No fail state, nothing to read, nothing that can be lost.
- The dragon, the house and street layout, and the Town Drive work.
- No cloud Unity build: none of this is player-visible until the Lenovo wires it in.
