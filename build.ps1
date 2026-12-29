$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
node src/thumbnails.js
if($LASTEXITCODE){throw "Thumbnail build failed"}
$wpf="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF"
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /target:winexe /resource:assets/Fredoka-Regular.ttf,Fredoka-Regular.ttf /resource:assets/Fredoka-Bold.ttf,Fredoka-Bold.ttf /win32icon:assets\CatDesktop.ico /resource:assets\CatDesktop.ico,CatDesktop.ico /lib:$wpf /r:System.IO.Compression.dll,System.IO.Compression.FileSystem.dll,UIAutomationClient.dll,UIAutomationTypes.dll,WindowsBase.dll,Accessibility.dll /resource:assets\tray.png,tray.png /resource:assets\portraits.png,pets.png /resource:assets\actions.png,actions.png /out:CatCursor.exe src\*.cs
if($LASTEXITCODE){throw "Build failed"}
