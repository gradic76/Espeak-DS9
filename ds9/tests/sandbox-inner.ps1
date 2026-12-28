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

    # Like SetPhoneConvertor in the original make_espeak.iss: SAPI rejects XML
    # (E_UNEXPECTED, before calling the engine) when no phone converter lists
    # the voice language. Add 41a to Universal, or to a dummy eSpeak converter.
    $lc = '41a'
    $pc = 'HKLM:\SOFTWARE\Microsoft\Speech\PhoneConverters\Tokens'
    $has = $false
    foreach ($k in Get-ChildItem $pc) {
        $l = (Get-ItemProperty "$($k.PSPath)\Attributes" -ErrorAction SilentlyContinue).Language
        if ($l -and (($l -split ';') -contains $lc)) { $has = $true }
        Log "phone converter $($k.PSChildName): Language=$l"
    }
    if (-not $has) {
        $u = "$pc\Universal\Attributes"
        $ul = (Get-ItemProperty $u -ErrorAction SilentlyContinue).Language
        if ($ul) { Set-ItemProperty $u 'Language' "$lc;$ul"; Log "added $lc to Universal" }
        else {
            New-Item -Force "$pc\eSpeak\Attributes" | Out-Null
            Set-ItemProperty "$pc\eSpeak" 'CLSID' '{9185F743-1143-4C28-86B5-BFF14F20E5C8}'
            Set-ItemProperty "$pc\eSpeak" 'PhoneMap' '- 0001'
            Set-ItemProperty "$pc\eSpeak\Attributes" 'Language' $lc
            Log "added dummy eSpeak phone converter with $lc"
        }
    }

    # Is the COM class behind each phone converter (and SAPI's own classes) registered here?
    foreach ($k in Get-ChildItem $pc) {
        $c = (Get-ItemProperty $k.PSPath -ErrorAction SilentlyContinue).CLSID
        $srv = (Get-ItemProperty "Registry::HKEY_CLASSES_ROOT\CLSID\$c\InprocServer32" -ErrorAction SilentlyContinue).'(default)'
        $ok = if ($srv) { Test-Path ([Environment]::ExpandEnvironmentVariables($srv)) } else { $false }
        Log "phone converter $($k.PSChildName) CLSID=$c server=$srv exists=$ok"
    }
    $zc = (Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Speech\Voices\Tokens\TTS_MS_EN-US_ZIRA_11.0' -ErrorAction SilentlyContinue).CLSID
    Log "Zira CLSID=$zc server=$((Get-ItemProperty "Registry::HKEY_CLASSES_ROOT\CLSID\$zc\InprocServer32" -ErrorAction SilentlyContinue).'(default)')"
    try {
        $tv = New-Object -ComObject SAPI.SpVoice
        $tt = New-Object -ComObject SAPI.SpObjectToken
        $tt.SetId('HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech\Voices\Tokens\eSpeakDS9_hr')
        $tv.Voice = $tt
        $tf = New-Object -ComObject SAPI.SpFileStream; $tf.Format.Type = 22; $tf.Open((Join-Path $out 'tagless-xml.wav'), 3)
        $tv.AudioOutputStream = $tf
        $null = $tv.Speak('Prvi drugi kraj.', 8)
        $tf.Close()
        Log 'ds9 tagless xml ok'
    } catch { Log "ds9 tagless xml ERROR $($_.Exception.Message)" }

    # Control: the same SAPI XML through a Microsoft voice, whose result is known to be OK.
    foreach ($k in Get-ChildItem 'HKLM:\SOFTWARE\Microsoft\Speech\Voices\Tokens') { Log "voice token: $($k.PSChildName)" }
    $ctl = Get-ChildItem 'HKLM:\SOFTWARE\Microsoft\Speech\Voices\Tokens' | Where-Object { $_.PSChildName -like 'TTS_MS_*' } | Select-Object -First 1
    if ($ctl) {
        try {
            $cv = New-Object -ComObject SAPI.SpVoice
            $ct = New-Object -ComObject SAPI.SpObjectToken
            $ct.SetId("HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech\Voices\Tokens\$($ctl.PSChildName)")
            $cv.Voice = $ct
            $cf = New-Object -ComObject SAPI.SpFileStream; $cf.Format.Type = 22; $cf.Open((Join-Path $out 'control-xml.wav'), 3)
            $cv.AudioOutputStream = $cf
            $null = $cv.Speak('Hello <pitch middle="5">world</pitch> <bookmark mark="one"/> end.', 8)
            $cf.Close()
            Log "control $($ctl.PSChildName) xml ok bytes=$((Get-Item (Join-Path $out 'control-xml.wav')).Length)"
        } catch { Log "control $($ctl.PSChildName) xml ERROR $($_.Exception.Message)" }
        try {
            $cf = New-Object -ComObject SAPI.SpFileStream; $cf.Format.Type = 22; $cf.Open((Join-Path $out 'control-ds9-xml.wav'), 3)
            $dv = New-Object -ComObject SAPI.SpVoice
            $dt = New-Object -ComObject SAPI.SpObjectToken
            $dt.SetId('HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech\Voices\Tokens\eSpeakDS9_hr')
            $dv.Voice = $dt
            $dv.AudioOutputStream = $cf
            $null = $dv.Speak('Prvi <pitch middle="5">drugi</pitch> kraj.', 8)
            $cf.Close()
            Log "ds9 xml in this process ok"
        } catch { Log "ds9 xml in this process ERROR $($_.Exception.Message)" }
    } else { Log 'no Microsoft voice for the control' }

    & "$env:WINDIR\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File (Join-Path $in 'sapi-speak.ps1') -VoiceName 'eSpeak DS9 hr' -TokenKey 'eSpeakDS9_hr' -TestFile (Join-Path $in 'control.txt') -OutDir (Join-Path $out 'sapi-new64') *>&1 | ForEach-Object { Log "speak: $_" }
} catch { Log "ERROR $($_.Exception.Message)" }
finally { Set-Content -LiteralPath (Join-Path $out 'done.txt') -Value 'done' }
