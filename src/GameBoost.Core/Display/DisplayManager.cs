using GameBoost.Core.Models;
using GameBoost.Core.Services;

namespace GameBoost.Core.Display;

/// <summary>
/// Aplica ajustes de pantalla guardando antes el estado original, y lo restaura.
/// Thread-safe: el atajo de teclado y el vigilante de juegos pueden llamarlo a la vez.
/// </summary>
public sealed class DisplayManager
{
    private readonly object _gate = new();
    private readonly StateBackup _backup;

    public DisplayManager(StateBackup backup) => _backup = backup;

    public bool IsBoostActive { get; private set; }
    public event Action<bool>? BoostChanged;

    public record ApplyResult(bool GammaOk, bool VibranceOk, string Message);

    public ApplyResult Apply(DisplaySettings settings)
    {
        lock (_gate)
        {
            CaptureOriginalIfNeeded();

            bool gammaOk = true, vibranceOk = true;
            var messages = new List<string>();

            var ramp = GammaRampBuilder.Build(settings);
            foreach (var display in GammaController.GetActiveDisplays())
                gammaOk &= GammaController.Write(display, ramp);

            if (!gammaOk)
                messages.Add(GammaRangeRegistry.IsExtended()
                    ? "Windows rechazó la curva de gamma (¿HDR activado?)."
                    : "Windows rechazó la curva: prueba valores más suaves o amplía el rango de gamma.");

            if (settings.Vibrance != DisplaySettings.NeutralVibrance || _backup.State.VibranceLevels is not null)
            {
                if (NvidiaVibrance.IsAvailable)
                    vibranceOk = NvidiaVibrance.SetPercent(settings.Vibrance);
                else if (settings.Vibrance != DisplaySettings.NeutralVibrance)
                {
                    vibranceOk = false;
                    messages.Add("Vibración digital no disponible (requiere GPU y driver NVIDIA).");
                }
            }

            SetActive(true);
            var msg = messages.Count == 0 ? "Claridad de pantalla aplicada." : string.Join(" ", messages);
            Log.Info($"Pantalla: gamma={settings.Gamma:0.00} brillo={settings.Brightness:0.00} " +
                     $"contraste={settings.Contrast:0.00} sombras={settings.ShadowLift:0.00} vibr={settings.Vibrance} → {msg}");
            return new ApplyResult(gammaOk, vibranceOk, msg);
        }
    }

    public void Restore()
    {
        lock (_gate)
        {
            var state = _backup.State;
            if (state.GammaRamps is { } ramps)
            {
                foreach (var (display, b64) in ramps)
                {
                    var bytes = Convert.FromBase64String(b64);
                    var data = new ushort[bytes.Length / 2];
                    Buffer.BlockCopy(bytes, 0, data, 0, bytes.Length);
                    if (!GammaController.WriteRaw(display, data))
                        GammaController.Write(display, GammaRampBuilder.Identity());
                }
                state.GammaRamps = null;
            }
            if (state.VibranceLevels is { } levels)
            {
                NvidiaVibrance.RestoreLevels(levels);
                state.VibranceLevels = null;
            }
            _backup.Save();
            SetActive(false);
            Log.Info("Pantalla restaurada");
        }
    }

    private void CaptureOriginalIfNeeded()
    {
        var state = _backup.State;
        if (state.GammaRamps is null)
        {
            var ramps = new Dictionary<string, string>();
            foreach (var display in GammaController.GetActiveDisplays())
            {
                var data = GammaController.Read(display);
                if (data is null) continue;
                var bytes = new byte[data.Length * 2];
                Buffer.BlockCopy(data, 0, bytes, 0, bytes.Length);
                ramps[display] = Convert.ToBase64String(bytes);
            }
            state.GammaRamps = ramps;
        }
        if (state.VibranceLevels is null && NvidiaVibrance.IsAvailable)
            state.VibranceLevels = NvidiaVibrance.ReadLevels();
        _backup.Save();
    }

    private void SetActive(bool active)
    {
        if (IsBoostActive == active) return;
        IsBoostActive = active;
        BoostChanged?.Invoke(active);
    }
}
