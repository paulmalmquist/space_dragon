# Windows PowerShell 5.1. Run from the integration checkout, outside the Editor.
[CmdletBinding()]
param(
    [string]$EditorPath,
    [string]$FFmpegPath,
    [string[]]$Scenes,
    [switch]$UseRecordLauncher
)
$ErrorActionPreference = 'Stop'
if ([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT) { throw 'This runner needs Windows and the pinned Unity Editor.' }

$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$project = Join-Path $root 'unity/SpaceDragon'
$art = Join-Path $root 'artifacts'
$review = Join-Path $art 'phase-0-review'
$pin = '6000.6.7f1'
$runId = [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff') + "-$PID"
$logs = Join-Path $review "Logs/$runId"
$xmlDir = Join-Path $review "TestResults/$runId"
$receipts = Join-Path $review "BuildReceipts/$runId"
$summary = Join-Path $review 'BuildReceipts/windows.json'
$ids = @('FirstContact','TownDrive','LukePlayground','LukeArena','RelayRun','Dogfight','LaunchLab','OrbitLab')
# Story has its own three-process rehearsal, outside the eight timed routes.
$choices = @('FrontDoor') + $ids
# Windows PowerShell -File passes a comma-separated list as a single string.
$selected = if ($Scenes) { @($Scenes -split ',' | ForEach-Object { $_.Trim() }) } else { $choices }
foreach ($id in $selected) {
    if ($id -notin $choices) { throw "Unknown scene '$id'. Choose from $($choices -join ', ')." }
}
if ('LaunchLab' -in $selected -or 'OrbitLab' -in $selected) { $selected = @($selected) + @('LaunchLab','OrbitLab') }
$selected = @($choices | Where-Object { $_ -in $selected })
if ($UseRecordLauncher -and 'TownDrive' -notin $selected) { throw '-UseRecordLauncher needs TownDrive.' }
$gate = [Threading.Mutex]::new($false, 'Local\SpaceDragonPhase0')
$locked = $false

function New-Entry($id, $target = 'StandaloneWindows64') {
    [ordered]@{id=$id; target=$target; runId=$runId; build='NOT TESTED'; passed=$null; total=$null
        receipt=$null; buildId=$null; error=$null; logs=@()}
}
$entries = [ordered]@{}
foreach ($id in $ids) {
    $entries[$id] = New-Entry $id
}
$entries.Dogfight.web = New-Entry 'Dogfight' 'WebGL'
$report = [ordered]@{schema=1; revision=$null; runId=$runId; hardware=$null; editor=$pin
    preflight='NOT TESTED'; selected=$selected; scenes=@($entries.Values); frontDoor=(New-Entry 'FrontDoor')}

function Save-Summary([switch]$ArchiveOnly) {
    $report.scenes = @($entries.Values)
    $json = ConvertTo-Json -InputObject $report -Depth 8
    [IO.File]::WriteAllText((Join-Path $receipts 'summary.json'), $json)
    if (!$ArchiveOnly) { [IO.File]::WriteAllText($summary, $json) }
}
function Restore-Unselected {
    if (!(Test-Path -LiteralPath $summary -PathType Leaf)) { return }
    Copy-Item -LiteralPath $summary -Destination (Join-Path $receipts 'previous-windows.json')
    $last = Get-Content -LiteralPath $summary -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($last.schema -ne 1 -or $last.preflight -ne 'PASS' -or $last.revision -ne $report.revision -or
        $last.editor -ne $pin -or !$last.scenes) { return }
    $report.previousRunId = $last.runId
    if ('FrontDoor' -notin $selected -and $last.frontDoor) { $report.frontDoor = $last.frontDoor }
    foreach ($old in $last.scenes) {
        if ($old.id -notin $ids -or $old.id -in $selected -or $old.target -ne 'StandaloneWindows64') { continue }
        # Preserve the original receipt paths and hashes. The dashboard independently
        # revalidates the receipt bytes, target and output before accepting a build.
        if (!$old.runId) { Add-Member -InputObject $old -NotePropertyName runId -NotePropertyValue $last.runId }
        $entries[$old.id] = $old
        if ($old.id -eq 'TownDrive' -and $last.townRehearsal) { $report.townRehearsal = $last.townRehearsal }
        if ($old.id -eq 'TownDrive' -and $last.townLauncher) { $report.townLauncher = $last.townLauncher }
    }
}
function Assert-Idle {
    # The Windows Store CLI and persistent licensing helpers also run as unity.exe.
    # Exempt only that known CLI binary. Unknown paths and all Editors remain busy.
    $busy = Get-Process -Name Unity,SpaceDragonStory,SpaceDragon,TownDrive,LukePlayground,LukeArena,RelayRun,SpaceDragonDogfight,SpaceDragonLaunch -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -ne 'Unity' -or $_.Path -notmatch '\\WindowsApps\\UnityTechnologies\.UnityCLI_[^\\]+\\app\\unity\.exe$' }
    if ($busy) { throw 'Close the active Unity Editor or Space Dragon player. No process was stopped.' }
}
function Test-UnityOutput([string]$line) {
    # Never accept staged files, deletions, renames, source code or package edits.
    if ($line.Length -lt 4 -or $line.Substring(0,2) -notin @(' M','??')) { return $false }
    $path = $line.Substring(3).Trim('"')
    $generated = '^unity/SpaceDragon/Assets/SpaceDragon/(?:(?:Dogfight|LaunchLab|Playground|TownDrive)/)?Generated'
    if ($path -match ($generated + '/.+\.(?:unity|asset|mat|anim|playable|prefab|controller|cubemap|lighting)(?:\.meta)?$') -or
        $path -match ($generated + '(?:/[\w -]+)*\.meta$')) { return $true }
    # Town Drive stages external glTFs for both players. Accept only fresh
    # copies of the tracked kit inputs and Unity's adjacent importer files.
    if ($line.StartsWith('??') -and $path -cmatch '^unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Generated/(Houses/Models(?:-tripo-v1)?|TripoCars/Models)/((?:houses|cars|(?:pickup|van|sedan)-v002)\.(?:bin|gltf)|textures/[\w.-]+\.(?:jpg|png))(\.meta)?$') {
        $source = switch ($Matches[1]) {
            'Houses/Models'          { 'assets/game/houses/v1' }
            'Houses/Models-tripo-v1' { 'assets/game/houses/tripo-v1' }
            'TripoCars/Models'       { 'assets/game/cars/tripo-v1' }
        }
        $original = "$source/$($Matches[2])"
        $copy = $path -creplace '\.meta$',''
        if (!(Test-Path -LiteralPath $original -PathType Leaf) -or !(Test-Path -LiteralPath $copy -PathType Leaf)) { return $false }
        if ($path -ne $copy -and !(Select-String -LiteralPath $path -Pattern '^(TextureImporter|ScriptedImporter|DefaultImporter):$' -Quiet)) { return $false }
        return (Get-FileHash -LiteralPath $copy).Hash -eq (Get-FileHash -LiteralPath $original).Hash
    }
    if ($line.StartsWith(' M')) {
        # SaveAndReimport expands tracked two-line metadata stubs on first use.
        # Only accept a known importer appended to the original, unchanged GUID.
        if ($path -match '^unity/SpaceDragon/Assets/SpaceDragon/(?:(?:Dogfight|LaunchLab|Playground|TownDrive)/)?Imported/.+\.(?:png|jpg|gltf|glb|wav)\.meta$' -or
            $path -match '^unity/SpaceDragon/Assets/SpaceDragon/Runtime/FrontDoor/Resources/Door\w+\.(?:png|jpg)\.meta$') {
            $stub = @(git show "HEAD:$path")
            if ($LASTEXITCODE -ne 0 -or $stub.Count -ne 2 -or $stub[0] -cne 'fileFormatVersion: 2' -or
                $stub[1] -cnotmatch '^guid: [a-f0-9]{32}$') { return $false }
            $meta = @(Get-Content -LiteralPath $path -Encoding UTF8 -TotalCount 3)
            return $meta.Count -eq 3 -and $stub[0] -ceq $meta[0] -and $stub[1] -ceq $meta[1] -and
                $meta[2] -cmatch '^(TextureImporter|ScriptedImporter|AudioImporter):$'
        }
        return $path -match '^unity/SpaceDragon/ProjectSettings/(?:EditorBuildSettings|GraphicsSettings|ProjectSettings|QualitySettings|TagManager)\.asset$' -or
            $path -match '^unity/SpaceDragon/Assets/(?:UniversalRenderPipelineGlobalSettings|DefaultVolumeProfile)\.asset$'
    }
    return $false
}
function Assert-SourceClean {
    $changes = @(git -c core.quotepath=false status --porcelain=v1 --untracked-files=all -- unity/SpaceDragon assets/game/houses assets/game/cars tools/unity tools/phase0 tools/play 'Play Space Dragon.cmd' 'Run Phase 0.cmd' 'Record Space Dragon.cmd' 'Start Space Dragon.cmd')
    if ($LASTEXITCODE -ne 0) { throw 'Cannot check Unity source status.' }
    $authored = @($changes | Where-Object { !(Test-UnityOutput $_) })
    if ($authored.Count) { throw "Uncommitted source changes. Preserve them before running: $($authored -join ', ')" }
    if ($changes.Count) { $changes | Out-File -LiteralPath "$logs/generated-changes.log" -Encoding utf8 -Append }
}
function Test-Prerequisites {
    Assert-Idle
    $report.revision = (git rev-parse HEAD)
    if ($LASTEXITCODE -ne 0 -or $report.revision -notmatch '^[a-f0-9]{40}$') { throw 'Cannot identify Git revision.' }
    $branch = git branch --show-current
    if ($branch -notin 'integrate/story-to-build','quality/photoreal') {
        throw 'Use integrate/story-to-build or the Lenovo quality/photoreal checkout.'
    }
    Restore-Unselected
    Assert-SourceClean

    $gpu = @(Get-CimInstance Win32_VideoController)
    $screen = $gpu | Where-Object { $_.CurrentHorizontalResolution } | Select-Object -First 1
    $report.hardware = [ordered]@{
        cpu = ((Get-CimInstance Win32_Processor).Name -join ', ')
        ramGB = [Math]::Round((Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory / 1GB, 1)
        gpu = ($gpu.Name -join ', '); driver = ($gpu.DriverVersion -join ', ')
        resolution = $(if ($screen) { "$($screen.CurrentHorizontalResolution)x$($screen.CurrentVerticalResolution)" })
        power = (powercfg.exe /getactivescheme | Out-String).Trim()
    }
    $report.node = (node --version)
    if ($LASTEXITCODE -ne 0 -or $report.node -notmatch '^v24\.') { throw 'Install Node 24.' }
    if (Get-Command dotnet -ErrorAction SilentlyContinue) {
        $report.dotnet = (dotnet --version)
        $report.net8 = [bool](dotnet --list-runtimes | Select-String '^Microsoft.NETCore.App 8\.')
    }
    if (!$report.net8) { Write-Warning '.NET 8 runtime missing. The separate engine-free suites require it.' }
    $report.lfs = (git lfs version)
    if ($LASTEXITCODE -ne 0) { throw 'Git LFS is required.' }
    $objects = (git lfs ls-files --json | Out-String | ConvertFrom-Json).files
    if ($LASTEXITCODE -ne 0 -or !$objects) { throw 'Missing Git LFS inventory.' }
    if (@($objects | Where-Object { !$_.checkout }).Count) {
        git lfs pull
        if ($LASTEXITCODE -ne 0) { throw 'Git LFS pull failed.' }
    }
    foreach ($file in $objects) {
        if ((Get-FileHash -LiteralPath $file.name -Algorithm SHA256).Hash -ne $file.oid) {
            throw "LFS verification failed for $($file.name)"
        }
    }
    $report.lfsCount = $objects.Count
    if (!(Test-Path 'node_modules/sharp/package.json')) {
        if (Test-Path node_modules) { throw 'Incomplete Node dependencies. Preserve any edits before npm ci.' }
        npm.cmd ci --no-audit --no-fund
        if ($LASTEXITCODE -ne 0) { throw 'npm ci failed.' }
    }
    npm.cmd ls --depth=0 | Out-File -FilePath "$logs/packages.log"
    if ($LASTEXITCODE -ne 0) { throw 'Check the top-level packages in packages.log.' }
    if ($FFmpegPath) {
        $previous['FFMPEG_PATH'] = $env:FFMPEG_PATH
        $env:FFMPEG_PATH = (Resolve-Path -LiteralPath $FFmpegPath).Path
        $probe = Join-Path (Split-Path $env:FFMPEG_PATH) 'ffprobe.exe'
        if (!$env:FFPROBE_PATH -and (Test-Path $probe)) {
            $previous['FFPROBE_PATH'] = $null
            $env:FFPROBE_PATH = $probe
        }
    } elseif ($env:FFMPEG_PATH) { $script:FFmpegPath = $env:FFMPEG_PATH }
    $version = (Get-Content "$project/ProjectSettings/ProjectVersion.txt" -First 1).Split(':')[1].Trim()
    $render = (Get-Content "$project/Packages/manifest.json" -Raw | ConvertFrom-Json).dependencies.'com.unity.render-pipelines.universal'
    if ($version -ne $pin -or $render -ne '17.6.0') { throw 'Unexpected Unity or URP version.' }
    if (!$EditorPath) { $script:EditorPath = Join-Path $env:ProgramFiles "Unity/Hub/Editor/$pin/Editor/Unity.exe" }
    $script:EditorPath = (Resolve-Path -LiteralPath $EditorPath).Path
    $editorVersion = (Get-Item -LiteralPath $EditorPath).VersionInfo.ProductVersion
    if ($editorVersion -notlike "$pin*") {
        $editorVersion = (& $EditorPath -version | Out-String).Trim()
        if ($editorVersion -notlike "$pin*") { throw "Cannot verify Unity $pin." }
    }
    $engines = Join-Path (Split-Path $EditorPath) 'Data/PlaybackEngines'
    $report.StandaloneWindows64 = Test-Path "$engines/WindowsStandaloneSupport" -PathType Container
    $report.WebGL = Test-Path "$engines/WebGLSupport" -PathType Container
    if (!$report.StandaloneWindows64 -and !$report.WebGL) { throw 'Missing both Windows and Web build support.' }
    # Import, compile and acquire a license using the project itself. Never handle credentials.
    Assert-Idle
    $log = Join-Path $logs 'import.log'
    $params = '-batchmode -nographics -quit -projectPath "' + $project + '" -logFile "' + $log + '"'
    $proc = Start-Process -FilePath $EditorPath -ArgumentList $params -WindowStyle Hidden -PassThru
    $proc.WaitForExit()
    $proc.Refresh()
    if ($proc.ExitCode -ne 0 -or !(Test-Path $log) -or !(Select-String -LiteralPath $log -SimpleMatch $pin -Quiet)) {
        throw "Unity import failed. Inspect licensing, packages and compiler messages in $log"
    }
}

# Archive new XML even when a child runner throws. Count cases from that file only.
function Import-Cases($row, $directory, $pattern, $since, $filter = '*') {
    $files = @(Get-ChildItem "$art/$directory" -File -Filter $pattern -ErrorAction SilentlyContinue |
        Where-Object { $_.LastWriteTimeUtc -ge $since })
    if ($files.Count -ne 1) { throw "Expected one fresh $pattern file." }
    $name = "$($row.id)-$($row.target)-$directory.xml"
    $path = Join-Path $xmlDir $name
    Copy-Item -LiteralPath $files[0].FullName -Destination $path
    $row.logs += "TestResults/$runId/$name"
    [xml]$xml = Get-Content -Raw -Encoding UTF8 -LiteralPath $path
    $cases = @($xml.SelectNodes('//test-case') | Where-Object { $_.fullname -like $filter })
    if (!$cases.Count) { throw "No cases found for $filter" }
    $row.total += $cases.Count
    $row.passed += @($cases | Where-Object { $_.result -eq 'Passed' }).Count
    if ($xml.'test-run'.result -ne 'Passed' -or $row.total -ne $row.passed) { throw "Check failed cases in $path" }
}
function Save-Build($row, $output, $since) {
    $web = $row.target -eq 'WebGL'
    $dir = if ($web) { "$project/Builds/$output" } else { Split-Path "$project/Builds/$output" }
    $receipt = if ($row.id -eq 'TownDrive') { "$dir/town-drive-build-receipt.json" } else { "$dir/build-receipt.json" }
    $info = Get-Content -Raw -LiteralPath $receipt | ConvertFrom-Json
    if ((Get-Item $receipt).LastWriteTimeUtc -lt $since -or $info.result -ne 'Succeeded' -or
        $info.target -ne $row.target -or $info.unityVersion -ne $pin -or $info.bytes -le 0 -or $info.output -ne "Builds/$output") {
        throw "Stale or mismatched receipt for $output"
    }
    if ($web) {
        if (!(Get-Item "$dir/index.html").Length -or !(Get-ChildItem "$dir/Build" -File -Filter '*.wasm*' | Where-Object { $_.Length })) {
            throw 'Incomplete Unity Web player.'
        }
    } else {
        $stem = [IO.Path]::GetFileNameWithoutExtension($output)
        foreach ($file in "$stem.exe","$($stem)_Data/globalgamemanagers",'UnityPlayer.dll') {
            if (!(Get-Item "$dir/$file").Length) { throw "Incomplete Windows player for $output" }
        }
    }
    $row.receipt = "BuildReceipts/$runId/$($row.id)-$($row.target).json"
    Copy-Item -LiteralPath $receipt -Destination (Join-Path $review $row.receipt)
    $row.buildId = (Get-FileHash $receipt -Algorithm SHA256).Hash.ToLowerInvariant()
    $row.build = 'BUILT'
}

function Invoke-RecordLauncher($log) {
    $launcher = Join-Path $root 'Record Space Dragon.cmd'
    if (!(Test-Path -LiteralPath $launcher -PathType Leaf)) { throw 'Missing Record Space Dragon.cmd.' }
    $recordArgs = @('-EditorPath', $EditorPath)
    if ($FFmpegPath) { $recordArgs += @('-FFmpegPath', $FFmpegPath) }
    $wasUnattended = $env:SD_PHASE0_UNATTENDED
    $savedPreference = $ErrorActionPreference
    $code = $null
    try {
        $env:SD_PHASE0_UNATTENDED = '1'
        # -Movie and -Smoke come from Record itself. Give the .cmd error pause
        # a closed input pipe. PowerShell 5.1 treats native stderr as ErrorRecords.
        $ErrorActionPreference = 'Continue'
        '' | & $launcher @recordArgs 2>&1 | Tee-Object -FilePath $log -ErrorAction Stop
        $code = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $savedPreference
        $env:SD_PHASE0_UNATTENDED = $wasUnattended
    }
    if ($null -eq $code -or $code -ne 0) { throw "Record Space Dragon.cmd failed ($code). See $log" }
}

function Invoke-FrontDoor {
    $row = $report.frontDoor
    $stage = 'build'
    $row.logs += "Logs/$runId/FrontDoor.log"
    $row.logs += "Logs/$runId/FrontDoor-editor.log"
    $log = Join-Path $logs 'FrontDoor.log'
    Write-Host 'Building Space Dragon Story and rehearsing three launches.'
    try {
        Assert-Idle
        if (!$report.StandaloneWindows64) { throw 'Windows module missing.' }
        $since = [DateTime]::UtcNow
        & "$root/tools/unity/run-front-door.ps1" -EditorPath $EditorPath -Log "$logs/FrontDoor-editor.log" *>&1 | Tee-Object -FilePath $log
        Save-Build $row 'FrontDoorWindows/SpaceDragonStory.exe' $since
        $stage = 'rehearsal'
        Assert-Idle
        & node tools/phase0/front-door.mjs $runId *>&1 | Tee-Object -FilePath $log -Append
        if ($LASTEXITCODE -ne 0) { throw 'Story rehearsal did not finish all three launches.' }
        foreach ($step in 1,2,3) { $row.logs += "Logs/$runId/FrontDoor/$step.log" }
        $row.rehearsal = 'PASS'
    } catch {
        $row.error = "$stage did not complete"
        if ($stage -eq 'build') { $row.build = 'FAILED' } else { $row.rehearsal = 'FAILED' }
        "$_ $($_.ScriptStackTrace)" | Out-File -FilePath $log -Append
        Write-Warning "FrontDoor $($row.error). See $log"
    } finally { Save-Summary }
}

function Invoke-Entry($row, $wrapper, $output, $prefix = '', $cases = '*') {
    $stage = 'setup'
    $started = [DateTime]::UtcNow
    $runner = "$root/tools/unity/$wrapper.ps1"
    $log = "$logs/$($row.id)-$($row.target).log"
    $row.logs += "Logs/$runId/$($row.id)-$($row.target).log"
    $web = $row.target -eq 'WebGL'
    Write-Host "Checking $($row.id) $($row.target)"
    try {
        if ($row.id -eq 'TownDrive') {
            $stage = 'build, tests and 17-view movie'
            if (!$report.StandaloneWindows64) { throw 'Windows module missing.' }
            Assert-Idle
            try {
                if ($UseRecordLauncher) {
                    $report.townLauncher = 'Record Space Dragon.cmd'
                    Invoke-RecordLauncher $log
                } else {
                    $report.townLauncher = 'run-town-journey.ps1 -Movie'
                    & $runner -Movie -EditorPath $EditorPath -FFmpegPath $FFmpegPath *>&1 | Tee-Object -FilePath $log
                }
            } finally {
                Save-Build $row $output $started
                Import-Cases $row 'unity-town-drive' 'editmode-results-*.xml' $started
                $inventory = & "$root/tools/unity/Get-TownDriveCases.ps1"
                if ($row.total -ne $inventory.editMode) { throw "Town Drive requires $($inventory.editMode) EditMode checks. $($row.total) ran." }
                Import-Cases $row 'unity-town-drive-scene' 'scene-tests-*.xml' $started
            }
            if ($row.total -ne $inventory.total) { throw "Town Drive requires $($inventory.editMode) EditMode and $($inventory.scene) scene checks. $($row.total) ran." }
            $stage = 'movie assembly'
            $takes = @(Get-ChildItem "$art/unity-town-journey" -Directory | Where-Object { $_.CreationTimeUtc -ge $started })
            if ($takes.Count -ne 1) { throw 'Expected one new Town Drive rehearsal.' }
            $report.townRehearsal = "artifacts/unity-town-journey/$($takes[0].Name)"
            if (Test-Path "$review/Videos/02-Town-Drive.mp4") { throw 'Preserving the prior take. Join this run separately.' }
            & node tools/phase0/media.mjs town $report.townRehearsal *>&1 | Tee-Object -FilePath $log -Append
            if ($LASTEXITCODE -ne 0) { throw 'Movie assembly failed.' }
            return
        } else {
            Assert-Idle
            & $runner -Action ($prefix + 'setup') -EditorPath $EditorPath *>&1 | Tee-Object -FilePath $log
            $stage = 'EditMode'
            Assert-Idle
            $since = [DateTime]::UtcNow
            try {
                & $runner -Action test -EditorPath $EditorPath *>&1 | Tee-Object -FilePath $log -Append
            } finally {
                switch ($wrapper) {
                    'run'            { Import-Cases $row unity 'editmode-results-*.xml' $since }
                    'run-playground' { Import-Cases $row unity 'playground-editmode-*.xml' $since $cases }
                    'run-dogfight'   { Import-Cases $row unity 'dogfight-editmode-*.xml' $since }
                    'run-launch'     { Import-Cases $row unity-launch 'editmode-results-*.xml' $since 'SpaceDragon.LaunchLab.Tests.*' }
                }
            }
            $stage = 'build support'
            if (!$report[$row.target]) { throw "$($row.target) module missing." }
            $stage = 'build'
            Assert-Idle
            $action = if ($web) { 'web' } else { $prefix + 'windows' }
            $started = [DateTime]::UtcNow
            & $runner -Action $action -EditorPath $EditorPath *>&1 | Tee-Object -FilePath $log -Append
        }
        $stage = 'build validation'
        Save-Build $row $output $started
    } catch {
        $row.error = "$stage did not complete"
        if ($stage -like 'build*' -and $stage -ne 'build support' -and $row.build -ne 'BUILT') { $row.build = 'FAILED' }
        "$_ $($_.ScriptStackTrace)" | Out-File -FilePath $log -Append
        Write-Warning "$($row.id) $($row.error). See $log"
    } finally { Save-Summary }
}

$previous = @{}
Push-Location $root
try {
    try { $locked = $gate.WaitOne(0) } catch [Threading.AbandonedMutexException] { $locked = $true }
    if (!$locked) { throw 'Another Phase 0 review is running.' }
    Assert-Idle
    foreach ($path in $logs,$xmlDir,$receipts,"$review/Videos","$review/Highlights","$review/Screenshots","$review/Performance") {
        New-Item -ItemType Directory -Path $path -Force | Out-Null
    }
    try {
        Test-Prerequisites
        $report.preflight = 'PASS'
    } catch {
        $report.preflight = 'FAILED'
        $report.blocker = $_.Exception.Message
        "$_ $($_.ScriptStackTrace)" | Out-File "$logs/preflight.log"
        # A failed retry must not replace evidence from a successful preflight.
        Save-Summary -ArchiveOnly:(Test-Path -LiteralPath $summary -PathType Leaf)
        Write-Warning "Failed preflight archived under $receipts. See $logs/preflight.log"
        throw
    }
    Save-Summary
    $started = [DateTime]::UtcNow
    if ('Dogfight' -in $selected -or 'FrontDoor' -in $selected) {
        foreach ($key in 'ASSET','TEXTURES','MECHANICAL','SKINNING') {
            $var = 'SPACE_DRAGON_DOGFIGHT_' + $key
            $previous[$var] = [Environment]::GetEnvironmentVariable($var)
            [Environment]::SetEnvironmentVariable($var, $null)
        }
        $env:SPACE_DRAGON_DOGFIGHT_ASSET = 'oscar-v001'
        $env:SPACE_DRAGON_DOGFIGHT_TEXTURES = 'bc7'
    }
    if ('FrontDoor' -in $selected) { Invoke-FrontDoor }
    if ('FirstContact' -in $selected) { Invoke-Entry $entries.FirstContact run Windows/SpaceDragon.exe }
    if ('TownDrive' -in $selected) { Invoke-Entry $entries.TownDrive run-town-journey TownDriveWindows/TownDrive.exe }
    if ('LukePlayground' -in $selected) {
        Invoke-Entry $entries.LukePlayground run-playground Playground/Windows/LukePlayground.exe '' '*.PlaygroundCoreTests.*'
    }
    if ('LukeArena' -in $selected) {
        Invoke-Entry $entries.LukeArena run-playground Arena/Windows/LukeArena.exe 'arena-' '*.ArenaCoreTests.*'
    }
    if ('RelayRun' -in $selected) {
        Invoke-Entry $entries.RelayRun run-playground RelayRun/Windows/RelayRun.exe 'relay-' '*.RelayRunTests.*'
    }
    if ('Dogfight' -in $selected) {
        Invoke-Entry $entries.Dogfight run-dogfight DogfightWindows/SpaceDragonDogfight.exe
        Invoke-Entry $entries.Dogfight.web run-dogfight DogfightWeb
    }
    if ('LaunchLab' -in $selected) {
        Invoke-Entry $entries.LaunchLab run-launch LaunchWindows/SpaceDragonLaunch.exe
        # One shared player. The additive orbit scene has no separate suite.
        foreach ($key in 'build','receipt','buildId','error','logs') { $entries.OrbitLab[$key] = $entries.LaunchLab[$key] }
    }
    Save-Summary
    foreach ($dir in 'unity','unity-launch','unity-town-drive','unity-town-drive-scene') {
        Get-ChildItem "$art/$dir" -File -Filter '*.log' -ErrorAction SilentlyContinue |
            Where-Object { $_.LastWriteTimeUtc -ge $started } |
            ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination "$logs/$dir-$($_.Name)" }
    }
    foreach ($file in Get-ChildItem "$project/Builds" -File -Filter '*.json' -ErrorAction SilentlyContinue) {
        if ($file.LastWriteTimeUtc -ge $started) { Copy-Item -LiteralPath $file.FullName -Destination $receipts }
    }
    & node tools/phase0/review.mjs
    if ($LASTEXITCODE -ne 0) { throw 'Dashboard generation failed.' }
    if (('FrontDoor' -in $selected -and $report.frontDoor.error) -or
        ('Dogfight' -in $selected -and $entries.Dogfight.web.error) -or
        @($entries.Values | Where-Object { $_.id -in $selected -and $_.error }).Count) {
        throw "Some operations did not complete. Inspect $summary"
    }
} finally {
    foreach ($var in $previous.Keys) { [Environment]::SetEnvironmentVariable($var, $previous[$var]) }
    if ($locked) { $gate.ReleaseMutex() }
    $gate.Dispose()
    Pop-Location
}
