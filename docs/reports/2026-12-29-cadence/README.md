# CADENCE · Work at the five stations

**December 29, 2026 · SD-176 and SD-185 · IMPLEMENTED on `lenovo/cadence` · Windows review.** Paul flagged mechanical movement and a synthetic appearance. This is a visual iteration on the same five text-generated Tripo figures. Personal reference intake remains deferred. No new photo references, likeness approval, public release or shared branch change.

## What to watch

Open `C:/Projects/sd-flyer/artifacts/cadence/Review.html` on the Lenovo. Start with the matched flight deck cameras at normal speed. Half speed makes the fingers and hair easier to inspect. Compare the two profile shots of Maria and the 16 matched portrait angles. The Hum tab uses a separate staged performance in the room. For the game, run `Fly-Cadence.cmd` from that same directory, then press G to enter the cabin. The older VELVET stamp in the window identifies the host player.

- Paul trims the controls and checks ahead. Maria shifts weight between the two pads. Lyla sweeps the scanner, Luna changes power in steps and Luke checks his target. Each sequence uses a 16-second underlying track with independent tempo changes. A hand can remain planted while the other works.
- The eyes shift toward an upcoming contact before the slower head and shoulders follow. The family glances at a nearby player briefly. The wrist rotates around the index finger, and the thumb and free fingers relax at different rates. The poses are procedural and have no effect on gameplay state.
- The shared Family code varies blink intervals and replaces the old iris pattern with a shaded pupil, textured iris, a softer outer ring and a restrained reflection. It redistributes the fitted hair weights so fewer arm movements pull the ends. The cabin adds one damped joint on the **head renderer only** for Maria, Lyla and Luna. Story keeps the original skeleton. The 29 packed facial shapes remain intact. The civilian wardrobe appends `suitFit` as shape 30.
- The first pass moved heads too often between adjacent taps and made eyes conspicuously bright. A second pass reduced head travel on short gaps and lowered iris and sclera brightness. A hard change in the hair weights then caused a visible crease in Maria's profile. The retained version blends in the extra influence before normalizing the strongest four weights.

