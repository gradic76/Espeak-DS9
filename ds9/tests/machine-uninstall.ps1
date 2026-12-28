# Removes the test registration made by machine-install.ps1. Needs administrator rights.
$clsid = '{FF1D7416-98A7-4599-888D-C7CEAF768993}'
Remove-Item -Recurse -Force "HKLM:\SOFTWARE\Classes\CLSID\$clsid" -ErrorAction SilentlyContinue
Remove-Item -Recurse -Force 'HKLM:\SOFTWARE\Microsoft\Speech\Voices\Tokens\eSpeakDS9_hr' -ErrorAction SilentlyContinue
Remove-Item -Recurse -Force (Join-Path $env:ProgramFiles 'eSpeak DS9 proba') -ErrorAction SilentlyContinue
"removed"
