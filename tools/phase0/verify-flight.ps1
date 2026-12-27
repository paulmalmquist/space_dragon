# Candidate-only SD-095 checks. Frozen v002 reports and probes live under TestResults/legacy.
[CmdletBinding()]
param([ValidateRange(1024,65535)][int]$Port = 5215)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$results = Join-Path $root 'artifacts/phase-0-review/TestResults'
$legacy = Join-Path $results 'legacy'
$run = Join-Path $results ("Dogfight/" + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff') + "-$PID")
$node = (Get-Command node.exe -CommandType Application).Source
$receipt = Get-Content -Raw -LiteralPath "$root/unity/SpaceDragon/Builds/DogfightWeb/build-receipt.json" | ConvertFrom-Json
if ($receipt.result -ne 'Succeeded' -or $receipt.presentationVersion -ne 'combat-feel-v001' -or !$receipt.developmentBuild) {
    throw 'Build the integrated Dogfight development Web player first.'
}
New-Item -ItemType Directory -Path $run -Force | Out-Null
Write-Host "Dogfight reports: $run"
$checks = @()
$server = $null
$previous = @{}
$names = 'PORT','URL','WEBGL2','BASELINE','PERF_ONLY','FEEL_OFF','V002_REPORT','V002_PROBE','V002_URL','1080','ASSET'
foreach ($name in @($names | ForEach-Object { "SPACE_DRAGON_DOGFIGHT_$_" }) + 'SPACE_DRAGON_COMBAT_CASE_FILTER') {
    $previous[$name] = [Environment]::GetEnvironmentVariable($name)
    [Environment]::SetEnvironmentVariable($name, $null)
}
try {
    $env:SPACE_DRAGON_DOGFIGHT_PORT = "$Port"
    $env:SPACE_DRAGON_DOGFIGHT_URL = "http://127.0.0.1:$Port/space-dragon-dogfight/"
    $env:SPACE_DRAGON_DOGFIGHT_ASSET = 'oscar-v001'
    $server = Start-Process -FilePath $node -ArgumentList 'tools/unity/serve-dogfight.mjs' -WorkingDirectory $root `
        -WindowStyle Hidden -PassThru -RedirectStandardOutput "$run/server.log" -RedirectStandardError "$run/server-error.log"
    $deadline = [DateTime]::UtcNow.AddMinutes(2)
    while (!(Select-String -Quiet -SimpleMatch -Path "$run/server.log" -Pattern $env:SPACE_DRAGON_DOGFIGHT_URL)) {
        if ($server.HasExited -or [DateTime]::UtcNow -gt $deadline) { throw "Server unavailable. See $run/server-error.log" }
        Start-Sleep -Milliseconds 500
    }

    foreach ($api in 'webgpu','webgl2') {
        $env:SPACE_DRAGON_DOGFIGHT_WEBGL2 = [int]($api -eq 'webgl2')
        $graphics = if ($api -eq 'webgpu') { 'WebGPU' } else { 'OpenGLES3' }
        foreach ($suite in 'upgrades','baseline','feel-off','compare') {
            $name = "$suite-$api"
            $row = [ordered]@{suite=$name; result='FAIL'; passed=0; expected=0; canvasSets=0; error=$null}
            $checks += $row
            $env:SPACE_DRAGON_DOGFIGHT_BASELINE = $null
            $env:SPACE_DRAGON_DOGFIGHT_FEEL_OFF = $null
            $env:SPACE_DRAGON_DOGFIGHT_V002_REPORT = $null
            $env:SPACE_DRAGON_DOGFIGHT_V002_PROBE = $null
            $job = 'tools/unity/verify-combat-upgrades.mjs'
            $dir = "$run/$name"
            $report = "$dir/report.json"
            $extra = ''
            switch ($suite) {
                'upgrades' { $row.expected = 21 }
                'baseline' {
                    $row.expected = 11
                    $job = 'tools/unity/verify-dogfight.mjs'
                    $env:SPACE_DRAGON_DOGFIGHT_BASELINE = '1'
                }
                'feel-off' {
                    $row.expected = 20
                    $env:SPACE_DRAGON_DOGFIGHT_FEEL_OFF = '1'
                    $env:SPACE_DRAGON_DOGFIGHT_V002_REPORT = "$legacy/combat-upgrades-$api-v002.json"
                    $dir = $run # The isolated verifier appends feel-off-<backend> itself.
                }
                'compare' {
                    $job = 'tools/unity/review-dogfight.mjs'
                    $env:SPACE_DRAGON_DOGFIGHT_V002_PROBE = "$legacy/reference-$api.json"
                    $extra = 'compare'
                    $report = "$dir/$name.json"
                }
            }
            Write-Host "Running $name"
            try {
                if ($server.HasExited) { throw 'The local candidate server stopped.' }
                $process = Start-Process -FilePath $node -ArgumentList "$job `"$dir`" $extra" -WorkingDirectory $root `
                    -WindowStyle Hidden -PassThru -RedirectStandardOutput "$run/$name.log" -RedirectStandardError "$run/$name-error.log"
                $process.WaitForExit()
                $process.Refresh()
                $data = Get-Content -Raw -Encoding UTF8 -LiteralPath $report | ConvertFrom-Json
                if ($suite -eq 'compare') {
                    if ($data.players[0].initial.graphics -ne $graphics -or !$data.reference.player.matchesPublishedV002Receipt) {
                        throw 'Missing matched v002 reference or wrong renderer.'
                    }
                    foreach ($event in 'framing','contact','disable','hud') {
                        Copy-Item -LiteralPath "$legacy/reference-$api-v002-$event.png" -Destination "$dir/$name-v002-$event.png"
                        foreach ($variant in 'v002','off','on') {
                            if (!(Get-Item -LiteralPath "$dir/$name-$variant-$event.png").Length) { throw "Empty $event canvas" }
                        }
                        $row.canvasSets++
                    }
                } else {
                    $row.passed = @($data.cases | Where-Object { $_.result -eq 'PASS' }).Count
                    if ($data.renderer.graphics -ne $graphics -or $data.cases.Count -ne $row.expected -or $row.passed -ne $row.expected) {
                        throw "Unexpected renderer or case results. See $report"
                    }
                    if ($suite -eq 'feel-off' -and (!$data.feelComparison.restored -or $data.feelComparison.v002.matched.Count -ne 4)) {
                        throw 'Isolated comparison or effect restoration incomplete.'
                    }
                }
                if ($process.ExitCode -ne 0 -or $data.result -ne 'PASS') { throw "Non-passing run. See $report" }
                $row.result = 'PASS'
            } catch { $row.error = $_.Exception.Message; Write-Warning "$name failed. $($row.error)" }
            [IO.File]::WriteAllText("$run/summary.json", (ConvertTo-Json -InputObject $checks -Depth 4))
            Write-Host "$name $($row.result)"
        }
    }
} finally {
    if ($server -and !$server.HasExited) { $server.Kill(); $server.WaitForExit() }
    foreach ($key in $previous.Keys) { [Environment]::SetEnvironmentVariable($key, $previous[$key]) }
}
if (@($checks | Where-Object { $_.result -ne 'PASS' }).Count) { throw "Check failures in $run/summary.json" }
Write-Host "Both browser suites and matched event checks passed. Review the four canvas sets per backend in $run."
