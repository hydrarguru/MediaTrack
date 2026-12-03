using System.Collections.Concurrent;
using Avalonia.Media.Imaging;

namespace MediaTrack.Client.Services;

public static class CoverLoader
{
    private const int DecodeWidth = 240;
    private const int MaxConcurrentDownloads = 6;

    private static readonly HttpClient Http = new();
    private static readonly SemaphoreSlim DownloadSlots = new(MaxConcurrentDownloads);
    private static readonly ConcurrentDictionary<Uri, Task<Bitmap?>> Cache = new();

    public static Task<Bitmap?> LoadAsync(Uri? url) => LoadAsync(url, Http.GetStreamAsync);

    internal static async Task<Bitmap?> LoadAsync(Uri? url, Func<Uri, Task<Stream>> fetch)
    {
        if (url is null)
        {
            return null;
        }

        var task = Cache.GetOrAdd(url, key => DownloadAsync(key, fetch));
        var bitmap = await task;
        if (bitmap is null)
        {
            Cache.TryRemove(new KeyValuePair<Uri, Task<Bitmap?>>(url, task));
        }

        return bitmap;
    }

    private static async Task<Bitmap?> DownloadAsync(Uri url, Func<Uri, Task<Stream>> fetch)
    {
        await DownloadSlots.WaitAsync();
        try
        {
            await using var stream = await fetch(url);
            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer);
            buffer.Position = 0;
            return Bitmap.DecodeToWidth(buffer, DecodeWidth);
        }
        // A missing cover is cosmetic; the entry still shows its title.
        catch (Exception)
        {
            return null;
        }
        finally
        {
            DownloadSlots.Release();
        }
    }
}
