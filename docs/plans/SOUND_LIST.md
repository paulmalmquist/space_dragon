# Sound list

The one list of every sound in Space Dragon: effects, ambience, music and voices, by scene. Keep it current: any change that adds, replaces or removes a sound updates its row here in the same commit (SD-187).

Read December 29, 2026 from `build/together` at 9af3624, with the combat set (SD-187) added. Unity is the game ([SD-110](../decisions/2026-12-18-unity-authority.md)); the browser labs are listed at the end for reference only.

## How to read it

| Column | Meaning |
| --- | --- |
| **Made** | **Recorded**: a real recording, edited for the game. **Code**: synthesized by the game or a build script, no recording. **Voice**: synthetic speech (no person recorded). **Video**: the sound inside a video file |
| **License** | Where the file is allowed to come from. *Original* means written for this project. Paul, December 27: licensed packs are fine in this public repo ("im not selling this so they are ok in the repo"), so the Sonniss files can stay |
| **Grade** | **A** recorded or professionally designed, fits the moment. **B** good original sound that fits, would gain from a recording. **C** serviceable placeholder. **D** beep or chip-style placeholder; replace first |
| **Heard** | Whether a person has listened in the Windows player. SALVO and KLAXON grades are provisional AI reviews of captured game audio. Human listening remains open. |

