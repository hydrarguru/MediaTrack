using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;

namespace MediaTrack.Client.Controls;

public sealed class StarRating : Control
{
    private const int StarCount = 5;
    private const double Step = 0.5;
    private const double StarSize = 28;
    private const double Gap = 4;
    private const double MinHitTarget = 44;

    public static readonly StyledProperty<double?> ValueProperty = AvaloniaProperty.Register<
        StarRating,
        double?
    >(nameof(Value), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<string> LabelProperty = AvaloniaProperty.Register<
        StarRating,
        string
    >(nameof(Label), "");

    static StarRating()
    {
        FocusableProperty.OverrideDefaultValue<StarRating>(true);
        AffectsRender<StarRating>(ValueProperty);
    }

    public StarRating() => UpdateName();

    public double? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public string Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ValueProperty || change.Property == LabelProperty)
        {
            UpdateName();
        }
    }

    protected override Size MeasureOverride(Size availableSize) =>
        new(StarCount * StarSize + (StarCount - 1) * Gap, MinHitTarget);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        switch (e.Key)
        {
            case Key.Right or Key.Up:
                Value = Math.Min(StarCount, (Value ?? 0) + Step);
                break;
            case Key.Left or Key.Down:
                Value = Math.Max(Step, (Value ?? Step) - Step);
                break;
            case Key.Delete or Key.Back:
                Value = null;
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var x = e.GetPosition(this).X;
        var star = Math.Clamp((int)(x / (StarSize + Gap)), 0, StarCount - 1);
        var leftHalf = x - star * (StarSize + Gap) < StarSize / 2;
        Value = star + (leftHalf ? Step : 1);
        Focus();
        e.Handled = true;
    }

    public override void Render(DrawingContext context)
    {
        if (!this.TryFindResource("IconStar", out var resource) || resource is not Geometry star)
        {
            return;
        }
        var fill = Brush("AccentBrush");
        var outline = new Pen(Brush("SecondaryLabelBrush"), 1.5);
        var top = (Bounds.Height - StarSize) / 2;
        var scale = StarSize / 24;
        for (var i = 0; i < StarCount; i++)
        {
            var left = i * (StarSize + Gap);
            using (
                context.PushTransform(
                    Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(left, top)
                )
            )
            {
                context.DrawGeometry(null, outline, star);
            }
            var filled = Math.Clamp((Value ?? 0) - i, 0, 1);
            if (filled > 0)
            {
                using (context.PushClip(new Rect(left, top, StarSize * filled, StarSize)))
                using (
                    context.PushTransform(
                        Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(left, top)
                    )
                )
                {
                    context.DrawGeometry(fill, null, star);
                }
            }
        }
    }

    private IBrush Brush(string key) =>
        this.TryFindResource(key, ActualThemeVariant, out var brush) && brush is IBrush b
            ? b
            : Brushes.Gray;

    private void UpdateName() =>
        AutomationProperties.SetName(
            this,
            Value is { } stars
                ? $"{Label}, {stars.ToString(CultureInfo.InvariantCulture)} of {StarCount} stars"
                : $"{Label}, not rated"
        );
}
