# First Contact · The walk home

[SD-102](../../ideas/INBOX.md#play-the-first-minute-while-paul-writes) · December 18, 2026 · Playable browser opening · Unity candidate awaiting Editor verification

Paul asked for work on the opening while he writes. The question for a playtest is simple. After the transmission breaks up, can someone find the pod, make a discovery and bring it home without being told where to go?

## Play the browser build

With Node 24 and the public Git LFS assets, run `npm ci` and `npm start`. Open the printed local address in Chrome or Edge. Use a fresh browser profile to see the beginning without disturbing another player's progress. Choose **Start with sound** or **Play quietly**.

| Moment | What to try | What should happen |
| --- | --- | --- |
| Launch night | Press Space once. | The computer signal breaks up, an impact sounds with audio enabled and the light outside identifies the pod. |
| Find the pod | Hold W or the walk control. The left stick also works. | The shoulder camera clears the patio. Dad travels alongside the child without blocking the door. Stop anywhere or turn around. |
| Discover the suits | Press Space to open the pod, then once per suit. | Five illustrated cards show each role. The child looks toward the raised projection. |
| Lyla's scan | Move Right to the diamond, then Space. Try another panel first. | A miss gives guidance. Help can point to the diamond. One symbol is stored. |
| Bring it back | Reload, choose Continue and hold W toward the desk. | The map appears on the monitor and marks the preschool. Reload again to check the result. |

Pressing Space during either walk takes the whole family to that landmark. H starts or repeats narration. F1 offers help at the signal and scanner. Escape pauses. Walk around is separate practice. Story saves use the current landmark and suit count. A reload during a walk starts at that leg's origin. The game places no time limit on these actions.

The portable desktop edition bundles the scene, rig, textures, codec workers, sound and notices. It drops the other labs and uses only local English voices when available. Keep the same browser profile and file location for local progress. File storage policies vary between browsers. The town map ends this build.

To reproduce the portable build from the same checkout, run the following commands. The second command uses Playwright Chromium, or set `FC_CHROME` to the installed executable. The HTML, source checksums, verification results and screenshots stay in the ignored `artifacts/first-contact-offline/` directory.

```sh
node tools/first-contact/build.mjs
node tools/first-contact/check.mjs --full
```

## Six connected changes

| Area | What changed | What still needs a decision or test |
| --- | --- | --- |
| Home and street | [H01–H06](../../ASSET_CHECKLIST.md#house-register) inform the desk, sofa, stairs, shade, patio, pool boundary and yard. The computer has launch, signal and map states in the browser. | Review proportions at the desk, threshold and lawn. The downstairs workstation is staging. Street and neighboring houses are still studies. |
| Family | Licensed [child](../../public/assets/playground/hero/PROVENANCE.json) and [adult](../../public/assets/drive/pedestrians/PROVENANCE.json) stand-ins. Gaze, reaching and the adult's route respond to the trip. The five illustrated cards are concepts. | No family likenesses. Lyla's finish is temporary. Adult following and illustrated suit cards are in the browser. They do not establish the mission sidekick system. |
| Movement and camera | Steering through the actual doorway, manual look, recovery, an assisted route and a camera facing home for the return. | Check for clipping, comfort and unintended input using a physical controller on Windows. |
| Dragon and combat | The Core projects an incomplete animated schematic. The separate Unity Dogfight lab now resolves incoming missile direction relative to the pilot. | The diagram is a clue. Keep production hull approval, flight and encounter testing separate. |
| Progress | Pod, scan and map have recoverable checkpoints. The browser stores five suit introductions and keeps the practice inventory separate. | Test a real component, installation and next-day Continue when the first mission is connected. |
| Music and sound | A provisional G–E–A phrase, indoor and outdoor layers, steps, impact, opening and scan sounds support the pictures. Browser audio ducks for speech. | Listen on the family speakers. Keep final dialogue, music and timing open for the story. |

## Evidence

Base `dfe73904ed3d8899f3c7f77ea81aff3537ea0e6b` plus this change. Tested locally on Linux with Node 24, .NET 8 and software-rendered Chromium. The standalone HTML SHA-256 is `70ceca2d931f7d83043810f0f1f789af5bdb4d545b3f122708c4af247825b549`. No raw house footage, route imagery or family portraits are included in that file.

| Check | Evidence |
| --- | --- |
| Browser build and unit checks | TypeScript and production bundle passed. All 351 tests passed with `npm run test:unit`. |
| Journey | [First Contact browser regression](../../tests/first-contact.spec.ts) observed both crossings with held W and a held pointer, restored the stored scan and completed map, and preserved the practice save. |
| Browser input | The real walk, assisted keyboard shortcut, paused help with both action keys, narration, narrow viewport, two simulated controller paths and welcome selection passed in focused Chromium runs. The unassisted scan test holds the idle clock during expensive screenshot capture. The pause tests exercise the real hint thresholds. |
| Standalone desktop | PASS in offline Chromium 158. Both keyboard walks, five suits, scan, map and map reload. Zero outside requests and zero browser errors. Low graphics setting, no hardware frame-rate claim. |
| Sound | Synthesized samples compared across browser and C# for all nine sounds. Browser audio activity, silence on pause and mute, and the scanner cues were checked separately. Actual speaker mix and narration quality need a human listener. |
| C# rules | 20 First Contact and 281 Dogfight tests passed outside the Editor, including repeated actions, interrupted saves and threat bearings. |
| Reference builds | The First Contact runtime and EditMode test sources compiled under both desktop and WebGL symbols. The harness uses Unity 2021 reference assemblies and input substitutes. It does not execute the Editor, shader, camera physics or player. |
| Assets and foundation | 19 imported candidate assets, Playground export and metadata verified. All 51 Python tests and the 18-file reference inventory passed. |

The [review register](../../REVIEW_ENVIRONMENTS.md) lists the other environments and their pending checks. The short demonstration uses 50 ms simulation steps with the browser on Low. The sound effects and music were mixed separately from the game samples. This capture cannot establish frame rate or end-to-end audio latency.

## Unity and review

Run [setup, test and player builds](../../unity/SpaceDragon/README.md#reproduce-the-candidate) sequentially in the existing Windows project. Check that setup reports the generic stand-in. Unity goes from the opening to the walk, pod, three-panel scan and home connection. Use M for audio, Right to select the diamond, then Space. The scanner helps after two misses or a wait. Walk back when the camera turns and press Space at the computer. Verify both reloads with the updated [Unity browser check](../../tools/unity/verify-browser.mjs).

No Unity 6 player was produced here. The checked-in scene needs regeneration to attach the character. Human review of the art, Lenovo performance, physical controls and the [family playtest](../PLAYTEST_FIRST_CONTACT.md) is outstanding. Nothing was deployed or approved for release. Keep [Relay Run](https://github.com/paulmalmquist/space_dragon/pull/38) isolated until its own review.
