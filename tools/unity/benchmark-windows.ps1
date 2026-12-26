param([string]$OutputDirectory, [string]$PlayerPath, [switch]$HomeReview)
$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
if (-not $PlayerPath) { $PlayerPath = Join-Path $repoRoot 'unity/SpaceDragon/Builds/Windows/SpaceDragon.exe' }
if (-not (Test-Path -LiteralPath $PlayerPath -PathType Leaf)) { throw 'Supply the extracted SpaceDragon.exe with -PlayerPath or build the Windows player.' }
$PlayerPath = (Resolve-Path -LiteralPath $PlayerPath).Path
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $repoRoot ('artifacts/unity/native-' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff')) }
if (Test-Path -LiteralPath $OutputDirectory) { throw 'Choose a new output directory; prior benchmark evidence is preserved.' }
$destination = New-Item -ItemType Directory -Path $OutputDirectory
$outputPath = $destination.FullName
$logPath = Join-Path $outputPath 'player.log'
# Open the actual interactive game window for visible rendering review. This
# candidate's reflection capture does not complete in a headless batch player.
# The explicit benchmark suppresses saves and exits after the bounded sample.
$width, $height, $shot = '1280', '720', 'arrival'
if ($HomeReview) { $width, $height, $shot = '1366', '768', 'home' }
$arguments = @('-screen-fullscreen','0','-screen-width',$width,'-screen-height',$height,
  '-storyOff','-logFile',$logPath,'--space-dragon-benchmark',$outputPath)
if ($HomeReview) { $arguments += '--home-review' }
$quotedArguments = $arguments | ForEach-Object { '"' + $_.Replace('"','\"') + '"' }
$playerProcess = Start-Process -FilePath $PlayerPath -ArgumentList $quotedArguments -WindowStyle Normal -PassThru
$playerProcess.WaitForExit()
$playerProcess.Refresh()
if ($playerProcess.ExitCode -ne 0) { throw "Native benchmark failed ($($playerProcess.ExitCode)). See $logPath" }
$reportPath = Join-Path $outputPath "native-$shot-measurements.json"
$report = Get-Content -LiteralPath $reportPath -Raw | ConvertFrom-Json
if ($report.result -notlike 'PASS:*') { throw "Native benchmark did not pass. See $reportPath" }
if ($HomeReview) {
    Write-Output "Home p95 $($report.homeP95Ms) ms over $($report.homeFrameCount) frames."
    if (-not $report.homeWithinBudget) { throw "Home p95 missed the 16.7 ms target. See $reportPath" }
}
Write-Output "Native benchmark completed: $reportPath"
