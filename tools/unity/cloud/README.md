# First Contact cloud checks

[Cloud workflow](../../../.github/workflows/first-contact-cloud.yml) · [Current plan](../../../docs/plans/astra/9-unity-in-the-cloud.md) · [Capture and review](../../clip/README.md)

## Before a build

From the repository root, run the player assembly check. The second command also breaks the three previously missing dependencies in disposable copies and checks desktop code isolation. It needs the .NET SDK and the repository's usual reference assemblies. Neither command starts Unity.

```sh
dotnet run --project tools/unity/web-player-check
python3 tools/unity/web-player-check/regressions.py
python3 -B -m unittest discover -s tools/unity/cloud
```

## Inspect and run

Use the existing GitHub Actions connection. The workflow reads the project-scoped credentials only during the Unity API step. No local credentials, Editor, target reconfiguration, schedule or deployment are needed.

```sh
gh workflow run first-contact-cloud.yml --ref build/together -f operation=inspect
gh workflow run first-contact-cloud.yml --ref build/together -f operation=logs
gh run list --workflow first-contact-cloud.yml --limit 5
```

Inspect shows the two targets and the current month's project minutes. Logs reads builds 1–3, reducing repeated C# errors to unique locations, codes and identifiers. Add `-f build_number=4` for a single log. Category matches outside the C# diagnostics are clues only. Use the actual result to decide if a build passed.

After merging the fix, request one WebGL export explicitly. The workflow checks the 19 prepared assets, the WebGL assembly boundaries and the automation tests. It submits the GitHub run's exact commit on `build/together`. A normal push does not start a build.

```sh
gh workflow run first-contact-cloud.yml --ref build/together -f operation=build
```

Both targets are Windows-hosted. The project's starting balance was [0 of 200 Windows minutes](../../../docs/reports/2026-12-26-cloud-targets/README.md). The service account can read the project's combined build history, including deleted builds. It cannot verify other projects' usage. Count each duration rounded up and stop at 150 minutes for the month. The client waits for a running job, reserves three minutes for cancellation, and caps the next job at the lesser of 35 minutes and the remaining budget after that reserve. It never replays an ambiguous submission. If interrupted, inspect the queue before any further request.

## Replay the same export

For a successful build that failed to download or play, use the Unity build number and full verified source SHA. This downloads the existing player without using more build minutes.

```sh
gh workflow run first-contact-cloud.yml --ref build/together -f operation=fetch \
  -f build_number="$NUMBER" -f revision="$COMMIT"
gh run list --workflow first-contact-cloud.yml --limit 5
gh run watch "$RUN_ID" --exit-status
gh run download "$RUN_ID" --name "unity-webgl-$RUN_ID" --dir "artifacts/unity/$RUN_ID"
```

A successful run checks the stamped player, starts a loopback server, opens Chromium with SwiftShader and verifies the actual Unity WebGL snapshot through the scan, map, pause and reload. It saves five canvas stills, one silent recording and a report. The runnable ZIP stays out of the public artifacts. Check the pixels and gameplay before [putting the media on lenovo/results](../../clip/README.md). A browser pass cannot establish the native frame budget.
