# Encode only a completed, isolated Windows player run. Keep original frames
# and the three receipts so encoding can be retried without repeating the build.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Evidence,
    [string]$FFmpegPath
)
$ErrorActionPreference = 'Stop'
$Evidence = (Resolve-Path -LiteralPath $Evidence).Path
function Read-Report([string]$Name) {
    Get-Content -LiteralPath (Join-Path $Evidence $Name) -Raw -Encoding UTF8 | ConvertFrom-Json
}
$movie = Read-Report 'movie.json'
$journey = Read-Report 'journey.json'
$build = Read-Report 'town-drive-build-receipt.json'
$guid = [Guid]$movie.buildGuid
if ($guid -eq [Guid]::Empty -or $guid -ne [Guid]$journey.buildGuid -or $guid -ne [Guid]$build.buildGuid -or
    $journey.success -isnot [bool] -or -not $journey.success -or
    [string]::IsNullOrWhiteSpace($movie.unityVersion) -or $movie.unityVersion -cne $journey.unityVersion -or
    $movie.unityVersion -cne $build.unityVersion -or $build.result -cne 'Succeeded' -or
    $build.scene -cne 'Assets/SpaceDragon/TownDrive/Generated/TownDrive.unity' -or
    $build.target -cne 'StandaloneWindows64' -or $build.developmentBuild -isnot [bool] -or -not $build.developmentBuild -or
    $movie.fps -ne 30 -or $movie.width -ne 1280 -or $movie.height -ne 720) {
    throw 'The movie, passing journey and Windows build receipts must identify the same player.'
}
$markers = @(0,$movie.street,$movie.turnIn,$movie.pickup,$movie.walkBack,$movie.lotExit,$movie.returned,$movie.frames)
for ($i=1; $i -lt $markers.Count; $i++) {
    if ($markers[$i] -isnot [int] -and $markers[$i] -isnot [long]) { throw 'Invalid movie marker.' }
    if ($markers[$i] -le $markers[$i-1]) { throw 'Incomplete trip or out-of-order capture markers.' }
}
$frameDir = Join-Path $Evidence 'frames'
$images = @(Get-ChildItem -LiteralPath $frameDir -Filter '*.jpg' -File | Sort-Object Name)
if ($images.Count -ne $movie.frames) { throw 'Frame count differs from the movie receipt.' }
for ($i=0; $i -lt $images.Count; $i++) {
    if ($images[$i].Name -cne ($i.ToString('D6') + '.jpg') -or $images[$i].Length -lt 4096) {
        throw "Missing or short image at player frame $i."
    }
}
$raw = Join-Path $Evidence 'game.f32le'
if (($movie.samples -isnot [int] -and $movie.samples -isnot [long]) -or $movie.samples -lt 0) {
    throw 'Missing or invalid mixer sample count.'
}
$hasAudio = $movie.samples -gt 0
if ($hasAudio) {
    if ($movie.channels -notin @(1,2,4,5,6,8) -or $movie.sampleRate -le 0 -or
        (Get-Item -LiteralPath $raw).Length -ne (4L * $movie.samples * $movie.channels) -or
        [Math]::Abs($movie.samples / $movie.sampleRate - $movie.frames / $movie.fps) -gt .12) {
        throw 'Mixer stream length does not match the player recording.'
    }
} else {
    Write-Warning 'Unity supplied no game audio. These videos will be silent.'
}

