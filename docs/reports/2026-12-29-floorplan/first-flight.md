# First flight and the seated room · December 29, 2026

**SD-190 / SD-194.** Local branch lenovo/seated, based on 2308aa38, with 68e7873b and the LIFELIKE documentation merge fbbcf88e. [Actions and outstanding details](../../plans/HUM_FIRST_FLIGHT.md).

## What ran

The other sessions released their shared Windows player reservation before recording. A private copy of the LIFELIKE Unity 6000.6.7f1 Windows development player used the new StoryData room and local C# assemblies compiled against the player's Managed references. Its embedded LIFELIKE stamp describes the base export. The capture-only assembly selected the relevant story beat, fed native RGB frames to FFmpeg and collected StoryVoice audio on the same 60 Hz clock. It required automatic mode with saves disabled. No video frames came from the reference phone or Blender.

Local evidence in sd-seated/artifacts/shoot includes source.json for the player commands, input and assembly hashes, player.log, take.json and proof.json. Commands from the worktree root after the pack steps in [the earlier receipt](seated.md) used the private recording tools below.

    python artifacts/shoot/prepare.py
    python artifacts/shoot/shoot.py seat chair3 --width 1600
    python artifacts/shoot/shoot.py lift flight2 --seconds 29
    python artifacts/shoot/shoot.py dialogue acting2 --seconds 42

The seated pass used the switched-off TV before the final dialogue glare correction. The lighting revision added a soft return from the slider and lifted the sofa and play kitchen after reviewing chair1. The 2K color and indirect light pages include contact shading sampled around the furniture. They replace the previous flat light tint. This was a local bake of the added furniture, not a full rebake of the house. The floor data now follows the new rug. The camera looks across the room from an estimated seated position on the chaise, not a survey of the actual dimensions.

The dialogue and flight runs use the existing five fitted Tripo actors, wardrobe, expression shapes and sound recordings. No paid generation, new photo use or likeness approval. Flight uses the existing preview flag `-storyNewLooks moon,puddle,flames`. Those three optional looks retain their prior default settings. The second flight camera moves farther to the side during lift, with staggered sightlines. A first run suggested reducing the upward head tilt and the bright point reflection on the signal.

## Limits

The standalone camera is available in the revised Windows story code via `-storyAuto 1 -storySeat 1`. It does not change the normal opening. The recording bypasses the front door and isolates scenes. A clean Editor export, EditMode tests, full live playthrough, runtime timings, manual controls, bedroom, yard walk, full landing and checkpoint verification are outstanding. The captured rate describes the movies only. Revisit hand contact in flight, faces and skin shading under mixed lighting, kitchen geometry, the far window, flat rooftops and exterior lighting before approving visual quality. No shared export, publication or release.

## Observed checks

| Review | Frames at 60 Hz | Captured events |
| --- | ---: | --- |
| Seated, 1600 x 900 | 1,148 | Pan, door, counter and return. The sofa is blue and the rug pattern remains legible. |
| Countdown, 1280 x 720 | 2,432 | Tower complete at 17.48 s, arrival at 32.28 s, end at 40.52 s. |
| First flight, 1280 x 720 | 1,740 | Launch at 11.92 s, rings one and two at 22.17 and 26.90 s. Clip ends during flight. |

FFmpeg decoded every output. The recorder verified the frame count and 48 kHz stereo AAC duration. Reviewed frame samples, including the TV and the handhold. Five automated checks passed via python -m unittest discover -s tests -p test_playroom.py and node --test tests/story-data.test.mjs. Both the capture assembly and the uninstrumented Story sources compiled against Windows player references with two existing obsolete API warnings in StoryShots.cs. No new Tripo tasks or charges. Mutex released before the shared Luke tests.
