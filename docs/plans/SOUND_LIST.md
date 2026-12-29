# Sound list

The one list of every sound in Space Dragon: effects, ambience, music and voices, by scene. Keep it current: any change that adds, replaces or removes a sound updates its row here in the same commit (SD-187).

Read December 29, 2026 from `build/together` at 2ec0f49. Unity is the game ([SD-110](../decisions/2026-12-18-unity-authority.md)); the browser labs are listed at the end for reference only.

## How to read it

| Column | Meaning |
| --- | --- |
| **Made** | **Recorded**: a real recording, edited for the game. **Code**: synthesized by the game or a build script, no recording. **Voice**: synthetic speech (no person recorded). **Video**: the sound inside a video file |
| **License** | Where the file is allowed to come from. *Original* means written for this project. Paul, December 27: licensed packs are fine in this public repo ("im not selling this so they are ok in the repo"), so the Sonniss files can stay |
| **Grade** | **A** recorded or professionally designed, fits the moment. **B** good original sound that fits, would gain from a recording. **C** serviceable placeholder. **D** beep or chip-style placeholder; replace first |
| **Heard** | Whether a person has listened to it in the Windows player. Almost nothing has been; every grade below is from the source and the code, not from listening |

Counts today: about 260 sounds and lines across seven scenes. Recorded: 10 effects (5 Sonniss, 5 open-license). Everything else is made in code or is synthetic speech.

## Upgrade order

1. **Dogfight combat set (SD-187, this pass):** laser bolts, hits, shield, countermeasures, repair clicks, warnings, flyer thrust, cabin room tone. The Dogfight is changing to rapid laser shots, four views, repairs and Maria's shield; its cues are listed under [Dogfight · planned](#dogfight--planned-for-the-new-fight-sd-186).
2. **Luke's Playground and Arena:** 22 sine-sweep beeps (grade D). Next pass: recorded footsteps, landings, web snare and robot sounds.
3. **Town Drive:** the guide's voice is Windows' built-in text-to-speech (grade D). Car and road layers are code (grade C). Next: recorded car interior, door, belt and engine, from Sonniss Car Foley and Car Interior on the Lenovo or open recordings.
4. **The Hum:** music and story stingers are good original synthesis (B). Ambience and the pod landing would gain from recordings (C).

## Dogfight (`Dogfight.unity`)

Code: [DogfightAudio](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/DogfightAudio.cs), [DogfightSynth](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/DogfightSynth.cs), [FlightSoundMix](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/FlightSoundMix.cs). Credits: [AUDIO_CREDITS](../../unity/SpaceDragon/Assets/SpaceDragon/Dogfight/Imported/AudioOpen/AUDIO_CREDITS.md), shown in the pause panel.

### Flight

