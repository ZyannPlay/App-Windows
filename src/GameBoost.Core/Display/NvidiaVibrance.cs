using GameBoost.Core.Native;
using GameBoost.Core.Services;

namespace GameBoost.Core.Display;

public static class NvidiaVibrance
{
    public static bool IsAvailable
    {
        get
        {
            try { return NvApi.EnsureInitialized(); }
            catch (Exception ex) { Log.Error("NVAPI no disponible", ex); return false; }
        }
    }

    /// <summary>Niveles actuales por índice de monitor NVIDIA.</summary>
    public static Dictionary<int, int> ReadLevels()
    {
        var result = new Dictionary<int, int>();
        if (!IsAvailable) return result;
        var handles = NvApi.EnumDisplays();
        for (int i = 0; i < handles.Count; i++)
        {
            var info = NvApi.GetDvc(handles[i]);
            if (info is { } v) result[i] = v.currentLevel;
        }
        return result;
    }

    public static bool SetPercent(int percent)
    {
        if (!IsAvailable) return false;
        bool any = false;
        foreach (var h in NvApi.EnumDisplays())
        {
            var info = NvApi.GetDvc(h);
            if (info is not { } v) continue;
            var level = VibranceMath.PercentToLevel(percent, v.minLevel, v.maxLevel);
            any |= NvApi.SetDvc(h, level);
        }
        if (!any) Log.Warn("No se pudo aplicar la vibración NVIDIA en ningún monitor");
        return any;
    }

    public static void RestoreLevels(Dictionary<int, int> levels)
    {
        if (!IsAvailable || levels.Count == 0) return;
        var handles = NvApi.EnumDisplays();
        foreach (var (index, level) in levels)
            if (index < handles.Count) NvApi.SetDvc(handles[index], level);
    }
}
