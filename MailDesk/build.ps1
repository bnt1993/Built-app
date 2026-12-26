param([string]$Output = 'dist')
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
    $null = New-Item -ItemType Directory -Force -Path $Output
    $exe = Join-Path $Output 'MailDesk.exe'
    $arguments = @(
        '/nologo', '/platform:anycpu', '/target:winexe', '/codepage:65001', '/optimize+',
        '/win32icon:MailDesk.ico', "/out:$exe",
        '/reference:System.Core.dll,System.dll,System.Drawing.dll,System.Windows.Forms.dll,Microsoft.CSharp.dll,System.Xml.dll,System.Security.dll,System.Runtime.Serialization.dll',
        '/resource:web\index.html,index.html', '/resource:web\style.css,style.css',
        '/resource:web\app.js,app.js', '/resource:web\mark.svg,mark.svg',
        'Store.cs', 'Engine.cs', 'Server.cs', 'Desktop.cs'
    )
    & $csc @arguments
    if ($LASTEXITCODE) { throw 'Build failed' }
    $hash = (Get-FileHash -Algorithm SHA256 -Path $exe).Hash.ToLowerInvariant()
    Set-Content (Join-Path $Output 'SHA256SUMS') "$hash  MailDesk.exe" -Encoding ASCII
    Write-Host "Built $exe"
} finally { Pop-Location }
