# From the repository root on Windows, build and play with
# "Start Space Dragon.cmd"
# Add -Smoke to build a development player, run the Editor checks and verify the
# whole journey in a visible player that exits when the rehearsal is complete.
[CmdletBinding()]
param(
  [string]$EditorPath,
  [switch]$Smoke
)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$project = Join-Path $repo 'unity/SpaceDragon'
$output = Join-Path $project 'Builds/TownDriveWindows'
$exe = Join-Path $output 'TownDrive.exe'
$version = ((Get-Content -LiteralPath (Join-Path $project 'ProjectSettings/ProjectVersion.txt') -TotalCount 1) -split ':',2)[1].Trim()
if ([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT) {
  throw 'Run this Windows player launcher in PowerShell on the Windows PC.'
}

if (-not $EditorPath) {
  $EditorPath = Join-Path $env:ProgramFiles "Unity/Hub/Editor/$version/Editor/Unity.exe"
  if (-not (Test-Path -LiteralPath $EditorPath -PathType Leaf) -and (Get-Command unity -ErrorAction SilentlyContinue)) {
    $info = & unity editors path $version --json | ConvertFrom-Json
    if ($LASTEXITCODE -eq 0 -and $info.success) {
      $folder = $info.data.path
      if (-not $folder) { $folder = $info.data.installPath }
      if ($folder) { $EditorPath = Join-Path $folder 'Editor/Unity.exe' }
    }
  }
}
if (-not (Test-Path -LiteralPath $EditorPath -PathType Leaf)) {
  throw "Unity $version is required. Install it through Unity Hub or pass -EditorPath pointing to its Unity.exe."
}
$EditorPath = (Resolve-Path -LiteralPath $EditorPath).Path

# Avoid changing assets under a live Editor or replacing a running player.
$busy = Get-CimInstance Win32_Process -Filter "Name='Unity.exe' OR Name='TownDrive.exe'" | Where-Object {
  if ($_.Name -eq 'Unity.exe') {
    -not $_.CommandLine -or $_.CommandLine.Replace('\','/').IndexOf($project.Replace('\','/'), [StringComparison]::OrdinalIgnoreCase) -ge 0
  } else {
    -not $_.ExecutablePath -or $_.ExecutablePath -eq $exe
  }
}
if ($busy) { throw 'Close this project in Unity and its Town Drive player before rebuilding.' }

function Get-AssetPointers {
  # Unity imports the shared Assets tree, including other scenes' model data.
  # An already hydrated checkout works offline without invoking Git.
  Get-ChildItem -LiteralPath (Join-Path $project 'Assets') -Recurse -File | Where-Object {
    $_.Length -lt 1024 -and $_.Extension -in @('.glb','.asset','.bytes','.mp4','.wav','.png') -and
      (Get-Content -LiteralPath $_.FullName -Encoding ASCII -TotalCount 1) -eq 'version https://git-lfs.github.com/spec/v1'
  }
}
$pointers = @(Get-AssetPointers)
if ($pointers.Count) {
  Write-Host "Retrieving $($pointers.Count) Unity assets with Git LFS."
  & git -C $repo lfs pull '--include=unity/SpaceDragon/Assets/**' '--exclude='
  if ($LASTEXITCODE -ne 0) { throw 'Git LFS could not retrieve the Unity assets. Check Git LFS and repository access.' }
  $remaining = @(Get-AssetPointers)
  if ($remaining.Count) { throw "Unresolved Git LFS pointer after pull: $($remaining[0].FullName)" }
}

# The existing guarded BuildWindows regenerates the scene, verifies imported
# assets against the pinned manifests, and checks a fresh build receipt.
$builder = Join-Path $PSScriptRoot 'run-town-drive-scene.ps1'
& $builder -Action BuildWindows -EditorPath $EditorPath -ReviewBuild:$Smoke
$receipt = Get-Content -LiteralPath (Join-Path $output 'town-drive-build-receipt.json') -Raw | ConvertFrom-Json
if ($receipt.unityVersion -ne $version -or $receipt.target -ne 'StandaloneWindows64' -or
    $receipt.scene -ne 'Assets/SpaceDragon/TownDrive/Generated/TownDrive.unity' -or
    -not (Test-Path -LiteralPath $exe -PathType Leaf) -or
    -not (Test-Path -LiteralPath (Join-Path $output 'TownDrive_Data') -PathType Container)) {
  throw "The expected Unity $version Town Drive player is incomplete. Inspect $output."
}
if (-not $Smoke) {
  Start-Process -FilePath $exe -WorkingDirectory $output
  Write-Host "Started $exe"
  return
}

& (Join-Path $PSScriptRoot 'run-town-drive-tests.ps1') -EditorPath $EditorPath
& $builder -Action TestScene -EditorPath $EditorPath

# Keep the player renderer active and isolate evidence for each launch. A
# manually closed player can return zero, so require the final gameplay marker.
$evidence = Join-Path $repo ('artifacts/unity-town-journey/' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff'))
New-Item -Path $evidence -ItemType Directory | Out-Null
$log = Join-Path $evidence 'player.log'
$playerArgs = @('-journeySmoke','-journeyArtifacts',$evidence,'-screen-fullscreen','0',
  '-screen-width','1280','-screen-height','720','-logFile',$log) | ForEach-Object { '"' + $_ + '"' }
Write-Host "Running the journey in the Windows player. Keep its window in focus. Log: $log"
$player = Start-Process -FilePath $exe -WorkingDirectory $output -ArgumentList $playerArgs -PassThru
if (-not $player.WaitForExit(600000)) {
  if (-not $player.HasExited) { $player.Kill() }
  throw "The journey player did not finish in ten minutes. See $log"
}
$player.Refresh()
if ($player.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $log -PathType Leaf) -or
    -not (Select-String -LiteralPath $log -Quiet -Pattern '\bSPACE_DRAGON_JOURNEY_SMOKE_OK\b') -or
    (Select-String -LiteralPath $log -Quiet -Pattern 'SPACE_DRAGON_JOURNEY_SMOKE_FAIL|\w+Exception:|Shader error in')) {
  throw "Journey verification failed (exit $($player.ExitCode)). Check $log"
}
$report = Get-Content -LiteralPath (Join-Path $evidence 'journey.json') -Raw | ConvertFrom-Json
if ($report.success -isnot [bool] -or -not $report.success -or [int]$report.ticks -le 0 -or
    [double]$report.parkedDistance -lt 1000 -or ($report.visited -join ',') -ne 'home,leg-1,leg-2') {
  throw "The native journey report lacks a successful drive through both checkpoints. Inspect $evidence."
}
# Check that every requested stage rendered evidence and that the hall, road
# and nursery differ. Visual quality still needs a human review of these PNGs.
$distinct = @{}
foreach ($stage in 'hall','boarding','road','approach','parking','aisle','recovered','returned') {
  $image = Join-Path $evidence "$stage.png"
  $bytes = [IO.File]::ReadAllBytes($image)
  if ($bytes.Length -lt 1024 -or [BitConverter]::ToString($bytes,0,8) -ne '89-50-4E-47-0D-0A-1A-0A') {
    throw "The player produced an invalid screenshot at $image."
  }
  if ($stage -in @('hall','road','aisle')) {
    $distinct[(Get-FileHash -LiteralPath $image -Algorithm SHA256).Hash] = $true
  }
}
if ($distinct.Count -ne 3) { throw "Repeated images across different locations. Review $evidence." }
Write-Output "Unity Windows player journey passed. Evidence: $evidence"
