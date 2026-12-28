# Runs inside Windows Sandbox: installs the x64 SAPI5 engine by hand
# (copy, regsvr32, voice token like the original installer writes), then
# speaks the test file through it. C:\ds9\in is read-only, C:\ds9\out is
# shared with the host.
$ErrorActionPreference = 'Continue'
$in = 'C:\ds9\in'; $out = 'C:\ds9\out'
$log = Join-Path $out 'install.txt'
function Log([string] $t) { Add-Content -LiteralPath $log -Value $t -Encoding UTF8 }
try {
    $app = 'C:\Program Files\eSpeak DS9'
    Copy-Item -Recurse -Force (Join-Path $in 'dist') $app
    $p = Start-Process "$env:WINDIR\System32\regsvr32.exe" -ArgumentList '/s', "`"$app\espeak_sapi.dll`"" -Wait -PassThru
    Log "regsvr32 exit=$($p.ExitCode)"
    Log "CLSID InprocServer32: $((Get-ItemProperty 'Registry::HKEY_CLASSES_ROOT\CLSID\{BE985C8D-BE32-4A22-AA93-55C16A6D1D91}\InprocServer32').'(default)')"

    $key = 'HKLM:\SOFTWARE\Microsoft\Speech\Voices\Tokens\eSpeakDS9_hr'
    New-Item -Force $key | Out-Null
    New-Item -Force "$key\Attributes" | Out-Null
    Set-ItemProperty $key '(default)' 'eSpeak DS9 hr'
    Set-ItemProperty $key 'CLSID' '{BE985C8D-BE32-4A22-AA93-55C16A6D1D91}'
    Set-ItemProperty $key 'Path' $app
    Set-ItemProperty $key 'VoiceName' 'hr'
    Set-ItemProperty "$key\Attributes" 'Name' 'eSpeak DS9 hr'
    Set-ItemProperty "$key\Attributes" 'Gender' 'Male'
    Set-ItemProperty "$key\Attributes" 'Age' 'Adult'
    Set-ItemProperty "$key\Attributes" 'Language' '41a'
    Set-ItemProperty "$key\Attributes" 'Vendor' 'eSpeak DS9'
    Log 'token written'

    & "$env:WINDIR\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File (Join-Path $in 'sapi-speak.ps1') -VoiceName 'eSpeak DS9 hr' -TokenKey 'eSpeakDS9_hr' -TestFile (Join-Path $in 'control.txt') -OutDir (Join-Path $out 'sapi-new64') *>&1 | ForEach-Object { Log "speak: $_" }
} catch { Log "ERROR $($_.Exception.Message)" }
finally { Set-Content -LiteralPath (Join-Path $out 'done.txt') -Value 'done' }
