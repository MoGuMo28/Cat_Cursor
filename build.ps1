$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
$wpf="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF"
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /target:winexe /lib:$wpf /r:UIAutomationClient.dll,UIAutomationTypes.dll,WindowsBase.dll /resource:actions.png,cat.png /out:CatCursor.exe Cat.cs Options.cs LiveRenderer.cs Yarn.cs DragGesture.cs
if($LASTEXITCODE){throw "Build failed"}
