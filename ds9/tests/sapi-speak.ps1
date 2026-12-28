# Speaks every "hr" line of a test file (<voice>|<text>) through SAPI5 (COM
# SAPI.SpVoice, as screen readers use it) into one WAV per line
# (22050 Hz, 16 bit, mono). Then checks bookmarks (the engine passes the
# bookmark name back to SAPI as a pointer) and whether .NET System.Speech
# can use the voice.
# Run with the PowerShell whose bitness matches the voice (64-bit for DS9,
# SysWOW64 PowerShell for the old 32-bit eSpeak).
param(
    [Parameter(Mandatory)] [string] $VoiceName,
    [Parameter(Mandatory)] [string] $TokenKey,
    [Parameter(Mandatory)] [string] $TestFile,
    [Parameter(Mandatory)] [string] $OutDir,
    [string] $Hive = "HKEY_LOCAL_MACHINE"
)
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force $OutDir | Out-Null
$log = Join-Path $OutDir 'events.txt'
function Log([string] $t) { Add-Content -LiteralPath $log -Value $t -Encoding UTF8 }
if (Test-Path $log) { Remove-Item $log }
Log "Process 64-bit: $([Environment]::Is64BitProcess)"

$v = New-Object -ComObject SAPI.SpVoice
try { $all = $v.GetVoices(); for ($i = 0; $i -lt $all.Count; $i++) { Log "  voice: $($all.Item($i).GetDescription())" } } catch { Log "  voice list ERROR $($_.Exception.Message)" }
# Token by registry key, because GetVoices fails if any installed voice has a broken token
$tok = New-Object -ComObject SAPI.SpObjectToken
$tok.SetId("$Hive\SOFTWARE\Microsoft\Speech\Voices\Tokens\$TokenKey")
$v.Voice = $tok
$v.EventInterests = 33790   # SVEAllEvents, so SAPI records bookmarks in Status
Log "Selected: $($v.Voice.GetDescription())"

function SpeakToFile([string] $text, [string] $wav, [int] $flags) {
    $fs = New-Object -ComObject SAPI.SpFileStream
    $fs.Format.Type = 22   # SAFT22kHz16BitMono
    $fs.Open($wav, 3)      # SSFMCreateForWrite
    $v.AudioOutputStream = $fs
    $null = $v.Speak($text, $flags)
    $fs.Close()
}

$n = 0
foreach ($row in [IO.File]::ReadAllLines($TestFile, [Text.Encoding]::UTF8)) {
    if (-not $row.Contains('|')) { continue }
    $n++
    $code, $text = $row -split '\|', 2
    if ($code -ne 'hr') { continue }
    $wav = Join-Path $OutDir "$n.wav"
    try { SpeakToFile $text $wav 0; Log "$n bytes=$((Get-Item $wav).Length)" }
    catch { Log "$n ERROR $($_.Exception.Message)" }
}

try {
    SpeakToFile 'Prvi dio <pitch middle="5">drugi dio</pitch> kraj.' (Join-Path $OutDir 'xml.wav') 8   # SVSFIsXML, no bookmark
    Log "xml (no bookmark) bytes=$((Get-Item (Join-Path $OutDir 'xml.wav')).Length)"
} catch { Log "xml (no bookmark) ERROR $($_.Exception.Message)" }

try {
    SpeakToFile 'Prvi dio <bookmark mark="jedan"/> drugi dio <bookmark mark="dva"/> kraj.' (Join-Path $OutDir 'bookmarks.wav') 8   # SVSFIsXML
    Log "bookmark last=$($v.Status.LastBookmark) id=$($v.Status.LastBookmarkId)"
} catch { Log "bookmark ERROR $($_.Exception.Message)" }

try {
    Add-Type -AssemblyName System.Speech
    $s = New-Object System.Speech.Synthesis.SpeechSynthesizer
    $s.SelectVoice($VoiceName)
    $s.SetOutputToWaveFile((Join-Path $OutDir 'system-speech.wav'))
    $s.Speak('Dobar dan')
    $s.SetOutputToNull(); $s.Dispose()
    Log 'System.Speech ok'
} catch { Log "System.Speech ERROR $($_.Exception.InnerException.Message)" }
Log 'done'
