# Local Unity playtest setup — November 18, 2026

## Scope and artifact identity

The owner requested the setup needed to unblock Space Dragon's Unity review. This work verifies the existing Windows toolchain and prepares local players in an isolated worktree. It does not attach this computer to a cloud task, publish artifacts, or verify a cloud-only revision.

- Original checkout: `C:\Projects\space_dragon`, branch `feat/town-drive-lab`, commit `70e424d3bb85805872bfb4966e01de1a041d22af`, with extensive pre-existing Town Drive and Luke changes. Preserved in place.
- Test workspace: `C:\Projects\space_dragon\artifacts\unity-setup\worktree`.
- Tested source baseline: detached `fcfebfad8d7169a1e2fa5004c9bc50a83463637f`, published branch `claude/keen-ritchie-ogadaj`, [draft PR #36](https://github.com/paulmalmquist/space_dragon/pull/36).
- Requested cloud revision: `refine/luke-controls@3c76fd6`, reported by the separate cloud task. **BLOCKED / NOT TESTED:** absent from local objects and remote heads; GitHub reported no such commit. The cloud-only `/workspace/shared/luke-unity-refinements.patch` was not available locally. This baseline is not a substitute for that refinement's verification.
- Later recovered cloud history confirms `claude/keen-ritchie-ogadaj` as its starting branch, followed by cloud-only `2226da3`, `47876bf`, `2aa2ef0` and `3c76fd6`. None of those refinements was reconstructed from summaries or relabeled as present here.
- The older local `Builds/LukeWeb` belongs to LukeDistrict and was not used as Playground/Arena evidence.

## Setup changes

The exact Editor was already installed at `C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Unity.exe`, product version `6000.6.7f1_b22767f04f04`. Both `WebGLSupport` and `windowsstandalonesupport` were present. Node `v24.15.0` and Python `3.14.4` were available. No new installation, purchase, account, license acceptance, hosting change, merge, push or deployment was performed.

The first asset verification failed because Windows checkout converted the two generated `playground-kid.gltf` files and two `LICENSE-Microsoft-Rocketbox.txt` files to CRLF. Each original Git blob and its LF-normalized checkout exactly matched the existing provenance hash. Scoped `.gitattributes` rules now keep these four files LF; the checkout files were restored to those proven bytes. No asset was regenerated and no provenance hash was changed.

The first actual scene setup then failed with `FileNotFoundException: Missing hero texture`. The source's GUID-only PNG metadata upgraded to cubemaps (`textureShape: 2`). `ConfigureHeroTextures` now explicitly selects `TextureImporterShape.Texture2D` before reimport, and the exception identifies the exact missing path. The eight Editor-authored PNG metadata files preserve their original GUIDs and now record `textureShape: 1`. This is an import repair, not a gameplay or art redesign.

Both first Windows builds succeeded, but the first Playground native launch logged `InvalidOperationException: Cannot set PlaygroundURP Render Pipeline Asset when there is no current RenderPipelineGlobalSettings`. Setup had correctly restored the shared project's unset default pipeline before packing, which allowed URP settings to be omitted. Both builders now use the existing `PipelineScope` throughout `BuildPipeline.BuildPlayer`, selecting the private lab pipeline while packing and restoring prior settings afterward. No runtime gameplay code changed. The initial build receipts are retained under `artifacts/unity/*-build-before-pipeline-fix.json`, and the failed launch log is `artifacts/unity/playground-native-smoke.log`.

Unity is invoked with the existing runner in hidden batch mode, sequentially, with its active-Editor guard. The initial batch startup resolved the existing entitlement and successfully updated its license. A preceding access-token refresh warning did not prevent entitlement resolution. No credential or license file is included in this receipt.

## Checks

Completed results follow. Build success, native startup and observed input remain separate.

| Check | Result | Evidence / limitation |
| --- | --- | --- |
| Remote and local revision lookup | BLOCKED for `3c76fd6` | Published baseline recovered; exact cloud patch still needed. |
| `npm.cmd run unity:playground:verify` | PASS after checkout fix | Unity 10 model files, browser 8 model files, generated Playground/Arena exports and Unity metadata. Initial provenance failure retained above. |
| `git diff --check` after checkout fix | PASS | Scoped `.gitattributes` addition only at that stage. |
| Existing activation during hidden batch startup | PASS | `artifacts/unity/playground-setup-20261118-142249-836-29676.log`; successful entitlement resolution and license update. |
| First Playground scene setup | FAIL, repaired | Same initial log: missing hero Texture2D; cubemap upgrade diagnosed above. |
| Playground setup after import repair | PASS | `playground-setup-20261118-142810-143-22728.log`; fresh `Builds/playground-setup-receipt.json`: 52 bones, 8 blend shapes, height 1.4504 m, four clips with 176/37/23/19 frames, correct left/right, pod and sky used, notes empty. |
| Arena setup | PASS | `playground-arena-setup-20261118-142922-227-12832.log`; fresh receipt: 12 solids, 6 climbs, 3 anchors, 13 robots, 6 pickups, 52 hero bones, notes empty. |
| Unity EditMode tests | PASS, 31/31 | `playground-editmode-20261118-142959-885-33256.xml`, `SpaceDragon.Traversal.Tests`, zero failed/skipped. This is the published baseline's test count, not the cloud task's reported 37. |
| Optional reference-assembly compile (`npm.cmd run unity:playground:compile`) | BLOCKED at restore | `NU1100` for `UnityEngine.Modules 2021.3.33` and `Unity3D.SDK 2021.1.14.1`. No reference compile pass claimed. Actual pinned-Editor compilation and EditMode execution above succeeded independently. |
| Initial Windows players | Builds PASS; Playground startup FAIL | Build logs `playground-windows-20261118-143040-068-29804.log` and `playground-arena-windows-20261118-143306-851-24372.log`. Native startup failure diagnosed above; these first players are superseded by the rebuild. |
| Intermediate pipeline-fix compile | FAIL, corrected | `playground-windows-20261118-143603-803-26524.log`: CS0246 for an unqualified URP type in the Arena partial. The final scope uses the already imported `RenderPipelineAsset` base type. |
| Original checkout preservation | PASS | SHA-256 comparison of all 4,526 pre-existing modified/untracked files: zero changes, zero inventory delta; still `feat/town-drive-lab@70e424d`. Evidence outside the worktree: `../main-checkout-preservation.json`. |
| Rebuilt Playground Windows player | PASS | `playground-windows-20261118-143641-646-27324.log`; final receipt reports 162,181,970 bytes, 45.2123 seconds, `StandaloneWindows64`, `Succeeded`. |
| Rebuilt Arena Windows player | PASS | `playground-arena-windows-20261118-143808-225-30804.log`; final receipt reports 154,299,786 bytes, 10.2500 seconds, `StandaloneWindows64`, `Succeeded`. |
| Final native startup logs | PASS for initialization only | `playground-native-final.log`, `arena-native-final.log`: Unity 6000.6.7f1, Direct3D 11, AMD Radeon (TM) Graphics, driver 31.0.21914.9003; no Exception/Error/Failed matches. Both processes responded. This does not establish rendered frames or gameplay. |
| Playground native visual/input smoke | BLOCKED / NOT VERIFIED | A 1280x720 window titled `Space Dragon Unity Candidate` appeared. The desktop capture was black; activation returned `failed to activate captured window`, including after refreshing the window binding. No successful input outcome was observed. Do not assume the black capture is solely a capture-tool problem; inspect the player directly. |
| Arena visual/input smoke | NOT TESTED | Hidden startup/log check only after the Playground activation failure. No visible rendering or input claim. |
| Shared render configuration restoration | PASS | `git diff --exit-code -- unity/SpaceDragon/ProjectSettings/GraphicsSettings.asset unity/SpaceDragon/ProjectSettings/QualitySettings.asset unity/SpaceDragon/Assets/UniversalRenderPipelineGlobalSettings.asset` returns 0 after final builds. |
| Repository foundation and Python checks | PASS with skips | `python tools/check_foundation.py`; `python -m unittest discover -s tests -p 'test_*.py' -v`: 51 tests, 49 passed, two symlink cases skipped because the host lacks symlink privilege. Not gameplay checks. |
| Final diff whitespace | PASS | `git diff --check`. |
| Owned process cleanup | PASS | No Unity Editor, LukePlayground or LukeArena process remained at handoff. |

Build identities are recorded for all **396 files** in `C:\Projects\space_dragon\artifacts\unity-setup\build-manifest.json` (SHA-256 `61b2cbaf3bd64519680cf17bec6650576370d2cfedbdbceefe57a4545da9e6ea`). The identical Unity bootstrap EXE hashes alone do not identify the two distinct game builds; keep each whole player folder together.

The setup patch contains the scoped line-ending rules, two Editor source files, eight Editor-authored PNG importer metadata files and the documentation updates. Generated scenes/materials/clips remain available in this worktree and can be regenerated. The glTF importer metadata retains earlier import diagnostic entries and is excluded from the proposed patch; the original glTF payload and provenance are unchanged. Import logs also retain glTFast skin-stream warnings. These are not silently converted into an art-quality pass.

## Reproduce

From the test workspace, finish each Editor command before starting the next:

```powershell
npm.cmd run unity:playground:verify
powershell -NoProfile -ExecutionPolicy Bypass -File tools/unity/run-playground.ps1 -Action setup
powershell -NoProfile -ExecutionPolicy Bypass -File tools/unity/run-playground.ps1 -Action arena-setup
powershell -NoProfile -ExecutionPolicy Bypass -File tools/unity/run-playground.ps1 -Action test
powershell -NoProfile -ExecutionPolicy Bypass -File tools/unity/run-playground.ps1 -Action windows
powershell -NoProfile -ExecutionPolicy Bypass -File tools/unity/run-playground.ps1 -Action arena-windows
```

Use `-Action play` or `-Action arena-play` after the respective successful build to open an interactive native player. The original [runbook](../engineering/UNITY_PLAYGROUND_HANDOFF.md) has controls and review criteria. Web build support being installed does not establish a passing Web build or browser playtest.

## Review and release boundaries

Human swing feel, combat readability, near-cover camera, visual approval, audible mix, physical controller, sustained performance and the exact cloud revision remain separate checks. No release or public redistribution approval follows from these local setup checks. No commit or push was requested or made.

Web module presence is verified; a Web build and browser play were NOT TESTED. The full legacy `npm run check` and family-photo inventory were not rerun because no legacy gameplay or photo content changed. The optional reference-assembly restore failure remains separate from the passing real-Editor builds/tests. Next: inspect the native players on an available desktop, and obtain the exact cloud patch or commit before reviewing that revision. The local Editor is not automatically available to the separate cloud task.
