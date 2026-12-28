# The family in motion · Lenovo review

December 28, 2026 · SD-176 · [Source figures and turnarounds](https://github.com/paulmalmquist/space_dragon/tree/49c1f086/docs/reports/2026-12-28-tripo-family). Local Windows Unity 6000.6.7f1, branch `quality/tripo-family` from `49c1f086`. The models came from descriptions. No family photos were used. All five remain disabled in the game.

## Import

| Figure | Humanoid avatar | Manual bone assignments | Enforce T-Pose | Unity triangles |
| --- | --- | --- | --- | ---: |
| Paul | Valid | None | Valid on import | 59,472 |
| Maria | Valid | None | Corrected, then valid | 58,852 |
| Luke | Valid | None | Valid on import | 59,614 |
| Lyla | Valid | None | Valid on import | 57,296 |
| Luna | Valid | None | Valid on import | 58,380 |

Each FBX supplied its own avatar. Unity mapped 52 human bones automatically on every rig, including all required bones. The Editor’s AvatarSetupTool reported zero pose error after enforcement. Maria started at 3.805552, the only nonzero reading. Her corrected rotations survived FBX reimport and a fresh Editor session.

URP Lit uses the supplied normal map and a copy of each base texture with smoothness in alpha, computed as 255 minus the green byte of the corresponding roughness map. The figures have no speech or blink shapes. Review only, with no change to the chapter cast or the game’s scene list.

## What the player shows

The Story cast is on the top step. The Tripo cast is in front. From left to right in both rows, Paul, Maria, Luke, Lyla and Luna stand one metre apart. Both rows use the same camera scale, Town Drive sun direction, outdoor fill and daylight reflection. The orthographic camera is almost level, with a 2.4° downward angle to show the ground under the shoes.

![Front of each row](front.jpg)

[Three-quarter](three-quarter.jpg) · [Side](side.jpg) · [Back](back.jpg) · [Opposite side](right.jpg) · [Mid-step](stride.jpg) · [Side in motion](stride-side.jpg) · [Transition](blend.jpg)

## Two live minutes

Windows development player [c030fc92](https://github.com/paulmalmquist/space_dragon/commit/c030fc9259cdb104f6df38b5a15f6b450e2882ec) · GUID `50be0317d95847dba8930a167968c236` · 1366 × 768 · Ryzen 7 5825U, AMD Radeon Graphics, D3D11. Each run used the same camera and lights, VSync off, uncapped. After 90 frames and five seconds of warmup the player measured consecutive end-of-frame wall intervals with Stopwatch. The control kept just the five idling Story actors. The second run added five Tripo actors and repeated the idle and walk sequence three times.

| Visible figures | Frames | Seconds | Median ms | p95 ms | p99 ms | Slowest 1% mean ms | Worst ms | Over 33 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| [Story five](five.csv) | 46,270 | 60.001 | 1.27 | 1.68 | 2.29 | 2.93 | 6.52 | 0 |
| [All ten](ten.csv) | 21,434 | 60.003 | 2.77 | 3.68 | 4.14 | 4.42 | 5.21 | 0 |

Adding 293,614 skinned triangles and five Humanoids cost **2.01 ms at p95** in this scene. [Unrounded measurements](timings.json) use nearest ranks. Display presents, GPU counters, other hardware and performance in the full chapter remain unmeasured.

## [Watch the 20-second comparison](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-daystar-family-figures-c030fc9/review.mp4)

**VERIFIED** · [Local copy](review.mp4) · [Film receipt](../clips/2026-12-28-daystar-family-figures-c030fc9/review.json). The clip tool encoded 1,200 individual frames at 60 fps. Decoding confirmed the duration, size and motion in both sections. The review is silent. All ten idle for seven seconds. The front five then walk in place, with a side view at 14–16 seconds.

**REVIEWED** · All five completed both motions. In the sampled views I saw no reversed joints, detached hair or visible tearing at the shoulders, hips or short necks. The open fingers look stiff, especially on Paul. The first test had floor penetration during the blend, up to 24 mm on Maria. After correction, the lowest vertex measured 1.00 mm above the floor on each of [200 samples per actor](soles.csv), sampled every sixth film frame. This tests support height, not foot sliding or every possible pose. No facial animation, likeness review or release approval.

**Reproduce on the review branch** · Copy the source directory into `Assets/SpaceDragon/Characters/TripoV1` under the existing Unity project. Run `FamilyBuild.Inspect`, `FamilyBuild.Pose`, `FamilyBuild.Stage` and `FamilyBuild.Build` in sequence. The generated `Review.unity` is local. The Story recordings in `motion.sda` use biped rotations. The review retargets m.idle, f.idle, m.walk and f.walk into Humanoid muscle samples and drives each Animator with HumanPoseHandler. Launch FamilyReview.exe windowed at 1366 × 768 with a fresh `SD_FAMILY_DIR` per run and `SD_FAMILY_MODE` set to views, five, ten or film. Use the clip tool’s encodeArgs with start 0, seconds 20, fps 60 and audio false. The gallery entry is independent of the Story route.
