using MediaTrack.Client.Converters;
using MediaTrack.Client.ViewModels;
using MediaTrack.Contracts;

namespace MediaTrack.Client.Tests;

public sealed class LabelsTests
{
    [Fact]
    public void SplitsEnumNamesIntoSentenceCase()
    {
        Assert.Equal("In progress", Labels.For(LibraryStatus.InProgress));
        Assert.Equal("Recently updated", Labels.For(LibrarySort.RecentlyUpdated));
        Assert.Equal("Tv show", Labels.For(MediaType.TvShow));
    }

    [Fact]
    public void NullMeansAll() => Assert.Equal("All", Labels.For(null));
}
