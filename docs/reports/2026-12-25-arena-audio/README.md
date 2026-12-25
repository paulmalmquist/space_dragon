# Arena 03 · Assist, landing and a parry sketch

December 25, 2026 · [SD-153 queue and reproduction](../../../tools/sound-design/README.md) · [Generator](../../../tools/sound-design/arena.py) · [Checks](../../../tools/sound-design/test_arena.py)

**IMPLEMENTED** · Six seconds of original sound against a moving motor, air, tether and wind-up. After a 0.65-second gap the same scene repeats in dual mono. Both edits use constant gain. No recordings, imported sounds or Unity changes. The comparison stays outside version control.

## What to listen for

| Time on each side | Sound | Game connection |
| --- | --- | --- |
| 0.72 s | Two bells 172 ms apart, rising from 660 to 1320 Hz | Dad stuns a robot when asked outside his ring. The beam and dizzy stars remain visible. Only a successful `ArenaEvent.Stun` earns these notes. The in-ring toss has separate cues. |
| 2.95 s | One padded contact with a higher resonance | The edit places `HeroEvent.Land` after a swing. The sound belongs at ground contact. Attach already plays the snare sound and release is a separate movement event. |
| 4.83 s | Three metallic taps 88 ms apart | Optional [CB-002 experiment](../../combat/CB-002-parry.md). The current Arena has no parry event. This rhythm exists only in the audition. |

The [Arena event list](../../../unity/SpaceDragon/Assets/SpaceDragon/Traversal/Core/ArenaTypes.cs), [stun logic](../../../unity/SpaceDragon/Assets/SpaceDragon/Traversal/Core/ArenaSimulation.cs), [movement](../../../unity/SpaceDragon/Assets/SpaceDragon/Traversal/Core/HeroSimulation.cs) and [presentation](../../../unity/SpaceDragon/Assets/SpaceDragon/Playground/Runtime/ArenaGame.cs) matched on [integration](https://github.com/paulmalmquist/space_dragon/tree/d51f8770eba5b2c101d60ae87ea249e021400772) and [sound](https://github.com/paulmalmquist/space_dragon/tree/cf8e87968decd341f1ca1a3a77f7032b8af082eb). The generator checks those sources before rendering. The times are editorial choices. No new action, timing requirement, reward or penalty is attached.

## Evidence

**VERIFIED** · Four offline tests passed using Python 3.12, NumPy 2.3.5, SciPy 1.17.0 and FFmpeg 7.1.6. Two runs produced identical WAV and JSON. FFprobe read 12.65 seconds of stereo 48 kHz signed 16-bit PCM.

| Mix | LUFS | True peak dBTP | Detected attacks, in order |
| --- | ---: | ---: | --- |
| Stereo | −22.66 | −2.35 | 2, 1, 3 |
| Dual mono | −22.67 | −2.20 | 2, 1, 3 |

The test measures 5 ms energy peaks in each final mix, checks timing within 12 ms and checks the mono fold against the stereo average after gain. Over 450 ms per cue, the mono assist, landing and sketch measured 10.52, 11.77 and 6.94 dB above the action bed respectively. These measurements show that the attacks survived the fold. Recognition by ear remains untested.

Comparison WAV SHA-256 · `c222e0515dec285387983976ecafa732193c64c14331db98f647311bad4d9b46`

**REVIEWED** · No human listening review recorded.

**NOT TESTED** · Player audio, physical speakers, headphones, pause or overlapping effects. Any later player trial must preserve the beam, stars, tether and landing motion with sound muted. Check that an unavailable assist stays quiet, no spark is removed by the stun, and soft recovery works regardless of sound or precise timing.

**Next** · At the Dogfight milestone, check Oscar’s protected cues against cruise and boost locally. Keep licensed recordings out of exports and wait for the existing gate before changing the player.
