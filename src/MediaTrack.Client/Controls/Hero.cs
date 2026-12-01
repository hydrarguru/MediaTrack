using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace MediaTrack.Client.Controls;

public class Hero : ContentControl
{
    public static readonly StyledProperty<IImage?> SourceProperty = AvaloniaProperty.Register<
        Hero,
        IImage?
    >(nameof(Source));

    public IImage? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }
}
