# First Contact at twilight

December 18, 2026 · [SD-104](../../ideas/INBOX.md#photorealistic-surroundings) · [H01–H06](../../ASSET_CHECKLIST.md#house-register) · [How to play](2026-12-18-first-contact.md#play-the-browser-build)

Paul asked for more realistic surroundings after playing the earlier opening. This pass follows the child and Dad from the desk to the backyard and back. The story, inputs, traversal boundaries, rewards and save format stay the same.

## Review the same route

| View | What changed | What to check next |
| --- | --- | --- |
| Computer | A rounded wood desktop, drawer pulls, individual keys, blinds, shelving, patterned rug, upholstered cushions and ceiling fixture replace the flat shapes. The monitor casts cool light across the desk. | Check desk depth and the stair silhouette against the [walkthrough](../REFERENCE_HOME_VIDEO.md). The workstation is staged downstairs. |
| Threshold | The glazed doors, handles, tracks, pavers, patio lamps and shaded porch frame the opening. The indoor walls remain in place when looking back from outside. | Follow the blue light out, turn back and check the sill, roof depth, camera clearance and indoor light at walking speed. |
| Yard | Palms, broadleaf trees and hedges break up the skyline. String lights cast warm pools on individual boards. The grass gives way to soil and debris at the impact. The trampoline stays unlit in the story. | Keep the pod easy to see. Check repeated trees against the horizon, the garage silhouette and contact between the feet, lawn and path. |

The comparison clip uses paired game frames from the previous scene and this one. The separate gameplay clip uses the portable browser build on Balanced at 1088 × 640. It advances in 50 ms steps, shortens the suit introductions and mixes sound from the game samples separately. Both are visual evidence. Measure native frame time and audio latency separately.

## How the scene works

- [Room lighting](../../src/game/visual/room-light.ts) samples the static room geometry on a five-centimeter grid and shades contact areas on WebGL 2. [The patio](../../src/game/visual/courtyard-light.ts) uses local falloff along the light cable. The [home exposure settings](../../src/game/visual/first-contact-visuals.ts) apply to the opening.
- [Furniture](../../src/game/world/home-details.ts), [rounded forms](../../src/game/world/interior-forms.ts), [yard construction](../../src/game/world/yard-joinery.ts) and [ground detail](../../src/game/world/arrival-ground.ts) use fixed geometry. The paving footprints also keep grass off the paths.
- [Twilight](../../src/game/world/twilight.ts) relights the photographed sky. [Planting](../../src/game/world/home-vegetation.ts) shares meshes, uses simpler trees at distance and falls back to basic shapes if a file fails. The portable build includes the local assets and credits from the [surface](../../public/assets/drive/materials/PROVENANCE.json) and [vegetation](../../public/assets/drive/vegetation/PROVENANCE.json) inventories. No family reference media is embedded.
- The existing [Unity project](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/ContactHome.cs) uses its own home generator, local surfaces, sky, landscaping, pool and a [contact shadow shader](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Resources/ContactShade.shader). Regenerate the scene and check it in the Editor before comparing players.

## Verification receipt

Base [4dabb6b](https://github.com/paulmalmquist/space_dragon/commit/4dabb6b399ec9d03c5a23243ebecb59ae7c72e1a) on `codex/first-contact-journey`, plus the home, scene, companion, rendering, packaging and verification changes in this revision. Linux, Chromium 158.0.8127.0 with SwiftShader, Node 24.24.0, Python 3.12.16. The portable file is 38,295,744 bytes, compared with 24,598,437 for the previous edition.

Portable SHA-256 `d71710ff0b0918a7785fffcbc575b0556b9397c1957f87567bd19ddb14b9ed74`. The delivered copy is named `First-Contact-Twilight.html`. The [builder](../../tools/first-contact/build.mjs) writes `artifacts/first-contact-offline/First-Contact.html`. Keep older copies in place because browsers can keep separate saves per file path.

| Check | Result | Evidence |
| --- | --- | --- |
| `npm run test:unit` and `npm run build` | PASS | All 351 tests passed. TypeScript and production bundle completed. |
| `node tools/first-contact/build.mjs`, then `node tools/first-contact/check.mjs --full` | PASS | With networking disabled, Low loaded the character, vegetation, pod and decoder workers. Keyboard travel reached the pod, completed the suits, scan, archive and walk home, then restored the map on reload. Zero unexpected requests and zero browser errors. |
| [Browser visual checks](../../tests/visual-foundation.spec.ts) | PASS | 3 of 3. All four presets, performance sampling, pause and resume, save protection, return to walking and fallback geometry when a tree file was deliberately blocked. |
| [Practice pickup](../../tests/navigation.spec.ts) | PASS on rerun | The first attempt timed out during a long held-key walk alongside video capture. On Low with more time for the same spatial checks, the pickup persisted through reload and mode switches while the story checkpoint stayed unchanged. |
| C# harness | PASS | 20 First Contact state tests, both [desktop and WebGL reference compiles](../../.github/workflows/foundation.yml) and 19 imported asset checks. |
| Repository checks | PASS | Foundation and skill mirrors, all 51 Python tests and 18 family reference inventory checks. |
| Unity 6 Editor, shader compilation, Windows and Web players, physical controllers and device frame time | NOT TESTED | Follow the [review register](../../REVIEW_ENVIRONMENTS.md) for player checks. |

The [previous branch run](https://github.com/paulmalmquist/space_dragon/actions/runs/50364313246) timed out on practice reload and frame sampling. The CI cases now use a smaller viewport with more time for software rendering. The practice route uses Low. The quality check still exercises all presets and collects real samples after the 60-frame warmup. The [branch checks](https://github.com/paulmalmquist/space_dragon/actions?query=branch%3Acodex%2Ffirst-contact-journey) report hosted results separately.

**Review remains open.** The house dimensions, simplified neighborhood and generic figures are provisional. Compare the same route against the source footage and on actual hardware before approving the art. No release or deployment. The earlier [opening build](2026-12-18-first-contact.md) remains the rollback.
