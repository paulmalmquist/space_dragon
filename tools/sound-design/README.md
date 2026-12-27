# Sound design · Scenes and musical identities

**MUS-01 · Three calls** · [Listening map and test record](../../docs/reports/2026-12-25-sos/README.md) · [Source](sos.py)

Skip, Lantern and Kite start at 0, 5 and 10 seconds in the short comparison. The one-minute edit gives each call twenty seconds to move through percussion, quiet and an answer. Each proposal has its own MIDI and WAV. Nothing in the player has changed.

**05 · Ripple** · [Test record](../../docs/reports/2026-12-25-identity-audio/README.md) · [Comparison](identity.py)

One seven-note phrase changes from a wooden mallet at 0 seconds to a blend at 5 seconds and a liquid synth at 10 seconds. The provisional character identity and its MIDI guide are an isolated part of MUS-01. Pass 04 still waits for the Dogfight milestone.

**03 · Arena with Dad** · [Test record](../../docs/reports/2026-12-25-arena-audio/README.md) · [Comparison](arena.py)

Two rising bells for a successful assist, one padded landing and three quick metallic taps for an optional parry concept. The edit folds to mono at 6.65 seconds. The Arena has no parry event.

**02 · Home to the van** · [Test record](../../docs/reports/2026-12-25-town-drive-audio/README.md) · [Comparison](departure.py)

Listen for the last outdoor steps, the weight landing on the seat and the door shutting. The second edit starts at 8.75 seconds. Only the exterior filter and level change as the door shuts. Both edits use original synthesis and a two-tone diagnostic signal. The navigator still gives visual directions.

**01 · The pod answers** · [SD-153](../../ideas/INBOX.md#sound-design-workstream) · [Test record](../../docs/reports/2026-12-24-sound-design/README.md)

The signal has three notes, G, E and A. They break up in the receiver. A low thump, the rattle of a shell and a handful of falling grit put the pod in the yard. When the latch releases, the same notes ring through clearly. The scanner, wooden blocks and installation each have a different attack. A missed scan stays silent.

## Next sound pass

On the next sound-design request, or a general build nudge when playable work is waiting on Unity, fetch the current `audio/sound-design` and integration heads. Take the first open item below. Keep each pass reproducible and leave the next action here. Preserve the earlier mix and compare at matched loudness. A short WAV and a tested finding are enough for Paul. No asset-approval request or unattended schedule.

| Order | Moment | Action and evidence |
| --- | --- | --- |
| 01 · ready to audition | First Contact | Eleven original replacements match the current generated clip lengths. Listen to the same 22.5-second edit twice. The second pass starts at 23.5 seconds. |
| 02 · ready to audition | Home to the van | [Matched open and closing cabin edits](../../docs/reports/2026-12-25-town-drive-audio/README.md) passed four offline checks. Blind listening and speaker checks remain open. |
| 03 · ready to audition | Arena with Dad | [Four offline checks](../../docs/reports/2026-12-25-arena-audio/README.md) detected all three rhythms in stereo and mono. Listening and player checks remain open. |
| 04 · next when eligible | Oscar in flight | Check the existing roar, beam and warnings against cruise and boost. Preserve protected layers. Keep licensed recordings on the local machine and out of standalone exports. Wait for the Dogfight milestone before changing it. |
| 05 · ready to audition | Musical identities | [Five offline checks](../../docs/reports/2026-12-25-identity-audio/README.md) cover one proposed voice across three stages. The three [SOS options](../../docs/reports/2026-12-25-sos/README.md) and story edit are ready. [MUS-01](../../docs/audio/MUSIC_PLAN.md) remains open for listening evidence and selection. |

## Reproduce the comparisons

From the repository root use Python 3.12 with NumPy 2.3.5 and SciPy 1.17.0, .NET SDK 8 and FFmpeg 7.1 with loudnorm. The tools write only to a fresh output and a temporary .NET project. The following commands do not install packages.

```sh
python3 -m unittest discover -s tools/sound-design -p 'test_sound.py' -v
python3 tools/sound-design/audition.py --out artifacts/sound/first-contact-01
python3 -m unittest discover -s tools/sound-design -p 'test_departure.py' -v
python3 tools/sound-design/departure.py --out artifacts/sound/home-to-van-02
python3 -m unittest discover -s tools/sound-design -p 'test_arena.py' -v
python3 tools/sound-design/arena.py --out artifacts/sound/arena-03
python3 -m unittest discover -s tools/sound-design -p 'test_identity.py' -v
python3 tools/sound-design/identity.py --out artifacts/sound/identity-05
python3 -m unittest discover -s tools/sound-design -p 'test_sos.py' -v
python3 tools/sound-design/sos.py --out artifacts/sound/sos-01
```

- [baseline.py](baseline.py) checks the reviewed C# source digest and reveal timing before compiling the existing pure PCM renderer in isolation. If the source changes, review its enum, timing and gain rules before accepting a new digest.
- [bank.py](bank.py) generates all eleven mono clips from resonant modes, oscillators and filtered noise. There are no recordings, third-party samples, private inputs or voices.
- [audition.py](audition.py) applies the same event edit, master, pitch changes and room-to-yard blend to both banks. It approximates movement, panning and resampling. It measures both WAV halves with FFmpeg, applies one constant gain per side and exports the comparison, four aligned stems, a MIDI pitch guide and a clip manifest.
- [test_sound.py](test_sound.py) checks reproducibility, event coverage, loop boundaries, fades, invalid inputs, stem reconstruction, the MIDI container, level matching and mono compatibility. The midrange check uses a 270–4600 Hz filter. It cannot establish how a physical phone sounds.

## Player test after the existing play gate

The Windows build and first family play have priority. Keep this material outside the Unity tree until the project permits a test. For a reversible trial, select the replacement bank at [ContactSound.Sync](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/ContactSound.cs) after opt-in. Default to the current renderer. Verify every manifest entry and sample count before switching. On any missing or invalid clip use the complete original bank.

Preserve the 0.48 master, one voice per cue, four-second proximity cooldown, footstep pitch and pan, block retrigger, pause and disposal. Trigger from gameplay events, never the audition clock. Compare normal, muted, skipped, interrupted and reloaded journeys with identical progress. Check real speakers and headphones, confirm that voices stop on pause, and measure allocation and first-use hitching. Keep any recordings private. Do not change rewards, saves, input, story or game timing to accommodate a sound.
