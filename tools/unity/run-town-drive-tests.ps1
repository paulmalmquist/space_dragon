param([string]$EditorPath)
$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$projectPath = Join-Path $repoRoot 'unity/SpaceDragon'
$versionPath = Join-Path $projectPath 'ProjectSettings/ProjectVersion.txt'
if (-not (Test-Path -LiteralPath $versionPath)) {
  throw 'The shared Unity project foundation is not present in this checkout. The portable TownDriveParity.csproj can still test the C# core; integrate the Unity channel foundation before running Editor tests.'
}
$artifactPath = Join-Path $repoRoot 'artifacts/unity-town-drive'
New-Item -ItemType Directory -Force -Path $artifactPath | Out-Null
$otherEditor = Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object {
  $_.CommandLine -like "*$projectPath*" -or $_.CommandLine -like '*unity/SpaceDragon*'
}
if ($otherEditor) { throw 'The shared Unity Editor is busy. Finish that channel job before testing Town Drive; no process was interrupted.' }
if (-not $EditorPath) {
  $editorVersion = ((Get-Content -LiteralPath $versionPath | Select-Object -First 1) -split ':',2)[1].Trim()
  $editorInfo = (& unity editors path $editorVersion --json | ConvertFrom-Json)
  if (-not $editorInfo.success) { throw "Pinned Unity $editorVersion is not installed." }
  $editorDirectory = $editorInfo.data.path
  if (-not $editorDirectory) { $editorDirectory = $editorInfo.data.installPath }
  if (-not $editorDirectory) { throw 'Unity CLI did not return an Editor path.' }
  $EditorPath = Join-Path $editorDirectory 'Editor/Unity.exe'
}
if (-not (Test-Path -LiteralPath $EditorPath -PathType Leaf)) { throw 'Pinned Unity executable is missing.' }
$runStarted = [DateTime]::UtcNow
$stamp = $runStarted.ToString('yyyyMMdd-HHmmss-fff')
$logPath = Join-Path $artifactPath "editmode-$stamp.log"
$resultPath = Join-Path $artifactPath "editmode-results-$stamp.xml"
$arguments = @('-batchmode','-nographics','-projectPath',$projectPath,'-logFile',$logPath,
  '-runTests','-testPlatform','EditMode','-assemblyNames','SpaceDragon.TownDrive.Tests;SpaceDragon.TownDrive.Unity.Tests;SpaceDragon.TownDrive.Runtime.Tests',
  '-testResults',$resultPath)
$quotedArguments = $arguments | ForEach-Object { '"' + $_.Replace('"','\"') + '"' }
$process = Start-Process -FilePath $EditorPath -ArgumentList $quotedArguments -WindowStyle Hidden -PassThru
$process.WaitForExit(); $process.Refresh()
if ($process.ExitCode -ne 0) { throw "Town Drive Editor tests exited $($process.ExitCode). See $logPath" }
if (-not (Test-Path -LiteralPath $resultPath) -or (Get-Item -LiteralPath $resultPath).LastWriteTimeUtc -lt $runStarted) {
  throw 'Town Drive test result is missing or stale.'
}
[xml]$results = Get-Content -LiteralPath $resultPath
$run = $results.'test-run'
$cases = @($results.SelectNodes('//test-case'))
$coreCases = @($cases | Where-Object { $_.fullname -like 'SpaceDragon.TownDrive.Tests.TownDriveCoreTests.*' })
$adapterCases = @($cases | Where-Object { $_.fullname -like 'SpaceDragon.TownDrive.UnityRuntime.Tests.TownDriveJsonTests.*' })
$runtimeCases = @($cases | Where-Object { $_.fullname -like 'SpaceDragon.TownDrive.Runtime.Tests.TownDriveRuntimeTests.*' })
$departureCases = @($cases | Where-Object { $_.fullname -like 'SpaceDragon.TownDrive.Runtime.Tests.TownDriveDepartureTests.*' })
$gardenCases = @($cases | Where-Object { $_.fullname -like 'SpaceDragon.TownDrive.Runtime.Tests.TownDriveGardenTests.*' })
$guideCases = @($cases | Where-Object { $_.fullname -like 'SpaceDragon.TownDrive.Runtime.Tests.TownDriveJourneyGuideTests.*' })
$journeyCases = @($cases | Where-Object { $_.fullname -like 'SpaceDragon.TownDrive.Runtime.Tests.TownDriveJourneyTests.*' })
$rideCases = @($cases | Where-Object { $_.fullname -like 'SpaceDragon.TownDrive.Runtime.Tests.TownDriveRideTests.*' })
$fleetCases = @($cases | Where-Object { $_.fullname -like 'SpaceDragon.TownDrive.Runtime.Tests.TownDriveFleetTests.*' })
$plantingCases = @($cases | Where-Object { $_.fullname -like 'SpaceDragon.TownDrive.Runtime.Tests.TownDrivePlantingTests.*' })
$surfaceCases = @($cases | Where-Object { $_.fullname -like 'SpaceDragon.TownDrive.Runtime.Tests.TownDriveSurfacesTests.*' })
$daylightCases = @($cases | Where-Object { $_.fullname -like 'SpaceDragon.TownDrive.Runtime.Tests.TownDriveDaylightTests.*' })
$cockpitCases = @($cases | Where-Object { $_.fullname -like 'SpaceDragon.TownDrive.Runtime.Tests.TownDriveCockpitTests.*' })
# Keep the expected inventory explicit so a missing assembly cannot look like a pass.
$expected = 87
if ($run.result -ne 'Passed' -or [int]$run.total -ne $expected -or [int]$run.passed -ne $expected -or
    [int]$run.failed -ne 0 -or [int]$run.skipped -ne 0 -or [int]$run.inconclusive -ne 0 -or
    $cases.Count -ne $expected -or $coreCases.Count -ne 14 -or $adapterCases.Count -ne 2 -or $runtimeCases.Count -ne 6 -or
    $departureCases.Count -ne 8 -or $gardenCases.Count -ne 19 -or $guideCases.Count -ne 7 -or
    $journeyCases.Count -ne 9 -or $rideCases.Count -ne 8 -or $fleetCases.Count -ne 2 -or
    $plantingCases.Count -ne 2 -or $surfaceCases.Count -ne 3 -or $daylightCases.Count -ne 2 -or
    $cockpitCases.Count -ne 5 -or
    @($cases | Where-Object { $_.result -ne 'Passed' }).Count -ne 0) {
  throw "Town Drive tests did not report all $expected expected EditMode cases passing. See $resultPath"
}
Write-Output "Town Drive EditMode tests passed: $($results.'test-run'.total). Results: $resultPath; log: $logPath"
