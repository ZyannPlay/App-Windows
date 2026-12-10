# GameBoost

Launcher para Windows que optimiza el PC mientras juegas y ajusta la claridad de la
pantalla por juego (para ver mejor en zonas oscuras). Pensado para GPU NVIDIA.

## Qué hace

**Rendimiento** (por perfil, todo se deshace al cerrar el juego):
- Plan de energía *Alto rendimiento* o *Máximo rendimiento*.
- Prioridad alta al proceso del juego.
- Asegura el Modo Juego de Windows y desactiva la grabación en segundo plano de Xbox Game Bar.
- Cierra apps en segundo plano (lista configurable) y las vuelve a abrir al terminar.

**Claridad de pantalla** (por perfil):
- Sombras (estabilizador de negros), gamma, brillo y contraste mediante la curva de gamma de la GPU.
- Vibración digital NVIDIA (la misma que en el Panel de control NVIDIA).
- Vista previa en vivo y preajuste "zonas oscuras".
- Atajo global **Ctrl+Alt+G** para activarla/desactivarla dentro del juego.

**Seguridad:**
- Antes de cambiar nada guarda el estado original en `%AppData%\GameBoost\pending-restore.json`.
  Si GameBoost o el PC se cuelgan, al volver a abrirlo lo restaura todo.
- No inyecta nada en los juegos: es seguro con anti-cheat (Vanguard, EAC, BattlEye).
- No se ejecuta como administrador (los juegos tampoco). Solo pide permiso para "ampliar el rango de gamma".

## Instalación en tu PC

1. Instala **Git** y el **SDK de .NET 8** (no solo el runtime):
   ```powershell
   winget install Git.Git
   ```
   ```powershell
   winget install Microsoft.DotNet.SDK.8
   ```
2. Clona el repo y cambia a la rama de desarrollo:
   ```powershell
   git clone https://github.com/ZyannPlay/App-Windows.git
   ```
   ```powershell
   cd App-Windows
   ```
   ```powershell
   git checkout claude/bold-franklin-1sgg7x
   ```
3. Ábrelo:
   ```powershell
   .\scripts\run.ps1
   ```
   Para generar un `.exe` único en `dist\`:
   ```powershell
   .\scripts\publish.ps1
   ```
   Si PowerShell bloquea los scripts, ejecuta antes (solo en esa ventana):
   ```powershell
   Set-ExecutionPolicy -Scope Process Bypass
   ```

> Sin compilar: cada push genera `GameBoost.exe` en GitHub → pestaña **Actions** → último
> build → artefacto **GameBoost-win-x64**.

## Seguir desarrollando con Claude Code en tu PC

```powershell
npm install -g @anthropic-ai/claude-code
```
```powershell
cd App-Windows
```
```powershell
claude
```
Claude leerá `CLAUDE.md` con todo el contexto del proyecto y podrá compilar, ejecutar y
probar la app directamente en tu máquina.

## Consejos de uso

- Para que la claridad funcione, pon el juego en **ventana sin bordes** (borderless).
  En pantalla completa exclusiva algunos juegos reescriben la gamma.
- Con **HDR activado** Windows ignora la curva de gamma (la vibración NVIDIA sí funciona).
- Si aparece "Windows rechazó la curva", pulsa **Ampliar rango de gamma** y cierra sesión.
- Si el juego se abre con un launcher (p. ej. `launcher.exe` → `Game-Win64.exe`), rellena
  "Proceso del juego" con el ejecutable real para que GameBoost sepa cuándo terminaste.
- Para juegos de Steam puedes usar `steam://rungameid/<ID>` como ejecutable y poner el
  proceso del juego a mano.

## Estructura

```
src/GameBoost.Core/      lógica (sin interfaz)
  Display/               curva de gamma, NVAPI (vibración), gestor de pantalla
  Optimization/          plan de energía, registro, apps en segundo plano
  Services/              sesiones de juego, respaldo/restauración, ajustes, log
src/GameBoost.App/       interfaz WPF
tests/GameBoost.Core.Tests/
scripts/                 run.ps1, publish.ps1, check-env.ps1
```

Datos y log: `%AppData%\GameBoost\` (`settings.json`, `gameboost.log`).
