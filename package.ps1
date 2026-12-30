param(
    [string]$Version = "1.0.0"
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot

& (Join-Path $root "build.ps1")

$out = Join-Path $root "dist\TempWatch"
$data = Join-Path $out "data"
if (Test-Path $data) {
    Remove-Item $data -Recurse -Force
}

$zip = Join-Path $root ("dist\TempWatch-v{0}-win64.zip" -f $Version)
if (Test-Path $zip) {
    Remove-Item $zip -Force
}
Compress-Archive -Path (Join-Path $out "*") -DestinationPath $zip -CompressionLevel Optimal
Write-Host "Packaged $zip"
