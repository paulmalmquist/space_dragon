# Video only. The active window must belong to this checkout's Windows player.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('FirstContact','TownDrive','LukePlayground','LukeArena','RelayRun','Dogfight','LaunchLab','OrbitLab')][string]$Scene,
    [Parameter(Mandatory)][ValidateRange(1,3600)][int]$Seconds,
    [ValidateSet('1080p60','720p30')][string]$Preset = '1080p60',
    [string]$FFmpegPath
)
$ErrorActionPreference = 'Stop'
if ([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT) { throw 'Requires the Windows Unity player.' }
$repo = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$players = @{
    FirstContact   = @('Windows/SpaceDragon.exe',                  '01-First-Contact.mp4')
    TownDrive      = @('TownDriveWindows/TownDrive.exe',           '02-Town-Drive.mp4')
    LukePlayground = @('Playground/Windows/LukePlayground.exe',    '03-Lukes-Playground.mp4')
    LukeArena      = @('Arena/Windows/LukeArena.exe',              '04-Lukes-Arena.mp4')
    RelayRun       = @('RelayRun/Windows/RelayRun.exe',            '05-Relay-Run.mp4')
    Dogfight       = @('DogfightWindows/SpaceDragonDogfight.exe', '06-Dogfight.mp4')
    LaunchLab      = @('LaunchWindows/SpaceDragonLaunch.exe',      '07-LaunchLab.mp4')
    OrbitLab       = @('LaunchWindows/SpaceDragonLaunch.exe',      '08-OrbitLab.mp4')
}
$relative, $name = $players[$Scene]
$exe = (Get-Item -LiteralPath (Join-Path $repo "unity/SpaceDragon/Builds/$relative")).FullName
$processName = [IO.Path]::GetFileNameWithoutExtension($exe)
$running = @(Get-Process -Name $processName -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe })
if ($running.Count -ne 1) { throw "Open exactly one $Scene player from this checkout first." }
$player = $running[0]
if (-not $FFmpegPath) { $FFmpegPath = (Get-Command ffmpeg.exe -CommandType Application -ErrorAction Stop).Source }
$encoder = Get-Item -LiteralPath $FFmpegPath
if ($encoder.Extension -ne '.exe') { throw 'Supply a Windows FFmpeg executable.' }

$dir = $repo
foreach ($part in 'artifacts','phase-0-review','Videos') {
    $dir = [IO.Directory]::CreateDirectory((Join-Path $dir $part)).FullName
    if ((Get-Item -LiteralPath $dir -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {
        throw 'The local video folder cannot be a link or junction.'
    }
}
$target = Join-Path $dir $name
if (Test-Path -LiteralPath $target) { throw "$name already exists. Archive it before a new take." }
$tmp = Join-Path $dir ('.' + [guid]::NewGuid().ToString('N') + '.mp4')

if (-not ('SpaceDragon.CaptureWindow' -as [type])) {
    Add-Type -Namespace SpaceDragon -Name CaptureWindow -MemberDefinition @'
[System.Runtime.InteropServices.DllImport("user32.dll")]
public static extern System.IntPtr GetForegroundWindow();
'@
}
function Assert-PlayerWindow {
    $player.Refresh()
    if ($player.HasExited -or $handle -eq [IntPtr]::Zero -or $player.MainWindowHandle -ne $handle -or
        [SpaceDragon.CaptureWindow]::GetForegroundWindow() -ne $handle) {
        throw 'Player closed, became hidden, changed window or lost focus. Capture discarded.'
    }
}

Write-Host "Focus $Scene within five seconds. Keep it unobstructed for the entire recording."
Start-Sleep -Seconds 5
$player.Refresh()
$handle = $player.MainWindowHandle
Assert-PlayerWindow
$fps, $w, $h = if ($Preset -eq '1080p60') { 60,1920,1080 } else { 30,1280,720 }
$filter = "scale='min(iw,$w)':'min(ih,$h)':force_original_aspect_ratio=decrease:force_divisible_by=2,setsar=1"
# A null HWND selects the desktop in GDI. Never pass zero, a title or a screen fallback.
$start = New-Object System.Diagnostics.ProcessStartInfo
$start.FileName = $encoder.FullName
$start.UseShellExecute = $false
$start.CreateNoWindow = $true
$start.Arguments = "-nostdin -n -hide_banner -loglevel error -xerror -f gdigrab -framerate $fps -draw_mouse 0 -i hwnd=$($handle.ToInt64()) " +
    "-t $Seconds -map 0:v:0 -an -vf $filter -c:v libx264 -preset veryfast -crf 18 -pix_fmt yuv420p -movflags +faststart `"$tmp`""
$record = $null
try {
    Assert-PlayerWindow
    $record = [Diagnostics.Process]::Start($start)
    $timer = [Diagnostics.Stopwatch]::StartNew()
    while (-not $record.WaitForExit(100)) {
        Assert-PlayerWindow
        if ($timer.Elapsed.TotalSeconds -gt ($Seconds + 30)) { throw 'FFmpeg timed out. Capture discarded.' }
    }
    Assert-PlayerWindow
    if ($record.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $tmp -PathType Leaf) -or (Get-Item -LiteralPath $tmp -Force).Length -eq 0) {
        throw 'Recording failed. Check FFmpeg for gdigrab hwnd input and libx264 support.'
    }
    [IO.File]::Move($tmp, $target)
    Write-Output "Unreviewed silent capture saved to $target"
} finally {
    if ($record) {
        if (-not $record.HasExited) { $record.Kill(); $record.WaitForExit() }
        $record.Dispose()
    }
    if (Test-Path -LiteralPath $tmp -PathType Leaf) { Remove-Item -LiteralPath $tmp -Force }
}
