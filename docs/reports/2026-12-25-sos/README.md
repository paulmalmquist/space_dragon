# Three calls · SOS listening map

December 25, 2026 · [MUS-01](../../audio/MUSIC_PLAN.md#6-deliverable-order-and-completion-gates) · [Commands](../../../tools/sound-design/README.md#reproduce-the-comparisons) · [Generator](../../../tools/sound-design/sos.py) · [Tests](../../../tools/sound-design/test_sos.py)

**IMPLEMENTED** · Three original two-bar proposals on one synthesized mallet at 96 BPM. Skip keeps the provisional G–E–A opening in [First Contact](../../../src/game/first-contact-score.ts). Lantern uses a minor third and raised sixth. Kite leaves more space around a raised fourth. All three leave the call unfinished. The answer appears only later in the listening edit. These sketches use no recorded voices or samples and grant no game progress.

| Option | SOS-Calls.wav | SOS-Story.wav | Mode | Solo LUFS | Story LUFS |
| --- | --- | --- | --- | ---: | ---: |
| A · Skip | 0 s | 0 s | C major | −19.02 | −19.00 |
| B · Lantern | 5 s | 20 s | C Dorian | −19.00 | −18.93 |
| C · Kite | 10 s | 40 s | C Lydian | −19.00 | −19.00 |

Each 20-second passage gives the same call four settings. First it sounds alone. At +5 seconds the bass and hand drums enter. At +10 seconds the drums give way to a softer exchange with longer rests. At +15 seconds the answer starts and lands on C. The [three-stage character phrase](../2026-12-25-identity-audio/README.md) remains a separate comparison.

## Edit and reproduce

Each option has its own five-second WAV and two-bar MIDI. The short WAV joins the three isolated clips in order. Import SOS-Story.mid or the four 60-second role stems from the same start at 96 BPM in 4/4. Leave all stem gains at unity to reconstruct the story WAV. The local manifest lists the notes, gains, timing and file hashes.

**VERIFIED** · Six tests passed with Python 3.12, NumPy 2.3.5, SciPy 1.17.0 and FFmpeg 7.1.6. Two renders were byte-identical. All 18 solo pitches measured within 1 Hz of the MIDI targets. All four MIDI files matched their note events and end ticks. The stereo 48 kHz 24-bit stems summed to the master within two PCM counts. Mono fold changed integrated loudness by at most 0.02 LU. Highest measured true peak was −5.70 dBTP.

| Output | SHA-256 |
| --- | --- |
| SOS-Calls.wav | `641fe8b11bbc5b9ef4125eb51b8f3aeb78732981e9bb75d61245402821799509` |
| SOS-Story.wav | `83b153979615746600e435d43c27a9cc6995eba3987851f56f8568068221a20c` |

**REVIEWED** · No listening review or selection recorded.

**NOT TESTED** · Recognition by ear, emotional response, physical speakers, Ableton import or Unity playback. The player and story are unchanged.

**Next** · Keep the candidates provisional until listening evidence distinguishes the call and timbre choices. No runtime score, new unlock or protected Dogfight audio work is included.
