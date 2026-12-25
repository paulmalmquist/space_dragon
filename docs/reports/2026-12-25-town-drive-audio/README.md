# Town Drive 02 · Home to the van

December 25, 2026 · [SD-153 queue and reproduction](../../../tools/sound-design/README.md) · [Generator](../../../tools/sound-design/departure.py) · [Checks](../../../tools/sound-design/test_departure.py)

**IMPLEMENTED** · A 16.75-second offline comparison of open air and a closing cabin. Each eight-second edit has the same action, passing car, breeze and diagnostic tones. The first keeps the exterior open. The second begins at 8.75 seconds and attenuates the exterior as the driver door closes. Gain is constant per edit. All sound is original synthesis. No new game events, runtime changes, recorded voices or third-party samples.

## Bindings

The four source files below matched on [integration at d51f877](https://github.com/paulmalmquist/space_dragon/tree/d51f8770eba5b2c101d60ae87ea249e021400772/unity/SpaceDragon/Assets/SpaceDragon/TownDrive) and [sound at 3a4e9f9](https://github.com/paulmalmquist/space_dragon/tree/3a4e9f9d38467cb01e78fc2bc98dacc7a82dde03/unity/SpaceDragon/Assets/SpaceDragon/TownDrive). The generator checks the four file digests before rendering. Times below are relative to each edit.

| Source | Runtime behavior | Audition |
| --- | --- | --- |
| [DriveDeparture](../../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Core/DriveDeparture.cs) | Walking, boarding, driveway, street. Boarding lasts 2.6 s. The door shuts from 1.78 to 2.34 s into boarding. | Boarding begins at 3.20 s. Door starts closing at 4.98 s and seals at 5.54 s. |
| [Departure camera](../../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/TownDriveExperience.Departure.cs) | Cabin view begins at 0.82 s. The camera settles into the driver position between 1.11 and 1.86 s. | A proposed fabric sound begins at 4.38 s during that movement. |
| [Departure sound](../../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/TownDriveDepartureSound.cs) | Steps trigger after 0.68 m of travel. The first boarding tick triggers the driver latch. Belt, closure and ignition thresholds are 1.70, 2.29 and 2.45 s. | Six editorial path steps, latch at 3.20 s, belt at 4.90 s, thud at 5.49 s and starter at 5.65 s. |
| [Road sound](../../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/TownDriveRoadSound.cs) | Native passing filter sweeps from 7400 to 1100 Hz. Passing gain drops to 37%. Enclosure smooths at 8 per second. | A smoothed crossfade between endpoint filters applied to the synthetic exterior. Unity DSP and traffic spatialization remain unmeasured. |

[Navigator](../../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/TownDriveNavigator.cs) uses visual prompts. The two notes at 6.64 and 6.845 s test room for a possible cue in the mix. They carry no instruction.

## Evidence

**VERIFIED** · Four offline tests passed using Python 3.12, NumPy 2.3.5, SciPy 1.17.0 and FFmpeg 7.1.6. FFprobe read stereo 48 kHz signed 16-bit PCM, duration 16.75 s. The tests cover source drift, event placement, repeatable synthesis, silent edges, cabin timing, mono translation and matched levels.

| Edit | LUFS | True peak dBTP | Mono LUFS | Probe over background |
| --- | ---: | ---: | ---: | ---: |
| Open | −21.23 | −3.02 | −21.73 | +7.31 dB |
| Closing | −21.24 | −2.20 | −21.73 | +19.19 dB |

The signal margin increased by 11.88 dB. This measures the ratio of probe to background RMS in the 700–1550 Hz mono band over 490 ms from the first note. It does not establish audibility for a player.

Repeat render produced byte-identical WAV and JSON. WAV SHA-256 · `0222ea2b41e04b250d0eb60b55b44a2aba96d7d16291831f1a866f87deb2575a`

**REVIEWED** · No human listening review recorded.

**NOT TESTED** · Eyes-closed scene recognition, physical speakers, headphones, Unity audio, controller timing, pause, skip and scene transitions. Keep the WAV and JSON outside version control. In a later player test, confirm visual navigation remains available with muted sound and that Quick Drive cancels the walk cleanly.

**Next** · Arena with Dad. Compare assist, landing and parry rhythms in stereo and mono against one action bed.
