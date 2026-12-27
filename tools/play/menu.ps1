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
  @{ name = 'Home, the van and the garden center'; exe = 'TownDriveWindows/TownDrive.exe'; receipt = 'town-drive-build-receipt.json' }
  @{ name = "Luke's Arena with Dad"; exe = 'Arena/Windows/LukeArena.exe' }
  @{ name = 'Dogfight'; exe = 'DogfightWindows/SpaceDragonDogfight.exe' }
  @{ name = 'The pod in the backyard'; exe = 'Windows/SpaceDragon.exe' }
  @{ name = 'Relay Run'; exe = 'RelayRun/Windows/RelayRun.exe' }
  @{ name = "Luke's Playground"; exe = 'Playground/Windows/LukePlayground.exe' }
  @{ name = 'Liftoff'; exe = 'LaunchWindows/SpaceDragonLaunch.exe' }
)

# The newest builds are in this checkout. Older ones wait beside it, where
# "node tools/phase0/next.mjs --fresh" puts them, so a game never disappears mid-build.
$folders = @(Join-Path $Repo 'unity/SpaceDragon/Builds')
$shelf = Join-Path (Split-Path -Parent $Repo) 'Space Dragon players'
if (Test-Path -LiteralPath $shelf -PathType Container) {
  $folders += @(Get-ChildItem -LiteralPath $shelf -Directory | Sort-Object LastWriteTimeUtc -Descending |
    ForEach-Object { Join-Path $_.FullName 'Builds' })
}
function Find-Player($game) {
  $receiptName = if ($game.receipt) { $game.receipt } else { 'build-receipt.json' }
  foreach ($folder in $folders) {
    $exe = Join-Path $folder $game.exe
    $receipt = Join-Path (Split-Path -Parent $exe) $receiptName
    if (!(Test-Path -LiteralPath $exe -PathType Leaf) -or !(Test-Path -LiteralPath $receipt -PathType Leaf)) { continue }
    # Unity writes the receipt last. An unfinished or failed build is skipped.
    try { $result = (Get-Content -LiteralPath $receipt -Raw | ConvertFrom-Json).result } catch { $result = $null }
    if ($result -eq 'Succeeded') {
      return @{ path = $exe; built = (Get-Item -LiteralPath $receipt).LastWriteTime }
    }
  }
}
function Show-Menu {
  Write-Host ''
  Write-Host '  SPACE DRAGON'
  Write-Host ''
  for ($i = 0; $i -lt $games.Count; $i++) {
    $player = Find-Player $games[$i]
    $when = if ($player) { 'built ' + $player.built.ToString('MMM d, h:mm tt') } else { 'not built yet' }
    Write-Host ('  {0}  {1,-38} {2}' -f ($i + 1), $games[$i].name, $when)
  }
  Write-Host ''
  Write-Host '  Story     Arrows choose. Enter starts. WASD moves. Space acts.'
  Write-Host '  Home      Enter chooses the walk. W moves. Space opens the door or boards.'
  Write-Host '            W drives. A/D steer. S brakes. Release W after boarding and'
  Write-Host '            at the stop sign, then press W again.'
  Write-Host '            F parks at the store. Tap Space to follow, collect and return.'
  Write-Host '  Arena     Hold W into the middle ring. T asks Dad to toss you. F dives.'
  Write-Host '  Dogfight  Move the mouse to fly and aim. Hold left click to shoot.'
  Write-Host '            F1 helps with words. Aim until locked, then Space for breath.'
  Write-Host ''
  Write-Host '  Alt+F4 closes the game and returns here.'
}
if (!$List -and !$All) {
  $story = Find-Player $games[0]
  if ($story) {
    Write-Host '  Opening Space Dragon Story.'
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
  if ($choice -notmatch '^[1-9]$' -or [int]$choice -gt $games.Count) { Write-Host "  Pick 1 to $($games.Count)."; continue }
  $player = Find-Player $games[[int]$choice - 1]
  if (!$player) { Write-Host '  That one is not built yet.'; continue }
  Write-Host '  Opening. This menu comes back when you close the game.'
  Start-Process -FilePath $player.path -WorkingDirectory (Split-Path -Parent $player.path) -Wait
  Show-Menu
}
