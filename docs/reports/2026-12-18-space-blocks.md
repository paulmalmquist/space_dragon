# Homecoming · two floors and Space Blocks

December 18, 2026 · [SD-106](../../ideas/INBOX.md#bringing-the-part-home) · [Scope and order](../decisions/2026-12-18-measured-home-and-drive.md)

## Walk the house

Choose **Explore home** on the title screen. Tap the floor or choose a room. WASD and the arrow keys move the pilot. **Follow** or V brings the camera closer. Use the stair marker or walk up and press Space. The two floor buttons jump straight to their respective landings. Escape returns to the prior view. Looking around from the title leaves both saves untouched.

The original **House tour** has 15 close-up views. The second storey in the exterior views uses the upper outline fitted to that older set. **Walk around** still uses the established practice layout, as does the opening walk to the yard. Neither the original practice course nor the full room set has been re-scaled yet.

| Space | Scale source | Status |
| --- | --- | --- |
| Ground | 844.5 sq ft, angled entry, kitchen wing and living area | Outline transcribed. Counter, computer, sofa and openings are estimates. |
| Upper | 1,042 sq ft, including the 9 × 6 ft side recess in the perimeter | Three bedrooms, loft and two baths. Door placement, stair direction and furnishings need review. |
| Garage | 20 × 19 ft | Attached at the front, entered through the hall. |
| Rear porch | 22 × 13 ft | One connection from the living room, another from the kitchen. |
| Covered entry | 51.5 sq ft | The angled door connects directly to the entry hall. |

The two living levels total 1,886.5 sq ft before rounding. The drawing does not dimension most partitions. The cut height is a viewing choice. The private file remains external. The living-room computer is story staging. The [house register](../../ASSET_CHECKLIST.md#house-register) tracks review separately from implementation.

## Play the return

From the town map choose **Play Space Blocks**. Pick a shape, then its matching outline. Use direct taps or arrows and Space. A mismatch puts the block back. H repeats the prompt. F1 traces, dims, wiggles, then offers joint placement. Put away the puzzle to keep prior matches. The pause menu also offers help or an adult skip for one block. No learner identity, audio or response data is uploaded. This tests shape matching and makes no mastery claim.

Luna opens the cubby. Call for the ramp, use Lyla’s scan and catch the harmless robot in the sand. The two sisters are original stand-ins. Lyla’s light test material leaves her final color open. This is a guided sequence. Switching the highlighted sister changes who leads the presentation, and the appropriate partner performs each authored move.

Choose **Head home** to carry Assembly through the cutaway. Follow the gold signal, select **Walk to porch**, or choose **Go together**. At the patio, install the part. The three strands meet, the projection opens and the Builder Bugs appear. With sound enabled, a single music-box note lands at 1.15 seconds. The saved entitlement is written before the reveal. Returning to the house or reloading cannot grant the part twice. A restart still asks before replacing story progress.

## Checks to repeat

- Run `node --test tests/blueprint.test.ts tests/space-blocks.test.ts tests/state.test.ts`. Check outline areas, reachability between room anchors, blocked targets, assistance, interrupted saves and duplicate actions.
- Run `node tools/unity/sync-home-plan.mjs --verify` to compare the 495 lower and 398 upper elements against the Unity resource. After changing geometry, run the same command without the verification flag first.
- Run `node tools/first-contact/build.mjs`, then `node tools/first-contact/check-assembly.mjs` with a desktop Chromium. The offline test uses an empty profile and the actual controls. It covers both floors, mismatch, assisted placement, portrait layout, reloads at sorting, carry and completion and the installed reward count.
- The native implementation opens from the intro or pause and offers the walk at the homecoming. R changes the view, Q and E turn, Space takes the stairs and Escape returns. Native reference compiles passed for Windows and WebGL, with 49 headless tests. The Unity Editor, player, controller hardware and timing on a family computer remain unverified.

Next, verify the exact entry-to-stairs turn and porch openings with the owner. Preserve the first note when the next part is installed. Rooftop Stars, transport from the parked van, free-form partner control, final performances and all optional screenplay beats remain open.
