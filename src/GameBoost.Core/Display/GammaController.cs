using GameBoost.Core.Native;
using GameBoost.Core.Services;

namespace GameBoost.Core.Display;

/// <summary>Lee y escribe la curva de gamma de cada monitor conectado.</summary>
public static class GammaController
{
    public static IReadOnlyList<string> GetActiveDisplays()
    {
        var result = new List<string>();
        var dd = new User32.DISPLAY_DEVICE { cb = System.Runtime.InteropServices.Marshal.SizeOf<User32.DISPLAY_DEVICE>() };
        for (uint i = 0; User32.EnumDisplayDevices(null, i, ref dd, 0); i++)
        {
            if ((dd.StateFlags & User32.DISPLAY_DEVICE_ATTACHED_TO_DESKTOP) != 0)
                result.Add(dd.DeviceName);
            dd.cb = System.Runtime.InteropServices.Marshal.SizeOf<User32.DISPLAY_DEVICE>();
        }
        return result;
    }

    /// <summary>Devuelve R,G,B concatenados (768 valores) o null si falla.</summary>
    public static unsafe ushort[]? Read(string display)
    {
        var hdc = Gdi32.CreateDC(null, display, null, IntPtr.Zero);
        if (hdc == IntPtr.Zero) return null;
        try
        {
            var ramp = new Gdi32.RAMP();
            if (!Gdi32.GetDeviceGammaRamp(hdc, ref ramp)) return null;
            var data = new ushort[768];
            for (int i = 0; i < 256; i++)
            {
                data[i] = ramp.Red[i];
                data[256 + i] = ramp.Green[i];
                data[512 + i] = ramp.Blue[i];
            }
            return data;
        }
        finally { Gdi32.DeleteDC(hdc); }
    }

    /// <summary>Aplica la misma curva a los tres canales.</summary>
    public static bool Write(string display, ushort[] channel) =>
        WriteRgb(display, channel, channel, channel);

    /// <summary>Restaura una curva leída con <see cref="Read"/>.</summary>
    public static bool WriteRaw(string display, ushort[] rgb768) =>
        WriteRgb(display, rgb768[..256], rgb768[256..512], rgb768[512..]);

    private static unsafe bool WriteRgb(string display, ushort[] r, ushort[] g, ushort[] b)
    {
        var hdc = Gdi32.CreateDC(null, display, null, IntPtr.Zero);
        if (hdc == IntPtr.Zero)
        {
            Log.Warn($"CreateDC falló para {display}");
            return false;
        }
        try
        {
            var ramp = new Gdi32.RAMP();
            for (int i = 0; i < 256; i++)
            {
                ramp.Red[i] = r[i];
                ramp.Green[i] = g[i];
                ramp.Blue[i] = b[i];
            }
            var ok = Gdi32.SetDeviceGammaRamp(hdc, ref ramp);
            if (!ok)
                Log.Warn($"SetDeviceGammaRamp rechazado en {display} (¿HDR activo o rango de gamma limitado?)");
            return ok;
        }
        finally { Gdi32.DeleteDC(hdc); }
    }
}
