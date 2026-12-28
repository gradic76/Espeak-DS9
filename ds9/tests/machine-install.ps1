# Test registration of the x64 eSpeak DS9 voice for all users (HKLM, 64-bit
# view only, so 32-bit programs do not see it). Needs administrator rights.
# The original eSpeak is not touched (DS9 has its own CLSID).
# Remove with machine-uninstall.ps1. Writes a log next to this script.
param([Parameter(Mandatory)] [string] $Dist)
$log = Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) 'machine-install.log'
function Log([string] $t) { Add-Content -LiteralPath $log -Value $t -Encoding UTF8 }
try {
    $ErrorActionPreference = 'Stop'
    $clsid = '{FF1D7416-98A7-4599-888D-C7CEAF768993}'
    $app = Join-Path $env:ProgramFiles 'eSpeak DS9 proba'
    if (Test-Path $app) { Remove-Item -Recurse -Force $app }
    Copy-Item -Recurse $Dist $app

    $c = "HKLM:\SOFTWARE\Classes\CLSID\$clsid"
    New-Item -Force "$c\InprocServer32" | Out-Null
    Set-ItemProperty $c '(default)' 'eSpeak DS9 TTS Engine'
    Set-ItemProperty "$c\InprocServer32" '(default)' (Join-Path $app 'espeak_sapi.dll')
    Set-ItemProperty "$c\InprocServer32" 'ThreadingModel' 'Both'

    $key = 'HKLM:\SOFTWARE\Microsoft\Speech\Voices\Tokens\eSpeakDS9_hr'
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
    Log "installed to $app"
} catch { Log "ERROR $($_.Exception.Message)" }
