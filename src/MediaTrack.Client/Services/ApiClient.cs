using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MediaTrack.Contracts;

namespace MediaTrack.Client.Services;

public sealed class ApiClient(HttpClient http)
{
    private Uri? _baseUrl;

    public Uri? BaseUrl => _baseUrl;
    private string? _accessToken;
    private string? _refreshToken;
    private const string SessionExpiredMessage =
        "Wrong email or password, or your session has expired.";

    public async Task RegisterAsync(
        Uri baseUrl,
        string email,
        string password,
        CancellationToken cancellationToken = default
    )
    {
        ApiUrlPolicy.EnsureAllowed(baseUrl);
        using var _ = await SendAsync(
            HttpMethod.Post,
            "api/auth/register",
            new { email, password },
            baseUrl,
            cancellationToken
        );
    }

    public void LogOut()
    {
        _baseUrl = null;
        _accessToken = null;
        _refreshToken = null;
    }

    // A hung health check must read as unavailable, not hang the caller's poll loop.
    private static readonly TimeSpan HealthTimeout = TimeSpan.FromSeconds(5);

    public async Task<bool> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(HealthTimeout);
        try
        {
            using var _ = await SendAsync(HttpMethod.Get, "health", null, null, timeout.Token);
            return true;
        }
        catch (ApiException)
        {
            return false;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }

    public async Task LoginAsync(
        Uri baseUrl,
        string email,
        string password,
        CancellationToken cancellationToken = default
    )
    {
        ApiUrlPolicy.EnsureAllowed(baseUrl);
        using var response = await SendAsync(
            HttpMethod.Post,
            "api/auth/login",
            new { email, password },
            baseUrl,
            cancellationToken
        );
        var tokens = await ReadJsonAsync<TokenResponse>(response, cancellationToken);
        _baseUrl = baseUrl;
        StoreTokens(tokens);
    }

    public Task<CatalogItem[]> SearchAsync(
        MediaType type,
        string query,
        CancellationToken cancellationToken = default
    ) =>
        GetAsync<CatalogItem[]>(
            $"api/catalog/{CatalogPath(type)}?query={Uri.EscapeDataString(query)}",
            cancellationToken
        );

    public Task<SeasonSummary[]> GetSeasonsAsync(
        Guid libraryEntryId,
        CancellationToken cancellationToken = default
    ) => GetAsync<SeasonSummary[]>($"api/library/{libraryEntryId}/seasons", cancellationToken);

    public Task<EpisodeResponse[]> GetEpisodesAsync(
        Guid libraryEntryId,
        int seasonNumber,
        CancellationToken cancellationToken = default
    ) =>
        GetAsync<EpisodeResponse[]>(
            $"api/library/{libraryEntryId}/seasons/{seasonNumber}",
            cancellationToken
        );

    public async Task MarkEpisodeAsync(
        Guid libraryEntryId,
        int seasonNumber,
        int episodeNumber,
        MarkEpisodeRequest request,
        CancellationToken cancellationToken = default
    )
    {
        using var _ = await SendAsync(
            HttpMethod.Put,
            $"api/library/{libraryEntryId}/episodes/{seasonNumber}/{episodeNumber}",
            request,
            null,
            cancellationToken
        );
    }

    public async Task UnmarkEpisodeAsync(
        Guid libraryEntryId,
        int seasonNumber,
        int episodeNumber,
        CancellationToken cancellationToken = default
    )
    {
        using var _ = await SendAsync(
            HttpMethod.Delete,
            $"api/library/{libraryEntryId}/episodes/{seasonNumber}/{episodeNumber}",
            null,
            null,
            cancellationToken
        );
    }

    public Task<LibraryEntryResponse[]> GetLibraryAsync(
        MediaType type,
        CancellationToken cancellationToken = default
    ) => GetAsync<LibraryEntryResponse[]>($"api/library?type={type}", cancellationToken);

    public async Task<LibraryEntryResponse> AddAsync(
        AddToLibraryRequest request,
        CancellationToken cancellationToken = default
    )
    {
        using var response = await SendAsync(
            HttpMethod.Post,
            "api/library",
            request,
            null,
            cancellationToken
        );
        return await ReadJsonAsync<LibraryEntryResponse>(response, cancellationToken);
    }

    public Task<HomeResponse> GetHomeAsync(CancellationToken cancellationToken = default) =>
        GetAsync<HomeResponse>("api/home", cancellationToken);

