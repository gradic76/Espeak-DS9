# Generates dictsource\<dict>_emoji files from Unicode CLDR annotations
# (annotations + annotationsDerived, the "tts" names). DS9, 2026-12-28.
#
# Rules (the author's decisions, ds9\pregled\emojiji.txt):
# - everything CLDR names: emoji, skin tones, flags, ZWJ sequences, keycaps,
#   and other symbols;
# - characters the language's own list already names stay as they are
#   (fractions, math, arrows, currencies, &, @, # ... decided earlier);
# - letters, digits, punctuation and spaces are not taken (punctuation is
#   the screen reader's punctuation level, not the voice's);
# - variation selectors FE0E/FE0F are removed from keys (the engine ignores them).
#
# Usage: make-emoji.ps1 -Cldr <dir with <locale>\a.json and d.json> -DictSource <dictsource dir> -Version 49.1.0
param(
    [Parameter(Mandatory)] [string] $Cldr,
    [Parameter(Mandatory)] [string] $DictSource,
    [Parameter(Mandatory)] [string] $Version,
    [string[]] $Only = @()   # only these dictionaries (for testing)
)
$ErrorActionPreference = 'Stop'
$utf8 = New-Object Text.UTF8Encoding $false

# eSpeak dictionary -> CLDR locale; hbs also gets Serbian (?2) and Bosnian (?3) variants
$map = [ordered]@{}
# (2026-12-28: these 14 languages crashed when compiling: their names are longer than the
# 200-byte line buffer of compiledict.cpp, now 1024 bytes.)
foreach ($d in 'as','bn','el','gu','hi','ka','kn','ml','ne','or','pa','si','ta','te','af','am','az','bg','ca','cs','cy','da','de','en','es','et','eu','fa','fi','fr','ga','gd','hu','hy','id','is','it','kl','ko','ku','lt','lv','mk','ms','nl','no','pl','pt','ro','ru','sk','sl','sq','sv','sw','tr','ur','vi','zh') { $map[$d] = $d }
$map['zhy'] = 'yue'
$map['hbs'] = 'hr'
$variants = @{ 'hbs' = @(@('?2', 'sr-Latn'), @('?3', 'bs')) }

function Load-Names([string] $locale) {
    $names = @{}
    foreach ($f in 'a.json', 'd.json') {
        $path = Join-Path (Join-Path $Cldr $locale) $f
        if (-not (Test-Path $path)) { continue }
        $json = [IO.File]::ReadAllText($path, [Text.Encoding]::UTF8) | ConvertFrom-Json
        $root = if ($f -eq 'a.json') { $json.annotations.annotations } else { $json.annotationsDerived.annotations }
        foreach ($p in $root.PSObject.Properties) {
            $name = $null
            if ($p.Value.tts) { $name = @($p.Value.tts)[0] } elseif ($p.Value.default) { $name = @($p.Value.default)[0] }
            if ($name) { $names[$p.Name] = $name }
        }
    }
    return $names
}

function List-Keys([string] $dict) {
    $keys = New-Object 'System.Collections.Generic.HashSet[string]'
    foreach ($suffix in 'list', 'listx', 'extra') {
        $path = Join-Path $DictSource "$($dict)_$suffix"
        if (-not (Test-Path $path)) { continue }
        foreach ($line in [IO.File]::ReadAllLines($path, [Text.Encoding]::UTF8)) {
            $l = $line.Trim()
            if ($l -eq '' -or $l.StartsWith('//')) { continue }
            if ($l -match '^\?!?\d+\s+(.*)$') { $l = $Matches[1] }
            $k = ($l -split '\s+')[0]
            if ($k.StartsWith('(')) { continue }
            [void]$keys.Add($k)
            if ($k.StartsWith('_') -and $k.Length -gt 1) { [void]$keys.Add($k.Substring(1)) }
        }
    }
    return ,$keys
}

function Clean-Key([string] $k) { $ignore = "[" + [char]0xFE0E + [char]0xFE0F + [char]0x200D + "]"; return ($k -replace $ignore, '') }   # the engine ignores variation selectors and ZWJ (ASCII only: PowerShell 5.1 reads this file as ANSI)

