#!/bin/bash
set -eu
cd "$(dirname "$0")/../.."
npm run build
npm run icons
app="$PWD/build/macos/Cat Cursor Preview.app"
mkdir -p "$app/Contents/"{MacOS,Resources}
cp dist/* apps/windows/src-tauri/icons/icon.icns "$app/Contents/Resources/"
cp apps/macos/Info.plist "$app/Contents/"
swiftc -swift-version 5 -O apps/macos/main.swift apps/macos/Yarn.swift apps/macos/DesktopCursor.swift -o "$app/Contents/MacOS/CatCursor"
codesign --force --sign - "$app"
echo "$app"
