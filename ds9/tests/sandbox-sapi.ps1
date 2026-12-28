# Host side: starts Windows Sandbox with a build (folder with espeak_sapi.dll
# and espeak-data), registers the x64 SAPI5 voice inside and speaks the test
# file through it. Results go to <OutDir>. Nothing is installed on the host.
param(
    [Parameter(Mandatory)] [string] $Dist,
    [Parameter(Mandatory)] [string] $OutDir,
    [int] $TimeoutSeconds = 240,
    # Optional: another engine DLL (e.g. the trace build) used instead of dist\espeak_sapi.dll
    [string] $EngineDll = ''
)
$ErrorActionPreference = 'Stop'
if (Get-Process WindowsSandboxRemoteSession -ErrorAction SilentlyContinue) { Write-Output 'A Sandbox is already open; close it first.'; exit 2 }
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$work = Join-Path $env:TEMP 'ds9-sandbox'
if (Test-Path $work) { Remove-Item -Recurse -Force $work }
$in = Join-Path $work 'in'
New-Item -ItemType Directory -Force $in | Out-Null
Copy-Item -Recurse $Dist (Join-Path $in 'dist')
if ($EngineDll) { Copy-Item -Force $EngineDll (Join-Path $in 'dist\espeak_sapi.dll') }
foreach ($f in 'sandbox-inner.ps1', 'sapi-speak.ps1', 'control.txt') { Copy-Item (Join-Path $here $f) $in }
if (Test-Path $OutDir) { Remove-Item -Recurse -Force $OutDir }
New-Item -ItemType Directory -Force $OutDir | Out-Null
$outFull = (Resolve-Path $OutDir).Path

$wsb = "<Configuration><Networking>Disable</Networking><vGPU>Disable</vGPU><AudioInput>Disable</AudioInput>" +
    "<ClipboardRedirection>Disable</ClipboardRedirection><MappedFolders>" +
    "<MappedFolder><HostFolder>$in</HostFolder><SandboxFolder>C:\ds9\in</SandboxFolder><ReadOnly>true</ReadOnly></MappedFolder>" +
    "<MappedFolder><HostFolder>$outFull</HostFolder><SandboxFolder>C:\ds9\out</SandboxFolder><ReadOnly>false</ReadOnly></MappedFolder>" +
    "</MappedFolders><LogonCommand><Command>powershell.exe -NoProfile -ExecutionPolicy Bypass -File C:\ds9\in\sandbox-inner.ps1</Command></LogonCommand></Configuration>"
$wsbFile = Join-Path $work 'ds9.wsb'
[IO.File]::WriteAllText($wsbFile, $wsb, (New-Object Text.UTF8Encoding $false))
Start-Process (Join-Path $env:WINDIR 'System32\WindowsSandbox.exe') -ArgumentList "`"$wsbFile`""

$done = Join-Path $outFull 'done.txt'
$end = (Get-Date).AddSeconds($TimeoutSeconds)
while (-not (Test-Path -LiteralPath $done) -and (Get-Date) -lt $end) { [Threading.Thread]::Sleep(2000) }
$finished = Test-Path -LiteralPath $done
Get-Process WindowsSandboxRemoteSession, WindowsSandbox -ErrorAction SilentlyContinue | Stop-Process -Force -Confirm:$false
$end = (Get-Date).AddSeconds(120)
while ((Get-Process vmmemWindowsSandbox, WindowsSandboxRemoteSession -ErrorAction SilentlyContinue) -and (Get-Date) -lt $end) { [Threading.Thread]::Sleep(1000) }
if (-not $finished) { Write-Output 'TIMEOUT: the sandbox did not finish.' }
foreach ($f in 'install.txt', 'sapi-new64\events.txt') { $p = Join-Path $outFull $f; if (Test-Path $p) { Write-Output "== $f"; Get-Content $p -Encoding UTF8 } }
