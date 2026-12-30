# Close pursuit | SD-198 | December 30, 2026

Paul requested passes followed by turn-back chases. [Decision](../../decisions/2026-12-30-close-pursuit.md). Local lenovo/flyby ea8fc4d0 on bd4e386b. EnemyPilot, DogfightCombat and RolePilotStateTests only. Private Windows GRADE player, Unity 6000.6.7f1 on Lenovo 82XM AMD Radeon D3D11, Ultra, 1280 × 720. Original GRADE preserved.

## Checks

- PASS. Compiled the gameplay assembly from the GRADE response file against GRADE managed references with the Unity SDK. SHA-256 cbea0ff46d960e469064de9488ea8cb7db743674dc09387f4e95cc43ce1cf369. A separate observer assembly and two private startup manifests enable the film. Verified 524 other files against the GRADE inventory.
- PASS. Run dotnet test tools/unity/dogfight-statetest/DogfightStateTests.csproj -p:NuGetAudit=false from a checkout including Editor/Dogfight. All 723 passed after restoring that missing directory and rerunning with --no-build. Checks include bounded speed, crossing, return, shooting and reset on both fighter classes.
- Normal waves, scripted keyboard and mouse including brake turns, spelling, rolls and view changes. No forced enemy outcomes. Fixed simulation clock at 60 Hz, offline stereo capture. This measures encounter behavior. Live frame rate, manual control comfort, microphone, Editor tests, full player rebuild and browser NOT TESTED. No release approval.
- Local evidence in sd-flyby/artifacts/flyby/grade. Compare timeline.jsonl to sd-outfit/artifacts/sweep/grade at 1 Hz for live fighters and racers only. Different inputs and resolutions, descriptive comparison. For passes, actors.csv at 20 Hz records centre distance and depth along the dragon’s nose. Count local minima below 35 m separated by two seconds per ship with depth above +4 m before and below -4 m after within a second. Require a 90° heading change from nearest approach and the same target within 57° of the nose within five seconds for a pursuit. The loose probe count only required negative depth after the pass. Body and wing clearance still need hands-on review.

## Windows result

PASS. GRADE - Close Pursuit.mp4 in Downloads. 6,200 frames over 103.33 seconds, four chapter markers, stereo AAC, full ffmpeg decode and copy hash c8314752b3327a30411e700eee5a2c4023790240013cd7020e71e3697bd61efd. Reviewed 16 frames. Victory in four waves with 12 kills, 179 shots, two missile hits, three rolls and nine breaths. Front shield minimum 55 in samples, hull 100 at finish.

Median sampled range fell from 377 m (185 samples) to 84 m (175 samples). Sixteen front-to-back passes, seven corresponding turns and recoveries. At 56.6 s fighter 4 passed at 12.6 m and was back in front after a 161° change by 60.45 s. Closest counted crossing was 4.4 m centre to centre. Inspect possible wing overlap and balance for a human pilot before release.
