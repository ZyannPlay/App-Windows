using System.Diagnostics;
using GameBoost.Core.Models;
using GameBoost.Core.Services;

namespace GameBoost.Core.Optimization;

public sealed class Optimizer
{
    private readonly StateBackup _backup;

    public Optimizer(StateBackup backup) => _backup = backup;

    /// <summary>Optimizaciones de sistema que se aplican al lanzar el juego.</summary>
    public void ApplySystem(OptimizationSettings s)
    {
        var state = _backup.State;

        if (s.PowerPlan != PowerPlanMode.NoChange)
        {
            var target = PowerPlan.Resolve(s.PowerPlan);
            var current = PowerPlan.GetActive();
            if (target is not null && current is not null && target != current)
            {
                state.OriginalPowerScheme ??= current;
                _backup.Save(); // guardar ANTES de cambiar
                if (PowerPlan.SetActive(target)) Log.Info($"Plan de energía → {target}");
            }
        }

        if (s.DisableGameDvr) RegistryTweaks.Apply(RegistryTweaks.DisableGameDvr, state);
        if (s.EnsureGameMode) RegistryTweaks.Apply(RegistryTweaks.EnableGameMode, state);
        _backup.Save();

        if (s.CloseBackgroundApps && s.AppsToClose.Count > 0)
        {
            var closed = BackgroundApps.Close(s.AppsToClose);
            if (s.RelaunchClosedApps && closed.Count > 0)
            {
                state.ClosedApps ??= new();
                state.ClosedApps.AddRange(closed.Except(state.ClosedApps, StringComparer.OrdinalIgnoreCase));
                _backup.Save();
            }
        }
    }

    /// <summary>Se llama cuando el proceso del juego ya existe.</summary>
    public static void ApplyToGameProcess(Process game, OptimizationSettings s)
    {
        if (!s.HighPriority) return;
        try
        {
            game.PriorityClass = ProcessPriorityClass.High;
            Log.Info($"Prioridad alta para {game.ProcessName} (pid {game.Id})");
        }
        catch (Exception ex)
        {
            // Juegos con anti-cheat a veces lo bloquean: no es grave.
            Log.Warn($"No se pudo subir la prioridad de {game.ProcessName}: {ex.Message}");
        }
    }

    public void RestoreSystem()
    {
        var state = _backup.State;
        if (state.OriginalPowerScheme is { } scheme)
        {
            PowerPlan.SetActive(scheme);
            Log.Info($"Plan de energía restaurado → {scheme}");
            state.OriginalPowerScheme = null;
        }
        RegistryTweaks.Restore(state);
        if (state.ClosedApps is { } apps)
        {
            BackgroundApps.Relaunch(apps);
            state.ClosedApps = null;
        }
        _backup.Save();
    }
}
