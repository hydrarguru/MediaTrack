using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using MediaTrack.Client.Controls;

namespace MediaTrack.Client.Tests;

public sealed class ThemeTests
{
    [AvaloniaFact]
    public void ButtonsMeetMinimumHitTarget()
    {
        string[] classes = ["filled", "tinted", "plain", "destructive"];
        var buttons = classes.Select(c => Button(c, "Go")).ToList();
        var icon = Button("icon", null);
        var panel = new StackPanel();
        panel.Children.AddRange([.. buttons, icon]);
        new Window { Content = panel }.Show();

        Assert.All(buttons, b => Assert.True(b.Bounds.Height >= 44, $"{b.Classes[0]} too short"));
        Assert.True(icon.Bounds.Height >= 44 && icon.Bounds.Width >= 44);
    }

    [AvaloniaFact]
    public void TextClassesApplyTheTypeRamp()
    {
        var title = Text("largeTitle");
        var footnote = Text("footnote");
        var panel = new StackPanel();
        panel.Children.AddRange([title, footnote]);
        new Window { Content = panel }.Show();

        Assert.Equal((34, 41), (title.FontSize, title.LineHeight));
        Assert.Equal((13, 18), (footnote.FontSize, footnote.LineHeight));
    }

    [AvaloniaFact]
    public void FilledButtonUsesAccent()
    {
        var button = Button("filled", "Save");
        new Window { Content = button }.Show();

        Assert.True(Application.Current!.TryGetResource("AccentBrush", null, out var accent));
        Assert.Same(accent, button.Background);
    }

    [AvaloniaFact]
    public void CardButtonsKeepLabelColoredText()
    {
        var title = new TextBlock { Text = "Heat" };
        var card = new Button { Content = title };
        card.Classes.Add("card");
        new Window { Content = card }.Show();

        Assert.True(Application.Current!.TryGetResource("LabelBrush", null, out var label));
        Assert.Same(label, title.Foreground);
    }

    [AvaloniaFact]
    public void IconTakesItsColorFromTheParentAndKeepsItsSize()
    {
        var icon = new Icon
        {
            Data = Geometry.Parse("M5 12 L5.01 12"),
            Width = 22,
            Height = 22,
        };
        var button = new Button { Content = icon, Foreground = Brushes.Red };
        new Window { Content = button }.Show();

        Assert.Same(Brushes.Red, icon.Foreground);
        Assert.Equal(new Size(22, 22), icon.Bounds.Size);
    }

    [AvaloniaFact]
    public void EyebrowIsSmallBoldAccent()
    {
        var eyebrow = Text("eyebrow");
        new Window { Content = eyebrow }.Show();

        Assert.Equal((12, 16), (eyebrow.FontSize, eyebrow.LineHeight));
        Assert.Equal(FontWeight.Bold, eyebrow.FontWeight);
        Assert.True(Application.Current!.TryGetResource("AccentTextBrush", null, out var accent));
        Assert.Same(accent, eyebrow.Foreground);
    }

    [AvaloniaFact]
    public void DisplayTitlesAreBoldAndTight()
    {
        var largeTitle = Text("largeTitle");
        var title2 = Text("title2");
        var title3 = Text("title3");
        var panel = new StackPanel();
        panel.Children.AddRange([largeTitle, title2, title3]);
        new Window { Content = panel }.Show();

        Assert.All([largeTitle, title2, title3], t => Assert.Equal(FontWeight.Bold, t.FontWeight));
        Assert.True(largeTitle.LetterSpacing < 0);
        Assert.True(title2.LetterSpacing < 0);
    }

    [AvaloniaFact]
    public void ButtonsArePills()
    {
        var filled = Button("filled", "Save");
        var tinted = Button("tinted", "Add");
        var panel = new StackPanel();
        panel.Children.AddRange([filled, tinted]);
        new Window { Content = panel }.Show();

        Assert.Equal(new CornerRadius(999), filled.CornerRadius);
        Assert.Equal(new CornerRadius(999), tinted.CornerRadius);
    }

    [AvaloniaTheory]
    [InlineData("Light", true)]
    [InlineData("Dark", false)]
    public void CoverHasShadowOnlyInLight(string variantName, bool expectShadow)
    {
        var cover = new Border();
        cover.Classes.Add("cover");
        new Window
        {
            RequestedThemeVariant = variantName == "Light" ? ThemeVariant.Light : ThemeVariant.Dark,
            Content = cover,
        }.Show();

        var visible = false;
        foreach (var shadow in cover.BoxShadow)
        {
            visible |= shadow.Color.A > 0;
        }
        Assert.Equal(expectShadow, visible);
    }

    private static Button Button(string cls, string? content)
    {
        var button = new Button { Content = content };
        button.Classes.Add(cls);
        return button;
    }

    private static TextBlock Text(string cls)
    {
        var text = new TextBlock { Text = "Hi" };
        text.Classes.Add(cls);
        return text;
    }
}
