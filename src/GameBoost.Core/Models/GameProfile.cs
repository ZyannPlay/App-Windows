using System.Text.Json.Serialization;

namespace GameBoost.Core.Models;

public sealed class GameProfile : ObservableBase
{
    private string _id = Guid.NewGuid().ToString("N");
    private string _name = "Nuevo juego";
    private string _executablePath = "";
    private string _arguments = "";
    private string _watchProcessName = "";
    private bool _autoDetect = true;

    public string Id { get => _id; set => Set(ref _id, value); }
    public string Name { get => _name; set => Set(ref _name, value); }

    /// <summary>Ejecutable o acceso directo (.exe, .lnk, o URL tipo steam://rungameid/123).</summary>
    public string ExecutablePath
    {
        get => _executablePath;
        set
        {
            if (Set(ref _executablePath, value)) Raise(nameof(EffectiveProcessName));
        }
    }

    public string Arguments { get => _arguments; set => Set(ref _arguments, value); }

    /// <summary>
    /// Proceso real del juego (sin .exe). Muchos juegos arrancan con un launcher que
    /// luego abre otro ejecutable; aquí se indica el que hay que vigilar.
    /// Vacío = nombre del ejecutable.
    /// </summary>
    public string WatchProcessName
    {
        get => _watchProcessName;
        set
        {
            if (Set(ref _watchProcessName, value)) Raise(nameof(EffectiveProcessName));
        }
    }

    /// <summary>Aplicar el perfil también si el juego se abre desde Steam/Epic/etc.</summary>
    public bool AutoDetect { get => _autoDetect; set => Set(ref _autoDetect, value); }

    public OptimizationSettings Optimization { get; set; } = new();
    public DisplaySettings Display { get; set; } = new();

    [JsonIgnore]
    public string EffectiveProcessName
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(WatchProcessName))
                return StripExe(WatchProcessName.Trim());
            if (string.IsNullOrWhiteSpace(ExecutablePath) || ExecutablePath.Contains("://"))
                return "";
            var file = ExecutablePath.Trim().Trim('"');
            file = file[(file.LastIndexOfAny(new[] { '\\', '/' }) + 1)..];
            return Path.GetFileNameWithoutExtension(file);
        }
    }

    private static string StripExe(string name) =>
        name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;

    public override string ToString() => Name;
}
