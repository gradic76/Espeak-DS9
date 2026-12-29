# Test registration of eSpeak DS9 for all users (HKLM): the x64 voice in the
# 64-bit view and, with -DistX86, the x86 voice in the 32-bit view
# (WOW6432Node). Both use the same espeak-data. Needs administrator rights.
# The original eSpeak is not touched (DS9 has its own CLSID).
# Remove with machine-uninstall.ps1. Writes a log next to this script.
param(
    [Parameter(Mandatory)] [string] $Dist,
    [string] $DistX86 = ''
)
$log = Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) 'machine-install.log'
function Log([string] $t) { Add-Content -LiteralPath $log -Value $t -Encoding UTF8 }
function Register([string] $classes, [string] $speech, [string] $dll, [string] $app) {
    $clsid = '{FF1D7416-98A7-4599-888D-C7CEAF768993}'
    $c = "$classes\CLSID\$clsid"
    New-Item -Force "$c\InprocServer32" | Out-Null
    Set-ItemProperty $c '(default)' 'eSpeak DS9 TTS Engine'
    Set-ItemProperty "$c\InprocServer32" '(default)' $dll
    Set-ItemProperty "$c\InprocServer32" 'ThreadingModel' 'Both'
    $key = "$speech\Voices\Tokens\eSpeakDS9_hr"
    New-Item -Force "$key\Attributes" | Out-Null
    Set-ItemProperty $key '(default)' 'eSpeak DS9 hr'
    Set-ItemProperty $key 'CLSID' $clsid
    Set-ItemProperty $key 'Path' $app
    Set-ItemProperty $key 'VoiceName' 'hr'
    Set-ItemProperty "$key\Attributes" 'Name' 'eSpeak DS9 hr'
    Set-ItemProperty "$key\Attributes" 'Gender' 'Male'
    Set-ItemProperty "$key\Attributes" 'Age' 'Adult'
    Set-ItemProperty "$key\Attributes" 'Language' '41a'
    Set-ItemProperty "$key\Attributes" 'Vendor' 'eSpeak DS9'
}
try {
    $ErrorActionPreference = 'Stop'
    # each install goes to its own folder, so that a voice in use by a screen reader
    # does not block it; older folders are removed when they are no longer in use
    $root = Join-Path $env:ProgramFiles 'eSpeak DS9 proba'
    New-Item -ItemType Directory -Force $root | Out-Null
    foreach ($old in (Get-ChildItem $root -Directory | Where-Object { $_.Name -match '^\d{8}-\d{6}$' })) { try { Remove-Item -Recurse -Force $old.FullName -ErrorAction Stop } catch { Log "in use, kept: $($old.Name)" } }
    $app = Join-Path $root (Get-Date -Format 'yyyyMMdd-HHmmss')
    Copy-Item -Recurse $Dist $app
    Register 'HKLM:\SOFTWARE\Classes' 'HKLM:\SOFTWARE\Microsoft\Speech' (Join-Path $app 'espeak_sapi.dll') $app
    Log "x64 installed to $app"
    # voices added in the settings program point to the folder they were made from: move them all
    foreach ($tokens in 'HKLM:\SOFTWARE\Microsoft\Speech\Voices\Tokens', 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Speech\Voices\Tokens') {
        foreach ($t in (Get-ChildItem $tokens | Where-Object { $_.PSChildName -like 'eSpeakDS9_*' })) { Set-ItemProperty $t.PSPath 'Path' $app }
    }
    if ($DistX86) {
        New-Item -ItemType Directory -Force (Join-Path $app 'x86') | Out-Null
        Copy-Item -Force (Join-Path $DistX86 'espeak_sapi.dll') (Join-Path $app 'x86\espeak_sapi.dll')
        Register 'HKLM:\SOFTWARE\WOW6432Node\Classes' 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Speech' (Join-Path $app 'x86\espeak_sapi.dll') $app
        Log "x86 installed to $app\x86"
    }
} catch { Log "ERROR $($_.Exception.Message)" }
