# Oscar's voice in VERANDA

**December 30, 2026 · SD-197 · ECHO · IMPLEMENTED · Adult development test.** Live Convai and real microphone verification remain open. No plan or credits were purchased. No release approval.

## Try it

Open `Oscar - Convai.cmd` from the separate **Space Dragon VERANDA - Oscar** folder. See the [account steps](../../story/oscar/README.md) and [controls](../../plans/OSCAR_ACTIONS.md). A key stays in the panel process, which authenticates a temporary local relay for one player. The game receives a loopback token only. The normal offline launcher remains available. The default cap is ten provider attempts, including voice checks. A longer flight can use multiple attempts.

The player is an incremental Windows Mono package from VERANDA 773099b3, which includes TRANSMIT 0e75ac7c. Comparing all 526 files under Play identified three replacements — the rebuilt Dogfight DLL and its symbols plus OscarSpeech.exe. The other 523 files matched, including the Town Drive assemblies and the 23-house scenery. The original VERANDA player is unmodified. The Unity 6000.6.7f1 base export still carries the LIFELIKE stamp. No Editor export, cloud build, WebGL, mobile or headset claim.

## Privacy and behavior

The Windows recognizer processes audio locally. The adult panel finds a private English Oscar with long-term memory off and a configured voice. It can request explicit private creation where supported or display the [fictional profile](../../story/oscar/character.json) for manual setup. It never changes another character. Keep the account key out of chat and use a stock voice without family reference material.

[Seventy fixed topics](../../../tools/unity/oscar-convai/questions.json) cover Oscar's history, feelings, flight and follow-ups. Oscar can reply in context via Convai's Interactions API. The game sends a normalized topic with a fictional snapshot. Arbitrary transcripts, recordings and player identifiers stay out of the request. The game also has a separate path for approved flight lines using [trigger messages](https://docs.convai.com/api/reference/realtime-messages/client-messages#trigger-message). A non-bundled voice is needed for those scripted lines. Changed text or incomplete audio triggers local recovery. Conversational replies cannot invoke actions. The relay buffers each response. No production deployment, open-ended microphone upload or always-on listening is included.

The cockpit shows a microphone meter and distinguishes Convai playback from local synthesis. Voice input starts only after a deliberate control or opt-in adult hands-free mode. The player preserves the provider voice's tempo and pitch with subtle cockpit reflections. Windows synthesis remains the fallback. The brief Windows test is separate from any commercial voice or retention review.

## Verification

- Windows registry reported one active capture device and permitted desktop microphone access. No live microphone input was captured.
- Synthetic English recognizer checks matched 102/106 utterances exactly. All 77 questions starting with Oscar matched. Four unprefixed phrases differed, including a rejected “Take us there”. All seven negations were retained. This is a fixture result, not an accuracy claim for other voices.
- 24 offline Python broker and panel tests passed. The cross-process C# and Python test exercised all 70 topic mappings, duplicate suppression, signed audio, spoiler rejection, an exact spoken location and recovery. The upstream was a fixture. These tests used neither an account nor provider credits.
- Windows assembly compile passed with the existing unused lastRoll field warning. No live cloud response, actual cost or live latency has been measured.

### Player and state checks

The Unity Windows player passed [39/39 assertions](checks.txt) in 33.9 seconds on the live clock. A private observer injected four synthetic utterances via the Windows speech helper. The actual game and [packaged relay](hashes.json) exchanged authenticated requests on loopback. A fixture stood in for the upstream service, synthesizing test replies using Windows speech. No family audio, personal information or account access was used. This does not verify the voice timbre, availability, latency or cost of a live Convai account.

The [event trace](events.csv) records four exact recognitions and five replies, all playable, with zero fallbacks. Two conversational questions preceded one full roll (6.283 radians) and one Market Moon request. The roll and trip started 173 ms and 211 ms after the corresponding synthetic input ended. The pilot completed charge, transit, orbital arrival and handback. The cockpit stayed active. The roll completion, course acknowledgement and arrival each produced an exact voice event. The distribution has no observer. Its gameplay and speech binaries match the tested ones. The unchanged eight-file VERANDA manifest was verified separately.

All 721 .NET Dogfight state tests passed. The reference build reported zero warnings and zero errors. Foundation checks passed. The posted checks are separate from Unity EditMode and a physical controller.

Run from the repository root on a Windows test host with an English speech recognizer.

```powershell
python -B tools/check_foundation.py
python -B -m unittest discover -s tools/unity/oscar-convai -p 'test_*.py'
python -B tools/unity/oscar-convai/check_transport.py
dotnet build tools/unity/dogfight-compile/DogfightCompile.csproj
dotnet test tools/unity/dogfight-statetest/DogfightStateTests.csproj
./tools/unity/oscar-voice/build.ps1
python -B tools/unity/oscar-voice/test-speech.py
```

## Next check

Use **Check account**, **Test voice**, then **Launch cockpit**. Verify “Oscar, do you like flying?”, “Tell me more”, a barrel roll, and a flight to Market Moon. Check the voice counters with F6 and cancel a return. Verify that the voice stays consistent between conversation and flight. If speech falls back, check voice selection and account usage before repeating a request. Close the game and use Start Oscar.cmd to return to local mode.
