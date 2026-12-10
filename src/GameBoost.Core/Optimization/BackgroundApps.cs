using System.Diagnostics;
using GameBoost.Core.Services;

namespace GameBoost.Core.Optimization;

public static class BackgroundApps
{
    /// <summary>Procesos que jamás se cierran aunque el usuario los ponga en la lista.</summary>
    private static readonly HashSet<string> Protected = new(StringComparer.OrdinalIgnoreCase)
    {
        "explorer", "csrss", "wininit", "winlogon", "lsass", "services", "smss", "svchost",
        "dwm", "System", "Idle", "audiodg", "fontdrvhost", "ctfmon", "GameBoost",
        "steam", "EpicGamesLauncher", "nvcontainer", "NVDisplay.Container",
    };

    public static bool IsProtected(string name) => Protected.Contains(name);

    public static List<string> Close(IEnumerable<string> names)
    {
        var closedPaths = new List<string>();
        foreach (var raw in names)
        {
            var name = raw.Trim();
            if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
            if (name.Length == 0) continue;
            if (IsProtected(name))
            {
                Log.Warn($"'{name}' está protegido, no se cierra");
                continue;
            }
            foreach (var p in Process.GetProcessesByName(name))
            {
                try
                {
                    string? path = null;
                    try { path = p.MainModule?.FileName; } catch { /* proceso de otro usuario/elevado */ }
                    // Primero intento amable, luego forzado.
                    if (!(p.CloseMainWindow() && p.WaitForExit(3000)))
                        p.Kill();
                    if (path is not null && !closedPaths.Contains(path, StringComparer.OrdinalIgnoreCase))
                        closedPaths.Add(path);
                    Log.Info($"Cerrado {name} (pid {p.Id})");
                }
                catch (Exception ex)
                {
                    Log.Warn($"No se pudo cerrar {name}: {ex.Message}");
                }
                finally { p.Dispose(); }
            }
        }
        return closedPaths;
    }

    public static void Relaunch(IEnumerable<string> paths)
    {
        foreach (var path in paths)
        {
            try
            {
                if (!File.Exists(path)) continue;
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(path) })?.Dispose();
                Log.Info($"Relanzado {path}");
            }
            catch (Exception ex)
            {
                Log.Warn($"No se pudo relanzar {path}: {ex.Message}");
            }
        }
    }
}