| Sound | When | File | Source | License | Made | Grade | Heard |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Engine loop | Always in flight, pitch and level by speed | `AudioOpen/engine-loop.wav` | Saab J35D Draken taxiing, Work With Sounds, Wikimedia Commons | CC BY 4.0 | Recorded | A | Clip only ([ECHO](../reports/2026-12-27-cloud-films/README.md#echo--dogfight)) |
| Slow air loop | Low speed | `AudioOpen/air-slow-loop.wav` | Storm Arwen 2022, Tsorthan Grove, OpenGameArt | CC0 (credited CC BY 4.0) | Recorded | A | Clip only |
| Fast air loop | High speed, crossfaded by speed | `AudioOpen/air-fast-loop.wav` | Strong Wind Blowing, Flixberry, OpenGameArt | CC BY 4.0 | Recorded | A | Clip only |
| Barrel roll air | Each roll | `AudioOpen/roll-air.wav` | Draken fly-by, Work With Sounds | CC BY 4.0 | Recorded | A | Clip only |
| Air brake | Hard brake, once per press | `AudioOpen/brake-air.wav` | Compressed Gas Leak, OpenGameArt | CC0 | Recorded | B | No |
| Boost surge | Boost held | `AudioV002/jet-surge-v002.wav` | 344 Audio, Air Designed | Sonniss GDC 2026 | Recorded | A | Clip only |
| Perfect-roll surge | Perfect dodge | Boost surge at 1.1× pitch | As above | Sonniss | Recorded | B | No |
| Code flight bed and roll whoosh | Fallback only, when a recording is missing or `EnableRecordedFlightSound` is off | — | `DogfightSynth.FlightBed`, `RollWhoosh` | Original | Code | C | Earlier builds |

### Weapons and hits (today, before the laser change)

| Sound | When | File | Source | License | Made | Grade | Heard |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Laser fire | Each laser pulse, at most every 0.11 s | Built at start from `machine-blast-v002` plus a code thump | Sonniss machine blast, resampled 1.2× | Sonniss + original | Recorded + code | C: an explosion stretched into a shot, not a laser | No |
| Missile launch | Missile away, wingman run | Built from `jet-surge-v002` plus a code thump | Sonniss | Sonniss + original | Recorded + code | B | No |
| Explosion | Enemy destroyed, gas pocket, rock | `AudioV002/machine-blast-v002.wav` | Epic Stock Media, Anime Game | Sonniss | Recorded | B: cartoon-leaning | No |
| Hit | Player hit, enemy hit, finisher | `AudioV002/metal-impact-v002.wav` | The Noisery, Moaning Metal | Sonniss | Recorded | A | No |
| Dragon roar | Breath wind-up | `AudioV002/dragon-roar-v002.wav` | 344 Audio, Dinosaurs Vol. 2, plus a werewolf growl layer | Sonniss | Recorded | A | No |
| Breath beam | Charged breath | `AudioV002/fire-breath-v002.wav` | Epic Stock Media, Elemental Mutation | Sonniss | Recorded | A | No |
| Gas hiss | Near a gas pocket | Breath recording at 0.85× | Sonniss | Sonniss | Recorded | C | No |
| Enemy arrival | A fighter, racer, grappler or gunship enters | Metal, surge or blast at changed pitch | Sonniss | Sonniss | Recorded | C: reused, not their own | No |

### Cockpit warnings and interface

| Sound | When | Source | Made | Grade | Heard |
| --- | --- | --- | --- | --- | --- |
| Caution | Once per caution | `DogfightSynth.Chime` 660 Hz | Code | C | No |
| System critical | Every 2.4 s | Chime 440 to 392 Hz | Code | C | No |
| Incoming missile | Every 0.48 s | Chime 988 to 880 Hz, 3 pulses | Code | C | No |
| Hull emergency | Every 0.78 s | Chime 330 to 523 Hz | Code | C | No |
| Lock tone, lock confirmed | Tracking starts, lock made; SPANNER part step | Chimes 784 to 880, 1047 to 1319 Hz | Code | C | No |
| Repair complete | Repair done, SPANNER sabotage, repair boost | Chime 523 to 784 Hz | Code | C | No |
| Old beeps | Only with the realistic layer off | `DogfightAudio.Tone` | Code | D | Earlier builds |

### Dogfight · planned for the new fight (SD-187)

The other Dogfight thread is replacing the long beam with rapid single laser shots and adding cockpit, inside, chase and flyer views, repair puzzles, Maria's shield and countermeasures. These cues are designed for it. Each has a hook in [DogfightCombatSound](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/DogfightCombatSound.cs) that the fight code calls; nothing is wired into that thread's files from here. State and sources are filled in by the combat set's receipt.

| Sound | Hook | Wanted | Status |
| --- | --- | --- | --- |
| Laser bolt, twin | `LaserBolt(side)` | A short, bright snap with a falling zap, under 0.2 s, two slightly different takes so rapid fire doesn't machine-gun one sample; left and right panned | See the combat set receipt |
| Laser hit on hull | `LaserImpact(shielded)` | Metal tick with a short sizzle; a glassier ring when an enemy shield takes it | See receipt |
| Shield up, hum, hit, down | `ShieldUp`, `ShieldHum(level)`, `ShieldHit(strength)`, `ShieldDown` | Maria's shield from inside the dragon: a rising electric swell, a low steady hum whose level follows shield strength, a bright crackle per hit, a falling crackle when it fails | See receipt |
| Countermeasures | `Countermeasure()` | Three quick pops and a hiss of flares leaving the hull | See receipt |
| Repair clicks | `RepairClick()`, `RepairWrong()`, `RepairDone()` | Ratchet and latch clicks per puzzle step, a dull clunk for a wrong move, a solid latch and a rising tone when fixed | See receipt |
| Missile warning | `MissileWarning(on)` | A repeating two-tone radar warble that speeds up as the missile closes | See receipt |
| Flyer thrust | `FlyerThrust(throttle)`, `FlyerDash()` | The flyer's suit jets: a close, tight thruster loop and a short burst for each dodge | See receipt |
| Swarm clock | `SwarmTick(urgency)` | A soft tick that speeds up while a family member is outside the dragon | See receipt |
| Cabin room tone | `CabinTone(inside)` | Inside the dragon: a muffled ship interior hum under everything; outside it fades away | See receipt |
| Hyperspace | `HyperspaceSpool()`, `HyperspaceJump()` | A rising spool, then a deep whoosh | See receipt |

## Luke's Playground and Luke's Arena

Code: [PlaygroundGame](../../unity/SpaceDragon/Assets/SpaceDragon/Playground/Runtime/PlaygroundGame.cs) (`Tone`, `Chime`), [ArenaGame](../../unity/SpaceDragon/Assets/SpaceDragon/Playground/Runtime/ArenaGame.cs). All original, all made in code at start, none heard by a person.

| Sound | Scene | When | Made | Grade |
| --- | --- | --- | --- | --- |
| Jump | Both | Jump, hop, bounce | Code sweep 300 to 620 Hz | D |
| Land | Both | Landing, louder on a hard landing | Code sweep 150 to 70 Hz with noise | D |
| Tether / snare | Both | Web attaches; robot snared | Code sweep 900 to 1700 Hz | D |
| Spark | Both | Pickup, flight ring hit | Two-note chime | C |
| Finish | Playground | Course finished | Four-note chime | C |
| Pounce | Arena | Robot pounces | Code sweep | D |
| Impact | Arena | Robot hits something | Code sweep | D |
| Boop | Arena | Robot freed | Code sweep 520 to 130 Hz | D |
| Hit | Arena | Luke is hit (nothing is lost) | Code sweep | D |
| Alert | Arena | Luke is spotted | Code sweep | D |
| Wind-up | Arena | Robot winds up | Code sweep 200 to 640 Hz | D |
| Caught | Arena | Caught in the light | Code sweep 880 to 220 Hz | D |
| Wave | Arena | New wave | Two-note chime | C |
| Star | Arena | New star | Four-note chime | C |
| Rocket Toss | Arena | Dad's toss | Code sweep | D |
| Hang | Arena | Hang from the anchor | Two-note chime | C |
| Dive | Arena | Dive | Code sweep | D |
| Stun | Arena | Dad's stun | Two-note chime | C |

An offline study ([Arena 03](../reports/2026-12-25-arena-audio/README.md)) designed better assist, landing and parry sounds; not in the game yet.

## Town Drive

Code: [TownDriveDepartureSound](../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/TownDriveDepartureSound.cs), [TownDriveRoadSound](../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/TownDriveRoadSound.cs), [TownDriveGardenSound](../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/TownDriveGardenSound.cs), [TownDriveAfternoonAudio](../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/TownDriveAfternoonAudio.cs). Heard only in film captures ([ECHO](../reports/2026-12-27-cloud-films/README.md#echo--town-drive), [STARDUST](MASTER_LIST.md)).

| Sound | When | Made | Grade |
| --- | --- | --- | --- |
| Footsteps on tile and path | Walk to the van | Code clicks and noise | C |
| Driver door latch, door close, seat belt | Boarding | Code | C |
| Engine start | After the door shuts | Code | C |
| Breeze | Outside the van | Code noise loop | C |
| Motor, tires, air | Driving, by speed; muffled inside the cabin | Code loops | C |
| Passing cars | Each displayed car, filtered as it passes | Code | C |
| Garden visit: breeze, fan, gravel, concrete steps, cart, signal, recovery, latch, motor, door | Garden center stop | Code | C |
| Buckle clicks | Buckling each child, a different pair of notes per seat | Code | B |
| Guide voice: 13 lines ("Hold W to walk to the door.", "First stop, the grocery store.", "Here we are. Home!") | Directions on the drive | Windows' built-in speech voice, made on the Lenovo by [prepare-town-guide.ps1](../../tools/unity/prepare-town-guide.ps1) | Voice | D: robotic; the story's Kokoro voices would match the rest of the game |

## The Hum (chapter one) and the Story Night

All sound lives in one pack, `unity/SpaceDragon/StoryData/sounds.snd`, made by [tools/story](../../tools/story/README.md) (`sounds.py`, `music.py`, `voices.py`, `pack_sounds.py`). Sources: [NOTICE](../../unity/SpaceDragon/StoryData/NOTICE.md). Heard in the [DAYBREAK and ECHO films](../reports/2026-12-27-cloud-films/README.md#echo--the-hum); not by a person in a live player.

### Music (original, written and synthesized in code)

| Cue | Where | Grade |
| --- | --- | --- |
| `m_title` | Title | B |
| `m_home` | The living room, a 32-beat loop | B |
| `m_yard` | The yard, a loop | B |
| `m_wonder` | The pod and the reveal | B |
| `m_fly` | Flying | B |
| `m_night` | Night close | B |

### Effects (original, made in code)

| Cue | What | Grade |
| --- | --- | --- |
| `amb_room`, `amb_night`, `wind`, `stream` | Room tone, night yard, wind, the launch stream's crowd (loops) | C |
| `signal`, `longnote`, `glitch`, `screenoff` | The SOS signal, its held note, the TV glitch and switching off | B |
| `streak`, `whump`, `hiss` | The pod crossing the sky, landing and venting | C: a recorded impact would sell the landing |
| `podbreath`, `podsing`, `unfold` | The pod breathing, singing and opening | B |
| `fence`, `creak` | The fence panel lift | C |
| `suit_paul`, `suit_maria`, `suit_luke`, `suit_luna`, `suit_lyla` | Each suit's reveal, in that person's instrument | B |
| `visor`, `ding`, `shield`, `thwip`, `limbs`, `tower`, `slide`, `pop` | Visor, reveal ding, Maria's shield, Luke's web, silver limbs, Luna's goo tower, slide, pop | B |
| `thruston`, `thrust` | Boot flames lighting, and their loop | C |
| `lampclick`, `tick`, `soft`, `mapopen` | Lamp switch, interface tick, soft confirm, the map opening | B |
| `block0` to `block3`, `tile0` to `tile3`, `grass0` to `grass3`, `splash0` to `splash3`, `goo0` to `goo3`, `note0` to `note6` | Blocks, footsteps on tile and grass, splashes, goo, the seven melody notes | C |

### Voices

| Speaker | Lines | Voice | Grade |
| --- | ---: | --- | --- |
| Luke | 28 | Kokoro-82M stock voices `af_sky` and `am_puck`, blended and shifted | B |
| Paul | 27 | Kokoro `am_michael` | B |
| Maria | 26 | Kokoro `af_heart` | B |
| Luna | 12 | Kokoro `af_bella` and `af_sky` | B |
| Lyla | 11 | Kokoro `af_sarah` and `af_nova` | B |
| Narrator | 5 | Kokoro `bf_emma` and `af_heart` | B |
| Launch stream | 2 | Kokoro `bm_george` | B |

Synthetic stock voices, Apache-2.0 model; nobody was recorded or copied. Lines are in [cfg/lines.json](../../tools/story/cfg/lines.json); [heard.md](../../tools/story/voice-workshop/heard.md) lists lines a speech recognizer found unclear.

## First Contact (the opening)

Code: [ContactSound](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/ContactSound.cs). Eleven cues, made in code at start, opt-in.

| Cue | When | Grade |
| --- | --- | --- |
| Room, Yard | Ambience loops inside and outside | C |
| Signal | The SOS signal | B |
| Impact | The pod lands | C |
| Near | Approaching the pod | C |
| Open | The pod opens | B |
| Scan | Lyla's scan | B |
| Floor, Grass | Footsteps by surface | C |
| Block | Blocks, by shape | C |
| First note | The first melody note | B |

An offline remake of all eleven ([First Contact 01](../reports/2026-12-24-sound-design/README.md)) exists outside the game.

## Launch Lab

| Sound | Source | License | Grade |
| --- | --- | --- | --- |
| Launch surge | `LaunchLab/Imported/jet-surge-v001.wav`, 344 Audio Air Designed | Sonniss | B |
| Launch video sound | `videos/launch-blender-720.mp4` | Original render | C |

## Front door and recording

The front door has no sounds of its own; its Sound switch turns all game sound on or off. [OfflineFilm](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/OfflineFilm/OfflineFilm.cs) and `FilmVoice` record the game mix into films; they make no sound of their own.

## Browser labs (reference only, not the game)

| Set | Files | Made | Note |
| --- | --- | --- | --- |
| Starter bank | 16 WAVs in `assets/game/audio/starter/` | Code | Never wired into a game |
| Sonniss v001 | 5 WAVs in `public/assets/audio/sonniss-gdc-2026/` | Recorded | The browser Dogfight lab |
| Lab synthesis | `src/game/**/*audio*.ts`, `src/prototypes/dogfight/assets/audio.js` | Code | First Contact, Drive, Relay and Dogfight labs |

## Changes

- **December 29 (SD-187):** list made. Dogfight combat set planned for the new laser fight.
