#!/usr/bin/env bash
# Exports the game for players (no Godot or .NET SDK needed to run it; the .NET runtime ships inside):
#   builds/windows/BlackKnights.exe (+ BlackKnights.pck and the data_* folder next to it),
#   zipped as builds/BlackKnights-windows.zip to send around
#   builds/macos/BlackKnights.zip   (BlackKnights.app inside)
# Needs Godot 4.6.1 .NET with its export templates installed (Editor -> Manage Export Templates).
# Usage: scripts/export-game.sh [windows|macos|all]   (default: all). GODOT=<path> overrides the editor binary.
set -euo pipefail
cd "$(dirname "$0")/.."

godot="${GODOT:-/Applications/Godot_mono.app/Contents/MacOS/Godot}"
[ -x "$godot" ] || godot="$HOME/Desktop/Godot_mono.app/Contents/MacOS/Godot"
target="${1:-all}"

./scripts/pack-libs.sh
dotnet build black-knights -c ExportRelease -v quiet --nologo

export_preset() {
  local preset="$1" folder="$2"
  rm -rf "builds/$folder" && mkdir -p "builds/$folder"
  "$godot" --headless --path black-knights --export-release "$preset"
  echo "Exported $preset to builds/$folder/"
}

zip_windows() {
  rm -f builds/BlackKnights-windows.zip
  (cd builds/windows && zip -qr ../BlackKnights-windows.zip .)
  echo "Zipped to builds/BlackKnights-windows.zip"
}

case "$target" in
  windows) export_preset Windows windows; zip_windows ;;
  macos) export_preset macOS macos ;;
  all) export_preset Windows windows; zip_windows; export_preset macOS macos ;;
  *) echo "Unknown target '$target' (windows, macos or all)" >&2; exit 1 ;;
esac
