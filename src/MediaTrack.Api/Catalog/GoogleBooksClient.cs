using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using MediaTrack.Contracts;

namespace MediaTrack.Api.Catalog;

public sealed partial class GoogleBooksClient(HttpClient http, IConfiguration configuration)
{
    public static readonly Uri BaseAddress = new("https://www.googleapis.com/books/v1/");

    public async Task<IReadOnlyList<CatalogItem>> SearchAsync(
        string query,
        CancellationToken cancellationToken
    )
    {
        var page = await GetAsync<VolumePage>(
            $"volumes?q={Uri.EscapeDataString(query)}&printType=books&maxResults=20",
            cancellationToken
        );
        return (page.Items ?? []).Select(ToCatalogItem).ToList();
    }

    public async Task<CatalogItem> GetItemAsync(
        string volumeId,
        CancellationToken cancellationToken
    ) =>
        ToCatalogItem(
            await GetAsync<Volume>($"volumes/{Uri.EscapeDataString(volumeId)}", cancellationToken)
        );

    private async Task<T> GetAsync<T>(string path, CancellationToken cancellationToken)
    {
        var key = configuration["GoogleBooks:ApiKey"]
            ?? throw new InvalidOperationException(
                "GoogleBooks:ApiKey is not configured. See docs/setup.md."
            );
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("X-Goog-Api-Key", key);
        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>(cancellationToken))!;
    }

    private static CatalogItem ToCatalogItem(Volume volume)
    {
        var info = volume.VolumeInfo;
        return new(
            CatalogSource.GoogleBooks,
            volume.Id,
            MediaType.Book,
            info.Subtitle is null ? info.Title : $"{info.Title}: {info.Subtitle}",
            ParseYear(info.PublishedDate),
            info.ImageLinks?.Thumbnail is { } cover ? UseHttps(cover) : null,
            info.Description is null
                ? null
                : WebUtility.HtmlDecode(Tags().Replace(info.Description, "")),
            info.Authors is { Count: > 0 } authors ? string.Join(", ", authors) : null
        );
    }

    // Published dates come as "1965", "2005-11" or "2010-05-01".
    private static int? ParseYear(string? publishedDate) =>
        publishedDate is { Length: >= 4 }
        && int.TryParse(
            publishedDate[..4],
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out var year
        )
            ? year
            : null;

    // Thumbnails are often plain http; mobile builds block cleartext outside debug.
    private static Uri UseHttps(Uri url) =>
        new UriBuilder(url) { Scheme = Uri.UriSchemeHttps, Port = -1 }.Uri;

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tags();

    private sealed record VolumePage(List<Volume>? Items);

    private sealed record Volume(string Id, VolumeInfo VolumeInfo);

    private sealed record VolumeInfo(
        string Title,
        string? Subtitle,
        List<string>? Authors,
        string? PublishedDate,
        string? Description,
        ImageLinks? ImageLinks
    );

    private sealed record ImageLinks(Uri? Thumbnail);
}
