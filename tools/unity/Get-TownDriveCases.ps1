# Windows PowerShell 5.1. Count the Town Drive test cases from their sources.
# Every [Test] or [TestCase(...)] is one case in the Editor. The expected inventory now
# grows with the tests, and an assembly that fails to load still comes up short.
param([string]$Folder = (Join-Path $PSScriptRoot '../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Tests'))
$ErrorActionPreference = 'Stop'
$classes = @(Get-ChildItem -LiteralPath $Folder -Recurse -File -Filter '*Tests.cs' | Sort-Object FullName | ForEach-Object {
  $source = [IO.File]::ReadAllText($_.FullName)
  [pscustomobject]@{
    name = $_.BaseName
    scene = $_.Directory.Name -eq 'Scene'
    cases = [regex]::Matches($source, '\[(?:Test|TestCase)\b').Count
  }
})
$editMode = 0
$scene = 0
foreach ($class in $classes) {
  if ($class.cases -lt 1) { throw "No test cases found in $($class.name).cs" }
  if ($class.scene) { $scene += $class.cases } else { $editMode += $class.cases }
}
if (!$editMode -or !$scene) { throw "Town Drive test sources are missing from $Folder" }
[pscustomobject]@{ classes = $classes; editMode = $editMode; scene = $scene; total = $editMode + $scene }
