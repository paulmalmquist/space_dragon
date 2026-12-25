# Called by tools/phase0/run-windows.ps1 -Scenes FrontDoor under its Unity
# mutex after preflight, source checks, LFS hydration and Editor import.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$EditorPath,
    [Parameter(Mandatory)][string]$Log
)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$project = Join-Path $repo 'unity/SpaceDragon'
$folder = Join-Path $project 'Builds/FrontDoorWindows'
if (Test-Path -LiteralPath $folder) {
    throw 'Preserve the existing story build first. Use node tools/phase0/next.mjs --fresh for a new revision.'
}
if ($env:SPACE_DRAGON_DOGFIGHT_ASSET -cne 'oscar-v001' -or $env:SPACE_DRAGON_DOGFIGHT_TEXTURES -cne 'bc7') {
    throw 'Use the Phase 0 Windows runner with -Scenes FrontDoor.'
}
Push-Location $repo
try {
    # Use the same input validators as the standalone builds. Town Drive checks
    # its asset manifest inside TownDriveProject.Setup.
    foreach ($check in 'prepare-assets','prepare-launch-assets','prepare-launch-video',
        'prepare-dogfight-assets','prepare-heroic-dragon','prepare-oscar-dragon',
        'prepare-oscar-mechanical','prepare-dogfight-audio-v002','../prepare-playground-hero',
        'export-playground','export-arena','export-relay') {
        & node --experimental-strip-types "tools/unity/$check.mjs" --verify
        if ($LASTEXITCODE -ne 0) { throw "Input verification failed for $check." }
    }
    & node tools/unity/ensure-metas.mjs Editor/FrontDoor Runtime/FrontDoor Playground Traversal --check
    if ($LASTEXITCODE -ne 0) { throw 'Missing Unity metadata.' }

    # One batch process, including all eight scene generators and the title.
    $start = [DateTime]::UtcNow
    $params = '-batchmode -nographics -quit -buildTarget Win64 -projectPath "' + $project +
        '" -logFile "' + $Log + '" -executeMethod SpaceDragon.FrontDoor.Editor.FrontDoorProject.BuildWindows'
    $process = Start-Process -FilePath $EditorPath -ArgumentList $params -WindowStyle Hidden -PassThru
    $process.WaitForExit()
    $process.Refresh()
    $pending = Join-Path $folder 'pending-receipt.json'
    if ($process.ExitCode -ne 0 -or !(Test-Path -LiteralPath $pending -PathType Leaf) -or
        (Get-Item -LiteralPath $pending).LastWriteTimeUtc -lt $start -or
        !(Select-String -LiteralPath $Log -SimpleMatch 'SPACE_DRAGON_FRONT_DOOR_BUILD_OK' -Quiet)) {
        throw "Story generation or build failed. See $Log"
    }

    # Match the launch player's relative paths and the ship build's credits.
    $video = Join-Path $folder 'videos'
    New-Item -ItemType Directory -Force -Path $video | Out-Null
    foreach ($file in 'launch-blender-720.mp4','launch-blender-540.mp4','video-receipt.json') {
        Copy-Item -LiteralPath (Join-Path $repo "assets/game/cinematics/launch-v003/$file") -Destination $video
    }
    $assets = Join-Path $project 'Assets/SpaceDragon'
    Copy-Item -LiteralPath "$repo/assets/source/dragons/oscar-creativo/mechanical-v004-NOTICE.txt" -Destination "$folder/dragon-mechanical-NOTICE.txt"
    Copy-Item -LiteralPath "$assets/Dogfight/Imported/PlanetSatellite-v001/planet-satellite-v001-NOTICE.txt" -Destination $folder
    Copy-Item -LiteralPath "$assets/Dogfight/Imported/dragon-oscar-v001-NOTICE.txt" -Destination $folder
    Copy-Item -LiteralPath "$assets/Playground/Imported/Characters/LICENSE-Microsoft-Rocketbox.txt" -Destination $folder
    Move-Item -LiteralPath $pending -Destination "$folder/build-receipt.json"
} finally { Pop-Location }
