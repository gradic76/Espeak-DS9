# Runs inside Windows Sandbox (installer-check.ps1): a fake JAWS user symbol file, a silent install,
# the registration and the voice in 64 and 32 bits, then uninstall and what is left. Log: C:\out\check.txt
$log = 'C:\out\check.txt'
function L([string] $t) { Add-Content -LiteralPath $log -Value $t -Encoding UTF8 }
try {
    $jaws = Join-Path $env:APPDATA 'Freedom Scientific\JAWS\2025\Settings'
    New-Item -ItemType Directory -Force $jaws | Out-Null
    $orig = [byte[]](0xEF, 0xBB, 0xBF) + [Text.Encoding]::ASCII.GetBytes("[enu]`r`nsymbol1=! 11000000 exclaim!`r`n")
    # with the block of an earlier setup (Croatian only), which a new setup must replace
    $old = [Text.Encoding]::ASCII.GetBytes("`r`n; eSpeak DS9 begin`r`n[0x41a]`r`nSpaceText=old`r`n; eSpeak DS9 end`r`n")
    [IO.File]::WriteAllBytes((Join-Path $jaws 'SAPI 5X.SBL'), [byte[]]($orig + $old))
    # setup language: C:\in\lang.txt (Inno name, e.g. serbian), else Croatian
    $lang = if (Test-Path 'C:\in\lang.txt') { (Get-Content 'C:\in\lang.txt' | Select-Object -First 1).Trim() } else { 'croatian' }
    L "setup language: $lang"
    $p = Start-Process 'C:\in\setup.exe' -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', "/LANG=$lang" -PassThru -Wait
    L "setup exit: $($p.ExitCode)"
    foreach ($v in 'Registry64', 'Registry32') {
        $b = [Microsoft.Win32.RegistryKey]::OpenBaseKey('LocalMachine', $v)
        $c = $b.OpenSubKey('SOFTWARE\Classes\CLSID\{FF1D7416-98A7-4599-888D-C7CEAF768993}\InprocServer32')
        L ("$v CLSID: " + $(if ($c) { $c.GetValue('') } else { 'MISSING' }))
        $t = $b.OpenSubKey('SOFTWARE\Microsoft\Speech\Voices\Tokens')
        L ("$v tokens: " + (($t.GetSubKeyNames() | Where-Object { $_ -like 'eSpeakDS9*' }) -join ', '))
        foreach ($n in ($t.GetSubKeyNames() | Where-Object { $_ -like 'eSpeakDS9*' })) { L ("  $n Language " + $t.OpenSubKey("$n\Attributes").GetValue('Language')) }
        $k = $t.OpenSubKey('eSpeakDS9_hr')
        if ($k) { L ("  hr: " + $k.GetValue('') + ' | Path ' + $k.GetValue('Path') + ' | Language ' + $k.OpenSubKey('Attributes').GetValue('Language')) }
    }
    $say = 'C:\out\say.ps1'
    Set-Content -LiteralPath $say -Encoding ASCII -Value @'
param($wav)
$v = New-Object -ComObject SAPI.SpVoice
$t = New-Object -ComObject SAPI.SpObjectToken
$t.SetId('HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech\Voices\Tokens\eSpeakDS9_hr')
$v.Voice = $t
$fs = New-Object -ComObject SAPI.SpFileStream
$fs.Format.Type = 22
$fs.Open($wav, 3)
$v.AudioOutputStream = $fs
$null = $v.Speak('Dobar dan, ovo je proba instalacije.', 0)
$fs.Close()
'@
    & "$env:WINDIR\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File $say 'C:\out\sapi64.wav'
    & "$env:WINDIR\SysWOW64\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File $say 'C:\out\sapi32.wav'
    foreach ($w in 'C:\out\sapi64.wav', 'C:\out\sapi32.wav') { L ("$w " + $(if (Test-Path $w) { (Get-Item $w).Length } else { 'MISSING' })) }
    $s = [IO.File]::ReadAllText((Join-Path $jaws 'SAPI 5X.SBL'), [Text.Encoding]::UTF8)
    L ("jaws after install: begin " + $s.Contains('; eSpeak DS9 begin') + ", [0x41a] " + $s.Contains('[0x41a]') + ", [0x241a] " + $s.Contains('[0x241a]') + ", [0x141a] " + $s.Contains('[0x141a]') + ", blocks " + ([regex]::Matches($s, '; eSpeak DS9 begin')).Count + ", old block gone " + (-not $s.Contains('SpaceText=old')) + ", own [enu] kept " + $s.Contains('[enu]') + ", length " + $s.Length)
    L ("jaws 64 file made: " + (Test-Path (Join-Path $jaws 'SAPI 5x 64.sbl')))
    $u = Start-Process 'C:\Program Files\eSpeak DS9\unins000.exe' -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART' -PassThru -Wait
    Start-Sleep -Seconds 3
    L "uninstall exit: $($u.ExitCode)"
    foreach ($v in 'Registry64', 'Registry32') {
        $b = [Microsoft.Win32.RegistryKey]::OpenBaseKey('LocalMachine', $v)
        L ("$v after uninstall: CLSID " + [bool]$b.OpenSubKey('SOFTWARE\Classes\CLSID\{FF1D7416-98A7-4599-888D-C7CEAF768993}') + ", tokens " + (($b.OpenSubKey('SOFTWARE\Microsoft\Speech\Voices\Tokens').GetSubKeyNames() | Where-Object { $_ -like 'eSpeakDS9*' }) -join ', '))
    }
    $after = [IO.File]::ReadAllBytes((Join-Path $jaws 'SAPI 5X.SBL'))
    L ("jaws 32 file back to the original bytes: " + ([Convert]::ToBase64String($after) -eq [Convert]::ToBase64String($orig)))
    L ("jaws 64 file left: " + (Test-Path (Join-Path $jaws 'SAPI 5x 64.sbl')))
    L ("program folder left: " + (Test-Path 'C:\Program Files\eSpeak DS9'))
} catch { L "ERROR $($_.Exception.Message)" }
L 'done'
