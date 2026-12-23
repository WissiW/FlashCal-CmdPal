# Checks the FlashCal engine that goes into the package.
#   1. FileVersion equals the release tag (v2.0.11 -> 2.0.11).
#   2. The exe targets the expected CPU (x64 or arm64).
#   3. Unless -NoRun: --cmdpal-json answers the v1 contract and --cmdpal-join refuses an unknown id
#      with exit 2. Both run against an empty, throwaway LOCALAPPDATA, so the check never reads
#      real calendar data and always expects the "empty" state.
# Any failure throws, which fails the CI step.
param(
    [Parameter(Mandatory)] [string] $Exe,
    [Parameter(Mandatory)] [string] $Tag,
    [Parameter(Mandatory)] [ValidateSet('x64', 'arm64')] [string] $Arch,
    [switch] $NoRun
)
$ErrorActionPreference = 'Stop'

if (-not (Test-Path $Exe)) { throw "Engine not found: $Exe" }
$Exe = (Resolve-Path $Exe).Path

# 1. Version
$want = [version]($Tag.TrimStart('v'))
$vi = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($Exe)
$got = [version]::new($vi.FileMajorPart, $vi.FileMinorPart, $vi.FileBuildPart)
if ($got -ne $want) { throw "FileVersion is $($vi.FileVersion), expected $want (tag $Tag)" }
Write-Host "FileVersion $($vi.FileVersion) matches $Tag"

# 2. CPU of the PE image
$bytes = [System.IO.File]::ReadAllBytes($Exe)
$pe = [BitConverter]::ToInt32($bytes, 0x3C)
$machine = [BitConverter]::ToUInt16($bytes, $pe + 4)
$wantMachine = if ($Arch -eq 'arm64') { 0xAA64 } else { 0x8664 }
if ($machine -ne $wantMachine) { throw ('Machine type 0x{0:X4}, expected 0x{1:X4} ({2})' -f $machine, $wantMachine, $Arch) }
Write-Host "Machine type matches $Arch"

if ($NoRun) { Write-Host 'Run checks skipped (-NoRun): this host cannot run the image.'; return }

function Invoke-Engine([string[]] $EngineArgs, [string] $DataDir) {
    $psi = [System.Diagnostics.ProcessStartInfo]::new($Exe)
    foreach ($a in $EngineArgs) { $psi.ArgumentList.Add($a) }
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $psi.Environment['LOCALAPPDATA'] = $DataDir
    $p = [System.Diagnostics.Process]::Start($psi)
    $out = $p.StandardOutput.ReadToEndAsync()
    if (-not $p.WaitForExit(20000)) { $p.Kill($true); throw "FlashCal $($EngineArgs -join ' ') did not exit within 20 s" }
    [pscustomobject]@{ Code = $p.ExitCode; Out = $out.GetAwaiter().GetResult().Trim() }
}

$data = Join-Path ([System.IO.Path]::GetTempPath()) ("flashcal-smoke-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $data | Out-Null
try {
    # 3a. --cmdpal-json
    $r = Invoke-Engine @('--cmdpal-json') $data
    if ($r.Code -ne 0) { throw "--cmdpal-json exit $($r.Code), expected 0" }
    try { $j = $r.Out | ConvertFrom-Json } catch { throw "--cmdpal-json did not print JSON: $($r.Out)" }
    if ($j.schemaVersion -ne 1) { throw "schemaVersion $($j.schemaVersion), expected 1" }
    if ($j.syncStatus -notin 'ok', 'stale', 'failed', 'empty', 'unknown') { throw "Unknown syncStatus '$($j.syncStatus)'" }
    foreach ($k in 'freeSlotsText', 'freeSlotsRefusalReason', 'staleReason') {
        if ($j.$k -isnot [string]) { throw "$k is not a string" }
    }
    if ($j.PSObject.Properties.Name -notcontains 'events') { throw 'events is missing' }
    if (@($j.events).Count -ne 0) { throw 'An empty profile must list no events' }
    # A clean profile has no data: the engine must say so and refuse free time.
    if ($j.syncStatus -ne 'empty') { throw "syncStatus '$($j.syncStatus)' on an empty profile, expected 'empty'" }
    if ($j.freeSlotsText -ne '' -or $j.freeSlotsRefusalReason -eq '') { throw 'An empty profile must refuse free slots with a reason' }
    Write-Host "--cmdpal-json ok: syncStatus=$($j.syncStatus), refusal given"

    # 3b. --cmdpal-join with an id the engine does not know
    $r = Invoke-Engine @('--cmdpal-join', 'smoke-unknown-id') $data
    if ($r.Code -ne 2) { throw "--cmdpal-join unknown id exit $($r.Code), expected 2" }
    Write-Host "--cmdpal-join unknown id refused (exit 2)"

    $left = @(Get-ChildItem $data -Recurse -File)
    if ($left.Count -ne 0) { throw "The read-only contract wrote $($left.Count) file(s)" }
    Write-Host 'Contract wrote nothing'
}
finally {
    Remove-Item $data -Recurse -Force -ErrorAction SilentlyContinue
}
Write-Host "Engine smoke passed: $Exe"
