#!/usr/bin/env bash
# Speaks every line of a test file with two eSpeak command-line programs,
# using the same espeak-data, and compares the WAV files byte by byte.
# Usage: compare.sh <exe A> <exe B> <data dir containing espeak-data> <test file> <out dir>
# Test file lines: <voice>|<text>
set -u
A="$1"; B="$2"; DATA="$3"; TESTS="$4"; OUT="$5"
mkdir -p "$OUT"
n=0; same=0
while IFS='|' read -r voice text; do
  [ -z "$voice" ] && continue
  n=$((n+1))
  printf '%s' "$text" > "$OUT/$n.txt"
  "$A" --path="$DATA" -v "$voice" -b 1 -f "$OUT/$n.txt" -w "$OUT/$n-a.wav"
  "$B" --path="$DATA" -v "$voice" -b 1 -f "$OUT/$n.txt" -w "$OUT/$n-b.wav"
  sa=$(stat -c %s "$OUT/$n-a.wav"); sb=$(stat -c %s "$OUT/$n-b.wav")
  if cmp -s "$OUT/$n-a.wav" "$OUT/$n-b.wav"; then
    same=$((same+1)); echo "$n $voice same ($sa bytes)"
  else
    echo "$n $voice DIFFERENT (A $sa bytes, B $sb bytes, $(cmp -l "$OUT/$n-a.wav" "$OUT/$n-b.wav" 2>/dev/null | wc -l) bytes differ)"
  fi
done < "$TESTS"
echo "$same of $n identical"
