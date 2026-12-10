using System.Diagnostics;
using System.Text.RegularExpressions;
using GameBoost.Core.Models;
using GameBoost.Core.Services;

namespace GameBoost.Core.Optimization;

public static partial class PowerPlan
{
    public const string Balanced = "381b4222-f694-41f0-9685-ff5bb260df2e";
    public const string HighPerformance = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
    public const string UltimateTemplate = "e9a42b02-d5df-448d-aa00-03f14749eb61";

    [GeneratedRegex("[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}")]
    private static partial Regex GuidRegex();

    private static string UltimateCacheFile => Path.Combine(AppPaths.DataDir, "ultimate-scheme.txt");

    /// <summary>Extrae el primer GUID de la salida de powercfg (funciona en cualquier idioma).</summary>
    public static string? ParseGuid(string output)
    {
        var m = GuidRegex().Match(output);
        return m.Success ? m.Value.ToLowerInvariant() : null;
    }

    public static string? GetActive() => ParseGuid(Run("/getactivescheme"));

    public static bool SetActive(string guid)
    {
        var output = Run($"/setactive {guid}");
        var ok = GetActive() == guid.ToLowerInvariant();
        if (!ok) Log.Warn($"powercfg no pudo activar {guid}: {output.Trim()}");
        return ok;
    }

    public static string? Resolve(PowerPlanMode mode) => mode switch
    {
        PowerPlanMode.HighPerformance => Exists(HighPerformance) ? HighPerformance : GetOrCreateUltimate(),
        PowerPlanMode.UltimatePerformance => GetOrCreateUltimate() ?? (Exists(HighPerformance) ? HighPerformance : null),
        _ => null,
    };

    private static bool Exists(string guid) =>
        Run("/list").Contains(guid, StringComparison.OrdinalIgnoreCase);

    /// <summary>"Máximo rendimiento" está oculto por defecto: se duplica una vez y se cachea su GUID.</summary>
    private static string? GetOrCreateUltimate()
    {
        try
        {
            if (File.Exists(UltimateCacheFile))
            {
                var cached = File.ReadAllText(UltimateCacheFile).Trim();
                if (Exists(cached)) return cached;
            }
            var created = ParseGuid(Run($"-duplicatescheme {UltimateTemplate}"));
            if (created is null) return null;
            Directory.CreateDirectory(AppPaths.DataDir);
            File.WriteAllText(UltimateCacheFile, created);
            Log.Info($"Creado plan de Máximo rendimiento {created}");
            return created;
        }
        catch (Exception ex)
        {
            Log.Error("No se pudo crear el plan de Máximo rendimiento", ex);
            return null;
        }
    }

    private static string Run(string args)
    {
        try
        {
            var psi = new ProcessStartInfo("powercfg.exe", args)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using var p = Process.Start(psi)!;
            var output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
            p.WaitForExit(10000);
            return output;
        }
        catch (Exception ex)
        {
            Log.Error($"powercfg {args} falló", ex);
            return "";
        }
    }
}
