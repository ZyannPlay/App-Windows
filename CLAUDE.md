# GameBoost — contexto para Claude

Launcher de juegos para Windows (C# / .NET 8 / WPF). El usuario habla español: la UI,
los mensajes y los commits en español. Usuario con GPU **NVIDIA**.

## Comandos

- Build: `dotnet build GameBoost.sln`
- Tests: `dotnet test tests/GameBoost.Core.Tests`
- Ejecutar: `dotnet run --project src/GameBoost.App` (o `scripts/run.ps1`)
- Exe único: `scripts/publish.ps1` → `dist/GameBoost.exe`
- Diagnóstico del PC: `scripts/check-env.ps1`
- Log de la app: `%AppData%\GameBoost\gameboost.log` — léelo para depurar.

## Arquitectura

- `GameBoost.Core` — toda la lógica, sin WPF.
  - `Services/GameSessionManager` — orquesta: aplica perfil → lanza → vigila proceso
    (polling cada 2 s, `Process.GetProcessesByName`) → restaura al cerrarse (3 fallos seguidos).
    También detección automática de juegos abiertos desde otros launchers.
  - `Services/StateBackup` — **regla de oro**: todo cambio guarda el valor original en
    `pending-restore.json` ANTES de aplicarse. `RecoverFromCrash()` al arrancar.
  - `Display/GammaRampBuilder` — lógica pura de la curva (testeada). `GammaController` = P/Invoke
    `Get/SetDeviceGammaRamp` por monitor. `DisplayManager` = aplicar/restaurar con respaldo.
  - `Display/NvidiaVibrance` + `Native/NvApi` — NVAPI vía `nvapi_QueryInterface` con IDs
    (Initialize 0x0150E828, EnumNvidiaDisplayHandle 0x9ABDD40D, GetDVCInfo 0x4085DE45,
    SetDVCLevel 0x172409B4). Panel NVIDIA 50% = nivel mín, 100% = máx.
  - `Optimization/` — `PowerPlan` (powercfg, parseo de GUID independiente del idioma),
    `RegistryTweaks` (solo HKCU, reversibles), `BackgroundApps` (lista de protegidos).
- `GameBoost.App` — WPF, code-behind en `MainWindow.xaml.cs`, `GlobalHotkey` (RegisterHotKey).
  Manifest `asInvoker` a propósito (los juegos no deben heredar admin).

## Principios

- Nada que inyecte código en juegos ni overlays (anti-cheat). Nada de "limpiadores de RAM"
  ni tweaks placebo. Cada optimización debe ser medible y reversible.
- Nunca prioridad Realtime. Nunca cerrar procesos de la lista `Protected`.
- Lógica nueva testeable → en Core, sin dependencias de Windows, con tests.

## Estado (v0.1)

Escrito en un entorno Linux en la nube: Core compila y los 21 tests pasan allí; la app WPF
se compila en GitHub Actions (windows-latest). **Nada se ha probado aún en hardware real.**

Pendiente de verificar en el PC del usuario (en este orden):
1. La app abre, se pueden añadir perfiles y se guardan en `settings.json`.
2. Vista previa de claridad: la curva de gamma se aplica y se restaura (con y sin
   `GdiIcmGammaRange`), en modo ventana sin bordes.
3. Vibración NVIDIA: `NvidiaVibrance.IsAvailable` true y el slider cambia la saturación
   (los IDs de NVAPI no están verificados en hardware).
4. Plan de energía: cambia al jugar y vuelve al original al cerrar el juego.
5. Atajo Ctrl+Alt+G dentro de un juego.
6. Matar GameBoost a mitad de sesión → al reabrir restaura (pending-restore.json).

## Ideas siguientes

- Icono en la bandeja del sistema y arrancar con Windows.
- Importar juegos de Steam/Epic automáticamente (libraryfolders.vdf, manifiestos de Epic).
- Overlay de FPS/temperaturas (PresentMon / LibreHardwareMonitor) — sin inyectar en el juego.
- Perfiles de color por hora del día / por mapa.
