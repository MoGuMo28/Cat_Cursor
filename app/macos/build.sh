#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
npm run build
npm run icons
app="$PWD/src-tauri/target/mac-preview/Cat Cursor Preview.app"
mkdir -p "$app/Contents/"{MacOS,Resources}
# Generate the original artwork in an isolated directory (the script also writes an ICO).
work="$PWD/src-tauri/target/mac-preview/art"
mkdir -p "$work/assets"
cp ../assets/pets.png "$work/assets/"
generator="$PWD/../src/thumbnails.js"
(cd "$work" && node "$generator")
cp "$work/assets/actions.png" "$work/assets/portraits.png" macos/desktop.css "$app/Contents/Resources/"
cp dist/* src-tauri/icons/icon.icns "$app/Contents/Resources/"
cp macos/Info.plist "$app/Contents/"
sed 's|</head>|<link rel="stylesheet" href="desktop.css"></head>|' dist/index.html > "$app/Contents/Resources/index.html"
swiftc -swift-version 5 -O macos/main.swift macos/Yarn.swift -o "$app/Contents/MacOS/CatCursor"
codesign --force --sign - "$app"
echo "$app"
