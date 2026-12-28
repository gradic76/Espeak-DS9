# Removes the test registration made by machine-install.ps1 (x64 and x86). Needs administrator rights.
$clsid = '{FF1D7416-98A7-4599-888D-C7CEAF768993}'
foreach ($k in "HKLM:\SOFTWARE\Classes\CLSID\$clsid",
               "HKLM:\SOFTWARE\WOW6432Node\Classes\CLSID\$clsid",
               'HKLM:\SOFTWARE\Microsoft\Speech\Voices\Tokens\eSpeakDS9_hr',
               'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Speech\Voices\Tokens\eSpeakDS9_hr') {
    Remove-Item -Recurse -Force $k -ErrorAction SilentlyContinue
}
Remove-Item -Recurse -Force (Join-Path $env:ProgramFiles 'eSpeak DS9 proba') -ErrorAction SilentlyContinue
"removed"
