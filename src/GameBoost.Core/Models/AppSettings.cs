namespace GameBoost.Core.Models;

public sealed class AppSettings
{
    public List<GameProfile> Profiles { get; set; } = new();

    /// <summary>Atajo global para activar/desactivar la claridad de pantalla.</summary>
    public string ToggleHotkey { get; set; } = "Ctrl+Alt+G";

    /// <summary>Ajustes de pantalla usados por el atajo cuando no hay ningún juego activo.</summary>
    public DisplaySettings QuickDisplay { get; set; } = CreateQuickDefault();

    public bool StartWatcherOnLaunch { get; set; } = true;

    private static DisplaySettings CreateQuickDefault()
    {
        var d = new DisplaySettings { Enabled = true };
        d.ApplyDarkAreasPreset();
        return d;
    }
}
