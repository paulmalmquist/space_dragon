# Prompt 29: walk the house's rooms in the real order, on the Lenovo

**Tracking:** SD-190 · FC-11 · written December 29, 2026 · the Lenovo, **Local** · start from `build/together` · after 28, in the next build the Lenovo makes anyway

**Paste:** `Read docs/plans/astra/29-house-rooms-on-the-lenovo.md on build/together and do it.`

Paul said on December 29 that the house's rooms were wrong and walked the real house on video. [The house layout](../HOUSE_LAYOUT.md) now records the real order, and the two-floor plan (`src/game/home/blueprint.ts`, exported to `Runtime/Resources/ContactPlan.json`) follows it. All rules from [this folder's README](README.md#rules-every-prompt-shares) hold. **No extra build:** fold this into whatever Windows build comes next.

The code word for this change is **FLOORPLAN**. Check the corner of the screen before you film.

## What changed

- **Downstairs:** the room by the yard is the **Kids playroom**, with a small TV on its wall and the sliding door to the patio (moved from the kitchen). **Living** is now the **Theater room** (big TV, sectional), open to the dining. **Half bath** is the **Powder room** at the foot of the stairs, beside the garage door.
- **Upstairs:** the primary bedroom (with a work corner by its door) opens to a **Walk-in closet**, and the **Primary bath** opens only from the closet. A **Hall** runs from the bedroom door to the **Loft playroom** (homework nook). Off the loft: the **Kids bath** with its tub across the far end, and the louvered **Laundry** closet. The **Girls bedroom** door is at the top of the stairs; **Luke bedroom** is over the garage.
- The offline house film now starts in the girls' room, leaves by its door at the top of the stairs and ends in the theater room.
- **Measured outside Unity:** `tests/blueprint.test.ts` (7 of 7, including the closet-to-bath route and every door), and the managed Unity tests in `tools/unity/contact-statetest` (120 of 120, including `ContactPlanTests`). NOT SEEN in Unity.
- **Not in this change:** The Hum's one-floor stage (`ContactHousePlan`, the baked room set) still has the old order. Don't change it here.

## Do

1. Pull `build/together`. Run the EditMode tests; `ContactPlanTests` and `FirstContactPlayerTests` must pass. Build as you normally would for the next prompt.
2. Start First Contact with `-storyOff` and open the house walk. Walk every room on both floors with the room list in the corner. Check that each name appears where the layout says, that you can pass every door without snagging, and that nothing floats or cuts through a wall (the new desk, closet rods, homework nook, washer, kids' tub and playroom TV are new pieces).
3. Run the offline house film. It must reach "Theater room" with no `Missed` or `unavailable` line in `player.log`.
4. Film one 60 fps take under a minute: upstairs from the primary bedroom through the closet into the bath, back out along the hall to the loft and the kids' bath, down the stairs, past the powder room, the dining and the theater room to the playroom and its yard door. Push it to `lenovo/results` under `docs/reports/clips` with FLOORPLAN in the name.
5. If a room is in the wrong place, change `src/game/home/blueprint.ts`, run `node tools/unity/sync-home-plan.mjs` and `node --test --experimental-strip-types tests/blueprint.test.ts`, and say what you changed. Don't edit `ContactPlan.json` by hand.