function Keep-Key([string] $k, $listKeys) {
    if ($k -eq '') { return $false }
    if ($listKeys.Contains($k)) { return $false }
    if ($utf8.GetByteCount($k) -gt 60) { return $false }   # dictionary key limit is 63 bytes
    $cps = @()
    for ($i = 0; $i -lt $k.Length; $i++) {
        $cp = [char]::ConvertToUtf32($k, $i)
        if ($cp -gt 0xFFFF) { $i++ }
        $cps += $cp
    }
    if ($cps.Count -eq 1) {
        $cp = $cps[0]
        if ($cp -lt 0x80) { return $false }
        $cat = [Globalization.CharUnicodeInfo]::GetUnicodeCategory($k, 0)
        $ok = @([Globalization.UnicodeCategory]::MathSymbol, [Globalization.UnicodeCategory]::CurrencySymbol, [Globalization.UnicodeCategory]::OtherSymbol, [Globalization.UnicodeCategory]::OtherNotAssigned)   # .NET Framework does not know newer emoji (Unicode 9+)
        if ($ok -notcontains $cat) { return $false }
    }
    if ($cps[0] -lt 0x80) {
        # keycaps and other sequences starting with an ASCII character: the tokenizer splits them; leave out
        return $false
    }
    return $true
}

function Clean-Name([string] $n) {
    $n = $n -replace '[:;,.!?"()\[\]]', ' '
    $n = $n -replace '\s+', ' '
    return $n.Trim()
}

$report = New-Object System.Collections.Generic.List[string]
foreach ($dict in $map.Keys) {
    if ($Only.Count -gt 0) { $onlyList = ($Only -join ',') -split ','; if ($onlyList -notcontains $dict) { continue } }
    $locale = $map[$dict]
    $names = Load-Names $locale
    if ($names.Count -eq 0) { $report.Add("$dict ($locale): no CLDR data"); continue }
    $listKeys = List-Keys $dict
    $entries = [ordered]@{}
    foreach ($k in ($names.Keys | Sort-Object { [string]$_ } -CaseSensitive)) {
        $ck = Clean-Key $k
        if (-not (Keep-Key $ck $listKeys)) { continue }
        if (-not $entries.Contains($ck)) { $entries[$ck] = Clean-Name $names[$k] }
    }
    $lines = New-Object System.Collections.Generic.List[string]
    $lines.Add("// Names of emoji and other symbols for eSpeak dictionary '$dict'")
    $lines.Add("// Generated by ds9/tools/make-emoji.ps1 from Unicode CLDR $Version annotations ($locale), 'tts' names.")
    $lines.Add("// Unicode CLDR data: Copyright (c) Unicode, Inc. Unicode License V3, https://www.unicode.org/license.txt")
    $lines.Add("// Do not edit by hand; change the generator or the language's _list file.")
    $lines.Add('')
    $lines.Add('$textwords')
    $lines.Add('')
    foreach ($k in $entries.Keys) { $lines.Add("$k`t$($entries[$k])") }
    $nvar = 0
    if ($variants.ContainsKey($dict)) {
        foreach ($v in $variants[$dict]) {
            $vnames = Load-Names $v[1]
            $lines.Add('')
            $lines.Add("// $($v[1]) where it differs")
            foreach ($k in ($vnames.Keys | Sort-Object { [string]$_ } -CaseSensitive)) {
                $ck = Clean-Key $k
                if (-not $entries.Contains($ck)) { continue }
                $vn = Clean-Name $vnames[$k]
                if ($vn -ne $entries[$ck]) { $lines.Add("$($v[0]) $ck`t$vn"); $nvar++ }
            }
        }
    }
    [IO.File]::WriteAllText((Join-Path $DictSource "$($dict)_emoji"), (($lines -join "`n") + "`n"), $utf8)
    $report.Add("$dict ($locale): $($entries.Count) entries, $nvar variants")
}
$report
