using System.Text.Json;

namespace GameBoost.Core.Services;

/// <summary>
/// Todo lo que el launcher cambió y debe deshacer. Se guarda en disco ANTES de cambiar nada:
/// si la app se cuelga o se apaga el PC, al volver a abrirla se restaura.
/// </summary>
public sealed class RestoreState
{
    public string? OriginalPowerScheme { get; set; }

    /// <summary>Monitor → curva original (768 ushort en base64).</summary>
    public Dictionary<string, string>? GammaRamps { get; set; }

    /// <summary>Índice de monitor NVIDIA → nivel DVC original.</summary>
    public Dictionary<int, int>? VibranceLevels { get; set; }

    /// <summary>"HKCU\ruta|valor" → valor original (null = no existía).</summary>
    public Dictionary<string, int?>? RegistryValues { get; set; }

    /// <summary>Ejecutables cerrados para relanzarlos al terminar.</summary>
    public List<string>? ClosedApps { get; set; }

    public bool IsEmpty =>
        OriginalPowerScheme is null && GammaRamps is null && VibranceLevels is null &&
        RegistryValues is null && ClosedApps is null;
}

public sealed class StateBackup
{
    private readonly object _gate = new();
    public RestoreState State { get; private set; } = new();

    public static StateBackup LoadOrCreate()
    {
        var backup = new StateBackup();
        try
        {
            if (File.Exists(AppPaths.PendingRestoreFile))
            {
                backup.State = JsonSerializer.Deserialize<RestoreState>(
                    File.ReadAllText(AppPaths.PendingRestoreFile), SettingsStore.Json) ?? new RestoreState();
                if (!backup.State.IsEmpty)
                    Log.Warn("Encontrado estado sin restaurar de una sesión anterior");
            }
        }
        catch (Exception ex)
        {
            Log.Error("pending-restore.json ilegible", ex);
        }
        return backup;
    }

    public void Save()
    {
        lock (_gate)
        {
            Directory.CreateDirectory(AppPaths.DataDir);
            if (State.IsEmpty)
            {
                if (File.Exists(AppPaths.PendingRestoreFile)) File.Delete(AppPaths.PendingRestoreFile);
                return;
            }
            var tmp = AppPaths.PendingRestoreFile + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(State, SettingsStore.Json));
            File.Move(tmp, AppPaths.PendingRestoreFile, overwrite: true);
        }
    }
}
