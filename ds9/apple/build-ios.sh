#!/bin/bash
# build-ios.sh -- runs on a GitHub macOS runner (job "ios"): the Xcode project from ios/project.yml
# (XcodeGen), the app with its speech synthesis extension for iPhone, unsigned, then an ad-hoc
# signature with the entitlements (the app group), so that Sideloadly or AltStore can sign it again
# with a free Apple ID. Output: out/ios/EspeakDS9.ipa
set -eu
root=$(cd "$(dirname "$0")/../.." && pwd)
cd "$root/ios"
brew list xcodegen >/dev/null 2>&1 || brew install xcodegen
xcodegen generate
xcodebuild -project EspeakDS9.xcodeproj -target EspeakDS9 -configuration Release -sdk iphoneos \
	CODE_SIGNING_ALLOWED=NO SYMROOT="$root/out/ios/build" build | tail -40
app="$root/out/ios/build/Release-iphoneos/EspeakDS9.app"
ls -la "$app" "$app/PlugIns"
codesign -f -s - --entitlements Extension/EspeakDS9Voice.entitlements "$app/PlugIns/EspeakDS9Voice.appex"
codesign -f -s - --entitlements App/EspeakDS9.entitlements "$app"
codesign -d --entitlements - "$app" 2>/dev/null | head -20
cd "$root/out/ios"
rm -rf Payload EspeakDS9.ipa
mkdir Payload
cp -R "$app" Payload/
zip -qr EspeakDS9.ipa Payload
ls -l EspeakDS9.ipa