[Johansson and colleagues](https://pubmed.ncbi.nlm.nih.gov/11517279/) informed the choice of contact points as gaze targets. The different rates for eye, head and torso motion draw on [UW Graphics’ work on coordinated gaze shifts](https://graphics.cs.wisc.edu/Papers/2012/APMG12a/). Hand travel uses [Flash and Hogan’s point-to-point timing curve](https://pubmed.ncbi.nlm.nih.gov/4020415/). The timing choices here are animation decisions, without motion capture or measured data from this family.

## Provenance and limits

Runtime and tests at `b8a39f30` over `c8ce92b7` (ENSEMBLE runtime `9303d3da`). Changes are in Dogfight's CabinActor, CabinCrew, CabinLimb and CrewMotion, FamilyFigure and FamilyMotion, and the two test suites. The local Unity 6000.6.7f1 Windows player uses VELVET `4f0e3004` assets and newly compiled managed assemblies. The comparison uses identical observer code in private copies. Only the clean play copy omits the observer. The room capture reuses the UNISON Windows room and its Story tour with the same revised Family assembly. No shared Unity project, original build or other branch was overwritten. Reverting the runtime commit or using the prior copy restores the previous performance. The separate OUTFIT equipment, SHORELINE yard and other active sessions are outside this comparison.

## Checks

The [measurement record](measurements.json) includes assembly, trace and media hashes. Captures are at 1280 × 720 on the Lenovo 82XM, AMD Radeon integrated graphics, D3D11, Ultra, DogfightURP at 1.0. The review camera and simulated inputs are local test instrumentation. The cabin portrait trace contains a 70-frame lead-in, then 960 recorded frames at 60 Hz. The inspection and portrait routes overlap in game time.

| Check | Result | Evidence |
| --- | --- | --- |
| `dotnet test tools/unity/dogfight-statetest/DogfightStateTests.csproj` | PASS | 628 cases. Includes display checks with both hands down, actual shield pad geometry and pause-safe sampling. |
| `dotnet test tools/unity/chapter-tests/ChapterTests.csproj` | PASS | 19 cases with tracked StoryData present in the sparse checkout. First setup lacked that folder. The new test initially counted the wardrobe shape as part of the packed face. It now compares the names and the four weights. |
| `dotnet build tools/unity/dogfight-compile/DogfightCompile.csproj` | PASS | No warnings or errors. Separate Unity C# player assembly compile retained the existing unused lastRoll warning. |
| Windows station controls | PASS | All stations, restart, pause with zero measured drift, Maria stowed for 182 of 182 operator frames, reduced-motion traversal. |
| Comparison | PASS | All 770 inspection and 1,030 portrait camera samples matched separately, 22 inspection shots and 16 head-relative angles. Normal tracked controls remained inside their panels. |
| The Hum | PASS | All five shared figures reported linked and shader supported. A 2,724-frame, 45.4-second staged room tour decoded with sound. This checks shared appearance and poses in the room. |
| Local review page | PASS | Edge headless at 1366 × 768 and 390 × 844, three streams, half and full speed, step, five names, 16 portrait pairs and zoom. Separate HTML video decoders drifted, so the comparison now packs both corresponding frames into a single video. |
| Clean private player | PARTIAL | Reached flight without an observer assembly or logged exception. A Windows Firewall permission prompt blocked direct keyboard review. Stopped just this test process without changing permissions. Station checks above ran with the observer. |
| Fresh Editor tests, Unity export, other scenes, browser game, other hardware, blind appearance review | NOT TESTED | Existing browser prototypes unchanged. No Blender or new actor generation. |

### What changed in motion

| Same 1,016 active samples | Earlier | Revised |
| --- | ---: | ---: |
| Finger landings after at least three lifted frames | 126 | 51 |
| Median of each hand's longest rest | 0.94 s | 3.29 s |
| Median peak hand-speed autocorrelation, lags of 0.55 to 3 seconds | 0.335 | 0.130 |
| Intervals when all five operators moved a hand | 243 / 1,015 | 3 / 1,015 |
| Median head direction error 150 ms before landing | 32.17° | 23.09° |
| Median operator head turn rate | 12.58°/s | 19.73°/s |
| Peak per-frame head turn | 1.53° | 1.52° |
| Peak change in finger displacement between adjacent steps | 2.49 mm | 3.34 mm |

Movement here means at least one index point moved 0.25 mm or more in one frame. The new work has longer holds and a less uniform rhythm. Heads move more often toward the controls. The fastest change in finger travel increased, so watch the short shield taps in slow motion. Maximum measured contact error was below 0.008 mm relative to the intended index anchor. The largest absolute offset from the panel plane on a touch sample was 0.20 mm. Those are rig measurements. They cannot establish clearance of every glove vertex or prove realism. The tip proxies changed by at most 1.09° per frame in the trace.

### Real elapsed time

The matched route opens the cabin, walks the aisle, operates the drive, returns to flight and re-enters the cabin. Separate 1366 × 768 runs at a 60 fps cap with 90 frames of warmup. No movie capture or pose collection during timing. The fixed runs shared all 3,600 camera samples and input masks. The live clock run is an independent check.

| Run | Frames / seconds | Median / p95 / p99 ms | Slowest 1% mean / max ms | Over 33 ms | First / second entry ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Earlier fixed | 3,600 / 60.03 | 16.66 / 17.58 / 18.14 | 19.54 / 31.99 | 0 | 31.99 / 21.53 |
| Revised fixed | 3,600 / 60.03 | 16.68 / 17.71 / 18.31 | 19.27 / 31.47 | 0 | 31.47 / 21.29 |
| Revised live | 3,599 / 60.00 | 16.67 / 17.74 / 18.24 | 19.11 / 31.88 | 0 | 31.88 / 21.13 |

The fixed p95 rose 0.13 ms in this pair. All three runs met the local 33 ms threshold. First entry still costs nearly two frames at 60 fps. The 47 inspection samples in each version had 58 median and 156 peak draws, 349,495 median and 548,806 peak rendered triangles, and 435.25 MiB peak reported texture allocation. The existing mesh resolution, portrait shader, lights and LODs are unchanged. CPU/GPU split, lightmap residency and new full-build size were unmeasured.

**Visual review.** The fingers settle, the family is less synchronized and the long hair rests nearer the shoulder. The hair is still sculpted in clumps. Suit edges, collar contact and the eyes under strong light can still look synthetic. The comparison is ready for owner review. It does not establish photorealism or a likeness. Next check the shield-side profile and the room close-ups with the owner before wider adoption.