    public Task<LogEntryResponse[]> GetLogsAsync(
        Guid libraryEntryId,
        CancellationToken cancellationToken = default
    ) => GetAsync<LogEntryResponse[]>($"api/library/{libraryEntryId}/logs", cancellationToken);

    public async Task SaveLogAsync(
        Guid libraryEntryId,
        Guid logId,
        SaveLogEntryRequest request,
        CancellationToken cancellationToken = default
    )
    {
        using var _ = await SendAsync(
            HttpMethod.Put,
            $"api/library/{libraryEntryId}/logs/{logId}",
            request,
            null,
            cancellationToken
        );
    }

    public async Task DeleteLogAsync(
        Guid libraryEntryId,
        Guid logId,
        CancellationToken cancellationToken = default
    )
    {
        using var _ = await SendAsync(
            HttpMethod.Delete,
            $"api/library/{libraryEntryId}/logs/{logId}",
            null,
            null,
            cancellationToken
        );
    }

    private async Task<T> GetAsync<T>(string path, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(HttpMethod.Get, path, null, null, cancellationToken);
        return await ReadJsonAsync<T>(response, cancellationToken);
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string path,
        object? body,
        Uri? baseUrl,
        CancellationToken cancellationToken
    )
    {
        var root = baseUrl ?? _baseUrl ?? throw new ApiException("Log in first.");
        var response = await SendOnceAsync(method, path, body, root, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized && CanRefresh(path))
        {
            response.Dispose();
            if (!await RefreshTokensAsync(root, cancellationToken))
            {
                _accessToken = null;
                _refreshToken = null;
                throw new ApiException(SessionExpiredMessage);
            }
            response = await SendOnceAsync(method, path, body, root, cancellationToken);
        }

        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        using (response)
        {
            throw new ApiException(await ErrorMessageAsync(response, cancellationToken));
        }
    }

    private bool CanRefresh(string path) =>
        _refreshToken is not null && !path.StartsWith("api/auth/", StringComparison.Ordinal);

    private async Task<bool> RefreshTokensAsync(Uri root, CancellationToken cancellationToken)
    {
        using var response = await SendOnceAsync(
            HttpMethod.Post,
            "api/auth/refresh",
            new { refreshToken = _refreshToken },
            root,
            cancellationToken
        );
        if (!response.IsSuccessStatusCode)
        {
            return false;
        }

        var tokens = await ReadJsonAsync<TokenResponse>(response, cancellationToken);
        StoreTokens(tokens);
        return true;
    }

    private void StoreTokens(TokenResponse tokens)
    {
        _accessToken = tokens.AccessToken;
        _refreshToken = tokens.RefreshToken;
    }

    private async Task<HttpResponseMessage> SendOnceAsync(
        HttpMethod method,
        string path,
        object? body,
        Uri root,
        CancellationToken cancellationToken
    )
    {
        using var request = new HttpRequestMessage(method, new Uri(root, path))
        {
            Content = body is null ? null : JsonContent.Create(body),
        };
        if (_accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
        }

        try
        {
            return await http.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException)
        {
            throw new ApiException($"Can't reach the API at {root}.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ApiException($"The API at {root} timed out.");
        }
    }

    private static async Task<T> ReadJsonAsync<T>(
        HttpResponseMessage response,
        CancellationToken cancellationToken
    )
    {
        try
        {
            return (await response.Content.ReadFromJsonAsync<T>(cancellationToken))!;
        }
        catch (JsonException)
        {
            throw new ApiException("The API sent a response the app couldn't read.");
        }
    }

    private static async Task<string> ErrorMessageAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken
    )
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            return SessionExpiredMessage;
        }

        try
        {
            var problem = await response.Content.ReadFromJsonAsync<Problem>(cancellationToken);
            var message = problem?.Errors?.Values.SelectMany(e => e).FirstOrDefault()
                ?? problem?.Title;
            if (message is not null)
            {
                return message;
            }
        }
        catch (JsonException) { }

        return $"The API returned {(int)response.StatusCode} {response.ReasonPhrase}.";
    }

    private static string CatalogPath(MediaType type) =>
        type switch
        {
            MediaType.Movie => "movies",
            MediaType.TvShow => "tv",
            MediaType.Book => "books",
            MediaType.Game => "games",
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "No catalog yet."),
        };

    private sealed record TokenResponse(string AccessToken, string RefreshToken);

    private sealed record Problem(string? Title, Dictionary<string, string[]>? Errors);
}
