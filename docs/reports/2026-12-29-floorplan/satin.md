# The Hum · Satin portrait review

December 30, 2026 · SD-194 · lenovo/seated over [Pulse](pulse.md) at 5a7a463f

## Scope and provenance

Paul requested continuing photorealism with free assets. This is a private Windows player review on the existing copy of GRADE 423cd644 with the previous fitted family, local suit, animation and town data. SEATED notified GRADE and OSCAR, used the player ledger and guarded launches with Local\SpaceDragonPhase0. No Editor, paid downloads, uploads or changes to the original player. Unity 6000.6.7f1, Radeon (TM) Graphics, Windows. Review Story assembly SHA256 bff2ddd758b4acee431ece694ff0551e45571839f7ed1071e95be50f2d87fdca. Review-only instrumentation captures automatic input with saving off.

- Unity CLI 1.4.0, using unity-cli.md and common-workflows.md. Searched Asset Library at price free for human skin normal, realistic eye iris and facial mocap. Inspected Character_Facial_Animations, version 4aa501da-81ed-408b-b12b-1c6fce690211 from [Casual Character Collection 3](https://assetstore.unity.com/packages/slug/399046). Its blink and expression references are already part of the [local timing pack](living.md). No duplicate import.
- Used the [MakeHuman system assets](https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html), CC0 per the accompanying material. Data Collection AB, Joel Palmius and Jonas Hauquier, 2020. Input skins/young_caucasian_male/young_lightskinned_male_diffuse.png, SHA256 862a26e335e958b70534cb5f0d7c47ef30ab148a56c42b3e9da969cf76f12963. Only a 90 × 94 pixel cheek patch supplies detail. No source facial landmarks, head or rig transfer. The local maps and source image remain outside Git.
- [Unity Digital Human](https://github.com/Unity-Technologies/com.unity.demoteam.digital-human) lists HDRP as a prerequisite. This project uses URP 17.6.0. No pipeline migration.

## Implementation and comparison

The optional third argument to portrait_finish.py selects the CC0 sample. Remove broad baked lighting with a Gaussian filter, mix two orientations with independent offsets per actor, and use finite differences of the same detail field for tangent slopes. Scale by the fitted skin mask and age. Keep the existing smoothness map and shader. A weaker room grade and repositioned cool bounce retain warmer shadows. No extra runtime lights or texture pages.

StoryRig.Performance.cs briefly narrows the eyes with gaze velocity and eases the jaw during pauses. Full blink and deliberate jaw cues retain priority. StoryNight.Room.cs adjusts the existing fill. No grip, camera path, dialogue, story or reward changes in the chapter.

    python tools/story/portrait_finish.py ../sd-floorplan/unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/Resources/TripoCrew artifacts/shoot/SatinSkin artifacts/shoot/mhskin.png
    python artifacts/shoot/satinbuild.py
    python artifacts/shoot/satinclose.py compile
    python artifacts/shoot/satinclose.py run
    python artifacts/shoot/satinrecord.py full Satin --width 1280
    python artifacts/shoot/satinfilm.py

The local runner and licensed inputs are external to Git. As in Pulse, the private player loads the five tone, relief and finish sets from StreamingAssets/Story. PASS for byte-identical rebakes of all 15 revised pages and all 15 original pages when omitting the third argument. Five actor loads confirmed in the Unity log.

The first trial overlit Paul's forehead and put the detail camera behind a block. Reduced the fill and skin lift. Portraits.mp4 compares matching frames for Luke, Paul, Maria and Luna for 12.5 seconds. The biggest visible change is the shadow color around Paul's eyes. Maria has less saturated red spill. Hair still reflects in wide strips and the mouths can look rigid around the teeth. This is a visual iteration, with likeness and release approval open.

## Film verification

PASS for the GRADE Unity player route through end-full at frame 21001. The missed-yard and missed-town-selected choices are the same automatic route as Pulse. All Film markers match Pulse. After the wrist and finger solve, every sampled Paul right and Lyla left glove vertex matched its previous world position across 27 paired poses. This protects the earlier fit but cannot rule out clipping between samples.

Downloads/The Hum - Satin contains the following local review files.

| File | Verified scope |
| --- | --- |
| The-Hum.mp4 | 21,002 frames, 60 Hz, 1280 × 720 stereo, 350.033 s. Eleven markers, compressed audio and video hashes preserved in remux. SHA256 c5f1b5cdec8c225457f337bae2c01ba66950e401f224bb63467d25e9ea50dae7 |
| Chapter-1.html and Compare.html | Edge desktop and 390 px viewport checks. Eleven links per page, seeking and half-speed comparison with adjacent Pulse folder. |
| Portraits.mp4 | 750 frames at 1440 × 720. Matching detail cameras for four performers, previous on left. |
| Close-ups.mp4 | 900 frames at 1280 × 720. Five faces. The last 2.5 seconds use a separate camera at the beginning of the block interaction to avoid a blocked view. |

Reproduced locally with satinlyla.py compile/run, satinportraits.py without arguments and then with 0.65, satinfit.py and node artifacts/shoot/checksatin.cjs. Verified sample frames in the living room, at the yard, takeoff and flight, and at the closing exterior. The portrait reel is a diagnostic camera view. The chapter includes the usual automatic prompts and development overlay.

## Live timing

Local commands were python artifacts/shoot/satinmeasure.py and python artifacts/shoot/satinstart.py. Directly invoking satinmeasure.py run timed out at the launcher. The retry used the benchmark entry point for both takes and restored the private launcher assembly afterwards. Before uses 5a7a463f and its original maps. After uses this change and the MakeHuman bake. Both use the same private GRADE player with automatic input and separate launches at 1280 × 720. Warm up 14 seconds, then measure 10 seconds per view. No film capture during timing.

| Scene | Take | Frames | FPS | Median ms | p95 ms | p99 ms | Max ms |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Room | Pulse | 1533 | 153.25 | 6.58 | 8.32 | 10.34 | 25.89 |
| Room | Satin | 1575 | 157.46 | 6.59 | 8.13 | 11.26 | 31.24 |
| Flight | Pulse | 1001 | 100.09 | 9.88 | 11.42 | 12.42 | 17.07 |
| Flight | Satin | 1033 | 103.27 | 9.64 | 10.87 | 11.67 | 17.06 |

No measured frame exceeded 33.33 ms. The room maximum increased. These short tests cannot establish a general performance gain. See artifacts/shoot/satinbench.log. Editor rebuild, EditMode, manual play and other hardware NOT TESTED. Next matched review should check hair reflections and visible tooth edges during pauses.
