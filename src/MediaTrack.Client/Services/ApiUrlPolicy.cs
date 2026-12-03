namespace MediaTrack.Client.Services;

public static class ApiUrlPolicy
{
    public const string HttpsRequiredMessage = "Use https:// for remote servers.";

    public static bool IsAllowed(Uri url) =>
        url.Scheme == Uri.UriSchemeHttps
        || url.IsLoopback
        || url.Host.EndsWith(".local", StringComparison.OrdinalIgnoreCase)
        || IsPrivateAddress(url.Host);

    private static bool IsPrivateAddress(string host) =>
        System.Net.IPAddress.TryParse(host, out var address)
        && address.GetAddressBytes() is [10, ..] or [192, 168, ..] or [172, >= 16 and <= 31, ..];

    public static void EnsureAllowed(Uri url)
    {
        if (!IsAllowed(url))
        {
            throw new ApiException(HttpsRequiredMessage);
        }
    }
}
