# SD-167 · Graphics and performance verification

December 27, 2026 (ET) · [Decision](../decisions/2026-12-27-graphics-performance.md) · [Working standard](../engineering/GRAPHICS_AND_PERFORMANCE.md)

**IMPLEMENTED** in the local working tree on `feat/town-drive-lab`, base `70e424d3bb85805872bfb4966e01de1a041d22af`. The checkout was clean and one commit ahead at intake. The [shared ledger](https://github.com/paulmalmquist/space_dragon/blob/82251e7ee979148343e7cdfb35b76f9834990aa6/docs/project/IDEA_LEDGER.md) identified SD-167 as next. Shared production work is newer than this checkout. No other worktree was edited.

Changed paths include the decision, standard, this report, `AGENTS.md`, asset pipeline, quality gates, verification template, inbox, ledger, status, roadmap, current milestone, [study generator](../../tools/build-window-study.py) and [surface tests](../../tests/unity-surface-packing.test.mjs). Generated art and viewer stay local. Windows, Python 3.14.4, Node 24.15.0, npm 11.12.1, Blender 5.2.1 LTS.

## Tutorials

Read the description and complete English YouTube transcript of [Isto Inc., The Beginners Guide to Creating Realistic Graphics (In Unity)](https://www.youtube.com/watch?v=fBQvL5YR3eg), published November 2, 2024. The caption request returned empty data. YouTube’s transcript panel then supplied all 22 chapters. The [standard](../engineering/GRAPHICS_AND_PERFORMANCE.md) links the relevant times. No video, transcript, third-party sample project or purchase is required by the game.

| Follow-up evidence | Applied lesson |
| --- | --- |
| [What are Trim Sheets?](https://www.youtube.com/watch?v=uUJShalzWy8) and [What Is Channel Packing?](https://www.youtube.com/watch?v=HANAToqXy6A), transcripts | Plan strips around repeated architectural parts. Check mask semantics for the actual shader. The example RMA order would give the wrong values in the two project paths. |
| [One-minute lighting lesson](https://www.youtube.com/watch?v=NOv31HSqs6U) and [Light probes, 05:23–07:36](https://www.youtube.com/watch?v=_E0JXOZDTKA&t=323s), transcripts | Separate static contributors and dynamic objects. Sample both sides of a change in lighting. Leave the legacy post-processing setup and sample bake values out of the URP defaults. |
| [Blender to Unity LOD, 00:09 and 06:08](https://www.youtube.com/watch?v=v1xBGuxTqfI&t=9s) and [baked reflections, 03:33](https://www.youtube.com/watch?v=NIAG2QsLqsA&t=213s), chapter listings only | Transcript unavailable for these two. Used [Unity LOD Group](https://docs.unity3d.com/6000.0/Documentation/Manual/class-LODGroup.html) in place of the retired 2019 Learn LOD lesson, plus [reflection refresh modes](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Rendering.ReflectionProbeRefreshMode.html). |
| [Unity’s Spotlight Tunnel lesson](https://learn.unity.com/course/creating-believable-visuals/tutorial/creating-believable-visuals) and [Creative Core Lighting](https://learn.unity.com/mission/creative-core-lighting), selected reading | Apply the pipeline comparison and separate sky, direct light, bounce and reflection tests to the existing project. No claim of completing the course or every optional video. |

## Worked example 1 · The window

An original 3.0 m wide × 2.8 m tall wall section uses a recessed blue panel, frame, sill and shutters. The near version has bevels, hardware and slats. The far version uses plain shutters. Both have a floor-centre pivot, unit scale, one primitive per mesh, one painted material, one 512 × 512 trim sheet, no rig and no clips. No photos or external art. These are study meshes. The blue panel stands in for glass.

| Export | Triangles if selected | Bytes |
| --- | ---: | ---: |
| v001 near / far, standalone with 16-bit PNG each | 3,212 / 168 | 1,426,376 / 1,194,596 |
| v002 near / far, standalone with 8-bit PNG each | 3,212 / 168 | 529,884 / 298,100 |
| v002 combined, one 8-bit PNG | Select one level | 542,404 |

**Result.** Dropping slats and bevels reduced selected triangles by 94.8%. Packaging the two v002 meshes together saved 285,580 bytes versus separate v002 exports. The embedded 284,968-byte image matched in all three v002 files. The two nodes occupy the same position. Select one renderer per view. Drawing both together would cause overlapping surfaces. No Unity LOD Group was installed.

**Reproduce** from the root with a fresh version for each run. Blender ran as an isolated background process with factory settings. v001 was retained before revising the generator for the v002 combined export. No shared Blender scene was opened.

```powershell
& 'C:/Program Files/Blender Foundation/Blender 5.2/blender.exe' --background --factory-startup -t 2 --python-exit-code 1 -P tools/build-window-study.py -- v002
foreach ($name in 'Window','Window_LOD0','Window_LOD1') {
  $file = "assets/game/local/studies/sd167-v002/$name.glb"
  node tools/asset-inspect.mjs $file
  npx.cmd --no-install gltf-transform validate $file
}
```

**VERIFIED.** Blender reopened the saved source, imported the combined GLB and checked both names, dimensions, pivots, UVs and material count. glTF validation reported zero errors or warnings for all five exports. Local SHA-256 identities follow.

- `assets/source/local/studies/sd167-v002/Window.blend` — `7d1f8cbaa0b0bcc9589051df82a7aeb0daa393710e4fcf56c0a259da2964d761`
- `assets/game/local/studies/sd167-v002/Window.glb` — `a04e5ba11d5461869481b70a1a144584850df097c407e473e166041270095109`
- `artifacts/sd-167/view/window-study.html` — `ea35f1939825478dccce3e36da0626c90fa85d61ef98fb8fc378b1960f76f046`

**Interactive check.** `node artifacts/sd-167/build-preview.mjs` bundled the combined GLB and local Three.js in a standalone study. The browser disallowed direct file navigation. Tested over a temporary loopback server serving only the page at `127.0.0.1:5373/window-study.html`. At 5.8 m the near shutters and deeper ledge were distinct, especially from 66°. Faint joints remain in the beveled wall. At 27.7 m the outlines and pane divisions were similar but shutter contrast differed. Camera distance, view angle, sun direction and reset worked. Only a license comment was appended after this test. No play distance or automatic switch threshold was selected.

## Worked example 2 · Material and light audit

**VERIFIED at source.** [First Contact’s preparation code](../../tools/unity/prepare-assets.mjs) writes smoothness to alpha. The new tests checked every one of 4,194,304 texels across four 1024² masks for zero metallic and alpha equal to 255 minus the roughness green byte. They checked linear import, alpha retention, material binding, smoothness source and the empty occlusion slot. The organic v007 GLB instead binds occlusion and metallic-roughness to the same texture for skin and membrane, indices 1 and 4 respectively. The standard distinguishes both conventions.

[FirstContactProject.cs](../../unity/SpaceDragon/Assets/SpaceDragon/Editor/FirstContactProject.cs) configures a 512-pixel sky-only reflection probe with scripted refresh, a directional key, point lights and three ambient colors. A sky capture cannot show room walls. The proposed doorway trial separates diffuse and specular checks. No new bake or probe configuration was applied.

## Worked example 3 · Time the correct minute

**VERIFIED by reanalysis** of the [recorded METEOR Windows player](https://github.com/paulmalmquist/space_dragon/blob/483107a5ded6444e71a6fc46e87df959f596b292/docs/reports/2026-12-27-echo-street-review/README.md#mapped-street-timing-and-blind-review) at `90d79efe`. Lenovo, AMD Radeon Graphics, Direct3D 11, Ultra, 1366 × 768, Unity 6000.6.7f1, GUID `49a3a7631acf4f2498d0d9db845ce84d`. Both runs were complete with recording and fixed step off. Render scale and frame cap were not independently verified.

| Stored interval window | Frames | Median ms | p95 ms | p99 ms | Slowest 1% mean ms | Worst ms | >33 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Signs, first journey minute | 8,305 | 7.02 | 10.20 | 12.15 | 14.19 | 27.81 | 0 |
| Signs, first driving minute | 9,228 | 6.13 | 9.69 | 12.05 | 16.43 | 40.27 | 6 |
| Signs + edges + wires, first journey minute | 8,670 | 6.70 | 9.41 | 12.16 | 17.32 | 28.08 | 0 |
| Signs + edges + wires, first driving minute | 9,687 | 6.04 | 8.70 | 10.13 | 12.38 | 20.15 | 0 |

The journey starts on foot. Driving begins about 22.33 seconds later, so the journey minute missed six long frames in the baseline. The repeat met the driving goal. One repeat cannot establish what caused the difference. The existing `04-curbs.png` pair from `street-0` and `street-edges` showed a clearer curb and median while nearby windows remained flat. These historical measurements do not test the new window.

To reproduce with those local captures, read `run.json` and `intervals.csv` under `C:/Projects/sd-phase0/artifacts/lenovo-quality/{v002-pass1,v002-vote}`. The CSV SHA-256 prefixes are `3e6c68e2d274` and `7325348750ed`. Start at row one for journey or the first `driving` row for street. Accumulate positive intervals through the first frame crossing 60 seconds without crossing segments for street. Use the [standard’s percentile method](../engineering/GRAPHICS_AND_PERFORMANCE.md). The windows measured 60.001–60.005 seconds.

## Repository checks and release

| Command | Result and boundary |
| --- | --- |
| `node --test tests/unity-surface-packing.test.mjs` | PASS, four material checks |
| `node tools/unity/prepare-assets.mjs --verify` and `node tools/unity/prepare-violet-dragon.mjs --verify` | PASS, 19 imported assets and organic v007 at 263,352 triangles and 15 bones |
| `$env:SPACE_DRAGON_NATIVE_CHROME='1'`, `$env:SPACE_DRAGON_TEST_PORT='5193'`, `$env:SPACE_DRAGON_PREVIEW_PORT='4193'` then `npm.cmd run check` | PASS, 241 units, typecheck/build, 49 development and 9 production browser tests, 18 reference inventory checks. Retained labs only. Log at `artifacts/sd-167/npm-check.log` |
| `python -m unittest discover -s tests -p 'test_*.py' -v` | PASS, 43 passed and two symlink cases skipped for missing Windows privilege |
| `python tools/check_foundation.py` and `git diff --check` | PASS. Also checked local link targets in all 12 changed Markdown files with `tools.check_foundation.link_errors` and ran `python tools/verify_family_references.py` independently. |

**Shared handoff.** Local `artifacts/sd-167/SD-167-build-together.patch` targets `build/together@4e2c55a6`. Its shared ledger change preserves the later entries and the existing asset files used by the new tests are identical. Check the destination ledger for a competing ID before integration. No other branch was updated.

**NOT TESTED** in this task — Unity EditMode, new Windows or Web player builds, lighting bake, in-game LOD transitions, new GPU timings, endurance, controller or touch. Another worktree was using Unity during the task. No shared Editor or build started here. Human review and approval for release remain open. No commit, push, deployment, asset promotion or runtime setting change. Recovery is to keep the existing player and omit the study. The next proposed comparison is a single façade from the cabin using the shared route gates.
