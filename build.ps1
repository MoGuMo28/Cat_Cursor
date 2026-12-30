$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
$out = Join-Path $PSScriptRoot "build/stable"
$node = (Get-Command node.exe).Source
if ((& $node -p "process.arch") -ne "x64") { throw "Use Node x64" }
New-Item -ItemType Directory -Force -Path "$out/src","$out/runtime/node_modules/@napi-rs" | Out-Null
New-Item -ItemType Directory -Force -Path build/art/assets | Out-Null
Copy-Item assets/pets.png build/art/assets/
Push-Location build/art
try { node ../../src/thumbnails.js } finally { Pop-Location }
if($LASTEXITCODE){throw "Thumbnail build failed"}
$wpf="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF"
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /target:winexe /resource:assets/Fredoka-Regular.ttf,Fredoka-Regular.ttf /resource:assets/Fredoka-Bold.ttf,Fredoka-Bold.ttf /win32icon:build/art/assets/CatDesktop.ico /resource:build/art/assets/CatDesktop.ico,CatDesktop.ico /lib:$wpf /r:System.IO.Compression.dll,System.IO.Compression.FileSystem.dll,UIAutomationClient.dll,UIAutomationTypes.dll,WindowsBase.dll,Accessibility.dll /resource:assets\tray.png,tray.png /resource:build/art/assets/portraits.png,pets.png /resource:build/art/assets/actions.png,actions.png /out:build/stable/CatCursor.exe src\*.cs
if($LASTEXITCODE){throw "Build failed"}

Copy-Item -LiteralPath $node -Destination "$out/runtime/node.exe"
Copy-Item -LiteralPath assets/Fredoka-OFL.txt -Destination $out
foreach ($name in "animate","frame","rig","whaleGirl","whaleHead") {
  Copy-Item -LiteralPath "src/$name.js" -Destination "$out/src"
}
foreach ($pkg in "canvas","canvas-win32-x64-msvc") {
  Copy-Item -LiteralPath "node_modules/@napi-rs/$pkg" -Destination "$out/runtime/node_modules/@napi-rs" -Recurse -Force
}
Write-Host "Built $out/CatCursor.exe"
