using Microsoft.Win32;
using GameBoost.Core.Services;

namespace GameBoost.Core.Optimization;

/// <summary>Cambios de registro de usuario (HKCU), siempre reversibles.</summary>
public static class RegistryTweaks
{
    public sealed record Tweak(string Path, string Name, int Value);

    public static readonly Tweak[] DisableGameDvr =
    {
        new(@"System\GameConfigStore", "GameDVR_Enabled", 0),
        new(@"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0),
    };

    public static readonly Tweak[] EnableGameMode =
    {
        new(@"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1),
        new(@"Software\Microsoft\GameBar", "AllowAutoGameMode", 1),
    };

    public static string Key(Tweak t) => $@"HKCU\{t.Path}|{t.Name}";

    public static void Apply(IEnumerable<Tweak> tweaks, RestoreState state)
    {
        state.RegistryValues ??= new();
        foreach (var t in tweaks)
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(t.Path, writable: true);
                var keyId = Key(t);
                if (!state.RegistryValues.ContainsKey(keyId))
                    state.RegistryValues[keyId] = key.GetValue(t.Name) as int?;
                key.SetValue(t.Name, t.Value, RegistryValueKind.DWord);
            }
            catch (Exception ex)
            {
                Log.Error($"No se pudo escribir {Key(t)}", ex);
            }
        }
    }

    public static void Restore(RestoreState state)
    {
        if (state.RegistryValues is null) return;
        foreach (var (keyId, original) in state.RegistryValues)
        {
            try
            {
                var (path, name) = Split(keyId);
                using var key = Registry.CurrentUser.CreateSubKey(path, writable: true);
                if (original is null) key.DeleteValue(name, throwOnMissingValue: false);
                else key.SetValue(name, original.Value, RegistryValueKind.DWord);
            }
            catch (Exception ex)
            {
                Log.Error($"No se pudo restaurar {keyId}", ex);
            }
        }
        state.RegistryValues = null;
    }

    internal static (string Path, string Name) Split(string keyId)
    {
        var bar = keyId.LastIndexOf('|');
        var path = keyId[..bar];
        if (path.StartsWith(@"HKCU\", StringComparison.OrdinalIgnoreCase)) path = path[5..];
        return (path, keyId[(bar + 1)..]);
    }
}
