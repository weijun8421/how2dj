#!/bin/zsh
set -euo pipefail

SCRIPT_DIR="${0:A:h}"
MACOS_DIR="${SCRIPT_DIR:h}"
OUTPUT_DIR="${1:-$MACOS_DIR/dist}"
ARCH="$(uname -m)"
DMG_PATH="$OUTPUT_DIR/HOW2DJ-macOS-$ARCH.dmg"
STAGE_ROOT="$MACOS_DIR/.build/dmg-root"
TEMP_ISO="$MACOS_DIR/.build/HOW2DJ-dmg-source.iso"

mkdir -p "$OUTPUT_DIR"
"$SCRIPT_DIR/build-app.sh" "$STAGE_ROOT"
cp "$MACOS_DIR/README_MACOS.md" "$STAGE_ROOT/使用说明.md"
rm -rf "$STAGE_ROOT/Applications"
ln -s /Applications "$STAGE_ROOT/Applications"

rm -f "$DMG_PATH"
echo "==> Creating disk image"
rm -f "$TEMP_ISO"
hdiutil makehybrid \
  -hfs \
  -iso \
  -joliet \
  -default-volume-name "HOW 2 DJ" \
  -o "$TEMP_ISO" \
  "$STAGE_ROOT" >/dev/null
hdiutil convert "$TEMP_ISO" -format UDZO -o "$DMG_PATH" >/dev/null
rm -f "$TEMP_ISO"

echo "Built: $DMG_PATH"
