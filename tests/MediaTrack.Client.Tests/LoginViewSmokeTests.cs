using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using MediaTrack.Client.Services;
using MediaTrack.Client.ViewModels;
using MediaTrack.Client.Views;

namespace MediaTrack.Client.Tests;

public sealed class LoginViewSmokeTests
{
    private static Window Show(double width, out LoginViewModel vm)
    {
        vm = new LoginViewModel(
            new ApiClient(new HttpClient(new StubApi())),
            new SettingsStore(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())),
            () => { }
        );
        var window = new Window
        {
            Width = width,
            Height = 900,
            Content = new LoginView { DataContext = vm },
        };
        window.Show();
        window.UpdateLayout();
        return window;
    }

    private static List<TextBox> Fields(Window window) =>
        window.GetVisualDescendants().OfType<TextBox>().ToList();

    private static TextBox Field(Window window, string name) =>
        Fields(window).Single(t => AutomationProperties.GetName(t) == name);

    private static Border FieldBorder(TextBox box) =>
        box.GetVisualDescendants().OfType<Border>().First(b => b.Name == "PART_BorderElement");

    private static object Resource(string key)
    {
        Assert.True(Application.Current!.TryGetResource(key, null, out var value), key);
        return value!;
    }

    [AvaloniaFact]
    public void EveryFieldHasAVisibleLabel()
    {
        var window = Show(400, out _);

        var labels = window
            .GetVisualDescendants()
            .OfType<TextBlock>()
            .Where(t => t.IsEffectivelyVisible)
            .Select(t => t.Text)
            .ToList();

        Assert.Contains("API address", labels);
        Assert.Contains("Email", labels);
        Assert.Contains("Password", labels);
    }

    [AvaloniaFact]
    public void FieldsUseTheFieldStyle()
    {
        var window = Show(400, out _);
        var radius = (CornerRadius)Resource("RadiusCell");

        var fields = Fields(window);
        Assert.Equal(3, fields.Count);
        Assert.All(fields, t =>
        {
            Assert.Contains("field", t.Classes);
            Assert.Equal(radius, t.CornerRadius);
            Assert.True(t.Bounds.Height >= 44, $"Field is {t.Bounds.Height} tall");
        });
    }

    [AvaloniaFact]
    public void FocusedFieldShowsTheAccentBorder()
    {
        var window = Show(400, out _);
        var email = Field(window, "Email");

        Assert.Same(Resource("FieldBorderBrush"), FieldBorder(email).BorderBrush);

        email.Focus();
        window.UpdateLayout();

        Assert.Same(Resource("AccentBrush"), FieldBorder(email).BorderBrush);

        Field(window, "API address").Focus();
        window.UpdateLayout();

        Assert.Same(Resource("FieldBorderBrush"), FieldBorder(email).BorderBrush);
    }

    [AvaloniaFact]
    public void FieldsFitANarrowWindow()
    {
        var window = Show(320, out _);

        foreach (var field in Fields(window))
        {
            var right = field.TranslatePoint(new Point(field.Bounds.Width, 0), window)!.Value.X;
            Assert.True(right <= 300, $"{field.Name} ends at {right}");
        }
    }

    [AvaloniaFact]
    public void LongErrorWrapsInsideTheBanner()
    {
        var window = Show(400, out var vm);

        vm.Error = new string('W', 200);
        window.UpdateLayout();

        var banner = window
            .GetVisualDescendants()
            .OfType<Border>()
            .Single(b => b.Classes.Contains("banner"));
        var message = banner.GetVisualDescendants().OfType<TextBlock>().Single();

        var room = banner.Bounds.Width - banner.Padding.Left - banner.Padding.Right;

        Assert.True(banner.Bounds.Width <= 360, $"Banner is {banner.Bounds.Width} wide");
        Assert.True(room > 0, $"Banner has {room} of room");
        Assert.True(
            message.Bounds.Width <= room,
            $"Message is {message.Bounds.Width} wide, room is {room}"
        );
        Assert.True(
            message.Bounds.Height > 40,
            $"Message is {message.Bounds.Height} tall, so it did not wrap"
        );
    }
}
