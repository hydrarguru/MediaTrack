using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace MediaTrack.Api.Tests;

public sealed partial class FakeTmdb : HttpMessageHandler
{
    public bool IsDown { get; set; }
    public List<Uri> Requests { get; } = [];
    public List<string?> AuthorizationHeaders { get; } = [];
    public Dictionary<string, string> MovieTitles { get; } = [];
    public HashSet<string> MissingMovies { get; } = [];
    public HashSet<string> TimingOutMovies { get; } = [];
    public HashSet<string> MalformedMovies { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        Requests.Add(request.RequestUri!);
        AuthorizationHeaders.Add(request.Headers.Authorization?.ToString());

        if (IsDown)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        }

        var path = request.RequestUri!.AbsolutePath;
        if (MissingMovies.Contains(path[(path.LastIndexOf('/') + 1)..]))
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        var movieId = path[(path.LastIndexOf('/') + 1)..];
        if (TimingOutMovies.Contains(movieId))
        {
            throw new TaskCanceledException("The request timed out.");
        }
        if (MalformedMovies.Contains(movieId))
        {
            return Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("not json", Encoding.UTF8, "application/json"),
                }
            );
        }

        var json = Respond(path);
        return Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            }
        );
    }

    private string Respond(string path)
    {
        if (path.EndsWith("/search/movie", StringComparison.Ordinal))
        {
            return """
                {"page":1,"total_pages":1,"total_results":2,"results":[
                  {"id":949,"title":"Heat","release_date":"1995-12-15","poster_path":"/heat.jpg","overview":"A heist."},
                  {"id":5,"title":"Undated","release_date":"","poster_path":null,"overview":""}
                ]}
                """;
        }
        if (path.EndsWith("/search/tv", StringComparison.Ordinal))
        {
            return """
                {"page":1,"total_pages":1,"total_results":1,"results":[
                  {"id":1399,"name":"Thrones","first_air_date":"2011-04-17","poster_path":"/got.jpg","overview":"Winter."}
                ]}
                """;
        }
        if (SeasonPath().Match(path) is { Success: true } season)
        {
            var number = int.Parse(season.Groups["season"].Value, null);
            var episodes = Enumerable
                .Range(1, EpisodeCount(number))
                .Select(e =>
                    $$"""{"id":{{number * 100 + e}},"episode_number":{{e}},"season_number":{{number}},"name":"Episode {{e}}","air_date":"2011-05-0{{e}}","runtime":55}"""
                );
            return $$"""{"_id":"x","air_date":"2011-04-17","episodes":[{{string.Join(',', episodes)}}]}""";
        }
        if (TvPath().Match(path) is { Success: true } tv)
        {
            var id = tv.Groups["id"].Value;
            return $$"""
                {"id":{{id}},"name":"Show {{id}}","first_air_date":"2011-04-17","poster_path":"/{{id}}.jpg","overview":"Details","number_of_seasons":2,
                 "seasons":[
                   {"id":1,"season_number":0,"name":"Specials","episode_count":{{EpisodeCount(
                    0
                )}},"air_date":"2010-12-05"},
                   {"id":2,"season_number":1,"name":"Season 1","episode_count":{{EpisodeCount(
                    1
                )}},"air_date":"2011-04-17"},
                   {"id":3,"season_number":2,"name":"Season 2","episode_count":{{EpisodeCount(
                    2
                )}},"air_date":null}
                 ]}
                """;
        }

        var movieId = path[(path.LastIndexOf('/') + 1)..];
        return $$"""
            {"id":{{movieId}},"title":"{{MovieTitles.GetValueOrDefault(
                movieId,
                $"Movie {movieId}"
            )}}","release_date":"2001-02-03","poster_path":"/{{movieId}}.jpg","overview":"Details"}
            """;
    }

    private static int EpisodeCount(int season) =>
        season switch
        {
            0 => 1,
            1 => 3,
            _ => 2,
        };

    [GeneratedRegex(@"/tv/(?<id>\d+)/season/(?<season>\d+)$")]
    private static partial Regex SeasonPath();

    [GeneratedRegex(@"/tv/(?<id>\d+)$")]
    private static partial Regex TvPath();
}
