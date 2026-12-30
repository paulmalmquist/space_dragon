# Chapter 1 · The Hum · December 29, 2026

**SD-194 · CONFIRMED · in-progress** · lenovo/seated on c56c6cb4. [Realism list](../../plans/HUM_FIRST_FLIGHT.md) · [Earlier isolated shots](first-flight.md).

## What changed

- Sample the existing dialogue track 33 ms ahead to compensate for the smoothing on the rig. Carry vowel shapes between consonants and reduce them when the lips close. Soften the first nod and use changes in articulation for smaller accents. The lids follow a downward look, the cheeks ease into and out of a smile, and the brow responds during a phrase. The callbacks use the existing fitted expression shapes. No dialogue recording, voice or story objective changed.
- In the isolated player, compile the SPRING Family source snapshot from 21:38 ET alongside the revised Story assembly. This includes the shared younger Luke work. SPRING owns the Family files. The SEATED commit alone does not include that separate change.
- Replace 460 far-bank triangles with five existing SD-172 Tripo LOD1 houses. The new group has 9,068 vertices and 5,971 triangles in a single submesh. Two 1536 × 1024 JPEG pages supply base colour and a cool ambient term. These houses disappear with the near lake when the flight town takes over. No new Tripo job, charge, likeness generation or upload.
- Run `python tools/story/lakeshore.py` after packing and clearing the yard. The packer consumes assets/game/houses/tripo-v1. A second run produced identical hashes for all three outputs. Ship the new yard.sds, both yard_homes pages and the Story code together.

## Verification setup

A private copy of the existing Unity 6000.6.7f1 Windows development player loads the revised data and locally compiled managed assemblies. The player stamp still identifies its LIFELIKE base. The full take uses automatic playback from the opening title, saves off, and the moon, puddle and flame preview switches. An observer records native RGB frames and the in-game StoryVoice mix at 60 steps per second. No phone frames enter the video. The chapter links use the recorded beat times.

Local evidence under sd-seated/artifacts/shoot/Chapter1 includes source.json with source and assembly hashes, player.log, take.json, streams.json and proof.json. Private recorder scripts stay in artifacts/shoot. Commands from the worktree root follow.

    python artifacts/shoot/verify.py
    python artifacts/shoot/prepare.py
    python artifacts/shoot/shoot.py full Chapter1 --width 1280
    python artifacts/shoot/deliver.py

The uninstrumented and recording Story assemblies compiled with two existing obsolete API warnings in StoryShots.cs. The four checks in node --test tests/story-data.test.mjs passed. Both Python tests test_playroom.py and test_lakeshore.py passed. python tools/story/clear_yard.py --check found no remaining superseded yard elements.

## Scope

This is local review evidence. The built-in automatic route moves the family through the door without a forward stick input, so the input-specific yard check reports missed-yard. Manual controls, save/reload, the next chapter, a clean Editor export and EditMode tests were not tested here. The shared player and release state are unchanged.

## Observations and measurements

The player exited normally after 21,002 frames, 350.033 seconds at 1280 × 720. FFmpeg decoded the entire film. Verified the 48 kHz stereo AAC duration, H.264 frame count, eleven chapter offsets, and identical audio and video stream hashes after adding chapters. The local The-Hum.mp4 SHA-256 is f5f55af7b9843d82bce5ad2146d1301b3359e7ff69b1840b8ef0699cfda234c5. The recording includes the development watermark, prompts and title card. All five suits, all three scans, the map, seven rings, landing and next-chapter card registered. Town selection advanced automatically and logged missed-town-selected because no manual press was supplied.

Reviewed samples from each scene. Compared 3 and 10 seconds in the preceding isolated dialogue take with 21.1 and 28.1 seconds here. Luke stands visibly shorter beside Dad. The new roofline is visible over the fence but the former lit window is lost. The family crosses the door at about 62 seconds. At 268.5–269 seconds Luke turns and opens his mouth in the flight close-up. Hand overlap, bright skin highlights, the formation pose and flat aerial buildings still read as game animation. Photorealism and release approval remain open.

The initial timing launcher stayed at the front door and timed out. The local live.py observer then loaded the chapter directly and recorded Time.unscaledDeltaTime with recording off, normal automatic input, scale 1, the same Family assembly and the same preview settings in both versions. AMD Radeon (TM) Graphics, Windows development player at 1280 × 720. One run per version per view. Exclude the first two seconds of each launch. Raw samples in artifacts/shoot/Perf, summary in live.log. The temporary Story and FrontDoor assemblies were restored afterwards.

| View | Seconds measured | Baseline fps | Revised fps | Baseline p95 ms | Revised p95 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Countdown | 6 | 123.45 | 130.84 | 9.97 | 9.24 |
| Door to yard | 10 | 111.62 | 108.92 | 10.39 | 10.64 |

These short samples measure the combined changes on one computer. They do not establish a causal speedup or full-flight performance.
