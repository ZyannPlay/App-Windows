namespace GameBoost.Core.Models;

/// <summary>Ajustes de pantalla de un perfil. Valores neutros = sin cambios.</summary>
public sealed class DisplaySettings : ObservableBase
{
    public const double NeutralGamma = 1.0;
    public const double NeutralBrightness = 0.0;
    public const double NeutralContrast = 1.0;
    public const double NeutralShadowLift = 0.0;
    public const int NeutralVibrance = 50; // 0..100, 50 = valor por defecto del driver NVIDIA

    private bool _enabled;
    private double _gamma = NeutralGamma;
    private double _brightness = NeutralBrightness;
    private double _contrast = NeutralContrast;
    private double _shadowLift = NeutralShadowLift;
    private int _vibrance = NeutralVibrance;

    /// <summary>Si es false, el perfil no toca la pantalla.</summary>
    public bool Enabled { get => _enabled; set => Set(ref _enabled, value); }

    /// <summary>1.0 = neutro. &gt;1 aclara los tonos medios/oscuros. Rango 0.5..3.0.</summary>
    public double Gamma { get => _gamma; set => Set(ref _gamma, Math.Clamp(value, 0.5, 3.0)); }

    /// <summary>Desplazamiento de brillo, -0.5..0.5.</summary>
    public double Brightness { get => _brightness; set => Set(ref _brightness, Math.Clamp(value, -0.5, 0.5)); }

    /// <summary>1.0 = neutro. Rango 0.5..2.0.</summary>
    public double Contrast { get => _contrast; set => Set(ref _contrast, Math.Clamp(value, 0.5, 2.0)); }

    /// <summary>"Estabilizador de negros": levanta solo las sombras. 0..1.</summary>
    public double ShadowLift { get => _shadowLift; set => Set(ref _shadowLift, Math.Clamp(value, 0.0, 1.0)); }

    /// <summary>Vibración digital NVIDIA en porcentaje 0..100 (50 = por defecto).</summary>
    public int Vibrance { get => _vibrance; set => Set(ref _vibrance, Math.Clamp(value, 0, 100)); }

    public bool AffectsGamma =>
        Gamma != NeutralGamma || Brightness != NeutralBrightness ||
        Contrast != NeutralContrast || ShadowLift != NeutralShadowLift;

    public void ResetToNeutral()
    {
        Gamma = NeutralGamma;
        Brightness = NeutralBrightness;
        Contrast = NeutralContrast;
        ShadowLift = NeutralShadowLift;
        Vibrance = NeutralVibrance;
    }

    /// <summary>Preajuste pensado para ver en zonas oscuras.</summary>
    public void ApplyDarkAreasPreset()
    {
        Gamma = 1.4;
        Brightness = 0.02;
        Contrast = 1.0;
        ShadowLift = 0.35;
        Vibrance = 65;
    }
}
