namespace GameBoost.Core.Services;

/// <summary>Log a archivo en %AppData%\GameBoost\gameboost.log (útil para depurar en el PC).</summary>
public static class Log
{
    private static readonly object Gate = new();
    public static event Action<string>? Written;

    public static string FilePath => Path.Combine(AppPaths.DataDir, "gameboost.log");

    public static void Info(string message) => Write("INFO", message);
    public static void Warn(string message) => Write("WARN", message);
    public static void Error(string message, Exception? ex = null) =>
        Write("ERROR", ex is null ? message : $"{message}: {ex.GetType().Name}: {ex.Message}");

    private static void Write(string level, string message)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}";
        lock (Gate)
        {
            try
            {
                Directory.CreateDirectory(AppPaths.DataDir);
                var fi = new FileInfo(FilePath);
                if (fi.Exists && fi.Length > 2_000_000) fi.Delete();
                File.AppendAllText(FilePath, line + Environment.NewLine);
            }
            catch
            {
                // El log nunca debe tumbar la app.
            }
        }
        Written?.Invoke(line);
    }
}
