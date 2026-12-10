namespace GameBoost.Core.Display;

/// <summary>
/// Conversión entre el porcentaje del Panel de control NVIDIA y el nivel DVC del driver.
/// En el panel: 50% = nivel mínimo (por defecto), 100% = nivel máximo (normalmente 63).
/// </summary>
public static class VibranceMath
{
    public static int PercentToLevel(int percent, int minLevel, int maxLevel)
    {
        percent = Math.Clamp(percent, 50, 100);
        return minLevel + (int)Math.Round((percent - 50) / 50.0 * (maxLevel - minLevel));
    }

    public static int LevelToPercent(int level, int minLevel, int maxLevel)
    {
        if (maxLevel <= minLevel) return 50;
        return 50 + (int)Math.Round((level - minLevel) / (double)(maxLevel - minLevel) * 50);
    }
}
