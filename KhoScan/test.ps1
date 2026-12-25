$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$dir = Join-Path $env:RUNNER_TEMP 'KhoScan install test'
function Run-Checked($exe, $params) {
    $proc = Start-Process -FilePath $exe -ArgumentList $params -PassThru -Wait
    if ($proc.ExitCode -ne 0) { throw "Failed: $exe ($($proc.ExitCode))" }
}
Run-Checked '.\dist\KhoScan-Setup.exe' ('/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR="' + $dir + '"')
if ((Get-FileHash "$dir\KhoScan.html").Hash -ne (Get-FileHash KhoScan.html).Hash) { throw 'HTML file mismatch' }
Run-Checked "$dir\KhoScan.exe" '--check'
$browser = "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe"
if (!(Test-Path $browser)) { $browser = "$env:ProgramFiles\Google\Chrome\Application\chrome.exe" }
$path = Join-Path $dir 'KhoScan.html'
$html = Get-Content $path -Encoding utf8 -Raw
$test = @'
<script>
try {
 document.getElementById('sample').click();
 document.getElementById('startDemo').click();
 if(records.length!==2 || records[0].qty!=='1/1'||records[1].qty!=='2/2'||records[1].loc!=='B-03-12'||records[0].code!=='0000101') throw Error('Sample mismatch');
 if(!document.getElementById('list').innerText.includes('1/1')) throw Error('Missing result');
 const probe = lookup('A;B;0000101;IGNORED;03/07;', db);
 if(probe.qty !== '03/07' || probe.loc !== 'A-01-03') throw Error('Field extraction mismatch');
 if(lookup('A;B;0000101;123;',db).state !== 3) throw Error('Missing quantity accepted');
 document.body.innerHTML='KHOSCAN_PASS';
} catch(ex) {document.body.textContent='FAIL '+ex.message}
</script>
'@
$testFile = Join-Path $dir 'test.html'
Set-Content $testFile -Value ($html.Replace('</html>', $test+'</html>')) -Encoding utf8
$url = ([System.Uri]::new($testFile)).AbsoluteUri
$dom = & $browser --headless --disable-gpu --no-first-run "--user-data-dir=$env:RUNNER_TEMP\KhoScanEdge" --dump-dom $url | Out-String
if (!$dom.Contains('>KHOSCAN_PASS</body>')) { throw "Browser smoke test failed: $($dom.Substring([Math]::Max(0,$dom.Length-250)))" }
Remove-Item -LiteralPath $testFile
Run-Checked "$dir\unins000.exe" '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART'
if (Test-Path "$dir\KhoScan.exe") { throw 'Uninstall failed' }
Write-Host 'Installation, launcher, sample scan and uninstall checks passed'
