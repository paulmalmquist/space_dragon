# Recorded flight sound in the Dogfight (SD-157)

## Scope

- **Task:** replace the Dogfight's code-made flight sound (`DogfightSynth`: air and engine bed, roll whoosh) with real recordings, toward GTA V quality. Paul's "All four", December 26 ([ledger](../../project/IDEA_LEDGER.md)).
- **Base:** `build/together` 62d6ad4. Work branch: `claude/project-thread-qgbian`.
- **Changed paths:** `Runtime/Dogfight/` (`FlightSoundMix.cs` new; `DogfightAudio`, `DogfightEncounter`, `DogfightHud`, `DogfightTuning` changed), `Editor/Dogfight/DogfightProject.cs`, `Tests/EditMode/Dogfight/FlightSoundMixTests.cs`, `Dogfight/Imported/AudioOpen/` (five WAV files and the credits), `assets/source/audio/open-flight/`, `tools/sound-workshop/`, `.github/workflows/sound-workshop.yml`, `tests/test_open_flight_audio.py`, the statetest project list, and the records below.
- **Environment:** Linux cloud sandbox, .NET 8, FFmpeg 6.1.1, Python 3.12, NumPy 2.5.3. Downloads ran on GitHub's ubuntu-24.04 machines. No Unity.

## Sources

The channel's machine can't reach Wikimedia, OpenGameArt, Kenney or Sonniss, so the new [sound workshop](../../../tools/sound-workshop/README.md) lists and downloads on GitHub's machines. It listed 215 candidates (100 on Commons, 115 OpenGameArt pages), downloaded 28 for measurement, and kept five. Licenses were then read on each saved page, not taken from the listing: the listing called Storm Arwen 2022 CC0, which the page confirms, but an earlier copy of the page listed CC BY 4.0, so it is credited too.

Set aside: **Sonniss GDC 2026.** The Lenovo listened through the relevant files on December 25 and found nothing better ([photoreal receipt on lenovo/results](https://github.com/paulmalmquist/space_dragon/blob/95144e315a96e92dca9eb05936a241c9d05c95e7/docs/reports/2026-12-25-photoreal/README.md)). Its [license](https://sonniss.com/gdc-bundle-license/), read December 26, also says the sounds may not be distributed "as sound effects", "whether the sound effects are unmodified, modified or re-designed", and this repository is public. **Freesound:** downloads need an account. **Kenney:** the download links weren't on the pages the workshop read.

Picks were made by measurement, not by ear: steady 0.25-second loudness over the cut, the spectrum (the Draken's turbine whine shows as peaks near 1.6 and 2.1 kHz), and for the roll, where the fly-by's loudest moment falls. Each cut, filter and level is in [cues.json](../../../assets/source/audio/open-flight/cues.json).

| Cue | Length | Seam (wrap step / ordinary 99.9% step) | Level spread |
| --- | --- | --- | --- |
| air-slow-loop | 10.0 s loop | 0.012 / 0.049 | 3.2 dB |
| air-fast-loop | 6.0 s loop | 0.016 / 0.079 | 3.0 dB |
| engine-loop | 8.0 s loop | 0.010 / 0.089 | 0.8 dB |
| roll-air | 1.5 s, loudest in the middle | | |
| brake-air | 1.1 s | | |

## Checks

| Check or exact command | Result | Evidence and limitation |
| --- | --- | --- |
| `dotnet test tools/unity/dogfight-statetest/DogfightStateTests.csproj` | PASS | 333 of 333 on the branch and 346 of 346 after merging `build/together` e4e5c55, five new in `FlightSoundMixTests`: equal-power handover at every speed, engine rises with the flames' speed value, same sweep at 30/60/144/240 Hz, no snap on a quarter-second frame, first frame starts at the target. Stand-in math, not Unity |
| `dotnet build tools/unity/dogfight-compile` | PASS | 0 warnings, 0 errors against the public 2021.3 reference assemblies. `DogfightProject.cs` (Editor) is not in this build |
| `python3 tools/sound-workshop/prepare.py --check` | PASS | All five cues rebuild byte for byte from the untouched originals, each checked against its SHA-256, here and on GitHub's machine (workshop run 52018217531, FFmpeg 6.1.1 on both). The game cues were saved by that run, because Git LFS uploads don't work from the channel's machine |
| `python3 -m unittest discover -s tests -p 'test_*.py'` | PASS | 66 tests, four new: each cue is the file its receipt names, licenses allowed, every author credited in the file and on the pause panel, loops seamless with headroom, generator loads each cue |
| `python3 tools/check_foundation.py` | PASS | Structure and skill mirrors only |
| GitHub "Foundation and game checks" and "Controller browser checks" | PASS on the branch before merging (runs 52018464682 and 52018464696, commit daad303); 6 of 7 groups PASS after merging `build/together` e4e5c55 (run 52020898961) | The failing group after the merge is the browser lab's `dogfight.spec.ts:168` save test: the First Contact hint level moved from 0 to 1 while the page loaded, so the saved checkpoint differed. The same test failed the same way on `build/together` 3f323e9 before this change, and passed on e4e5c55. This change touches no browser code or test. Treated as a timing flake, not fixed here; the push to `build/together` runs it again |
| Unity import, scene generation, EditMode tests, player build | NOT TESTED | Needs the Lenovo, [prompt 14](../../plans/astra/14-hear-the-recorded-flight.md) |
| How it sounds | NOT TESTED | Nobody has listened. A loop seam, a handover dip or a recording that drowns out warnings can only be heard |

## Review and release

- **Implemented:** three recorded loops (slow air, fast air, engine) play together and crossfade by speed; the engine follows the same 0-to-1 value as the exhaust flames; the roll is a real jet fly-by; a hard brake starts one air hiss. `DogfightTuning.EnableRecordedFlightSound`, on by default; off, or any file missing, gives the earlier `DogfightSynth` layer exactly. The cockpit chimes, the five Sonniss cues and the weapon thumps are unchanged.
- **Human review:** NOT REVIEWED.
- **Publication:** none. The files are in the public repository under licenses that allow that.
- **Rollback:** switch `EnableRecordedFlightSound` off, or revert the merge.
- **Open question for Paul, not changed here:** the five Sonniss v002 cues already in `Dogfight/Imported/AudioV002/` sit in this public repository, which the Sonniss license wording above doesn't seem to allow.

## Lenovo

Not run yet.
