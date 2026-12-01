using System.Text.RegularExpressions;
using Avalonia.Data.Converters;

namespace MediaTrack.Client.Converters;

public static partial class Labels
{
    public static FuncValueConverter<object?, string> Humanize { get; } = new(For);

    public static string For(object? value) =>
        value is null
            ? "All"
            : Capitalized(WordBreak().Replace(value.ToString()!, " $1").ToLowerInvariant());

    private static string Capitalized(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    [GeneratedRegex("(?<=[a-z])([A-Z])")]
    private static partial Regex WordBreak();
}
