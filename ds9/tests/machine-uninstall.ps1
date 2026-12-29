# Removes the test registration made by machine-install.ps1 (x64 and x86). Needs administrator rights.
$clsid = '{FF1D7416-98A7-4599-888D-C7CEAF768993}'
foreach ($k in "HKLM:\SOFTWARE\Classes\CLSID\$clsid",
               "HKLM:\SOFTWARE\WOW6432Node\Classes\CLSID\$clsid") {
    Remove-Item -Recurse -Force $k -ErrorAction SilentlyContinue
}
# every eSpeak DS9 voice, also those added in the settings program
foreach ($t in 'HKLM:\SOFTWARE\Microsoft\Speech\Voices\Tokens', 'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Speech\Voices\Tokens') {
    Get-ChildItem $t | Where-Object { $_.PSChildName -like 'eSpeakDS9_*' } | ForEach-Object { Remove-Item -Recurse -Force $_.PSPath -ErrorAction SilentlyContinue }
}
Remove-Item -Recurse -Force (Join-Path $env:ProgramFiles 'eSpeak DS9 proba') -ErrorAction SilentlyContinue
"removed"
