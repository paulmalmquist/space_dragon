# Dogfight · SD-095 on the Lenovo

Use a fresh PowerShell at the integration root after preflight, with Chrome installed. Run one Editor or build at a time. Keep the integration checkout on its branch. Reuse the current run's successful Windows and Web builds from `run-windows.ps1` or run the four actions below.

```powershell
$root = (Get-Location).Path
$out = "$root\artifacts\phase-0-review\TestResults\Dogfight"
$ref = "${root}-v002"
foreach ($key in 'MECHANICAL','SKINNING','URL','WEBGL2','BASELINE','PERF_ONLY','FEEL_OFF','V002_REPORT') {
    [Environment]::SetEnvironmentVariable("SPACE_DRAGON_DOGFIGHT_$key", $null)
}
$env:SPACE_DRAGON_COMBAT_CASE_FILTER = $null
$env:SPACE_DRAGON_DOGFIGHT_ASSET = 'oscar-v001'
$env:SPACE_DRAGON_DOGFIGHT_TEXTURES = 'bc7'
foreach ($action in 'setup','test','windows','web') {
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/unity/run-dogfight.ps1 -Action $action
    if ($LASTEXITCODE) { throw "Candidate $action failed" }
}
```

Save the fresh EditMode XML from `artifacts/unity`, `unity/SpaceDragon/Builds/dogfight-combat-tuning.json` (all four switches enabled) and both build receipts. Run `& .\unity\SpaceDragon\Builds\DogfightWindows\SpaceDragonDogfight.exe` for native review. Check lasers, charged breath, evasions, shield feedback, hits, repairs, spelling, enemy roles and reduced motion. Close the player before the next build. Record video and sustained combat timing separately, with p95 below 33 ms as the target.

## Separate v002 reference

If the reference build is blocked, return to the integration root with `Set-Location $root` and continue candidate checks. If complete same-backend v002 reports are already available, use their paths below. Otherwise use a fresh sibling worktree for the reference. In a second PowerShell at its root, serve with `npm.cmd run unity:dogfight` after the Web build. Stop that server before serving the candidate.

```powershell
git worktree add --detach $ref a30a162629b43eaac282d24ce5b8704926a2db7a
if ($LASTEXITCODE) { throw 'Check the reference worktree path' }
Push-Location $ref
git lfs pull
if ($LASTEXITCODE) { throw 'Check v002 LFS assets' }
npm.cmd ci
if ($LASTEXITCODE) { throw 'Check v002 dependencies' }
foreach ($action in 'setup','build') {
    npm.cmd run "unity:dogfight:$action"
    if ($LASTEXITCODE) { throw "Reference $action failed" }
}
# Start the reference server in the other terminal now.
foreach ($api in 'WebGPU','WebGL2') {
    $env:SPACE_DRAGON_DOGFIGHT_WEBGL2 = [int]($api -eq 'WebGL2')
    node tools/unity/verify-combat-upgrades.mjs "$out\v002-$api"
}
Pop-Location
```

## Automated comparison with the frozen player

With the candidate built, use `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/phase0/verify-flight.ps1` from the integration root. It serves the candidate locally and writes a new `TestResults/Dogfight/<run>/summary.json`. Under `artifacts/phase-0-review/TestResults/legacy`, each backend (`webgpu` and `webgl2`) needs the complete passing `combat-upgrades-<backend>-v002.json`, a matching `reference-<backend>.json` and four `reference-<backend>-v002-<event>.png` canvases for framing, contact, disable and HUD.

To collect the reference probe, set `SPACE_DRAGON_DOGFIGHT_V002_URL` to the local frozen player's URL and `SPACE_DRAGON_DOGFIGHT_WEBGL2` to 0 or 1 for the corresponding backend. Run `node tools/unity/review-dogfight.mjs artifacts/phase-0-review/TestResults/legacy reference` at the integration root for each backend. The probe checks the published receipt hash. A fresh rebuild may differ and cannot substitute for that matched reference. Keep any unmatched comparison open.

## Manual candidate Web runs

Start `npm.cmd run unity:dogfight` at the **integration root** in the second terminal. Run these checks in the first. Keep failures and continue independent suites.

```powershell
foreach ($api in 'WebGPU','WebGL2') {
    $env:SPACE_DRAGON_DOGFIGHT_WEBGL2 = [int]($api -eq 'WebGL2')
    node tools/unity/verify-combat-upgrades.mjs "$out\upgrades-$api"
    $env:SPACE_DRAGON_DOGFIGHT_BASELINE = '1'
    node tools/unity/verify-dogfight.mjs "$out\legacy-$api"
    $env:SPACE_DRAGON_DOGFIGHT_BASELINE = $null
    $env:SPACE_DRAGON_DOGFIGHT_FEEL_OFF = '1'
    $path = "$out\v002-$api\report.json"
    if (Test-Path -LiteralPath $path) { $env:SPACE_DRAGON_DOGFIGHT_V002_REPORT = $path }
    node tools/unity/verify-combat-upgrades.mjs "$out"
    $env:SPACE_DRAGON_DOGFIGHT_FEEL_OFF = $null
    $env:SPACE_DRAGON_DOGFIGHT_V002_REPORT = $null
}
$env:SPACE_DRAGON_DOGFIGHT_WEBGL2 = $null
```

1. **Criterion 1** requires a successful import, setup, EditMode run and player build. Check each fresh `report.json` for PASS, the actual renderer (`WebGPU` or `OpenGLES3`), 21 upgrade cases and 11 legacy cases per backend. Record actual counts and errors. A fallback renderer leaves WebGPU open.
2. **Criterion 2** uses `feel-off-webgpu` and `feel-off-webgl2`. Check all 20 cases per backend, nine original upgrades on, four effects off and restored afterward. The legacy `upgrades:off` run disables all 13. Without a v002 report, comparison stays **NOT TESTED**. The comparator checks fixtures and 14 counters at four events. Compare matching canvas captures, inputs and framing separately. Browser input timing varies, so matching counters alone cannot establish visual parity. Leave the gate open for missing evidence and record human review separately.
