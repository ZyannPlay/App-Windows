# Diagnóstico rápido del PC para GameBoost. Pega la salida a Claude si algo falla.
Write-Host "== .NET SDK ==";         dotnet --list-sdks
Write-Host "`n== GPU ==";            Get-CimInstance Win32_VideoController | Select-Object Name, DriverVersion | Format-Table -AutoSize
Write-Host "== NVAPI ==";            if (Test-Path "$env:WINDIR\System32\nvapi64.dll") { "nvapi64.dll encontrado" } else { "nvapi64.dll NO encontrado" }
Write-Host "`n== Plan de energía =="; powercfg /getactivescheme
Write-Host "`n== Rango de gamma ==";
$v = (Get-ItemProperty "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\ICM" -ErrorAction SilentlyContinue).GdiIcmGammaRange
if ($v) { "GdiIcmGammaRange = $v" } else { "GdiIcmGammaRange no definido (rango limitado por defecto)" }
Write-Host "`n== HDR (aprox.) ==";
Get-ItemProperty "HKCU:\Software\Microsoft\Windows\CurrentVersion\VideoSettings" -ErrorAction SilentlyContinue | Select-Object EnableHDRForPlayback | Format-List
Write-Host "== Windows =="; [System.Environment]::OSVersion.VersionString
