# Windows stable

The .NET Framework application stays at the repository root. Keep CatCursor.exe, build.ps1, src and assets together. The desktop renderer starts src/animate.js, which loads src/frame.js. The shared TypeScript wrapper uses that same frame factory. Do not relocate those runtime files until the portable distribution passes a clean Windows launch. Its settings.xml and library directory are separate from the new clients.
