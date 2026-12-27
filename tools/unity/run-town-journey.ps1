# From the repository root on Windows, build and play with
# "Start Space Dragon.cmd"
# Add -Smoke to build a development player, run the Editor checks and verify the
# whole journey in a visible player that exits when the rehearsal is complete.
[CmdletBinding()]
param(
  [string]$EditorPath,
  [switch]$Smoke,
  [switch]$Movie,
  [string]$FFmpegPath,
  [switch]$OpenReview
)
$ErrorActionPreference = 'Stop'
if ($Movie) { $Smoke = $true }
if ($OpenReview -and -not $Smoke) { throw "Opening a review requires a fresh -Smoke run." }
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
& "$repo/tools/unity/prepare-town-guide.ps1"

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
Copy-Item -LiteralPath (Join-Path $output 'town-drive-build-receipt.json') -Destination $evidence
$log = Join-Path $evidence 'player.log'
$playerArgs = @('-journeySmoke','-journeyArtifacts',$evidence,'-screen-fullscreen','0',
  '-screen-width','1280','-screen-height','720','-logFile',$log) | ForEach-Object { '"' + $_ + '"' }
if ($Movie) {
  $playerArgs += '-journeyMovie'
  Write-Host 'Recording native player frames and game audio. Keep the game window visible.'
}
Write-Host "Running the journey in the Windows player. Keep its window in focus. Log: $log"
$player = Start-Process -FilePath $exe -WorkingDirectory $output -ArgumentList $playerArgs -PassThru
$timeoutMinutes = if ($Movie) { 60 } else { 10 }
if (-not $player.WaitForExit(60000 * $timeoutMinutes)) {
  if (-not $player.HasExited) { $player.Kill() }
  throw "The journey player did not finish in $timeoutMinutes minutes. See $log"
}
$player.Refresh()
if ($player.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $log -PathType Leaf) -or
    -not (Select-String -LiteralPath $log -Quiet -Pattern '\bSPACE_DRAGON_JOURNEY_SMOKE_OK\b') -or
    (Select-String -LiteralPath $log -Quiet -Pattern 'SPACE_DRAGON_JOURNEY_SMOKE_FAIL|\w+Exception:|Shader error in')) {
  throw "Journey verification failed (exit $($player.ExitCode)). Check $log"
}
# Validate the full sequence and build a private, single-file contact sheet.
# A plain -Smoke run is unattended. Only the interactive review launcher opts in.
$journey = Get-Content -LiteralPath (Join-Path $evidence 'journey.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if ([guid]$receipt.buildGuid -eq [guid]::Empty -or [guid]$journey.buildGuid -ne [guid]$receipt.buildGuid) {
  throw 'The journey was recorded by a different player than the one just built.'
}
$review = & (Join-Path $PSScriptRoot 'Write-TownJourneyReview.ps1') -Evidence $evidence -UnityVersion $version
if ($Movie) {
  & (Join-Path $PSScriptRoot 'Write-TownJourneyMovies.ps1') -Evidence $evidence -FFmpegPath $FFmpegPath
}
Write-Output "Unity Windows player journey passed. Open $review"
if ($OpenReview -and $env:SD_PHASE0_UNATTENDED -ne '1') {
  Start-Process -FilePath $review
  if ($Movie) { Start-Process -FilePath (Join-Path $evidence 'movies') }
}
