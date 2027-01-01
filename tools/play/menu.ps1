# Windows PowerShell 5.1. Opens Space Dragon Story, the one game. It builds and changes nothing.
# Start it with "Play Space Dragon.cmd". Paul retired the menu of separate scene programs on
# December 27 (docs/plans/MASTER_LIST.md, D2), so -All shows it only for diagnosis.
# If the Story player isn't built yet, the menu comes up instead, so the shortcut always opens something.
# -List prints what it found and stops.
param([string]$Repo = (Join-Path $PSScriptRoot '../..'), [switch]$List, [switch]$All)
$ErrorActionPreference = 'Stop'
$Repo = (Resolve-Path -LiteralPath $Repo).Path
$games = @(
  @{ name = 'Space Dragon Story'; exe = 'FrontDoorWindows/SpaceDragonStory.exe' }
  @{ name = 'Town Drive / garden center'; exe = 'TownDriveWindows/TownDrive.exe'; receipt = 'town-drive-build-receipt.json' }
  @{ name = "Luke's Arena with Dad"; exe = 'Arena/Windows/LukeArena.exe' }
  @{ name = 'Dogfight'; exe = 'DogfightWindows/SpaceDragonDogfight.exe' }
  @{ name = 'First Contact / backyard pod'; exe = 'Windows/SpaceDragon.exe' }
  @{ name = 'Relay Run'; exe = 'RelayRun/Windows/RelayRun.exe' }
  @{ name = "Luke's Playground"; exe = 'Playground/Windows/LukePlayground.exe' }
  @{ name = 'Liftoff / Orbit'; exe = 'LaunchWindows/SpaceDragonLaunch.exe' }
  @{ name = 'Afternoon pickups with Mom'; exe = 'TownDriveWindows/TownDrive.exe'; receipt = 'town-drive-build-receipt.json'; launch = '-townPrologue' }
  @{ name = "Luke's Arena with Mom"; exe = 'Arena/Windows/LukeArena.exe'; launch = '-arenaMaria' }
  @{ name = 'Oscar Cockpit / voice'; exe = 'FrontDoorWindows/SpaceDragonStory.exe'; launch = '-oscarCockpit' }
)

