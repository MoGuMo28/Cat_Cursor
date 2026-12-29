# Cat Cursor Next

This branch contains a Tauri 2 preview. The original Windows client remains at the repository root. The two apps have independent settings. Quit the original tray app before trying Next so only one process controls the pointer.

## Windows x64

Extract [CatCursor-Windows-x64.zip](CatCursor-Windows-x64.zip) and run CatCursor-Next.exe. Requires WebView2. Close hides settings. Click the tray icon to open the menu and choose Quit to exit. System is the initial cursor for this preview. Custom cursor modes temporarily change Windows cursors and start a restore helper.

## Build

Run commands in app/ with Node 24, Rust stable and the native Tauri dependencies for the target.

    npm ci
    npm run icons
    npm run build
    npm test
    npm run tauri build -- --no-bundle

The browser smoke suite uses Edge. It exercises the shared renderer for all eight pets, the 16 action thumbnails, library import/reset, mobile interaction, floating view and simulated desktop input. Use cargo test --lib in src-tauri for the Windows shape tests.

On an Apple Silicon Mac, install the aarch64-apple-darwin Rust target and run npm run tauri build -- --target aarch64-apple-darwin --bundles app. The transparent overlay uses the macOS private API setting. This preview uses the system cursor on Mac. The build is intended for direct testing, without notarization.

## Native macOS preview

For a local AppKit and WKWebView build with Node 24 and the macOS Command Line Tools, run these commands in app/. This preview uses the shared web renderer with a separate bundle identifier and preferences. It does not require Rust.

    npm ci --prefix ..
    npm ci
    bash macos/build.sh
    preview="src-tauri/target/mac-preview/Cat Cursor Preview.app"
    "$preview/Contents/MacOS/CatCursor" --smoke-test
    open "$preview"

The smoke test briefly opens the desktop windows, checks pet rendering, input polling, click-through configuration and settings expansion, then exits. Click the menu bar icon for Settings or Quit. The app is signed locally for development and is not notarized.

## Mobile

Use the mobile jobs in ../.github/workflows/cat-cross.yml for the complete command order. Regenerate platform projects with the pinned CLI, then apply the platform files before building. Generated native projects are ignored.

- Android ARM64 uses the generated SDK requirements, a JDK and NDK. Run npm run tauri android init -- --ci, node mobile/android.cjs and npm run tauri android build -- --debug --apk --target aarch64. The Actions tab offers Start overlay and Stop overlay. Grant overlay access only if wanted. Restart the overlay after changing pets. It uses a local WebView, a persistent service notification and a small draggable surface. It never reads touches in other apps.
- iOS needs macOS and Xcode. Run npm run tauri ios init -- --ci, ruby mobile/ios.rb and npm run tauri ios build -- --target aarch64-sim --debug. The WidgetKit extension targets iOS 17+, rotates the seven animal portraits hourly and opens the app when tapped. Device distribution requires signing. No cross-app overlay.
- In the app, tap the pet to strike, drag to move or touch the background to chase. Tap the scene to leave action preview.

## Verification boundaries

Test native click-through, multiple screen scales, drag recognition, cursor recovery, sound timing and permission revocation on real devices before merging. The APK, Mac app and iOS extension require separate build and device verification. Finder drag recognition and custom Mac cursors are not implemented. The preview does not yet match all Windows shortcuts and library controls. PNG sequences use 16 fps. Configuration is independent of the stable client.
