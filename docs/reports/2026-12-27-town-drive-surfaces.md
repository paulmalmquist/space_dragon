# Town Drive surface preview on the Lenovo

**SD-168 · SKYLIGHT · VERIFIED Windows journeys, REVIEWED preview, hold defaults.** The revised Lenovo player shows the original neighborhood windows and the finished mapped wall scans. Driving p95 rose by 0.42 ms. Neither full run exceeded 33 ms. The signal view still lost shadow contact. This is the first application of [the graphics standards](../engineering/GRAPHICS_AND_PERFORMANCE.md) in the shared Lenovo queue. Driving, saves, collision, route and input stay unchanged.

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
| `npm.cmd run build` and targeted browser runs | PASS | 11 Drive and traffic tests plus one Drive production test in Chrome, run separately. Legacy browser game only |
| `python tools/check_foundation.py`, `python tools/verify_family_references.py` | PASS | Foundation and 18 checksums |
| `dotnet test tools/unity/buildstamp/tests` | PASS · 29 | Both SUNBEAM and SKYLIGHT notes |
| SUNBEAM Windows Development build and Unity tests | PASS | 174/174 EditMode and 15/15 scene |
| Original `-townSurfaces -journeySmoke` | PASS | 8,985 ticks, 17 PNGs, matching GUID and success marker |
| Matched images and real-time route | REVIEWED | Both routes pictured. The mapped route was timed. Keep opt-in |

## SKYLIGHT results · 39d53006

