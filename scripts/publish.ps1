# Genera dist\GameBoost.exe (un solo archivo, no necesita .NET instalado para ejecutarse).
$ErrorActionPreference = "Stop"
Set-Location (Join-Path $PSScriptRoot "..")
dotnet test tests/GameBoost.Core.Tests -c Release
dotnet publish src/GameBoost.App -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist
Write-Host "`nListo: $(Resolve-Path dist\GameBoost.exe)" -ForegroundColor Green
