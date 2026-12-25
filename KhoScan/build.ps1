$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
$csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
$iscc = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
if (!(Test-Path $iscc)) { $iscc = (Get-Command ISCC.exe).Source }
& $csc /nologo /target:winexe /platform:anycpu /codepage:65001 /optimize+ /win32icon:KhoScan.ico /reference:System.Windows.Forms.dll /out:KhoScan.exe KhoScan.cs
if ($LASTEXITCODE) { throw "C# build failed" }
& $iscc KhoScan.iss
if ($LASTEXITCODE) { throw "Inno Setup build failed" }
