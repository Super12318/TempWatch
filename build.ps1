$ErrorActionPreference = "Stop"

$root = $PSScriptRoot
$out = Join-Path $root "dist\TempWatch"
$src = Join-Path $root "src\TempWatch"
$lhm = Join-Path $root "vendor\lhm\app"

if (-not (Test-Path (Join-Path $lhm "LibreHardwareMonitorLib.dll"))) {
    & (Join-Path $root "fetch-deps.ps1")
}

if (Test-Path $out) {
    Remove-Item -Path $out -Recurse -Force
}
New-Item -ItemType Directory -Path $out | Out-Null
New-Item -ItemType Directory -Path (Join-Path $out "deps") | Out-Null
New-Item -ItemType Directory -Path (Join-Path $out "licenses") | Out-Null
New-Item -ItemType Directory -Path (Join-Path $out "assets") | Out-Null

Copy-Item -Path (Join-Path $lhm "*.dll") -Destination $out
Copy-Item -Path (Join-Path $root "deps\PawnIO_setup.exe") -Destination (Join-Path $out "deps")
Copy-Item -Path (Join-Path $root "README.md") -Destination $out
Copy-Item -Path (Join-Path $root "THIRD-PARTY-NOTICES.md") -Destination $out
Copy-Item -Path (Join-Path $root "licenses\MPL-2.0.txt") -Destination (Join-Path $out "licenses")
Copy-Item -Path (Join-Path $root "licenses\GPL-2.0.txt") -Destination (Join-Path $out "licenses")
Copy-Item -Path (Join-Path $root "assets\screenshot-overview.png") -Destination (Join-Path $out "assets")

$config = @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <startup>
    <supportedRuntime version="v4.0" sku=".NETFramework,Version=v4.7.2" />
  </startup>
  <runtime>
    <assemblyBinding xmlns="urn:schemas-microsoft-com:asm.v1">
      <dependentAssembly>
        <assemblyIdentity name="System.Resources.Extensions" publicKeyToken="cc7b13ffcd2ddd51" culture="neutral" />
        <bindingRedirect oldVersion="0.0.0.0-10.0.0.3" newVersion="10.0.0.3" />
      </dependentAssembly>
    </assemblyBinding>
  </runtime>
</configuration>
"@
Set-Content -Path (Join-Path $out "TempWatch.exe.config") -Value $config -Encoding UTF8

$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$sources = Get-ChildItem -Path $src -Filter "*.cs" | ForEach-Object { "`"$($_.FullName)`"" }
$compilerArgs = @(
    "/nologo",
    "/target:winexe",
    "/platform:x64",
    "/optimize+",
    "/win32icon:`"$root\assets\app.ico`"",
    "/win32manifest:`"$src\app.manifest`"",
    "/out:`"$out\TempWatch.exe`"",
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll",
    "/r:`"$lhm\LibreHardwareMonitorLib.dll`""
) + $sources

& $csc @compilerArgs
if ($LASTEXITCODE -ne 0) {
    throw "C# compilation failed with exit code $LASTEXITCODE"
}

Write-Host "Built $out\TempWatch.exe"
