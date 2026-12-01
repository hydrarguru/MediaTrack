using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using MediaTrack.Client.Controls;

namespace MediaTrack.Client.Tests;

public sealed class StarRatingTests
{
    private static StarRating Shown(double? value = null)
    {
        var rating = new StarRating { Label = "Story", Value = value };
        new Window { Content = rating }.Show();
        return rating;
    }

    private static void Press(StarRating rating, Key key) =>
        rating.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key });

    [AvaloniaFact]
    public void ArrowKeysStepByHalf()
    {
        var rating = Shown();

        Press(rating, Key.Right);
        Assert.Equal(0.5, rating.Value);
        Press(rating, Key.Up);
        Assert.Equal(1.0, rating.Value);
        Press(rating, Key.Left);
        Assert.Equal(0.5, rating.Value);
    }

    [AvaloniaFact]
    public void CannotGoBelowHalfOrAboveFive()
    {
        var low = Shown(0.5);
        var high = Shown(5);

        Press(low, Key.Down);
        Press(high, Key.Right);

        Assert.Equal(0.5, low.Value);
        Assert.Equal(5, high.Value);
    }

    [AvaloniaFact]
    public void DeleteClears()
    {
        var rating = Shown(3);

        Press(rating, Key.Delete);

        Assert.Null(rating.Value);
    }

    [AvaloniaFact]
    public void AutomationNameReadsTheValue()
    {
        var rating = Shown();
        Assert.Equal("Story, not rated", AutomationProperties.GetName(rating));

        rating.Value = 3.5;

        Assert.Equal("Story, 3.5 of 5 stars", AutomationProperties.GetName(rating));
    }

    [AvaloniaFact]
    public void IsFocusableAndTallEnoughToTap()
    {
        var rating = Shown();

        Assert.True(rating.Focusable);
        Assert.True(rating.Bounds.Height >= 44);
    }

    [AvaloniaFact]
    public void HasAFocusRingForKeyboardUsers()
    {
        var rating = Shown();

        Assert.NotNull(rating.FocusAdorner);
    }
}
