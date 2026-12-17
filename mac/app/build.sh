#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
APP="$PWD/R1 Lettore.app"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources" .module-cache
xcrun clang -arch arm64 -Wall -Wextra -O2 -framework IOKit -framework CoreFoundation ../diagnostics/r1_hid.c -o "$APP/Contents/Resources/r1_hid"
xcrun swiftc -swift-version 5 -module-cache-path "$PWD/.module-cache" -O -framework AppKit main.swift -o "$APP/Contents/MacOS/R1Lettore"
cat > "$APP/Contents/Info.plist" <<'PLIST'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleExecutable</key><string>R1Lettore</string>
<key>CFBundleIdentifier</key><string>local.r1.lettore</string>
<key>CFBundleName</key><string>R1 Lettore</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>CFBundleShortVersionString</key><string>0.1</string>
<key>LSMinimumSystemVersion</key><string>14.0</string>
<key>NSHighResolutionCapable</key><true/>
</dict></plist>
PLIST
codesign --force --sign - "$APP/Contents/Resources/r1_hid"
codesign --force --sign - "$APP"
printf 'App creata: %s\n' "$APP"
