#!/bin/bash
# build-check.sh -- runs on a GitHub macOS runner (job "apple" in .github/workflows/build.yml).
# 1. Builds the eSpeak DS9 command line program with Apple's clang for macOS and compares what it says
#    (phonemes, -x) for every line of ds9/tests/apple-expected.txt with the Windows build's answer.
#    A difference means the engine behaves differently with Apple's compiler (wchar_t is 4 bytes
#    there, 2 on Windows) and has to be fixed before iOS.
# 2. Builds the engine as a static library for iPhone (arm64, iOS 17), synchronous only (no audio
#    thread): the base of the iOS speech synthesis extension.
set -u
root=$(cd "$(dirname "$0")/../.." && pwd)
out="$root/out/apple"
mkdir -p "$out/mac" "$out/ios"
cd "$root/src"

common="compiledict.cpp dictionary.cpp intonation.cpp readclause.cpp setlengths.cpp numbers.cpp \
synth_mbrola.cpp synthdata.cpp synthesize.cpp translate.cpp mbrowrap.cpp tr_languages.cpp voices.cpp \
wavegen.cpp phonemelist.cpp klatt.cpp sonic.cpp"
flags="-std=gnu++11 -O2 -w -Wno-c++11-narrowing -fno-exceptions -I."   # narrowing: old char tables, as MSVC accepts them

echo "== macOS command line program"
clang++ $flags -o "$out/mac/espeak" speak.cpp $common || exit 1
file "$out/mac/espeak"

echo "== compare with Windows"
cd "$root"
total=0; diffs=0
tmp="$out/line.txt"
while IFS='|' read -r voice text expected; do
	[ -z "$voice" ] && continue
	total=$((total + 1))
	printf '%s' "$text" > "$tmp"
	got=$("$out/mac/espeak" --path="$root" -v "$voice" -q -x -f "$tmp" | tr '\n' ' ' | sed -e 's/[[:space:]]*$//' -e 's/^[[:space:]]*//')
	exp=$(printf '%s' "$expected" | tr -d '\r' | sed -e 's/[[:space:]]*$//' -e 's/^[[:space:]]*//')
	if [ "$got" != "$exp" ]; then
		diffs=$((diffs + 1))
		if [ $diffs -le 30 ]; then
			echo "DIFF $voice | $text"
			echo "   windows: $exp"
			echo "   macos:   $got"
		fi
	fi
done < "$root/ds9/tests/apple-expected.txt"
echo "lines $total, differences $diffs"

echo "== iOS static library (arm64, iOS 17, synchronous)"
cd "$root/src"
sdk=$(xcrun --sdk iphoneos --show-sdk-path)
for f in speak_lib.cpp $common; do
	xcrun --sdk iphoneos clang++ $flags -arch arm64 -isysroot "$sdk" -miphoneos-version-min=17.0 \
		-DLIBRARY -DDS9_NO_ASYNC -c "$f" -o "$out/ios/${f%.cpp}.o" || exit 1
done
libtool -static -o "$out/ios/libespeak-ds9.a" "$out"/ios/*.o || exit 1
lipo -info "$out/ios/libespeak-ds9.a"
ls -l "$out/ios/libespeak-ds9.a"

[ $diffs -eq 0 ] || exit 1
