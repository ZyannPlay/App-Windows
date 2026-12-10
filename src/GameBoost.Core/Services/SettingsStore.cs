using System.Text.Json;
using System.Text.Json.Serialization;
using GameBoost.Core.Models;

namespace GameBoost.Core.Services;

public static class SettingsStore
{
    internal static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(AppPaths.SettingsFile))
            {
                var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(AppPaths.SettingsFile), Json);
                if (s is not null) return s;
            }
        }
        catch (Exception ex)
        {
            Log.Error("No se pudo leer settings.json, se usan valores por defecto", ex);
            TryBackupCorrupt();
        }
        return new AppSettings();
    }

    public static void Save(AppSettings settings)
    {
        Directory.CreateDirectory(AppPaths.DataDir);
        var tmp = AppPaths.SettingsFile + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(settings, Json));
        File.Move(tmp, AppPaths.SettingsFile, overwrite: true);
    }

    private static void TryBackupCorrupt()
    {
        try { File.Copy(AppPaths.SettingsFile, AppPaths.SettingsFile + ".corrupt", true); } catch { }
    }
}
