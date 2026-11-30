#!/usr/bin/env bash
# Downloads what the spoken Sì/No answers need (docs/risposte-a-voce.md) into the Unity project:
#
#   Assets/Plugins/Vosk/{Linux,Windows,macOS}/   the Vosk speech recognition library (Apache 2.0)
#   Assets/StreamingAssets/Vosk/<model>/         the small Italian model, about 50 MB
#
# Both are ignored by git (unity/EchoQuestTest/.gitignore): run this once after cloning, and before a build.
# Without them the game still works; it simply does not listen for spoken answers.
#
# Usage (from anywhere in the repo):   tools/get_vosk.sh            # skips what is already there
#                                      tools/get_vosk.sh --force    # downloads again
set -euo pipefail

REPO="$(git -C "$(dirname "$0")" rev-parse --show-toplevel)"
ASSETS="$REPO/unity/EchoQuestTest/Assets"
PLUGINS="$ASSETS/Plugins/Vosk"
FORCE=0
[ "${1:-}" = "--force" ] && FORCE=1

TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT

# The native library comes from the official Python wheels on PyPI, which carry libvosk for each platform.
wheel() {  # wheel <version> <platform tag> <dest dir> <file inside the wheel>...
  local version="$1" platform="$2" dest="$3"; shift 3
  local existing="$1"
  [ "$existing" = "libvosk.dyld" ] && existing="libvosk.dylib"
  if [ "$FORCE" -eq 0 ] && [ -f "$dest/$existing" ]; then return; fi
  python3 -m pip download --quiet --no-deps --only-binary=:all: --platform "$platform" \
    --dest "$TMP/$platform" "vosk==$version"
  mkdir -p "$dest"
  for f in "$@"; do
    unzip -q -o -j "$TMP/$platform"/vosk-*.whl "vosk/$f" -d "$dest"
  done
  echo "Vosk library for $platform -> $dest"
}

wheel 0.3.45 manylinux_2_12_x86_64 "$PLUGINS/Linux" libvosk.so
wheel 0.3.45 win_amd64 "$PLUGINS/Windows" libvosk.dll libgcc_s_seh-1.dll libstdc++-6.dll libwinpthread-1.dll
wheel 0.3.42 macosx_10_6_universal2 "$PLUGINS/macOS" libvosk.dyld

# Unity loads macOS plugins by their .dylib name.
if [ -f "$PLUGINS/macOS/libvosk.dyld" ]; then mv -f "$PLUGINS/macOS/libvosk.dyld" "$PLUGINS/macOS/libvosk.dylib"; fi

# Official small models: https://alphacephei.com/vosk/models (Apache 2.0).
for MODEL_NAME in vosk-model-small-it-0.22 vosk-model-small-en-us-0.15; do
  MODEL_DIR="$ASSETS/StreamingAssets/Vosk/$MODEL_NAME"
  if [ "$FORCE" -eq 1 ] || [ ! -f "$MODEL_DIR/conf/model.conf" ]; then
    curl -fsSL -o "$TMP/model.zip" "https://alphacephei.com/vosk/models/$MODEL_NAME.zip"
    unzip -q "$TMP/model.zip" -d "$TMP"
    mkdir -p "$(dirname "$MODEL_DIR")"
    if [ -d "$MODEL_DIR" ]; then
      if [ "$FORCE" -eq 1 ]; then
        mv "$MODEL_DIR" "$TMP/previous-$MODEL_NAME"
      else
        echo "Incomplete model directory already exists: $MODEL_DIR; rerun with --force to replace it." >&2
        exit 1
      fi
    fi
    mv "$TMP/$MODEL_NAME" "$MODEL_DIR"
    echo "Speech model -> $MODEL_DIR"
  fi
done
echo "Vosk is ready for Italian and English."
