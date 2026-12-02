#!/usr/bin/env bash
# Build the Quest APK headlessly and/or install it on a USB-connected headset.
#   tools/quest.sh          build + install + launch
#   tools/quest.sh build    build only
#   tools/quest.sh install  install + launch the existing APK
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
UNITY_VERSION="${UNITY_VERSION:-6000.6.11f1}"
EDITOR_DIR="/Applications/Unity/Hub/Editor/$UNITY_VERSION"
UNITY="$EDITOR_DIR/Unity.app/Contents/MacOS/Unity"
ADB="${ADB:-$EDITOR_DIR/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb}"
APK="$ROOT/Builds/MonkSync.apk"
PACKAGE="com.monksync.game"
LOG="$ROOT/Builds/build.log"

build() {
  mkdir -p "$ROOT/Builds"
  echo "Building with Unity $UNITY_VERSION (log: $LOG)..."
  if ! "$UNITY" -batchmode -nographics -quit -projectPath "$ROOT" -buildTarget Android \
      -executeMethod Monk.EditorTools.QuestBuild.BuildFromCommandLine -logFile "$LOG"; then
    echo "Build failed. Errors:"; grep -E "error CS|\[QuestBuild\]|Exception|BuildFailed" "$LOG" | tail -40
    exit 1
  fi
  grep "\[QuestBuild\]" "$LOG" | tail -5
}

install() {
  [[ -f "$APK" ]] || { echo "No APK at $APK"; exit 1; }
  "$ADB" start-server >/dev/null
  # Pick a headset with ANDROID_SERIAL=<serial or ip:5555> when several are attached (USB + Wi-Fi).
  if [[ -n "${ANDROID_SERIAL:-}" ]]; then
    [[ "$ANDROID_SERIAL" == *:* ]] && "$ADB" connect "$ANDROID_SERIAL" >/dev/null || true
    [[ "$("$ADB" get-state 2>/dev/null)" == device ]] || { echo "$ANDROID_SERIAL not connected/authorised."; "$ADB" devices; exit 1; }
  elif ! "$ADB" devices | awk 'NR>1 && $2=="device"' | grep -q .; then
    echo "No authorised headset. Plug it in, enable developer mode, accept 'Allow USB debugging' in the headset."
    "$ADB" devices; exit 1
  fi
  "$ADB" install -r "$APK"
  "$ADB" shell monkey -p "$PACKAGE" -c android.intent.category.LAUNCHER 1 >/dev/null
  echo "Installed and launched $PACKAGE."
}

case "${1:-all}" in
  build) build ;;
  install) install ;;
  all) build; install ;;
  *) echo "usage: $0 [build|install|all]"; exit 2 ;;
esac
