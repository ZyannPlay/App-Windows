using System.Globalization;
using System.Windows.Data;

namespace GameBoost.App;

/// <summary>List&lt;string&gt; ⇄ "a, b, c"</summary>
public sealed class ListToCsvConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) =>
        value is IEnumerable<string> list ? string.Join(", ", list) : "";

    public object ConvertBack(object value, Type t, object p, CultureInfo c) =>
        (value as string ?? "").Split(new[] { ',', ';', '\n' }, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList();
}

/// <summary>Muestra el valor de un slider con formato (p. ej. "1.40").</summary>
public sealed class FormatConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) =>
        value is IFormattable f ? f.ToString(p as string ?? "0.00", CultureInfo.InvariantCulture) : value?.ToString() ?? "";

    public object ConvertBack(object value, Type t, object p, CultureInfo c) => Binding.DoNothing;
}
