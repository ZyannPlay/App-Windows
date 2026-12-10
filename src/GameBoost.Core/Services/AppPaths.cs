namespace GameBoost.Core.Services;

public static class AppPaths
{
    private static string? _override;

    /// <summary>Permite a los tests usar una carpeta temporal.</summary>
    public static void OverrideDataDir(string? dir) => _override = dir;

    public static string DataDir => _override ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GameBoost");

    public static string SettingsFile => Path.Combine(DataDir, "settings.json");
    public static string PendingRestoreFile => Path.Combine(DataDir, "pending-restore.json");
}
