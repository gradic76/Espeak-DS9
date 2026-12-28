# Removes the test registration made by user-install.ps1.
$clsid = '{FF1D7416-98A7-4599-888D-C7CEAF768993}'
Remove-Item -Recurse -Force "HKCU:\Software\Classes\CLSID\$clsid" -ErrorAction SilentlyContinue
Remove-Item -Recurse -Force 'HKCU:\Software\Microsoft\Speech\Voices\Tokens\eSpeakDS9_hr' -ErrorAction SilentlyContinue
Remove-Item -Recurse -Force (Join-Path $env:LOCALAPPDATA 'eSpeakDS9-proba') -ErrorAction SilentlyContinue
"removed"
