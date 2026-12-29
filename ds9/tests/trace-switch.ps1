# Switches the installed test voice (HKLM, machine-install.ps1) between the normal engine and the
# trace build, which writes every text it receives from SAPI to C:\ds9\out\trace.txt.
# -On copies espeak_sapi_trace.dll (x64 and x86 builds) next to the installed engines and points
# the eSpeak DS9 CLSID at them; -Off points it back. A screen reader has to load the voice again
# (switch synthesizer or restart) to use the other DLL. Needs administrator rights.
param(
    [switch] $On,
    [switch] $Off,
    [string] $TraceX64 = '',
    [string] $TraceX86 = ''
)
$ErrorActionPreference = 'Stop'
$log = Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) 'trace-switch.log'
function Log([string] $t) { Add-Content -LiteralPath $log -Value $t -Encoding UTF8 }
$clsid = '{FF1D7416-98A7-4599-888D-C7CEAF768993}'
try {
    foreach ($v in @(@{ key = "HKLM:\SOFTWARE\Classes\CLSID\$clsid\InprocServer32"; src = $TraceX64 },
                     @{ key = "HKLM:\SOFTWARE\WOW6432Node\Classes\CLSID\$clsid\InprocServer32"; src = $TraceX86 })) {
        if (-not (Test-Path $v.key)) { Log "missing $($v.key)"; continue }
        $dll = (Get-ItemProperty $v.key).'(default)'
        $dir = Split-Path -Parent $dll
        if ($On) {
            if (-not $v.src) { Log "no trace build given for $($v.key)"; continue }
            $dst = Join-Path $dir "espeak_sapi_trace.dll"
            try { Copy-Item -Force $v.src $dst } catch { if (-not (Test-Path $dst)) { throw } ; Log "in use, kept: $dst" }
            Set-ItemProperty $v.key '(default)' (Join-Path $dir 'espeak_sapi_trace.dll')
        }
        if ($Off) { Set-ItemProperty $v.key '(default)' (Join-Path $dir 'espeak_sapi.dll') }
        Log ("{0} -> {1}" -f $v.key, (Get-ItemProperty $v.key).'(default)')
    }
    if ($On) { New-Item -ItemType Directory -Force 'C:\ds9\out' | Out-Null; Log 'C:\ds9\out ready' }
} catch { Log "ERROR $($_.Exception.Message)" }