The first player revealed two defects. The imported glass hid the new windows and the mapped walls missed their final materials. Preserve that [SUNBEAM baseline](#sunbeam-results--9f42c5d0). The shared build owner included the corrections with the next Lenovo pass. The first attempt ran out of disk space copying `sharedassets0.assets`. NTFS compression of the local Unity cache recovered space and the retry succeeded. No parallel Editor was used.

The corrected development player is GUID `cb0540ce343d4971a7f213e2015b0c32`, 686,540,951 bytes including the player folder contents. Unity 6000.6.7f1. Evidence includes `BuildWindows-20261228-033219-208.log`, `editmode-results-20261228-033620-178.xml` (174/174) and `scene-tests-20261228-033729-110.xml` (16/16). The additional scene test checks the three serialized materials and four texture slots. The original journey passed again with 8,985 ticks, 17 PNGs and matching GUID.

**Visual checks.** Repeated all 92 captures. Green Island 10 shows the change from opaque, unbroken dark panes to curtains and slats behind the existing white frames. On Le Chalet the log now confirms `TownDrive.Art.StuccoIvory`, `TownDrive.Art.StuccoSage` and `TownDrive.Art.StuccoSand`. The outside study shows fine grain. The turf and window treatments repeat across long rows. Check the mirrored view in motion. Still frames taken after a camera jump can show a reflection from the preceding pose.

The 17 mapped cabin pairs had a median increase of 22 draws and 6,530 triangles. At cabin 11 the count rose from 281 to 306 draws and 421,828 to 430,732 triangles. Green Island 10 rose from 1,268 to 1,274 draws and 1,081,809 to 1,082,133 triangles. These are whole-scene samples. The 512 × 128 window sheet still reported 699,899 bytes.

Two fresh blind AI reviewers saw the 27 cabin pairs twice in opposite orders, with the sequence shuffled independently. Both preferred the preview in all 17 mapped views and five of ten original views in both passes. The five ties were original views 02–05 and 07. All three Green Island views improved. Both reviewers noted repeated window details, reduced lane contrast and rearview differences. These are still-image judgments. No human sign-off is implied.

The automated review of 18 mapped frames returned 12 wins, five mixed results and one loss. At signal 03 the shadow-contact score fell from 15.01 to 9.95. Ground alone also lost this view. The building-only pass lost 06 and 12. Keep the switches off by default. Test less reflective pavement and verify the shadow beneath the car before promotion.

### Driving and load

AC power, AMD Radeon (TM) Graphics, Direct3D 11, Ultra, 1366 × 768. Control first, same driver, no fixed step, filming or other build. Use the same interval method described below. Render scale, cap, hardware GPU timings and peak memory were not reported. The first drive began 22.323 and 22.324 seconds after READY.

| Window | Intervals | Span (ms) | Median | p95 | p99 | Worst | Tail | Over 33 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Control opening | 10,261 | 60,003.74 | 5.86 | 7.67 | 8.35 | 17.66 | 8.88 | 0 |
| Preview opening | 9,592 | 60,001.57 | 6.25 | 8.06 | 8.86 | 16.68 | 9.41 | 0 |
| Control driving | 11,004 | 60,003.30 | 5.42 | 7.34 | 8.18 | 11.55 | 8.64 | 0 |
| Preview driving | 10,368 | 60,000.71 | 5.75 | 7.76 | 8.69 | 11.61 | 9.19 | 0 |

Both full 330-second journeys passed and returned home. The 70,742 control intervals peaked at 17.66 ms while boarding. The 65,825 preview intervals peaked at 17.98 ms at the girls' pickup. No interval exceeded 33 ms. Time to READY was 4.56 s and 4.69 s. Absolute driving targets passed. The preview cost more in this pair.

The local folder `C:/Projects/sd-town167/artifacts/sd168/corrected-39d53006/` holds the measurements, logs, image pairs, `Compare.html` and `journey/review.html`. All 64 selectable pairs decoded and the before/after controls passed in Chrome. The two local launchers in the parent folder resolve the exact build GUID, including archived builds. Control and preview `intervals.csv` SHA-256 values are `532869787ab2b097ec92ed65102cd7570221ab2cd4690cfec187bc944dcc390d` and `e5442651ef8d2165c5078f3165151d8b7078179cf860d4401b110cc4428cb557`.

## SUNBEAM results · 9f42c5d0

Use the Windows Development player marked **SUNBEAM · 9f42c5d0**. Its GUID is `30adc2faf8cf474f8dd021e6d6bd978f`. The single shared build descended from SD-167 and PERIGEE. It ran in Unity 6000.6.7f1 on AMD Radeon (TM) Graphics, Direct3D 11, Ultra at 1366 × 768. The player folder measured 686,541,027 bytes. Render scale, cap, GPU time and peak memory were unmeasured. The probe's zero memory value is unavailable data.

- **Mapped ground.** The control shows a gray road and flat green lots. The preview log confirms `drive.pbr.asphalt.surface-art.after-rain` and `drive.pbr.terrain-grass.surface-art`. The grain continues through the turn. The road reads as wet under the bright sky. The grass repeats on large lawns.
- **Mapped windows.** Dividers, shades, curtains and real sill edges are visible even through the passenger window. Exterior view 18 exposes repeating patterns and bare walls. The player reported 317 relief cells and 209,930 trim triangles across the whole route. The shared RGBA32 texture had 10 mip levels. Unity reported 699,899 bytes including runtime allocation. It is not a measurement of GPU residency alone.
- **Walls.** The player logged the three solid-color fallbacks. The Editor's roof pass had replaced the intermediate `drive.development.stucco.*.surface-art` materials with `TownDrive.Art.StuccoIvory`, `StuccoSage` and `StuccoSand`. Do not count the stucco listed on the SUNBEAM test card as delivered in this player.
- **Original route.** Unity generated 498 pane overlays in 14 cells across 83 lots. Residential art totaled 53,330 triangles and 79 renderers, inside the existing 60,000 and 100 limits. All 14 pane renderers bound, but the three close window regions showed no useful difference. No credit for an improvement there.

### Matched frames

The final set holds 92 PNGs. It includes 18 mapped views in each of four configurations and 10 original views with the preview on and off. An initial local harness passed empty strings as environment overrides and suppressed the combined preview. Those frames were discarded from the comparison. The corrected runner removed unused variables and verified both material selections in the player log. Per-view counters are Unity render counters from settled frames, including the rest of the scene.

| Mapped view | Draws before → preview | Triangles before → preview |
| --- | ---: | ---: |
| 04 · road and curb | 348 → 367 | 430,772 → 435,404 |
| 09 · distant façade | 308 → 334 | 443,114 → 451,870 |
| 10 · approach | 333 → 361 | 333,980 → 344,304 |
| 11 · passenger window | 281 → 306 | 421,826 → 430,730 |
| 12 · return | 275 → 297 | 460,206 → 469,186 |
| 18 · exterior study | 177 → 200 | 21,892 → 30,400 |

The median of the 17 paired cabin differences was **+22 draws and +6,530 triangles**. Captures vary with traffic and reflection refresh. The project screenshot judge found 10 wins, five mixed, two ties and one loss at signal 03 across all 18 mapped views. Ground alone also lost 03. Façades alone lost 10, 12 and 17. Nine of the ten original views were below its change threshold. Neither the machine scores nor a successful build grant visual approval.

Two independent AI reviewers each judged 27 cabin pairs in independently shuffled passes, seeing both orders. Neither had labels or source access. For mapped views, reviewer 1 chose the preview 17 times in each pass. Reviewer 2 chose it 16 times, preferring the control at 07 both times. On the original route both saw nine ties and one preview win at 07. Rear-view reflections sometimes showed the previous viewpoint after a camera jump. Treat the 07 result as inconclusive. The reviewers noticed repeated house treatments, a soft oversized crack and less contrast at the car shadow on wet pavement. No human approval or temporal quality verdict.

### Timed Windows routes

AC power. Same executable, gameplay driver, framing and settings for both, with the control first. No film, fixed step, Editor or other game build during either run. The earlier captures warmed the player assets. Start the opening interval at READY and the first continuous drive at the driving marker (22.318 s and 22.327 s). Include the interval crossing 60 seconds. These are stopwatch intervals between Unity updates. Percentiles use nearest rank. The tail is the mean of the largest rounded-up 1%.

| Window | Intervals | Span (ms) | Median | p95 | p99 | Worst | Tail | Over 33 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Control opening | 10,110 | 60,000.91 | 5.84 | 7.94 | 8.79 | 16.16 | 9.42 | 0 |
| Preview opening | 9,375 | 60,000.43 | 6.40 | 8.30 | 9.20 | 19.82 | 9.96 | 0 |
| Control driving | 11,078 | 60,003.53 | 5.36 | 7.33 | 8.10 | 10.83 | 8.55 | 0 |
| Preview driving | 10,264 | 60,005.78 | 5.83 | 7.85 | 8.81 | 13.63 | 9.43 | 0 |

Both 330 s journeys passed groceries, soil, both pickups and the home return. The full 70,087 control and 64,733 preview intervals had zero frames over 33 ms. The worst interval in both was during boarding. Load to READY was 4.61 s and 4.95 s. The preview cleared the absolute driving targets, with **0.52 ms higher driving p95** in this pair. No speedup is claimed. Isolate road-wear and trim costs before promoting the changes.

### Evidence locations on the Lenovo

- `C:/Projects/sd-town167/artifacts/sd168/matched-9f42c5d0/` contains the player's receipts, `Compare.html`, `metrics.json`, review key, paired images, logs, `journey/review.html` and timing runs. Chrome decoded all 64 comparison pairs and passed both image toggles.
- Baseline and preview `intervals.csv` SHA-256 values are `e27de7918425bc2c3547093d7436ab48f87d7d9f25f9bd979cc483189dc5ba48` and `9b31961007752df690bb1f7fbdceb096a0934c8ab82ad096dd48bf4f28e2ad0b`.
- The shared build used `run-town-drive-scene.ps1 -Action BuildWindows -ReviewBuild`. Test files were `editmode-results-20261228-023655-176.xml` and `scene-tests-20261228-023805-276.xml`. The existing Lenovo queue ran one build and handed it off for testing. No other session rebuilt the same Town Drive player for the comparison.

### SKYLIGHT follow-up

A read-only comparison of all 498 openings against the imported `home-neighborhood.glb` found that the SUNBEAM pane lay 3.5 mm behind the visible glass. The browser source used a different offset. The corrected pane sits 12.5 mm from both the glass and mullion faces. The Editor now passes its three finished stucco materials directly into the generated scene. A new scene test checks each serialized reference and the four required map slots. Empty environment values no longer suppress `-townSurfaces`.

The corrections passed C# diagnostics against Unity references and were exercised in SKYLIGHT above. The Story player uses the original route. The afternoon trial still needs the standalone Town Drive target.

No Web Unity, console, other device or release approval is inferred.
