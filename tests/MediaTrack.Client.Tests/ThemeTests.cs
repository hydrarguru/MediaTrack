using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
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
