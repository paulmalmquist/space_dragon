# First Contact 01 · December 24, 2026

[Sound workstream](../../../tools/sound-design/README.md) · [SD-153](../../../ideas/INBOX.md#sound-design-workstream)

**IMPLEMENTED** · Offline comparison using the [current C# generator](https://github.com/paulmalmquist/space_dragon/blob/421db2a7a034697c8affc3ae0d56095e08ab8412/unity/SpaceDragon/Assets/SpaceDragon/Runtime/ContactSound.cs) and eleven new synthesized cues. No Unity assets or runtime changes. The 0.83-second signal and 1.65-second impact follow the current reveal. Travel and later actions use an edited sequence. This is a sound study.

**VERIFIED** · All nine offline tests passed on Linux, Python 3.12.16, NumPy 2.3.5, SciPy 1.17.0, .NET SDK 8.0.408 and FFmpeg 7.1.6. The first assembly put the signal too far above the landing in the midrange. Lowering the receiver and adding a short metallic resonance brought them within 4 dB in the filtered test.

| Export | Result |
| --- | --- |
| Before and after | Two 22.5-second edits and a one-second gap. Each measured −21.44 LUFS integrated. Peak levels were −2.20 and −2.63 dBTP. |
| Mono | New mix measured −21.44 LUFS after folding down and returning to dual mono. |
| Cue contract | 11 mono 22,050 Hz WAVs. All lengths matched. Room and Yard loop. Other clips begin and end at zero. |
| Editing | Four aligned 48 kHz stereo stems reconstruct the new mix within two PCM counts. Editable MIDI marks the principal pitches. |

Comparison WAV SHA-256 · `54cbb2a91541dc50e292a940e1bc8118d88479180fdfc4e0734ebebe5f1c62ae`

**REVIEWED** · No human listening review recorded.

**NOT TESTED** · In-game mix, live movement and overlap, play on an actual phone, speaker and headphone listening, Ableton import, performance, UI and save paths. The existing player is unchanged. No paid APIs, Railway jobs or third-party sounds.

**Next** · Prototype the transition from the driveway to a closed van cabin on this branch. Wait for the existing play gate before any runtime audition.
