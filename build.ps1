$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /target:winexe /resource:actions.png,cat.png /out:CatCursor.exe Cat.cs Options.cs LiveRenderer.cs
if($LASTEXITCODE){throw "Build failed"}

