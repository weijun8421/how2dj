#!/bin/zsh
set -euo pipefail

SCRIPT_DIR="${0:A:h}"
MACOS_DIR="${SCRIPT_DIR:h}"
REPO_DIR="${MACOS_DIR:h}"
OUTPUT_DIR="${1:-$MACOS_DIR/dist}"
APP_PATH="$OUTPUT_DIR/HOW2DJ.app"

mkdir -p "$MACOS_DIR/.build/clang-module-cache" "$MACOS_DIR/.build/swift-module-cache" "$OUTPUT_DIR"
export CLANG_MODULE_CACHE_PATH="$MACOS_DIR/.build/clang-module-cache"
export SWIFTPM_MODULECACHE_OVERRIDE="$MACOS_DIR/.build/swift-module-cache"

echo "==> Building HOW2DJ (release)"
cd "$MACOS_DIR"
find "$MACOS_DIR/.build" -type d -name "HOW2DJ.dSYM" -print0 2>/dev/null | xargs -0 rm -rf -- 2>/dev/null || true
swift build --disable-sandbox --build-system native -c release

BIN_PATH="$(swift build --disable-sandbox --build-system native -c release --show-bin-path)/HOW2DJ"
if [[ ! -x "$BIN_PATH" ]]; then
  echo "Build completed but executable was not found: $BIN_PATH" >&2
  exit 1
fi

echo "==> Creating app bundle"
rm -rf "$APP_PATH"
mkdir -p "$APP_PATH/Contents/MacOS" "$APP_PATH/Contents/Resources"
cp "$BIN_PATH" "$APP_PATH/Contents/MacOS/HOW2DJ"
chmod +x "$APP_PATH/Contents/MacOS/HOW2DJ"
cp "$REPO_DIR/windows/penguin.jpg" "$APP_PATH/Contents/Resources/penguin.jpg"

sips -s format icns -z 512 512 "$REPO_DIR/windows/penguin.jpg" --out "$APP_PATH/Contents/Resources/AppIcon.icns" >/dev/null

cat > "$APP_PATH/Contents/Info.plist" <<'PLIST'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleDevelopmentRegion</key>
    <string>zh_CN</string>
    <key>CFBundleDisplayName</key>
    <string>HOW 2 DJ</string>
    <key>CFBundleExecutable</key>
    <string>HOW2DJ</string>
    <key>CFBundleIconFile</key>
    <string>AppIcon</string>
    <key>CFBundleIdentifier</key>
    <string>io.github.weijun8421.how2dj.macos</string>
    <key>CFBundleInfoDictionaryVersion</key>
    <string>6.0</string>
    <key>CFBundleName</key>
    <string>HOW2DJ</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>CFBundleShortVersionString</key>
    <string>2.1.0</string>
    <key>CFBundleVersion</key>
    <string>210</string>
    <key>LSApplicationCategoryType</key>
    <string>public.app-category.music</string>
    <key>LSMinimumSystemVersion</key>
    <string>14.0</string>
    <key>NSHighResolutionCapable</key>
    <true/>
    <key>NSPrincipalClass</key>
    <string>NSApplication</string>
    <key>NSHumanReadableCopyright</key>
    <string>MIT License · Based on weijun8421/how2dj</string>
</dict>
</plist>
PLIST

echo "==> Signing (ad-hoc)"
codesign --force --deep --sign - "$APP_PATH" >/dev/null

echo "Built: $APP_PATH"
