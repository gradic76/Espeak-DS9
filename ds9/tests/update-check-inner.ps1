# Runs inside Windows Sandbox (with network): the new version check.
# 1. Install, then speak through SAPI: the voice must start "eSpeakDS9Settings.exe /updatecheck" once and
#    write UpdateCheckDay (no newer version on GitHub, so no notification).
# 2. "/updatecheck force": a Windows notification must exist for the app ID afterwards.
# 3. A second SAPI speech the same day must not start the check again.
# Log: C:\out\update.txt
$log = 'C:\out\update.txt'
function L([string] $t) { Add-Content -LiteralPath $log -Value $t -Encoding UTF8 }
try {
    $p = Start-Process 'C:\in\setup.exe' -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/LANG=croatian' -PassThru -Wait
    L "setup exit: $($p.ExitCode)"
    $key = 'HKCU:\Software\Nemoviz\eSpeak DS9'
    L ("before speech: UpdateCheckDay " + (Get-ItemProperty $key -ErrorAction SilentlyContinue).UpdateCheckDay)
    $v = New-Object -ComObject SAPI.SpVoice
    $t = New-Object -ComObject SAPI.SpObjectToken
    $t.SetId('HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech\Voices\Tokens\eSpeakDS9_hr')
    $v.Voice = $t
    $fs = New-Object -ComObject SAPI.SpFileStream
    $fs.Open('C:\out\a.wav', 3)
    $v.AudioOutputStream = $fs
    [void]$v.Speak('Dobar dan.', 0)
    $fs.Close()
    $seen = $false
    for ($i = 0; $i -lt 20; $i++) {
        if (Get-CimInstance Win32_Process -Filter "Name='eSpeakDS9Settings.exe'" | Where-Object { $_.CommandLine -like '*/updatecheck*' }) { $seen = $true; break }
        Start-Sleep -Milliseconds 250
    }
    L "settings /updatecheck started by the voice: $seen"
    Start-Sleep -Seconds 10
    L ("after speech: UpdateCheckDay " + (Get-ItemProperty $key).UpdateCheckDay)
    L ("WAV bytes " + (Get-Item 'C:\out\a.wav').Length)

    [void][Windows.UI.Notifications.ToastNotificationManager, Windows.UI.Notifications, ContentType = WindowsRuntime]
    $hist = [Windows.UI.Notifications.ToastNotificationManager]::History
    L ("notifications before force: " + @($hist.GetHistory('Nemoviz.eSpeakDS9')).Count)
    $q = Start-Process 'C:\Program Files\eSpeak DS9\eSpeakDS9Settings.exe' -ArgumentList '/updatecheck', 'force' -PassThru -Wait
    L "force exit: $($q.ExitCode)"
    $h = @($hist.GetHistory('Nemoviz.eSpeakDS9'))
    L ("notifications after force: " + $h.Count)
    foreach ($n in $h) { L ("  " + $n.Content.GetXml()) }

    # the same day again, another process (the 32-bit voice): no second start
    Set-Content -LiteralPath 'C:\out\say32.ps1' -Encoding ASCII -Value @'
$v = New-Object -ComObject SAPI.SpVoice
$t = New-Object -ComObject SAPI.SpObjectToken
$t.SetId('HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech\Voices\Tokens\eSpeakDS9_hr')
$v.Voice = $t
$fs = New-Object -ComObject SAPI.SpFileStream
$fs.Open('C:\out\b.wav', 3)
$v.AudioOutputStream = $fs
[void]$v.Speak('Dobar dan.', 0)
$fs.Close()
'@
    Start-Process "$env:WINDIR\SysWOW64\WindowsPowerShell\v1.0\powershell.exe" -ArgumentList '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', 'C:\out\say32.ps1' -Wait
    Start-Sleep -Seconds 2
    L ("32-bit speech the same day: WAV " + (Get-Item 'C:\out\b.wav').Length + ", settings processes " + @(Get-CimInstance Win32_Process -Filter "Name='eSpeakDS9Settings.exe'").Count)
} catch { L "ERROR $($_.Exception.Message)" }
L 'done'
