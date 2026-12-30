$ErrorActionPreference = "Stop"

$root = $PSScriptRoot
$lhmDir = Join-Path $root "vendor\lhm"
$lhmZip = Join-Path $lhmDir "LibreHardwareMonitor.zip"
$lhmApp = Join-Path $lhmDir "app"
$lhmUrl = "https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/releases/download/v0.9.6/LibreHardwareMonitor.zip"
$lhmSha256 = "086D9F1B5A99E643EDC2CFAAAC16051685B551E4C5AC0B32A57C58C0E529C001"

$pawnDir = Join-Path $root "deps"
$pawnFile = Join-Path $pawnDir "PawnIO_setup.exe"
$pawnUrl = "https://github.com/namazso/PawnIO.Setup/releases/download/2.2.0/PawnIO_setup.exe"
$pawnSha256 = "1F519A22E47187F70A1379A48CA604981C4FCF694F4E65B734AAA74A9FBA3032"

New-Item -ItemType Directory -Path $lhmDir -Force | Out-Null
New-Item -ItemType Directory -Path $pawnDir -Force | Out-Null

function Get-VerifiedFile {
    param(
        [string]$Url,
        [string]$Destination,
        [string]$Sha256,
        [string]$Label
    )

    $valid = $false
    if (Test-Path $Destination) {
        $actual = (Get-FileHash -Path $Destination -Algorithm SHA256).Hash
        $valid = $actual -eq $Sha256
    }
    if (-not $valid) {
        Write-Host "Downloading $Label..."
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest -Uri $Url -OutFile $Destination -UseBasicParsing -Headers @{
            "User-Agent" = "TempWatch-build"
        }
    }
    $actual = (Get-FileHash -Path $Destination -Algorithm SHA256).Hash
    if ($actual -ne $Sha256) {
        throw "$Label SHA256 mismatch. Expected $Sha256, got $actual."
    }
}

if (-not (Test-Path (Join-Path $lhmApp "LibreHardwareMonitorLib.dll"))) {
    Get-VerifiedFile -Url $lhmUrl -Destination $lhmZip -Sha256 $lhmSha256 -Label "LibreHardwareMonitor 0.9.6"
    if (Test-Path $lhmApp) {
        Remove-Item $lhmApp -Recurse -Force
    }
    Expand-Archive -Path $lhmZip -DestinationPath $lhmApp -Force
}

Get-VerifiedFile -Url $pawnUrl -Destination $pawnFile -Sha256 $pawnSha256 -Label "PawnIO 2.2.0"
Write-Host "Dependencies are ready."
