namespace GameBoost.Core.Models;

public enum PowerPlanMode
{
    NoChange,
    HighPerformance,
    UltimatePerformance,
}

public sealed class OptimizationSettings : ObservableBase
{
    private PowerPlanMode _powerPlan = PowerPlanMode.HighPerformance;
    private bool _highPriority = true;
    private bool _disableGameDvr = true;
    private bool _ensureGameMode = true;
    private bool _closeBackgroundApps;
    private bool _relaunchClosedApps = true;
    private List<string> _appsToClose = new() { "OneDrive", "Teams", "msedge" };

    public PowerPlanMode PowerPlan { get => _powerPlan; set => Set(ref _powerPlan, value); }

    /// <summary>Prioridad "Alta" (nunca Realtime) al proceso del juego.</summary>
    public bool HighPriority { get => _highPriority; set => Set(ref _highPriority, value); }

    /// <summary>Desactiva la grabación en segundo plano de Xbox Game Bar mientras se juega.</summary>
    public bool DisableGameDvr { get => _disableGameDvr; set => Set(ref _disableGameDvr, value); }

    /// <summary>Se asegura de que el Modo Juego de Windows esté activo.</summary>
    public bool EnsureGameMode { get => _ensureGameMode; set => Set(ref _ensureGameMode, value); }

    public bool CloseBackgroundApps { get => _closeBackgroundApps; set => Set(ref _closeBackgroundApps, value); }

    public bool RelaunchClosedApps { get => _relaunchClosedApps; set => Set(ref _relaunchClosedApps, value); }

    /// <summary>Nombres de proceso sin ".exe".</summary>
    public List<string> AppsToClose { get => _appsToClose; set => Set(ref _appsToClose, value); }
}
