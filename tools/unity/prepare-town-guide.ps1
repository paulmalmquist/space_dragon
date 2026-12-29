# Generate just the short original cues for this local Windows player.
# No network, recordings, voice cloning, external services or voice data files.
$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSEdition -eq 'Core') {
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $PSCommandPath
    if ($LASTEXITCODE -ne 0) { throw 'Could not prepare local Windows navigation audio.' }
    return
}
Add-Type -AssemblyName System.Speech
$lines = [ordered]@{
    hall = 'Hold W to walk to the door.'
    door = 'Press Space to open the door.'
    van = 'Press Space to climb in.'
    pedal = 'Lift your foot. Press W again to drive.'
    court = 'Full stop. Release W, then press again.'
    grocery = 'First stop, the grocery store.'
    garden = 'Next, the garden center. We need soil.'
    girls = 'Time to pick up the girls from school.'
    boy = "Now to Luke's school."
    return = "Everyone's buckled. Let's head home."
    buckle = 'Press Space when the buckle glows.'
    home = 'We made it home. Here we are.'
    jump = 'Press Enter to skip ahead, or keep driving.'
}
$dir = Join-Path $PSScriptRoot '../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/Resources'
[void][System.IO.Directory]::CreateDirectory($dir)
$voice = New-Object System.Speech.Synthesis.SpeechSynthesizer
$format = New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo(22050, 'Sixteen', 'Mono')
$data = New-Object System.IO.MemoryStream
$writer = New-Object System.IO.BinaryWriter($data)
try {
    $voice.SelectVoiceByHints('Female','Adult',0,[System.Globalization.CultureInfo]::GetCultureInfo('en-US'))
    foreach ($key in $lines.Keys) {
        $take = New-Object System.IO.MemoryStream
        try {
            $voice.SetOutputToAudioStream($take, $format)
            $voice.Speak($lines[$key])
            $voice.SetOutputToNull()
            $samples = $take.ToArray()
            if ($samples.Length -lt 4000 -or ($samples.Length % 2)) { throw "Bad cue $key" }
            $writer.Write([string]$key)
            $writer.Write([int]$samples.Length)
            $writer.Write([byte[]]$samples)
        } finally { $take.Dispose() }
    }
    $writer.Flush()
    [System.IO.File]::WriteAllBytes((Join-Path $dir 'TownDriveGuide.bytes'), $data.ToArray())
    Write-Host "Prepared $($lines.Count) local guidance cues ($($data.Length) bytes)."
} finally {
    $voice.Dispose()
    $writer.Dispose()
    $data.Dispose()
}
