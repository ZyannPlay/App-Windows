using GameBoost.Core.Models;

namespace GameBoost.Core.Display;

/// <summary>
/// Genera la curva de gamma (256 valores por canal, 0..65535) que se envía a la GPU.
/// Lógica pura, sin llamadas a Windows, para poder probarla.
/// </summary>
public static class GammaRampBuilder
{
    public const int Size = 256;

    public static ushort[] Build(DisplaySettings s) =>
        Build(s.Gamma, s.Brightness, s.Contrast, s.ShadowLift);

    public static ushort[] Build(double gamma, double brightness, double contrast, double shadowLift)
    {
        var ramp = new ushort[Size];
        ushort previous = 0;
        for (int i = 0; i < Size; i++)
        {
            double x = i / (double)(Size - 1);

            // 1) Levantar sombras: curva suave que afecta sobre todo a la zona oscura.
            //    weight = (1-x)^3 → casi 0 en los altos, máximo en los negros.
            if (shadowLift > 0)
            {
                double weight = Math.Pow(1 - x, 3);
                x += shadowLift * 0.25 * weight * Math.Sqrt(x);
            }

            // 2) Gamma (>1 aclara medios tonos).
            x = Math.Pow(Math.Clamp(x, 0, 1), 1.0 / gamma);

            // 3) Contraste alrededor del gris medio y brillo.
            x = (x - 0.5) * contrast + 0.5 + brightness;

            var value = (ushort)Math.Round(Math.Clamp(x, 0, 1) * 65535);
            // La GPU exige una curva monótona creciente.
            if (value < previous) value = previous;
            ramp[i] = value;
            previous = value;
        }
        return ramp;
    }

    public static ushort[] Identity()
    {
        var ramp = new ushort[Size];
        for (int i = 0; i < Size; i++) ramp[i] = (ushort)(i * 257);
        return ramp;
    }

    /// <summary>
    /// Por defecto Windows rechaza curvas que se alejen demasiado de la identidad
    /// (aprox. ±0x8000 en la mayoría de drivers, pero en algunos mucho menos).
    /// Devuelve la desviación máxima para poder avisar al usuario.
    /// </summary>
    public static int MaxDeviationFromIdentity(ushort[] ramp)
    {
        int max = 0;
        for (int i = 0; i < ramp.Length; i++)
            max = Math.Max(max, Math.Abs(ramp[i] - i * 257));
        return max;
    }
}
