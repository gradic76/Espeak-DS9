# Puts the installer's files together in out\installer-src from the build artifacts
# (espeak-ds9-x64, espeak-ds9-x86, espeak-ds9-nvda-addon) and runs Inno Setup.
#   powershell -NoProfile -ExecutionPolicy Bypass -File ds9\installer\gradi.ps1 [-X64 dir] [-X86 dir] [-Addon dir]
# Output: ds9\installer\izlaz\eSpeakDS9-Setup.exe
param(
    [string] $X64 = '',
    [string] $X86 = '',
    [string] $Addon = ''
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path))
if (-not $X64) { $X64 = Join-Path $root 'reference\build-new\espeak-ds9-x64' }
if (-not $X86) { $X86 = Join-Path $root 'reference\build-new\espeak-ds9-x86' }
if (-not $Addon) { $Addon = Join-Path $root 'reference\build-new\addon' }
$src = Join-Path $root 'out\installer-src'
if (Test-Path $src) { Remove-Item -Recurse -Force $src }
New-Item -ItemType Directory -Force (Join-Path $src 'x86'), (Join-Path $src 'jaws'), (Join-Path $src 'nvda') | Out-Null

foreach ($f in 'espeak_sapi.dll', 'espeak_ds9.dll', 'eSpeakDS9Settings.exe', 'nvdaControllerClient.dll', 'nvdaControllerClient-license.txt', 'License.txt') {
    Copy-Item -LiteralPath (Join-Path $X64 $f) $src
}
Copy-Item -Recurse -LiteralPath (Join-Path $X64 'espeak-data') (Join-Path $src 'espeak-data')
Copy-Item -Recurse -LiteralPath (Join-Path $X64 'jezici') (Join-Path $src 'jezici')
Copy-Item -LiteralPath (Join-Path $root 'ThirdPartyNotices.txt') $src
# Help: from the repository, so a new text does not need a new engine build
Copy-Item -Recurse -LiteralPath (Join-Path $root 'ds9\help') (Join-Path $src 'help')
Copy-Item -LiteralPath (Join-Path $X86 'espeak_sapi.dll') (Join-Path $src 'x86')
Copy-Item -Path (Join-Path $Addon '*.nvda-addon') (Join-Path $src 'nvda')

# JAWS: the section with Windows line ends; and the same between our marks with a BOM, for a
# user who has no SAPI 5 symbol file of his own yet
$utf8 = New-Object Text.UTF8Encoding($false)
# Croatian and Serbian sections in one block (Bosnian: JAWS has no Bosnian language; author, 2026-12-30) (made by ds9\tools\jaws-sbl-variants.pl)
$sec = (('hr', 'sr' | ForEach-Object { [IO.File]::ReadAllText((Join-Path $root "ds9\jaws\sapi5x-$_.sbl"), $utf8).TrimEnd() }) -join "`n`n") -replace "`r?`n", "`r`n"
[IO.File]::WriteAllText((Join-Path $src 'jaws\sapi5x-hr.sbl'), $sec, $utf8)
$new = "; eSpeak DS9 begin`r`n" + $sec + "`r`n; eSpeak DS9 end`r`n"
[IO.File]::WriteAllText((Join-Path $src 'jaws\sapi5x-hr-new.sbl'), $new, (New-Object Text.UTF8Encoding($true)))

$iscc = Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'
& $iscc /Q (Join-Path $root 'ds9\installer\eSpeakDS9.iss')
if ($LASTEXITCODE -ne 0) { throw "ISCC failed: $LASTEXITCODE" }
Get-ChildItem (Join-Path $root 'ds9\installer\izlaz') | ForEach-Object { "{0} {1:N0} bytes" -f $_.Name, $_.Length }
