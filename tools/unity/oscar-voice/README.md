# Oscar's local voice

The Windows x64 player uses a separate, local .NET Framework speech process. It uses the installed English desktop speech recognizer and voices. Install the English speech component in Windows language settings if it is missing. This path has no Convai requirement or usage fee. It is a prototype voice built from system TTS with pitch, filtering, and two short reflections in the dragon's shell. Commercial voice approval and quality review are still open.

From the repository root, build this helper alongside the Windows game executable after Unity has finished packaging the player.

```powershell
pwsh -NoProfile -File tools/unity/oscar-voice/build.ps1 -PlayerDir 'C:\path\to\WindowsPlayer'
python -B tools/unity/oscar-voice/test-speech.py 'C:\path\to\WindowsPlayer\OscarSpeech.exe'
```

Omitting the directory builds under `artifacts/oscar/voice` for local Editor checks. The distribution includes the generated `OscarSpeech.exe` next to the game EXE. Keep generated binaries out of git. The player falls back to text without the helper. Other targets compile the text-only stub.

## Audio and cancellation

* The game enumerates devices without enabling the microphone. Push to talk starts one utterance. Releasing commits up to ten seconds of PCM for recognition. The optional local hands-free mode waits for the word Oscar at the start of a phrase, closes after silence, and pauses for playback. Use a headset to reduce feedback. Mute, device change, focus loss while recording, and disposal discard active input.
* The helper receives 16 kHz mono PCM16 exclusively over redirected standard input. Recognition combines a cockpit grammar and English dictation where available. Text returns to the conversation controller. The helper itself has no microphone, network client, file store, gameplay callbacks, or API key. No family voice or reference asset is required.
* A new utterance interrupts playback immediately. Serial numbers reject stale replies. The job queue is bounded. A stalled worker times out after twelve seconds. Re-enter the cockpit session to reinitialize an unavailable worker.
* Recognition depends on the installed speech model, accent, and room noise. The integration test exercises synthetic speech through the installed recognizer, silence and malformed buffers, and reply synthesis. Test physical devices separately. No test sends audio to Convai.

## Development capture

`OscarTake.cs` is a separate Windows development observer outside Unity Assets. It is excluded from shipped assemblies and requires the explicit cockpit argument and a fresh proof folder. Its synthetic pilot audio is generated locally and passes through the same recognition request as microphone audio. It watches for the resulting in-game arrival, attempts to interrupt a second trip, and holds the right arrow using an Input System virtual keyboard. The observer never invokes the action router directly.

The event log contains synthetic fixture indices, recognition matches, and the first and last samples above −40 dBFS. This permits measuring latency from the end of the pilot fixture to the first audible PCM of the reply. Audio device buffers and physical microphone performance require separate verification. Captures use a fixed simulation clock and the game's offline mix. Live frame timing uses a separate 60-second run without capture. A quiet comparison run leaves Oscar loaded and measures the incremental cost of active conversation and maneuvers.

### Replaying the development checks

Reserve the exclusive player slot and acquire the shared build mutex. Start from a fresh nine-scene Windows Mono development export with the helper. Use Python, the pinned Unity Roslyn binaries and FFmpeg. The scripts under `proof` write to `artifacts/oscar/film`. Preserve prior evidence and use a fresh directory. Immutable engine assets may be hardlinked. Never edit those files in place.

From the repository root, run the scripts in this order, replacing PLAYER and COPY with the paths to the built executable and the resulting Review executable.

```text
python -B tools/unity/oscar-voice/proof/stage.py PLAYER Review
python -B tools/unity/oscar-voice/proof/checks.py stage
python -B tools/unity/oscar-voice/proof/checks.py trial Flight
python -B tools/unity/oscar-voice/proof/checks.py combat Contacts
python -B tools/unity/oscar-voice/proof/record.py COPY Active timing
python -B tools/unity/oscar-voice/proof/record.py COPY Quiet baseline
python -B tools/unity/oscar-voice/proof/record.py COPY Film film
```

Use a new output label for each retake. Finish all player processes before releasing the slot. The checks exercise the text endpoint with controlled phrases. The film and active timing run use the Windows recognizer.
