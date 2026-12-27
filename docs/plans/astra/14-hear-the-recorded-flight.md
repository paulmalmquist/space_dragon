# Prompt 14: hear the recorded flight sound on the Lenovo

**Tracking:** SD-157 · written December 26, 2026 · the Lenovo, **Local** · start from `build/together`

**Paste:** `Read docs/plans/astra/14-hear-the-recorded-flight.md on build/together and do it.`

Paul asked for real recorded sound in the Dogfight in place of the code-made air, engine and whoosh. The cloud did the code and the recordings; only Unity can play them. All rules from [this folder's README](README.md#rules-every-prompt-shares) hold.

## What changed

- Five new files in `Assets/SpaceDragon/Dogfight/Imported/AudioOpen/`: `air-slow-loop`, `air-fast-loop` and `engine-loop` (loops), `roll-air` and `brake-air` (one-shots). Sources and licenses: [AUDIO_CREDITS.md](../../../unity/SpaceDragon/Assets/SpaceDragon/Dogfight/Imported/AudioOpen/AUDIO_CREDITS.md). They are Git LFS files: run `git lfs pull` first.
- `DogfightProject.OpenAudio` imports them as mono Vorbis (loops compressed in memory) and hands them to `DogfightEncounter.ConfigureFlightSound`.
- `DogfightAudio` plays the three loops at once. `FlightSoundMix` crossfades slow air into fast air by speed on an equal-power curve, and the engine reads the same 0-to-1 speed as the exhaust flames. The roll uses a real jet fly-by. A hard brake starts one air-brake hiss.
- Switch: `DogfightTuning.EnableRecordedFlightSound`, on by default. Off, or any file missing, plays the earlier `DogfightSynth` bed and whoosh exactly. It only sounds with `EnableRealisticAudio` on.
- The pause panel shows one new credit line for the CC BY recordings.

## Do

1. `git lfs pull`, then rebuild the Dogfight: `tools/phase0/run-windows.ps1 -Scenes Dogfight`. Run the Dogfight EditMode tests; `FlightSoundMixTests` are new. If [prompt 13](13-build-clip-on-the-lenovo.md) runs after this rebuild, its before-and-after clip carries the new sound, so Paul can hear the change side by side.
2. Fly a slow cruise, a full boost, a hard brake and three barrel rolls, with headphones and then speakers. Listen for:
   - a click or a level bump where any loop wraps (every 10, 6 and 8 seconds);
   - a dip or a jump in the air as speed crosses the middle of its range, where the two air loops trade places;
   - the engine whine rising with the flames, and dropping under the brake;
   - a roll that swells mid-roll and doesn't sound copied on the second roll;
   - anything the recordings drown out: warnings, lock tones, weapon fire.
3. Do it again with `EnableRecordedFlightSound` off, so the receipt can compare.
4. If something is wrong, fix it in `FlightSoundMix` (levels and pitch) or in the recipe in `tools/sound-workshop/prepare.py` (cut points, filters), not by editing the WAV files, then rerun `python tools/sound-workshop/prepare.py`. Keep the switch on only if the autopilot's run still finishes and frame times don't get worse.
5. Write a short receipt in `docs/reports/2026-12-26-recorded-flight-sound/README.md` under "Lenovo", with what you heard, the build commit and the frame times, and push it to `lenovo/results`. If it sounds right, say so in one line: that's what tells Paul there's something new to hear.

## Don't

- Don't add Sonniss files to the repository. The repository is public, and the Sonniss license doesn't allow handing out its sounds as files, even edited. New sounds come from CC0 or CC BY sources through the [sound workshop](../../../tools/sound-workshop/README.md).
- Don't change the cockpit chimes in this pass.
