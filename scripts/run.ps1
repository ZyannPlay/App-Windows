# Compila y abre GameBoost en modo Debug.
$ErrorActionPreference = "Stop"
Set-Location (Join-Path $PSScriptRoot "..")
dotnet run --project src/GameBoost.App
