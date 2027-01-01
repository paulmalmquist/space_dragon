# SIDEWALK

January 1, 2027 · SD-209 · [Scope](../decisions/2027-01-01-sidewalk.md) · private preview on lenovo/sidewalk from e23cf4cc.

## What to open on the Lenovo

Open **Downloads → Space Dragon SIDEWALK → Start.cmd**. W and S move along the walk, A and D move across, Ctrl jogs, Shift runs, Tab hands over, F switches to the van and C changes the camera. Press P to pause or resume. Escape closes the player. [Controls](../../tools/sidewalk/Controls.txt) also lists camera and brake keys. The private folder includes four silent MP4s and **Matched views → Compare.html**. Drag the split or use Earlier view and New view. Start at child eye 55 m, then chase 120 m and the portraits at 38°.

**IMPLEMENTED** as an opt-in Windows review player. **VERIFIED** for the recorded routes, samples and checks below. **REVIEWED** by frame inspection only. The street reads better at the child's height and the passing sequence now gives the companion space. Photographic realism and natural motion throughout are still open. No expansion past the six selected lots. Human play, likeness and release remain unapproved.

## Reference and order of work

The six existing lots 00–05 span the first bend on the short drive. Two already have VERANDA exteriors. The baseline includes the earlier lawn, planting, daylight and 23 pack replacements. SKYLINE supplied the private Windows player. The initial 15 local captures include matching 1.02 m and 1.62 m eyes above the sidewalk, cabin and chase cameras and the separate return obstruction at 308 m.

