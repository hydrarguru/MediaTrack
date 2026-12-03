using Avalonia.Headless.XUnit;
using MediaTrack.Client.Services;

namespace MediaTrack.Client.Tests;

public sealed class CoverLoaderTests
{
    private static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=="
    );

    private static Uri NewUrl() => new($"https://covers.test/{Guid.NewGuid()}.png");

    private static Task<Stream> ImageStream(Uri _) =>
        Task.FromResult<Stream>(new MemoryStream(Png));

    [AvaloniaFact]
    public async Task ReturnsNullWhenFetchThrows()
    {
        var cover = await CoverLoader.LoadAsync(NewUrl(), _ =>
            throw new TaskCanceledException("timeout")
        );

        Assert.Null(cover);
    }

    [AvaloniaFact]
    public async Task DecodesValidImage()
    {
        Assert.NotNull(await CoverLoader.LoadAsync(NewUrl(), ImageStream));
    }

    [AvaloniaFact]
    public async Task FetchesEachUrlOnce()
    {
        var url = NewUrl();
        var calls = 0;
        Task<Stream> Counting(Uri u)
        {
            calls++;
            return ImageStream(u);
        }

        var first = await CoverLoader.LoadAsync(url, Counting);
        var second = await CoverLoader.LoadAsync(url, Counting);

        Assert.Same(first, second);
        Assert.Equal(1, calls);
    }

    [AvaloniaFact]
    public async Task RetriesAfterFailure()
    {
        var url = NewUrl();

        await CoverLoader.LoadAsync(url, _ => throw new HttpRequestException());
        var retry = await CoverLoader.LoadAsync(url, ImageStream);

        Assert.NotNull(retry);
    }
}
