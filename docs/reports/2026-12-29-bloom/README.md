# BLOOM · Luna opens the armour · December 29, 2026

## What to play

Open **Space Dragon Bloom → Watch.html** in Downloads on the Lenovo. Choose **Replay the action at ½ speed** to jump to the work at 8.18 s on Luna, the cast at 9.45 s on the racer or the pull at 8.26 s on Luke’s plate. Each clip includes launch and recovery at normal speed. See the [owner direction](../../decisions/2026-12-29-luna-pressure-lock.md) and [controls](../../gameplay/SUBSYSTEM_TARGETING.md).

The Windows switches are `-largeCraft` for Luna and `-largeCraft -lukePlate` for Luke on the plate in a development build. Select the heart, lock it, press **B** and fly with **WASD**, **R** and **F**. Hold **Space** at the lock. The dragon gets the final shot. The new actions do not enable the lab by default.

## Scope and evidence

**IMPLEMENTED** on `lenovo/bloom` at `8a2dd26e`, based on `build/together` at `670ed516`. This includes the recent hatch and racer camera work. The cockpit session owns the next Editor build. BLOOM reserved the local player slot from 08:26 to 08:44 ET, released the mutex and left the shared project and original players alone. Rollback is the pre-BLOOM Dogfight files at the base revision. Revert the BLOOM change as a unit to remove the resource and its reader together.

- The right wrist drives the piston. The left reaches for a pop-out handle. Each stroke feeds two advancing fronts and side branches. Droplets retain their original latch frame when the lid flies away. A local work light changes colour as the seal expands. Three pump sounds and a release run through the existing audio path.
- The pressure signal reads held work. Pausing work holds the fill until input resumes or existing help intervenes. Only the final stroke awards the breach. A 0.42 s outward impulse carries Luna clear before she flies back. Recall alone gives no impulse or damage. The spring, lock, 12 s firing window and follow-up still use the original combat rules.
- Luke uses blue shell paint, a sealed visor and his earlier suit. Palm and boot plumes have separate hot cores and blue sheaths. Steering, thrust and braking redistribute their lengths. A closing-speed estimate starts the grapnel cast up to 320 ms before the existing catch. The tip pays out on a slack, wound cable. The long cable rewinds and two shorter lines take separate purchase for the yank. These meshes exert no extra force.
- Compare the local `artifacts/slingshot/current/Luna.mp4` and `artifacts/bloom/current/Luna.mp4` in the BLOOM worktree. At 3.68 s the new plumes show all four ports. At 7.17 s the approach shows the service collar. The former dark overhead view at 9–10 s now shows the inlet, advancing fluid and its release. The first test lid crossed the helmet. The final lid exits sideways with the trailing edge lifting.

### Tripo provenance

The cooperating cockpit session submitted one mechanical text-only job for BLOOM through Paul’s Tripo connection. Task `01a2c201-8759-748d-8421-f7dcd9a1800c`, model `01a2c203-61e3-770e-bf88-84fbbd0e48b0`. Estimate 30 existing credits, final charge unverified. No purchase, family upload, signed URL or raw model in this commit. The 917,636-byte private GLB is under `artifacts/bloom`. SHA-256 `97d61a7a1584a0752a3535324458e48fd3c142f2be708d656d45cdda027eafc0`.

Repack to a fresh output with `node tools/tripo/pressure-plate.cjs pressure-plate.glb pressure.bytes --front=+X --to=-Y --faces=6500` after installing the repository dependencies. The front faces the pilot. The packed resource has 4,301 vertices, 6,348 triangles, a 512 × 512 colour texture and no separate surface mask. The shader uses a metal finish. The repeated 201,080-byte export matched SHA-256 `1bead28b50e80d3768066adb82a585d317c216ba8ee926cc6258798bb0862e6b`. The outer hull reuses the earlier Tripo e04 gunship and its three LODs. The machined fittings, valve, handle, fluid and cable are generated locally. The original collision and damage targets remain authoritative.

## Windows checks

**VERIFIED** on a private copy of the Unity 6000.6.7f1 Win64 development player SALVO `b5f805f2`. The stamp in the films identifies that player. Unity’s compiler rebuilt the Mono runtime against the player assemblies. This preview reads the same packed plate from disk in place of the resource lookup because SALVO predates it. The committed code uses Unity Resources. The local input pilots and transfer observer were removed for live timing. All takes use the real suit and SDH1 helmet meshes. The pilot supplies inputs through the game, including steering on the plate route. These are automated recordings. No human playtest is claimed.

| Capture | Observed outcome |
| --- | --- |
| Luna, 1,331 frames | Landed 8.50 s, plate off 10.38 s. Peak latch error during work 0.0768 m. One breach, gold destroyed, no closed window or idle help, back aboard. |
| Luke on the plate, 1,295 frames | Landed 8.50 s, opened at 10.55 s. Peak latch error 0.0471 m or less. One breach, no closed window, back aboard. |
| Luke on the racer, 1,468 frames | Hook took load at the 70 m threshold. Peak pull 1.000. The speed rose from 116.5 to 150.3 m/s during the yank. Landing at 10.82 s, work at 11.68 s, dismantled once at 13.73 s, back aboard at 22.40 s. |