# Prefer a local FFmpeg. Otherwise extract just the pinned Windows encoder
# into a private, temporary folder. No PATH change or Python installation.
function Get-MovieEncoder {
    if ($FFmpegPath) { return (Get-Item -LiteralPath $FFmpegPath).FullName }
    $command = Get-Command ffmpeg -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($command) { return $command.Source }
    if ([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT) { throw 'Provide -FFmpegPath.' }
    Write-Host 'Retrieving the pinned FFmpeg 7.1 encoder for this recording.'
    $url = 'https://files.pythonhosted.org/packages/2c/c6/fa760e12a2483469e2bf5058c5faff664acf66cadb4df2ad6205b016a73d/imageio_ffmpeg-0.6.0-py3-none-win_amd64.whl'
    $archive = Join-Path $work 'encoder.zip'
    # Older Windows PowerShell hosts can default to pre-TLS 1.2 protocols.
    $protocol = [Net.ServicePointManager]::SecurityProtocol
    try {
        if ($protocol -ne [Net.SecurityProtocolType]::SystemDefault) {
            [Net.ServicePointManager]::SecurityProtocol = $protocol -bor [Net.SecurityProtocolType]::Tls12
        }
        Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $archive
    } finally { [Net.ServicePointManager]::SecurityProtocol = $protocol }
    if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne '02fa47c83703c37df6bfe4896aab339013f62bf02c5ebf2dce6da56af04ffc0a') {
        throw 'FFmpeg distribution checksum mismatch. Original frames were preserved.'
    }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::OpenRead($archive)
    $path = Join-Path $work 'ffmpeg.exe'
    try {
        $entry = $zip.GetEntry('imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v7.1.exe')
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $path)
    } finally { $zip.Dispose() }
    return $path
}
function Seconds([int]$Frame) {
    ($Frame / $movie.fps).ToString('0.00000000',[Globalization.CultureInfo]::InvariantCulture)
}
$work = Join-Path ([IO.Path]::GetTempPath()) ('sd-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $work | Out-Null
$clips = @(
    @('01-From-home',0,$movie.street),
    @('02-Neighborhood',$movie.street,$movie.turnIn),
    @('03-Home-Depot',$movie.turnIn,$movie.walkBack),
    @('04-Return',$movie.walkBack,$movie.frames)
)
try {
    $encoder = Get-MovieEncoder
    $videos = Join-Path $Evidence 'movies'
    New-Item -ItemType Directory -Path $videos -Force | Out-Null
    foreach ($clip in $clips) {
        $name,$first,$end = $clip
        $count = $end - $first
        $progress = Join-Path $work "$name.txt"
        $target = Join-Path $videos "$name.mp4"
        $temp = Join-Path $videos ($name + '.' + [guid]::NewGuid().ToString('N') + '.mp4')
        $duration = Seconds $count
        $arguments = @('-nostdin','-v','error','-xerror','-framerate',$movie.fps,'-start_number',$first,
            '-t',$duration,'-i',(Join-Path $frameDir '%06d.jpg'))
        if ($hasAudio) {
            $arguments += @('-f','f32le','-ar',$movie.sampleRate,'-ac',$movie.channels,
                '-ss',(Seconds $first),'-t',$duration,'-i',$raw,'-c:a','aac','-b:a','192k','-ac','2')
        }
        $arguments += @('-t',$duration,'-c:v','libx264','-crf','17','-preset','veryfast',
            '-pix_fmt','yuv420p','-movflags','+faststart','-metadata',"title=Space Dragon $name",
            '-metadata',"comment=Unity $($movie.unityVersion) Windows player $guid. Automated input, fixed capture clock.",
            '-progress',$progress,$temp)
        & $encoder @arguments
        if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $temp -PathType Leaf)) { throw "Encoding $name failed." }
        $last = Get-Content -LiteralPath $progress | Where-Object { $_ -like 'frame=*' } | Select-Object -Last 1
        if (-not $last -or [int]($last.Split('=')[1]) -ne $count) { throw "Incorrect video length for $name." }
        & $encoder -nostdin -v error -xerror -i $temp -f null -
        if ($LASTEXITCODE -ne 0) { throw "Playback check failed for $name." }
        Move-Item -LiteralPath $temp -Destination $target -Force
        Write-Host "$target ($count native frames)"
    }
} finally {
    Remove-Item -LiteralPath $work -Recurse -Force
}
