using System.Diagnostics;
using Microsoft.Win32;
using GameBoost.Core.Services;

namespace GameBoost.Core.Display;

/// <summary>
/// Windows limita cuánto se puede alterar la curva de gamma. Con GdiIcmGammaRange=256
/// se desbloquea el rango completo. Requiere administrador y reiniciar sesión.
/// </summary>
public static class GammaRangeRegistry
{
    private const string KeyPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\ICM";
    private const string ValueName = "GdiIcmGammaRange";

    public static bool IsExtended()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(KeyPath);
            return key?.GetValue(ValueName) is int v && v >= 256;
        }
        catch { return false; }
    }

    /// <summary>Lanza reg.exe elevado (aparece el aviso de UAC).</summary>
    public static bool RequestExtend()
    {
        try
        {
            var psi = new ProcessStartInfo("reg.exe",
                $"add \"HKLM\\{KeyPath}\" /v {ValueName} /t REG_DWORD /d 256 /f")
            {
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden,
            };
            using var p = Process.Start(psi);
            p?.WaitForExit(15000);
            var ok = p?.ExitCode == 0;
            Log.Info(ok ? "Rango de gamma ampliado (reiniciar sesión para aplicar)" : "No se pudo ampliar el rango de gamma");
            return ok;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            Log.Warn("El usuario canceló la elevación para ampliar el rango de gamma");
            return false;
        }
    }
}