The [Encantada street photograph](https://www.paulstravelpictures.com/Encantada-Community-Pembroke-Pines-Broward-County-FL/Encantada-Community-Pembroke-Pines-South-Florida-028.html) shows continuous paving through driveway aprons, deep planted borders and broad canopy shadows. [Walden Lake](https://www.pembrokepinesexperts.com/Walden-Lake/) shows the roof edges, garage recesses, lighter pavement and planting scale. The [other street view](https://photos.zillowstatic.com/fp/07e5a0759716b0402704d2a2188e8537-cc_ft_576.jpg) also shows how varied trees screen adjacent properties. References only.

1. Thin roof edges and box silhouettes on the older houses, most visible at 131 m.
2. Shallow garage, window and eave details at the side of the walk.
3. Open lawns expose the distant horizon between houses. Too many identical bare palms.
4. Bare wall bases and isolated shrubs give the yards very little depth.
5. Mottled brown walk surfaces dominate the child's view.
6. The concrete changes finish and level at driveway and curb junctions.
7. The pale parked car fills the sightline at 32 m with little material definition.
8. The nearly empty lawns and walls lack soft shade and contact with the ground.
9. Dark, nearly even asphalt and clean edges despite the wet gutter.
10. White fence rails and posts cross the return cabin at 308 m, outside the six lots.

## What changed on those six lots

| Reference rank | Work and visible limits |
| --- | --- |
| 1–2 | Keep the two American Suburb exteriors that [VERANDA](2026-12-30-veranda.md) already fitted. Add trim, roof courses, recesses, frames, eaves and dimensional garage detailing to the four remaining shells. Their box shapes still show. The town-wide split stays 23 pack houses and 60 older bases. |
| 3–4 | Add 13 coastal trees, 151 shrubs, 36 flower groups and seven deeper beds. Hide 17 pieces that cut through roofs or the new work. Vary canopy size and orientation, fill transparent leaf borders before mip filtering and screen the distant house blocks across the pond using 13 low-detail crowns and a thicket. The distant screen casts no shadows. Palm repetition is still visible. |
| 5–6 | Keep [GRADE](2026-12-30-grade.md) slopes and the original scan. Lift and neutralize its brown cast, project the concrete in metres, intersect ten apron or path edges with actual road strips and lower the visual curb at the vehicle openings. Some wide joints and sudden changes between grass and concrete still show. |
| 7 | Fit the parked sedan's glazing, gasket and wheel details. Smooth the windshield highlights and remove the second set of wipers. Glass still uses a sky approximation, with no moving reflection of the children. |
| 8–9 | Retain [PORCH](2026-12-29-porch.md) and [DEW](2026-12-30-dew.md). Layer hose, utility, bin, leaf and root details with contact shade and moving shoe shadows. Match the existing PALMETTO cloud sky to the 32° late sun. Use the player's own road wear shader along the measured asphalt strips. The lighter scanned surface now carries paired tire marks, sealant and damp patches. The gutter can read as a black stripe. |
| 10 | Suppress exactly 45 stale white post and rail boxes in the duplicate render batch. The return view at 308 m is clear of the obstruction. The simulation still has its original collision records. |

[Frontage sources and reproduction](../../tools/sidewalk/town/README.md) include the free Poly Haven scans, plants and license. The overlay reuses the private American Suburb cache. No purchase, new account, new family image, external generation or upload of local material. No paid item emerged as a clear fix.

## People and control

[Local exports](../../tools/sidewalk/people/README.md) use the clothed Luke and third Junior fitting for Lyla from the [portraits study](https://github.com/paulmalmquist/space_dragon/blob/4e44796a/docs/reports/2026-12-29-floorplan/portraits.md). Only the relevant script was brought across. No scene retirement or shared-cast change. Blender 5.2.1 LTS ran offline with startup files and auto-execution disabled. The source hashes remained unchanged.

| Player check | Luke | Lyla |
| --- | ---: | ---: |
| Valid Unity Humanoid, bones in stream | 85 | 86 |
| Near / distant triangles | 91,169 / 14,828 | 117,638 / 19,547 |
| Provisional rest height | 1.107 m | 1.107 m |
| Leading walk / run speed, m/s | 0.93 / 2.59 | 0.852 / 2.32 |
| First eye / head rotation above 3°, source sample | 11 / 22 | 11 / 22 |

AvatarBuilder validates a calibrated pose. The Animator holds the Avatar with automatic playback off. The controller drives bones, solves hips, knees, ankles and toe roll, and applies breathing, blinks, separate glance clocks, hem movement and a spring-derived ponytail. Distant meshes omit separate lashes and facial morphs. Hair uses reduced ribbons. These are fitted movements with light secondary animation. Cloth and strand collisions are absent.

[Motion sources and tests](../../tools/sidewalk/motion/README.md) list all eight adult captures and their use. The data used in this project was obtained from mocap.cs.cmu.edu. The database was created with funding from NSF EIA-0196217. A fitted walk, sampled jog and run, standing shifts, takeoff, braking, turning and stair signals drive the child proportions. Transitions and steps adapt to input. They are not individual recordings of the children.

Luke takes off more quickly. Lyla looks around on a different clock and stays close to the leader. Neither has object recognition. Dad is absent from this two-child study, so staying near Dad specifically is unimplemented. Both can lead. The 37.27 m continuous strip beside lot 04 has end buffers and lateral travel over the verge and curb. It does not provide on-foot navigation across all six lots. The pair samples ground height and steers around each other. They can still be steered through scenery. Traffic, checkpoints, map and route logic are unchanged. The preview uses a memory store, with the parked van under its normal brake.

**1.5 m comparison**. The 12 images show the earlier playable and new versions straight on, at 38° and in profile, measured from the eyes under matched light and lens. The poses and outfits differ. The new skin, lashes and side profiles have more detail. The older hair silhouette looks cleaner, especially at Luke's fringe and above Lyla's ear. The last revision softened both hairlines and reduced the inward gaze. The new eyes still look fixed at times, and Lyla's tied hair differs from the older pigtails. Both are available locally for comparison.

## Rehearsals and changes after review

- **Drive.mp4** travels from 27 m to 145.67 m using normal steering and throttle. The camera cuts from cabin to chase at 15 seconds. The far bank, light and road changes came from the first two reviews. A palm still brushes the top of the chase view near the end.
- **Luke.mp4** and **Lyla.mp4** show a launch, walk, jog, run, stop, change of direction and another stop. Both reach the programmed speeds. The first camera path went behind a mailbox. It now rises in advance, and the children pass the ordinary pedestrian in single file. The adult can still overlap their silhouettes. Neither solo clip changed pixel content after the final companion correction.
- **Together.mp4** swaps control at 7 and 18 seconds. The earlier pass looked wrong near 27 seconds. Replaying the input in the numerical test found 19 mm of root separation. The follower now steps sideways on intent, before the leader has finished turning. The last Unity recording measured separate minima of 659, 889 and 687 mm over 0–14, 14–25 and 25–30 s. Both silhouettes briefly overlap in projection. The mailbox can cover parts of their legs near 13 and 20 seconds. Body separation does not prove hand clearance.
- All four are 900-frame 30.000 s H.264 videos at 1366 × 768. Fixed 30 Hz simulation and synchronous frame readback keep recording independent of rendering speed. FFprobe checked dimensions, rate, length and count. FFmpeg locally decoded the four at presentation speed with `-re`. I inspected one row per second at six samples per row alongside changes measured over all 3,600 frames. No duplicate consecutive frames. The tools expose still sequences, so I could not watch an uninterrupted moving picture at 1×. That visual check remains open. No family recording was used.

### Planted contact

Maximum observed displacement in mm. Each of the 54 weighted tread vertices per shoe is measured in world space against its first position while within 0.52 mm of the sampled surface, including heel and toe rolls. The visible subject is listed for solo runs.

| Run | Luke | Lyla | Result |
| --- | ---: | ---: | --- |
| Original fitted walk, adjacent flat pairs | 0.00212 | 0.00212 | 74 per child offline, different test |
| Solo films | 1.836 | 1.644 | PASS |
| Both, 30 s | 1.437 | 1.562 | PASS |
| Curb, 30 s | 1.414 | 1.399 | PASS, 18 height changes |
| Managed harness, largest value at 30, 60 or 120 Hz | 1.547 | 1.870 | PASS |

The original player has no equivalent interactive Daz pair. The independent level-floor check peaked at 1.709 mm. Contact passed the 5 mm limit in these cases. The ground model approximates curb edges under each shoe. It cannot exclude missed contacts between frames, a deep knee bend during a fast pivot or a shoe cutting into an edge.

## Graphics and timing

Tested runtime source **19c1ad9e** on lenovo/sidewalk. [Staging and commands](../../tools/sidewalk/README.md) describe the source selection for the existing nine-scene [SKYLINE](2026-12-30-skyline.md) Windows Mono player. Used the using-unity skill and its Unity CLI, build-run-test and Unity pipeline guidance. Unity's bundled Roslyn compiler rebuilt the affected runtime library on a private copy. No full Editor rebuild or cloud build. The old in-game build stamp identifies the host. The runtime DLL hashes below identify the actual change.

- Original SHA-256 `d8d05624f6456d6b8c01aa99982842d72fb206f09f0298ddf84a791511e9c11a`.
- SIDEWALK SHA-256 `ca48b1aeb012d8fea38a93b83de8d1360a8b8afe23df3f0f0f89e8a1aa92f836`. Play directory 1,085,555,337 → 1,145,488,056 bytes. All ten added C# source hashes agree with the private compile manifest after normalizing line endings. Original SKYLINE is unchanged and is the rollback.
- The first 15 reference frames and the later baseline matched byte for byte. Five stations at each eye height, two cabin, two chase and the return all matched camera position, rotation and field of view. Mean stationary draw calls 3,326.8 → 3,438.4. Mean triangles 1,836,709 → 1,968,527. All 83 lot transforms and 1,759 obstacle or collider records matched. The geometry checks do not establish identical behavior on every route.
- Lenovo Ryzen 7 5825U, integrated AMD Radeon Graphics, Direct3D 11, Windows Unity 6000.6.7f1, Ultra, 1366 × 768 windowed, render scale 1. Stills use the host's 4× MSAA and 120 m shadows. Walking uses FXAA, one shadow cascade to 23 m, fog range 35–83 m, far clip 86 m, LOD bias 1. Driving uses 2× MSAA, two cascades to 53 m, far clip 205 m, LOD bias 1.25. Existing probes. No new lightmap bake.
- Timing uses unscaled elapsed time between end-of-frame samples for 60 seconds, after 150 warmup frames. Uncapped, VSync off, no encoding or readback. Two repeats of the pair sequence per run. Camera projection checks the feet and head, without testing intervening pixels. The control run uses the new pair on the original street with `-before`. The absolute gate is at least 95% below 16.7 ms and zero above 33 ms. No load, camera-mode change, CPU/GPU breakdown, texture memory or lightmap allocation measurement.

| Run | Frames | Median / p95 / p99, ms | Slowest 1% mean / worst, ms | Under 16.7 ms | Over 33 ms |
| --- | ---: | --- | --- | ---: | ---: |
| Original street with pair | 11,882 | 5.00 / 6.41 / 7.33 | 7.84 / 9.74 | 100% | 0 |
| Upgraded, ca48b1ae | 7,012 | 8.28 / 11.46 / 12.24 | 12.66 / 13.93 | 100% | 0 |

All rows in both recordings had focus, both characters projected inside the view, and no reported van hit. This run passed with 1.706 mm peak Luke slide and 1.671 mm for Lyla. The lowest recorded gap was 625 mm. Control peaks were 2.248 and 2.129 mm.

The first prototype missed the target at 21.64 ms p95 and 45.68 ms worst, including 14 intervals above 33 ms, while another heavy job ran. The next pass reduced foliage complexity and shortened walking shadows. One intermediate run on ab78fe31 still missed at 92.71% below 16.7 ms with one 38.54 ms frame. An isolated repeat reached 99.80% with a 25.25 ms worst. These failures rule out promising the same result under other workloads.

## Other checks and limitations

| Check | Result and scope |
| --- | --- |
| Player input and persistence | PASS. An isolated Unity Input System keyboard drove the same player input handler. Walk, held Tab for one switch, Shift, pause and resume, reset, F, throttle, cabin to chase and Space after returning to the walk. No native keys sent to other applications. A Memory CheckStore was used. |
| Private data and geometry | PASS. Both SDC1 records, the 24-mesh SWF1 cache, paired tread skinning, avatar validity, LOD counts and SDG1 capture inputs checked. No private player media, locations, pack or character data staged. |
| [Managed replay](../../tools/sidewalk/motion/checks/Check.cs) | PASS at 30/60/120 Hz. Walking, two curb directions, braking, reversals, switch, reset, independent floor and passing distance. Arithmetic harness only. |
| dotnet test | PASS. TownDriveStateTests 40/40, HousesTests 8/8, StreetPropsTests 10/10. A first Town Drive run with relocated build output could not find nine fixtures. The normal project output path resolved those failures. |
| Python foundation | PASS in an isolated export of cb334eb2 with unchanged tests and locally verified LFS fixtures. `python -B tools/check_foundation.py` and `python -B -m unittest discover -s tests -p 'test_*.py' -v` ran. 132 passed, three Windows symlink privilege skips. `python -B tools/verify_family_references.py` verified 18/18 in the existing checkout with matching inventory and verifier. No new family copies. |
| Local gallery | PASS. Headless Edge decoded all 42 private images, cycled through all 21 choices and tested wraparound, buttons and the draggable divider without network access. |
| Other targets | NOT TESTED. No Unity Editor EditMode run, new full scene export, WebGL gameplay, deployment, other device, physical keyboard playthrough, controller, blind or family review. Unrelated npm browser prototype builds stayed outside the SD-200 exception. No CI pass claimed. |

### Local evidence and recovery

Paths below are names inside the private SIDEWALK working directory. Do not commit or sync its contents. The [staging notes](../../tools/sidewalk/README.md) describe modes, dependencies and flags. One Unity player at a time, protected by the Lenovo coordination mutex and active-run log.

- `before2` and `newBefore` hold original and repeat reference sets. `lake` and `faces5` are the selected stills. The final runtime's `proofViews` and `proofFaces` reproduced all 27 PNGs byte for byte.
- `clearDrive`, `clearLuke`, `clearLyla` and `clearTogether` each contain the video, frame trace, time-based review sheets, review output and frame changes. `clearSteps` and `clearInput` hold curb and keyboard tests.
- Run `python -B tools/sidewalk/check_review.py "$private/newBefore" "$private/proofViews" "$private/streetControl" "$private/streetFinal"`. Use `python -B tools/sidewalk/package.py "$private"` after the local review. The packager verifies the library, private input and output digests, frame traces and image counts. Start SKYLINE separately for the original game.
- Branch only, with source and safe text under `tools/sidewalk/`, the inbox entry, decision, report and dated receipt. No merge into main or build/together. No private binary or image uploads. No release, likeness or distribution approval.

## Next three fixes before widening

1. Rework the older house at 131 m first. The large side wall still reads as a flat box. Deepen the openings and roof returns and replace the uniform dark panes and parked glass highlights with locally captured reflections.
2. Refit the actual hair guides over Lyla's ear and Luke's fringe. Check them at 1.5 m against the older hair, then vary eye focus by what is actually in view. The current clocks repeat.
3. Give turns and curb landings more variation. Test abrupt reversals on the curb, hold the camera clear of the mailbox for the whole stride and verify knee and hand clearance continuously. Keep the measured foot locks and passing regression.

## Tracking updates

SD-209 follows SD-195 and the narrow SD-200 exception. SD-201 through SD-208 were already reserved on other lines. The shared ledger, status and roadmap remain with their respective writers under the Astra concurrency rule. Owner review and release remain open.
