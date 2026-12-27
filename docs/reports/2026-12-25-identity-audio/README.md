# Ripple · One phrase, three instrumental voices

December 25, 2026 · [SD-153 reproduction](../../../tools/sound-design/README.md) · [Source](../../../tools/sound-design/identity.py) · [Tests](../../../tools/sound-design/test_identity.py)

**IMPLEMENTED** · A provisional [MUS-01 character study](../../audio/MUSIC_PLAN.md#5-family-musical-identities). The [direction to transform an instrument into a synth](../../decisions/2026-10-30-powers-to-synth.md) is confirmed. The seven-note phrase, Luna association and patches are proposals. All sound comes from original synthesis. No voice recordings, licensed samples, gameplay changes or unlocks.

In the first two bars a wooden mallet jumps from D to A, pauses and answers an octave higher. The next two bars blend that sound with a gently sliding FM pluck. The final two leave the synth and the same small mallet attack. Every pass follows one editable MIDI performance in 4/4 at 96 BPM.

| Start | Voice | Integrated LUFS | True peak dBTP | Dual mono LUFS |
| --- | --- | ---: | ---: | ---: |
| 0 s | Wood | −18.99 | −8.20 | −19.01 |
| 5 s | Blend | −19.00 | −8.11 | −19.00 |
| 10 s | Synth | −18.98 | −11.69 | −19.01 |

**VERIFIED** · Five offline tests passed with Python 3.12, NumPy 2.3.5, SciPy 1.17.0 and FFmpeg 7.1.6. The checks cover MIDI ticks and note lengths, stereo and mono levels, PCM limits, exact blend alignment and pitch. All 21 settled spectral peaks fell within 1.5 Hz of their MIDI targets. Two renders produced identical WAV, MIDI and JSON. FFprobe reported 15 seconds of 48 kHz stereo 24-bit PCM. Output stays outside Git.

| Local output | SHA-256 |
| --- | --- |
| Ripple-Three-Voices.wav | `073febbb524621948da75c53101a1f0bfa6b2b56bb275a2d877c2b03d2ef211a` |
| Ripple.mid | `55c0d661296bca15d9c0881a40e7ab27114e7909f7f8af5ee9e5c2b6655b36d8` |

**REVIEWED** · No human listening review recorded.

**NOT TESTED** · Recognizability by ear, speakers, Ableton import, Unity playback or saved power changes. The comparison supplies only the character phrase from MUS-01. The three SOS candidates, story comparison and listening evidence remain open.

**Next** · Keep pass 04 on hold until the Dogfight milestone. Keep licensed layers local and preserve the existing game mix.
