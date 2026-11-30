using Avalonia.Media.Imaging;

namespace MediaTrack.Client.Services;

public static class CoverLoader
{
    private static readonly HttpClient Http = new();

    public static async Task<Bitmap?> LoadAsync(Uri? url)
    {
        if (url is null)
        {
            return null;
        }

        try
        {
            await using var stream = await Http.GetStreamAsync(url);
            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer);
            buffer.Position = 0;
            return new Bitmap(buffer);
        }
        // A missing cover is cosmetic; the entry still shows its title.
        catch (HttpRequestException)
        {
            return null;
        }
    }
}