Local evidence folders under `C:/Projects/sd-slingshot/artifacts/bloom` are `luna-4`, `plate-2` and `luke-1`. The last refinements after the racer take concerned the carrier and Luna’s lock. The Luke plate take precedes Luna’s retractable grip. The final Luna film includes that grip.

- The helmet mesh fits inside a 0.13438 m sphere. Centre distance to the plate face was at least 0.1839 m during work and at least 0.2384 m as the rim passed. Allowing for lock travel and the central lip leaves at least 18 mm during work at the sampled poses. This checks the centre lock and face plane only. The left grip was initially up to 43 mm from its mark during the settling reach, then within 0.1 mm from 9.0 s through the full hold. The shaft ranged from 119 to 209 mm during the pumps.
- Racer deck check over 123 skinned samples in `deck.csv` found shin clearances of at least 0.507 and 0.497 mm. Glove contact was within 0.227 mm of the deck, slightly inside. As in the prior pass the rule pivot can lag the banking deck, up to 1.491 m here. The rendered hands and knees are solved against the panel.
- The 60 Hz fixed-step films have 48 kHz stereo game sound. Independent Edge playback checks decoded WebM/VP9/Opus at 30 fps and H.264/AAC MP4 at 60 fps for all three clips in both offline folders. Seeking, half-speed jump, normal speed, posters, direct links and automatic advance passed. The second folder is `C:/Projects/space_dragon/artifacts/bloom-review`. Audio samples were present without digital clipping. No listening panel was run.

### Frame times

Ultra, 1280 × 720, Direct3D 11, AMD Radeon Graphics on the Lenovo. Stopwatch intervals from the active sabotage route after loading. Earlier SLINGSHOT and BLOOM use the same SALVO presentation base. The route is longer with the new interaction and earlier camera updates. This is an end-to-end comparison, with no isolation of GPU cost per effect.

| Run | Frames / seconds | Median / p95 / p99 ms | Slowest 1% mean / worst ms | Over 33 ms |
| --- | ---: | ---: | ---: | ---: |
| SLINGSHOT 60 | 1,164 / 19.41 | 16.67 / 16.96 / 17.14 | 17.57 / 20.52 | 0 |
| BLOOM 60 first | 1,236 / 20.63 | 16.67 / 17.07 / 17.33 | 19.21 / 36.73 | 1 |
| BLOOM 60 repeat | 1,236 / 20.61 | 16.66 / 16.94 / 17.18 | 17.89 / 22.21 | 0 |
| SLINGSHOT uncapped | 4,443 / 19.45 | 4.20 / 5.99 / 7.21 | 8.63 / 25.04 | 0 |
| BLOOM uncapped | 4,374 / 20.60 | 4.50 / 6.64 / 9.69 | 11.16 / 20.23 | 0 |

The first capped run missed the pacing threshold once during approach at 6.66 s. The identical repeat and uncapped run passed it. Uncapped tail times increased. Load times were 4.70, 4.77 and 4.81 s for the first, repeat and uncapped BLOOM runs. No draw counter, render-scale sample, full scene allocation, GPU timer or transition benchmark was taken. All three runs locked, worked, returned and destroyed the heart with less than 0.076 m peak work error.

### Reproduction and limits

- `dotnet build tools/unity/dogfight-compile` passed with zero warnings or errors. The separate Windows compiler retained the old CS0618 lookup and CS0414 unused roll warnings.
- `dotnet test tools/unity/dogfight-statetest` passed 548/548, including distinct strokes, pressure retention, completion, recall and recovery at 30, 60 and 144 Hz. The four Node tests in `tests/boarding-pressure-plate.test.mjs` and `tests/phase0-boarding.test.mjs`, the three Python boarding suit checks and `python tools/check_foundation.py` passed.
- Run the Windows probe with a fresh `SD_PHASE0_OUTPUT` folder and `-largeCraft -phase0Probe -phase0Route sabotage`. Add `-boardingUncapped` for the second rate. Check with `python docs/reports/2026-12-28-spanner/check.py --helmets <folder>`. For Luke alone, omit the two-member helmet check and verify the Luke SDH1 marker separately.
- Unity EditMode, a physical controller, a five-minute hand-piloted run, other devices, WebGL gameplay and release suitability were **NOT TESTED** in this preview. **Human review pending.** Only the recorded views were inspected. No publication or deployment.

## Tracking updates

Route the [dated owner request](../../decisions/2026-12-29-luna-pressure-lock.md) to SD-164 and SD-182, with the Tripo and feedback work linked to the existing graphics work. Record the pressure sequence, propulsion, blue helmet and cable in the boarding and sabotage rows. Keep the shared ledger, status, roadmap, inbox and master list with their coordinated writers. Paul’s, Maria’s and Lyla’s distinct work effects remain open. No story assignment changed.
