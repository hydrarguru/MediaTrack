using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;

namespace MediaTrack.Client.Tests;

public sealed class ContrastTests
{
    private static readonly (string Fg, string Bg, double Min)[] Pairs =
    [
        ("LabelColor", "BackgroundColor", 4.5),
        ("LabelColor", "SecondaryGroupedBackgroundColor", 4.5),
        ("SecondaryLabelColor", "BackgroundColor", 4.5),
        ("SecondaryLabelColor", "SecondaryGroupedBackgroundColor", 4.5),
        ("SecondaryLabelColor", "GroupedBackgroundColor", 4.5),
        ("AccentTextColor", "BackgroundColor", 4.5),
        ("AccentTextColor", "SecondaryGroupedBackgroundColor", 4.5),
        ("OnAccentColor", "AccentColor", 4.5),
        ("DestructiveTextColor", "SecondaryGroupedBackgroundColor", 4.5),
        ("DestructiveTextColor", "GroupedBackgroundColor", 4.5),
        ("AccentColor", "BackgroundColor", 3.0),
        ("AccentColor", "SecondaryGroupedBackgroundColor", 3.0),
        ("FieldBorderColor", "GroupedBackgroundColor", 3.0),
        ("FieldBorderColor", "FillColor", 3.0),
        ("StatusOnlineColor", "SecondaryGroupedBackgroundColor", 3.0),
        ("DestructiveColor", "SecondaryGroupedBackgroundColor", 3.0),
        ("SecondaryLabelColor", "FillColor", 4.5),
    ];

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void TextPairsMeetAa(string variantName)
    {
        var variant = variantName == "Light" ? ThemeVariant.Light : ThemeVariant.Dark;

        foreach (var (fg, bg, min) in Pairs)
        {
            var ratio = Ratio(Resolve(fg, variant), Resolve(bg, variant));
            Assert.True(
                ratio >= min,
                $"{fg} on {bg} ({variantName}) is {ratio:0.00}:1, needs {min}"
            );
        }
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void TintedButtonTextMeetsAa(string variantName)
    {
        var variant = variantName == "Light" ? ThemeVariant.Light : ThemeVariant.Dark;
        foreach (var page in new[] { "GroupedBackgroundColor", "SecondaryGroupedBackgroundColor" })
        {
            var fill = Over(Resolve("FillColor", variant), Resolve(page, variant));

            var ratio = Ratio(Resolve("AccentTextColor", variant), fill);

            Assert.True(ratio >= 4.5, $"Tinted text on {page} ({variantName}) is {ratio:0.00}:1");
        }
    }

    [AvaloniaTheory]
    [InlineData("Light", "#FFFFFF", "#111114", "#B24A00")]
    [InlineData("Dark", "#0E0E11", "#F2EFE9", "#FFB36B")]
    public void PaletteMatchesCinemaSpec(
        string variantName,
        string background,
        string label,
        string accentText
    )
    {
        var variant = variantName == "Light" ? ThemeVariant.Light : ThemeVariant.Dark;

        Assert.Equal(Color.Parse(background), Resolve("BackgroundColor", variant));
        Assert.Equal(Color.Parse(label), Resolve("LabelColor", variant));
        Assert.Equal(Color.Parse(accentText), Resolve("AccentTextColor", variant));
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void ProgressCardTextMeetsAaOverAWorstCaseBrightCover(string variantName)
    {
        var variant = variantName == "Light" ? ThemeVariant.Light : ThemeVariant.Dark;
        var scrim = Over(Resolve("ProgressCardScrimColor", variant), Color.Parse("#FFFFFF"));

        var ratio = Ratio(Resolve("ProgressCardForegroundColor", variant), scrim);

        Assert.True(ratio >= 4.5, $"Progress card text ({variantName}) is {ratio:0.00}:1");
    }

    [AvaloniaTheory]
    [InlineData("Light", "#000000")]
    [InlineData("Dark", "#FFFFFF")]
    public void TabBarTextMeetsAaOverWorstCaseBackdrop(string variantName, string backdrop)
    {
        var variant = variantName == "Light" ? ThemeVariant.Light : ThemeVariant.Dark;
        var bar = Over(Resolve("TabBarBackgroundColor", variant), Color.Parse(backdrop));
        var selected = Over(Resolve("TabBarSelectedColor", variant), bar);

        var unselectedRatio = Ratio(Resolve("SecondaryLabelColor", variant), bar);
        var selectedRatio = Ratio(Resolve("AccentTextColor", variant), selected);

        Assert.True(unselectedRatio >= 4.5, $"Unselected tab is {unselectedRatio:0.00}:1");
        Assert.True(selectedRatio >= 4.5, $"Selected tab is {selectedRatio:0.00}:1");
    }

    private static Color Over(Color top, Color bottom)
    {
        var a = top.A / 255.0;
        byte Mix(byte t, byte b) => (byte)Math.Round(t * a + b * (1 - a));
        return Color.FromRgb(Mix(top.R, bottom.R), Mix(top.G, bottom.G), Mix(top.B, bottom.B));
    }

    private static Color Resolve(string key, ThemeVariant variant)
    {
        Assert.True(
            Application.Current!.TryGetResource(key, variant, out var value),
            $"Missing resource {key}"
        );
        return Assert.IsType<Color>(value);
    }

    private static double Ratio(Color fg, Color bg)
    {
        var a = fg.A / 255.0;
        double Blend(byte f, byte b) => (f * a + b * (1 - a)) / 255.0;
        var top = Luminance(Blend(fg.R, bg.R), Blend(fg.G, bg.G), Blend(fg.B, bg.B));
        var bottom = Luminance(bg.R / 255.0, bg.G / 255.0, bg.B / 255.0);
        return (Math.Max(top, bottom) + 0.05) / (Math.Min(top, bottom) + 0.05);
    }

    private static double Luminance(double r, double g, double b) =>
        0.2126 * Linear(r) + 0.7152 * Linear(g) + 0.0722 * Linear(b);

    private static double Linear(double c) =>
        c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
}
