[CmdletBinding()]
param(
    [ValidateSet('Install','Start','Stop','Status','Shortcut')]
    [string]$Action = 'Install',
    [string]$Viewer = (Join-Path $env:USERPROFILE 'Downloads\Space Dragon Asset Review\Family.html'),
    [string]$ShortcutDirectory = [Environment]::GetFolderPath('DesktopDirectory'),
    [string]$StateDirectory = (Join-Path $env:LOCALAPPDATA 'SpaceDragon\FamilyPortal')
)
# Install creates a direct Edge shortcut and starts an on-demand loopback viewer.
# Shortcut alone does not use Python. Start does not change the Desktop.
# Neither action changes the HTML file association or launches a visible window.
$ErrorActionPreference = 'Stop'
$StateDirectory = [IO.Path]::GetFullPath($StateDirectory)
$StateFile = Join-Path $StateDirectory 'session.json'

function Read-FamilySession {
    if (-not [IO.File]::Exists($StateFile)) { return }
    try {
        $record = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText($StateFile))
        if ($record.url -cnotmatch '^http://127\.0\.0\.1:[0-9]{1,5}/[a-zA-Z0-9_-]{32}/$' -or
            $record.tag -cnotmatch '^[a-f0-9]{32}$') { return }
        $check = [Net.HttpWebRequest]::Create($record.url)
        $check.Proxy = $null
        $check.Method = 'HEAD'
        $check.AllowAutoRedirect = $false
        $check.Timeout = 1500
        $response = $check.GetResponse()
        try {
            if ([int]$response.StatusCode -eq 200 -and $response.ContentType -like 'text/html*') {
                return $record
            }
        } finally { $response.Dispose() }
    } catch { return }
}

function Install-FamilyShortcut {
    $Edge = $null
    foreach ($dir in @(${env:ProgramFiles(x86)},$env:ProgramFiles,$env:LOCALAPPDATA)) {
        if ($dir) {
            $candidate = Join-Path $dir 'Microsoft\Edge\Application\msedge.exe'
            if ([IO.File]::Exists($candidate)) { $Edge = $candidate; break }
        }
    }
    if (-not $Edge) { throw 'Microsoft Edge was not found.' }
    $folder = Get-Item -LiteralPath $ShortcutDirectory
    if (-not $folder.PSIsContainer) { throw 'Shortcut folder is unavailable.' }
    $link = Join-Path $folder.FullName 'Space Dragon Family 3D.lnk'
    $argsText = '--app=' + ([Uri]::new($Viewer)).AbsoluteUri
    $description = 'Space Dragon Family 3D - local model viewer in Microsoft Edge'
    $shell = New-Object -ComObject 'WScript.Shell'
    if (Test-Path -LiteralPath $link) {
        if ((Get-Item -LiteralPath $link).Attributes -band [IO.FileAttributes]::ReparsePoint) {
            throw 'An existing link points outside the shortcut folder.'
        }
        $old = $shell.CreateShortcut($link)
        if ($old.TargetPath -eq $Edge -and $old.Arguments -ceq $argsText) { return $link }
        if ($old.Description -ne $description) {
            throw "An unrelated shortcut already exists at $link. It was left unchanged."
        }
    }
    $shortcut = $shell.CreateShortcut($link)
    $shortcut.TargetPath = $Edge
    $shortcut.Arguments = $argsText
    $shortcut.WorkingDirectory = [IO.Path]::GetDirectoryName($Viewer)
    $shortcut.Description = $description
    $shortcut.IconLocation = "$Edge,0"
    $shortcut.WindowStyle = 1
    $shortcut.Save()
    $saved = $shell.CreateShortcut($link)
    if ($saved.TargetPath -ne $Edge -or $saved.Arguments -cne $argsText) {
        throw 'The saved Edge shortcut did not pass verification.'
    }
    return $link
}

if ($Action -in @('Stop','Status')) {
    $session = Read-FamilySession
    if (-not $session) { Write-Output 'No local family viewer is running.'; return }
    if ($Action -eq 'Status') { Write-Output $session.url; return }
    # Never kill a process by PID. The active helper alone checks this sentinel.
    $stop = Join-Path $StateDirectory ('stop-' + $session.tag)
    [IO.File]::Open($stop,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write).Dispose()
    for ($i=0; $i -lt 35; $i++) {
        Start-Sleep -Milliseconds 100
        if (-not [IO.File]::Exists($StateFile)) {
            Write-Output 'Local family viewer stopped.'
            return
        }
    }
    throw 'The local family viewer did not confirm shutdown.'
}
$item = Get-Item -LiteralPath $Viewer
if ($item.PSIsContainer -or $item.Name -cne 'Family.html') { throw 'Expected Family.html.' }
$Viewer = $item.FullName
if ($Action -in @('Install','Shortcut')) {
    $shortcutPath = Install-FamilyShortcut
    Write-Output "Shortcut saved at $shortcutPath"
    if ($Action -eq 'Shortcut') { return }
}
$session = Read-FamilySession
if ($session) {
    if ($session.viewer -ne $Viewer) { throw 'A different family viewer is running. Stop it first.' }
    Write-Output $session.url
    return
}
$helper = (Get-Item -LiteralPath (Join-Path $PSScriptRoot 'family_portal.py')).FullName
$python = (Get-Command pythonw.exe -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
[void][IO.Directory]::CreateDirectory($StateDirectory)
$arguments = '-I -B -X utf8 "' + $helper + '" "' + $Viewer + '" "' + $StateDirectory + '"'
$worker = Start-Process -FilePath $python -ArgumentList $arguments -WindowStyle Hidden -PassThru -WorkingDirectory $StateDirectory
for ($i=0; $i -lt 80; $i++) {
    Start-Sleep -Milliseconds 125
    $session = Read-FamilySession
    if ($session -and $session.viewer -eq $Viewer) { Write-Output $session.url; return }
    if ($worker.HasExited) { break }
}
throw 'The local viewer could not start. Verify the 22 regular model scripts, Family.html and Python 3.10 or newer.'
