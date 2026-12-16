#!/usr/bin/env bash
# Packs the finished players from tools/build.sh into the files of a release, with checksums.
#
#   tools/package.sh            build/release/* -> build/assets/ThereWasTraffic-*
set -euo pipefail
cd "$(dirname "$0")/.."
export COPYFILE_DISABLE=1
name=ThereWasTraffic from="${GAME_BUILD_DIR:-$PWD/build/release}" out="$PWD/build/assets"
work=$(mktemp -d "${TMPDIR:-/tmp}/traffic.XXXXXX"); trap 'rm -rf "$work"' EXIT
rm -rf "$out"; mkdir -p "$out"

copy() { mkdir -p "$2"; rsync -a --exclude .DS_Store --exclude '*.pdb' --exclude '*.dSYM' --exclude '*BackUpThisFolder*' --exclude '*DoNotShip*' --exclude '*_BurstDebugInformation*' "$1/" "$2/"; }

app="$from/mac/There Was Traffic.app"
codesign --verify --deep --strict "$app"
[[ " $(lipo -archs "$app/Contents/MacOS/"*) " == *" arm64 "* ]]
ditto -c -k --keepParent --norsrc --noextattr --noqtn "$app" "$out/$name-macOS.zip"

copy "$from/windows" "$work/windows/$name"; test -s "$work/windows/$name/$name.exe"
(cd "$work/windows" && zip -Xqr "$out/$name-Windows.zip" "$name")

copy "$from/linux" "$work/linux/$name"; chmod +x "$work/linux/$name/$name.x86_64"
(cd "$work/linux" && tar --no-xattrs --no-mac-metadata --uid 0 --gid 0 --uname root --gname root -czf "$out/$name-Linux.tar.gz" "$name")

install -m 644 "$from/android/$name.apk" "$out/$name-Android.apk"

for kind in "ios iphoneos phone/Payload" "ios-simulator iphonesimulator simulator"; do
  read -r folder sdk to <<< "$kind"
  player=$(ls -d "$from/xcode-$folder/Build/Products/Release-$sdk/"*.app); inside="$work/$to/$(basename "$player")"
  copy "$player" "$inside"; test ! -e "$inside/embedded.mobileprovision"
  [[ "$sdk" != iphonesimulator ]] || codesign --verify --deep --strict "$inside"
done
(cd "$work/phone" && zip -Xqr "$out/$name-iOS-unsigned.ipa" Payload)
(cd "$work/simulator" && zip -Xqr "$out/$name-iOS-Simulator.zip" ./*.app)

copy "$from/web" "$work/web/$name-Web"; cp docs/Web.txt "$work/web/$name-Web/README.txt"
(cd "$work/web" && zip -Xqr "$out/$name-Web.zip" "$name-Web")

mkdir -p "$work/music/$name-Soundtrack"; art/.venv/bin/python art/audio/soundtrack.py "$work/music/$name-Soundtrack"
(cd "$work/music" && zip -Xqr "$out/$name-Soundtrack.zip" "$name-Soundtrack")

cd "$out"
for file in *.zip *.ipa *.apk; do unzip -tq "$file" > /dev/null; done
tar -tzf "$name-Linux.tar.gz" > /dev/null
shasum -a 256 "$name"-* > SHA256SUMS.txt
ls -lh | awk 'NR > 1 { print $5, $9 }'
