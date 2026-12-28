# Town Drive surface preview on the Lenovo

**SD-168 · SUNBEAM · IMPLEMENTED, pending player comparison.** Paul asked to apply [the graphics standards](../engineering/GRAPHICS_AND_PERFORMANCE.md) in Town Drive first and combine the work with the active Lenovo queue. The starting revision is PERIGEE `567b94ae` on `build/together`. It includes SD-167 `bf8a39a7`. The trial changes the existing Unity Town Drive scene generator and runtime. Driving, saves, collision, route and input stay unchanged.

## Play the preview

Use the new Town Drive Windows player with `-townSurfaces` for the original neighborhood or `-townPrologue -townSurfaces` for afternoon pickups. The original route also uses the preview windows in Story when launched with `-townSurfaces`. Omit the flag for the existing look. For comparisons, each environment variable overrides its part of the flag. Set both to `0` for the control. Clear them after testing.

| Switch | Look for | Cost to check |
| --- | --- | --- |
| `SD_TOWN_GROUND=1` | Follow a bend and cross a road section. The original mapped road can miss the prepared material or restart its grain. Select the existing asphalt and turf scans, project in metres and keep their color, normal and roughness maps aligned. | Check the material names at startup, visible seams, repeating turf and the asphalt wear pass. |
| `SD_TOWN_FACADES=1` | Check the original recessed frames on Green Island and the flat openings on Le Chalet. One original mipmapped 512 × 128 sheet supplies four window treatments and an ivory strip. Mapped walls reuse the street stucco. Raised sills, lintels and eaves appear in roadside cells. | Check the trim transition, mip bleed, visible draws and triangles. Compare the sheet allocation with Unity's startup log. |

The original route batches one additional pane mesh per residential cell. Mapped openings stay in their original 180 m batches. A separate 40 m grid carries trim only near the route. Its LOD Group drops trim below 7.5% screen height for a 10 m reference, leaving the window surround in place. No per-window objects, scripts, colliders or lights. The window patterns are original illustration, without live interiors or new light bakes. All scans are already in the Town Drive import.

## Shared build and repeatable checks

Use one exclusive Lenovo Windows Development build for both settings. Match its `build-code-word.json` and source ancestry to this change before using the evidence. Do not replace a newer player or repeat a successful build for documentation alone. Keep the existing default until the visual and timing gates pass.

1. Run the Town Drive EditMode and scene suites plus the original `-journeySmoke`. Keep the 17 journey captures separate from the comparison views.
2. Launch with `-townStreetReview <empty-folder> -townFacadeReview` and a separate log for each variant. Repeat with `-townPrologue`. Le Chalet views 09–12 follow one house on approach, from the side and on return. View 18 is a closer inspection outside the cabin. Record the render counters before comparing images.
3. Time the same Windows player at 1366 × 768 with `-phase0Probe -phase0Journey -townPrologue` and `SD_PHASE0_OUTPUT` set to a fresh directory. Exclude filming and other builds. Report the first uninterrupted driving minute separately from the opening minute. Check readable signs, the dashboard and overhead wires in motion.

## Evidence

| Check | Result | Limits |
| --- | --- | --- |
| `npm.cmd run unity:drive:statetest` | PASS · 26 | Engine-free simulation |
| `python -m unittest discover -s tests -p 'test_*.py' -v` | PASS · 97 run, 3 skipped | Repository checks |
| `npm.cmd run check` | FAIL · 550 of 551 unit tests passed | The existing Windows menu test expects the Arena hint to say “T asks Dad”. The menu also supports Mom. The chained browser checks did not run. |
| Unity build, EditMode, scene, player, matched graphics and frame intervals | NOT TESTED for this change | The previous STARDUST player predates these changes. |

No Web, console, other device or release approval is inferred.
