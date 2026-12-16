#!/usr/bin/env bash
# Builds There Was Traffic for every platform. Unity runs without a window.
#
#   tools/build.sh                         everything
#   tools/build.sh web mac                 only these: web mac windows linux android ios ios-simulator
#
# UNITY          the editor, if it is not where Unity Hub puts it
# GAME_PROJECT   another copy of game/, so that several platforms can be built at the same time
# GAME_BUILD_DIR where the players go (build/release)
set -euo pipefail
cd "$(dirname "$0")/.."
version=$(sed -n 's/^m_EditorVersion: //p' game/ProjectSettings/ProjectVersion.txt)
unity="${UNITY:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}"
project="${GAME_PROJECT:-$PWD/game}"
export GAME_BUILD_DIR="${GAME_BUILD_DIR:-$PWD/build/release}"
mkdir -p "$GAME_BUILD_DIR"

run() { # <build target> <method> <name of the log>
  local log="$GAME_BUILD_DIR/$3.log"
  "$unity" -batchmode -quit -projectPath "$project" -buildTarget "$1" -executeMethod "BuildGame.$2" -logFile "$log" || {
    grep -a -i -E 'error|exception|failed' "$log" | cut -c1-260 | tail -30
    exit 1
  }
  grep -a -m1 '\[BuildGame\]' "$log"
}

android() {
  # The key lives outside the repository. Keep a copy of it: updates have to be signed with the same one.
  local keys="${TRAFFIC_SIGNING:-$HOME/.config/there-was-traffic/signing}" player
  player="$(dirname "$unity")/../../../PlaybackEngines/AndroidPlayer"
  export JAVA_HOME="${JAVA_HOME:-$player/OpenJDK}"
  (umask 077; mkdir -p "$keys")
  case "$(cd "$keys" && pwd -P)/" in "$PWD/"*) echo "Keep the signing folder outside of this repository." >&2; exit 1 ;; esac
  if [[ ! -f "$keys/traffic.keystore" && ! -f "$keys/passphrase" ]]; then
    (umask 077
     openssl rand -hex 32 > "$keys/passphrase"
     "$JAVA_HOME/bin/keytool" -genkeypair -noprompt -alias traffic -keyalg RSA -keysize 3072 -sigalg SHA256withRSA -validity 14600 -storetype PKCS12 \
       -keystore "$keys/traffic.keystore" -storepass:file "$keys/passphrase" -keypass:file "$keys/passphrase" -dname "CN=There Was Traffic, O=Nearbycoder")
  fi
  [[ -s "$keys/traffic.keystore" && -s "$keys/passphrase" ]] || { echo "The signing folder $keys is incomplete." >&2; exit 1; }
  ANDROID_KEYSTORE="$keys/traffic.keystore" ANDROID_KEY_ALIAS=traffic ANDROID_KEYSTORE_PASS="$(cat "$keys/passphrase")" run Android Android android
}

xcode() { # <folder> <sdk> <destination>
  local log="$GAME_BUILD_DIR/xcode-$1.log" project app
  project=$(ls -d "$GAME_BUILD_DIR/$1/"*.xcodeproj) # Unity 7 names it after the game, and its scheme too
  # The system wants to know that a controller is welcome
  plutil -replace GCSupportsControllerUserInteraction -bool YES "$GAME_BUILD_DIR/$1/MainApp/Info.plist"
  plutil -replace GCSupportedGameControllers -json '[{"ProfileName":"ExtendedGamepad"}]' "$GAME_BUILD_DIR/$1/MainApp/Info.plist"
  xcodebuild -project "$project" -scheme "$(basename "$project" .xcodeproj)" -configuration Release -sdk "$2" -destination "$3" \
    -derivedDataPath "$GAME_BUILD_DIR/xcode-$1" CODE_SIGNING_ALLOWED=NO CODE_SIGNING_REQUIRED=NO CODE_SIGN_IDENTITY='' ENABLE_USER_SCRIPT_SANDBOXING=NO build > "$log" 2>&1 || {
    grep -i -E 'error:|failed' "$log" | cut -c1-260 | tail -30
    exit 1
  }
  app=$(ls -d "$GAME_BUILD_DIR/xcode-$1/Build/Products/Release-$2/"*.app)
  # The simulator starts an app without a signature, too, but then it shows black instead of the launch screen
  [[ "$2" != iphonesimulator ]] || codesign --force --deep --sign - "$app"
  echo "$app"
}

for platform in "${@:-all}"; do
  case "$platform" in
    all) "$0" web mac windows linux android ios ios-simulator ;;
    web) run WebGL Web web ;;
    mac) run StandaloneOSX Mac mac ;;
    windows) run StandaloneWindows64 Windows windows ;;
    linux) run StandaloneLinux64 Linux linux ;;
    android) android ;;
    ios) run iOS iOS ios; xcode ios iphoneos 'generic/platform=iOS' ;;
    ios-simulator) run iOS iOSSimulator ios-simulator; xcode ios-simulator iphonesimulator 'generic/platform=iOS Simulator' ;;
    *) echo "There is no platform called $platform." >&2; exit 2 ;;
  esac
done
