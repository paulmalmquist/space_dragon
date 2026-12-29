# Combat sound for the new Dogfight · December 29, 2026

[SD-187](../../../ideas/INBOX.md#december-29-2026--the-sound-list-and-sound-design-upgrades-sd-187) · DF-32 · [Sound list](../../plans/SOUND_LIST.md) · [Combat set and credits](../../../assets/source/audio/open-combat/README.md) · Lenovo: [prompt 27](../../plans/astra/27-combat-sound-on-the-lenovo.md), SALVO

Paul, December 28: "make a list of the sound effects and sounds we are using in here and keep working on the sound design upgrading".

**IMPLEMENTED** · The game's one sound list. 22 Dogfight combat cues designed from 45 CC0 recordings (Kenney, faxcorp, bart, BMacZero, qubodup and others, every license read on its saved page). `DogfightCombatSound` plays them behind the Dogfight's sound switch, pause and warning duck; the twin laser shot and repair-done use them now, the other 18 are hooks for the views, shield and flyer in [DOGFIGHT_PLAN](../../plans/DOGFIGHT_PLAN.md). `-dogfightOldCombatSound` restores the earlier sound.

**VERIFIED outside Unity** · see Checks. **REVIEWED** · nobody has listened; the cues were judged from waveforms, spectra and spectrograms only. **NOT TESTED** · Unity import, the Windows player, films with the set, speakers and headphones.

## Scope

- Base: `build/together` at 9af3624. Work branch `claude/sound-list-179851001721250`.
- Environment: Linux cloud machine, FFmpeg 6.1.1 (Ubuntu), NumPy 2.5.3, .NET SDK 8. Originals downloaded on GitHub's machines by the sound workshop (runs 52430546605, 52431555586, 52432519749), because this machine can't reach the sound sites.
- Changed: `docs/plans/SOUND_LIST.md`; `tools/sound-workshop/` (discovery for sets, fetch with listening copies, `prepare_combat.py`); `assets/source/audio/open-combat/`; `Dogfight/Resources/DogfightCombat/*.bytes`; `CombatSoundRules.cs`, `DogfightCombatSound.cs`, 12 lines in `DogfightAudio.cs`; tests.

## Checks

| Check | Result | Evidence and limitation |
| --- | --- | --- |
| `dotnet test tools/unity/dogfight-statetest` | PASS | 501 of 501, 10 new: `CombatSoundRulesTests` (file format, laser alternation and pitch walk, warning and tick rates, shield level, bus headroom) and `CombatSoundFilmTests` (a volley reaches the live and the film output, the old cue without the set, silence and stopped loops on pause). Stand-in engine, not Unity |
| `dotnet build tools/unity/dogfight-compile` | PASS | Against the public Unity reference modules, editor defines. Not a Unity 6 import |
| `python3 -m unittest tests.test_open_combat_audio` | PASS | All 22 cue files present, matching their receipt, with metas; header, rate, peak ≤ 0.5, one-shots ending at zero, loops with < 1.5 dB jump at the wrap; every original CC0, kept, with its saved page, and credited |
| `python3 tools/sound-workshop/prepare_combat.py --check` | PASS | All 22 rebuild within two PCM steps |
| Listening | NOT TESTED | No speakers here. Prompt 27 |

## Measured

| Cue | Seconds | Channels | Peak | RMS dB | Loudest 50 ms dB | Energy low / mid / high | Onset ms | Loop seam jump dB |
| --- | ---: | ---: | ---: | ---: | ---: | --- | ---: | ---: |
| `laser-left` | 0.24 | 2 | 0.5 | -23.89 | -18.8 | 0.24 / 0.66 / 0.10 | 0.4 |  |
| `laser-right` | 0.24 | 2 | 0.5 | -24.7 | -19.64 | 0.25 / 0.65 / 0.10 | 0.4 |  |
| `laser-impact` | 0.32 | 1 | 0.5 | -25.88 | -18.08 | 0.69 / 0.28 / 0.03 | 0.2 |  |
| `shield-impact` | 0.5 | 1 | 0.5 | -32.47 | -25.32 | 0.07 / 0.82 / 0.11 | 13.1 |  |
| `shield-up` | 1.3 | 2 | 0.5 | -23.62 | -15.45 | 0.74 / 0.25 / 0.01 | 126.0 |  |
| `shield-hum-loop` | 4.0 | 2 | 0.388 | -19.07 | -16.62 | 0.95 / 0.04 / 0.01 | 0.0 | 0.43 |
| `shield-hit` | 0.6 | 1 | 0.5 | -20.47 | -13.88 | 0.66 / 0.31 / 0.03 | 6.8 |  |
| `shield-down` | 1.5 | 1 | 0.5 | -21.87 | -17.67 | 0.43 / 0.47 / 0.09 | 17.1 |  |
| `countermeasure` | 1.2 | 2 | 0.5 | -26.27 | -18.81 | 0.42 / 0.44 / 0.14 | 0.3 |  |
| `repair-click` | 0.22 | 1 | 0.5 | -25.88 | -23.21 | 0.01 / 0.81 / 0.18 | 0.3 |  |
| `repair-wrong` | 0.45 | 1 | 0.5 | -24.0 | -19.23 | 0.25 / 0.64 / 0.12 | 9.4 |  |
| `repair-done` | 1.0 | 1 | 0.5 | -22.63 | -13.54 | 0.38 / 0.61 / 0.01 | 1.2 |  |
| `missile-warning` | 0.24 | 1 | 0.5 | -18.53 | -15.73 | 0.00 / 0.74 / 0.25 | 2.0 |  |
| `swarm-tick` | 0.08 | 1 | 0.5 | -30.52 | -28.48 | 0.07 / 0.34 / 0.59 | 0.2 |  |
| `flyer-thrust-loop` | 3.0 | 2 | 0.5 | -20.8 | -19.3 | 0.59 / 0.26 / 0.15 | 0.0 | 0.74 |
| `flyer-dash` | 0.7 | 2 | 0.5 | -24.79 | -17.71 | 0.12 / 0.52 / 0.36 | 2.3 |  |
| `cabin-tone-loop` | 8.0 | 2 | 0.4919 | -19.23 | -15.47 | 0.97 / 0.03 / 0.00 | 0.0 | 1.01 |
| `hyperspace-spool` | 2.4 | 2 | 0.5 | -20.55 | -16.9 | 0.87 / 0.07 / 0.06 | 155.9 |  |
| `hyperspace-jump` | 2.2 | 2 | 0.5 | -23.43 | -13.82 | 0.91 / 0.05 / 0.04 | 1.9 |  |
| `laser-overheat` | 1.0 | 2 | 0.5 | -20.57 | -16.72 | 0.17 / 0.63 / 0.20 | 4.5 |  |
| `repulsor-blast` | 0.55 | 2 | 0.5 | -17.42 | -12.27 | 0.88 / 0.10 / 0.03 | 0.8 |  |
| `missile-lock` | 0.16 | 1 | 0.5 | -19.95 | -17.85 | 0.00 / 0.90 / 0.10 | 7.1 |  |

Peaks sit at 0.5 by design (the prepared-cue ceiling the Dogfight mixer assumes); loops are levelled to −19 dB RMS like the flight loops. Energy shares are below 250 Hz, 250 Hz to 4 kHz and above 4 kHz. The cabin tone and shield hum are almost all low end, so they may be faint on laptop speakers: a thing to listen for on the Lenovo.

## Design notes

- The laser is two short layered bolts, one per wing, panned left and right and played together for each twin shot. The pitch walks through four fixed steps so seven shots a second never repeat one sample exactly, and films stay repeatable.
- Every one-shot starts within 16 ms of its file's start except the shield-up swell and the hyperspace spool, which rise on purpose.
- The countermeasure is three knocks and ignition bursts a tenth of a second apart, left, right and centre (checked on its 20 ms envelope), then one hiss.
- Only CC0 originals, so the game needs no new on-screen credit and the pause panel stays as it is.

## Next

The Lenovo builds and listens with prompt 27. Then: the cockpit chimes and enemy arrival sounds get recordings of their own, and Luke's Playground and Arena replace their 22 beeps (see the [upgrade order](../../plans/SOUND_LIST.md#upgrade-order)).

## Lenovo

Not yet.


## Playground, Arena and Town Drive (added December 29)

The same pass replaced Luke's Playground and Arena beeps with 18 recorded sounds (22 files with the extra takes) from 32 CC0 originals ([credits](../../../assets/source/audio/open-play/README.md)), and the Town Drive's Windows voice with the narrator voice. Played by [PlaygroundSounds](../../../unity/SpaceDragon/Assets/SpaceDragon/Playground/Runtime/PlaygroundSounds.cs) and [TownDriveAfternoonAudio](../../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/TownDriveAfternoonAudio.cs); the old sounds stay as fallbacks and behind `-playgroundOldSound` and `-townDriveWindowsVoice`.

| Check | Result | Evidence and limitation |
| --- | --- | --- |
| `dotnet build tools/unity/playground-compile` | PASS | 0 warnings, 0 errors. Not a Unity 6 import |
| `dotnet build tools/unity/journey-compile` | PASS | Town Drive included. Not a Unity 6 import |
| `python3 -m unittest tests.test_open_play_audio` | PASS | Every sound the two games ask for has a file (and three takes for jump and land), with a meta and matching receipt; 48 kHz mono, peak ≤ 0.5, ending at zero, starting within 60 ms; every original CC0, kept, with its saved page, credited; the guide voice file holds all 13 lines in order |
| `python3 tools/sound-workshop/prepare_play.py --check` | PASS | All 22 rebuild within two PCM steps |
| Recognizer on the guide voice (faster-whisper, GitHub run) | PASS | 13 of 13 lines heard as written, "centre" for "center" aside ([town-guide-heard.md](../../../tools/story/voice-workshop/town-guide-heard.md)) |
| Listening | NOT TESTED | Prompt 27, steps 6 and 7 |

| Cue | Seconds | Peak | RMS dB | Onset ms |
| --- | ---: | ---: | ---: | ---: |
| `jump` | 0.3 | 0.5 | -20.98 | 9.5 |
| `jump-2` | 0.3 | 0.5 | -24.19 | 11.2 |
| `jump-3` | 0.3 | 0.5 | -22.4 | 8.6 |
| `land` | 0.4 | 0.5 | -14.85 | 0.3 |
| `land-2` | 0.4 | 0.5 | -14.96 | 0.4 |
| `land-3` | 0.4 | 0.5 | -15.26 | 0.4 |
| `tether` | 0.32 | 0.5 | -24.61 | 9.9 |
| `spark` | 0.9 | 0.5 | -34.2 | 7.5 |
| `finish` | 1.8 | 0.5 | -30.29 | 16.2 |
| `star` | 1.6 | 0.5 | -32.29 | 7.5 |
| `wave` | 1.4 | 0.5 | -24.19 | 11.1 |
| `hang` | 0.5 | 0.5 | -30.36 | 7.8 |
| `stun` | 1.3 | 0.5 | -28.11 | 9.9 |
| `pounce` | 0.6 | 0.5 | -20.76 | 8.9 |
| `impact` | 0.5 | 0.5 | -22.13 | 0.6 |
| `boop` | 0.8 | 0.5 | -22.06 | 3.6 |
| `hit` | 0.35 | 0.5 | -21.0 | 0.9 |
| `alert` | 0.4 | 0.5 | -18.94 | 1.4 |
| `windup` | 0.95 | 0.5 | -23.15 | 17.7 |
| `caught` | 0.6 | 0.5 | -21.23 | 4.9 |
| `toss` | 0.6 | 0.5 | -24.04 | 10.0 |
| `dive` | 0.45 | 0.5 | -24.89 | 4.8 |
