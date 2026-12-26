param([string]$Directory = '.')
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
$tmp = Join-Path ([IO.Path]::GetTempPath()) ("MailDesk-" + [guid]::NewGuid().ToString('N'))
try {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
    $exe = Join-Path $Directory 'MailDesk.exe'
    $checksum = ((Get-Content (Join-Path $Directory 'SHA256SUMS') -Raw) -split '\s+')[0]
    if ((Get-FileHash $exe -Algorithm SHA256).Hash -ne $checksum) { throw 'Checksum mismatch' }
    $null = New-Item -ItemType Directory -Path $tmp
    Copy-Item $exe $tmp
    $check = Join-Path $tmp 'Checks.exe'
    & $csc /nologo /codepage:65001 /target:exe "/reference:$exe" "/out:$check" tests\Checks.cs
    if ($LASTEXITCODE) { throw 'Checks did not compile' }
    & $check
    if ($LASTEXITCODE) { throw 'MailDesk checks failed' }
} finally {
    if (Test-Path $tmp) { Remove-Item -Recurse -Force $tmp }
    Pop-Location
}
