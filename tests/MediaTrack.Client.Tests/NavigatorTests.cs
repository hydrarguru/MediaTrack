using MediaTrack.Client.ViewModels;

namespace MediaTrack.Client.Tests;

public sealed class NavigatorTests
{
    private sealed class Page : ViewModelBase;

    private readonly Page _root = new();
    private readonly Navigator _stack;

    public NavigatorTests() => _stack = new Navigator(_root);

    [Fact]
    public void PushShowsThePageAndPopReturns()
    {
        var detail = new Page();

        _stack.Push(detail);
        Assert.Same(detail, _stack.Current);
        Assert.True(_stack.CanGoBack);

        _stack.Pop();
        Assert.Same(_root, _stack.Current);
        Assert.False(_stack.CanGoBack);
    }

    [Fact]
    public void PopAtRootDoesNothing()
    {
        _stack.Pop();

        Assert.Same(_root, _stack.Current);
    }

    [Fact]
    public void PopToRootDropsEverythingAboveRoot()
    {
        _stack.Push(new Page());
        _stack.Push(new Page());

        _stack.PopToRoot();

        Assert.Same(_root, _stack.Current);
        Assert.False(_stack.CanGoBack);
    }

    [Fact]
    public void CurrentChangeIsNotified()
    {
        var changes = new List<string?>();
        _stack.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        _stack.Push(new Page());
        _stack.Pop();

        Assert.Equal(2, changes.Count(c => c == nameof(Navigator.Current)));
        Assert.Equal(2, changes.Count(c => c == nameof(Navigator.CanGoBack)));
    }
}
