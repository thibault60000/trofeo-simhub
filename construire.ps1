# Builds dist\ (.NET publish) and packages the NSIS user-level installer.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

if (Test-Path dist) { Remove-Item dist -Recurse -Force }
dotnet publish -c Release -o dist --nologo -v q
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$nsis = (Get-Command makensis -ErrorAction SilentlyContinue).Source
if (-not $nsis) { $nsis = "$env:LOCALAPPDATA\tauri\NSIS\makensis.exe" }
if (-not $nsis -or -not (Test-Path $nsis)) {
    Write-Error "NSIS (makensis.exe) not found in PATH. Install NSIS to build the Windows installer."
    exit 1
}

& $nsis /V2 /INPUTCHARSET UTF8 installateur.nsi
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Get-Item Installer-*.exe | Sort-Object LastWriteTime | Select-Object -Last 1 Name, Length
