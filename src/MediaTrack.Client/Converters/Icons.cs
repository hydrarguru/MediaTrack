using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace MediaTrack.Client.Converters;

public static class Icons
{
    public static FuncValueConverter<string, Geometry?> ByKey { get; } = new(Find);

    private static Geometry? Find(string? key) =>
        Application.Current?.TryGetResource($"Icon{key}", null, out var value) == true
            ? value as Geometry
            : null;
}
