# Combat sound for the new Dogfight · December 29, 2026

[SD-187](../../../ideas/INBOX.md#december-29-2026--the-sound-list-and-sound-design-upgrades-sd-187) · DF-32 · [Sound list](../../plans/SOUND_LIST.md) · [Combat set and credits](../../../assets/source/audio/open-combat/README.md) · Lenovo: [prompt 27](../../plans/astra/27-combat-sound-on-the-lenovo.md), SALVO

Paul, December 28: "make a list of the sound effects and sounds we are using in here and keep working on the sound design upgrading".

**IMPLEMENTED** · The game's one sound list. 22 Dogfight combat cues designed from 45 CC0 recordings (Kenney, faxcorp, bart, BMacZero, qubodup and others, every license read on its saved page). `DogfightCombatSound` plays them behind the Dogfight's sound switch, pause and warning duck; the twin laser shot and repair-done use them now, the other 19 cues are available through 18 hooks for the views, shield and flyer in [DOGFIGHT_PLAN](../../plans/DOGFIGHT_PLAN.md). `-dogfightOldCombatSound` restores the earlier sound.

**VERIFIED and REVIEWED** in [SALVO on the Lenovo](#lenovo), including the 22-cue Play Mode audition and timed Windows flight. **NOT TESTED** by a human on speakers or headphones. The original cloud checks below predate the Lenovo mix.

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
| `repair-done` | 1.0 | 1 | 0.5 | -26.32 | -18.05 | 0.12 / 0.74 / 0.13 | 2.5 |  |
| `missile-warning` | 0.24 | 1 | 0.5 | -18.53 | -15.73 | 0.00 / 0.74 / 0.25 | 2.0 |  |
| `swarm-tick` | 0.08 | 1 | 0.5 | -30.52 | -28.48 | 0.07 / 0.34 / 0.59 | 0.2 |  |
| `flyer-thrust-loop` | 3.0 | 2 | 0.5 | -20.8 | -19.3 | 0.59 / 0.26 / 0.15 | 0.0 | 0.74 |
| `flyer-dash` | 0.7 | 2 | 0.5 | -24.79 | -17.71 | 0.12 / 0.52 / 0.36 | 2.3 |  |
| `cabin-tone-loop` | 8.0 | 2 | 0.4919 | -19.23 | -15.47 | 0.97 / 0.03 / 0.00 | 0.0 | 1.01 |
| `hyperspace-spool` | 2.4 | 2 | 0.5 | -20.55 | -16.9 | 0.87 / 0.07 / 0.06 | 155.9 |  |
| `hyperspace-jump` | 2.2 | 2 | 0.5 | -23.43 | -13.82 | 0.91 / 0.05 / 0.04 | 1.9 |  |
| `laser-overheat` | 1.0 | 2 | 0.5 | -22.66 | -18.42 | 0.18 / 0.43 / 0.39 | 1.8 |  |
| `repulsor-blast` | 0.55 | 2 | 0.5 | -17.42 | -12.27 | 0.88 / 0.10 / 0.03 | 0.8 |  |
| `missile-lock` | 0.16 | 1 | 0.5 | -19.95 | -17.85 | 0.00 / 0.90 / 0.10 | 7.1 |  |

Peaks sit at 0.5 by design (the prepared-cue ceiling the Dogfight mixer assumes); loops are levelled to −19 dB RMS like the flight loops. Energy shares are below 250 Hz, 250 Hz to 4 kHz and above 4 kHz. The cabin tone and shield hum are almost all low end, so they may be faint on laptop speakers: a thing to listen for on the Lenovo.

## Design notes

- The laser is two short layered bolts, one per wing, panned left and right and played together for each twin shot. The pitch walks through four fixed steps so seven shots a second never repeat one sample exactly, and films stay repeatable.
- Every one-shot starts within 16 ms of its file's start except the shield-up swell and the hyperspace spool, which rise on purpose.
- The countermeasure is three knocks and ignition bursts a tenth of a second apart, left, right and centre (checked on its 20 ms envelope), then one hiss.
- Only CC0 originals, so the game needs no new on-screen credit and the pause panel stays as it is.

## Next

Check the SALVO mix on headphones and speakers. Verify the quieter hooks under real combat when those actions arrive. See the [upgrade order](../../plans/SOUND_LIST.md#upgrade-order).

## Lenovo

**[Watch SALVO with game audio](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-29-SALVO-b5f805f/SALVO.mp4)** · [Compare the orbital views](../2026-12-28-orbit-depth/README.md)

**IMPLEMENTED** in the combined visual and sound pass on top of `887a65c0`. The one Unity Windows development build uses matching Dogfight sources from `27d67e98` on the warmed player branch `b5f805f2`. The lower left corner, startup log and build receipt all identify SALVO. QUICKSILVER had already shipped its separate test clips. The original sound recipes and the revised mix are distinguished below.

**REVIEWED by AI from direct game audio.** The shot now sounds like a short electronic laser with a falling pitch. The old attack is a blunt double knock. With both wings firing together the impression is one broad stereo pulse. In isolation each take favours its own side by about 4.9 dB. The rapid sequence has distinct attacks and no obvious click at the ends. The changing pitch adds some variation, though the rhythm is still very regular. Around 63–66 s the critical two-note warning stays distinct over the laser and air. The shot is easy to pick out above the engine.

**Control and capture.** I flew by live mouse input through the Windows game window in a separate recorder copy. Timed sequences supplied held Tab and the selected repair number, plus six manually requested 15-tap bursts, one tap every nine 60 Hz steps (6.67/s). These are input tests. No steering pilot, auto-target, hit, repair or health fixture ran. A replay used the same controls and seed with `-dogfightOldCombatSound`. Both captured 7,200 simulation frames with 48 kHz stereo PCM. The first window took 212.13 s of wall time with still capture and the comparison took 121.06 s. The output monitor underruns during capture make the recorded game bus the listening reference. These intervals are excluded from the performance results.

**NOT TESTED** by a human through headphones or speakers. Windows listed the Realtek speaker endpoint and no connected headphones. System volume and device settings were untouched. No human preference, physical listening, WebGL performance or release approval is implied.

### Flight and repair

- Early taps at 0.68 and 0.83 s. Hits at 1.93, 2.77 and 3.55 s. Propulsion repair selected at 4.02 s and completed at 8.00 s with no interruption. Both comparison runs reached the same completion frame.
- Full-speed tap sequences began at 10.95, 21.32, 35.55, 63.30, 79.50 and 107.58 s. The 50-second clip includes 59 twin shots, 26 wing contacts and 15 damage events. An incoming missile warning is audible over the third burst. Across two minutes there were 112 volleys and one restart after the dragon was disabled.
- The old-sound replay matched all 7,200 frames across recorded controls, aim, flight, health, damage, shots, hits, prompts and repairs. The revised game mix matched those same fields across the 3,000 filmed frames. [Comparison data](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/clips/2026-12-29-SALVO-b5f805f/measurements.json) · results commit `a30d978b`. The H.264 film decoded end to end at 1,280 × 720, 60 fps, with stereo AAC at 48 kHz.

**After listening**, [e405ab3c](https://github.com/paulmalmquist/space_dragon/commit/e405ab3c) changes two [recipes](../../../tools/sound-workshop/prepare_combat.py) and corrects playback. The original connector sounded like a pair of pitched notes. The new repair starts with a ratchet, seats the connector at 140–180 ms and defers the quieter tones to 344 and 445 ms. The latch is reserved for successful repair and sabotage. Start, pickup, speed bonus and recovery keep the older short chime. The original overheat resembled shield collapse. Two vents now open 145 ms apart and the shared falling motor drops from −6 to −20 dB with a 420 Hz low-pass filter. Pause, mute and reset silence all combat voices immediately. Flight recordings and the five Sonniss cues are unchanged. No additional combat hooks were connected.

The original stamped Unity export remains intact. The film uses its live frames with the corrected stereo game mix from a synchronized control replay. The separate local Windows preview loads the two new recipe outputs alongside the revised managed assembly. The shell still displays `b5f805f`. No second Unity build or cloud build ran.

### Verification

- **VERIFIED** with Unity 6000.6.7f1. All 573 Dogfight EditMode cases passed before the build and after the sound changes. The reference compile passed, with 502/502 state tests, 29/29 build-stamp tests and 3/3 original-source and cue checks. All 22 sounds loaded on Windows with no `Dogfight combat sound` warnings. The comparison switch loaded zero by design.
- Both edited cues reproduced exactly under FFmpeg 9.1 Full. All 22 committed files pass their hash, licensing, peak and loop checks. The separate all-cue `--check` reproduced 10 of 22 within two PCM steps on this machine. The twelve differences are in unchanged files. Using the original receipt's input paths, including listening Oggs where this checkout has full LFS sources, raised that to 17/22. Both lasers, shield-hit, repair-click and repair-wrong still differed. The existing files were retained. Pin decoder versions and source selection before regenerating the whole library.
- For the unrecorded Windows pilot at Ultra, 720p, D3D11, 60 fps cap, QUICKSILVER's [3,832 combat intervals](../2026-12-28-quicksilver/README.md) had median / p95 / worst of 16.665 / 17.230 / 31.360 ms. SALVO's first minute including the wave restart measured 16.669 / 17.031 / 17.696 ms, with 16.667 / 17.031 / 18.461 on repeat. No interval exceeded 33 ms in either SALVO window. [Full comparison](../2026-12-28-orbit-depth/README.md#real-time-pilot-in-both-orders). The builds also differ visually, so these times cannot isolate sound cost.

### Audition of all 22 cues

The command-line Editor entered Play Mode in the generated Dogfight with sound on. A local observer selected the audio host and invoked its **Audition the combat set** menu method. The quiet QA fixture kept the flight loops and suppressed enemy attacks. The stereo listener delivered 45.419 seconds at 48 kHz. Peak was 0.221 on both channels. The two wings play together in the eight-volley burst. The menu logs the right side after that burst. Long effects can overlap. Each of pause, mute and encounter reset stopped three playing combat voices, verified in Play Mode. Grades are provisional AI listening judgments under the [sound list](../../plans/SOUND_LIST.md) rubric.

| Cue | Start (s) | Grade | Listening note |
| --- | ---: | --- | --- |
| `laser-left` | 1.003 | A | Left attack is crisp and drops in pitch. It stays above the moving air. |
| `laser-right` | 1.003 | A | The right wing adds width without a click or a second late report. |
| `laser-impact` | 3.691 | B | Short dry metal knock. Useful on hull, with little room above the air noise. |
| `shield-impact` | 5.205 | B | Light bell at the edge of audibility. Check masking when shields enter combat. |
| `shield-up` | 6.699 | A | Swells into place with a distinct powered surge. |
| `shield-hum-loop` | 8.235 | B | Low hum and a pulsing crackle. Clear onset and no hard cutoff. |
| `shield-hit` | 12.736 | A | Round, hollow electrical thump stands apart from the hull hit. |
| `shield-down` | 14.251 | A | The collapsing motor drops in pitch and trails off cleanly. |
| `countermeasure` | 15.765 | B | A sharp triple rattle runs into the hiss. The three releases tend to blend. |
| `repair-click` | 17.301 | A | A tight paired snap gives a convincing small step. |
| `repair-wrong` | 18.773 | A | A lower clunk and falling buzz clearly reject the step. |
| `repair-done` | 20.288 | A | Revised ratchet, firm metal seat, then the soft two-note lift. Clear in actual combat. |
| `missile-warning` | 21.803 | A | Bright double chirp cuts through the flight bed. Its accelerating behaviour is still a hook. |
| `flyer-thrust-loop` | 23.317 | B | Convincing rushing air, prominent enough to need a check under suit dialogue. |
| `flyer-dash` | 27.840 | A | Shorter, sharper air burst reads as a sudden change in speed. |
| `swarm-tick` | 29.355 | B | Quiet, very short clock tick. The eventual hook plays it at lower gain than this audition. |
| `cabin-tone-loop` | 30.869 | B | Soft rhythmic machinery under the flight bed. Low bass needs a speaker check. |
| `hyperspace-spool` | 36.373 | A | Long, smooth sweep rises into the fold. |
| `hyperspace-jump` | 37.909 | A | Bass strike and a receding streak give the sweep a clear destination. |
| `laser-overheat` | 39.403 | A | Revised staggered air releases read as hot vents, distinct from shield failure. |
| `repulsor-blast` | 40.917 | A | Short springy punch with more weight than the wing cannons. |
| `missile-lock` | 42.411 | B | Single high status chirp reads clearly. Check the three pitch steps beside the warning when connected. |

### December 29 additions to prompt 27

The request in `887a65c0` covered Dogfight. The Playground, Arena and Town Drive checks landed at `44dc35af` after the single SALVO Unity build. To respect its one-build limit, the additional comparisons use private copies of existing Unity 6000.6.7f1 Windows players with their original PALMETTO scenes from `a644fb24`. The local C# compiler supplied the current audio changes, and loose copies of the same resource bytes went through the game decoders. These players kept the original stamp. The original exports and real saves were left alone.

**VERIFIED** outside Unity on the integrated sources at `86e2c6c1`. The Playground and journey reference compiles both passed without warnings. The journey suite passed 145/145 after restoring the missing route and scene fixtures to the sparse checkout. All four `test_open_play_audio.py` tests passed, including the 22 files and 13 narrator lines. Regenerating the Windows fallback locally with `prepare-town-guide.ps1` changed only the home line, matching the updated text. The source comparison used identical scripts.

**REVIEWED** by AI from game and source audio. The scenes ran with the project's rehearsal inputs. **NOT TESTED** in a combined four-scene SALVO export, through headphones or speakers by a person, or with the real family. The new scenes still need the ordinary Unity Resources import checked at the next planned build.

#### Town Drive

**The narrator suits the drive better.** The delivery links related words, especially “garden center” and “we need soil.” The Windows voice pauses heavily between them. Both are intelligible. No clear mispronunciation or missing word in travel. The narrator's home greeting has a slight hiss at the join between “home” and “here” in the isolated source. The voice choice remains PROPOSED. No change to Maria.

The `-townPrologue -phase0Journey` rehearsal drove the full first leg and used the in-game approach shortcut on the next two. Both voices reached groceries at 179.167 s, the garden at 216.100 s and the first school at 247.667 s. Two belt clicks at 256.467 and 260.067 s secured the two riders. The drive used the mapped PALMETTO environment at 30 simulation steps per second. Two 800-pair game mixer blocks per step yielded 48 kHz stereo. No device frame times are inferred. The two other lines, return and home, were checked separately in the sources.

**Fixed an interruption** in [TownDriveAfternoonAudio](../../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/TownDriveAfternoonAudio.cs) in `a7bddfa5`. The immediate pedal release let the grocery destination cancel “Lift your foot” 33 ms after it started, before the first word in either recording. The driveway now waits for that line to end. The route and vehicle controls are unchanged.

| Voice after fix | Pedal / grocery start (route s) | Complete prompts | Voice above remaining mix | Peak / clipped samples |
| --- | --- | ---: | --- | --- |
| Narrator | 16.067 / 18.833 | 12/12 | 9.4–20.1 dB | 0.528 / 0 |
| Windows, `-townDriveWindowsVoice` | 16.067 / 20.267 | 12/12 | 9.6–21.0 dB | 0.649 / 0 |

The 12 triggers cover 11 distinct lines, including the skip offer twice. No further cutoffs in either repeat. The RMS margin compares each complete line, including pauses, against the rest of the captured mix after subtracting the resampled guide at 0.87 gain. Each fitted gain ratio rounded to 1.00. No direction was buried under the engine.

#### Playground and Arena

**VERIFIED** on the private Front Door player. Each run used 7,200 fixed 60 Hz gameplay frames, a virtual gamepad and a memory-only progress store. The title screen was bypassed to enter each scene. The normal game generated the effects, chose the takes and set their volume. A listener captured stereo at 48 kHz in real time. Early attempts at offline rendering yielded zero samples in this standalone build and were discarded. The final four captures use the live listener. The approximate times below are game times, which exclude capture startup.

| Route | Sound | Events | Listener seconds | Peak before Opus encoding |
| --- | --- | ---: | ---: | ---: |
| Playground | New | 51 | 121.131 | 0.265 |
| Playground | `-playgroundOldSound` | 51 | 121.003 | 0.374 |
| Arena | New | 99 | 121.131 | 0.368 |
| Arena | `-playgroundOldSound` | 99 | 121.045 | 0.434 |

The two runs in each scene matched on all 7,200 logged positions and virtual pad values, plus every trigger's frame, action and gain. The listener recordings include a brief startup interval before input. The route passed through all three waves, a stealth takedown and the yard pickup. The old electronic sweeps merge in the ring. The recorded impacts and winding motors are easier to tell apart.

The Playground pair triggered 20 jumps, 17 landings, 10 tethers and four sparks in each run. Jump and landing both cycled through takes 1, 2 and 3. The short scuff at 2.97 s and boot contact at 3.28 s give the movement weight. The 18.17 s web is a wet snap. The harder roof drop at 72.97 s lands with a low thud. It is louder than the launch and suits the drop. At 11.68 s the new pickup bell is gentler than the old beep. Its first 300 ms measured about 12 dB lower in the listener capture. Clear on its own, it can get lost beside other actions.

At 32.83 s the first wave and Dad's stun start one frame apart. Both bells are soft, but they blend into one two-note gesture. At 34.13 s a fast servo pounce leads into a metal impact and a springy release. The ratcheting wind-up and short alert chirp read as machinery. The throw has a strong air burst. The 43.22 s hang makes a much smaller metallic tick. The dive shares a frame with the alert and release and is harder to separate. The 47.45 s star competes with a web and a release. The second star in the yard is easier to hear. At 70.97 s getting caught makes a soft answering tone. Nothing sounded like a penalty.

The main routes triggered 16 of the 18 effects. A separate 16-second Arena run entered the ring and stood still. Four hits starting at 6.55 s made soft, padded thumps. I auditioned the rising three-bell finish in the Playground scene at its normal 0.50 gain. The main route collected four sparks and did not finish the course. No `Playground sound` warnings appeared. Neither game plays a music bed in these scenes, so masking by music remains **NOT TESTED**. The main issues are overlapping events. No individual Playground or Arena recording needed a recipe change. See [provisional grades](../../plans/SOUND_LIST.md#lukes-playground-and-lukes-arena).

### Tracking updates

Keep SD-187 and DF-32 at Windows mix reviewed, physical listening open. SD-185 and DF-30 now have [matched visual comparisons](../2026-12-28-orbit-depth/README.md). A cockpit and station view remain separate work under DF-27. No story or shared intake edits.

## Playground, Arena and Town Drive (added December 29)

The same pass replaced Luke's Playground and Arena beeps with 18 recorded sounds (22 files with the extra takes) from 32 CC0 originals ([credits](../../../assets/source/audio/open-play/README.md)), and the Town Drive's Windows voice with the narrator voice. Played by [PlaygroundSounds](../../../unity/SpaceDragon/Assets/SpaceDragon/Playground/Runtime/PlaygroundSounds.cs) and [TownDriveAfternoonAudio](../../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/TownDriveAfternoonAudio.cs); the old sounds stay as fallbacks and behind `-playgroundOldSound` and `-townDriveWindowsVoice`.

| Check | Result | Evidence and limitation |
| --- | --- | --- |
| `dotnet build tools/unity/playground-compile` | PASS | 0 warnings, 0 errors. Not a Unity 6 import |
| `dotnet build tools/unity/journey-compile` | PASS | Town Drive included. Not a Unity 6 import |
| `python3 -m unittest tests.test_open_play_audio` | PASS | Every sound the two games ask for has a file (and three takes for jump and land), with a meta and matching receipt; 48 kHz mono, peak ≤ 0.5, ending at zero, starting within 60 ms; every original CC0, kept, with its saved page, credited; the guide voice file holds all 13 lines in order |
| `python3 tools/sound-workshop/prepare_play.py --check` | PASS | All 22 rebuild within two PCM steps |
| Recognizer on the guide voice (faster-whisper, GitHub run) | PASS | 13 of 13 lines heard as written, "centre" for "center" aside ([town-guide-heard.md](../../../tools/story/voice-workshop/town-guide-heard.md)) |
| Listening | REVIEWED | See the Lenovo [Town Drive](#town-drive) and [Playground and Arena](#playground-and-arena) comparisons. Physical listening remains open. |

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

## Cockpit warnings, enemy arrivals and Town Drive car sounds (added December 29, evening)

Ten Dogfight cues (four cockpit warnings, two lock tones, four enemy arrivals; [originals](../../../assets/source/audio/open-cockpit/README.md)) and eleven Town Drive sounds (footsteps, doors, belt, engine start, breeze, engine, tyres, air, passing cars; [originals](../../../assets/source/audio/open-drive/README.md)), all from CC0 recordings but the wind, which is credited CC BY 4.0 (Flixberry Entertainment). The warnings play on DogfightAudio's one alarm voice, so their priority, repeat rates and the combat bus's ducking are unchanged. Nothing changes how the game plays. Listening is [prompt 28](../../plans/astra/28-new-sounds-on-the-lenovo.md) (KLAXON).

| Check | Result | Evidence and limitation |
| --- | --- | --- |
| `dotnet test tools/unity/dogfight-statetest` | PASS | 513 of 513: each warning plays its recorded cue on the one alarm voice, the chimes stay without the set, each role arrives with its own cue, the lock tones come from the set. Stand-in engine, not Unity |
| `dotnet build` of the Dogfight, Playground and Town Drive compile checks | PASS | Reference assemblies, not a Unity 6 import |
| `python3 tools/unity/web-player-check/regressions.py` | PASS | Clean player after the render graph shapes and the command-line guards |
| `python3 -m unittest tests.test_open_combat_audio tests.test_open_play_audio` | PASS | 32 combat cues and 11 Town Drive sounds present, matching their receipts, with metas; headroom, loop seams under 1.5 dB, every original CC0, kept and credited |
| `prepare_combat.py --check`, `prepare_drive.py --check` | PASS for every new cue | `repair-done` and `laser-overheat` differ here only as the SALVO receipt describes (FFmpeg versions); their committed files are kept |
| Listening | NOT TESTED | Prompt 28 |

The first download for the cockpit set also fetched sixteen two-minute space-flight drones (about 650 MB in Git LFS) that turned out to be plain low rumbles. They were removed from the branch before merging and are not in `build/together`, but GitHub keeps LFS objects that were pushed once; deleting them for good needs the repository owner.

## Town Drive wind, First Contact and The Hum (added December 29, night)

The Town Drive's breeze and air now use the credited Flixberry wind (CC BY 4.0; Paul allows credited licenses). First Contact has seven recorded sounds ([originals](../../../assets/source/audio/open-contact/README.md)), with `-contactOldSound` to compare. The Hum's sound pack had 22 effects swapped in place by [prepare_story.py](../../../tools/sound-workshop/prepare_story.py): each keeps its original frame count, channels and RMS (measured by decoding the old ADPCM), and every other entry stayed byte for byte the same (checked). Listening is [prompt 28](../../plans/astra/28-new-sounds-on-the-lenovo.md).

| Check | Result | Evidence and limitation |
| --- | --- | --- |
| `python3 -m unittest tests.test_open_play_audio` | PASS | First Contact files match the names ContactSound asks for and stay mono; steps under 0.22 s; the pack parses whole, holds the 22 swapped effects at their receipt's hashes, and NOTICE credits them |
| `prepare_contact.py --check`, `prepare_story.py --check`, `prepare_drive.py --check` | PASS | Every file rebuilds |
| Contact and story compile checks, web player check | PASS | Reference assemblies, not Unity |
| Listening | NOT TESTED | Prompt 28 |

The contact download also brought two long park WAVs (about 160 MB) into Git LFS on the working branch. The unused birds one was removed and the wind one is kept only as its Ogg copy; neither WAV is in `build/together`.

## Lenovo, prompt 28

**KLAXON · December 29, 2026.** [Watch the 45.5 s reel](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-29-KLAXON-71492b1/KLAXON.mp4). The three scenes are Town Drive at 0 s, Dogfight at 12.5 s and The Hum at 32.5 s. This film shows the recorded designs. The earlier [SALVO review](#lenovo) remains the prompt 27 reference. Its completion note directs the next review to [prompt 28](../../plans/astra/28-new-sounds-on-the-lenovo.md).

**IMPLEMENTED** in `d98a9869` on `lenovo/klaxon` for `build/together`. The sound review started at `2b3baeac` and incorporated CANOPY at `531d8fa7`. KLAXON identifies the recording session. The sole new Windows export was the combined CANOPY build, stamped `71492b13`, with gameplay matching `9aa99652`. The gameplay and camera work and its live timings are in the [CANOPY receipt](../2026-12-29-canopy/README.md). The development recordings use scripted inputs or a recorded input stream. The game mix was captured digitally. AI listening notes are provisional. Headphones, speakers and human review remain **NOT TESTED**.

### Dogfight

**VERIFIED** in Unity 6000.6.7f1 after the shared camera correction. The first completed EditMode run had one failure on hatch departure at 240 Hz. The repeat passed all 628 cases including seven CombatSoundRulesTests and four GooPressureTests. The combined managed suite passed 567/567. The 17 open audio tests passed, including headers, hashes, peak and loop bounds, credits and the story pack. The audio tests include a new check for surges within the road loops.

**REVIEWED** via the Editor’s **Audition the combat set** command in Play Mode. The live listener recorded all 32 labels over 60.523 s at 48 kHz stereo. Both channels peaked at 0.2413. Pause, mute and reset each stopped three active sound voices. The four controlled enemy spawns were a separate check with the existing development fixture. Times in this table refer to the Editor’s capture.

| Cue | Start | Grade | Listening note |
| --- | ---: | --- | --- |
| `cockpit-caution` | 43.904 | A | Light descending pair. Clearly separated from the sharper missile warning. |
| `cockpit-critical` | 45.419 | A | The two lower, longer notes stay identifiable through a burst of fire. |
| `cockpit-incoming` | 46.933 | A | Bright double chirp with a gap between calls. Cuts through the laser cleanly. |
| `cockpit-hull` | 48.427 | A | Coarse rising two-part rasp. Hard to mistake for any of the three panel tones. |
| `lock-tone` | 49.963 | B | The single dry tap is readable alone and easy to miss under an arrival. |
| `lock-confirmed` | 51.456 | A | A high rising answer. Clear in the individual spawns. The missile alarm followed almost immediately in the fight. |
| `arrive-fighter` | 52.971 | B | Short, rounded engine pass. The least separated from the continuous engine bed. |
| `arrive-racer` | 54.485 | A | Quick chattering zip. The short duration makes the fast ship easy to distinguish. |
| `arrive-grappler` | 56.000 | A | A steady pitched pull ends with a distinct clamp. |
| `arrive-gunship` | 57.515 | A | Broad low surge and longer exhaust tail. The heaviest arrival. |

The separate roles pass triggered fighter, racer, grappler and gunship at 1, 5, 9 and 13 s. The combat run replayed the SALVO controls for 7,200 60 Hz simulation frames on each setting, including a propulsion repair at 8.00 s. The Windows observer used CANOPY’s own Unity resources. It logged all 32 cues on and zero by design with `-dogfightOldCombatSound`. The warning log first shows incoming at 36.05 s, caution at 44.07 s, critical at 56.08 s and hull emergency at 80.50 s. Ongoing incoming warnings are separated by 29 simulation frames, 0.483 s.

| Live Windows pilot, Ultra 1280 × 720 D3D11, Radeon Graphics | Median ms | p95 ms | Worst ms | Over 33 ms |
| --- | ---: | ---: | ---: | ---: |
| SALVO first minute | 16.669 | 17.031 | 17.696 | 0 |
| SALVO repeat | 16.667 | 17.031 | 18.461 | 0 |
| CANOPY chase | 16.668 | 17.433 | 21.945 | 0 |
| CANOPY cockpit | 16.680 | 17.560 | 21.669 | 0 |

The 3,599-frame CANOPY runs each lasted 60 s and used a different flight path from SALVO. The camera, graphics and cues also differ. The comparison cannot isolate sound cost. These timings exclude the fixed-step recordings. The unmodified CANOPY player also completed Luna’s pressure sabotage in one window with a 0.0775 m peak latch error, 19.60 ms worst active frame and no audio warning.

### Town Drive

**REVIEWED** through the first school pickup. The van sounds like a real car now. The belt and door give the clearest sense of getting inside, while the narrator partly masks the latch and starter. The old switches gave the steps and door a similar soft thud and the drive a constant hiss.

| Route time | What came through |
| --- | --- |
| 1.13–3.80 s, then 4.13–13.13 s | Nine distinct hard tile taps followed by 28 heavier, gritty steps. The outdoor breeze is audible without covering the guide. |
| 13.47–15.90 s | Driver latch under the boarding prompt. Belt pulls at 15.17 and ends with a distinct click, door shuts at 15.73, starter catches at 15.90 as the next instruction begins. Breeze gain falls from 0.180 outside to 0.033 with the door shut. |
| 20–23.17 s | The motor rises naturally as the van begins moving and reaches the street. At 3.45 m/s the motor pitch is 1.70×, tyres 0.029 and air 0.0023. At 20.12 m/s at 80 s they are 2.29×, 0.116 and 0.079. No obvious pulse from the motor. |
| 72–82 s | Traffic draws near and recedes. The loudest passing source changes from right to left, reaching gain 0.067 at 77.30 s. The cabin keeps it soft at 1,100 Hz cutoff. No open-door pass occurred. |
| 85–115 s | A repeated low swell and a brighter gust were obvious at steady speed. After the edits there is a little wind variation and much less rhythmic surging. |
| 179.17–261.67 s | Groceries, garden stop at 216.10, school arrival at 247.67 and both passengers secured at 261.67. The buckle prompt stays intelligible. |

**VERIFIED** with the narrator in all three 263.67 s runs at 30 Hz. The original recordings, `-townDriveOldSound` and revised recordings loaded 11, zero and 11 effects. The speed, filter and level traces matched byte for byte, with zero clipped samples. The original and revised peaks were 0.5321 against 0.5285 for the fallback.

Changed the `tires-loop` and `air-loop` recipes in `prepare_drive.py`. Each mixes three offset stretches of its existing recording, preserving length, crossfade and target RMS. The new high-pass on tyres reduces passing-engine rumble and the wind low-pass softens the whistle. Standard deviation of 200 ms stereo RMS readings on the same 30 s cruise dropped from 0.985 to 0.331 dB, compared with 0.318 dB for the fallback. Average RMS changed from −35.68 to −35.55 dBFS.

### First Contact and The Hum

**REVIEWED** the direct First Contact walk with and without `-contactOldSound`, then took a detour in both to cover grass and the classroom. In the direct recorded run, the house has a low bed and a hint of birds. At 2.18 s the pod gives a solid, short thump with a metallic edge. Tile taps run from 4.35 to 6.57 s. Approach at 6.78 s is a low swell, less tonal than before. The opening at 7.40 s is easy to hear. Outside, the birds sit over the breeze.

The recorded grass step was 6.05 dB stronger than tile in the source files and stood out sharply. Halved the gain of that recording alone in `ContactSound`. The fallback is unchanged. On the repeat the change to a softer crunch at 8.04–11.26 s is distinct from the tile without the earlier jump. The four blocks at 33.51, 36.78, 38.40 and 40.04 s sound wooden, with a short rattle and different pitches. All seven recordings loaded, zero on the fallback. No clipping in the detour.

**VERIFIED** The Hum through day two, 337.8 s of game audio. Played the same events against the previous pack from `45a02a60` in a parallel mixer. All 177 entries kept their offsets, durations and channel counts. All 155 entries outside the 22 replacements, including music and voices, were byte-identical. The existing peak limits leave the fence about 2.94 dB below its earlier mono RMS. Only the streak waveform in the current pack changed in KLAXON.

| Time | Listening notes |
| --- | --- |
| 2–19 s | Quiet room under the count and four takes of a wooden knock as the tower goes up. |
| 33.02–34.00 s | The approach now sweeps across before the impact. A heavy hit, a separate fence knock and falling blocks give way to clear dialogue. |
| 45.12–54 s | The night bed rises. Crickets have more detail than the old thin trill and leave space for “It’s glowing.” |
| 92.37–102.08 s | The creak reads more as a short snag than a prolonged squeak. The panel clacks at 95.17 s, partly under the score. The vent at 102.08 s has a clear steam sound. |
| 190.37–202.22 s | Two short jets replace the old boom at ignition. The sustained flame and wind build under speech with no obvious seam. |
| 281.62 s | Five simultaneous grass triggers read as a single landing crunch. The Hum’s tile takes were reviewed individually. No tile trigger occurred during this run. |

The original 5.66 s `streak` had its main rush after the 0.95 s descent, overlapping the next line. Reworked `prepare_story.py` to crossfade two pitched portions of the same whoosh from left to right. The slot stays the same size. Decoded mono RMS was −24.39 dBFS. About 99.99% of stereo energy now precedes impact, up from 2.12%. The simultaneous fence and landing peaked at 1.063, so the room’s `whump` call now uses 0.9 gain. The repeated 13 s pod window peaked at 0.978 with zero overs. Four channel samples still exceed full scale elsewhere in the chapter at 163.63 and 188.10 s, peak 1.026. Those are outside the landing and the delivered film. Leave the separate proposed Day 1 treatment under SD-189 open.

### Capture and checks

- **[KLAXON on lenovo/results](https://github.com/paulmalmquist/space_dragon/tree/4074e301/docs/reports/clips/2026-12-29-KLAXON-71492b1)** · `4074e301` · 2,730 frames, 1280 × 720 at 60 fps, stereo AAC at 48 kHz. The fighter arrives at 12.50 s. After the cut into the fight, incoming starts at 17.52 s and caution at 25.53 s. Critical and hull are in the longer runs. The pod hits at 35.53 s. The film uses game audio, review captions and short fades at scene cuts. SHA-256 `ba0029587e1c7a70b12bcb00de6534d0f97319836ab825da11e0fcf0412a8d86`.
- The combined Dogfight build supplied the working player and resources. The Town, First Contact and Hum recordings use isolated PALMETTO `a644fb24` Windows copies with locally compiled observers, updated game code and loose resources. An initial Town take had a rear-view component serialization mismatch. It was discarded and the scene’s original rear-view component retained for the repeats. No second Unity export. The final non-Dogfight changes await the next normal bundled build.
- The recorded runs had no Dogfight combat sound or Town Drive sound warning. Hum logged existing mesh index-buffer warnings. The other player exports, physical controls, WebGL, hardware listening and human play remain **NOT TESTED** in this review.
- The three changed effects were regenerated through the workshop functions using FFmpeg 9.1 with SoXR, the original sources and the repository ADPCM encoder compiled for binary Windows I/O. Existing unrelated waveforms and receipt rows were retained. No direct PCM edits. See the [drive credits](../../../assets/source/audio/open-drive/README.md) and [opening credits](../../../assets/source/audio/open-contact/README.md).
- The local **Space Dragon Sound** viewer in Downloads passed Edge playback and seeking for both films in H.264 MP4 and VP9 WebM, the 32-cue WAV jump and the link to the separate BLOOM viewer. Local measurements and recordings are under `sd-slingshot/artifacts/klaxon`.

### Tracking updates

SD-187 and DF-32 can record prompt 28 as reviewed in captured Windows audio. [SOUND_LIST](../../plans/SOUND_LIST.md) has provisional grades. Keep the human listening column open. Next, listen for the starter under speech, the fighter beside the motor and the panel under music on the Lenovo speakers and headphones. The proposed SD-189 landing, unconnected combat hooks and garden center effects remain separate.