# Prefer this checkout's player, then the copies saved by next.mjs --fresh.
# Neither the folder nor the receipt date establishes which revision ran.
$folders = @(Join-Path $Repo 'unity/SpaceDragon/Builds')
$shelf = Join-Path (Split-Path -Parent $Repo) 'Space Dragon players'
if (Test-Path -LiteralPath $shelf -PathType Container) {
  $folders += @(Get-ChildItem -LiteralPath $shelf -Directory | Sort-Object LastWriteTimeUtc -Descending |
    ForEach-Object { Join-Path $_.FullName 'Builds' })
}
function Get-CheckoutHead {
  if (!(Test-Path -LiteralPath (Join-Path $Repo '.git'))) { return }
  try {
    $revision = git -C $Repo rev-parse --verify HEAD 2>$null
    if ($LASTEXITCODE -eq 0 -and $revision -cmatch '\A[0-9a-f]{40}\z') { return $revision }
  } catch { } # A copied player should still work without Git.
}
function Get-BuildLabel($directory, $head, $built) {
  try {
    $stamp = Get-Content -LiteralPath (Join-Path $directory 'build-code-word.json') -Raw | ConvertFrom-Json
    if ($stamp.commit -is [string] -and $stamp.commit -cmatch '\A[0-9a-f]{40}\z' -and
        $stamp.codeWord -is [string] -and $stamp.codeWord -cmatch '\A[A-Z]{3,12}\z') {
      $match = if (!$head) { 'NO GIT' } elseif ($stamp.commit -eq $head) { 'SAME SHA' } else { 'OTHER SHA' }
      return "$match $($stamp.codeWord) $($stamp.commit.Substring(0, 8))"
    }
  } catch { } # Legacy, missing and unreadable stamps never inherit the checkout's SHA.
  return 'UNSTAMPED built ' + $built.ToString('MMM d, h:mm tt', [Globalization.CultureInfo]::InvariantCulture)
}
function Find-Player($game, $head) {
  $receiptName = if ($game.receipt) { $game.receipt } else { 'build-receipt.json' }
  foreach ($folder in $folders) {
    $exe = Join-Path $folder $game.exe
    if ($game.launch -eq '-oscarCockpit' -and !(Test-Path -LiteralPath (Join-Path (Split-Path -Parent $exe) 'OscarSpeech.exe') -PathType Leaf)) { continue }
    # Keep the last playable copy available during side-by-side quality trials.
    if (Test-Path -LiteralPath (Join-Path (Split-Path -Parent $exe) '.quality-trial') -PathType Leaf) { continue }
    $receipt = Join-Path (Split-Path -Parent $exe) $receiptName
    if (!(Test-Path -LiteralPath $exe -PathType Leaf) -or !(Test-Path -LiteralPath $receipt -PathType Leaf)) { continue }
    # Unity writes the receipt last. An unfinished or failed build is skipped.
    try { $build = Get-Content -LiteralPath $receipt -Raw | ConvertFrom-Json } catch { continue }
    if ($build.result -isnot [string] -or $build.result -ne 'Succeeded') { continue }
    if ($build.target -and $build.target -ne 'StandaloneWindows64') { continue }
    if ($build.output -and ([string]$build.output).Replace('\', '/') -ne ('Builds/' + $game.exe)) { continue }
    $built = (Get-Item -LiteralPath $receipt).LastWriteTime
    $label = Get-BuildLabel (Split-Path -Parent $exe) $head $built
    if ($folder -ne $folders[0]) { $label = 'ARCHIVE ' + $label }
    return @{ path = $exe; built = $built; label = $label }
  }
}
function Show-Menu {
  $head = Get-CheckoutHead
  $checkout = if ($head) { $head.Substring(0, 8) } else { 'unknown' }
  Write-Host "  SPACE DRAGON  |  Unity Windows  |  checkout $checkout"
  Write-Host "  1 combined Story | 2-10 standalone players | 11 Oscar | ARCHIVE = saved copy"
  for ($i = 0; $i -lt $games.Count; $i++) {
    $player = Find-Player $games[$i] $head
    $games[$i].shown = $player
    $label = if ($player) { $player.label } else { 'not built yet' }
    Write-Host (' {0,2}  {1,-28} {2}' -f ($i + 1), $games[$i].name, $label)
  }
  Write-Host '  Story     Arrows choose. Enter starts. WASD moves. Space acts.'
  Write-Host '  Home      Enter chooses the walk. W moves. Space opens the door or boards.'
  Write-Host '            W drives, A/D steer, S brakes. After boarding and at the stop sign,'
  Write-Host '            let go of W, then press it. F parks. Space follows and collects.'
  Write-Host '  Arena     W enters the ring. T asks for a toss. F dives. C or V to block.'
  Write-Host '  Pickups   Follow the pictures. Space or F clicks each belt.'
  Write-Host '  Dogfight  Move the mouse to fly and aim. Hold left click to shoot.'
  Write-Host '            F1 helps with words. Locked on: Space for breath, or B to board,'
  Write-Host '            hold Space to work and B to come back.'
  Write-Host '  Oscar     Hold Ctrl to talk.  / to type.  Alt+F4 returns here.'
}
if (!$List -and !$All) {
  $story = Find-Player $games[0] (Get-CheckoutHead)
  if ($story) {
    Write-Host "  Unity Windows  |  Opening Space Dragon Story  |  $($story.label)"
    Start-Process -FilePath $story.path -WorkingDirectory (Split-Path -Parent $story.path) -Wait
    return
  }
  Write-Host ''
  Write-Host '  Space Dragon Story is not built yet, so here are the separate scenes.'
}
Show-Menu
if ($List) { return }
while ($true) {
  $choice = (Read-Host '  Type a number or Q to quit, then press Enter').Trim()
  if ($choice -match '^[qQ]$') { return }
  if ($choice -notmatch '^[1-9][0-9]?$' -or [int]$choice -gt $games.Count) { Write-Host "  Pick 1 to $($games.Count)."; continue }
  $game = $games[[int]$choice - 1]
  $player = Find-Player $game (Get-CheckoutHead)
  if ($player.path -ne $game.shown.path -or $player.built -ne $game.shown.built -or $player.label -ne $game.shown.label) {
    Write-Host '  The available build changed. Pick again from the updated list.'
    Show-Menu
    continue
  }
  if (!$player) { Write-Host '  That one is not built yet.'; continue }
  Write-Host "  Opening $($game.name)  |  $($player.label)"
  $options = @{}
  if ($game.launch) { $options.ArgumentList = $game.launch }
  Start-Process -FilePath $player.path -WorkingDirectory (Split-Path -Parent $player.path) -Wait @options
  Show-Menu
}
