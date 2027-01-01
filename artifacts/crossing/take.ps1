param([Parameter(Mandatory=$true)][string]$take)
$ErrorActionPreference='Stop'
$p=$PSScriptRoot
$book='C:/Projects/sd-phase0/artifacts/lenovo-dec28/ACTIVE-UNITY.md'
$m=[Threading.Mutex]::new($false,'Local\SpaceDragonPhase0')
$got=$false
try {
    try { $got=$m.WaitOne(0) } catch [Threading.AbandonedMutexException] { $got=$true }
    if (!$got) {throw 'Busy'}
    if ((Get-Process Unity,SpaceDragon,SpaceDragonDogfight,SpaceDragonStory,Ensemble -ErrorAction SilentlyContinue)){throw 'conflict'}
    Add-Content $book "$(Get-Date -Format 'HH:mm:ss') ET. CROSSING holds the player to film a private copy of LIFELIKE."
    if ($take -notmatch '^[A-Za-z0-9]+$' -or (Test-Path "$p/$take")){throw 'invalid take'}
    if ((Get-FileHash "$p/SpaceDragon.Crossing.dll").Hash -ne (Get-FileHash "$p/Player/SpaceDragonStory_Data/Managed/SpaceDragon.Crossing.dll").Hash) {throw "observer mismatch"}
    python -B -u "$p/record.py" $take
    if ($LASTEXITCODE){throw 'record'}
} finally {
    if($got){
      Add-Content $book "$(Get-Date -Format 'HH:mm:ss') ET. CROSSING player exited. Returning the slot to LIFELIKE."
      $m.ReleaseMutex()
    }
    $m.Dispose()
}
