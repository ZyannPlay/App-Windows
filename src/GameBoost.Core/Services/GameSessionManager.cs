using System.Diagnostics;
using GameBoost.Core.Display;
using GameBoost.Core.Models;
using GameBoost.Core.Optimization;

namespace GameBoost.Core.Services;

/// <summary>
/// Orquesta una sesión de juego: aplica optimizaciones y pantalla, vigila el proceso
/// y lo restaura todo al cerrarse. Solo hay una sesión activa a la vez.
/// </summary>
public sealed class GameSessionManager : IDisposable
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan LaunchTimeout = TimeSpan.FromMinutes(3);
    /// <summary>Encuestas seguidas sin ver el proceso antes de dar el juego por cerrado.</summary>
    private const int MissesBeforeEnd = 3;

    private readonly object _gate = new();
    private readonly Func<IEnumerable<GameProfile>> _profiles;
    private readonly Optimizer _optimizer;
    private readonly DisplayManager _display;
    private readonly StateBackup _backup;
    private readonly System.Threading.Timer _timer;

    private GameProfile? _active;
    private DateTime _launchDeadline;
    private bool _seenRunning;
    private int _misses;
    private bool _watching;

    public GameSessionManager(Func<IEnumerable<GameProfile>> profiles, StateBackup backup, DisplayManager display)
    {
        _profiles = profiles;
        _backup = backup;
        _display = display;
        _optimizer = new Optimizer(backup);
        _timer = new System.Threading.Timer(_ => Poll(), null, Timeout.Infinite, Timeout.Infinite);
    }

    public GameProfile? ActiveProfile { get { lock (_gate) return _active; } }

    /// <summary>(perfil activo o null, mensaje para la barra de estado)</summary>
    public event Action<GameProfile?, string>? SessionChanged;

    /// <summary>Restaura lo que haya quedado de una ejecución anterior que no terminó bien.</summary>
    public void RecoverFromCrash()
    {
        if (_backup.State.IsEmpty) return;
        Log.Warn("Restaurando cambios de una sesión anterior que no se cerró bien");
        _display.Restore();
        _optimizer.RestoreSystem();
    }

    public void StartWatching()
    {
        _watching = true;
        _timer.Change(TimeSpan.Zero, PollInterval);
        Log.Info("Detección automática de juegos activada");
    }

    public void StopWatching()
    {
        _watching = false;
        lock (_gate)
        {
            if (_active is null) _timer.Change(Timeout.Infinite, Timeout.Infinite);
        }
        Log.Info("Detección automática de juegos desactivada");
    }

    public void Launch(GameProfile profile)
    {
        if (string.IsNullOrWhiteSpace(profile.ExecutablePath))
            throw new InvalidOperationException("El perfil no tiene ejecutable.");

        lock (_gate)
        {
            if (_active is not null && _active != profile) EndSessionLocked("Cambio de juego");
            if (_active is null) BeginSessionLocked(profile);
            _launchDeadline = DateTime.UtcNow + LaunchTimeout;
        }

        var path = profile.ExecutablePath;
        var psi = new ProcessStartInfo(path, profile.Arguments) { UseShellExecute = true };
        if (File.Exists(path)) psi.WorkingDirectory = Path.GetDirectoryName(path);
        try
        {
            Process.Start(psi)?.Dispose();
            Log.Info($"Lanzado {profile.Name}: {path} {profile.Arguments}");
        }
        catch (Exception ex)
        {
            Log.Error($"No se pudo lanzar {profile.Name}", ex);
            EndSession("Error al lanzar");
            throw;
        }

        if (string.IsNullOrEmpty(profile.EffectiveProcessName))
            Log.Warn($"{profile.Name}: sin proceso que vigilar, la restauración será manual");

        _timer.Change(PollInterval, PollInterval);
    }

    /// <summary>Termina la sesión y restaura todo (botón "Restaurar ahora").</summary>
    public void EndSession(string reason = "Manual")
    {
        lock (_gate) EndSessionLocked(reason);
    }

    private void Poll()
    {
        try
        {
            lock (_gate)
            {
                if (_active is null)
                {
                    if (!_watching) return;
                    var detected = DetectRunningProfile(out var proc);
                    if (detected is not null)
                    {
                        Log.Info($"Detectado {detected.Name} en ejecución");
                        BeginSessionLocked(detected);
                        _launchDeadline = DateTime.UtcNow;
                        _seenRunning = true;
                        if (proc is not null) Optimizer.ApplyToGameProcess(proc, detected.Optimization);
                    }
                    proc?.Dispose();
                    return;
                }

                var name = _active.EffectiveProcessName;
                if (string.IsNullOrEmpty(name)) return; // restauración manual

                var procs = Process.GetProcessesByName(name);
                try
                {
                    if (procs.Length > 0)
                    {
                        _misses = 0;
                        if (!_seenRunning)
                        {
                            _seenRunning = true;
                            foreach (var p in procs) Optimizer.ApplyToGameProcess(p, _active.Optimization);
                            SessionChanged?.Invoke(_active, $"Jugando: {_active.Name}");
                        }
                    }
                    else if (_seenRunning)
                    {
                        if (++_misses >= MissesBeforeEnd) EndSessionLocked("El juego se cerró");
                    }
                    else if (DateTime.UtcNow > _launchDeadline)
                    {
                        EndSessionLocked($"No apareció el proceso '{name}' en {LaunchTimeout.TotalMinutes} min");
                    }
                }
                finally
                {
                    foreach (var p in procs) p.Dispose();
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error("Error en el vigilante de juegos", ex);
        }
    }

    private GameProfile? DetectRunningProfile(out Process? process)
    {
        process = null;
        foreach (var profile in _profiles())
        {
            if (!profile.AutoDetect) continue;
            var name = profile.EffectiveProcessName;
            if (string.IsNullOrEmpty(name)) continue;
            var procs = Process.GetProcessesByName(name);
            if (procs.Length == 0) continue;
            process = procs[0];
            foreach (var extra in procs.Skip(1)) extra.Dispose();
            return profile;
        }
        return null;
    }

    private void BeginSessionLocked(GameProfile profile)
    {
        _active = profile;
        _seenRunning = false;
        _misses = 0;
        Log.Info($"=== Inicio de sesión: {profile.Name} ===");
        try { _optimizer.ApplySystem(profile.Optimization); }
        catch (Exception ex) { Log.Error("Fallo aplicando optimizaciones", ex); }

        if (profile.Display.Enabled)
        {
            try { _display.Apply(profile.Display); }
            catch (Exception ex) { Log.Error("Fallo aplicando ajustes de pantalla", ex); }
        }
        SessionChanged?.Invoke(profile, $"Optimizando para {profile.Name}…");
    }

    private void EndSessionLocked(string reason)
    {
        if (_active is null && _backup.State.IsEmpty) return;
        var name = _active?.Name ?? "(sin juego)";
        try { _display.Restore(); } catch (Exception ex) { Log.Error("Fallo restaurando pantalla", ex); }
        try { _optimizer.RestoreSystem(); } catch (Exception ex) { Log.Error("Fallo restaurando sistema", ex); }
        Log.Info($"=== Fin de sesión: {name} ({reason}) ===");
        _active = null;
        if (!_watching) _timer.Change(Timeout.Infinite, Timeout.Infinite);
        SessionChanged?.Invoke(null, $"{name}: todo restaurado ({reason})");
    }

    public void Dispose()
    {
        _timer.Dispose();
        EndSession("Cierre de GameBoost");
    }
}
