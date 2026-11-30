namespace MediaTrack.Client.Services;

public sealed class SettingsStore(string directory)
{
    public static readonly Uri DefaultApiUrl = new("http://localhost:5180/");

    private string ApiUrlFile => Path.Combine(directory, "api-url.txt");

    public static SettingsStore ForCurrentUser() =>
        new(
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MediaTrack"
            )
        );

    public Uri LoadApiUrl() =>
        File.Exists(ApiUrlFile)
        && Uri.TryCreate(File.ReadAllText(ApiUrlFile).Trim(), UriKind.Absolute, out var url)
            ? url
            : DefaultApiUrl;

    public void SaveApiUrl(Uri url)
    {
        Directory.CreateDirectory(directory);
        File.WriteAllText(ApiUrlFile, url.ToString());
    }
}
