# First Contact · Family home review

December 18, 2026 · [SD-104 follow-up](../../ideas/INBOX.md#another-pass-at-the-house) · [Asset register](../../ASSET_CHECKLIST.md#house-register) · [Review environments](../../REVIEW_ENVIRONMENTS.md)

## Open the house

Open `First-Contact-Home.html` in a WebGL-capable desktop browser and select **House tour** at the top of the title screen. Use the arrows or the nine position marks. Home and End jump to the first and last views. Escape or **Back to title** returns to the game. The tour shows the actual scene before the impact, even if the player has already reached the map.

Choose **Walk around** to move freely with WASD. Turn with Q and E or drag to look. From the desk, go around the end of the desktop nearest the TV. Go through the opening beside the TV and turn toward the dining table. Come back through the same opening toward the patio. Practice has its own saved position, a trampoline and a pickup. The story and tour use the patio furniture, fan and basketball hoop. **First Contact** keeps the signal route to the pod and back.

## Compare with the walkthrough

The [reference log](../REFERENCE_HOME_VIDEO.md) identifies the saved October video. The opening remains at twilight. Each view uses modeled shapes, lighting and materials. The recording, its audio, family photos and extracted frames stay out of the portable build and review clip.

| Tour views | Reference time | Comparison |
| --- | --- | --- |
| 1 · Living room | 00:42–00:50 and 01:13–01:16 | Look across the sectional and cushions to the timber rail, dark balusters, wall-mounted TV, soundbar and low console. Check the sightline to the kitchen. |
| 2–3 · Dining room and kitchen | 01:10–01:21 | Check the Roman clock, paneling, patterned tablecloth, six pale chairs, paired landscapes, tile, stainless appliances and white cabinets over dark blue drawers. |
| 4 · Computer nook | 00:17–00:25 | Compare the blinds, shelves and workstation. The desk is now 0.87 m high above the floor. Check the screen against Luke at standing height. |
| 5–6 · Sliders and covered patio | 01:23–01:30 and 01:35–01:38 | Look through the opening and check post spacing, roof depth, fan, seating and hoop. |
| 7–9 · Pool, lake and reverse view | 01:30–01:38 | Check the curved edge, mesh pool fence and pale rail against the separate body of water. Look back toward the interior through the open sliders. |

**Deliberate adaptations.** The upstairs workstation appears downstairs and the monitor stays large enough for the launch. The passage beside the TV and room dimensions are estimates. The kitchen run fits on one wall for this pass. The two landscapes use original art. The far shore, weather and landing spot are fictional. The pool is scenery with solid ground beneath it. The stair rail, upper floor and garage do not provide routes to new playable rooms.

## Implementation

- [Room assembly](../../src/game/world/home-block-view.ts) uses the same exterior wall spans for the model and the cutaway caps. The [new rooms](../../src/game/world/family-wing.ts) have their own kitchen, dining furniture and ceiling. [Room lighting](../../src/game/visual/room-light.ts) extends the static occlusion volume through the new rooms and separates its shader from regular exterior surfaces.
- The [nine cameras](../../src/game/visual/home-tour.ts) and [title controls](../../src/ui/house-tour.ts) use a single live scene. [Movement](../../src/game/contact-walk.ts) and the close camera use the story furniture instead of the practice trampoline. The [practice block](../../src/game/traversal/home-block.ts) and its C# counterpart share the new opening. Luke’s separate Playground retains its compact layout.
- The [Unity First Contact study](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/ContactHome.cs) includes the workstation, lounge, patio, hoop and water features. The connected kitchen, dining room and tour currently run in the browser only.

## Verification

Base [9edc93a](https://github.com/paulmalmquist/space_dragon/commit/9edc93a3012bd47aedb5f61e551cd3bcccd2b79f) plus this house revision on `codex/first-contact-journey`. Browser verification used Linux, Node 24, Babylon.js 9.33 and Chromium with SwiftShader. The [previous twilight review](2026-12-18-home-light.md) is a separate build.

The portable file is `First-Contact-Home.html`, 38,323,045 bytes. Its SHA-256 is `ed227ca16a3a4ba06e10e38779e86f1c0e2ed0d1b8a9fe467854430ab68d01a3`. The [builder](../../tools/first-contact/build.mjs) writes the HTML and asset manifest under `artifacts/first-contact-offline`. Keep large deliverables outside the repository.

| Check | Result | Evidence |
| --- | --- | --- |
| `npm run test:unit` and `npm run build` | PASS | 354 tests, TypeScript and Vite. The app still has large chunks. Tests cover the trip from the desk to both rooms and back, reloads beside the fridge and table, story patio obstacles and unchanged practice routes. |
| `node tools/first-contact/build.mjs` and `node tools/first-contact/check.mjs --full` | PASS | Chromium 158.0.8127.0 offline, Low. All nine views, wrap, Escape, checkpoint isolation, story walk in both directions, scan, map reload, then keyboard entry and exit through the kitchen doorway. No runtime errors or unexpected network requests. |
| Touch layout | PASS in emulation | A 390 × 844 Chromium viewport accepted taps, both swipe directions, wrapping and return to title. Controls fit and stored values were unchanged. |
| `python3 tools/check_foundation.py`, Python unit discovery and `python3 tools/verify_family_references.py` | PASS | Foundation and mirrors passed. All 51 tests and the 18 reference checks passed. |
| Unity First Contact reference builds, state tests and asset verification | PASS | C# compiled with the default and WebGL defines, 20 state tests passed and 19 imported assets verified. Runtime metadata check passed. |
| Traversal parity, Edit Mode rules outside the Editor and Playground compilation | PASS | 31 tests. TypeScript and C# agreed on 31,922 assertions over 9,327 steps. `npm run unity:traversal:verify` and `npm run unity:playground:verify` passed, including the separate arena export check. |
| Tour export | PASS | `First-Contact-Home-Tour.mp4` has nine 2.5-second views captured in the browser on Balanced at 1440 × 850. The soundtrack blends the game’s room and yard ambience. H.264 and AAC decoded in full. |

The video was captured before the practice location label and compact overlay change. The [tour cameras](../../src/game/visual/home-tour.ts) and scenery are common to both versions. GitHub runs the full development and production browser suites separately.

## Review and release

**Implemented for review.** Owner layout, art and release decisions are open for H01–H07. Unity Editor, a Windows player, Blender, touch hardware, a physical controller and hardware frame times remain untested in this pass. No public deployment or story change.

**Next comparison.** Check the path from the table past the TV toward the sliders. Settle which way the kitchen counter turns and where the hall meets the garage before extending the plan to H08. Carry the accepted layout into the Unity scene and compare both versions at the same eye height.