Counts today: about 280 sounds and lines across seven scenes. Recorded: 100 effects (5 Sonniss, 5 open-license flight cues, 32 open-license Dogfight combat, cockpit and arrival cues, 18 open-license Playground and Arena sounds with 4 extra takes, 11 open-license Town Drive sounds, 7 First Contact sounds, 22 effects in The Hum's pack). Everything else is made in code or is synthetic speech.

## Upgrade order

1. **Dogfight combat set (SD-187)** — [SALVO](../reports/2026-12-29-combat-sound/README.md#lenovo) covered all 22 cues in Play Mode and compared live Windows gameplay against the old sounds. The laser and repair completion play now. Check headphones and speakers, then review quieter cues as their hooks enter combat. [KLAXON](../reports/2026-12-29-combat-sound/README.md#lenovo-prompt-28) covered the ten new cockpit, targeting and arrival sounds and the 32-cue Editor audition.
2. **Luke's Playground and Arena (SD-187)** — [SALVO](../reports/2026-12-29-combat-sound/README.md#playground-and-arena) compared the recorded cues to the synthesized set in both games. Listen for the pickup bell beside jumps and how closely the wave and stun bells overlap. The Arena 03 assist and parry ideas remain open.
3. **Town Drive** — [SALVO](../reports/2026-12-29-combat-sound/README.md#town-drive) compared the narrator and Windows through the first school pickup. The narrator has the more natural cadence. Both now finish the driving instruction before giving the first destination. [KLAXON](../reports/2026-12-29-combat-sound/README.md#lenovo-prompt-28) compared all 11 car and walking sounds through the same pickup. Recheck the driver latch and starter under the narrator. The garden center sounds remain open.
4. **The Hum and First Contact (SD-187)** — [KLAXON](../reports/2026-12-29-combat-sound/README.md#lenovo-prompt-28) reviewed all 22 pack changes and seven opening recordings. Listen again on speakers and headphones, especially to the fence under the score and grass steps. The splash, goo and launch crowd remain open.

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

### Weapons and hits

| Sound | When | File | Source | License | Made | Grade | Heard |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Laser fire | Each twin shot (rapid laser, SD-185), at most every 0.11 s | `laser-left` and `laser-right` from the combat set; the old cue (machine blast plus a code thump) only if the set is missing or with `-dogfightOldCombatSound` | Kenney Sci-Fi Sounds, layered | CC0 | Recorded designs | A | No |
| Missile launch | Missile away, wingman run | Built from `jet-surge-v002` plus a code thump | Sonniss | Sonniss + original | Recorded + code | B | No |
| Explosion | Enemy destroyed, gas pocket, rock | `AudioV002/machine-blast-v002.wav` | Epic Stock Media, Anime Game | Sonniss | Recorded | B: cartoon-leaning | No |
| Hit | Player hit, enemy hit, finisher | `AudioV002/metal-impact-v002.wav` | The Noisery, Moaning Metal | Sonniss | Recorded | A | No |
| Dragon roar | Breath wind-up | `AudioV002/dragon-roar-v002.wav` | 344 Audio, Dinosaurs Vol. 2, plus a werewolf growl layer | Sonniss | Recorded | A | No |
| Breath beam | Charged breath | `AudioV002/fire-breath-v002.wav` | Epic Stock Media, Elemental Mutation | Sonniss | Recorded | A | No |
| Gas hiss | Near a gas pocket | Breath recording at 0.85× | Sonniss | Sonniss | Recorded | C | No |
| Enemy arrival | A fighter, racer, grappler or gunship enters | Since SD-187 each role has its own: `arrive-fighter` (small engine passing left to right), `arrive-racer` (high whine and zip), `arrive-grappler` (magnetic hum and a clamp), `arrive-gunship` (deep boom and a heavy engine). The reused Sonniss pitch shifts only without the set | Kenney, rubberduck, bart, artisticdude | CC0 | Recorded designs | B fighter, A others | No |

### Cockpit warnings and interface

| Sound | When | Source | Made | Grade | Heard |
| --- | --- | --- | --- | --- | --- |
| Caution | Once per caution | `cockpit-caution`: a two-note fall from the panel speaker (Kenney interface tones). The chime only without the set | Recorded design | A | No |
| System critical | Every 2.4 s | `cockpit-critical`: two low strikes at 440 Hz over a soft alarm (Kenney, EZduzziteh) | Recorded design | A | No |
| Incoming missile | Every 0.48 s | `cockpit-incoming`: a bright, fast double pip (Kenney, rubberduck), 0.36 s | Recorded design | A | No |
| Hull emergency | Every 0.78 s | `cockpit-hull`: a low rising warble with an edge (Frenchyboy alarm, Kenney), 0.6 s | Recorded design | A | No |
| Lock tone, lock confirmed | Tracking starts, lock made; SPANNER part step | `lock-tone` (one soft tick) and `lock-confirmed` (a rising pair), Kenney interface tones | Recorded design | B tick, A confirmation | No |
| Repair complete | Repair done and other members’ SPANNER sabotage | `repair-done` plays a latch, connector and rising confirmation. Starts, boosts, pickups and recovery keep the earlier chime. | Recorded designs | A | No |
| Luna’s pressure injector | Three successive strokes and the completed release | BLOOM adds generated valve strokes and a low burst with a spray of bubbles | Code | B | No |
| Old beeps | Only with the realistic layer off | `DogfightAudio.Tone` | Code | D | Earlier builds |

### Dogfight · combat set for the new fight (SD-187)

Designed for the [full dogfight plan](DOGFIGHT_PLAN.md): rapid single laser shots, four views, repair puzzles, Maria's shield, countermeasures and the flyer. Files: `Dogfight/Resources/DogfightCombat/*.bytes`, made by [prepare_combat.py](../../tools/sound-workshop/prepare_combat.py) from CC0 recordings ([sources, layers and credits](../../assets/source/audio/open-combat/README.md)). Played by [DogfightCombatSound](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/DogfightCombatSound.cs), which follows the Dogfight's sound switch and pause, ducks under cockpit warnings and holds its own headroom. `-dogfightOldCombatSound` turns it off to compare. See [SALVO listening notes](../reports/2026-12-29-combat-sound/README.md#audition-of-all-22-cues) for each provisional grade.

**Playing now** means the existing fight already calls it. **Hook** means the call is ready for the fight code (DF-27 to DF-29) and plays nothing until that code calls it.

| Cue | Hook | When | Made from | Length | State | AI grade |
| --- | --- | --- | --- | ---: | --- | --- |
| `laser-left`, `laser-right` | `LaserBolt()` | Each twin shot; both wings together, panned left and right; the pitch walks over four steps so rapid fire never repeats exactly | Kenney laserSmall and laserLarge, layered | 0.24 s | Playing now, through `PlayFire` | A |
| `laser-impact` | `LaserImpact(false)` | A bolt lands on hull | Kenney metal impact, electric sizzle (faxcorp) | 0.32 s | Hook | B |
| `shield-impact` | `LaserImpact(true)` | A bolt splashes on an enemy shield | StarNinjas shield block, Kenney force field | 0.5 s | Hook | B |
| `shield-up` | `ShieldUp()` | Maria raises or augments the shield | faxcorp power-up, Kenney force field, bart's shield | 1.3 s | Playing now in [BULWARK](../reports/2026-12-29-bulwark/README.md) | A |
| `shield-hum-loop` | `ShieldHum(strength)` | While the shield holds; level and pitch follow strength | zeroisnotnull energy loop, Kenney low engine, faxcorp crackle | 4 s loop | Playing now in [BULWARK](../reports/2026-12-29-bulwark/README.md) | B |
| `shield-hit` | `ShieldHit(strength)` | A shot lands on Maria's shield | faxcorp shield hit and crack, Kenney force field | 0.6 s | Playing now in [BULWARK](../reports/2026-12-29-bulwark/README.md) | A |
| `shield-down` | `ShieldDown()` | An arc or the whole shield fails | faxcorp power-down, Cough-E machine shutdown | 1.5 s | Playing now in [BULWARK](../reports/2026-12-29-bulwark/README.md) | A |
| `countermeasure` | `Countermeasure()` | Three flares (dragon) or a flare ring (flyer) | qubodup flare ignition ×3, Kenney knocks, bart's steam | 1.2 s | Hook | B |
| `repair-click` | `RepairClick()` | Select a station, fit a plate, turn a pipe, tune a dial or turn a ring | BMacZero click, Kenney interface | 0.22 s | Playing now in JUMPSTART | A |
| `repair-wrong` | `RepairWrong()` | Mismatch, displaced ring or early jump attempt | BMacZero clank, Kenney interface | 0.45 s | Playing now in JUMPSTART | A |
| `repair-done` | `RepairDone()` | A repair finishes | BMacZero ratchet and latch, CleytonKauffman plug, Kenney confirmation | 1.0 s | Playing now, through `PlayRepair` | A |
| `missile-lock` | `MissileLock(step)` | An enemy lock building, three rising steps | rubberduck beep | 0.16 s | Hook | B |
| `cockpit-caution`, `cockpit-critical`, `cockpit-incoming`, `cockpit-hull` | `AlarmClip(alarm)` | DogfightAudio's one alarm voice, same priority and repeat rates as before (added December 29, [originals](../../assets/source/audio/open-cockpit/README.md)) | Kenney interface, EZduzziteh and Frenchyboy alarms, rubberduck beep | 0.36 to 0.95 s | Playing now | A each |
| `lock-tone`, `lock-confirmed` | `LockTone()`, `LockConfirmed()` | Tracking starts; lock made | Kenney interface | 0.16 s, 0.36 s | Playing now | B for tracking, A for confirmation |
| `arrive-fighter`, `arrive-racer`, `arrive-grappler`, `arrive-gunship` | `EnemyArrival(role)` | An enemy of that role enters | Kenney sci-fi, rubberduck, bart's warp engine, one artisticdude swish | 0.9 to 1.8 s | Playing now | B for the fighter, A for the other three |
| `missile-warning` | `MissileWarning(on, closeness)` | A missile in flight; repeats every 0.62 s, quickening to 0.16 s as it closes | rubberduck beeps | 0.24 s | Hook | A |
| `swarm-tick` | `SwarmClock(on, urgency)` | While a family member is outside; 1 s ticks quickening to 0.25 s | Kenney tick and click | 0.08 s | Hook | B |
| `flyer-thrust-loop` | `FlyerThrust(throttle)` | The flyer's suit jets | Kenney thruster ×2, EZduzziteh thruster | 3 s loop | Hook | B |
| `flyer-dash` | `FlyerDash()` | An acrobatic dodge | EZduzziteh boost, Kenney thruster | 0.7 s | Hook | A |
| `repulsor-blast` | `RepulsorShot()` | The flyer's palm blast | Kenney force field and large laser, EZduzziteh boost | 0.55 s | Hook | A |
| `laser-overheat` | `LaserOverheat()` | The wings lock from laser heat | two staggered bart steam vents, filtered faxcorp motor | 1.0 s | Hook | A |
| `cabin-tone-loop` | `CabinTone(inside)` | CANOPY brings room tone up in the cockpit and fades it out for chase or suit flight. JUMPSTART carries it through all five stations | gmason ship rumble, rubberduck machine loop | 8 s loop | Cockpit and cabin | B |
| `hyperspace-spool` | `HyperspaceSpool()` | Arming the fold after alignment | bart's warp engine, faxcorp charge | 2.4 s | Playing now in JUMPSTART | A |
| `hyperspace-jump` | `HyperspaceJump()` | The fold | Kenney low explosion, messersm warp-out, bart's warp engine | 2.2 s | Playing now in JUMPSTART | A |

Still to design for the plan: the weapons-rack dials' notes, the power panel's pips and the flyer's decoy. Until then the decoy can use `FlyerDash` and the pips `RepairClick`.

## Luke's Playground and Luke's Arena

Code: [PlaygroundGame](../../unity/SpaceDragon/Assets/SpaceDragon/Playground/Runtime/PlaygroundGame.cs), [ArenaGame](../../unity/SpaceDragon/Assets/SpaceDragon/Playground/Runtime/ArenaGame.cs) and [PlaygroundSounds](../../unity/SpaceDragon/Assets/SpaceDragon/Playground/Runtime/PlaygroundSounds.cs). Since SD-187 every sound is a design from CC0 recordings in `Playground/Runtime/Resources/PlaygroundSound/*.bytes`, made by [prepare_play.py](../../tools/sound-workshop/prepare_play.py) ([sources, layers and credits](../../assets/source/audio/open-play/README.md)). The old code-made beeps (`Tone`, `Chime`) stay as the fallback for a missing file, and `-playgroundOldSound` picks them all to compare. Nothing is a fail sound: bumps and catches are soft, because nothing can be lost. The grades below reflect the [AI review of the Windows mix](../reports/2026-12-29-combat-sound/README.md#playground-and-arena). A person still needs to listen.

| Sound | Scene | When | Made | Grade |
| --- | --- | --- | --- | --- |
| Jump (`jump`) | Both | Jump, hop, bounce | A suit rustle and a quick air swish (artisticdude); three takes that rotate; 0.3 s | A |
| Land (`land`) | Both | Landing, louder on a hard landing | A real footstep on hard ground over a low body thud (GboxMikeFozzy, Macro); three takes; 0.4 s | A |
| Tether / snare (`tether`) | Both | Web attaches; robot snared | A whip snap, a sticky blob and a latch click (artisticdude); 0.32 s | A |
| Spark (`spark`) | Both | Pickup, flight ring hit | A real bell with a coin glint (PWL, artisticdude); 0.9 s | B |
| Finish (`finish`) | Playground | Course finished | Three bell strikes climbing (PWL); 1.8 s | A |
| Pounce (`pounce`) | Arena | Robot pounces | A servo whirr, a swish and feet hitting (BMacZero, artisticdude, Macro); 0.6 s | A |
| Impact (`impact`) | Arena | Robot hits something | A metal clank on a body thud (BMacZero, Macro); 0.5 s | A |
| Boop (`boop`) | Arena | Robot freed | A soft shell pop, a bubble and a friendly bell (Kenney, artisticdude, PWL); 0.8 s | A |
| Hit (`hit`) | Arena | Luke is hit (nothing is lost) | A padded thump and a suit rustle; no buzzer (artisticdude, Macro); 0.35 s | A |
| Alert (`alert`) | Arena | Luke is spotted | A short electronic chirp (NenadSimic, artisticdude); 0.4 s | A |
| Wind-up (`windup`) | Arena | Robot winds up | A rising servo squeeze and a rattle (qubodup, BMacZero); 0.95 s | A |
| Caught (`caught`) | Arena | Caught in the light | A soft low tone and a falling bell (artisticdude, PWL); 0.6 s | A |
| Wave (`wave`) | Arena | New wave | A low bell answered a fifth higher (PWL); 1.4 s | B |
| Star (`star`) | Arena | New star | A bell climbing an octave in three strikes, with a shimmer (PWL, artisticdude); 1.6 s | B |
| Rocket Toss (`toss`) | Arena | Dad's toss | A rush of air and a thruster burst (pyranostudios, artisticdude, Kenney); 0.6 s | A |
| Hang (`hang`) | Arena | Hang from the anchor | A small metal ring and a line creak (artisticdude); 0.5 s | B |
| Dive (`dive`) | Arena | Dive | A falling swish of air (artisticdude, pyranostudios); 0.45 s | B |
| Stun (`stun`) | Arena | Dad's stun | Two bell strikes 172 ms and an octave apart, from the Arena 03 study (PWL, artisticdude); 1.3 s | B |

An offline study ([Arena 03](../reports/2026-12-25-arena-audio/README.md)) designed assist, landing and parry sounds; its two-strike stun timing is used above, the rest is not in the game yet.

## Town Drive

Recorded sounds: `TownDrive/Runtime/Resources/TownDriveSound/*.bytes`, made by [prepare_drive.py](../../tools/sound-workshop/prepare_drive.py) from CC0 recordings ([sources and credits](../../assets/source/audio/open-drive/README.md)), loaded by [TownDriveRecordings](../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/TownDriveRecordings.cs). Each missing file keeps its code-made sound, and `-townDriveOldSound` picks them all to compare. Code: [TownDriveDepartureSound](../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/TownDriveDepartureSound.cs), [TownDriveRoadSound](../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/TownDriveRoadSound.cs), [TownDriveGardenSound](../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/TownDriveGardenSound.cs), [TownDriveAfternoonAudio](../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/TownDriveAfternoonAudio.cs). The [SALVO comparison](../reports/2026-12-29-combat-sound/README.md#town-drive) used the game audio mix. Earlier films include [ECHO](../reports/2026-12-27-cloud-films/README.md#echo--town-drive) and [STARDUST](MASTER_LIST.md).

| Sound | When | Made | Grade |
| --- | --- | --- | --- |
| Footsteps on tile and path | Walk to the van | Since SD-187: `step-tile` (a heel on stone, TinyWorlds) and `step-path` (a shoe on concrete with grit, GboxMikeFozzy and TinyWorlds); the game still varies each step's pitch | A |
| Driver door latch, door close, seat belt | Boarding | Since SD-187: `door-latch` and `door-close` (a recorded car door, looneybits) and `belt` (a pull and a click, designed from artisticdude and BMacZero foley) | B latch, A close and belt |
| Engine start | After the door shuts | Since SD-187: `engine-start`, a recorded starter and catch (looneybits) | B under speech |
| Breeze | Outside the van | Since SD-187: `breeze-loop`, a steady stretch of real wind, softened (Flixberry, CC BY 4.0, credited) | A |
| Motor, tires, air | Driving, by speed; muffled inside the cabin | Since SD-187: `motor-loop` (a recorded engine, jwiese) and `tires-loop` (a steady stretch of street traffic, IgnasD), and `air-loop` (real wind, Flixberry, CC BY 4.0, credited), at the same loudness and with the same pitch and muffling from the game | A after loop edits |
| Passing cars | Each displayed car, filtered as it passes | Since SD-187: `passing-loop`, street traffic with a car engine under it (IgnasD, domasx2); the game moves, pitches and filters it per car as before | B inside the van |
| Garden visit: breeze, fan, gravel, concrete steps, cart, signal, recovery, latch, motor, door | Garden center stop | Code | C |
| Buckle clicks | Buckling each child, a different pair of notes per seat | Code | B |
| Guide voice: 13 lines ("Hold W to walk to the door.", "First stop, the grocery store.", "We made it home. Here we are.") | Directions on the drive | Since SD-187: the story's narrator voice (Kokoro stock voices `bf_emma` and `af_heart`, as in The Hum), spoken on GitHub by [town_guide.py](../../tools/story/town_guide.py) into `TownDrive/Runtime/Resources/TownDriveGuideVoice.bytes`; a recognizer's check is in [town-guide-heard.md](../../tools/story/voice-workshop/town-guide-heard.md). The Windows built-in voice from [prepare-town-guide.ps1](../../tools/unity/prepare-town-guide.ps1) is the fallback, and `-townDriveWindowsVoice` picks it to compare | A for narrator, B for Windows in AI review. Voice choice remains PROPOSED. |

## The Hum (chapter one) and the Story Night

All sound lives in one pack, `unity/SpaceDragon/StoryData/sounds.snd`, made by [tools/story](../../tools/story/README.md) (`sounds.py`, `music.py`, `voices.py`, `pack_sounds.py`). Since SD-187, 22 of its effects are recorded designs written into the pack in place by [prepare_story.py](../../tools/sound-workshop/prepare_story.py), at the same length and loudness ([originals and credits](../../assets/source/audio/open-contact/README.md)). Sources: [NOTICE](../../unity/SpaceDragon/StoryData/NOTICE.md). Earlier version heard in the [DAYBREAK and ECHO films](../reports/2026-12-27-cloud-films/README.md#echo--the-hum). Grades for the new pack reflect the [KLAXON](../reports/2026-12-29-combat-sound/README.md#lenovo-prompt-28) AI review. Human listening remains open.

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
| `amb_room`, `amb_night`, `wind` | Room tone, night yard, wind (loops) | Since SD-187: recorded designs in the pack (qubodup hum, Wolfgang_ crickets, Thimras park wind), at the old loudness. A |
| `stream` | The launch stream's crowd (loop) | C |
| `signal`, `longnote`, `glitch`, `screenoff` | The SOS signal, its held note, the TV glitch and switching off | B |
| `streak`, `whump`, `hiss` | The pod crossing the sky, landing and venting | Since SD-187: a recorded rush overhead, a deep ground thump with a metal knock, and real steam (pyranostudios, Kenney, NenadSimic, qubodup, Thimras, bart). A after the approach and impact edits |
| `podbreath`, `podsing`, `unfold` | The pod breathing, singing and opening | B |
| `fence`, `creak` | The fence panel lift | Since SD-187: wood knocking and a slow wooden creak (Wuzzy, Aidan_Walker, TinyWorlds). B under the score |
| `suit_paul`, `suit_maria`, `suit_luke`, `suit_luna`, `suit_lyla` | Each suit's reveal, in that person's instrument | B |
| `visor`, `ding`, `shield`, `thwip`, `limbs`, `tower`, `slide`, `pop` | Visor, reveal ding, Maria's shield, Luke's web, silver limbs, Luna's goo tower, slide, pop | B |
| `thruston`, `thrust` | Boot flames lighting, and their loop | Since SD-187: recorded thruster fire (Kenney, EZduzziteh). A |
| `lampclick`, `tick`, `soft`, `mapopen` | Lamp switch, interface tick, soft confirm, the map opening | B |
| `block0` to `block3`, `tile0` to `tile3`, `grass0` to `grass3` | Blocks and footsteps on tile and grass | Since SD-187: recorded wooden dice, stone and wood steps, and Yo Frankie! grass steps (CC BY 3.0, credited). A blocks, B grass. Tile reviewed in isolation only |
| `splash0` to `splash2`, `goo0` to `goo2`, `note0` to `note6` | Splashes, goo, the seven melody notes | C for splash and goo; the notes are the score |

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

### The Hum: revised landing (PROPOSED, SD-189)

Paul, December 29: on landing "It needs to shake and make a loud boom noise". None of these is made yet; they wait for Paul's read of the [revised Day 1](../story/scripts/A1-00R_THE_HUM_DAY_1_REVISED.md). Same rules as the rest of the pack: CC0 or credited recordings, trimmed outside the repo, no raw WAV committed.

| Cue (proposed name) | When | Design | Made | Grade |
| --- | --- | --- | --- | --- |
| `call` (SD-202; replaces `signal`) | The SOS, from every speaker in the house, then alone in the yard | The hum inside static, and in it one voice calling, in distress and running out, with no words in any language. Each speaker has its own place and size (TV, phone, toy piano, the computer upstairs). It stops mid-word. The yard version is one small voice, weaker each time | Not made | — |
| `powerout` (SD-202) | The lights go | The fridge's hum and the room tone stop dead, and only the kitchen clock is left | Not made | — |
| `podloose` (SD-202) | The thing gets loose in the yard | A screaming jet that swoops and doubles back like a let-go balloon, a thump on Maria's shield, a long goo skid as it spins down | Not made | — |
| `boom` (replaces `whump` in scene 1) | The pod hits the yard | Layered, about 2.5 s: 0.9 s of rushing air growing overhead (today's `streak`), a 60 ms gap, then the hit: a sub thump at 35 to 60 Hz, a dirt-and-sod crack with energy at 1 to 3 kHz so it still reads on the Lenovo's small speakers, a short low rumble tail, then dirt pattering down. Peak at −1 dBTP, about 10 dB louder than anything before it in the chapter; the music is already cut at the signal | Not made | — |
| `houseshake` | Under the boom, 1.5 s | The window buzzing in its frame, a hanging lamp chain, glasses ticking in a cabinet, a creak in the roof, starting 40 ms after the hit and settling | Not made | — |
| `toyfall`, `framedrop` | Toys rattle off a shelf and a picture frame drops | A few small wooden and plastic toys and a light frame on a hard floor, one take each, timed to the animation | Not made | — |
| `lightsdip` | The lights dip and come back | A soft electrical tick and a falling then rising buzz from the lamp | Not made | — |
| `alarm_far`, `dogs_far` | After the boom, through the walls | A car alarm three houses away, low-passed through the wall, stopping after about 8 s; one dog barking, then another farther off | Not made | — |
| `sprinkler_burst`, `valve` | Dad in the yard | A burst sprinkler line hissing as a little fountain, and a metal valve turning, the fountain sinking to a dribble | Not made | — |
| Neighbor on the phone | Beat 5 | One stock voice from the voice workshop, muffled behind a fence two houses down | Not made | — |
| `core_voice` | The Core's first words ("Help." "Pieces." "Stay here." "Stay together." "Pieces return. Calling stops.") | Stage 1 of [his voice](../decisions/2026-12-28-the-dragon-family-size-and-freedom.md#his-voice-cold-then-warm-sd-179): flat, careful, word by word, the Core's hum under it; each word sounding pieced from the family's own | Not made | — |
| `scout_hum`, `scout_ping` | The gold scout over the yard | A small dull engine with a ringing metallic edge, its pitch steady, and a soft listening ping as its dish turns | Not made | — |
| `goldset` | The sprinkler's water and Luna's bucket turn gold | A short glassy crackle, like ice forming fast, ending in silence (the water sound stops dead) | Not made | — |
| `goo_hush` | Luna's goo on the Core | The Core's hum filtered down to almost nothing in about 0.4 s, with a wet splat at the start | Not made | — |
| `van_pass`, `detector` | The white van rolls past the front window | A slow van engine passing left to right outside the glass, and a faint electronic beep inside it that speeds up, then fades round the corner | Not made | — |

**The shake (camera and controller, PROPOSED):**

- **Camera:** starts on the hit, not before. A strong jolt that fades over 1.4 s: up to 3 cm of movement and 1.5° of tilt at its peak, shaking at about 10 to 14 times a second, then two small aftershocks at 0.6 s and 1.1 s. Nothing in the room moves before the sound.
- **The room moves too:** the lamp swings, the toys fall and the frame drops, timed to `houseshake`, so it reads as the house shaking and not only the camera.
- **Comfort:** a Reduce motion setting cuts the shake to a quarter; the sound stays the same. Following [VR readiness](../engineering/VR_READINESS.md) (R2 and its shake row), the shake goes on the camera rig's presentation layer, never on gameplay's camera pose, so a later VR mode can swap it for haptics and a flash.
- **Rumble:** on the controller rumble that already exists (Full, Half or Off): the heavy motor at 0.9 for 0.4 s, falling to nothing by 1.2 s.
- **Check when built:** the boom reads as loud on the Lenovo's own speakers and on headphones; the first line after it ("Something's in the backyard!") is heard clearly; nothing in the frame moves before the sound.

## First Contact (the opening)

Code: [ContactSound](../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/ContactSound.cs). Eleven cues, opt-in. Since SD-187 seven are recordings in `Runtime/Resources/ContactSound/`, made by [prepare_contact.py](../../tools/sound-workshop/prepare_contact.py) ([credits](../../assets/source/audio/open-contact/README.md)); the rest are made in code at start. `-contactOldSound` keeps them all code-made, to compare.

| Cue | When | Grade |
| --- | --- | --- |
| Room, Yard | Ambience loops inside and outside | Recorded since SD-187: a quiet house hum; birds and breeze (Kresiek The Furry). A |
| Signal | The SOS signal | B |
| Impact | The pod lands | Recorded since SD-187: a deep thump and a metal knock. A |
| Near | Approaching the pod | Recorded since SD-187: a swelling hum (Joth, qubodup). B |
| Open | The pod opens | B |
| Scan | Lyla's scan | B |
| Floor, Grass | Footsteps by surface | Recorded since SD-187: tile and grass steps. A tile, B grass after gain trim |
| Block | Blocks, by shape | Recorded since SD-187: a wooden block, pitched per shape by the game. A |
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

- **December 29 (SD-187):** list made. Dogfight combat set: 22 recorded designs from CC0 sources; the laser volley and repair-done play them; the rest are hooks for the new fight.
- **December 29 (SD-187), later:** Luke's Playground and Arena: all 18 beeps replaced by designs from CC0 recordings, three takes for jump and landing. Town Drive guide: 13 narrator lines made and checked; the arrival line is now "We made it home. Here we are." Prompt 27 now covers all three.
- **SALVO (SD-187)** — [Windows results](../reports/2026-12-29-combat-sound/README.md#lenovo) cover the two revised Dogfight recipes, repair and pause handling, Playground and Arena comparison, and the fix for the interrupted driving instruction.
- **December 29 (SD-187), evening:** Dogfight cockpit warnings, lock tones and the four enemy arrivals recorded (10 cues; the code chimes stay as fallbacks). Town Drive footsteps, doors, belt, engine start and road loops recorded (9 sounds). Listening: [prompt 28](astra/28-new-sounds-on-the-lenovo.md).
- **December 29 (SD-187), night:** the Town Drive's breeze and air from the credited Flixberry wind. First Contact's room, yard, pod landing and approach, steps and block recorded (7 files, `-contactOldSound` to compare). The Hum's 22 weakest effects swapped in its pack at the same length and loudness. All in [prompt 28](astra/28-new-sounds-on-the-lenovo.md).
- **KLAXON (SD-187)** — [KLAXON](../reports/2026-12-29-combat-sound/README.md#lenovo-prompt-28) compared the ten cockpit and enemy cues, all eleven Town Drive recordings, the seven First Contact effects and The Hum’s 22 changes. Smoothed the tyre and wind loops, brought the pod pass forward, and trimmed the simultaneous impact and recorded grass step levels.
- **December 29 (SD-189):** proposed cues and the camera and controller shake for The Hum's revised landing: the boom, the house shaking, the neighbor's call, the Core's first words, the gold scout, the van. None made; they wait for Paul's read of the [revised Day 1](../story/scripts/A1-00R_THE_HUM_DAY_1_REVISED.md).
