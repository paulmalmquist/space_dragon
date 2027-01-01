[CmdletBinding()]
param([string]$PlayerDir = (Join-Path $PSScriptRoot '../../../artifacts/oscar/voice'))
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
$speech = Join-Path $env:WINDIR 'Microsoft.NET/assembly/GAC_MSIL/System.Speech/v4.0_4.0.0.0__31bf3856ad364e35/System.Speech.dll'
if (!(Test-Path -LiteralPath $compiler) -or !(Test-Path -LiteralPath $speech)) {
    throw 'The offline Windows voice helper requires Windows .NET Framework 4.8 with System.Speech.'
}
if (!(Test-Path -LiteralPath $PlayerDir)) { New-Item -ItemType Directory -Path $PlayerDir | Out-Null }
$dir = (Resolve-Path -LiteralPath $PlayerDir).Path
$destination = Join-Path $dir 'OscarSpeech.exe'
$staging = Join-Path $dir ("OscarSpeech-" + [guid]::NewGuid().ToString('N') + '.exe')
& $compiler /nologo /platform:x64 /target:exe /warnaserror+ /optimize+ "/reference:$speech" "/out:$staging" (Join-Path $PSScriptRoot 'OscarSpeech.cs')
if ($LASTEXITCODE -ne 0) { throw 'Speech helper compilation failed.' }
# Replace the directory entry so updating a private review copy cannot change a linked master.
if ([IO.File]::Exists($destination)) { [IO.File]::Replace($staging, $destination, [System.Management.Automation.Language.NullString]::Value) }
else { [IO.File]::Move($staging, $destination) }
Write-Output $destination
