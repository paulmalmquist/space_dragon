# Oscar's character and adult voice test

[character.json](character.json) is the fictional profile for private provisioning. It includes a voice direction, behavior, limitations and Oscar's own account of the rescue call. Source material comes from [Act I](../ACT_I_BUILD_THE_DRAGON.md) and the [campaign](../CAMPAIGN_STRUCTURE.md). [local-worlds.json](local-worlds.json) documents local progression and spoilers. Keep that second file out of the provider upload. [Cockpit actions](../../plans/OSCAR_ACTIONS.md) work independently of the cloud connection.

## Recreate the character

Use Python 3.10+ from the repository root. This check needs no credentials and makes no network request.

```powershell
python -B tools/unity/oscar-convai/create.py --dry-run
python -B -m unittest discover -s tools/unity/oscar-convai -p 'test_*.py' -v
```

For an offline transport check run `python -B tools/unity/oscar-convai/check_transport.py` with .NET 8 and port 47657 free. The test binds the real broker on loopback before starting a compiled copy of the C# provider. The provider uses a field serializer in place of Unity's JsonUtility. A fixture supplies the upstream response. This checks the request and reply formats, signed audio, duplicate delivery, spoiler fallback and recovery without sending anything to Convai.

Reuse an existing private Oscar if available. The Convai character API currently requires Professional or higher for creation. The helper explicitly requests private listing, combines the fictional profile in one backstory, sends speaking direction separately and never uploads audio. An optional `CONVAI_VOICE_TYPE` can select an approved en-US catalog voice. If omitted, Convai selects one. Audition its distinctiveness and confirm commercial rights before release. Never provide a family voice or personal media. [Convai character API](https://docs.convai.com/api/reference/character/characters)

For an authorized account with that entitlement and existing usage available, set `CONVAI_API_KEY` in a private provisioning shell only. Leave `CONVAI_CHARACTER_ID` unset for this one-time creation. Keep the resulting file in a user-private location outside version control. If creation fails after submission, check the account before attempting again to avoid duplicates.

```powershell
python -B tools/unity/oscar-convai/create.py --create --id-file "$env:LOCALAPPDATA\Oscar-private.id"
```

## Optional adult relay on Windows

Use a clean, temporary PowerShell session with no provider credentials in its environment. Launch the player first so it inherits only an ephemeral local token and the turn budget. The following example assumes an existing ID file at the location above. Enter the provider key through a protected prompt only after the player has started. Keep microphone transmission to cloud services disabled. Close this test session when changing players or saves.

```powershell
if ($env:CONVAI_API_KEY -or $env:CONVAI_CHARACTER_ID) { throw 'Open a shell without provider credentials.' }
$playerPath = Read-Host 'Absolute path to the Windows player executable'
$env:OSCAR_LOCAL_TOKEN = python -c "import secrets; print(secrets.token_urlsafe(32))"
$env:OSCAR_TURN_LIMIT = '5'
try {
    Start-Process -FilePath $playerPath -ArgumentList '-oscarCockpit','-oscarAdult','-oscarConvai'
    $env:CONVAI_CHARACTER_ID = (Get-Content -Raw -LiteralPath "$env:LOCALAPPDATA\Oscar-private.id").Trim()
    $env:CONVAI_API_KEY = [System.Net.NetworkCredential]::new('', (Read-Host 'Convai key' -AsSecureString)).Password
    python -B tools/unity/oscar-convai/broker.py
} finally {
    Remove-Item Env:CONVAI_API_KEY, Env:CONVAI_CHARACTER_ID, Env:OSCAR_LOCAL_TOKEN, Env:OSCAR_TURN_LIMIT -ErrorAction SilentlyContinue
}
```

Wait for the local relay to report ready. Ask “Oscar, are you scared?” The player sends an approved conversational topic, never an open transcript or the microphone recording. Commands, warnings and travel acknowledgements remain local. The relay only accepts authenticated `Talk` turns at `127.0.0.1:47657/turn`. It reconstructs the current place, course, phase, last completed maneuver and selected numeric or enumerated game facts. Unknown fields and the fallback line stay local. It discards any proposed provider action. The relay retains a short-lived conversation ID in memory. Its filter rejects a response mentioning an undiscovered chart name, including the associated audio. This filter cannot guarantee the absence of every possible spoiler.

The relay uses a complete JSON response from Convai's Interactions API with optional synthesized PCM audio. Audio parts are reassembled before playback. This path has no live speech stream to Convai. A local interruption stops playback and discards the late response. An upstream request already sent may still consume usage. [Convai Interactions API](https://docs.convai.com/api/reference/conversation/interactions)

- Oscar falls back to local speech when the key or relay is missing, the topic or reply is rejected, or a connection fails. The broker uses an eight-second network timeout. The game waits at most nine seconds.
- `OSCAR_TURN_LIMIT` defaults to 24 and accepts 0–100. Zero disables remote turns. The relay permits one new attempt every two seconds, suppresses duplicate charges for retried IDs and never automatically retries an ambiguous timeout.
- Ctrl+C closes the relay and reports attempted turns, completed replies and audio duration. If the operator supplies a positive `OSCAR_USD_PER_TURN` estimate, it also reports attempts times that estimate. Actual billing depends on the provider account.
- No provider secret belongs in a project asset, build, command argument or player environment. This single-developer loopback tool is unsuitable for a shared production host. Production authentication, voice selection, retention and child-use review remain open.

The optional [Unity SDK setup](SDK.md) is a separate developer path.
