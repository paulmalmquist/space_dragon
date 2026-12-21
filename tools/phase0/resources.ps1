# Optional low-rate process telemetry. Read only the specific game PID, never a desktop.
param([Parameter(Mandatory)][int]$PlayerId)
$ErrorActionPreference = 'Stop'
$player = Get-Process -Id $PlayerId
$gpu = @()
$memory = 0
$watch = [Diagnostics.Stopwatch]::StartNew()
$available = $true
while (!$player.HasExited) {
    $player.Refresh()
    try { $memory = [Math]::Max([long]$memory, [long]$player.PeakWorkingSet64) } catch { break }
    if ($available) {
        try {
            $engines = @(Get-CimInstance Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine -Filter "Name LIKE 'pid_$($PlayerId)_luid_%engtype_3D'" |
                Where-Object { $_.Name.StartsWith("pid_$($PlayerId)_luid_") -and $_.UtilizationPercentage -le 100 })
            if ($engines.Count) {
                $gpu += [ordered]@{seconds=$watch.Elapsed.TotalSeconds; percent=($engines.UtilizationPercentage | Measure-Object -Maximum).Maximum}
            }
        } catch { $available = $false }
    }
    if ($player.WaitForExit(2000)) { break }
}
[ordered]@{
    memoryMiB = $(if ($memory -gt 0) { $memory / 1MB } else { $null })
    gpu3DPercent = $(if ($gpu.Count -gt 1) { ($gpu | ForEach-Object { $_.percent } | Measure-Object -Average).Average } else { $null })
    gpuSamples = $gpu
} | ConvertTo-Json -Depth 4 -Compress
