$ErrorActionPreference="Stop"
$root = (Resolve-Path "$PSScriptRoot/../..").Path
Push-Location $root
try {
  $out = Join-Path $root "build/stable"
  $node = (Get-Command node.exe).Source
  if ((& $node -p "process.arch") -ne "x64") { throw "Use Node x64" }
  New-Item -ItemType Directory -Force -Path "$out/src","$out/runtime/node_modules/@napi-rs" | Out-Null
  New-Item -ItemType Directory -Force -Path build/art/assets | Out-Null
  Copy-Item assets/pets.png build/art/assets/
  Push-Location build/art
  try { node ../../scripts/thumbnails.js } finally { Pop-Location }
  if($LASTEXITCODE){throw "Thumbnail build failed"}
  $wpf="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF"
  & "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /target:winexe /resource:assets/Fredoka-Regular.ttf,Fredoka-Regular.ttf /resource:assets/Fredoka-Bold.ttf,Fredoka-Bold.ttf /win32icon:build/art/assets/CatDesktop.ico /resource:build/art/assets/CatDesktop.ico,CatDesktop.ico /lib:$wpf /r:System.IO.Compression.dll,System.IO.Compression.FileSystem.dll,UIAutomationClient.dll,UIAutomationTypes.dll,WindowsBase.dll,Accessibility.dll /resource:assets\tray.png,tray.png /resource:build/art/assets/portraits.png,pets.png /resource:build/art/assets/actions.png,actions.png /out:build/stable/CatCursor.exe legacy\windows\src\*.cs
  if($LASTEXITCODE){throw "Build failed"}

  Copy-Item -LiteralPath $node -Destination "$out/runtime/node.exe"
  Copy-Item -LiteralPath assets/Fredoka-OFL.txt -Destination $out
  Copy-Item -LiteralPath "$PSScriptRoot/animate.js" -Destination "$out/src"
  foreach ($name in "frame","rig","whaleGirl","whaleHead") {
    Copy-Item -LiteralPath "packages/engine/runtime/$name.js" -Destination "$out/src"
  }
  foreach ($pkg in "canvas","canvas-win32-x64-msvc") {
    Copy-Item -LiteralPath "node_modules/@napi-rs/$pkg" -Destination "$out/runtime/node_modules/@napi-rs" -Recurse -Force
  }
  Write-Host "Built $out/CatCursor.exe"
} finally { Pop-Location }
