# Desktop builds

Run npm ci from the repository root using Node 24. Run npm run build for shared web assets. On Mac use npm run mac with Command Line Tools. On Windows run npm run icons followed by npm run tauri -w @cat/windows -- build --no-bundle. Run npm test with Edge or set BROWSER=chrome for Chrome. The legacy client keeps its original root entry point.
