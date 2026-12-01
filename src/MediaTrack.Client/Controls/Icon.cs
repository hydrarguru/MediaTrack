using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace MediaTrack.Client.Controls;

public sealed class Icon : Control
{
    public static readonly StyledProperty<Geometry?> DataProperty = AvaloniaProperty.Register<
        Icon,
        Geometry?
    >(nameof(Data));

    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<Icon>();

    public static readonly StyledProperty<double> StrokeThicknessProperty =
        AvaloniaProperty.Register<Icon, double>(nameof(StrokeThickness), 2);

    private const double ViewBox = 24;

    static Icon() => AffectsRender<Icon>(DataProperty, ForegroundProperty, StrokeThicknessProperty);

    public Geometry? Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public double StrokeThickness
    {
        get => GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        if (Data is null)
        {
            return;
        }
        var scale = Math.Min(Bounds.Width, Bounds.Height) / ViewBox;
        var offset = new Vector(
            (Bounds.Width - ViewBox * scale) / 2,
            (Bounds.Height - ViewBox * scale) / 2
        );
        var pen = new Pen(
            Foreground,
            StrokeThickness,
            lineCap: PenLineCap.Round,
            lineJoin: PenLineJoin.Round
        );
        using (
            context.PushTransform(
                Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(offset)
            )
        )
        {
            context.DrawGeometry(null, pen, Data);
        }
    }
}
